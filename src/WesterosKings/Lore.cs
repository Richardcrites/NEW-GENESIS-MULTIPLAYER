using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using AIInfluence.Modding;
using TaleWorlds.CampaignSystem;

namespace WesterosKings;

// Gives AI Influence what it needs for Westeros' lords and ladies to act in character:
//  1. Canon characters get a fixed personality, written as their AI Influence character
//     description (the Content Editor field), from ModuleData/lore_characters.txt. A
//     description someone else wrote is never overwritten.
//  2. Every lord and lady gets a live note on their standing, rebuilt daily from the game:
//     house, title, holdings, liege, wars, captivity and close family.
public class Lore : WkSystem
{
	public class LoreState
	{
		// Hero id -> hash of the description this mod wrote, to tell ours from anyone else's.
		public Dictionary<string, string> Applied = new Dictionary<string, string>();
	}

	private class Entry
	{
		public List<string> Names = new List<string>();

		public string Text;
	}

	public const string FileName = "lore_characters.txt";

	private static volatile Dictionary<string, string> _standing = new Dictionary<string, string>();

	private LoreState St = new LoreState();

	private List<Entry> _entries = new List<Entry>();

	private readonly Queue<KeyValuePair<string, string>> _pending = new Queue<KeyValuePair<string, string>>();

	private bool _queued;

	private int _set;

	private int _kept;

	public override string Name => "lore";

	public override bool Enabled => Cfg.S.LoreDescriptions || Cfg.S.LoreStanding;

	// Read from any thread by the AI Influence prompt builder.
	public static string Standing(string heroId)
	{
		string value;
		return (heroId == null || !_standing.TryGetValue(heroId, out value)) ? null : value;
	}

	public override void Session(CampaignGameStarter st)
	{
		_entries = ReadFile();
		_queued = false;
		_pending.Clear();
		RebuildStanding();
	}

	public override void Daily()
	{
		RebuildStanding();
		// Pick up canon characters who came of age, were born or appeared since the last pass.
		_queued = false;
	}

	public override void Tick(float dt)
	{
		if (!Cfg.S.LoreDescriptions || !Aii.Present)
		{
			return;
		}
		try
		{
			if (!_queued)
			{
				if (!ReadyImpl())
				{
					return;
				}
				_queued = true;
				QueueDescriptions();
			}
			// A few per tick: each one writes the hero's AI Influence file.
			for (int i = 0; i < 3; i++)
			{
				if (_pending.Count <= 0)
				{
					break;
				}
				KeyValuePair<string, string> keyValuePair = _pending.Dequeue();
				Apply(keyValuePair.Key, keyValuePair.Value);
				if (_pending.Count == 0)
				{
					Cfg.Log("Lore: " + _set + " character description(s) written, " + _kept + " left as someone else wrote them.");
				}
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("lore: " + ex.Message);
			_pending.Clear();
		}
	}

	public override object SaveState()
	{
		return St;
	}

	public override void LoadState(string json)
	{
		St = WkSystem.FromJson<LoreState>(json);
		if (St.Applied == null)
		{
			St.Applied = new Dictionary<string, string>();
		}
	}

	// ---- 1. Canon descriptions -------------------------------------------------------------

	private static List<Entry> ReadFile()
	{
		List<Entry> list = new List<Entry>();
		string path = Path.Combine(Cfg.Dir, "ModuleData", FileName);
		try
		{
			if (!File.Exists(path))
			{
				Cfg.Log("Lore: no ModuleData/" + FileName + " - no canon descriptions.");
				return list;
			}
			Entry entry = null;
			StringBuilder stringBuilder = new StringBuilder();
			Action action = delegate
			{
				if (entry != null)
				{
					entry.Text = stringBuilder.ToString().Trim();
					if (entry.Text.Length > 0 && entry.Names.Count > 0)
					{
						list.Add(entry);
					}
				}
				stringBuilder.Clear();
			};
			string[] array = File.ReadAllLines(path);
			foreach (string text in array)
			{
				string text2 = text.TrimEnd();
				if (text2.StartsWith("#"))
				{
					continue;
				}
				if (text2.StartsWith("==") && text2.EndsWith("==") && text2.Length > 4)
				{
					action();
					entry = new Entry();
					entry.Names = (from n in text2.Trim('=', ' ').Split('/')
						select n.Trim() into n
						where n.Length > 0
						select n).ToList();
				}
				else if (entry != null)
				{
					if (text2.Length == 0)
					{
						stringBuilder.Append("\n\n");
					}
					else
					{
						if (stringBuilder.Length > 0 && !stringBuilder.ToString().EndsWith("\n"))
						{
							stringBuilder.Append(' ');
						}
						stringBuilder.Append(text2.Trim());
					}
				}
			}
			action();
			Cfg.Log("Lore: " + list.Count + " canon character(s) in " + FileName + ".");
		}
		catch (Exception ex)
		{
			Cfg.Log("Lore file: " + ex.Message);
		}
		return list;
	}

	private void QueueDescriptions()
	{
		_pending.Clear();
		_set = 0;
		_kept = 0;
		if (_entries.Count == 0)
		{
			return;
		}
		Dictionary<string, Hero> index = Index();
		int num = 0;
		foreach (Entry entry in _entries)
		{
			Hero hero = null;
			foreach (string name in entry.Names)
			{
				if (index.TryGetValue(Key(name), out hero))
				{
					break;
				}
			}
			if (hero == null)
			{
				num++;
				continue;
			}
			_pending.Enqueue(new KeyValuePair<string, string>(hero.StringId, entry.Text));
		}
		Cfg.Log("Lore: " + _pending.Count + " canon character(s) found in this campaign, " + num + " not in it.");
	}

	// Living heroes by every name a lore entry might use: full name, without "Ser ",
	// and first name plus house name.
	private static Dictionary<string, Hero> Index()
	{
		Dictionary<string, Hero> dictionary = new Dictionary<string, Hero>();
		foreach (Hero item in Hero.AllAliveHeroes.OrderByDescending((Hero h) => h.IsLord))
		{
			if (item == Hero.MainHero)
			{
				continue;
			}
			string text = ((item.Name == null) ? string.Empty : item.Name.ToString());
			string text2 = ((item.FirstName == null) ? string.Empty : item.FirstName.ToString());
			string house = House(item.Clan, bare: true);
			foreach (string item2 in new string[3]
			{
				text,
				text.StartsWith("Ser ") ? text.Substring(4) : text,
				(text2.Length > 0 && house.Length > 0) ? (text2 + " " + house) : string.Empty
			})
			{
				string key = Key(item2);
				if (key.Length > 0 && !dictionary.ContainsKey(key))
				{
					dictionary[key] = item;
				}
			}
		}
		return dictionary;
	}

	private static string Key(string name)
	{
		return (name ?? string.Empty).Trim().ToLowerInvariant();
	}

	private void Apply(string id, string text)
	{
		try
		{
			string text2 = CurrentImpl(id);
			if (!string.IsNullOrWhiteSpace(text2))
			{
				if (Norm(text2) == Norm(text))
				{
					St.Applied[id] = Hash(text);
					return;
				}
				if (!St.Applied.TryGetValue(id, out var value) || value != Hash(text2))
				{
					_kept++;
					return;
				}
			}
			if (SetImpl(id, text))
			{
				St.Applied[id] = Hash(text);
				_set++;
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("lore " + id + ": " + ex.Message);
		}
	}

	private static string Norm(string s)
	{
		return string.Join(" ", (s ?? string.Empty).Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
	}

	// FNV-1a over the whitespace-normalised text: stable across runs, unlike GetHashCode.
	private static string Hash(string s)
	{
		uint num = 2166136261u;
		foreach (char c in Norm(s))
		{
			num ^= c;
			num *= 16777619;
		}
		return num.ToString("x8");
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static bool ReadyImpl()
	{
		return AIInfluenceApi.IsReady;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static string CurrentImpl(string id)
	{
		NpcKnowledge npcKnowledge = AIInfluenceApi.Npcs.Get(id);
		return npcKnowledge?.CharacterDescription;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static bool SetImpl(string id, string text)
	{
		return AIInfluenceApi.Npcs.SetCharacterDescription(Aii.ModId, id, text);
	}

	// ---- 2. Standing notes ----------------------------------------------------------------

	private static void RebuildStanding()
	{
		if (!Cfg.S.LoreStanding || !Aii.Present)
		{
			_standing = new Dictionary<string, string>();
			return;
		}
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		try
		{
			foreach (Hero item in Hero.AllAliveHeroes)
			{
				if (item == Hero.MainHero || !item.IsLord || item.Clan == null || item.Clan.IsBanditFaction || item.Clan.IsEliminated)
				{
					continue;
				}
				try
				{
					string text = StandingOf(item);
					if (!string.IsNullOrEmpty(text))
					{
						dictionary[item.StringId] = text;
					}
				}
				catch
				{
				}
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("lore standing: " + ex.Message);
		}
		_standing = dictionary;
	}

	private static string StandingOf(Hero h)
	{
		Clan clan = h.Clan;
		Hero leader = clan.Leader;
		Kingdom kingdom = clan.Kingdom;
		string house = House(clan, bare: false);
		bool isFemale = h.IsFemale;
		List<string> list = new List<string>();
		if (leader == h)
		{
			if (kingdom != null && kingdom.Leader == h)
			{
				list.Add("You rule " + kingdom.Name + " and head " + house + ".");
			}
			else
			{
				list.Add("You are " + (isFemale ? "the Lady" : "the Lord") + " of " + house + ", its head.");
			}
		}
		else if (leader != null)
		{
			string text = Kin(h, leader);
			list.Add("You are of " + house + "; its head is " + ((text == null) ? string.Empty : ("your " + text + " ")) + leader.Name + ".");
		}
		List<string> list2 = (from t in clan.Fiefs
			where t != null && t.Settlement != null
			select t.Settlement.Name.ToString()).ToList();
		if (list2.Count > 0)
		{
			list.Add(house + " holds " + Join(list2, 6) + ".");
		}
		else if (!clan.IsMinorFaction)
		{
			list.Add(house + " holds no castle or town at present.");
		}
		if (kingdom != null)
		{
			if (kingdom.Leader != h)
			{
				list.Add(house + (clan.IsUnderMercenaryService ? " fights for pay for " : " is sworn to ") + kingdom.Name + ((kingdom.Leader == null) ? string.Empty : (", ruled by " + kingdom.Leader.Name)) + ".");
			}
			List<string> list3 = (from k in Kingdom.All
				where k != kingdom && !k.IsEliminated && kingdom.IsAtWarWith(k)
				select k.Name.ToString()).ToList();
			list.Add((list3.Count == 0) ? (kingdom.Name + " is at peace.") : (kingdom.Name + " is at war with " + Join(list3, 5) + "."));
		}
		else if (clan.IsMinorFaction)
		{
			list.Add(house + " answers to no crown.");
		}
		if (h.IsPrisoner)
		{
			Hero hero = h.PartyBelongedToAsPrisoner?.LeaderHero;
			list.Add("You are a prisoner" + ((hero == null) ? string.Empty : (" of " + hero.Name)) + ".");
		}
		List<string> list4 = new List<string>();
		if (h.Spouse != null && h.Spouse.IsAlive)
		{
			list4.Add((h.Spouse.IsFemale ? "wife " : "husband ") + h.Spouse.Name);
		}
		if (h.Father != null && h.Father.IsAlive)
		{
			list4.Add("father " + h.Father.Name);
		}
		if (h.Mother != null && h.Mother.IsAlive)
		{
			list4.Add("mother " + h.Mother.Name);
		}
		List<string> list5 = (from c in h.Children
			where c != null && c.IsAlive
			select c.Name.ToString()).ToList();
		if (list5.Count > 0)
		{
			list4.Add("children " + Join(list5, 6));
		}
		List<string> list6 = (from s in h.Siblings
			where s != null && s.IsAlive
			select s.Name.ToString()).ToList();
		if (list6.Count > 0)
		{
			list4.Add("siblings " + Join(list6, 5));
		}
		if (list4.Count > 0)
		{
			list.Add("Close family: " + string.Join("; ", list4) + ".");
		}
		list.Add("Decide as someone in your place would: your house's honour, lands and blood come first, your oaths to your liege bind you, and you remember old friendships, debts and feuds.");
		return "Your standing (Westeros Kings): " + string.Join(" ", list);
	}

	// "House Stark" for great houses, the plain name for companies; bare = without "House ".
	private static string House(Clan c, bool bare)
	{
		if (c == null || c.Name == null)
		{
			return string.Empty;
		}
		string text = c.Name.ToString().Trim();
		if (text.StartsWith("House ", StringComparison.OrdinalIgnoreCase))
		{
			return bare ? text.Substring(6) : text;
		}
		if (bare || c.IsMinorFaction)
		{
			return text;
		}
		return "House " + text;
	}

	private static string Kin(Hero h, Hero other)
	{
		if (h.Father == other || h.Mother == other)
		{
			return other.IsFemale ? "mother" : "father";
		}
		if (h.Spouse == other)
		{
			return other.IsFemale ? "wife" : "husband";
		}
		if (h.Children.Contains(other))
		{
			return other.IsFemale ? "daughter" : "son";
		}
		if (h.Siblings.Contains(other))
		{
			return other.IsFemale ? "sister" : "brother";
		}
		if (h.Father != null && (h.Father.Father == other || h.Father.Mother == other))
		{
			return other.IsFemale ? "grandmother" : "grandfather";
		}
		if (h.Father != null && h.Father.Siblings.Contains(other))
		{
			return other.IsFemale ? "aunt" : "uncle";
		}
		return null;
	}

	private static string Join(List<string> items, int max)
	{
		if (items.Count <= max)
		{
			return (items.Count <= 1) ? string.Join(string.Empty, items) : (string.Join(", ", items.Take(items.Count - 1)) + " and " + items[items.Count - 1]);
		}
		return string.Join(", ", items.Take(max)) + " and " + (items.Count - max) + " more";
	}
}
