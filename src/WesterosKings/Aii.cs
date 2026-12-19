using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using AIInfluence.Modding;
using DeedMend;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;

namespace WesterosKings;

internal static class Aii
{
	internal static class Notes
	{
		private static volatile Dictionary<string, string> _snap = new Dictionary<string, string>();

		public static string Get(string id)
		{
			string value;
			return (id == null || !_snap.TryGetValue(id, out value)) ? null : value;
		}

		public static void Refresh(IEnumerable<Hero> who)
		{
			Dictionary<string, string> dictionary = new Dictionary<string, string>();
			foreach (Hero item in who.Where((Hero x) => x != null).Distinct())
			{
				string value = WkBehavior.NotesFor(item);
				if (!string.IsNullOrEmpty(value))
				{
					dictionary[item.StringId] = value;
				}
			}
			_snap = dictionary;
		}
	}

	public const string ModId = "WesterosKings";

	private static readonly List<AiAction> Actions = new List<AiAction>();

	public static readonly List<Action> OnReady = new List<Action>();

	private static readonly ConcurrentQueue<Action> Pending = new ConcurrentQueue<Action>();

	private static bool _registered;

	private static bool _ok;

	private static int _tries;

	private static float _t;

	public static readonly ConcurrentQueue<Tuple<string, string>> Spoken = new ConcurrentQueue<Tuple<string, string>>();

	public static volatile string ListenTo = string.Empty;

	private static bool _hooked;

	public static readonly ConcurrentQueue<Tuple<string, string>> Heard = new ConcurrentQueue<Tuple<string, string>>();

	public static bool Present => Mods.AIInfluence;

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Sync()
	{
		Mender.Enabled = Cfg.S.DeedMender;
		Mender.HintOn = Cfg.S.DeedHints;
	}

	public static void Declare(AiAction a)
	{
		if (a != null)
		{
			Actions.RemoveAll((AiAction x) => x.Name == a.Name);
			Actions.Add(a);
		}
	}

	private static string Fmt(AiAction a)
	{
		return (a.Description ?? string.Empty).TrimEnd();
	}

	private static AiAction Current(string name)
	{
		return Actions.FirstOrDefault((AiAction x) => x.Name == name);
	}

	public static void Start()
	{
		_registered = false;
		_tries = 0;
	}

	public static void Tick(float dt)
	{
		int num = 0;
		Action result;
		while (num++ < 8 && Pending.TryDequeue(out result))
		{
			try
			{
				result();
			}
			catch (Exception ex)
			{
				Cfg.Log("AI action: " + ex);
			}
		}
		if (_registered && Present && _ok)
		{
			try
			{
				Sync();
			}
			catch
			{
			}
		}
		if (_registered || !Present || (_t += dt) < 2f)
		{
			return;
		}
		_t = 0f;
		if (_tries++ > 60)
		{
			_registered = true;
			Cfg.Log("AI Influence never became ready - its features are off this session.");
			return;
		}
		try
		{
			if (RegisterImpl())
			{
				_registered = true;
				_ok = true;
				Cfg.Log("AI Influence: notes and " + Actions.Count + " action(s) offered: " + string.Join(", ", Actions.Select((AiAction x) => x.Name)));
			}
		}
		catch (Exception ex2)
		{
			_registered = true;
			Cfg.Log("AI Influence register: " + ex2.Message);
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static bool RegisterImpl()
	{
		if (!AIInfluenceApi.IsReady)
		{
			return false;
		}
		Mender.ModId = "WesterosKings";
		Mender.Core = true;
		Mender.Log = Cfg.Log;
		Mender.Enabled = Cfg.S.DeedMender;
		Mender.HintOn = Cfg.S.DeedHints;
		foreach (AiAction action in Actions)
		{
			AiAction s = action;
			Mender.Register("WesterosKings", new ModAction
			{
				Name = s.Name,
				Usage = s.Usage,
				Description = Fmt(s),
				IsAvailable = delegate(PromptTurn t)
				{
					try
					{
						AiAction aiAction2 = Current(s.Name) ?? s;
						return t != null && t.Speaker != null && aiAction2.Who != null && aiAction2.Who(t.Speaker.Id);
					}
					catch
					{
						return false;
					}
				},
				Execute = delegate(ModActionCall c)
				{
					string speaker = ((c.Line == null) ? null : c.Line.SpeakerId);
					string raw = c.Raw;
					Dictionary<string, string> pars = ((c.Parameters == null) ? new Dictionary<string, string>() : c.Parameters.ToDictionary((KeyValuePair<string, string> kv) => kv.Key.ToLowerInvariant(), (KeyValuePair<string, string> kv) => kv.Value));
					string value;
					Func<string, string> get2 = (string k) => (k == null || !pars.TryGetValue(k.ToLowerInvariant(), out value)) ? null : value;
					Func<string, string> get = (string k) => Arg(raw, get2, k);
					Pending.Enqueue(delegate
					{
						AiAction aiAction = Current(s.Name) ?? s;
						aiAction.Run(speaker, get, raw);
					});
				}
			}, s.Example);
		}
		foreach (Action item in OnReady)
		{
			try
			{
				item();
			}
			catch (Exception ex)
			{
				Cfg.Log("AI Influence register: " + ex.Message);
			}
		}
		AIInfluenceApi.Prompt.RegisterCharacterNotes("WesterosKings", delegate(PromptSubject p)
		{
			try
			{
				if (p == null)
				{
					return null;
				}
				string text = Notes.Get(p.Id);
				string text2 = Lore.Standing(p.Id);
				return (text == null) ? text2 : ((text2 == null) ? text : (text + "\n" + text2));
			}
			catch
			{
				return (string)null;
			}
		});
		AIInfluenceApi.Prompt.RegisterTurnContext("WesterosKings", delegate(PromptTurn t)
		{
			try
			{
				return Mender.Hint(t);
			}
			catch
			{
				return (string)null;
			}
		});
		try
		{
			Mender.Hook();
		}
		catch (Exception ex2)
		{
			Cfg.Log("Deed mender: " + ex2.Message);
		}
		Cfg.Log("Deed mender " + ((!Cfg.S.DeedMender) ? "off" : "on") + ", deed hints " + ((!Cfg.S.DeedHints) ? "off" : "on") + ": " + string.Join(", ", Mender.Names));
		return true;
	}

	public static string Arg(string raw, Func<string, string> get, string key)
	{
		string text = null;
		try
		{
			text = get?.Invoke(key);
		}
		catch
		{
		}
		if (!string.IsNullOrWhiteSpace(text))
		{
			return text.Trim();
		}
		string value;
		return (!Fields(raw).TryGetValue(key.ToLowerInvariant(), out value) || value.Length <= 0) ? null : value;
	}

	public static string Body(string raw)
	{
		string text = (raw ?? string.Empty).Trim();
		if (text.StartsWith("mod:", StringComparison.OrdinalIgnoreCase))
		{
			text = text.Substring(4);
		}
		Match match = Regex.Match(text, "^\\s*([A-Za-z0-9_]+)\\s*,\\s*");
		if (match.Success)
		{
			text = text.Substring(match.Length);
		}
		Match match2 = Regex.Match(text, "^\\s*([A-Za-z0-9_]+)\\s*:(?!//)");
		if (match2.Success && !text.Substring(0, match2.Length).Contains("="))
		{
			text = text.Substring(match2.Length);
		}
		return text.Trim();
	}

	public static Dictionary<string, string> Fields(string raw)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		string text = null;
		string text2 = Regex.Replace(Body(raw), "\\s*,\\s*(?=[A-Za-z_][A-Za-z0-9_]*\\s*=)", ";");
		string[] array = text2.Split(';');
		foreach (string text3 in array)
		{
			Match match = Regex.Match(text3, "^\\s*([A-Za-z_][A-Za-z0-9_]*)\\s*=(.*)$", RegexOptions.Singleline);
			if (match.Success)
			{
				text = match.Groups[1].Value.ToLowerInvariant();
				dictionary[text] = match.Groups[2].Value.Trim();
			}
			else if (text != null)
			{
				dictionary[text] = (dictionary[text] + ";" + text3).Trim();
			}
		}
		return dictionary;
	}

	public static void Note(Hero h, string text)
	{
		if (Present && h != null && !string.IsNullOrEmpty(text))
		{
			try
			{
				NoteImpl(h.StringId, text);
			}
			catch (Exception ex)
			{
				Cfg.Log("AI note: " + ex.Message);
			}
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void NoteImpl(string id, string text)
	{
		if (AIInfluenceApi.IsReady)
		{
			AIInfluenceApi.Npcs.Initialize("WesterosKings", id);
			AIInfluenceApi.Npcs.AddHistoryNote("WesterosKings", id, text);
		}
	}

	public static void News(Settlement s, string text)
	{
		if (Present && s != null)
		{
			try
			{
				NewsImpl(s.StringId, text);
			}
			catch (Exception ex)
			{
				Cfg.Log("AI news: " + ex.Message);
			}
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void NewsImpl(string sid, string text)
	{
		if (AIInfluenceApi.IsReady)
		{
			AIInfluenceApi.World.ReportLocalNews("WesterosKings", new LocalNewsDraft
			{
				Description = text,
				SettlementId = sid,
				HeroId = Hero.MainHero.StringId
			});
		}
	}

	public static void Regional(Settlement origin, float reach, string text, int max = 8)
	{
		if (!Present || origin == null)
		{
			return;
		}
		foreach (Settlement item in (from x in Settlement.All
			where (x.IsTown || x.IsCastle) && x.GetPosition2D.Distance(origin.GetPosition2D) <= reach && W.IsEssos(x) == W.IsEssos(origin)
			orderby x.GetPosition2D.Distance(origin.GetPosition2D)
			select x).Take(max))
		{
			News(item, text);
		}
	}

	public static bool Approach(Hero h, string situation)
	{
		if (!Present || h == null)
		{
			return false;
		}
		try
		{
			return ApproachImpl(h.StringId, situation);
		}
		catch (Exception ex)
		{
			Cfg.Log("AI approach: " + ex.Message);
			return false;
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static bool ApproachImpl(string id, string sit)
	{
		return AIInfluenceApi.IsReady && AIInfluenceApi.Scene.ApproachPlayer("WesterosKings", id, sit);
	}

	public static void Listen(Hero h)
	{
		ListenTo = ((h == null) ? string.Empty : h.StringId);
		Tuple<string, string> result;
		while (Spoken.TryDequeue(out result))
		{
		}
		if (Present && !_hooked)
		{
			try
			{
				HookImpl();
				_hooked = true;
			}
			catch (Exception ex)
			{
				Cfg.Log("AI listen: " + ex.Message);
			}
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void HookImpl()
	{
		AIInfluenceApi.Events.NpcSpoke += delegate(NpcLine l)
		{
			try
			{
				if (l != null && l.SpeakerId != null)
				{
					if (l.SpeakerId == ListenTo)
					{
						Spoken.Enqueue(Tuple.Create(l.SpeakerId, l.Text ?? string.Empty));
					}
					if (Heard.Count < 200)
					{
						Heard.Enqueue(Tuple.Create(l.SpeakerId, l.Text ?? string.Empty));
					}
				}
			}
			catch
			{
			}
		};
	}

	public static void HearAll()
	{
		if (Present && !_hooked)
		{
			try
			{
				HookImpl();
				_hooked = true;
			}
			catch (Exception ex)
			{
				Cfg.Log("AI listen: " + ex.Message);
			}
		}
	}

	public static bool SayAsPlayer(string text)
	{
		if (!Present || string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		try
		{
			return SayImpl(text.Trim());
		}
		catch (Exception ex)
		{
			Cfg.Log("AI say: " + ex.Message);
			return false;
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static bool SayImpl(string t)
	{
		return AIInfluenceApi.IsReady && AIInfluenceApi.Scene.SubmitPlayerLine("WesterosKings", t);
	}

	public static bool NpcTalk(Hero a, Hero b, string purpose)
	{
		if (!Present || a == null || b == null)
		{
			return false;
		}
		try
		{
			return TalkImpl(a.StringId, b.StringId, purpose);
		}
		catch (Exception ex)
		{
			Cfg.Log("AI talk: " + ex.Message);
			return false;
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static bool TalkImpl(string a, string b, string p)
	{
		return AIInfluenceApi.IsReady && AIInfluenceApi.Scene.StartNpcTalk("WesterosKings", a, b, p);
	}
}
internal static class AII
{
	public static void Publish(string title, string text, IEnumerable<Hero> heroes, Settlement at = null, double reach = 0.0)
	{
		Aii.Regional(at ?? World.Here(), (float)((!(reach > 0.0)) ? ((double)Cfg.S.TaleNotableReach) : reach), text);
	}

	public static void Regional(Settlement origin, double reach, string text, int max = 8)
	{
		Aii.Regional(origin, (float)reach, text, max);
	}

	public static void LocalNews(Settlement s, string text)
	{
		Aii.News(s, text);
	}
}
