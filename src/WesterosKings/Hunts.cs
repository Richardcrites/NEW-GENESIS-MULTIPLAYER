using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using AIInfluence.Modding;
using DeedMend;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ObjectSystem;

namespace WesterosKings;

public class Hunts : Ported
{
	private static MapEvent _hunt;

	internal List<string> _hunts = new List<string>();

	internal int _huntsWon;

	internal static readonly Dictionary<string, string[]> BeastNames = new Dictionary<string, string[]>
	{
		{
			"boar",
			new string[3] { "a great boar", "the beast", "a boar" }
		},
		{
			"deer",
			new string[3] { "a red stag", "a stag", "the deer" }
		},
		{
			"bear",
			new string[3] { "a bear", "the bear", "a bear" }
		},
		{
			"wolf",
			new string[3] { "a wolf pack", "the wolves", "wolves" }
		},
		{
			"snowbear",
			new string[3] { "a snow bear", "the snow bear", "a snow bear" }
		},
		{
			"lion",
			new string[3] { "a hrakkar", "the lion", "a lion" }
		},
		{
			"hyena",
			new string[3] { "a pack of hyenas", "the hyenas", "hyenas" }
		}
	};

	public override string Name => "hunts";

	public static Hunts I => WkBehavior.Get<Hunts>();

	public static bool IsHunt(MapEvent me)
	{
		return me != null && me == _hunt;
	}

	public override void Daily()
	{
		HuntsDaily();
	}

	public override void Register()
	{
		CampaignEvents.MapEventEnded.AddNonSerializedListener(this, delegate(MapEvent me)
		{
			_hunt = null;
			try
			{
				if (HuntBattle(me))
				{
					_hunt = me;
				}
			}
			catch (Exception ex)
			{
				Cfg.Log("hunt battle: " + ex.Message);
			}
		});
	}

	public override void Session(CampaignGameStarter st)
	{
		AddHuntMenus(st);
		Aii.OnReady.Add(RegisterHuntActions);
	}

	public override object SaveState()
	{
		HuntsState huntsState = new HuntsState();
		huntsState._hunts = _hunts;
		huntsState._huntsWon = _huntsWon;
		return huntsState;
	}

	public override void LoadState(string json)
	{
		if (!string.IsNullOrEmpty(json))
		{
			HuntsState huntsState = WkSystem.FromJson<HuntsState>(json);
			_hunts = huntsState._hunts ?? new List<string>();
			_huntsWon = huntsState._huntsWon;
		}
	}

	internal static string Beast(string b, int form = 0)
	{
		return (!BeastNames.ContainsKey(b)) ? "the beast" : BeastNames[b][form];
	}

	internal static string[] BeastsHere(Settlement s)
	{
		if (s == null)
		{
			return new string[2] { "deer", "boar" };
		}
		Region region = Regions.Of(s.Culture);
		string text = ((s.Culture == null) ? string.Empty : string.Concat(s.Culture.Name, " ", s.Culture.StringId)).ToLowerInvariant();
		if (text.Contains("free folk") || text.Contains("freefolk"))
		{
			return new string[4] { "snowbear", "wolf", "bear", "deer" };
		}
		switch (region)
		{
		case Region.North:
			return new string[6] { "wolf", "wolf", "bear", "deer", "deer", "boar" };
		case Region.Ironborn:
			return new string[1] { "deer" };
		case Region.Dorne:
			return new string[2] { "deer", "boar" };
		case Region.Other:
			return new string[4] { "lion", "hyena", "deer", "boar" };
		default:
			if (!text.Contains("vale") && !text.Contains("arryn"))
			{
				return new string[6] { "boar", "boar", "deer", "deer", "wolf", "bear" };
			}
			return new string[4] { "bear", "deer", "wolf", "boar" };
		}
	}

	internal static bool Dangerous(string b)
	{
		return b != "deer";
	}

	internal MobileParty StartHunt(string beast, string purpose, string subject, int days, Settlement near = null)
	{
		Settlement settlement = near ?? World.HereOrNearest();
		if (settlement == null)
		{
			return null;
		}
		Vec2 near2 = near?.GetPosition2D ?? MobileParty.MainParty.GetPosition2D;
		MobileParty mobileParty = Artem.Spawn(beast, settlement, near2);
		if (mobileParty == null)
		{
			return null;
		}
		_hunts.Add(mobileParty.StringId + "|" + purpose + "|" + (subject ?? string.Empty) + "|" + (Radiant.Now + (double)(24 * days)).ToString(CultureInfo.InvariantCulture));
		return mobileParty;
	}

	internal bool HuntBattle(MapEvent me)
	{
		if (me == null || !me.IsPlayerMapEvent)
		{
			return false;
		}
		MapEventSide mapEventSide = me.GetMapEventSide((me.PlayerSide != BattleSideEnum.Attacker) ? BattleSideEnum.Attacker : BattleSideEnum.Defender);
		if (mapEventSide == null)
		{
			return false;
		}
		List<MapEventParty> list = mapEventSide.Parties.Where((MapEventParty x) => x != null && Artem.IsBeasts(x.Party)).ToList();
		if (list.Count == 0)
		{
			return false;
		}
		string text = list.Select((MapEventParty x) => Artem.BeastOf(x.Party.MemberRoster)).FirstOrDefault((string x) => x != null) ?? "deer";
		bool won = me.HasWinner && me.WinningSide == me.PlayerSide;
		List<string> ids = list.Select((MapEventParty x) => (x.Party.MobileParty == null) ? string.Empty : x.Party.MobileParty.StringId).ToList();
		string text2 = _hunts.FirstOrDefault((string h) => ids.Contains(h.Split('|')[0]));
		if (text2 != null)
		{
			_hunts.Remove(text2);
		}
		string b = text;
		string pen = text2;
		Later.Run(delegate
		{
			Ledger.Run(delegate
			{
				if (won)
				{
					HuntWon(b, pen);
				}
				else
				{
					HuntLost(b, pen);
				}
			});
		});
		return true;
	}

	internal void HuntWon(string beast, string pending)
	{
		Hero mainHero = Hero.MainHero;
		Settlement settlement = World.HereOrNearest();
		string text = ((settlement == null) ? "the wilds" : settlement.Name.ToString());
		_huntsWon++;
		Hero hero = Company.I.Officer("huntsman");
		hero?.AddSkillXp(DefaultSkills.Bow, 200f);
		mainHero.AddSkillXp(DefaultSkills.Riding, 100f);
		Life.I.Stress(-5);
		foreach (Hero item in (from h in Life.Companions()
			where h.PartyBelongedTo == MobileParty.MainParty
			select h).Take(3))
		{
			if (MBRandom.RandomFloat < 0.3f)
			{
				Life.I.Bond(item, 1);
			}
		}
		if (beast == "deer" || beast == "boar")
		{
			try
			{
				ItemObject @object = MBObjectManager.Instance.GetObject<ItemObject>("meat");
				if (@object != null)
				{
					int num = ((!(beast == "boar")) ? MBRandom.RandomInt(2, 5) : MBRandom.RandomInt(3, 7));
					MobileParty.MainParty.ItemRoster.AddToCounts(@object, num);
					Ledger.Note(num + " meat for the camp", 1);
				}
			}
			catch
			{
			}
		}
		if (Dangerous(beast))
		{
			Life i = Life.I;
			int n;
			switch (beast)
			{
			case "snowbear":
			case "bear":
			case "lion":
				n = 10;
				break;
			default:
				n = 5;
				break;
			}
			i.TraitPts("Valor", n);
		}
		if (beast == "deer" && MBRandom.RandomFloat < 0.04f)
		{
			World.I._lastTale = -999.0;
			World.I.Tell("brought down a white hart near " + text + ", a thing of legend", 1, null, settlement);
			Intrigue.I.Artifact(null, "the antlers of the white hart of " + text, "a white hart, brought down near " + text);
		}
		else
		{
			switch (beast)
			{
			case "snowbear":
				World.I._lastTale = -999.0;
				World.I.Tell("killed a snow bear beyond the Wall", 1, null, settlement);
				Intrigue.I.Artifact(null, "a snow bear's pelt", "the pelt of a snow bear killed beyond the Wall");
				break;
			case "bear":
				World.I.Tell("killed a bear near " + text, 1, null, settlement);
				if (MBRandom.RandomFloat < 0.5f)
				{
					Intrigue.I.Artifact(null, "a bearskin cloak from " + text, string.Concat("made from the bear ", mainHero.FirstName, " killed near ", text));
				}
				break;
			case "boar":
				World.I.Tell("killed a great boar near " + text, 1, null, settlement);
				if (MBRandom.RandomFloat < 0.35f)
				{
					Intrigue.I.Artifact(null, "the tusks of the boar of " + text, "taken from a great boar killed near " + text);
				}
				break;
			case "wolf":
				World.I.Tell("drove off a wolf pack near " + text, 1, null, settlement);
				break;
			case "lion":
				World.I.Tell("killed a hrakkar in Essos", 1, null, settlement);
				Intrigue.I.Artifact(null, "a hrakkar's pelt", "a lion's pelt from Essos");
				break;
			case "hyena":
				World.I.Tell("drove off a pack of hyenas in Essos", 1, null, settlement);
				break;
			}
		}
		if (pending == null)
		{
			return;
		}
		string[] array = pending.Split('|');
		Hero hero2 = Radiant.RH((array.Length <= 2) ? string.Empty : array[2]);
		switch (array[1])
		{
		case "lord":
		case "npc":
			if (hero2 != null)
			{
				Life.Rel(hero2, 8);
				Life.I.Bond(hero2, 1);
				World.Remember(string.Concat(mainHero.Name, " and ", hero2.Name, " hunted together near ", text, " and brought down ", Beast(beast), "."), new Hero[1] { hero2 });
				Intrigue.Popup("The hunt", Intrigue.Any(new string[3]
				{
					string.Concat("You ride back with ", Beast(beast), " slung between two horses and ", hero2.Name, " laughing beside you."),
					string.Concat(hero2.Name, " clasps your arm when it's done. \"A good day,\" ", Intrigue.He(hero2), " says, and means more than the hunt."),
					string.Concat("That night ", hero2.Name, " tells the story of the hunt at the fire - and gives you the best part in it.")
				}));
			}
			break;
		case "scheme":
			if (hero2 != null)
			{
				Intrigue.I.Progress(hero2, 22);
				Life.Rel(hero2, 5);
			}
			break;
		case "village":
		{
			Settlement settlement2 = Settlement.Find(array[2]);
			int num2 = MBRandom.RandomInt(150, 450);
			Intrigue.Gold(num2);
			if (settlement2 != null)
			{
				foreach (Hero notable in settlement2.Notables)
				{
					Life.Rel(notable, 6);
				}
				World.I.Tell(string.Concat("rid ", settlement2.Name, " of ", Beast(beast)), 1, null, settlement2);
			}
			Intrigue.Popup("The hunt", "The villagers of " + ((settlement2 == null) ? "the village" : settlement2.Name.ToString()) + " come out to see " + Beast(beast, 1) + " dead. The headman presses " + num2 + " gold on you, and a cask of their best.");
			break;
		}
		case "huntsman":
			if (hero != null)
			{
				Life.I.Bond(hero, 1);
			}
			break;
		}
	}

	internal void HuntLost(string beast, string pending)
	{
		Life.I.Stress(5);
		if (Dangerous(beast))
		{
			Life.I.TraitPts("Valor", -3);
		}
		if (pending != null)
		{
			string[] array = pending.Split('|');
			Hero hero = Radiant.RH((array.Length <= 2) ? string.Empty : array[2]);
			if (hero != null && (array[1] == "lord" || array[1] == "npc"))
			{
				Life.Rel(hero, 2);
			}
		}
		Cfg.Say(Rewards.Cap(Beast(beast, 1)) + " got the better of you this time.");
	}

	internal void HuntsDaily()
	{
		if (!Artem.Available)
		{
			return;
		}
		foreach (string item in _hunts.ToList())
		{
			string[] array = item.Split('|');
			double.TryParse(array[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var result);
			if (!(Radiant.Now < result))
			{
				_hunts.Remove(item);
				Hero hero = Radiant.RH(array[2]);
				if (hero != null && (array[1] == "lord" || array[1] == "npc"))
				{
					Life.Rel(hero, -2);
					Cfg.Say(string.Concat(hero.Name, " waited for you, and hunted without you."));
				}
			}
		}
		if (Mission.Current == null && Life.I.Cool("huntInvite", 288.0))
		{
			if (MBRandom.RandomFloat < 0.08f)
			{
				Life.I.Used("huntInvite");
				Later.Run(HuntInvite);
			}
			else if (MBRandom.RandomFloat < 0.06f)
			{
				Life.I.Used("huntInvite");
				Later.Run(VillageBeast);
			}
		}
	}

	internal void HuntInvite()
	{
		Hero host = (from h in Life.Near(lordsOnly: true)
			where (h.IsLord || Life.I.IsFriend(h)) && h.GetRelationWithPlayer() >= 0f && h != Hero.MainHero
			orderby Life.I.IsFriend(h) descending
			select h).ThenBy((Hero _) => MBRandom.RandomFloat).FirstOrDefault();
		if (host == null)
		{
			return;
		}
		string beast = Intrigue.Any((from x in BeastsHere(World.HereOrNearest())
			where x == "deer" || x == "boar" || x == "bear"
			select x).DefaultIfEmpty("deer").ToList());
		Life.I.Choose("An invitation", string.Concat(host.Name, " sends word: ", Intrigue.He(host), "'s riding out after ", Beast(beast), " and wants you along."), new List<Life.LifePick>
		{
			new Life.LifePick("Ride with " + Intrigue.Him(host), "The quarry will be on the map nearby - hunt it within three days", delegate
			{
				if (StartHunt(beast, "lord", host.StringId, 3) != null)
				{
					Cfg.Say("The hunt is on - look for " + Beast(beast, 1) + " nearby on the map.");
				}
			}),
			new Life.LifePick("Send your regrets", string.Empty, delegate
			{
				Life.Rel(host, -1);
			})
		});
	}

	internal void VillageBeast()
	{
		Settlement v = (from s in Settlement.All
			where s.IsVillage
			orderby s.GetPosition2D.DistanceSquared(MobileParty.MainParty.GetPosition2D)
			select s).FirstOrDefault();
		if (v == null || v.GetPosition2D.Distance(MobileParty.MainParty.GetPosition2D) > 30f)
		{
			return;
		}
		string beast = Intrigue.Any((from x in BeastsHere(v)
			where x != "deer"
			select x).DefaultIfEmpty("wolf").ToList());
		string text = ((beast == "wolf") ? "Wolves have been taking the sheep, and last night a child was bitten." : ((beast == "boar") ? "A boar the size of a pony has torn up half the fields and gored a man." : ((beast == "bear") ? "A bear has been at the beehives and the byres, and the men won't go into the woods." : ((beast == "snowbear") ? "A snow bear has come down out of the north, and it's taken two men already." : ((!(beast == "lion")) ? "Hyenas have been digging up the graves." : "A lion has been taking goats from the herds, bold as you please.")))));
		Life.I.Choose("Trouble at " + v.Name, string.Concat("The headman of ", v.Name, " comes out to meet you, cap in hand. ", text), new List<Life.LifePick>
		{
			new Life.LifePick("We'll deal with it", "The beast will be near the village - hunt it within five days. The village will pay", delegate
			{
				if (StartHunt(beast, "village", v.StringId, 5, v) != null)
				{
					Cfg.Say(string.Concat("Find ", Beast(beast, 1), " near ", v.Name, "."));
				}
			}),
			new Life.LifePick("Give them coin for a hunter (50 gold)", "Generosity rises", delegate
			{
				Intrigue.Gold(-50);
				Life.I.TraitPts("Generosity", 5);
			}),
			new Life.LifePick("Not your problem", string.Empty, delegate
			{
				foreach (Hero notable in v.Notables)
				{
					Life.Rel(notable, -2);
				}
			})
		});
	}

	internal void AddHuntMenus(CampaignGameStarter st)
	{
		string[] array = new string[2] { "practice_drills_menu", "village" };
		foreach (string text in array)
		{
			try
			{
				st.AddGameMenuOption(text, "wk_huntsman_" + text, "{=!}Send your huntsman out for game", delegate(MenuCallbackArgs a)
				{
					if (!Artem.Available)
					{
						return false;
					}
					a.optionLeaveType = GameMenuOption.LeaveType.Default;
					if (Company.I.Officer("huntsman") == null)
					{
						a.IsEnabled = false;
						a.Tooltip = new TextObject("{=!}You have no huntsman. Name one from \"Your company\".");
					}
					else if (!Life.I.Cool("huntsman", 72.0))
					{
						a.IsEnabled = false;
						a.Tooltip = new TextObject("{=!}Your huntsman was out only recently.");
					}
					return true;
				}, delegate
				{
					Later.Run(delegate
					{
						Life.I.Used("huntsman");
						Hero hero = Company.I.Officer("huntsman");
						string text2 = Intrigue.Any((from x in BeastsHere(World.HereOrNearest())
							where x == "deer" || x == "boar"
							select x).DefaultIfEmpty("deer").ToList());
						if (StartHunt(text2, "huntsman", (hero == null) ? string.Empty : hero.StringId, 3) != null)
						{
							Cfg.Say(((hero == null) ? "Your huntsman" : hero.Name.ToString()) + " has found " + Beast(text2) + " close by - it's on the map.");
						}
					});
				});
			}
			catch (Exception ex)
			{
				Cfg.Log("hunt menu " + text + ": " + ex.Message);
			}
		}
	}

	internal bool SchemeHunt(Hero t, string beast)
	{
		return Artem.Available && StartHunt(beast, "scheme", t.StringId, 3) != null;
	}

	public static void RegisterHuntActions()
	{
		try
		{
			if (AppDomain.CurrentDomain.GetAssemblies().Any((Assembly a) => a.GetName().Name == "AIInfluence.Modding"))
			{
				HuntActionsImpl();
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("hunt actions: " + ex.Message);
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void HuntActionsImpl()
	{
		Mender.Register("WesterosKings", new ModAction
		{
			Name = "go_hunting",
			Usage = "go_hunting",
			Description = "You and the player agree to go hunting together, now. Use only when a hunt has truly been proposed and agreed to in the conversation.",
			IsAvailable = delegate(PromptTurn t)
			{
				try
				{
					World me2 = World.Me;
					if (me2 == null || t == null || t.Speaker == null || !Artem.Available)
					{
						return false;
					}
					Hero h = Radiant.RH(t.Speaker.Id);
					return h != null && h.GetRelationWithPlayer() >= 0f && !I._hunts.Any((string x) => x.Split('|')[2] == h.StringId);
				}
				catch
				{
					return false;
				}
			},
			Execute = delegate(ModActionCall c)
			{
				string sid = ((c.Line == null) ? null : c.Line.SpeakerId);
				Rewards.AiiQ.Enqueue(delegate
				{
					World me = World.Me;
					Hero hero = Radiant.RH(sid);
					if (me != null && hero != null)
					{
						string text = Intrigue.Any((from x in BeastsHere(World.HereOrNearest())
							where x != "lion" && x != "hyena" && x != "snowbear"
							select x).DefaultIfEmpty("deer").ToList());
						if (I.StartHunt(text, "npc", hero.StringId, 3) != null)
						{
							Cfg.Say(string.Concat("You've agreed to hunt with ", hero.Name, " - ", Beast(text, 1), " is on the map nearby."));
						}
					}
				});
			}
		});
		Cfg.Log("AI Influence: go_hunting offered.");
	}
}
