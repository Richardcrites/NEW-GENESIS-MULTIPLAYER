using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using AIInfluence.Modding;
using BannerKings.Behaviours.Feasts;
using DeedMend;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Core.ImageIdentifiers;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ObjectSystem;

namespace WesterosKings;

public class Life : Ported
{
	internal class LifePick
	{
		public string Label;

		public string Hint;

		public Func<bool> Can = () => true;

		public Action Do;

		public LifePick(string label, string hint, Action act)
		{
			Label = label;
			Hint = hint;
			Do = act;
		}
	}

	private Hero _dreamFriend;

	private Hero _dreamRival;

	internal int _stress;

	internal double _lifeLast;

	internal double _lifeBattleLast;

	internal double _feastLast;

	internal Dictionary<string, int> _bonds = new Dictionary<string, int>();

	internal Dictionary<string, int> _traitPts = new Dictionary<string, int>();

	internal Dictionary<string, int> _habits = new Dictionary<string, int>();

	internal Dictionary<string, double> _cool = new Dictionary<string, double>();

	internal static readonly Dictionary<string, string[]> TraitWords = new Dictionary<string, string[]>
	{
		{
			"Valor",
			new string[5] { "Craven", "Cautious", "-", "Daring", "Fearless" }
		},
		{
			"Honor",
			new string[5] { "Deceitful", "Devious", "-", "Honest", "Honorable" }
		},
		{
			"Mercy",
			new string[5] { "Sadistic", "Cruel", "-", "Merciful", "Compassionate" }
		},
		{
			"Generosity",
			new string[5] { "Grasping", "Closefisted", "-", "Generous", "Munificent" }
		},
		{
			"Calculating",
			new string[5] { "Impulsive", "Hotheaded", "-", "Calculating", "Cunning" }
		}
	};

	private int _talkDay = -1;

	private int _talkToday;

	private readonly HashSet<string> _talkedToday = new HashSet<string>();

	private readonly Dictionary<string, KeyValuePair<DateTime, int>> _talkRun = new Dictionary<string, KeyValuePair<DateTime, int>>();

	private static bool _moodHooked;

	internal string _uiReturn;

	internal static readonly Regex FxTrait = new Regex("\\b(Valor|Honor|Mercy|Generosity|Calculating)\\s*(\\+\\+\\+|\\+\\+|\\+|---|--|-)(?=[\\s,.;)]|$)");

	internal static readonly Regex GoldIn = new Regex("\\((\\d+) gold\\)");

	public override string Name => "life";

	public static Life I => WkBehavior.Get<Life>();

	private static bool Dayne => Ported._houseName == "Dayne";

	private static Hero KnightOf => (!Ported._isKnight) ? Squire.I.Mentor : null;

	private static string KName
	{
		get
		{
			Hero knightOf = KnightOf;
			return (knightOf == null) ? "the knight you serve" : knightOf.Name.ToString();
		}
	}

	private static bool InDorneNow
	{
		get
		{
			try
			{
				Settlement settlement = Settlement.CurrentSettlement ?? People.NearestTown(MobileParty.MainParty.GetPosition2D);
				return settlement != null && People.RegionOf(settlement) == "dorne";
			}
			catch
			{
				return false;
			}
		}
	}

	private static bool ByTheSea
	{
		get
		{
			try
			{
				return People.NearestTown(MobileParty.MainParty.GetPosition2D)?.HasPort ?? false;
			}
			catch
			{
				return false;
			}
		}
	}

	private bool FoughtLately => Radiant.Now - _lifeBattleLast < 96.0 || HabitLvl("Haunted") >= 2;

	internal string StressWord => (_stress >= 80) ? "at breaking point" : ((_stress >= 60) ? "badly strained" : ((_stress < 35) ? "steady" : "weighed down"));

	public override void Daily()
	{
		LifeDaily();
	}

	public override void Hourly()
	{
		FeastHourly();
	}

	public override void Register()
	{
		CampaignEvents.MapEventEnded.AddNonSerializedListener(this, delegate(MapEvent me)
		{
			if (Ported.NotHunt(me))
			{
				try
				{
					LifeBattle(me);
				}
				catch (Exception ex)
				{
					Cfg.Log("life battle: " + ex.Message);
				}
			}
		});
	}

	public override void Session(CampaignGameStarter st)
	{
		AddUIMenus(st);
		Aii.OnReady.Add(RegisterLifeActions);
		Aii.OnReady.Add(HookMood);
	}

	public override string Notes(Hero h)
	{
		return Ported.Join(LifeNotes(h.StringId), LifeSceneNote(h.StringId));
	}

	public override void OnMission(Mission m)
	{
		LifeScene current = LifeScene.Current;
		if (current != null && !current.Staged)
		{
			m.AddMissionBehavior(new LifeSceneLogic());
		}
	}

	public override object SaveState()
	{
		LifeState lifeState = new LifeState();
		lifeState._stress = _stress;
		lifeState._lifeLast = _lifeLast;
		lifeState._lifeBattleLast = _lifeBattleLast;
		lifeState._feastLast = _feastLast;
		lifeState._bonds = _bonds;
		lifeState._traitPts = _traitPts;
		lifeState._habits = _habits;
		lifeState._cool = _cool;
		return lifeState;
	}

	public override void LoadState(string json)
	{
		if (!string.IsNullOrEmpty(json))
		{
			LifeState lifeState = WkSystem.FromJson<LifeState>(json);
			_stress = lifeState._stress;
			_lifeLast = lifeState._lifeLast;
			_lifeBattleLast = lifeState._lifeBattleLast;
			_feastLast = lifeState._feastLast;
			_bonds = lifeState._bonds ?? new Dictionary<string, int>();
			_traitPts = lifeState._traitPts ?? new Dictionary<string, int>();
			_habits = lifeState._habits ?? new Dictionary<string, int>();
			_cool = lifeState._cool ?? new Dictionary<string, double>();
		}
	}

	private Hero AFriend()
	{
		List<Hero> list = Friends().ToList();
		return (list.Count <= 0) ? null : list[MBRandom.RandomInt(list.Count)];
	}

	private Hero ARival()
	{
		List<Hero> list = Rivals().ToList();
		return (list.Count <= 0) ? null : list[MBRandom.RandomInt(list.Count)];
	}

	private List<DreamDef> Dreams()
	{
		List<DreamDef> list = new List<DreamDef>();
		list.Add(new DreamDef("milkglass", "destiny", () => "a castle of pale stone where the Torrentine meets the sea, and a sword white as milkglass hanging over a hearth, humming as if it knew you", 1.5f, () => Dayne));
		list.Add(new DreamDef("palestone", "destiny", () => "the Palestone Sword at Starfall, white against the stars, and a lady with violet eyes standing at its top, looking out at the sea as though she were waiting for someone - for you", 1.2f, () => Dayne));
		list.Add(new DreamDef("whitecloak", "destiny", () => "a tall knight in a white cloak who sits at the foot of your bed and says nothing, only looks at you a long time, as if he knows your face from somewhere; when you reach for him there is only starlight", 1.4f, () => Dayne));
		list.Add(new DreamDef("toj", "destiny", () => "a tower of joy in the red mountains, three white cloaks against seven men, and a woman screaming somewhere above; the tallest of the white knights turns, and he has your eyes", 1.1f, () => Dayne));
		list.Add(new DreamDef("dawn_hand", "destiny", () => "closing your hand around a hilt of pale stone and feeling the blade wake - light pouring out of it like morning over the Summer Sea", 1.1f, () => Dayne));
		list.Add(new DreamDef("starfall_name", "destiny", () => "the hall at Starfall full of Daynes long dead, every one of them turning to look at you as you come in - and none of them unkind", 1f, () => Dayne));
		list.Add(new DreamDef("fallingstar", "destiny", () => "a star falling into the sea where the Torrentine runs out, and a king of the first men pulling a sword from its heart"));
		list.Add(new DreamDef("host", "destiny", () => "riding at the head of a host under a falling star, every man behind you calling a name that isn't yours", 0.9f));
		list.Add(new DreamDef("morning", "destiny", () => "the whole of Westeros at dawn seen from a great height, and a voice saying that a sword is only as true as the hand that holds it", 0.8f));
		list.Add(new DreamDef("knight_fall", "people", () => KName + " unhorsed in some battle and you unable to reach him through the press, though you run and run", 1.2f, () => KnightOf != null));
		list.Add(new DreamDef("knight_dub", "people", () => KName + " standing over you in a sept full of light, laying a sword on your shoulder - and the words won't come from his mouth however long you wait", 1.4f, () => KnightOf != null));
		list.Add(new DreamDef("knight_young", "people", () => KName + " as a boy your age, squiring for a knight you never knew, getting everything wrong just as you do", 0.8f, () => KnightOf != null));
		list.Add(new DreamDef("friend_danger", "people", delegate
		{
			_dreamFriend = AFriend();
			return ((_dreamFriend == null) ? "a friend" : _dreamFriend.Name.ToString()) + " calling for you from the bottom of a well, and the rope too short however much of it you pay out";
		}, 1f, () => Friends().Any()));
		list.Add(new DreamDef("friend_feast", "sweet", delegate
		{
			_dreamFriend = AFriend();
			return "a long table under the stars, laughing with " + ((_dreamFriend == null) ? "your friends" : _dreamFriend.Name.ToString()) + " until your sides hurt, though you can't remember the joke when you wake";
		}, 1f, () => Friends().Any()));
		list.Add(new DreamDef("rival", "people", delegate
		{
			_dreamRival = ARival();
			return ((_dreamRival == null) ? "your rival" : _dreamRival.Name.ToString()) + " wearing your cloak and your colours in the lists, and the crowd cheering your name for him";
		}, 1f, () => Rivals().Any()));
		list.Add(new DreamDef("battle_again", "nightmare", () => "the last fight again - but this time your arm is slow as honey and the man in front of you has no face", 1.6f, () => FoughtLately));
		list.Add(new DreamDef("dead_march", "nightmare", () => "the men who fell in your last battle marching beside the column, keeping step, asking you where you are taking them", 1.3f, () => FoughtLately));
		list.Add(new DreamDef("trident", "nightmare", () => "the Trident running red, rubies glittering in the shallows, and a prince in black armour lying face down in the water", 0.8f));
		list.Add(new DreamDef("burning", "nightmare", () => "a village burning and a child holding out a doll to you through the smoke, and your horse will not go forward", 1f, () => FoughtLately || _stress >= 40));
		list.Add(new DreamDef("drowning", "nightmare", () => "your armour dragging you down through green water, and above you, a long way up, the shape of a boat that does not turn back"));
		list.Add(new DreamDef("teeth", "nightmare", () => "your teeth falling out one by one into your hand while a hall full of lords watches and says nothing", 0.7f, () => _stress >= 30));
		list.Add(new DreamDef("chase", "nightmare", () => "running through the corridors of a castle you don't know, something behind you that you never quite see", 0.8f, () => _stress >= 30));
		list.Add(new DreamDef("craven", "nightmare", () => "turning your horse and running from a fight while everyone you know watches - and the relief of it, which is worse", 0.8f, () => _stress >= 35));
		list.Add(new DreamDef("warrior", "faith", () => "the Warrior standing in a field of broken swords, holding his own out to you hilt first"));
		list.Add(new DreamDef("mother", "faith", () => "the Mother bending over you as if you were a child with a fever, cooling your brow, and you weep without knowing why", 1f, () => _stress >= 25));
		list.Add(new DreamDef("stranger", "faith", () => "the Stranger standing at the foot of your bed, half his face in shadow, waiting with a patience that frightens you more than any blade", 0.9f, () => _stress >= 40 || FoughtLately));
		list.Add(new DreamDef("smith", "faith", () => "the Smith at his forge, beating a broken sword whole again with slow, patient blows, and nodding to you as if to say: you too", 0.8f));
		list.Add(new DreamDef("crone", "faith", () => "the Crone holding up her lamp in a dark wood, showing you three roads, and on one of them your own footprints, already made", 0.8f));
		list.Add(new DreamDef("maiden", "faith", () => "the Maiden walking through an orchard in blossom, a girl you once knew walking beside her who smiles at you and is gone", 0.7f));
		list.Add(new DreamDef("oranges", "sweet", () => "the smell of blood oranges and the sound of children splashing in the pools of the Water Gardens, and someone calling you in to supper", 1.2f, () => InDorneNow || Dayne));
		list.Add(new DreamDef("desert", "sweet", () => "riding a sand steed across the deep desert under more stars than there are men in the world, and not being afraid of anything", 1f, () => InDorneNow));
		list.Add(new DreamDef("sea", "sweet", () => "a little boat on the Summer Sea, the water so clear you can see the fish turning below, and nowhere at all you have to be", 1f, () => ByTheSea || Dayne));
		list.Add(new DreamDef("mother_lap", "sweet", () => "being very small, your head in a woman's lap, a voice singing a song you don't know the words of but know by heart"));
		list.Add(new DreamDef("lists_win", "sweet", () => "the lists at some great tourney, your lance striking true, the crowd on its feet - and a crown of flowers in your hand to give to someone", 1.1f, () => !Ported._isKnight || Radiant.I.Renowned));
		list.Add(new DreamDef("bed", "sweet", () => "a feather bed in a castle with the shutters open on the morning and nothing, nothing at all, to be done today", 1f, () => _stress >= 30));
		list.Add(new DreamDef("horse", "sweet", () => "the horse you rode as a boy, nosing at your pockets for an apple, its breath warm on your neck", 0.8f));
		list.Add(new DreamDef("comet", "omen", () => "a comet the colour of blood across the whole sky, and every man in Westeros looking up at it and seeing a different thing", 1.2f));
		list.Add(new DreamDef("winter", "omen", () => "snow falling on Sunspear, white on the red stone, and the people standing in the streets with their hands held out to catch it, afraid", 0.9f));
		list.Add(new DreamDef("dragons", "omen", () => "three shadows crossing the moon, too big for birds, and somewhere far in the east a woman laughing", 0.8f));
		list.Add(new DreamDef("raven", "omen", () => "a white raven landing on your saddle and saying, in a voice like an old maester's, a word you can't remember when you wake", 0.8f));
		list.Add(new DreamDef("wall", "omen", () => "a wall of ice at the end of the world and something cold and blue-eyed looking back at you through it", 0.6f));
		return list;
	}

	internal void Dream()
	{
		Used("dream");
		List<DreamDef> list = Dreams().Where(delegate(DreamDef d)
		{
			try
			{
				return d.When() && Cool("dream_" + d.Id, 2016.0);
			}
			catch
			{
				return false;
			}
		}).ToList();
		if (list.Count == 0)
		{
			list = Dreams().Where(delegate(DreamDef d)
			{
				try
				{
					return d.When();
				}
				catch
				{
					return false;
				}
			}).ToList();
		}
		if (list.Count == 0)
		{
			return;
		}
		Func<DreamDef, float> func = (DreamDef d) => d.W * ((d.Kind == "nightmare") ? ((_stress >= 50) ? 2.5f : ((_stress < 25) ? 0.7f : 1.5f)) : ((!(d.Kind == "sweet")) ? 1f : ((_stress < 50) ? 1.2f : 0.6f)));
		float num = list.Sum(func);
		float num2 = MBRandom.RandomFloat * num;
		DreamDef dreamDef = list[list.Count - 1];
		foreach (DreamDef item in list)
		{
			if ((num2 -= func(item)) <= 0f)
			{
				dreamDef = item;
				break;
			}
		}
		Used("dream_" + dreamDef.Id);
		_dreamFriend = (_dreamRival = null);
		string text = dreamDef.Text();
		Cfg.Log("Dream: " + dreamDef.Id + " (" + dreamDef.Kind + ")");
		ShowDream(dreamDef, text);
	}

	private Hero Confidant()
	{
		List<Hero> list = Companions().Concat(Near(lordsOnly: false)).Distinct().ToList();
		Hero knightOf = KnightOf;
		if (knightOf != null && list.Contains(knightOf))
		{
			return knightOf;
		}
		List<Hero> list2 = list.Where(IsFriend).ToList();
		if (list2.Count > 0)
		{
			return list2[MBRandom.RandomInt(list2.Count)];
		}
		List<Hero> list3 = list.Where((Hero h) => Companions().Contains(h) && h.GetRelationWithPlayer() >= 5f).ToList();
		return (list3.Count <= 0) ? null : list3[MBRandom.RandomInt(list3.Count)];
	}

	private void Tell(Hero h, string dream, int ease)
	{
		Stress(-ease);
		Bond(h, 1);
		Rel(h, 1);
		Aii.Note(h, string.Concat(Hero.MainHero.Name, " told you of a dream they had: ", dream, ". You may speak of it with them - what you make of it is yours."));
		World.Remember(string.Concat(Hero.MainHero.Name, " told ", h.Name, " of a dream: ", dream, "."), new Hero[1] { h });
	}

	private void ShowDream(DreamDef d, string text)
	{
		Hero who = Confidant();
		Hero me = Hero.MainHero;
		string text2 = ((d.Kind == "nightmare") ? "You wake drenched and shaking. You dreamed of " : ((!(d.Kind == "sweet")) ? "You wake before dawn with your heart pounding. You dreamed of " : "You wake smiling, and lie still to keep it. You dreamed of "));
		List<LifePick> list = new List<LifePick>();
		if (who != null)
		{
			list.Add(new LifePick(string.Concat("Tell ", who.Name, " about it"), ((!(d.Kind == "nightmare")) ? "Stress -, " : "Stress --, ") + "they'll remember it", delegate
			{
				Tell(who, text, (!(d.Kind == "nightmare")) ? 5 : 10);
			}));
		}
		string kind = d.Kind;
		switch (kind)
		{
		case "destiny":
			list.Add(new LifePick("It's a sign of what you're meant for", "Valor +, stress -", delegate
			{
				TraitPts("Valor", 15);
				Stress(-5);
				World.Remember(string.Concat(me.Name, " spoke of a dream: ", text, "."), Companions());
			}));
			list.Add(new LifePick("Go to the sept and ask what it means", "Honor +, stress -", delegate
			{
				TraitPts("Honor", 5);
				Stress(-8);
			}));
			list.Add(new LifePick("Push it away - dreams are nothing", "Calculating +", delegate
			{
				TraitPts("Calculating", 10);
				Stress(3);
			}));
			list.Add(new LifePick("Tell no one", "It stays with you", delegate
			{
				Habit("Melancholy", 1);
				Stress(3);
			}));
			break;
		case "nightmare":
			list.Add(new LifePick("Pray until it passes", "Stress -, Honor +", delegate
			{
				Stress(-6);
				TraitPts("Honor", 5);
			}));
			list.Add(new LifePick("Walk the camp until dawn", "Athletics xp, it fades", delegate
			{
				Stress(-2);
				me.AddSkillXp(DefaultSkills.Athletics, 120f);
			}));
			list.Add(new LifePick("A cup to put you back to sleep", "Stress --, the habit grows", delegate
			{
				Stress(-10);
				Habit("Drinker", 1);
			}));
			list.Add(new LifePick("Lie awake with it", "Stress +", delegate
			{
				Stress(6);
				if (FoughtLately)
				{
					Habit("Haunted", 1);
				}
			}));
			break;
		case "sweet":
			list.Add(new LifePick("Hold on to it all day", "Stress --", delegate
			{
				Stress(-10);
			}));
			list.Add(new LifePick("Write it down before it's gone", "Stress -, Charm xp", delegate
			{
				Stress(-6);
				me.AddSkillXp(DefaultSkills.Charm, 80f);
			}));
			list.Add(new LifePick("It aches to wake from it", "Stress -, a melancholy", delegate
			{
				Stress(-3);
				Habit("Melancholy", 1);
			}));
			break;
		case "faith":
			list.Add(new LifePick("Light a candle to the Seven", "Stress --, Honor +", delegate
			{
				Stress(-10);
				TraitPts("Honor", 10);
			}));
			list.Add(new LifePick("Take it as the gods' charge to you", "Valor +, Mercy +", delegate
			{
				TraitPts("Valor", 10);
				TraitPts("Mercy", 10);
				Stress(-4);
			}));
			list.Add(new LifePick("You are not a septon - get up", "Calculating +", delegate
			{
				TraitPts("Calculating", 10);
			}));
			break;
		case "omen":
			list.Add(new LifePick("Tell the men it means good fortune", "Charm xp, Calculating +", delegate
			{
				me.AddSkillXp(DefaultSkills.Charm, 150f);
				TraitPts("Calculating", 10);
				World.I.Tell("speaks of a dream that bodes good fortune", 0);
			}));
			list.Add(new LifePick("Ask a maester what the stars say", "Calm", delegate
			{
				Stress(-4);
				me.AddSkillXp(DefaultSkills.Engineering, 60f);
			}));
			list.Add(new LifePick("Let it unsettle you", "Stress +", delegate
			{
				Stress(8);
			}));
			break;
		default:
		{
			Hero f = _dreamFriend;
			Hero dreamRival = _dreamRival;
			if (f != null)
			{
				list.Add(new LifePick(string.Concat("Seek out ", f.Name, " today"), "Friendship, stress -", delegate
				{
					Bond(f, 1);
					Rel(f, 2);
					Stress(-6);
					Aii.Note(f, string.Concat(Hero.MainHero.Name, " dreamed you were in danger and sought you out the next day to be sure you were well."));
				}));
			}
			if (dreamRival != null)
			{
				list.Add(new LifePick("Let it harden your resolve against " + dreamRival.Name, "Valor +, Calculating +", delegate
				{
					TraitPts("Valor", 10);
					TraitPts("Calculating", 5);
				}));
			}
			if (d.Id.StartsWith("knight_") && KnightOf != null)
			{
				list.Add(new LifePick("Serve him better today", "Honor +, he notices", delegate
				{
					TraitPts("Honor", 10);
					Rel(KnightOf, 2);
					Stress(-4);
				}));
			}
			list.Add(new LifePick("Shake it off", "Calculating +", delegate
			{
				TraitPts("Calculating", 5);
			}));
			list.Add(new LifePick("It stays with you", "Stress +", delegate
			{
				Stress(4);
			}));
			break;
		}
		}
		Choose((!(d.Kind == "nightmare")) ? "A dream" : "A nightmare", text2 + text + ".", list);
	}

	internal static List<string> Pack(Dictionary<string, int> d)
	{
		return (d ?? new Dictionary<string, int>()).Select((KeyValuePair<string, int> kv) => kv.Key + "=" + kv.Value).ToList();
	}

	internal static Dictionary<string, int> Unpack(List<string> l)
	{
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		foreach (string item in l ?? new List<string>())
		{
			int num = item.IndexOf('=');
			if (num > 0 && int.TryParse(item.Substring(num + 1), out var result))
			{
				dictionary[item.Substring(0, num)] = result;
			}
		}
		return dictionary;
	}

	internal void Choose(string title, string text, List<LifePick> picks)
	{
		picks = picks.Where((LifePick x) => x != null).ToList();
		List<InquiryElement> els = picks.Select(delegate(LifePick p, int i)
		{
			bool flag = true;
			try
			{
				flag = p.Can();
			}
			catch
			{
			}
			return new InquiryElement(i, p.Label, null, flag, ((!flag) ? WhyNot(p) : string.Empty) + Fx(p.Hint));
		}).ToList();
		text += "\n\n(Hover over a choice to see what it may lead to.)";
		Later.Run(delegate
		{
			Pace.Multi(new MultiSelectionInquiryData(title, text, els, isExitShown: false, 1, 1, "Choose", null, delegate(List<InquiryElement> sel)
			{
				try
				{
					if (sel != null && sel.Count > 0)
					{
						LifePick p2 = picks[(int)sel[0].Identifier];
						Later.Run(delegate
						{
							Ledger.Run(p2.Do);
						});
					}
				}
				catch (Exception ex)
				{
					Cfg.Log("life pick: " + ex);
				}
			}, null, string.Empty), pause: true);
		});
	}

	internal static TraitObject Trait(string n)
	{
		return n switch
		{
			"Valor" => DefaultTraits.Valor, 
			"Honor" => DefaultTraits.Honor, 
			"Mercy" => DefaultTraits.Mercy, 
			"Generosity" => DefaultTraits.Generosity, 
			_ => DefaultTraits.Calculating, 
		};
	}

	internal void TraitPts(string t, int n)
	{
		if (Cfg.S.LifeTraits && n != 0)
		{
			Ledger.Add(t, n);
			_traitPts.TryGetValue(t, out var value);
			value += n;
			TraitObject trait = Trait(t);
			Hero mainHero = Hero.MainHero;
			int traitLevel = mainHero.GetTraitLevel(trait);
			int num = Math.Max(20, Cfg.S.LifeTraitPoints);
			if (value >= num && traitLevel < 2)
			{
				mainHero.SetTraitLevel(trait, traitLevel + 1);
				value -= num;
				Cfg.Say("Your " + t + " grows: " + TraitWords[t][traitLevel + 3] + ".");
				Cfg.Log("Life trait: " + t + " " + traitLevel + " -> " + (traitLevel + 1));
			}
			else if (value <= -num && traitLevel > -2)
			{
				mainHero.SetTraitLevel(trait, traitLevel - 1);
				value += num;
				Cfg.Say("Your " + t + " slips: " + TraitWords[t][traitLevel + 1] + ".");
				Cfg.Log("Life trait: " + t + " " + traitLevel + " -> " + (traitLevel - 1));
			}
			_traitPts[t] = Math.Max(-num, Math.Min(num, value));
		}
	}

	internal void Against(string t, int dir, int stress)
	{
		int traitLevel = Hero.MainHero.GetTraitLevel(Trait(t));
		if (traitLevel != 0 && Math.Sign(traitLevel) != Math.Sign(dir))
		{
			Stress(stress * Math.Abs(traitLevel));
		}
	}

	internal void Stress(int n)
	{
		int stress = _stress;
		_stress = Math.Max(0, Math.Min(100, _stress + n));
		Ledger.Add("stress", _stress - stress);
		if (n != 0)
		{
			Cfg.Log("Stress " + stress + " -> " + _stress);
		}
		if (_stress >= 60 && stress < 60)
		{
			Cfg.Say("The weight is on you. (Stress " + _stress + ")");
		}
	}

	internal void Habit(string h, int n)
	{
		_habits.TryGetValue(h, out var value);
		int num = value;
		value = Math.Max(0, Math.Min(6, value + n));
		_habits[h] = value;
		if (value == 3 && n > 0)
		{
			Cfg.Say("It's becoming a habit: " + HabitWord(h) + ".");
		}
		if (num < 4 && value >= 4)
		{
			if (h == "Drinker")
			{
				World.I.Tell("drinks themselves senseless in every inn on the road", -1);
			}
			else if (h == "Wrathful")
			{
				World.I.Tell("flies into a rage at the smallest slight", -1);
			}
		}
	}

	internal int HabitLvl(string h)
	{
		_habits.TryGetValue(h, out var value);
		return value;
	}

	internal static string HabitWord(string h)
	{
		return h switch
		{
			"Drinker" => "you drink to forget", 
			"Haunted" => "the dead follow you into sleep", 
			"Wrathful" => "your temper is a known thing", 
			_ => "a darkness sits on you", 
		};
	}

	internal void Bond(Hero h, int n)
	{
		if (h != null && h != Hero.MainHero)
		{
			_bonds.TryGetValue(h.StringId, out var value);
			int num = value;
			value = Math.Max(-10, Math.Min(10, value + n));
			_bonds[h.StringId] = value;
			Ledger.Add("bond:" + h.Name, value - num);
			if (num < Cfg.S.LifeFriendAt && value >= Cfg.S.LifeFriendAt)
			{
				Cfg.Say(string.Concat(h.Name, " is now your friend."));
				World.Remember(string.Concat(h.Name, " and ", Hero.MainHero.Name, " have become friends."), new Hero[1] { h });
				Cfg.Log("Life: friend " + h.Name);
			}
			if (num > -Cfg.S.LifeFriendAt && value <= -Cfg.S.LifeFriendAt)
			{
				Cfg.Say(string.Concat(h.Name, " is now your rival."));
				World.Remember(string.Concat(h.Name, " and ", Hero.MainHero.Name, " are rivals now."), new Hero[1] { h });
				Cfg.Log("Life: rival " + h.Name);
			}
		}
	}

	internal int BondOf(Hero h)
	{
		int value;
		return (h != null && _bonds.TryGetValue(h.StringId, out value)) ? value : 0;
	}

	internal bool IsFriend(Hero h)
	{
		return BondOf(h) >= Cfg.S.LifeFriendAt && h.IsAlive;
	}

	internal bool IsRival(Hero h)
	{
		return BondOf(h) <= -Cfg.S.LifeFriendAt && h.IsAlive;
	}

	internal bool IsNemesis(Hero h)
	{
		return IsRival(h) && h.GetRelationWithPlayer() <= -40f;
	}

	internal IEnumerable<Hero> Friends()
	{
		return from kv in _bonds
			where kv.Value >= Cfg.S.LifeFriendAt
			select Radiant.RH(kv.Key) into h
			where h?.IsAlive ?? false
			select h;
	}

	internal IEnumerable<Hero> Rivals()
	{
		return from kv in _bonds
			where kv.Value <= -Cfg.S.LifeFriendAt
			select Radiant.RH(kv.Key) into h
			where h?.IsAlive ?? false
			select h;
	}

	internal static void Rel(Hero h, int n)
	{
		if (h != null && h != Hero.MainHero && n != 0)
		{
			try
			{
				ChangeRelationAction.ApplyPlayerRelation(h, n, affectRelatives: true, !Ledger.On);
				Ledger.Add("rel:" + h.Name, n);
			}
			catch
			{
			}
		}
	}

	internal bool Cool(string id, double hours)
	{
		if (_cool.TryGetValue(id, out var value) && Radiant.Now - value < hours)
		{
			return false;
		}
		return true;
	}

	internal void Used(string id)
	{
		_cool[id] = Radiant.Now;
	}

	internal static List<Hero> Near(bool lordsOnly)
	{
		List<Hero> list = new List<Hero>();
		Hero me = Hero.MainHero;
		try
		{
			foreach (TroopRosterElement item in MobileParty.MainParty.MemberRoster.GetTroopRoster())
			{
				if (item.Character != null && item.Character.IsHero && item.Character.HeroObject != me)
				{
					list.Add(item.Character.HeroObject);
				}
			}
			if (RotEnlist.IsEnlisted && RotEnlist.EnlistedHero != null)
			{
				list.Add(RotEnlist.EnlistedHero);
			}
			Settlement settlement = Settlement.CurrentSettlement ?? MobileParty.MainParty.CurrentSettlement;
			if (settlement != null)
			{
				list.AddRange(settlement.HeroesWithoutParty);
				foreach (MobileParty party in settlement.Parties)
				{
					if (party.LeaderHero != null)
					{
						list.Add(party.LeaderHero);
					}
				}
			}
		}
		catch
		{
		}
		return list.Where((Hero h) => h != null && h != me && h.IsAlive && !h.IsChild && (!lordsOnly || h.IsLord)).Distinct().ToList();
	}

	internal static List<Hero> Companions()
	{
		Hero me = Hero.MainHero;
		List<Hero> list = (from e in MobileParty.MainParty.MemberRoster.GetTroopRoster()
			where e.Character != null && e.Character.IsHero && e.Character.HeroObject != me
			select e.Character.HeroObject).ToList();
		if (RotEnlist.IsEnlisted && RotEnlist.EnlistedHero != null)
		{
			list.Add(RotEnlist.EnlistedHero);
		}
		return list.Where((Hero h) => h?.IsAlive ?? false).Distinct().ToList();
	}

	internal void LifeDaily()
	{
		if (!Cfg.S.LifeEvents)
		{
			return;
		}
		if (_stress > 0 && MBRandom.RandomFloat < 0.5f)
		{
			_stress = Math.Max(0, _stress - 1);
		}
		try
		{
			FriendsDaily();
		}
		catch (Exception ex)
		{
			Cfg.Log("friends daily: " + ex.Message);
		}
		if (Mission.Current != null || MobileParty.MainParty.MapEvent != null)
		{
			return;
		}
		if (Cfg.S.LifeMind && Cool("dream", Math.Max(12, Cfg.S.DreamEveryHours)) && MBRandom.RandomFloat < Cfg.S.DreamChance)
		{
			try
			{
				Dream();
				return;
			}
			catch (Exception ex2)
			{
				Cfg.Log("dream: " + ex2);
				return;
			}
		}
		if (_lifeLast <= 0.0)
		{
			_lifeLast = Radiant.Now;
		}
		else
		{
			if (Radiant.Now - _lifeLast < (double)(Cfg.S.LifeEveryDays * 24) || MBRandom.RandomFloat > Cfg.S.LifeChance)
			{
				return;
			}
			List<Tuple<Action, float>> list = new List<Tuple<Action, float>>();
			if (Cfg.S.LifeFriends)
			{
				LifeFriendEvents(list);
			}
			if (Cfg.S.LifeMind)
			{
				LifeMindEvents(list);
			}
			People.I.AcqEvents(list);
			if (Cfg.S.LifeFriends || Cfg.S.LifeMind)
			{
				ReliefEvents(list);
			}
			Settlement currentSettlement = Settlement.CurrentSettlement;
			if (Cfg.S.WorldReacts && currentSettlement != null && currentSettlement.IsTown && Cool("song_" + currentSettlement.StringId, 120.0) && World.I.TalesAt(currentSettlement).Any())
			{
				list.Add(Tuple.Create<Action, float>(World.I.SongEvent, 2f));
			}
			if (list.Count == 0)
			{
				return;
			}
			float num = list.Sum((Tuple<Action, float> p) => p.Item2);
			float num2 = MBRandom.RandomFloat * num;
			foreach (Tuple<Action, float> item in list)
			{
				if ((num2 -= item.Item2) <= 0f)
				{
					_lifeLast = Radiant.Now;
					try
					{
						item.Item1();
						break;
					}
					catch (Exception ex3)
					{
						Cfg.Log("life event: " + ex3);
						break;
					}
				}
			}
		}
	}

	internal void LifeFriendEvents(List<Tuple<Action, float>> pool)
	{
		Hero mainHero = Hero.MainHero;
		List<Hero> comps = Companions();
		List<Hero> fire = comps.Where((Hero h) => h.GetRelationWithPlayer() >= 0f).ToList();
		if (fire.Count > 0 && Cool("fireside", 96.0) && RestPlace() != null)
		{
			pool.Add(Tuple.Create<Action, float>(delegate
			{
				Fireside(fire[MBRandom.RandomInt(fire.Count)]);
			}, 3f));
		}
		List<Hero> proud = (from h in Near(lordsOnly: true)
			where h.GetRelationWithPlayer() < 15f && !IsFriend(h) && h.GetTraitLevel(DefaultTraits.Mercy) <= 0
			select h).ToList();
		if (proud.Count > 0 && Cool("slight", 120.0))
		{
			pool.Add(Tuple.Create<Action, float>(delegate
			{
				Slight(proud[MBRandom.RandomInt(proud.Count)]);
			}, 2f));
		}
		List<Hero> rivals = Rivals().ToList();
		if (rivals.Count > 0 && Cool("slander", 168.0))
		{
			pool.Add(Tuple.Create<Action, float>(delegate
			{
				Slander(rivals[MBRandom.RandomInt(rivals.Count)]);
			}, 2f));
		}
		List<Hero> askers = (from h in Friends().Concat(comps)
			where h.Gold < 2000 && h.GetRelationWithPlayer() >= 10f
			select h).Distinct().ToList();
		if (askers.Count > 0 && mainHero.Gold >= 600 && Cool("loan", 240.0))
		{
			pool.Add(Tuple.Create<Action, float>(delegate
			{
				Loan(askers[MBRandom.RandomInt(askers.Count)]);
			}, 1f));
		}
		List<Hero> low = (from h in Friends()
			where comps.Contains(h)
			select h).ToList();
		if (low.Count > 0 && Cool("lowfriend", 240.0))
		{
			pool.Add(Tuple.Create<Action, float>(delegate
			{
				FriendLow(low[MBRandom.RandomInt(low.Count)]);
			}, 1f));
		}
	}

	internal string RestPlace()
	{
		MobileParty mobileParty = ((!RotEnlist.IsEnlisted || RotEnlist.EnlistedHero == null || RotEnlist.EnlistedHero.PartyBelongedTo == null) ? MobileParty.MainParty : RotEnlist.EnlistedHero.PartyBelongedTo);
		if (mobileParty == null)
		{
			return null;
		}
		Settlement settlement = mobileParty.CurrentSettlement ?? MobileParty.MainParty.CurrentSettlement;
		if (settlement != null)
		{
			return (!settlement.IsVillage) ? "town" : "village";
		}
		if (RotEnlist.IsEnlisted && KnightRoad.IsCamped(RotEnlist.EnlistedHero))
		{
			return "camp";
		}
		if (!mobileParty.IsMoving && CampaignTime.Now.IsNightTime)
		{
			return "camp";
		}
		return null;
	}

	internal void Fireside(Hero h)
	{
		string text = RestPlace();
		if (text == null)
		{
			return;
		}
		Used("fireside");
		string[] array = new string[6] { "the first man he ever killed", "a girl he left behind", "his father, and how they parted", "a battle he still dreams of", "what he means to do when the fighting's done", "a debt he can never repay" };
		string w = array[MBRandom.RandomInt(array.Length)];
		string text2 = ((text == "camp") ? "It is night and the camp has gone quiet. You sit down by the embers beside" : ((!(text == "village")) ? "It is late in a quiet corner of the inn, by the hearth. You sit down beside" : "It is late in the village alehouse and the fire has burned low. You sit down by it beside"));
		string where = ((!(text == "camp")) ? "tavern" : "camp");
		string text3 = ((!(text == "camp")) ? "The common room has emptied out. " : "The camp has gone quiet. ");
		StageOrChoose("fireside", h, where, string.Concat(text2, " ", Hero.MainHero.Name, " and, unasked, start talking about ", w, ". Tell it as yourself; see whether they listen, open up in turn, make light of it, or turn in."), "By the fire", string.Concat(text3, h.Name, " sits with you by the embers and, unasked, starts talking - about ", w, "."), new List<LifePick>
		{
			new LifePick("Listen, and say little", "Mercy +, friendship", delegate
			{
				TraitPts("Mercy", 15);
				Bond(h, 2);
				Rel(h, 3);
				Stress(-3);
				World.Remember(string.Concat(Hero.MainHero.Name, " sat with ", h.Name, " by the fire and listened while he spoke of ", w, "."), new Hero[1] { h });
			}),
			new LifePick("Tell him something of your own", "Honor +, friendship ++ (you open up)", delegate
			{
				TraitPts("Honor", 10);
				Bond(h, 3);
				Rel(h, 5);
				Stress(-6);
				World.Remember(string.Concat(Hero.MainHero.Name, " and ", h.Name, " talked long by the fire; he spoke of ", w, ", and ", Hero.MainHero.Name, " shared something of their own."), new Hero[1] { h });
			}),
			new LifePick("Make a jest of it", "Calculating -, he may not thank you", delegate
			{
				TraitPts("Calculating", -10);
				if (MBRandom.RandomFloat < 0.5f)
				{
					Bond(h, 1);
					Rel(h, 1);
				}
				else
				{
					Bond(h, -1);
					Rel(h, -2);
				}
			}),
			new LifePick("Turn in early", "Calculating +", delegate
			{
				TraitPts("Calculating", 10);
				Rel(h, -1);
			})
		});
	}

	internal void Slight(Hero h)
	{
		Used("slight");
		string[] array = new string[4] { "asks loudly whose bastard let you in", "remarks that Dornish knights are made for the tourney, not the field", "laughs that your sword must be more ornament than steel", "says he's heard your deeds grow with every telling" };
		string i = array[MBRandom.RandomInt(array.Length)];
		StageOrChoose("slight", h, "hall", string.Concat("You are in a mood to needle ", Hero.MainHero.Name, ". In front of others, you ", i, ". See how they take it - if they demand you take it back, or challenge you to a bout, answer as your nature tells you."), "A slight", string.Concat(h.Name, " ", i, ", and the men around him laugh."), new List<LifePick>
		{
			new LifePick("Laugh it off", "Calculating +, but it rankles (stress)", delegate
			{
				TraitPts("Calculating", 15);
				Stress(6);
				Against("Valor", -1, 4);
			}),
			new LifePick("A cold, cutting answer", "Calculating +, Honor +", delegate
			{
				TraitPts("Calculating", 10);
				TraitPts("Honor", 5);
				Rel(h, -3);
				Bond(h, -1);
				if (MBRandom.RandomFloat < 0.5f)
				{
					Hero.MainHero.AddSkillXp(DefaultSkills.Charm, 150f);
				}
			}),
			new LifePick("Demand he take it back", "Valor +, he'll resent it", delegate
			{
				TraitPts("Valor", 15);
				Rel(h, -6);
				Bond(h, -2);
				World.Remember(string.Concat(Hero.MainHero.Name, " demanded ", h.Name, " take back his words."), new Hero[1] { h });
			}),
			new LifePick("Challenge him to a bout", "Valor ++ - you'll have to back it with steel", delegate
			{
				TraitPts("Valor", 25);
				TraitPts("Calculating", -10);
				Rel(h, -8);
				Bond(h, -3);
				Habit("Wrathful", 1);
				World.Remember(string.Concat(Hero.MainHero.Name, " challenged ", h.Name, " over an insult."), new Hero[1] { h });
				OfferBoutWith(h, string.Concat("You insulted ", Hero.MainHero.Name, " (you ", i, ") and they challenged you over it. Face them."));
			})
		});
	}

	internal void OfferBoutWith(Hero h, string situation)
	{
		if (!Drills.Available || Drills.CanStart() != null)
		{
			Cfg.Say("The bout will have to wait for a better place.");
			return;
		}
		RadScene radScene = new RadScene();
		radScene.Type = "challenge";
		radScene.Mech = "bout";
		radScene.RoadCol = true;
		radScene.VoiceId = h.StringId;
		radScene.ChallengerId = h.StringId;
		radScene.Situation = situation;
		radScene.Hook = h.Name.ToString();
		RadScene current = radScene;
		RadScene.Current = current;
		Later.Run(delegate
		{
			try
			{
				Drills.StartMarch();
			}
			catch (Exception ex)
			{
				Cfg.Log("life bout: " + ex.Message);
				RadScene.Current = null;
			}
		});
	}

	internal void Slander(Hero r)
	{
		Used("slander");
		string[] array = new string[4] { "that you ran at the last fight", "that you bought your spurs", "that you cheat at dice and at the lists", "that no one knows whose son you really are" };
		string text = array[MBRandom.RandomInt(array.Length)];
		Choose("Slander", string.Concat("Word reaches you that your rival ", r.Name, " has been telling anyone who'll listen ", text, "."), new List<LifePick>
		{
			new LifePick("Confront him", "Valor +, the rivalry deepens", delegate
			{
				TraitPts("Valor", 15);
				Rel(r, -8);
				Bond(r, -2);
				World.Remember(string.Concat(Hero.MainHero.Name, " confronted ", r.Name, " over the lies he spreads."), new Hero[1] { r });
			}),
			new LifePick("Let your deeds answer", "Calculating +, but it gnaws at you", delegate
			{
				TraitPts("Calculating", 15);
				Stress(8);
			}),
			new LifePick("Spread a story of your own", "Honor -, Calculating +", delegate
			{
				TraitPts("Honor", -20);
				TraitPts("Calculating", 10);
				Against("Honor", -1, 6);
				Rel(r, -5);
			}),
			new LifePick("Laugh - who believes him?", "Stress eases", delegate
			{
				Stress(-3);
			})
		});
	}

	internal void Loan(Hero h)
	{
		Used("loan");
		int amt = Math.Min(Hero.MainHero.Gold / 3, 300 + MBRandom.RandomInt(900));
		amt = Math.Max(100, amt / 50 * 50);
		StageOrChoose("loan", h, "camp", string.Concat("You are embarrassed: debts have caught up with you, and ", amt, " gold would see you clear. Take ", Hero.MainHero.Name, " aside and ask them for it in your own way, swearing to pay it back."), "A loan", string.Concat(h.Name, " takes you aside, embarrassed. Debts have caught up with him - ", amt, " gold would see him clear. He'll pay it back. He swears it."), new List<LifePick>
		{
			new LifePick("Give it - don't speak of repaying", "Generosity ++, friendship", delegate
			{
				TraitPts("Generosity", 25);
				Hero.MainHero.ChangeHeroGold(-amt);
				h.ChangeHeroGold(amt);
				Rel(h, 8);
				Bond(h, 3);
				World.Remember(string.Concat(Hero.MainHero.Name, " gave ", h.Name, " ", amt, " gold to clear his debts, and would not hear of repayment."), new Hero[1] { h });
			}),
			new LifePick("Lend half", "Generosity +", delegate
			{
				TraitPts("Generosity", 10);
				Hero.MainHero.ChangeHeroGold(-amt / 2);
				h.ChangeHeroGold(amt / 2);
				Rel(h, 3);
				Bond(h, 1);
			}),
			new LifePick("Refuse", "Generosity -", delegate
			{
				TraitPts("Generosity", -15);
				Against("Generosity", 1, 5);
				Rel(h, -4);
				Bond(h, -1);
				World.Remember(string.Concat(Hero.MainHero.Name, " refused ", h.Name, " a loan."), new Hero[1] { h });
			})
		});
	}

	internal void FriendLow(Hero h)
	{
		Used("lowfriend");
		StageOrChoose("lowfriend", h, "camp", string.Concat("You have been in a dark mood for days, eating little and drinking more. ", Hero.MainHero.Name, ", your friend, comes to you. Let them see it; say as much or as little as you would."), "A friend in low spirits", string.Concat("Your friend ", h.Name, " has been quiet for days - eating little, drinking more."), new List<LifePick>
		{
			new LifePick("Sit with him until he talks", "Mercy +, both of you lighter", delegate
			{
				TraitPts("Mercy", 15);
				Rel(h, 5);
				Bond(h, 1);
				Stress(-5);
				World.Remember(string.Concat(Hero.MainHero.Name, " sat with ", h.Name, " through a dark mood."), new Hero[1] { h });
			}),
			new LifePick("Drag him to the training yard", "Valor +, sweat it out", delegate
			{
				TraitPts("Valor", 10);
				Rel(h, 2);
				Hero.MainHero.AddSkillXp(DefaultSkills.OneHanded, 150f);
			}),
			new LifePick("Leave him be", "Calculating +", delegate
			{
				TraitPts("Calculating", 10);
				Rel(h, -2);
			})
		});
	}

	internal void LifeMindEvents(List<Tuple<Action, float>> pool)
	{
		if (_stress >= 60 && Cool("break", 72.0))
		{
			pool.Add(Tuple.Create<Action, float>(Breaking, 4f));
		}
		else if (_stress >= 30 && Cool("cope", 96.0))
		{
			pool.Add(Tuple.Create<Action, float>(Cope, 2f));
		}
		if (Cool("omen", 480.0))
		{
			pool.Add(Tuple.Create<Action, float>(Omen, 0.5f));
		}
		if (HabitLvl("Drinker") >= 3 && Cool("drinker", 168.0))
		{
			pool.Add(Tuple.Create<Action, float>(DrinkerMorning, 1.5f));
		}
		if (HabitLvl("Haunted") >= 3 && Cool("haunted", 168.0))
		{
			pool.Add(Tuple.Create<Action, float>(HauntedNight, 1.5f));
		}
		if (Cool("fever", 720.0) && MBRandom.RandomFloat < 0.3f)
		{
			pool.Add(Tuple.Create<Action, float>(delegate
			{
				Fever(fromWound: false);
			}, 0.4f));
		}
	}

	internal void LifeBattle(MapEvent me)
	{
		if (!Cfg.S.LifeEvents || !Cfg.S.LifeMind || me == null || !me.IsPlayerMapEvent || !me.HasWinner)
		{
			return;
		}
		MapEventSide mapEventSide = me.GetMapEventSide(me.PlayerSide);
		int lost = 0;
		try
		{
			lost = ((mapEventSide != null) ? Math.Max(0, mapEventSide.HealthyTroopCountAtMapEventStart - mapEventSide.GetTotalHealthyTroopCountOfSide()) : 0);
		}
		catch
		{
		}
		bool won = me.WinningSide == me.PlayerSide;
		int n = 4 + Math.Min(14, lost / 3) + ((!won) ? 10 : 0) - ((Hero.MainHero.GetTraitLevel(DefaultTraits.Valor) > 0) ? 2 : 0);
		Stress(n);
		bool flag = Hero.MainHero.IsWounded || (float)Hero.MainHero.HitPoints < (float)Hero.MainHero.MaxHitPoints * 0.5f;
		if (Radiant.Now - _lifeBattleLast < 18.0)
		{
			return;
		}
		if (flag && MBRandom.RandomFloat < Cfg.S.LifeWoundChance)
		{
			_lifeBattleLast = Radiant.Now;
			Later.Run(delegate
			{
				Later.Run(Festering);
			});
		}
		else
		{
			if ((lost < 10 && won) || !(MBRandom.RandomFloat < 0.45f))
			{
				return;
			}
			_lifeBattleLast = Radiant.Now;
			Later.Run(delegate
			{
				Later.Run(delegate
				{
					Sleepless(lost, won);
				});
			});
		}
	}

	internal void Sleepless(int lost, bool won)
	{
		Choose("No sleep", ((!won) ? "You lost. " : "You won. ") + ((lost <= 0) ? string.Empty : (lost + " of yours won't see the morning. ")) + "Sleep won't come; every time you close your eyes you're back in it.", new List<LifePick>
		{
			new LifePick("Pray to the Seven", "Stress --", delegate
			{
				Stress(-12);
				TraitPts("Calculating", 5);
			}),
			new LifePick("Drink until it stops", "Stress ---, but it becomes a habit", delegate
			{
				Stress(-20);
				Habit("Drinker", 1);
				Hero.MainHero.ChangeHeroGold(-20);
				TraitPts("Calculating", -5);
			}),
			new LifePick("Train until you drop", "Stress -, One Handed xp", delegate
			{
				Stress(-8);
				Hero.MainHero.AddSkillXp(DefaultSkills.OneHanded, 250f);
				Hero.MainHero.AddSkillXp(DefaultSkills.Athletics, 150f);
			}),
			new LifePick("Walk among the wounded", "Mercy +, Leadership xp, but the faces stay with you", delegate
			{
				TraitPts("Mercy", 15);
				Hero.MainHero.AddSkillXp(DefaultSkills.Leadership, 200f);
				Habit("Haunted", 1);
				Stress(-4);
			})
		});
	}

	internal void Festering()
	{
		Hero me = Hero.MainHero;
		string who = Sickness.I.HealerHere();
		bool own = Company.I.Officer("physician") != null;
		Choose("The wound festers", "The cut you took has gone hot and angry, and it stinks. Men have died of less.", new List<LifePick>
		{
			new LifePick((!own) ? ("Pay " + who + " (300 gold)") : ("Let " + who + " see to it"), "Safest", delegate
			{
				if (own || me.Gold >= 300)
				{
					if (!own)
					{
						me.ChangeHeroGold(-300);
					}
					Cfg.Say(Rewards.Cap(who) + " cleans it and sews it. It'll scar.");
				}
				else
				{
					Cfg.Say("You can't pay - you'll have to bear it.");
					FeverRoll(0.5f);
				}
			})
			{
				Can = () => own || me.Gold >= 300
			},
			new LifePick("Boiling wine, and bite down", "Valor +, it might take", delegate
			{
				TraitPts("Valor", 15);
				me.HitPoints = Math.Max(1, me.HitPoints - 10);
				FeverRoll(0.25f);
			}),
			new LifePick("Ask the septons to pray over it", "Calm, uncertain", delegate
			{
				Stress(-5);
				FeverRoll(0.4f);
			}),
			new LifePick("Ignore it - there's no time", "Valor +, Calculating -, risky", delegate
			{
				TraitPts("Valor", 10);
				TraitPts("Calculating", -10);
				FeverRoll(0.65f);
			})
		});
	}

	internal void FeverRoll(float chance)
	{
		if (MBRandom.RandomFloat < chance)
		{
			Later.Run(delegate
			{
				Fever(fromWound: true);
			});
		}
		else
		{
			Cfg.Say("The wound closes clean.");
		}
	}

	internal void Fever(bool fromWound)
	{
		Used("fever");
		Hero me = Hero.MainHero;
		string text = Sickness.I.HealerHere();
		bool own = Company.I.Officer("physician") != null;
		Choose("Fever", ((!fromWound) ? "A fever takes you on the road. " : "The wound has brought a fever. ") + "You burn and shake, and the world swims.", new List<LifePick>
		{
			new LifePick("Rest, whatever it costs", "You'll be weak, but you'll live", delegate
			{
				me.HitPoints = Math.Max(1, (int)((float)me.MaxHitPoints * 0.3f));
				Stress(-5);
				Cfg.Say("You sweat it out over long days. You're weak as a kitten.");
			}),
			new LifePick("Push on", "Valor +, stress, and the fever may worsen", delegate
			{
				TraitPts("Valor", 15);
				Stress(10);
				me.HitPoints = Math.Max(1, (int)((float)me.MaxHitPoints * ((!(MBRandom.RandomFloat < 0.6f)) ? 0.15f : 0.5f)));
			}),
			new LifePick((!own) ? ("Pay " + text + " (200 gold)") : ("Let " + text + " tend you"), "Quicker", delegate
			{
				if (own || me.Gold >= 200)
				{
					if (!own)
					{
						me.ChangeHeroGold(-200);
					}
					me.HitPoints = Math.Max(me.HitPoints, (int)((float)me.MaxHitPoints * 0.6f));
				}
			})
			{
				Can = () => own || me.Gold >= 200
			}
		});
	}

	internal void Cope()
	{
		Used("cope");
		Hero f = (from h in Friends()
			where Companions().Contains(h) || Near(lordsOnly: false).Contains(h)
			select h).FirstOrDefault();
		List<LifePick> list = new List<LifePick>();
		list.Add(new LifePick("Go to the sept and pray", "Stress --", delegate
		{
			Stress(-15);
			TraitPts("Honor", 5);
		}));
		list.Add(new LifePick("Work it out on the practice dummies", "Stress -, xp", delegate
		{
			Stress(-10);
			Hero.MainHero.AddSkillXp(DefaultSkills.OneHanded, 200f);
		}));
		list.Add(new LifePick("Drink", "Stress ---, the habit grows", delegate
		{
			Stress(-22);
			Habit("Drinker", 1);
		}));
		list.Add(new LifePick("Ride out alone for a day", "Stress -, Riding xp", delegate
		{
			Stress(-10);
			Hero.MainHero.AddSkillXp(DefaultSkills.Riding, 200f);
			Habit("Melancholy", 1);
		}));
		List<LifePick> list2 = list;
		if (f != null)
		{
			list2.Insert(0, new LifePick("Talk to " + f.Name, "Stress ---, friendship", delegate
			{
				Stress(-25);
				Bond(f, 1);
				Rel(f, 2);
				World.Remember(string.Concat(Hero.MainHero.Name, " confided in ", f.Name, " when it all weighed too much."), new Hero[1] { f });
			}));
		}
		Choose("The weight of it", "It's been building - the fighting, the road, the things said and done. You're " + StressWord + ".", list2);
	}

	internal void Breaking()
	{
		Used("break");
		List<Hero> list = (from h in Near(lordsOnly: false)
			where !h.IsChild
			select h).ToList();
		Hero who = ((list.Count <= 0) ? null : list[MBRandom.RandomInt(list.Count)]);
		Choose("Breaking point", "It all comes down on you at once. You can't hold it any longer.", new List<LifePick>
		{
			new LifePick("Rage" + ((who == null) ? string.Empty : (" - at " + who.Name)), "Stress ----, Mercy -, you'll be known for it", delegate
			{
				Stress(-35);
				TraitPts("Mercy", -15);
				Habit("Wrathful", 2);
				if (who != null)
				{
					Rel(who, -10);
					Bond(who, -2);
					World.Remember(string.Concat(Hero.MainHero.Name, " flew into a rage at ", who.Name, " over nothing."), new Hero[1] { who });
				}
			}),
			new LifePick("Drink yourself senseless", "Stress ----, gold, the habit takes hold", delegate
			{
				Stress(-35);
				Habit("Drinker", 2);
				Hero.MainHero.ChangeHeroGold(-Math.Min(Hero.MainHero.Gold, 150));
			}),
			new LifePick("Weep, alone, where no one sees", "Stress ---, a darkness lingers", delegate
			{
				Stress(-30);
				Habit("Melancholy", 2);
			}),
			new LifePick("The training yard until your hands bleed", "Stress ---, xp, Valor +", delegate
			{
				Stress(-28);
				TraitPts("Valor", 10);
				Hero.MainHero.AddSkillXp(DefaultSkills.OneHanded, 400f);
				Hero.MainHero.HitPoints = Math.Max(1, Hero.MainHero.HitPoints - 15);
			})
		});
	}

	internal void DrinkerMorning()
	{
		Used("drinker");
		Choose("The morning after", "You wake with a sour mouth and no memory of the night. Your purse is lighter. People are looking at you oddly.", new List<LifePick>
		{
			new LifePick("Swear off it", "Honor +, stress (it's hard)", delegate
			{
				TraitPts("Honor", 10);
				Habit("Drinker", -2);
				Stress(12);
			}),
			new LifePick("Hair of the dog", "The habit grows", delegate
			{
				Habit("Drinker", 1);
				Stress(-8);
				Hero.MainHero.ChangeHeroGold(-Math.Min(Hero.MainHero.Gold, 60));
			}),
			new LifePick("Ask what you did", "Calculating +", delegate
			{
				TraitPts("Calculating", 10);
				Stress(5);
			})
		});
	}

	internal void HauntedNight()
	{
		Used("haunted");
		Choose("The dead", "They come again in the night - the faces of men you killed, the ones you couldn't save.", new List<LifePick>
		{
			new LifePick("Light a candle for each of them", "Mercy +, it eases", delegate
			{
				TraitPts("Mercy", 10);
				Habit("Haunted", -1);
				Stress(-8);
			}),
			new LifePick("Tell yourself they'd have done the same", "Mercy -, Calculating +", delegate
			{
				TraitPts("Mercy", -10);
				TraitPts("Calculating", 5);
				Habit("Haunted", -1);
			}),
			new LifePick("Lie awake till dawn", "Stress +", delegate
			{
				Stress(10);
			})
		});
	}

	internal void Omen()
	{
		Used("omen");
		string[] array = new string[4] { "a comet the colour of blood hangs in the sky night after night", "a white raven lands on your saddle and will not be shooed", "a two-headed calf is born in the village where you camp", "every candle in the sept gutters out at once as you pass" };
		string text = array[MBRandom.RandomInt(array.Length)];
		Choose("An omen", "The smallfolk are muttering: " + text + ". They look at you as if it's yours.", new List<LifePick>
		{
			new LifePick("Proclaim it a good omen", "Charm xp, Calculating +", delegate
			{
				Hero.MainHero.AddSkillXp(DefaultSkills.Charm, 200f);
				TraitPts("Calculating", 10);
			}),
			new LifePick("Tell them it's nothing", "Honor +", delegate
			{
				TraitPts("Honor", 5);
			}),
			new LifePick("Let it unsettle you", "Stress +", delegate
			{
				Stress(10);
			})
		});
	}

	internal void FeastHourly()
	{
		if (!Cfg.S.LifeEvents || !Cfg.S.LifeFeasts)
		{
			return;
		}
		Settlement s = Settlement.CurrentSettlement;
		if (s == null || !s.IsTown || Mission.Current != null || Radiant.Now - _feastLast < (double)Cfg.S.LifeFeastEveryHours)
		{
			return;
		}
		Hero host = FeastHost(s);
		if (host == null)
		{
			return;
		}
		try
		{
			GameState activeState = Game.Current.GameStateManager.ActiveState;
			if (activeState == null || activeState.GetType().Name != "MapState")
			{
				return;
			}
		}
		catch
		{
			return;
		}
		if (MBRandom.RandomFloat > 0.5f)
		{
			return;
		}
		_feastLast = Radiant.Now;
		if (_stress > 0)
		{
			Stress(-4);
			Cfg.Say("The feast lifts your spirits.");
		}
		List<Hero> guests = (from h in Near(lordsOnly: true)
			where h != host
			select h).ToList();
		List<Action> list = new List<Action>();
		list.Add(delegate
		{
			Seating(host, s);
		});
		List<Action> list2 = list;
		if (Radiant.I.Renowned)
		{
			list2.Add(delegate
			{
				BardSong(host, s);
			});
		}
		if (guests.Count > 0)
		{
			list2.Add(delegate
			{
				DrunkChallenge(guests[MBRandom.RandomInt(guests.Count)], s);
			});
		}
		list2.Add(delegate
		{
			Toast(host, s);
		});
		List<Hero> ladies = (from h in Near(lordsOnly: false)
			where h.IsFemale && !h.IsChild && h.Spouse == null && h.Age >= 18f && h.Age < 40f && (h.IsLord || h.Clan != null)
			select h).ToList();
		if (Hero.MainHero.Spouse == null && !Hero.MainHero.IsFemale && ladies.Count > 0)
		{
			list2.Add(delegate
			{
				LadyBeside(ladies[MBRandom.RandomInt(ladies.Count)], host);
			});
		}
		try
		{
			list2[MBRandom.RandomInt(list2.Count)]();
		}
		catch (Exception ex)
		{
			Cfg.Log("feast event: " + ex);
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Hero FeastHost(Settlement s)
	{
		try
		{
			BKFeastBehavior campaignBehavior = Campaign.Current.GetCampaignBehavior<BKFeastBehavior>();
			if (campaignBehavior == null || !campaignBehavior.IsFeastTown(s))
			{
				return null;
			}
			FieldInfo fieldInfo = AccessTools.Field(typeof(BKFeastBehavior), "feasts");
			IDictionary dictionary = ((!(fieldInfo != null)) ? null : (fieldInfo.GetValue(campaignBehavior) as IDictionary));
			if (dictionary == null || s.Town == null || !dictionary.Contains(s.Town))
			{
				return null;
			}
			return (!(dictionary[s.Town] is Feast feast)) ? null : feast.Host;
		}
		catch (Exception ex)
		{
			Cfg.Log("feast lookup: " + ex.Message);
			return null;
		}
	}

	internal void Seating(Hero host, Settlement s)
	{
		bool flag = host.GetRelationWithPlayer() < 10f && !Ported._isKnight;
		StageOrChoose("seating", host, "hall", string.Concat("You are hosting a feast in your hall at ", s.Name, ". ", Hero.MainHero.Name, " is a guest", (!flag) ? ", seated well up the hall among men of note" : ", seated far below the salt among the hedge knights", ". Greet them as host, and see how they bear their place."), "The feast at " + s.Name, (!flag) ? string.Concat(host.Name, " has you seated well up the hall, among men of note. Eyes follow you as you take your place.") : string.Concat("At ", host.Name, "'s feast you're seated far below the salt, among the hedge knights and the household men."), (!flag) ? new List<LifePick>
		{
			new LifePick("Thank the host gracefully", "Charm xp, relation", delegate
			{
				Hero.MainHero.AddSkillXp(DefaultSkills.Charm, 150f);
				Rel(host, 3);
			}),
			new LifePick("Hold court among the guests", "Charm xp, Calculating +", delegate
			{
				Hero.MainHero.AddSkillXp(DefaultSkills.Charm, 250f);
				TraitPts("Calculating", 10);
			}),
			new LifePick("Eat, drink and say little", "Stress -", delegate
			{
				Stress(-8);
			})
		} : new List<LifePick>
		{
			new LifePick("Swallow your pride", "Calculating +, stress", delegate
			{
				TraitPts("Calculating", 10);
				Stress(5);
			}),
			new LifePick("Make friends with the hedge knights", "Mercy +, Charm xp, a new acquaintance", delegate
			{
				TraitPts("Mercy", 5);
				Hero.MainHero.AddSkillXp(DefaultSkills.Charm, 200f);
				People.I.MakeAcquaintance("knight", s, string.Concat("they shared the low end of the table at ", host.Name, "'s feast in ", s.Name), 2, force: true);
			}),
			new LifePick("Complain to the steward", "Valor +, the host hears of it", delegate
			{
				TraitPts("Valor", 10);
				Rel(host, -5);
			})
		});
	}

	internal void BardSong(Hero host, Settlement s)
	{
		string[] array = new string[4] { "\"The Dornish Star\"", "\"The Bastard of the Morning\"", "\"Ser James and the Broken Men\"", "\"A Knight of the Red Mountains\"" };
		string song = array[MBRandom.RandomInt(array.Length)];
		StageOrChoose("song", host, "hall", string.Concat("At your feast in ", s.Name, " a singer has struck up ", song, " - a song about your guest ", Hero.MainHero.Name, " (", Radiant.I.RenownLine(), ", and rather more besides). Remark on it to them as host, and see how they take the praise."), "A song", "A singer strikes up " + song + " - about you. " + Radiant.I.RenownLine() + ", and rather more besides. The hall turns to look.", new List<LifePick>
		{
			new LifePick("Raise your cup modestly", "Honor +, Charm xp", delegate
			{
				TraitPts("Honor", 5);
				Hero.MainHero.AddSkillXp(DefaultSkills.Charm, 200f);
				World.Remember(string.Concat("A singer at ", host.Name, "'s feast in ", s.Name, " sang ", song, ", about ", Hero.MainHero.Name, "."), Near(lordsOnly: true));
			}),
			new LifePick("Pay him to sing it twice (50 gold)", "Renown, Calculating -", delegate
			{
				Hero.MainHero.ChangeHeroGold(-50);
				try
				{
					GainRenownAction.Apply(Hero.MainHero, 3f);
				}
				catch
				{
				}
				TraitPts("Calculating", -5);
			}),
			new LifePick("Correct the worst lies", "Honor ++", delegate
			{
				TraitPts("Honor", 15);
				Hero.MainHero.AddSkillXp(DefaultSkills.Charm, 100f);
			})
		});
	}

	internal void DrunkChallenge(Hero g, Settlement s)
	{
		StageOrChoose("armwrestle", g, "hall", string.Concat("You are deep in your cups at the feast in ", s.Name, ". You slam your fist on the board and dare ", Hero.MainHero.Name, " to arm-wrestle you for a purse. See if they accept, laugh it off, or refuse."), "A drunken challenge", string.Concat(g.Name, ", deep in his cups, slams his fist on the board and dares you to arm-wrestle him for a purse."), new List<LifePick>
		{
			new LifePick("Accept", "Athletics against his", delegate
			{
				int num = Hero.MainHero.GetSkillValue(DefaultSkills.Athletics) + MBRandom.RandomInt(60);
				int num2 = g.GetSkillValue(DefaultSkills.Athletics) + MBRandom.RandomInt(60);
				bool flag = num >= num2;
				TraitPts("Valor", 5);
				Hero.MainHero.ChangeHeroGold((!flag) ? (-100) : 100);
				Rel(g, (!flag) ? 2 : (-1));
				Bond(g, (!flag) ? 1 : 0);
				Cfg.Say((!flag) ? "He bends your arm back to the board. The hall roars anyway." : "You slam his hand down. The hall roars.");
				World.Remember(string.Concat(Hero.MainHero.Name, (!flag) ? " lost to " : " beat ", g.Name, " at arm-wrestling at the feast in ", s.Name, "."), new Hero[1] { g });
			}),
			new LifePick("Laugh and buy him another cup", "Generosity +, relation", delegate
			{
				TraitPts("Generosity", 5);
				Rel(g, 3);
				Bond(g, 1);
			}),
			new LifePick("Decline coldly", "Calculating +", delegate
			{
				TraitPts("Calculating", 5);
				Rel(g, -2);
			})
		});
	}

	internal void Toast(Hero host, Settlement s)
	{
		StageOrChoose("toast", host, "hall", string.Concat("At your feast in ", s.Name, " you call on ", Hero.MainHero.Name, " to give a toast. Hear what they raise their cup to, and answer it as host."), "A toast", string.Concat(host.Name, " calls on you to give a toast."), new List<LifePick>
		{
			new LifePick("To our host!", "Safe - relation", delegate
			{
				Rel(host, 3);
			}),
			new LifePick("To the fallen", "Mercy +, the hall goes quiet", delegate
			{
				TraitPts("Mercy", 10);
				Hero.MainHero.AddSkillXp(DefaultSkills.Leadership, 150f);
				Stress(-5);
			}),
			new LifePick("A witty one", "Charm check", delegate
			{
				bool flag = Hero.MainHero.GetSkillValue(DefaultSkills.Charm) + MBRandom.RandomInt(80) > 90;
				Hero.MainHero.AddSkillXp(DefaultSkills.Charm, (!flag) ? 100 : 300);
				if (flag)
				{
					Rel(host, 4);
					Cfg.Say("Laughter all down the hall.");
				}
				else
				{
					Stress(5);
					Cfg.Say("A few polite chuckles. Someone coughs.");
				}
			})
		});
	}

	internal void LadyBeside(Hero lady, Hero host)
	{
		StageOrChoose("lady", lady, "hall", string.Concat("At the feast you are seated beside ", Hero.MainHero.Name, ", and you're in no hurry to talk to anyone else. Talk with them as you would - see whether they are warm, merely courteous, or ask you to dance."), "Seated beside you", string.Concat(lady.Name, (lady.Clan == null) ? string.Empty : (" of " + lady.Clan.Name), " is seated beside you, and seems in no hurry to talk to anyone else."), new List<LifePick>
		{
			new LifePick("Talk with her all evening", "Charm xp, she'll remember you", delegate
			{
				Hero.MainHero.AddSkillXp(DefaultSkills.Charm, 250f);
				Rel(lady, 5);
				Bond(lady, 1);
				World.Remember(string.Concat(Hero.MainHero.Name, " sat beside ", lady.Name, " at the feast and talked with her all evening."), new Hero[1] { lady });
			}),
			new LifePick("Be courteous, and no more", "Honor +", delegate
			{
				TraitPts("Honor", 5);
				Rel(lady, 1);
			}),
			new LifePick("Ask her to dance", "Charm check", delegate
			{
				bool flag = Hero.MainHero.GetSkillValue(DefaultSkills.Charm) + MBRandom.RandomInt(80) > 70;
				Rel(lady, (!flag) ? (-1) : 7);
				Hero.MainHero.AddSkillXp(DefaultSkills.Charm, 200f);
				Cfg.Say((!flag) ? "You tread on her feet. Twice." : "She dances well, and laughs easily.");
			})
		});
	}

	internal string LifeNotes(string id)
	{
		if (!Cfg.S.LifeEvents)
		{
			return null;
		}
		Hero mainHero = Hero.MainHero;
		Hero hero = Radiant.RH(id);
		if (hero == null || hero == mainHero)
		{
			return null;
		}
		List<string> list = new List<string>();
		if (IsNemesis(hero))
		{
			list.Add(string.Concat(mainHero.Name, " is your nemesis - you hate them and they hate you."));
		}
		else if (IsRival(hero))
		{
			list.Add(string.Concat(mainHero.Name, " is your rival; there is bad blood between you."));
		}
		else if (IsFriend(hero))
		{
			list.Add(string.Concat(mainHero.Name, " is your friend - you trust them and care what becomes of them."));
		}
		bool flag = IsFriend(hero) || Companions().Contains(hero);
		if (flag && _stress >= 35)
		{
			list.Add(string.Concat("Lately ", mainHero.Name, " seems ", StressWord, " - a friend's warmth, a laugh, an easy evening would do them good, if you're minded to give it."));
		}
		string[] array = new string[4] { "Drinker", "Wrathful", "Haunted", "Melancholy" };
		foreach (string text in array)
		{
			int num = HabitLvl(text);
			if (num >= 4 || (flag && num >= 2))
			{
				list.Add(text switch
				{
					"Drinker" => string.Concat(mainHero.Name, " drinks too much, and people talk of it."), 
					"Wrathful" => string.Concat(mainHero.Name, " has a famous temper."), 
					"Haunted" => string.Concat(mainHero.Name, " sleeps badly and is haunted by the dead."), 
					_ => string.Concat("A melancholy sits on ", mainHero.Name, "."), 
				});
			}
		}
		return (list.Count <= 0) ? null : string.Join(" ", list);
	}

	internal void ShowLife()
	{
		Hero me = Hero.MainHero;
		string text = string.Join(", ", from x in new string[5] { "Valor", "Honor", "Mercy", "Generosity", "Calculating" }.Select(delegate(string n)
			{
				int traitLevel = me.GetTraitLevel(Trait(n));
				return (traitLevel != 0) ? TraitWords[n][traitLevel + 2] : null;
			})
			where x != null
			select x);
		List<string> list = (from kv in _habits
			where kv.Value >= 2
			select kv.Key.ToLowerInvariant() + ((kv.Value < 4) ? string.Empty : " (deep)")).ToList();
		string text2 = "Stress: " + _stress + " (" + StressWord + ")\n" + ((text.Length <= 0) ? string.Empty : ("Nature: " + text + "\n")) + ((list.Count <= 0) ? string.Empty : ("Habits: " + string.Join(", ", list) + "\n")) + "\nFriends: " + ((!Friends().Any()) ? "none yet" : string.Join(", ", from x in Friends()
			select x.Name.ToString())) + "\nRivals: " + ((!Rivals().Any()) ? "none" : string.Join(", ", from x in Rivals()
			select string.Concat(x.Name, (!IsNemesis(x)) ? string.Empty : " (nemesis)"))) + Intrigue.I.ArtifactPage();
		Pace.Inquiry(new InquiryData(me.Name.ToString(), text2, isAffirmativeOptionShown: true, isNegativeOptionShown: false, "Close", null, null, null, string.Empty), pause: true);
	}

	internal void AddLifeMenus(CampaignGameStarter starter)
	{
		string[] array = new string[4] { "town", "castle", "village", "enlistment_wait" };
		foreach (string text in array)
		{
			try
			{
				starter.AddGameMenuOption(text, "wk_life_page", "{=!}Reflect on your life", delegate(MenuCallbackArgs a)
				{
					if (!Cfg.S.LifeEvents)
					{
						return false;
					}
					a.optionLeaveType = GameMenuOption.LeaveType.Manage;
					return true;
				}, delegate
				{
					Later.Run(delegate
					{
						OpenMenu("wk_ui_reflect");
					});
				});
			}
			catch (Exception ex)
			{
				Cfg.Log("life menu (" + text + "): " + ex.Message);
			}
		}
	}

	internal static string Key(string label)
	{
		string text = new string((from c in (label ?? string.Empty).ToLowerInvariant()
			select (!char.IsLetterOrDigit(c)) ? '_' : c).ToArray());
		while (text.Contains("__"))
		{
			text = text.Replace("__", "_");
		}
		text = text.Trim('_');
		return (text.Length <= 32) ? text : text.Substring(0, 32).TrimEnd('_');
	}

	internal void StageOrChoose(string id, Hero h, string where, string situation, string title, string text, List<LifePick> picks)
	{
		if (!Cfg.S.LifeScenes || h == null || SceneFor(where) == null)
		{
			Choose(title, text, picks);
			return;
		}
		LifeScene ls = new LifeScene
		{
			Id = id,
			HeroId = h.StringId,
			Where = SceneFor(where),
			Title = title,
			Text = text,
			Keys = picks.Select((LifePick p) => Key(p.Label)).ToList()
		};
		ls.Apply = delegate(int i)
		{
			if (i >= 0 && i < picks.Count)
			{
				Action d = picks[i].Do;
				Later.Run(delegate
				{
					Ledger.Run(d);
				});
			}
		};
		ls.Fallback = delegate
		{
			Choose(title, text, picks);
		};
		ls.Situation = string.Concat(situation, " Let it play out as a real conversation in your own voice. When it is clear how ", Hero.MainHero.Name, " has responded, use life_moment with the response that fits best: ", string.Join(", ", ls.Keys), ".");
		string place = ((ls.Where == "camp") ? "your camp, by the fire" : ((ls.Where == "lordshall") ? "the hall" : ((!(ls.Where == "tavern")) ? "the square" : "the tavern")));
		Later.Run(delegate
		{
			Pace.Inquiry(new InquiryData(title, string.Concat(text, "\n\n(Play it out in ", place, ", talking with ", h.Name, " - or decide here.)"), isAffirmativeOptionShown: true, isNegativeOptionShown: true, "Play it out", "Decide here", delegate
			{
				LifeScene.Current = ls;
				Later.Run(delegate
				{
					OpenLifeScene(ls);
				});
			}, delegate
			{
				ls.Fallback();
			}, string.Empty), pause: true);
		});
	}

	internal static string SceneFor(string where)
	{
		try
		{
			Settlement currentSettlement = Settlement.CurrentSettlement;
			switch (where)
			{
			case "hall":
				return (currentSettlement == null || (!currentSettlement.IsTown && !currentSettlement.IsCastle)) ? null : "lordshall";
			case "town":
				return (currentSettlement == null || !currentSettlement.IsTown) ? null : "center";
			case "tavern":
				return (currentSettlement == null || !currentSettlement.IsTown) ? null : "tavern";
			default:
				if (currentSettlement == null && Drills.Available && Drills.CanStart() == null)
				{
					return "camp";
				}
				if (currentSettlement != null && currentSettlement.IsTown)
				{
					return "center";
				}
				return null;
			}
		}
		catch
		{
			return null;
		}
	}

	internal static void OpenLifeScene(LifeScene ls)
	{
		try
		{
			if (ls.Where == "camp")
			{
				Drills.StartDrill();
			}
			else
			{
				Radiant.OpenTownPart(ls.Where);
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("life scene open: " + ex.Message);
			LifeScene.Current = null;
			ls.Fallback();
		}
	}

	internal void LifeMoment(string speakerId, string response)
	{
		LifeScene current = LifeScene.Current;
		if (current == null || current.Done || current.HeroId != speakerId)
		{
			return;
		}
		string r = Key(response);
		int num = current.Keys.IndexOf(r);
		if (num < 0)
		{
			num = current.Keys.FindIndex((string k) => k.StartsWith(r) || r.StartsWith(k) || (r.Length > 3 && k.Contains(r)));
		}
		if (num < 0)
		{
			List<string> words = (from w in r.Split('_')
				where w.Length > 3
				select w).ToList();
			num = (from x in current.Keys.Select((string k, int n) => new
				{
					n = n,
					s = words.Count((string w) => k.Contains(w))
				})
				orderby x.s descending
				where x.s > 0
				select x.n).DefaultIfEmpty(-1).First();
		}
		if (num < 0)
		{
			Cfg.Log("Life moment: no match for '" + response + "'");
			return;
		}
		current.Done = true;
		Cfg.Log("Life moment (" + current.Id + "): " + current.Keys[num]);
		current.Apply(num);
	}

	internal string LifeSceneNote(string id)
	{
		LifeScene current = LifeScene.Current;
		return (current == null || !current.Staged || current.Done || !(current.HeroId == id)) ? null : ("Right now: " + current.Situation);
	}

	public static void RegisterLifeActions()
	{
		try
		{
			if (AppDomain.CurrentDomain.GetAssemblies().Any((Assembly a) => a.GetName().Name == "AIInfluence.Modding"))
			{
				LifeActionsImpl();
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("life actions: " + ex.Message);
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void LifeActionsImpl()
	{
		Mender.Register("WesterosKings", new ModAction
		{
			Name = "life_moment",
			Usage = "life_moment:response=<the response that fits best, from the list in your notes>",
			Description = "You are in a personal moment with the player right now (a talk by the fire, a quarrel, a feast). Once it is clear how they have responded to you, record it with the closest response from your notes. Use once.",
			IsAvailable = delegate(PromptTurn t)
			{
				try
				{
					LifeScene current = LifeScene.Current;
					return current != null && current.Staged && !current.Done && t != null && t.Speaker != null && t.Speaker.Id == current.HeroId;
				}
				catch
				{
					return false;
				}
			},
			Execute = delegate(ModActionCall c)
			{
				string sid = ((c.Line == null) ? null : c.Line.SpeakerId);
				string r = Aii.Arg(c.Raw, c.Get, "response") ?? Aii.Body(c.Raw);
				Rewards.AiiQ.Enqueue(delegate
				{
					World me = World.Me;
					if (me != null)
					{
						I.LifeMoment(sid, r);
					}
				});
			}
		});
		Cfg.Log("AI Influence: life_moment offered.");
	}

	internal bool Close(Hero h)
	{
		if (h == null)
		{
			return false;
		}
		return IsFriend(h) || Squire.I.Mentor == h || Hero.MainHero.Spouse == h || (Companions().Contains(h) && h.GetRelationWithPlayer() >= 10f);
	}

	internal void TalkWent(string speakerId, bool warm, bool cold, bool laugh)
	{
		if (!Cfg.S.LifeEvents || !Cfg.S.StressReliefTalk || string.IsNullOrEmpty(speakerId))
		{
			return;
		}
		Hero hero = Radiant.RH(speakerId);
		if (hero == null || hero == Hero.MainHero)
		{
			return;
		}
		int num = (int)CampaignTime.Now.ToDays;
		if (_talkDay != num)
		{
			_talkDay = num;
			_talkToday = 0;
			_talkedToday.Clear();
		}
		DateTime utcNow = DateTime.UtcNow;
		KeyValuePair<DateTime, int> value;
		int num2 = ((!_talkRun.TryGetValue(speakerId, out value) || !((utcNow - value.Key).TotalMinutes < 15.0)) ? 1 : (value.Value + 1));
		if (cold)
		{
			num2 = -99;
		}
		_talkRun[speakerId] = new KeyValuePair<DateTime, int>(utcNow, num2);
		bool flag = num2 == 5;
		if (cold)
		{
			if (Close(hero) && _stress < 100)
			{
				Stress(2);
				Cfg.Log(string.Concat("Stress: a hard word from ", hero.Name, "."));
			}
		}
		else
		{
			if ((!warm && !laugh && !flag) || _talkedToday.Contains(speakerId))
			{
				return;
			}
			int num3 = Cfg.S.StressTalkDailyMax - _talkToday;
			if (num3 <= 0)
			{
				return;
			}
			int val = Math.Max(1, Cfg.S.StressTalkRelief) * ((!Close(hero)) ? 1 : 2) + (laugh ? 1 : 0);
			val = Math.Min(val, num3);
			_talkedToday.Add(speakerId);
			_talkToday += val;
			if (_stress > 0)
			{
				Stress(-val);
				if (Close(hero))
				{
					Bond(hero, 1);
				}
				if (val >= 3 || _stress >= 35)
				{
					Cfg.Say(string.Concat((flag && !warm) ? "A long, easy talk with " : ((!laugh) ? "Talking with " : "Laughing with "), hero.Name, " lightens your heart. (Stress ", _stress, ")"));
				}
			}
		}
	}

	internal void FriendsDaily()
	{
		if (Cfg.S.LifeEvents && Cfg.S.StressFriendDaily > 0 && _stress > 0)
		{
			List<Hero> list = Companions().Where(IsFriend).ToList();
			if (Hero.MainHero.Spouse != null && Companions().Contains(Hero.MainHero.Spouse) && !list.Contains(Hero.MainHero.Spouse))
			{
				list.Add(Hero.MainHero.Spouse);
			}
			if (list.Count != 0)
			{
				Stress(-Cfg.S.StressFriendDaily * Math.Min(2, list.Count));
			}
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	internal void HookMood()
	{
		if (_moodHooked)
		{
			return;
		}
		_moodHooked = true;
		AIInfluenceApi.Events.ReplyReceived += delegate(NpcReply r)
		{
			try
			{
				if (r != null && r.SpeakerId != null && (string.IsNullOrEmpty(r.AddressedId) || !(r.AddressedId != "main_hero") || (Hero.MainHero != null && !(r.AddressedId != Hero.MainHero.StringId))))
				{
					bool warm = false;
					bool cold = false;
					foreach (string item in r.Commands ?? new List<string>())
					{
						string text2 = (item ?? string.Empty).Trim().ToLowerInvariant();
						if (text2.StartsWith("relation:main_hero"))
						{
							if (text2.Contains("change:positive"))
							{
								warm = true;
							}
							else if (text2.Contains("change:negative"))
							{
								cold = true;
							}
						}
					}
					string id2 = r.SpeakerId;
					Rewards.AiiQ.Enqueue(delegate
					{
						I?.TalkWent(id2, warm, cold, laugh: false);
					});
				}
			}
			catch
			{
			}
		};
		AIInfluenceApi.Events.NpcSpoke += delegate(NpcLine l)
		{
			try
			{
				if (l != null && l.SpeakerId != null && l.PlayerPresent && l.Actions != null && l.Actions.Any(delegate(string a)
				{
					string text = (a ?? string.Empty).ToLowerInvariant();
					return text.Contains("laugh") || text.Contains("hug") || text.Contains("embrace") || text.Contains("kiss") || text.Contains("cheer");
				}))
				{
					string id = l.SpeakerId;
					Rewards.AiiQ.Enqueue(delegate
					{
						I?.TalkWent(id, warm: false, cold: false, laugh: true);
					});
				}
			}
			catch
			{
			}
		};
		Cfg.Log("Stress: good talks ease it (AI Influence).");
	}

	internal void ReliefEvents(List<Tuple<Action, float>> pool)
	{
		string place = RestPlace();
		List<Hero> mates = (from h in Companions().Concat(from h in Friends()
				where Near(lordsOnly: false).Contains(h)
				select h)
			where h.GetRelationWithPlayer() >= 5f || IsFriend(h)
			select h).Distinct().ToList();
		if (place != null && mates.Count > 0 && Cool("goodevening", 72.0))
		{
			pool.Add(Tuple.Create<Action, float>(delegate
			{
				GoodEvening(mates[MBRandom.RandomInt(mates.Count)], place);
			}, (_stress < 25) ? 1.5f : 3.5f));
		}
		Settlement s = Settlement.CurrentSettlement;
		if (s != null && s.IsTown && _stress >= 30 && Cool("restday", 120.0))
		{
			pool.Add(Tuple.Create<Action, float>(delegate
			{
				RestDay(s);
			}, (_stress < 60) ? 1.5f : 3f));
		}
		if (Cool("letter_home", 400.0) && Story.I != null)
		{
			pool.Add(Tuple.Create<Action, float>(LetterFromHome, 0.6f));
		}
	}

	internal void GoodEvening(Hero h, string place)
	{
		Used("goodevening");
		string where = ((place == "camp") ? "by the fire" : ((!(place == "village")) ? "in the common room of the inn" : "in the village alehouse"));
		string where2 = ((!(place == "camp")) ? "tavern" : "camp");
		StageOrChoose("goodevening", h, where2, string.Concat("It has been a long road and tonight you are in a good mood. You find ", Hero.MainHero.Name, " ", where, " and draw them into an evening of it - dice, a song, a story you've been saving, or just a cup and the talk. Be good company in your own way."), "A good evening", string.Concat(h.Name, " finds you ", where, " with a jug and a grin. \"Enough brooding. Sit.\""), new List<LifePick>
		{
			new LifePick("Dice, and lose gracefully", "Stress --, friendship (a few coins)", delegate
			{
				Stress(-12);
				Bond(h, 2);
				Rel(h, 3);
				Hero.MainHero.ChangeHeroGold(-Math.Min(Hero.MainHero.Gold, 15));
				World.Remember(string.Concat(Hero.MainHero.Name, " and ", h.Name, " diced away an evening ", where, ", laughing."), new Hero[1] { h });
			}),
			new LifePick("Sing the old songs together", "Stress --, friendship, Charm xp", delegate
			{
				Stress(-14);
				Bond(h, 2);
				Rel(h, 3);
				Hero.MainHero.AddSkillXp(DefaultSkills.Charm, 120f);
				World.Remember(string.Concat(Hero.MainHero.Name, " and ", h.Name, " sang the old songs ", where, " until they were hoarse."), new Hero[1] { h });
			}),
			new LifePick("Swap stories of the worst things you've seen", "Stress ---, friendship ++ (it's hard, then it's easier)", delegate
			{
				Stress(-18);
				Bond(h, 3);
				Rel(h, 4);
				World.Remember(string.Concat(Hero.MainHero.Name, " and ", h.Name, " sat up late ", where, " telling each other the worst things they had seen - and felt lighter for it."), new Hero[1] { h });
			}),
			new LifePick("Wrestle for the last cup", "Stress -, Athletics xp, Valor +", delegate
			{
				Stress(-10);
				Bond(h, 1);
				Hero.MainHero.AddSkillXp(DefaultSkills.Athletics, 150f);
				TraitPts("Valor", 5);
			}),
			new LifePick("Turn in - not tonight", "Nothing gained", delegate
			{
				Rel(h, -1);
			})
		});
	}

	internal void RestDay(Settlement s)
	{
		Used("restday");
		Choose("A day of rest", string.Concat("You have a day with nothing in it in ", s.Name, ". You are ", StressWord, ", and you know it."), new List<LifePick>
		{
			new LifePick("The bathhouse - hot water and a shave", "Stress --- (a few coins)", delegate
			{
				Stress(-18);
				Hero.MainHero.ChangeHeroGold(-Math.Min(Hero.MainHero.Gold, 10));
			}),
			new LifePick("The sept, to sit in the quiet", "Stress --, Honor +", delegate
			{
				Stress(-14);
				TraitPts("Honor", 5);
			}),
			new LifePick("Wander the market and eat too much", "Stress --, Generosity + (you give the urchins your change)", delegate
			{
				Stress(-12);
				TraitPts("Generosity", 5);
				Hero.MainHero.ChangeHeroGold(-Math.Min(Hero.MainHero.Gold, 20));
			}),
			new LifePick("Sleep until noon", "Stress --", delegate
			{
				Stress(-15);
			}),
			new LifePick("No rest - the yard", "Stress -, One Handed xp", delegate
			{
				Stress(-5);
				Hero.MainHero.AddSkillXp(W.BestMeleeSkill(Hero.MainHero), 200f);
			})
		});
	}

	internal void LetterFromHome()
	{
		Used("letter_home");
		string text = ((!(Ported._houseName == "Dayne")) ? "home" : "Starfall");
		string[] array = new string[5] { "the figs are heavy on the trees and the old cook asks after you", "your cousin has been made a page and wants to know if you've killed anyone yet", "an old septa who taught you your letters prays for you every night", "the stablemaster's mare foaled, and they've named the colt after you", "the harvest was good and the river high, and they drank your health at the harvest feast" };
		string text2 = array[MBRandom.RandomInt(array.Length)];
		Choose("A letter from " + text, "A rider brings a letter from " + text + ", much creased. It says that " + text2 + ".", new List<LifePick>
		{
			new LifePick("Read it twice and keep it", "Stress --", delegate
			{
				Stress(-10);
			}),
			new LifePick("Write back that night", "Stress --, Charm xp", delegate
			{
				Stress(-8);
				Hero.MainHero.AddSkillXp(DefaultSkills.Charm, 100f);
			}),
			new LifePick("It makes you homesick", "Stress -, a melancholy", delegate
			{
				Stress(-3);
				Habit("Melancholy", 1);
			})
		});
	}

	internal static ImageIdentifier Face(Hero h)
	{
		try
		{
			return (h == null) ? null : new CharacterImageIdentifier(CharacterCode.CreateFrom(h.CharacterObject));
		}
		catch
		{
			return null;
		}
	}

	internal static ImageIdentifier ItemPic(ItemObject it)
	{
		try
		{
			return (it == null) ? null : new ItemImageIdentifier(it, string.Empty);
		}
		catch
		{
			return null;
		}
	}

	internal static string Bar(int pct, int w = 12)
	{
		pct = Math.Max(0, Math.Min(100, pct));
		int num = (int)Math.Round((float)(pct * w) / 100f);
		return "[" + new string('|', num) + new string('.', w - num) + "]";
	}

	internal static string Fx(string hint)
	{
		if (string.IsNullOrWhiteSpace(hint))
		{
			return string.Empty;
		}
		string text = FxTrait.Replace(hint, delegate(Match m)
		{
			string value = m.Groups[1].Value;
			return value + m.Groups[2].Value switch
			{
				"+" => " rises", 
				"++" => " rises a lot", 
				"+++" => " rises greatly", 
				"-" => " falls", 
				"--" => " falls a lot", 
				_ => " falls greatly", 
			};
		});
		text = text.Trim().TrimEnd('.', ',');
		return char.ToUpper(text[0]) + text.Substring(1) + ".";
	}

	internal static string WhyNot(LifePick p)
	{
		Match match = GoldIn.Match(p.Label ?? string.Empty);
		return (!match.Success) ? "You can't do this right now. " : ("You need " + match.Groups[1].Value + " gold - you have " + Hero.MainHero.Gold + ". ");
	}

	internal void OpenMenu(string id)
	{
		try
		{
			MenuContext currentMenuContext = Campaign.Current.CurrentMenuContext;
			string text = ((currentMenuContext == null || currentMenuContext.GameMenu == null) ? null : currentMenuContext.GameMenu.StringId);
			if (text != null && !text.StartsWith("wk_ui_"))
			{
				_uiReturn = text;
			}
			GameMenu.SwitchToMenu(id);
		}
		catch (Exception ex)
		{
			Cfg.Log("ui open " + id + ": " + ex.Message);
		}
	}

	internal void OpenFromMap(string id)
	{
		try
		{
			MenuContext currentMenuContext = Campaign.Current.CurrentMenuContext;
			if (currentMenuContext != null && currentMenuContext.GameMenu != null)
			{
				OpenMenu(id);
				return;
			}
			_uiReturn = "__map";
			GameMenu.ActivateGameMenu(id);
		}
		catch (Exception ex)
		{
			Cfg.Log("ui open " + id + " (map): " + ex.Message);
		}
	}

	internal void LeaveMenu()
	{
		if (_uiReturn == "__map")
		{
			_uiReturn = null;
			try
			{
				GameMenu.ExitToLast();
				return;
			}
			catch (Exception ex)
			{
				Cfg.Log("ui back (map): " + ex.Message);
				return;
			}
		}
		Settlement currentSettlement = Settlement.CurrentSettlement;
		string text = _uiReturn ?? (RotEnlist.IsEnlisted ? "enlistment_wait" : ((currentSettlement == null) ? null : (currentSettlement.IsTown ? "town" : ((!currentSettlement.IsCastle) ? "village" : "castle"))));
		try
		{
			if (text != null)
			{
				GameMenu.SwitchToMenu(text);
			}
		}
		catch (Exception ex2)
		{
			Cfg.Log("ui back: " + ex2.Message);
		}
	}

	internal void Refresh(string id)
	{
		Later.Run(delegate
		{
			try
			{
				MenuContext currentMenuContext = Campaign.Current.CurrentMenuContext;
				if (currentMenuContext != null && currentMenuContext.GameMenu != null && currentMenuContext.GameMenu.StringId == id)
				{
					GameMenu.SwitchToMenu(id);
				}
			}
			catch
			{
			}
		});
	}

	internal static void Backdrop(MenuCallbackArgs a, string fallback)
	{
		try
		{
			Settlement currentSettlement = Settlement.CurrentSettlement;
			string text = ((currentSettlement == null || currentSettlement.SettlementComponent == null) ? null : currentSettlement.SettlementComponent.WaitMeshName);
			a.MenuContext.SetBackgroundMeshName((!string.IsNullOrEmpty(text)) ? text : fallback);
		}
		catch
		{
		}
	}

	internal static void Opt(CampaignGameStarter st, string menu, string id, string text, Func<MenuCallbackArgs, string> whyNot, Action act, GameMenuOption.LeaveType icon, bool leave = false)
	{
		st.AddGameMenuOption(menu, id, "{=!}" + text, delegate(MenuCallbackArgs a)
		{
			a.optionLeaveType = icon;
			string text2 = ((whyNot == null) ? null : whyNot(a));
			if (text2 == "-")
			{
				return false;
			}
			if (text2 != null)
			{
				a.IsEnabled = false;
				a.Tooltip = new TextObject("{=!}" + text2);
			}
			return true;
		}, delegate
		{
			Later.Run(act);
		}, leave);
	}

	internal void AddUIMenus(CampaignGameStarter st)
	{
		try
		{
			st.AddGameMenu("wk_ui_intrigue", "{=!}{WK_INTRIGUE_TEXT}", delegate(MenuCallbackArgs a)
			{
				Backdrop(a, "wait_ambush");
				a.MenuTitle = new TextObject("{=!}Intrigue");
				MBTextManager.SetTextVariable("WK_INTRIGUE_TEXT", IntrigueText());
			});
			Opt(st, "wk_ui_intrigue", "wk_ui_int_new", "Begin a scheme against someone here", (MenuCallbackArgs a) => (Intrigue.I._schemesMine.Count >= Cfg.S.MaxSchemes) ? ("You're already running " + Intrigue.I._schemesMine.Count + " schemes - finish or abandon one first.") : (SchemeTargets().Any() ? null : "There's no one here worth the trouble."), Intrigue.I.PickSchemeTarget, GameMenuOption.LeaveType.Manage);
			Opt(st, "wk_ui_intrigue", "wk_ui_int_look", "Look over a scheme", (MenuCallbackArgs a) => (Intrigue.I._schemesMine.Count != 0) ? null : "You have no schemes under way.", ReviewSchemes, GameMenuOption.LeaveType.Submenu);
			Opt(st, "wk_ui_intrigue", "wk_ui_int_secret", "Use a secret you hold", (MenuCallbackArgs a) => Intrigue.I._secrets.Any((string x) => x.EndsWith("|known")) ? null : "You hold no secrets you haven't already used.", PickSecret, GameMenuOption.LeaveType.Conversation);
			Opt(st, "wk_ui_intrigue", "wk_ui_int_back", "Back", null, LeaveMenu, GameMenuOption.LeaveType.Leave, leave: true);
			st.AddGameMenu("wk_ui_reflect", "{=!}{WK_REFLECT_TEXT}", delegate(MenuCallbackArgs a)
			{
				Backdrop(a, "encounter_win");
				a.MenuTitle = new TextObject("{=!}" + Hero.MainHero.Name);
				MBTextManager.SetTextVariable("WK_REFLECT_TEXT", ReflectText());
			});
			Opt(st, "wk_ui_reflect", "wk_ui_ref_art", "Your artifacts", (MenuCallbackArgs a) => (Intrigue.I._artifacts.Count != 0) ? null : "Nothing you carry has a story yet. Gifts, prizes and masterworks will.", ShowArtifacts, GameMenuOption.LeaveType.Trade);
			Opt(st, "wk_ui_reflect", "wk_ui_ref_people", "Friends and rivals", (MenuCallbackArgs a) => (Friends().Any() || Rivals().Any()) ? null : "No one is your friend or rival yet.", ShowPeople, GameMenuOption.LeaveType.Conversation);
			Opt(st, "wk_ui_reflect", "wk_ui_ref_work", "Works under way", (MenuCallbackArgs a) => (Intrigue.I._inspired.Count != 0) ? null : "None of your companions is working on anything.", ShowWorks, GameMenuOption.LeaveType.Craft);
			Opt(st, "wk_ui_reflect", "wk_ui_ref_back", "Back", null, LeaveMenu, GameMenuOption.LeaveType.Leave, leave: true);
		}
		catch (Exception ex)
		{
			Cfg.Log("ui menus: " + ex);
		}
	}

	internal IEnumerable<Hero> SchemeTargets()
	{
		return from h in Near(lordsOnly: false)
			where !h.IsPlayerCompanion && h.Clan != Clan.PlayerClan && h.IsAlive && !Intrigue.I._schemesMine.Any((string s) => s.Split('|')[1] == h.StringId)
			select h;
	}

	internal float SchemeRate(Hero t, string kind, out bool near)
	{
		Hero mainHero = Hero.MainHero;
		string[] array = Intrigue.SchemeKinds.FirstOrDefault((string[] k) => k[0] == kind);
		SkillObject sk = ((array == null || !(array[2] == "Charm")) ? DefaultSkills.Roguery : DefaultSkills.Charm);
		float num = 1.5f + (float)mainHero.GetSkillValue(sk) / 25f + (float)(from h in Companions()
			select h.GetSkillValue(sk)).DefaultIfEmpty(0).Max() / 50f;
		near = t.CurrentSettlement != null && (t.CurrentSettlement == MobileParty.MainParty.CurrentSettlement || t.CurrentSettlement.GetPosition2D.Distance(MobileParty.MainParty.GetPosition2D) < 60f);
		return (!near) ? (num * 0.4f) : num;
	}

	internal static string Risk(string kind)
	{
		string[] array = Intrigue.SchemeKinds.FirstOrDefault((string[] k) => k[0] == kind);
		int num = ((array != null) ? int.Parse(array[3]) : 0);
		return (num == 0) ? "no risk" : ((num <= 2) ? "some risk of being caught" : ((num > 3) ? "great risk of being caught" : "real risk of being caught"));
	}

	internal string SchemeLine(string entry, bool full)
	{
		string[] p = entry.Split('|');
		Hero hero = Radiant.RH(p[1]);
		if (hero == null)
		{
			return null;
		}
		int.TryParse(p[2], out var result);
		string[] array = Intrigue.SchemeKinds.FirstOrDefault((string[] k) => k[0] == p[0]);
		bool near;
		float val = SchemeRate(hero, p[0], out near);
		int num = (int)Math.Ceiling((float)(100 - result) / Math.Max(0.5f, val));
		return string.Concat((array == null) ? p[0] : array[1], " - ", hero.Name, "\n   ", Bar(result), " ", result, "%   ", (!near) ? "far away, so slow going" : "close at hand", ", about ", num, " day", (num != 1) ? "s" : string.Empty, " left", (!full) ? string.Empty : ("\n   " + Rewards.Cap(Risk(p[0])) + "."));
	}

	internal string IntrigueText()
	{
		Hero mainHero = Hero.MainHero;
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("Charm " + mainHero.GetSkillValue(DefaultSkills.Charm) + "   Roguery " + mainHero.GetSkillValue(DefaultSkills.Roguery) + "   Schemes " + Intrigue.I._schemesMine.Count + " of " + Cfg.S.MaxSchemes + "\n");
		stringBuilder.Append("\nSCHEMES UNDER WAY\n");
		List<string> list = (from e in Intrigue.I._schemesMine
			select SchemeLine(e, full: false) into x
			where x != null
			select x).ToList();
		stringBuilder.Append((list.Count <= 0) ? "None. Schemes move forward each day, faster when you're near your target." : string.Join("\n", list));
		List<string> list2 = (from x in (from x in Intrigue.I._secrets
				select x.Split('|') into x
				where x.Length >= 3 && x[2] != "exposed"
				select x).Select(delegate(string[] x)
			{
				Hero hero2 = Radiant.RH(x[0]);
				return (hero2 != null) ? string.Concat(hero2.Name, " ", Intrigue.I.Secret(hero2, x[1], toThem: false), (!(x[2] == "used")) ? string.Empty : "  (used)") : null;
			})
			where x != null
			select x).ToList();
		stringBuilder.Append("\n\nSECRETS YOU HOLD\n" + ((list2.Count <= 0) ? "None." : string.Join("\n", list2.Select((string x) => "- " + x))));
		Settlement settlement = World.HereOrNearest();
		List<string> list3 = new List<string>();
		if (settlement != null)
		{
			foreach (string rumor in Intrigue.I._rumors)
			{
				string[] array = rumor.Split(new char[1] { '|' }, 5);
				if (array.Length >= 5)
				{
					Settlement settlement2 = Settlement.Find(array[2]);
					Hero hero = Radiant.RH(array[0]);
					double.TryParse(array[4], NumberStyles.Float, CultureInfo.InvariantCulture, out var result);
					if (settlement2 != null && hero != null && World.TaleDist(settlement2, settlement) <= result)
					{
						list3.Add(string.Concat("- That ", hero.Name, " ", array[1], "."));
					}
				}
			}
		}
		stringBuilder.Append("\n\nWHISPERS IN " + ((settlement == null) ? "THESE PARTS" : settlement.Name.ToString().ToUpperInvariant()) + "\n" + ((list3.Count <= 0) ? "Nothing worth repeating." : string.Join("\n", list3.Take(5))));
		return stringBuilder.ToString();
	}

	internal void ReviewSchemes()
	{
		List<InquiryElement> list = (from x in Intrigue.I._schemesMine.Select(delegate(string e)
			{
				string[] p = e.Split('|');
				Hero hero = Radiant.RH(p[1]);
				return (hero != null) ? new InquiryElement(e, string.Concat(Intrigue.SchemeKinds.First((string[] k) => k[0] == p[0])[1], ": ", hero.Name, " (", p[2], "%)"), Face(hero), isEnabled: true, SchemeLine(e, full: true)) : null;
			})
			where x != null
			select x).ToList();
		if (list.Count == 0)
		{
			return;
		}
		Pace.Multi(new MultiSelectionInquiryData("Your schemes", "Hover over a scheme for its pace and risk. Choose one to keep at it or let it go.", list, isExitShown: true, 1, 1, "Choose", "Back", delegate(List<InquiryElement> sel)
		{
			if (sel != null && sel.Count != 0)
			{
				string e2 = (string)sel[0].Identifier;
				Hero t = Radiant.RH(e2.Split('|')[1]);
				Later.Run(delegate
				{
					Pace.Inquiry(new InquiryData((t == null) ? "Scheme" : t.Name.ToString(), SchemeLine(e2, full: true), isAffirmativeOptionShown: true, isNegativeOptionShown: true, "Keep at it", "Abandon it", null, delegate
					{
						Intrigue.I._schemesMine.Remove(e2);
						Cfg.Say("You let it go.");
						Refresh("wk_ui_intrigue");
					}, string.Empty), pause: true);
				});
			}
		}, null, string.Empty), pause: true);
	}

	internal void PickSecret()
	{
		List<InquiryElement> list = (from x in Intrigue.I._secrets.Where((string x) => x.EndsWith("|known")).Select(delegate(string x)
			{
				string[] array = x.Split('|');
				Hero hero = Radiant.RH(array[0]);
				return (hero != null) ? new InquiryElement(x, hero.Name.ToString(), Face(hero), isEnabled: true, string.Concat("That ", hero.Name, " ", Intrigue.I.Secret(hero, array[1], toThem: false), ".")) : null;
			})
			where x != null
			select x).ToList();
		if (list.Count == 0)
		{
			return;
		}
		Pace.Multi(new MultiSelectionInquiryData("Secrets you hold", "Whose secret will you use?", list, isExitShown: true, 1, 1, "Choose", "Back", delegate(List<InquiryElement> sel)
		{
			if (sel != null && sel.Count > 0)
			{
				string id = (string)sel[0].Identifier;
				Later.Run(delegate
				{
					Intrigue.I.UseSecret(id);
					Refresh("wk_ui_intrigue");
				});
			}
		}, null, string.Empty), pause: true);
	}

	internal string ReflectText()
	{
		Hero me = Hero.MainHero;
		StringBuilder stringBuilder = new StringBuilder();
		List<string> list = (from x in new string[5] { "Valor", "Honor", "Mercy", "Generosity", "Calculating" }.Select(delegate(string n)
			{
				int traitLevel = me.GetTraitLevel(Trait(n));
				return (traitLevel != 0) ? TraitWords[n][traitLevel + 2] : null;
			})
			where x != null
			select x).ToList();
		List<string> list2 = (from kv in _traitPts
			where Math.Abs(kv.Value) >= Math.Max(20, Cfg.S.LifeTraitPoints) / 2
			select kv.Key.ToLowerInvariant() + ((kv.Value <= 0) ? " slipping" : " growing")).ToList();
		stringBuilder.Append("NATURE\n" + ((list.Count <= 0) ? "Unremarkable, as yet." : string.Join(", ", list)) + ((list2.Count <= 0) ? string.Empty : ("\nLately: your " + string.Join(", your ", list2) + ".")));
		List<string> list3 = (from kv in _habits
			where kv.Value >= 2
			select HabitWord(kv.Key) + ((kv.Value < 4) ? string.Empty : " (deep-rooted)")).ToList();
		stringBuilder.Append("\n\nSTATE OF MIND\nStress " + Bar(_stress) + " " + StressWord + ((list3.Count <= 0) ? string.Empty : ("\n" + string.Join("\n", list3.Select((string x) => "- " + Rewards.Cap(x))))));
		List<string> list4 = (from x in Friends()
			select x.Name.ToString()).ToList();
		List<string> list5 = (from x in Rivals()
			select string.Concat(x.Name, (!IsNemesis(x)) ? string.Empty : " (your nemesis)")).ToList();
		stringBuilder.Append("\n\nPEOPLE\nFriends: " + ((list4.Count <= 0) ? "none yet" : string.Join(", ", list4)) + "\nRivals: " + ((list5.Count <= 0) ? "none" : string.Join(", ", list5)));
		if (Intrigue.I._inspired.Count > 0)
		{
			stringBuilder.Append("\n\nWORKS UNDER WAY\n" + string.Join("\n", from x in Intrigue.I._inspired.Select(WorkLine)
				where x != null
				select x));
		}
		if (Intrigue.I._artifacts.Count > 0)
		{
			stringBuilder.Append("\n\nARTIFACTS\n" + string.Join("\n", from a in Intrigue.I.ArtifactList()
				select "- " + a.Item2 + ((a.Item3.Count <= 1) ? string.Empty : ("  (" + (a.Item3.Count - 1) + " deed" + ((a.Item3.Count != 2) ? "s" : string.Empty) + " to its name)"))));
		}
		stringBuilder.Append("\n\nTHE REALM\n" + ((!Cfg.S.Epidemics || !Sickness.I.PlagueOn(out var name, out var origin, out var _, out var _, out var peaked)) ? "No great sickness in the land." : string.Concat(Rewards.Cap(name), " has spread out from ", origin.Name, (!peaked) ? ", and is still spreading" : ", and is burning itself out", ".", (World.HereOrNearest() == null || !Sickness.I.Sick(World.HereOrNearest())) ? string.Empty : " It is here.")));
		return stringBuilder.ToString();
	}

	internal string WorkLine(string e)
	{
		string[] array = e.Split('|');
		Hero hero = Radiant.RH(array[0]);
		if (hero == null)
		{
			return null;
		}
		double.TryParse(array[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var result);
		int num = Math.Max(0, (int)Math.Ceiling((result - Radiant.Now) / 24.0));
		string text = ((array.Length <= 4) ? string.Empty : array[4]);
		string text2 = ((array[1] == "smith") ? "a masterwork" : ((array[1] == "scholar") ? "a book" : ((array[1] == "singer") ? "a song" : ((array[1] == "healer") ? "a book of remedies" : ((array[1] == "bowyer") ? "a great bow" : ((array[1] == "horse") ? "a warhorse" : ((array[1] == "captain") ? "a book of war" : ((!(array[1] == "cook")) ? "a banner" : "a feast"))))))));
		return string.Concat("- ", hero.Name, ": ", text2, ", ready in about ", num, " day", (num != 1) ? "s" : string.Empty, text.Contains("fine") ? " - going very well" : ((!text.Contains("poor")) ? string.Empty : " - not going well"));
	}

	internal void ShowArtifacts()
	{
		List<InquiryElement> list = new List<InquiryElement>();
		int num = 0;
		foreach (string artifact in Intrigue.I._artifacts)
		{
			string[] array = artifact.Split(new char[1] { '|' }, 4);
			if (array.Length < 4)
			{
				num++;
				continue;
			}
			ItemObject it = ((array[1].Length <= 0) ? null : MBObjectManager.Instance.GetObject<ItemObject>(array[1]));
			List<string> source = (from x in array[3].Split(';')
				where x.Length > 0
				select x).ToList();
			list.Add(new InquiryElement(num, array[2], ItemPic(it), isEnabled: true, string.Join("\n", source.Select((string h) => "- " + Rewards.Cap(h)))));
			num++;
		}
		Pace.Multi(new MultiSelectionInquiryData("Your artifacts", "Things you carry that have a story. Deeds done while you carry them are added. Choose one to read its history.", list, isExitShown: true, 1, 1, "Read", "Back", delegate(List<InquiryElement> sel)
		{
			if (sel != null && sel.Count != 0)
			{
				int num2 = (int)sel[0].Identifier;
				if (num2 < Intrigue.I._artifacts.Count)
				{
					string[] p = Intrigue.I._artifacts[num2].Split(new char[1] { '|' }, 4);
					Later.Run(delegate
					{
						Pace.Inquiry(new InquiryData(p[2], string.Join("\n\n", from x in p[3].Split(';')
							where x.Length > 0
							select Rewards.Cap(x) + "."), isAffirmativeOptionShown: true, isNegativeOptionShown: false, "Close", null, null, null, string.Empty), pause: true);
					});
				}
			}
		}, null, string.Empty), pause: true);
	}

	internal void ShowPeople()
	{
		List<Tuple<Hero, string>> source = (from h in Friends()
			select Tuple.Create(h, "friend")).Concat(from h in Rivals()
			select Tuple.Create(h, (!IsNemesis(h)) ? "rival" : "nemesis")).ToList();
		List<InquiryElement> inquiryElements = source.Select((Tuple<Hero, string> x) => new InquiryElement(x.Item1.StringId, string.Concat(x.Item1.Name, " - ", x.Item2), Face(x.Item1), isEnabled: true, Rewards.Cap(x.Item2) + ". Relation " + (int)x.Item1.GetRelationWithPlayer() + ". " + ((x.Item1.CurrentSettlement != null) ? string.Concat("Last heard of at ", x.Item1.CurrentSettlement.Name, ".") : ((x.Item1.PartyBelongedTo == null) ? string.Empty : "On the road.")))).ToList();
		Pace.Multi(new MultiSelectionInquiryData("Friends and rivals", "Hover over someone for more.", inquiryElements, isExitShown: true, 0, 1, "Close", null, null, null, string.Empty), pause: true);
	}

	internal void ShowWorks()
	{
		List<InquiryElement> inquiryElements = (from x in Intrigue.I._inspired.Select(delegate(string e)
			{
				Hero hero = Radiant.RH(e.Split('|')[0]);
				return (hero != null) ? new InquiryElement(e, hero.Name.ToString(), Face(hero), isEnabled: true, WorkLine(e).TrimStart('-', ' ')) : null;
			})
			where x != null
			select x).ToList();
		Pace.Multi(new MultiSelectionInquiryData("Works under way", "Your companions' inspired work.", inquiryElements, isExitShown: true, 0, 1, "Close", null, null, null, string.Empty), pause: true);
	}
}
