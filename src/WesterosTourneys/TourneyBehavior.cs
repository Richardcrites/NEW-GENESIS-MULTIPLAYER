using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.TournamentGames;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ObjectSystem;

namespace Tourneys;

public class TourneyBehavior : CampaignBehaviorBase
{
	public static TourneyBehavior I;

	private HashSet<string> _done = new HashSet<string>();

	private static readonly ConcurrentQueue<Action> Pending = new ConcurrentQueue<Action>();

	private static readonly string[] HedgeFirst = new string[16]
	{
		"Harlon", "Wyl", "Tommard", "Addam", "Uthor", "Alyn", "Morgan", "Garrod", "Rolland", "Clement",
		"Danos", "Ormund", "Hugor", "Lyle", "Jon", "Owen"
	};

	private static readonly string[] HedgeOf = new string[16]
	{
		"of the Red Fork", "of the Weeping Willow", "of the Kingswood", "of Standfast", "of the Boar", "of the Three Rivers", "of the Blackmarsh", "of the Crossroads", "of the Green Apple", "of the Holly",
		"of the Pennytree", "of the Dry Well", "of the Broken Shield", "of the Mummer's Ford", "of the Saltpans", "of the Kingsroad"
	};

	public TourneyBehavior()
	{
		I = this;
	}

	public override void RegisterEvents()
	{
		CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, Session);
	}

	public override void SyncData(IDataStore dataStore)
	{
		string data = ((!dataStore.IsSaving) ? null : string.Join(";", _done));
		dataStore.SyncData("wtourney_done", ref data);
		if (dataStore.IsLoading)
		{
			_done = new HashSet<string>((data ?? string.Empty).Split(new char[1] { ';' }, StringSplitOptions.RemoveEmptyEntries));
		}
	}

	public static void Later(Action a)
	{
		Pending.Enqueue(a);
	}

	public static void Pump()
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
				Cfg.Log("later: " + ex);
			}
		}
	}

	private static string Key(Settlement s, string what)
	{
		int num = 0;
		try
		{
			TournamentGame tournamentGame = Campaign.Current.TournamentManager.GetTournamentGame(s.Town);
			if (tournamentGame != null)
			{
				num = (int)tournamentGame.CreationTime.ToDays;
			}
		}
		catch
		{
		}
		return s.StringId + ":" + num + ":" + what;
	}

	private void Session(CampaignGameStarter st)
	{
		st.AddGameMenuOption("town", "wtourney_joust", "{=!}Ride in the joust", (MenuCallbackArgs a) => Can(a, "joust", "The lists are set up beyond the walls. Knights ride three passes with the lance; a point for each hit, and a fall ends it."), delegate
		{
			Later(delegate
			{
				Enter("joust");
			});
		}, isLeave: false, 2);
		st.AddGameMenuOption("town", "wtourney_melee", "{=!}Fight in the grand melee", (MenuCallbackArgs a) => Can(a, "melee", "Knights on foot, every man for himself, until one is left standing. A beaten man yields."), delegate
		{
			Later(delegate
			{
				Enter("melee");
			});
		}, isLeave: false, 3);
	}

	private bool Can(MenuCallbackArgs a, string what, string tip)
	{
		Settlement currentSettlement = Settlement.CurrentSettlement;
		if (currentSettlement == null || !currentSettlement.IsTown || currentSettlement.Town == null)
		{
			return false;
		}
		bool flag;
		try
		{
			flag = currentSettlement.Town.HasTournament;
		}
		catch
		{
			flag = false;
		}
		if (!flag)
		{
			return false;
		}
		a.optionLeaveType = GameMenuOption.LeaveType.Mission;
		if (_done.Contains(Key(currentSettlement, what)))
		{
			a.IsEnabled = false;
			a.Tooltip = new TextObject("{=!}You've had your turn at this tourney.");
		}
		else if (what == "joust" && Gear.Lance(Hero.MainHero.CharacterObject, currentSettlement) == null)
		{
			a.IsEnabled = false;
			a.Tooltip = new TextObject("{=!}There's no lance to be had.");
		}
		else
		{
			a.Tooltip = new TextObject("{=!}" + tip);
		}
		return true;
	}

	private void Enter(string what)
	{
		Settlement s = Settlement.CurrentSettlement;
		if (s == null)
		{
			return;
		}
		if (what == "joust" && Cfg.S.Mystery)
		{
			InformationManager.ShowInquiry(new InquiryData("The lists at " + s.Name, "The heralds will cry your name - or you may ride under a plain shield, a mystery knight, and unhelm only if you win.", isAffirmativeOptionShown: true, isNegativeOptionShown: true, "Under my own name", "Under a plain shield", delegate
			{
				Later(delegate
				{
					Ride(s, what, mystery: false);
				});
			}, delegate
			{
				Later(delegate
				{
					Ride(s, what, mystery: true);
				});
			}, string.Empty), pauseGameActiveState: true);
		}
		else
		{
			Ride(s, what, mystery: false);
		}
	}

	private void Ride(Settlement s, string what, bool mystery)
	{
		List<Rider> riders = Field(s, (!(what == "joust")) ? Cfg.S.MeleeSize : Cfg.S.Jousters, what, mystery);
		if (riders.Count < 2)
		{
			Cfg.Say("There aren't enough knights here to make a " + what + ".");
			return;
		}
		_done.Add(Key(s, what));
		string sid = s.StringId;
		try
		{
			if (PlayerEncounter.Current != null)
			{
				if (PlayerEncounter.InsideSettlement)
				{
					PlayerEncounter.LeaveSettlement();
				}
				PlayerEncounter.Finish();
			}
			if (MobileParty.MainParty.CurrentSettlement != null)
			{
				LeaveSettlementAction.ApplyForParty(MobileParty.MainParty);
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("leave: " + ex.Message);
		}
		Later(delegate
		{
			MissionLogic logic = ((!(what == "joust")) ? ((FieldLogic)new MeleeLogic(sid, riders)) : ((FieldLogic)new JoustLogic(sid, riders, mystery)));
			if (!Scene.Open(logic, what))
			{
				_done.Remove(Key(Settlement.Find(sid), what));
			}
		});
	}

	public static List<Rider> Field(Settlement s, int size, string what, bool mystery)
	{
		Hero me = Hero.MainHero;
		List<Rider> list = new List<Rider>();
		list.Add(new Rider
		{
			Hero = me,
			E = new Entrant
			{
				Id = me.StringId,
				Name = ((!mystery) ? me.Name.ToString() : "the Mystery Knight"),
				IsPlayer = true,
				Skill = Skill(me.CharacterObject, what)
			}
		});
		List<Hero> list2 = (from h in Hero.AllAliveHeroes
			where h != me && h.IsLord && h.IsActive && !h.IsChild && !h.IsPrisoner && h.Age >= 16f && h.Age <= 55f && (!h.IsFemale || h.GetSkillValue(DefaultSkills.Polearm) >= 100) && (h.CurrentSettlement == s || (h.PartyBelongedTo != null && h.PartyBelongedTo.CurrentSettlement == s))
			orderby Skill(h.CharacterObject, what) descending
			select h).Take(size - 1).ToList();
		foreach (Hero item in list2)
		{
			list.Add(new Rider
			{
				Hero = item,
				E = new Entrant
				{
					Id = item.StringId,
					Name = item.Name.ToString(),
					Skill = Skill(item.CharacterObject, what)
				}
			});
		}
		List<CharacterObject> list3 = HedgeKnights(s, what).ToList();
		int num = 0;
		while (list.Count < size && list3.Count > 0)
		{
			CharacterObject characterObject = list3[num % list3.Count];
			num++;
			list.Add(new Rider
			{
				Troop = characterObject,
				E = new Entrant
				{
					Id = characterObject.StringId + "#" + num,
					Name = HedgeName(num),
					Skill = Skill(characterObject, what)
				}
			});
			if (num > 64)
			{
				break;
			}
		}
		return list;
	}

	private static string HedgeName(int k)
	{
		return "Ser " + HedgeFirst[k * 7 % HedgeFirst.Length] + " " + HedgeOf[(k * 5 + 3) % HedgeOf.Length];
	}

	private static IEnumerable<CharacterObject> HedgeKnights(Settlement s, string what)
	{
		CultureObject cul = s.Culture;
		List<CharacterObject> list = (from c in MBObjectManager.Instance.GetObjectTypeList<CharacterObject>()
			where c != null && !c.IsHero && c.Tier >= 4 && c.Occupation == Occupation.Soldier && (what != "joust" || c.IsMounted)
			select c).ToList();
		List<CharacterObject> list2 = list.Where((CharacterObject c) => c.Culture == cul).ToList();
		List<CharacterObject> source = ((list2.Count < 3) ? list : list2).OrderByDescending((CharacterObject c) => c.Tier).Take(12).ToList();
		return source.OrderBy((CharacterObject x) => MBRandom.RandomInt(1000));
	}

	public static int Skill(CharacterObject c, string what)
	{
		try
		{
			return (!(what == "joust")) ? (c.GetSkillValue(DefaultSkills.OneHanded) + c.GetSkillValue(DefaultSkills.Athletics)) : (c.GetSkillValue(DefaultSkills.Riding) + c.GetSkillValue(DefaultSkills.Polearm));
		}
		catch
		{
			return 100;
		}
	}

	public void JoustOver(string sid, Bracket b, Entrant me, bool mystery, List<string> story)
	{
		Settlement s = Settlement.Find(sid);
		Entrant champion = b.Champion;
		Hero mainHero = Hero.MainHero;
		string text = ((s == null) ? "the tourney" : s.Name.ToString());
		if (champion == null)
		{
			return;
		}
		if (champion.IsPlayer)
		{
			float renownValue = Cfg.S.JoustRenown * ((!mystery) ? 1f : 1.5f);
			GiveGoldAction.ApplyBetweenCharacters(null, mainHero, Cfg.S.JoustPurse);
			GainRenownAction.Apply(mainHero, renownValue);
			Cfg.Say((!mystery) ? ("Champion of the joust at " + text + "!") : string.Concat("You unhelm before the stands - the mystery knight is ", mainHero.Name, "! Champion of the joust at ", text, "."));
			Later(delegate
			{
				Queen(s, mystery);
			});
		}
		else
		{
			if (me.Wins > 0)
			{
				GainRenownAction.Apply(mainHero, (float)me.Wins * 2f);
			}
			Cfg.Say(champion.Name + " is champion of the joust at " + text + ((me.Wins <= 0) ? "." : ("; you won " + me.Wins + " match" + ((me.Wins <= 1) ? string.Empty : "es") + ".")));
		}
		if (Cfg.S.AiNotes)
		{
			Notes(s, story, champion.IsPlayer, mystery, "joust");
		}
	}

	public void MeleeOver(string sid, Entrant champ, int place, int field, List<string> story)
	{
		Settlement settlement = Settlement.Find(sid);
		Hero mainHero = Hero.MainHero;
		string text = ((settlement == null) ? "the tourney" : settlement.Name.ToString());
		if (champ != null && champ.IsPlayer)
		{
			GiveGoldAction.ApplyBetweenCharacters(null, mainHero, Cfg.S.MeleePurse);
			GainRenownAction.Apply(mainHero, Cfg.S.MeleeRenown);
			Cfg.Say("The last man standing in the melee at " + text + " - champion!");
		}
		else
		{
			if (place > 0 && place <= Math.Max(2, field / 4))
			{
				GainRenownAction.Apply(mainHero, 3f);
			}
			Cfg.Say(((champ == null) ? ("The melee at " + text + " is over") : (champ.Name + " wins the melee at " + text)) + ((place <= 0) ? "." : ("; you were " + Ord(place) + " of " + field + ".")));
		}
		if (Cfg.S.AiNotes)
		{
			Notes(settlement, story, champ?.IsPlayer ?? false, mystery: false, "melee");
		}
	}

	private static string Ord(int n)
	{
		int num = n % 100;
		if (num >= 11 && num <= 13)
		{
			return n + "th";
		}
		return (n % 10) switch
		{
			1 => n + "st", 
			2 => n + "nd", 
			3 => n + "rd", 
			_ => n + "th", 
		};
	}

	private void Queen(Settlement s, bool mystery)
	{
		if (s == null)
		{
			return;
		}
		List<Hero> list = (from h in Hero.AllAliveHeroes
			where h.IsFemale && !h.IsChild && h.Age >= 14f && h.IsActive && h != Hero.MainHero && (h.CurrentSettlement == s || (h.Clan != null && s.OwnerClan == h.Clan))
			orderby (h.Spouse != null) ? 1 : 0
			select h).Take(30).ToList();
		if (list.Count == 0)
		{
			Cfg.Say("There's no lady in the stands to crown - you lay the crown of roses on the lists.");
			return;
		}
		List<InquiryElement> inquiryElements = list.Select((Hero h) => new InquiryElement(h.StringId, h.Name.ToString() + ((h.Clan == null) ? string.Empty : string.Concat(" (", h.Clan.Name, ")")), null, isEnabled: true, (h.Spouse == null) ? "Unwed." : string.Concat("Wife of ", h.Spouse.Name, "."))).ToList();
		MBInformationManager.ShowMultiSelectionInquiry(new MultiSelectionInquiryData("The Queen of Love and Beauty", "The champion rides along the stands with a crown of winter roses on the point of his lance. Whose lap does it fall in?", inquiryElements, isExitShown: false, 1, 1, "Crown her", null, delegate(List<InquiryElement> sel)
		{
			if (sel != null && sel.Count != 0)
			{
				Hero h2 = Hero.FindFirst((Hero x) => x.StringId == (string)sel[0].Identifier);
				if (h2 != null)
				{
					Later(delegate
					{
						ChangeRelationAction.ApplyPlayerRelation(h2, 10, affectRelatives: false);
						if (h2.Spouse != null)
						{
							ChangeRelationAction.ApplyPlayerRelation(h2.Spouse, -5, affectRelatives: false);
						}
						Cfg.Say(string.Concat("You crown ", h2.Name, " Queen of Love and Beauty.", (h2.Spouse == null) ? string.Empty : " Her husband is not pleased."));
						if (Cfg.S.AiNotes)
						{
							Aii.Note(h2.StringId, string.Concat(Hero.MainHero.Name, (!mystery) ? string.Empty : ", who rode as a mystery knight under a plain shield,", " won the joust at ", s.Name, " on ", CampaignTime.Now.ToString(), " and crowned you Queen of Love and Beauty before all the lords there - the crown of roses laid in your lap from the point of his lance."));
						}
					});
				}
			}
		}, null, string.Empty), pauseGameActiveState: true);
	}

	private static void Notes(Settlement s, List<string> story, bool iWon, bool mystery, string what)
	{
		if (s == null || story == null || story.Count == 0)
		{
			return;
		}
		string text = Hero.MainHero.Name.ToString();
		string text2 = string.Concat("At the tourney at ", s.Name, " (", CampaignTime.Now.ToString(), "), in the ", what, ": ", string.Join(" ", story.Take(8)), (!iWon || !mystery) ? string.Empty : (" The mystery knight who won it unhelmed: it was " + text + "."));
		HashSet<string> hashSet = new HashSet<string>();
		foreach (Hero item in Hero.AllAliveHeroes.Where((Hero h) => h.IsLord && h != Hero.MainHero && (h.CurrentSettlement == s || (h.PartyBelongedTo != null && h.PartyBelongedTo.CurrentSettlement == s))).Take(25))
		{
			if (hashSet.Add(item.StringId))
			{
				Aii.Note(item.StringId, text2);
			}
		}
		Hero hero = ((s.OwnerClan == null) ? null : s.OwnerClan.Leader);
		if (hero != null && hashSet.Add(hero.StringId))
		{
			Aii.Note(hero.StringId, text2);
		}
	}
}
