using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Locations;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace WesterosKings;

public class Knighting : WkSystem
{
	public KnightingState St = new KnightingState();

	internal bool Opening;

	private float _openWait;

	public const string Charges = "\"In the name of the Warrior, I charge you to be brave. In the name of the Father, I charge you to be just. In the name of the Mother, I charge you to defend the innocent.\"";

	private Settlement _septOffer;

	public override string Name => "knighting";

	public static Knighting I => WkBehavior.Get<Knighting>();

	public CerKind Kind => (CerKind)St.Kind;

	public Hero Knight => W.H(St.KnightId);

	public static string AriseLine => string.Concat("Arise, ", Hero.MainHero.Name, ", a knight of the Seven Kingdoms.");

	public override object SaveState()
	{
		return St;
	}

	public override void LoadState(string json)
	{
		St = WkSystem.FromJson<KnightingState>(json);
	}

	public override void Session(CampaignGameStarter st)
	{
		st.AddPlayerLine("wk2_ask_knight", "hero_main_options", "wk2_knight_reply", "{=!}Ser, I have proven myself. I would kneel and rise a knight.", () => !Squire.I.St.IsKnight && Squire.IsKnight(Hero.OneToOneConversationHero) && St.SeptId.Length == 0, null, 120, delegate(out TextObject why)
		{
			List<string> list = Squire.I.KnightingGaps(Hero.OneToOneConversationHero);
			why = ((list.Count != 0) ? new TextObject("{=!}Not yet: " + string.Join(", ", list)) : TextObject.GetEmpty());
			return list.Count == 0;
		});
		st.AddDialogLine("wk2_knight_sept", "wk2_knight_reply", "close_window", "{=!}{WK2_SEPT_LINE}", delegate
		{
			Hero oneToOneConversationHero2 = Hero.OneToOneConversationHero;
			_septOffer = null;
			if (!Cfg.S.KnightInSept || Settlement.CurrentSettlement != null || !Follow.I.IsFollowing(oneToOneConversationHero2) || oneToOneConversationHero2.PartyBelongedTo == null)
			{
				return false;
			}
			_septOffer = SeptFor(oneToOneConversationHero2.PartyBelongedTo);
			if (_septOffer == null)
			{
				return false;
			}
			MBTextManager.SetTextVariable("WK2_SEPT_LINE", string.Concat("Your deeds speak for you. But not here, in the dust of the road. You'll kneel in the sept at ", _septOffer.Name, ", before the Seven, as a knight should be made. We ride for it now."));
			return true;
		}, delegate
		{
			Hero oneToOneConversationHero = Hero.OneToOneConversationHero;
			Settlement septOffer = _septOffer;
			if (septOffer != null)
			{
				Ui.LeaveMapEncounter();
				St.SeptId = septOffer.StringId;
				St.KnightId = oneToOneConversationHero.StringId;
				St.SeptUntil = W.Hours + 240.0;
				KnightMind.I.SetPlan(oneToOneConversationHero, "knighting", septOffer, 6f, "to knight his squire in the sept at " + septOffer.Name, promised: true, 10.0, 48.0);
				Aii.Note(oneToOneConversationHero, string.Concat("You promised to knight your squire ", Hero.MainHero.Name, " in the sept at ", septOffer.Name, ", and turned your company for it."));
			}
		}, 110);
		st.AddDialogLine("wk2_knight_now", "wk2_knight_reply", "close_window", "{=!}Your deeds speak for you. Kneel.", () => true, delegate
		{
			Ui.LeaveMapEncounter();
			Hero j = Hero.OneToOneConversationHero;
			Campaign.Current.ConversationManager.ConversationEndOneShot += delegate
			{
				Dub(j);
			};
		});
		string[] array = new string[2] { "town", "castle" };
		foreach (string text in array)
		{
			st.AddGameMenuOption(text, "wk2_hold_ceremony_" + text, "{=!}{WK2_CER_OPT}", delegate(MenuCallbackArgs a)
			{
				if (!Cfg.S.KnightingCeremony || !Squire.I.St.IsKnight || St.Held)
				{
					return false;
				}
				Hero hero2 = Hero.FindFirst((Hero h) => h.IsAlive && h.Name != null && h.Name.ToString() == Squire.I.St.KnightedBy);
				if (hero2 == null)
				{
					return false;
				}
				MBTextManager.SetTextVariable("WK2_CER_OPT", "Hold your knighting in the sept, with " + hero2.Name);
				a.optionLeaveType = GameMenuOption.LeaveType.Mission;
				if (hero2.CurrentSettlement != Settlement.CurrentSettlement)
				{
					a.IsEnabled = false;
					a.Tooltip = new TextObject(string.Concat("{=!}", hero2.Name, " must be here."));
				}
				return true;
			}, delegate
			{
				Hero hero = Hero.FindFirst((Hero h) => h.IsAlive && h.Name != null && h.Name.ToString() == Squire.I.St.KnightedBy);
				if (hero != null)
				{
					Queue(hero, hedge: false, valor: false);
				}
			});
		}
	}

	private static Settlement SeptFor(MobileParty p)
	{
		bool essos = W.InEssos(p);
		return (from s in Settlement.All
			where s.IsTown && !s.IsUnderSiege && W.IsEssos(s) == essos && !W.AtWar(s.MapFaction, p.MapFaction) && W.Dist(p, s) <= Cfg.S.KnightSeptMaxDistance
			orderby W.Dist(p, s)
			select s).FirstOrDefault();
	}

	public override void Hourly()
	{
		if (St.SeptId.Length != 0)
		{
			Settlement settlement = W.S(St.SeptId);
			Hero knight = Knight;
			if (Squire.I.St.IsKnight || settlement == null || knight == null || !knight.IsAlive)
			{
				St.SeptId = string.Empty;
			}
			else if (W.Hours > St.SeptUntil)
			{
				St.SeptId = string.Empty;
				KnightMind.I.ClearPlan(knight);
				Ui.Tell("sept_lapsed", 2, "The sept", string.Concat("The knighting at ", settlement.Name, " didn't happen. Ask ", knight.Name, " again."));
			}
			else if (Settlement.CurrentSettlement == settlement && knight.CurrentSettlement == settlement && Mission.Current == null)
			{
				St.SeptId = string.Empty;
				KnightMind.I.ClearPlan(knight);
				Cfg.Log(string.Concat("Knighting at ", settlement.Name, ", as ", knight.Name, " promised."));
				Dub(knight);
			}
		}
	}

	public void Dub(Hero lord)
	{
		try
		{
			SquireState st = Squire.I.St;
			Hero mainHero = Hero.MainHero;
			st.IsKnight = true;
			st.IsSquire = false;
			st.KnightedBy = ((lord == null) ? string.Empty : lord.Name.ToString());
			if (Cfg.S.AddSerToName && !mainHero.Name.ToString().StartsWith("Ser ", StringComparison.Ordinal))
			{
				mainHero.SetName(new TextObject("{=!}Ser " + mainHero.FirstName), mainHero.FirstName);
			}
			if (Cfg.S.RenownForKnighthood > 0)
			{
				GainRenownAction.Apply(mainHero, Cfg.S.RenownForKnighthood);
			}
			if (lord != null)
			{
				ChangeRelationAction.ApplyPlayerRelation(lord, 10);
			}
			Cfg.Log("Knighted by " + st.KnightedBy + ".");
			if (Cfg.S.KnightingCeremony && lord != null)
			{
				Queue(lord, Squire.IsHedgeKnight(lord) || !lord.IsLord, st.FieldValor && Settlement.CurrentSettlement == null);
				return;
			}
			Ui.TellNow("Arise, Ser " + mainHero.FirstName, "The flat of the blade touches your shoulder. " + ((lord == null) ? "Your knight" : lord.Name.ToString()) + " speaks the words:\n\n" + "\"In the name of the Warrior, I charge you to be brave. In the name of the Father, I charge you to be just. In the name of the Mother, I charge you to defend the innocent.\"".Trim('"') + "\n\nThe blade touches your other shoulder.\n\n\"" + AriseLine + "\"", "I swear it");
			After(new List<Hero>());
		}
		catch (Exception ex)
		{
			Cfg.Log("dub: " + ex);
		}
	}

	public void Queue(Hero knight, bool hedge, bool valor)
	{
		Settlement currentSettlement = Settlement.CurrentSettlement;
		St.Kind = (hedge ? 1 : (valor ? 2 : ((currentSettlement == null || (!currentSettlement.IsTown && !currentSettlement.IsCastle)) ? 1 : 0)));
		St.KnightId = knight.StringId;
		St.SettlementId = ((currentSettlement == null) ? string.Empty : currentSettlement.StringId);
		St.Pending = true;
		Cfg.Log(string.Concat("Ceremony queued: ", Kind, " by ", knight.Name, (currentSettlement == null) ? string.Empty : (" at " + currentSettlement.Name)));
		Scheduler.Offer("ceremony", 99, Open, 24.0);
	}

	private void Open()
	{
		St.Pending = false;
		Hero knight = Knight;
		if (knight == null || !knight.IsAlive)
		{
			Fallback();
			return;
		}
		Settlement settlement = W.S(St.SettlementId);
		if (Kind == CerKind.Sept && settlement != null && Settlement.CurrentSettlement == settlement && knight.CurrentSettlement == settlement)
		{
			Location location = ((settlement.LocationComplex == null) ? null : settlement.LocationComplex.GetLocationWithId("lordshall"));
			if (location != null)
			{
				int upgradeLevel = ((settlement.Town == null) ? 1 : settlement.Town.GetWallLevel());
				string text = ((!string.IsNullOrWhiteSpace(Cfg.S.CeremonySeptScene)) ? Cfg.S.CeremonySeptScene.Trim() : location.GetSceneName(upgradeLevel));
				Opening = true;
				_openWait = 0f;
				try
				{
					CampaignMission.OpenIndoorMission(text, upgradeLevel, location, null);
				}
				catch (Exception ex)
				{
					Cfg.Log("sept scene failed (" + ex.Message + "), using the hall");
					CampaignMission.OpenIndoorMission(location.GetSceneName(upgradeLevel), upgradeLevel, location, null);
				}
				Cfg.Log("Ceremony: sept scene " + text + " at " + settlement.Name);
				return;
			}
		}
		if (Kind == CerKind.Sept)
		{
			St.Kind = 1;
		}
		if (Mods.Drills && Settlement.CurrentSettlement == null && MobileParty.MainParty.MapEvent == null && PracticeDrills.CanStart() == null)
		{
			Opening = true;
			_openWait = 0f;
			if (PracticeDrills.Start(march: true))
			{
				Cfg.Log(string.Concat("Ceremony: march scene (", Kind, ") with ", knight.Name));
				return;
			}
			Opening = false;
		}
		Fallback();
	}

	public override void Tick(float dt)
	{
		if (Opening)
		{
			if (Mission.Current != null)
			{
				_openWait = 0f;
			}
			else if ((_openWait += dt) > 15f)
			{
				Opening = false;
				Cfg.Log("Ceremony: no scene opened - the words only.");
				Fallback();
			}
		}
	}

	public override void OnMission(Mission m)
	{
		if (!Opening)
		{
			return;
		}
		Opening = false;
		try
		{
			m.AddMissionBehavior(new CeremonyLogic());
			Cfg.Log("Ceremony logic added.");
		}
		catch (Exception ex)
		{
			Cfg.Log("ceremony logic: " + ex.Message);
		}
	}

	private void Fallback()
	{
		List<Tuple<string, string>> source = Lines(Kind);
		Ui.TellNow("Arise, Ser " + Hero.MainHero.FirstName, string.Join("\n\n", source.Select((Tuple<string, string> l) => ((l.Item1 == "septon") ? "The septon: " : ((!(l.Item1 == "you")) ? string.Empty : "You: ")) + l.Item2)), "I swear it", delegate
		{
			After(null);
		});
	}

	public static List<Tuple<string, string>> Lines(CerKind kind)
	{
		string text = Hero.MainHero.Name.ToString();
		List<Tuple<string, string>> list = new List<Tuple<string, string>>();
		Func<string, string, Tuple<string, string>> func = Tuple.Create;
		switch (kind)
		{
		case CerKind.Sept:
			list.Add(func("septon", "You kept your vigil through the night before the Seven. Now kneel, and be anointed. With the seven oils I mark you - for the Father's justice, the Mother's mercy, the Warrior's courage, the Smith's strength, the Maiden's innocence, the Crone's wisdom, and the Stranger, before whom every man stands equal at the last."));
			list.Add(func("knight", text + ". In the name of the Warrior, I charge you to be brave."));
			list.Add(func("knight", "In the name of the Father, I charge you to be just."));
			list.Add(func("knight", "In the name of the Mother, I charge you to defend the innocent."));
			list.Add(func("you", "I swear it, by the Seven."));
			list.Add(func("knight", AriseLine));
			break;
		case CerKind.Roadside:
			list.Add(func("knight", "I've no sept to give you, no septon, no oils, no lord's hall. Only this sword and the words that were given to me, the same way, on a road much like this one. Kneel."));
			list.Add(func("knight", "\"In the name of the Warrior, I charge you to be brave. In the name of the Father, I charge you to be just. In the name of the Mother, I charge you to defend the innocent.\"".Trim('"')));
			list.Add(func("you", "I swear it, ser."));
			list.Add(func("knight", AriseLine));
			list.Add(func("knight", "There's lords who'll call you less than a knight for how you were made. Prove them wrong."));
			break;
		default:
			list.Add(func("knight", "There's blood on you yet, and every drop of it earned. I'll not wait on septons and oils for this. Kneel, here, among the dead."));
			list.Add(func("knight", "\"In the name of the Warrior, I charge you to be brave. In the name of the Father, I charge you to be just. In the name of the Mother, I charge you to defend the innocent.\"".Trim('"')));
			list.Add(func("you", "I swear it."));
			list.Add(func("knight", AriseLine));
			list.Add(func("knight", "Knighted on the field, as the best of them were."));
			break;
		}
		return list;
	}

	public string Context()
	{
		Squire i = Squire.I;
		List<string> list = new List<string>();
		list.Add("they served you as squire for " + i.ServiceYears.ToString("0.#") + " years");
		List<string> list2 = list;
		if (i.St.Deeds > 0)
		{
			list2.Add(i.St.Deeds + " deeds to their name");
		}
		if (i.St.TourneyWins > 0)
		{
			list2.Add(i.St.TourneyWins + " tourney win(s)");
		}
		if (i.St.FieldValor)
		{
			list2.Add("valor shown in the field");
		}
		if (Story.I.St.HouseName.Length > 0)
		{
			list2.Add("of " + ((Story.I.Orig != Origin.Bastard) ? string.Empty : "a bastard line of ") + "House " + Story.I.St.HouseName);
		}
		return string.Join("; ", list2) + ".";
	}

	public void After(List<Hero> witnesses)
	{
		St.Held = true;
		Hero i = Knight;
		Hero me = Hero.MainHero;
		Settlement settlement = W.S(St.SettlementId) ?? W.Here();
		string text = ((settlement == null) ? "the road" : settlement.Name.ToString());
		string text2 = ((Kind == CerKind.Sept) ? ("anointed in the sept at " + text + " after a night's vigil, and dubbed before witnesses") : ((Kind != CerKind.Roadside) ? ("knighted on the field after battle near " + text + ", for valor") : ("dubbed on the road near " + text + ", with no sept, no septon and no oils")));
		string text3 = string.Concat(me.Name, " was ", text2, (i == null) ? string.Empty : (", by " + i.Name), ".");
		Cfg.Log("Ceremony done: " + text3);
		if (i != null)
		{
			Aii.Note(i, string.Concat("You knighted ", me.Name, " yourself: ", text3, " You spoke the charges, and they swore. You feel the pride a knight feels in the knight he has made."));
		}
		foreach (Hero item in (witnesses ?? new List<Hero>()).Where((Hero x) => x != null && x != i).Take(12))
		{
			Aii.Note(item, "You stood witness when " + text3);
		}
		Aii.Regional(settlement, (Kind != 0) ? Cfg.S.TaleNotableReach : Cfg.S.TaleLegendReach, text3);
		try
		{
			World.I.Tell("was made a knight" + ((i == null) ? string.Empty : (" by " + i.Name)), 1, null, settlement);
			World.Remember(text3, (witnesses ?? new List<Hero>()).Concat((i == null) ? new Hero[0] : new Hero[1] { i }));
		}
		catch (Exception ex)
		{
			Cfg.Log("knighting tale: " + ex.Message);
		}
		if (Cfg.S.KnightingGift && i != null)
		{
			CerKind kind = Kind;
			Later.Run(delegate
			{
				try
				{
					Rewards.I.KnightingGift(i, kind);
				}
				catch (Exception ex2)
				{
					Cfg.Log("knighting gift: " + ex2.Message);
				}
			});
		}
		WkBehavior.RefreshNotes();
		if (Follow.I.Riding && i != null && Follow.I.IsFollowing(i))
		{
			Ui.Choose("after_knighting", 3, "Ser " + me.FirstName, "You are a knight now. A squire rides behind his knight; a knight chooses his own road.", new Pick[2]
			{
				new Pick(string.Concat("Stay in ", i.Name, "'s service"), delegate
				{
					Aii.Note(i, string.Concat(me.Name, ", newly knighted, chose to stay in your service as a knight of your company."));
				}, "Ride on with him, a knight among his household."),
				new Pick("Ride your own road", delegate
				{
					Follow.I.Stop(null);
				}, "Part from him with his blessing.")
			}, 72.0);
		}
	}
}
