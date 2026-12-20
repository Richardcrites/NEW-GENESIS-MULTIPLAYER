using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Core;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using System.Reflection;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.GameState;
using Helpers;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace WesterosKings;

public class Follow : WkSystem
{
	public FollowState St = new FollowState();

	private volatile string _snapId = string.Empty;

	private AiBehavior? _ordered;

	private MobileParty _orderedParty;

	private Settlement _orderedSettlement;

	private float _t;

	private readonly HashSet<MapEvent> _asked = new HashSet<MapEvent>();

	public override string Name => "follow";

	public static Follow I => WkBehavior.Get<Follow>();

	public Hero Knight => (!St.Riding) ? null : W.H(St.KnightId);

	public bool Riding => St.Riding && Knight != null;

	public bool Away => St.Away;

	public bool WithHim => Riding && !St.Away;

	public MobileParty KParty => PartyOf(Knight);

	// In his company: your party rides hidden inside the knight's - where he goes, into an
	// army with him, at his side when he fights. Off: you ride beside him as your own party.
	private bool _hidden;

	private float _ignoreT;

	private bool _inLogged;

	public override object SaveState()
	{
		Show();
		return St;
	}

	private void Show()
	{
		if (!_hidden)
		{
			return;
		}
		_hidden = false;
		LeaveMenu();
		try
		{
			MobileParty mainParty = MobileParty.MainParty;
			if (mainParty != null)
			{
				mainParty.IsVisible = true;
				mainParty.IgnoreByOtherPartiesTill(CampaignTime.Now);
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("company show: " + ex.Message);
		}
	}

	// True when your party is riding inside his company this tick.
	private bool InCompany(float dt)
	{
		MobileParty kp = KParty;
		MobileParty me = MobileParty.MainParty;
		if (kp == null || me == null || Busy() || me.CurrentSettlement != null || kp.CurrentSettlement != null || me.SiegeEvent != null)
		{
			Show();
			return false;
		}
		try
		{
			if (kp.IsCurrentlyAtSea || me.IsCurrentlyAtSea)
			{
				Show();
				return false;
			}
		}
		catch
		{
		}
		// You gave your own order on the map: you ride out of his company.
		if (_hidden && me.DefaultBehavior != AiBehavior.Hold)
		{
			Show();
			GoAway(string.Concat("You ride out of ", Knight.Name, "'s company on your own. Ride up to him to fall back in."));
			return true;
		}
		me.Position = kp.Position;
		if (!_hidden)
		{
			me.SetMoveModeHold();
			me.IsVisible = false;
			_hidden = true;
			_ordered = null;
			_ignoreT = 0f;
			if (!_inLogged)
			{
				_inLogged = true;
				Cfg.Log(string.Concat("In ", Knight.Name, "'s company."));
				Cfg.Say(string.Concat("You ride inside ", Knight.Name, "'s company now - your banner folded into his. Give your own order on the map to ride out."));
			}
		}
		if ((_ignoreT -= dt) <= 0f)
		{
			_ignoreT = 1f;
			me.IgnoreByOtherPartiesTill(CampaignTime.HoursFromNow(1f));
		}
		OpenMenu();
		return true;
	}

	// ---- Service menu: while you ride in his company you sit in a menu, as an enlisted man
	// does, and the days pass on the road with him. ----
	private const string MenuId = "wk_company";

	private double _peekUntil = -1.0;

	private static bool MenuOpen => Campaign.Current?.CurrentMenuContext?.GameMenu?.StringId == MenuId;

	private void OpenMenu()
	{
		if (!Cfg.S.CompanyMenu || !_hidden || W.Hours < _peekUntil || Campaign.Current.CurrentMenuContext != null)
		{
			return;
		}
		if (Campaign.Current.ConversationManager?.IsConversationInProgress ?? false)
		{
			return;
		}
		try
		{
			GameMenu.ActivateGameMenu(MenuId);
		}
		catch (Exception ex)
		{
			Cfg.Log("company menu open: " + ex.Message);
		}
	}

	private static void LeaveMenu()
	{
		try
		{
			if (MenuOpen)
			{
				GameMenu.ExitToLast();
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("company menu close: " + ex.Message);
		}
	}

	private void AddCompanyMenu(CampaignGameStarter st)
	{
		st.AddWaitGameMenu(MenuId, "{=!}{WK_COMPANY_TEXT}", delegate(MenuCallbackArgs a)
		{
			MenuText();
			a.MenuContext.GameMenu.StartWait();
			try
			{
				Campaign.Current.SetTimeControlModeLock(isLocked: false);
				Campaign.Current.TimeControlMode = CampaignTimeControlMode.StoppablePlay;
			}
			catch
			{
			}
		}, (MenuCallbackArgs a) => true, null, delegate(MenuCallbackArgs a, CampaignTime dt)
		{
			if (!_hidden || !St.Riding || St.Away)
			{
				LeaveMenu();
				return;
			}
			MenuText();
		}, GameMenu.MenuAndOptionType.WaitMenuHideProgressAndHoursOption);
		st.AddGameMenuOption(MenuId, "wk_company_talk", "{=!}{WK_COMPANY_TALK}", delegate(MenuCallbackArgs a)
		{
			a.optionLeaveType = GameMenuOption.LeaveType.Conversation;
			MBTextManager.SetTextVariable("WK_COMPANY_TALK", string.Concat("Speak with ", Knight?.Name));
			return Knight != null && KParty != null;
		}, delegate
		{
			try
			{
				CampaignMapConversation.OpenConversation(new ConversationCharacterData(CharacterObject.PlayerCharacter, PartyBase.MainParty), new ConversationCharacterData(Knight.CharacterObject, KParty.Party));
			}
			catch (Exception ex)
			{
				Cfg.Log("company talk: " + ex.Message);
			}
		});
		st.AddGameMenuOption(MenuId, "wk_company_party", "{=!}Look over your men", delegate(MenuCallbackArgs a)
		{
			a.optionLeaveType = GameMenuOption.LeaveType.TroopSelection;
			return true;
		}, delegate
		{
			PartyScreenHelper.OpenScreenAsNormal();
		});
		st.AddGameMenuOption(MenuId, "wk_company_gear", "{=!}See to your gear", delegate(MenuCallbackArgs a)
		{
			a.optionLeaveType = GameMenuOption.LeaveType.Trade;
			return true;
		}, delegate
		{
			InventoryScreenHelper.OpenScreenAsInventory();
		});
		st.AddGameMenuOption(MenuId, "wk_company_map", "{=!}Look at the map (an hour)", delegate(MenuCallbackArgs a)
		{
			a.optionLeaveType = GameMenuOption.LeaveType.Wait;
			return true;
		}, delegate
		{
			_peekUntil = W.Hours + 1.0;
			LeaveMenu();
		});
		st.AddGameMenuOption(MenuId, "wk_company_out", "{=!}{WK_COMPANY_OUT}", delegate(MenuCallbackArgs a)
		{
			a.optionLeaveType = GameMenuOption.LeaveType.Leave;
			MBTextManager.SetTextVariable("WK_COMPANY_OUT", string.Concat("Ride out of ", Knight?.Name, "'s company for a while"));
			return true;
		}, delegate
		{
			Hero k = Knight;
			Show();
			GoAway(string.Concat("You ride out of ", k?.Name, "'s company on your own. Ride up to him to fall back in."));
		});
		st.AddGameMenuOption(MenuId, "wk_company_leave", "{=!}{WK_COMPANY_LEAVE}", delegate(MenuCallbackArgs a)
		{
			a.optionLeaveType = GameMenuOption.LeaveType.Leave;
			MBTextManager.SetTextVariable("WK_COMPANY_LEAVE", string.Concat("Leave ", Knight?.Name, "'s service"));
			return true;
		}, delegate
		{
			Hero k = Knight;
			Stop(string.Concat("You take your leave of ", k?.Name, " and ride your own road."));
		}, isLeave: true);
	}

	private void MenuText()
	{
		Hero k = Knight;
		MobileParty kp = KParty;
		if (k == null || kp == null)
		{
			MBTextManager.SetTextVariable("WK_COMPANY_TEXT", "{=!}You ride on.");
			return;
		}
		string where;
		if (kp.SiegeEvent != null && kp.SiegeEvent.BesiegedSettlement != null)
		{
			where = string.Concat("He holds the siege lines before ", kp.SiegeEvent.BesiegedSettlement.Name, ".");
		}
		else if (kp.TargetSettlement != null)
		{
			where = string.Concat("The column is bound for ", kp.TargetSettlement.Name, ".");
		}
		else if (kp.TargetParty != null && kp.TargetParty != kp)
		{
			where = string.Concat("He rides after ", kp.TargetParty.Name, ".");
		}
		else
		{
			where = "The column keeps to the road.";
		}
		string army = string.Empty;
		try
		{
			if (kp.Army != null)
			{
				army = (kp.Army.LeaderParty == kp) ? string.Concat("\n\nHe leads ", kp.Army.Name, ".") : string.Concat("\n\nHe marches in ", kp.Army.Name, ", under ", kp.Army.LeaderParty?.LeaderHero?.Name, ".");
			}
		}
		catch
		{
		}
		int days = (St.Since < 0.0) ? 0 : (int)((W.Hours - St.Since) / 24.0);
		int men = MobileParty.MainParty?.MemberRoster?.TotalManCount ?? 0;
		string text = string.Concat("You ride in the company of ", k.Name, ", your banner folded into his. ", where, army, "\n\nHis men: ", kp.MemberRoster.TotalManCount, ". Yours: ", men, ".\nDays in his service: ", days, ".\n\nWhen he fights, you will be called to his side.");
		MBTextManager.SetTextVariable("WK_COMPANY_TEXT", text);
	}

	public override void LoadState(string json)
	{
		St = WkSystem.FromJson<FollowState>(json);
		_ordered = null;
	}

	public bool IsFollowing(Hero h)
	{
		return h != null && WithHim && St.KnightId == h.StringId;
	}

	private static MobileParty PartyOf(Hero k)
	{
		MobileParty mobileParty = k?.PartyBelongedTo;
		return (mobileParty == null || !mobileParty.IsActive || mobileParty.LeaderHero != k) ? null : mobileParty;
	}

	public bool IsFollowingSafe(string id)
	{
		return id != null && id == _snapId;
	}

	public string Refusal(Hero k)
	{
		if (k == null)
		{
			return "No one to ride with.";
		}
		if (RotRead.Enlisted)
		{
			return "You serve in Realm of Thrones' enlistment with " + ((RotRead.EnlistedWith == null) ? "someone" : RotRead.EnlistedWith.Name.ToString()) + " - leave it first.";
		}
		if (Riding && St.KnightId == k.StringId)
		{
			return string.Concat("You already ride with ", k.Name, ".");
		}
		if (W.AtWar(Clan.PlayerClan.MapFaction, k.MapFaction))
		{
			return "Your house is at war with his realm.";
		}
		if (Clan.PlayerClan.Kingdom != null && Clan.PlayerClan.Kingdom != k.MapFaction)
		{
			return "Your house is sworn to another realm.";
		}
		if (PartyOf(k) == null)
		{
			return string.Concat(k.Name, " has no company in the field right now. Find him when he rides out.");
		}
		if (k.PartyBelongedTo == MobileParty.MainParty)
		{
			return string.Concat(k.Name, " already rides in your party.");
		}
		return null;
	}

	public void Ask(Hero k)
	{
		string text = Refusal(k);
		if (text != null)
		{
			Cfg.Say(text);
			return;
		}
		int num = (from e in MobileParty.MainParty.MemberRoster.GetTroopRoster()
			where e.Character != null && !e.Character.IsHero
			select e).Sum((TroopRosterElement e) => e.Number);
		if (Cfg.S.FollowMaxRetinue > 0 && num > Cfg.S.FollowMaxRetinue)
		{
			Ui.ChooseNow("Ride with " + k.Name, "A squire rides in his knight's company. You have " + num + " men behind you - more than a squire's retinue.", new Pick[3]
			{
				new Pick("Send them to serve in his company", delegate
				{
					GiveMen(k, Cfg.S.FollowMaxRetinue);
					Start(k);
				}, "They swell his ranks; keep up to " + Cfg.S.FollowMaxRetinue + " of your best."),
				new Pick("Keep them - they ride behind me", delegate
				{
					Start(k);
				}, "He leads; your men follow you."),
				new Pick("Not now", null)
			});
		}
		else
		{
			Start(k);
		}
	}

	private void GiveMen(Hero k, int keep)
	{
		MobileParty mobileParty = PartyOf(k);
		if (mobileParty == null)
		{
			return;
		}
		TroopRoster memberRoster = MobileParty.MainParty.MemberRoster;
		int num = 0;
		List<TroopRosterElement> list = (from e in memberRoster.GetTroopRoster()
			where e.Character != null && !e.Character.IsHero
			orderby e.Character.Tier
			select e).ToList();
		int num2 = list.Sum((TroopRosterElement e) => e.Number);
		int num3 = Math.Max(0, num2 - keep);
		foreach (TroopRosterElement item in list)
		{
			if (num3 <= 0)
			{
				break;
			}
			int num4 = Math.Min(num3, item.Number);
			int num5 = Math.Min(num4, item.WoundedNumber);
			memberRoster.AddToCounts(item.Character, -num4, insertAtFront: false, -num5);
			mobileParty.MemberRoster.AddToCounts(item.Character, num4, insertAtFront: false, num5);
			num3 -= num4;
			num += num4;
		}
		if (num > 0)
		{
			Cfg.Say(string.Concat(num, " of your men now serve in ", k.Name, "'s company."));
			ChangeRelationAction.ApplyPlayerRelation(k, Math.Min(5, num / 10 + 1));
		}
	}

	public void Start(Hero k)
	{
		St.Riding = true;
		St.KnightId = k.StringId;
		St.Since = W.Hours;
		St.Away = false;
		St.AwaySince = -1.0;
		St.Noticed = false;
		_ordered = null;
		_snapId = k.StringId;
		Cfg.Log(string.Concat("Riding with ", k.Name, "."));
		Ui.Quick(string.Concat("You ride in ", k.Name, "'s company. Ride where he rides; when he fights, you'll be called to his side."), k);
		Aii.Note(k, string.Concat(Hero.MainHero.Name, " rides in your company now, at your side."));
		try
		{
			World.Remember(string.Concat(Hero.MainHero.Name, " began to ride in ", k.Name, "'s company near ", W.NearName(k.PartyBelongedTo ?? MobileParty.MainParty), "."), new Hero[1] { k });
		}
		catch
		{
		}
		WkBehavior.RefreshNotes();
		KnightMind.I.OnSquireJoined(k);
	}

	public void Stop(string why)
	{
		Show();
		_inLogged = false;
		if (St.Riding)
		{
			Hero hero = W.H(St.KnightId);
			St.Riding = false;
			St.Away = false;
			_ordered = null;
			_snapId = string.Empty;
			if (why != null)
			{
				Ui.TellNow("Your own road", why);
			}
			Cfg.Log("Stopped riding with " + ((hero == null) ? "?" : hero.Name.ToString()) + ((why == null) ? string.Empty : (": " + why)));
			if (hero != null)
			{
				KnightMind.I.OnSquireLeft(hero);
			}
			WkBehavior.RefreshNotes();
		}
	}

	private void GoAway(string why)
	{
		Show();
		_inLogged = false;
		if (!St.Away)
		{
			St.Away = true;
			St.AwaySince = W.Hours;
			St.Noticed = false;
			_ordered = null;
			Ui.Quick(why ?? string.Concat("You ride off on your own. Ride up to ", Knight.Name, " again to fall back in."));
		}
	}

	private void Rejoin()
	{
		St.Away = false;
		St.AwaySince = -1.0;
		_ordered = null;
		Ui.Quick(string.Concat("You fall in behind ", Knight.Name, " again."), Knight);
	}

	private static bool Busy()
	{
		if (Mission.Current != null || MobileParty.MainParty == null || MobileParty.MainParty.MapEvent != null)
		{
			return true;
		}
		if (PlayerEncounter.Current != null)
		{
			return true;
		}
		return Campaign.Current.ConversationManager?.IsConversationInProgress ?? false;
	}

	public override void Tick(float dt)
	{
		// A battle he joins after it began fires no start event: look for it every tick.
		if (St.Riding && !St.Away)
		{
			try
			{
				MobileParty kp0 = KParty;
				MapEvent ev0 = kp0?.MapEvent;
				if (ev0 != null && !_asked.Contains(ev0) && MobileParty.MainParty?.MapEvent == null && Mission.Current == null && PlayerEncounter.Current == null)
				{
					OnFight(ev0);
				}
			}
			catch (Exception ex0)
			{
				Cfg.Log("follow fight poll: " + ex0.Message);
			}
		}
		if (St.Riding && !St.Away && Cfg.S.FollowInCompany)
		{
			try
			{
				if (InCompany(dt))
				{
					return;
				}
			}
			catch (Exception ex)
			{
				Cfg.Log("company: " + ex.Message);
				Show();
			}
		}
		else
		{
			Show();
		}
		if (!St.Riding || (_t += dt) < 0.25f)
		{
			return;
		}
		_t = 0f;
		Hero knight = Knight;
		if (knight == null)
		{
			return;
		}
		MobileParty mobileParty = PartyOf(knight);
		MobileParty mainParty = MobileParty.MainParty;
		if (mobileParty == null)
		{
			return;
		}
		if (St.Away && mainParty.CurrentSettlement != null && mobileParty.CurrentSettlement == mainParty.CurrentSettlement)
		{
			Rejoin();
		}
		else
		{
			if (Busy() || mainParty.CurrentSettlement != null)
			{
				return;
			}
			if (St.Away)
			{
				if (mobileParty.CurrentSettlement == null && W.Dist(mainParty, mobileParty) <= Cfg.S.FollowCatchUpDistance)
				{
					Rejoin();
				}
				return;
			}
			AiBehavior? ordered = _ordered;
			if (ordered.HasValue && !SameOrder(mainParty))
			{
				GoAway(null);
				return;
			}
			Settlement currentSettlement = mobileParty.CurrentSettlement;
			if (currentSettlement != null && Cfg.S.FollowEnterSettlements)
			{
				AiBehavior? ordered2 = _ordered;
				if (ordered2.GetValueOrDefault() != AiBehavior.GoToSettlement || !ordered2.HasValue || _orderedSettlement != currentSettlement)
				{
					mainParty.SetMoveGoToSettlement(currentSettlement, MobileParty.NavigationType.Default, isTargetingThePort: false);
					_ordered = AiBehavior.GoToSettlement;
					_orderedSettlement = currentSettlement;
					_orderedParty = null;
				}
			}
			else
			{
				AiBehavior? ordered3 = _ordered;
				if (ordered3.GetValueOrDefault() != AiBehavior.EscortParty || !ordered3.HasValue || _orderedParty != mobileParty || mainParty.DefaultBehavior != AiBehavior.EscortParty)
				{
					mainParty.SetMoveEscortParty(mobileParty, MobileParty.NavigationType.Default, isTargetingPort: false);
					_ordered = AiBehavior.EscortParty;
					_orderedParty = mobileParty;
					_orderedSettlement = null;
				}
			}
		}
	}

	private bool SameOrder(MobileParty me)
	{
		if (_ordered == AiBehavior.EscortParty)
		{
			return me.DefaultBehavior == AiBehavior.EscortParty && me.TargetParty == _orderedParty;
		}
		if (_ordered == AiBehavior.GoToSettlement)
		{
			return me.TargetSettlement == _orderedSettlement && (me.DefaultBehavior == AiBehavior.GoToSettlement || me.DefaultBehavior == AiBehavior.Hold);
		}
		return true;
	}

	// The game lets you join a battle only on the side whose foe your own house is at war with,
	// so a squire of a house at peace is offered nothing but "Don't get involved". These options
	// put you on your knight's side, through the game's own join actions.
	public override void Session(CampaignGameStarter st)
	{
		AddSideOption(st, "join_encounter", "wk_squire_join", siege: false);
		AddSideOption(st, "join_siege_event", "wk_squire_join_siege", siege: true);
		AddSideOption(st, "join_sally_out", "wk_squire_join_sally", siege: true);
		try
		{
			AddCompanyMenu(st);
		}
		catch (Exception ex)
		{
			Cfg.Log("company menu: " + ex.Message);
		}
	}

	private void AddSideOption(CampaignGameStarter st, string menu, string id, bool siege)
	{
		try
		{
			st.AddGameMenuOption(menu, id, "{=!}{WK_SQUIRE_SIDE}", delegate(MenuCallbackArgs a)
			{
				BattleSideEnum? side = KnightSide();
				if (!side.HasValue)
				{
					return false;
				}
				a.optionLeaveType = GameMenuOption.LeaveType.HostileAction;
				MBTextManager.SetTextVariable("WK_SQUIRE_SIDE", string.Concat("Fight at ", Knight.Name, "'s side"));
				return true;
			}, delegate(MenuCallbackArgs a)
			{
				JoinSide(a, siege);
			}, isLeave: false, 0);
		}
		catch (Exception ex)
		{
			Cfg.Log("squire join menu " + menu + ": " + ex.Message);
		}
	}

	// Which side of the battle you have come upon your knight is on, if he is in it.
	private BattleSideEnum? KnightSide()
	{
		if (!St.Riding || !Cfg.S.FollowJoinBattles)
		{
			return null;
		}
		MobileParty kp = KParty;
		MapEvent ev = PlayerEncounter.EncounteredBattle;
		if (kp == null || ev == null || kp.MapEvent != ev || kp.MapEventSide == null)
		{
			return null;
		}
		return kp.MapEventSide.MissionSide;
	}

	private void JoinSide(MenuCallbackArgs a, bool siege)
	{
		BattleSideEnum? side = KnightSide();
		if (!side.HasValue)
		{
			Cfg.Say("The fight is over.");
			return;
		}
		Show();
		string name = siege ? ((side.Value == BattleSideEnum.Attacker) ? "game_menu_join_siege_event_on_consequence" : "game_menu_join_siege_event_on_defender_side_on_consequence") : ((side.Value == BattleSideEnum.Attacker) ? "game_menu_join_encounter_help_attackers_on_consequence" : "game_menu_join_encounter_help_defenders_on_consequence");
		try
		{
			EncounterGameMenuBehavior b = Campaign.Current.GetCampaignBehavior<EncounterGameMenuBehavior>();
			MethodInfo m = (b == null) ? null : typeof(EncounterGameMenuBehavior).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
			if (m != null)
			{
				m.Invoke(b, new object[1] { a });
				Cfg.Log(string.Concat("Squire joins the battle at ", Knight.Name, "'s side (", side.Value, ")."));
				return;
			}
			Cfg.Log("squire join: no " + name + " - joining directly.");
		}
		catch (Exception ex)
		{
			Cfg.Log("squire join (" + name + "): " + (ex.InnerException ?? ex).Message);
		}
		try
		{
			PlayerEncounter.JoinBattle(side.Value);
			GameMenu.SwitchToMenu("encounter");
		}
		catch (Exception ex2)
		{
			Cfg.Log("squire join direct: " + ex2.Message);
			Cfg.Say("The game wouldn't let you into this fight.");
		}
	}

	public override void Register()
	{
		CampaignEvents.MapEventStarted.AddNonSerializedListener(this, delegate(MapEvent ev, PartyBase att, PartyBase def)
		{
			try
			{
				OnFight(ev);
			}
			catch (Exception ex2)
			{
				Cfg.Log("follow fight: " + ex2.Message);
			}
		});
		CampaignEvents.OnSettlementLeftEvent.AddNonSerializedListener(this, delegate(MobileParty p, Settlement s)
		{
			try
			{
				OnLeft(p, s);
			}
			catch (Exception ex)
			{
				Cfg.Log("follow left: " + ex.Message);
			}
		});
		CampaignEvents.HeroPrisonerTaken.AddNonSerializedListener(this, delegate(PartyBase by, Hero h)
		{
			if (St.Riding && h != null && h.StringId == St.KnightId)
			{
				Stop(string.Concat(h.Name, " has been taken prisoner. Your service on the road is ended - for now. (You are still his squire.)"));
			}
		});
		CampaignEvents.HeroKilledEvent.AddNonSerializedListener(this, delegate(Hero h, Hero killer, KillCharacterAction.KillCharacterActionDetail d, bool show)
		{
			if (St.Riding && h != null && h.StringId == St.KnightId)
			{
				Stop(string.Concat(h.Name, " is dead. You ride alone now, and must find another knight to serve."));
			}
		});
	}

	private void OnFight(MapEvent ev)
	{
		if (!WithHim || !Cfg.S.FollowJoinBattles || ev == null)
		{
			return;
		}
		MobileParty kp = KParty;
		if (kp != null && kp.MapEvent == ev && MobileParty.MainParty.MapEvent == null && !_asked.Contains(ev) && !(W.Dist(MobileParty.MainParty, kp) > Cfg.S.FollowJoinDistance))
		{
			_asked.Add(ev);
			Hero i = Knight;
			MapEventSide mapEventSide = ((!ev.AttackerSide.Parties.Any((MapEventParty p) => p.Party == kp.Party)) ? ev.AttackerSide : ev.DefenderSide);
			string foe = ((mapEventSide.LeaderParty == null) ? "the enemy" : mapEventSide.LeaderParty.Name.ToString());
			bool isRaid = ev.IsRaid;
			bool flag = ev.IsSiegeAssault || ev.IsSiegeOutside || ev.IsSallyOut;
			Ui.ChooseNow(string.Concat(i.Name, " is fighting"), (isRaid ? string.Concat(i.Name, "'s company is raiding.") : ((!flag) ? string.Concat(i.Name, "'s company has met ", foe, " in the field.") : string.Concat(i.Name, "'s company is in the assault."))) + "\n\nA squire's place is at his knight's side.", new Pick[2]
			{
				new Pick("Ride to his side", delegate
				{
					JoinFight(ev);
				}, "The game's own battle menu: you join on his side."),
				new Pick("Hold back", delegate
				{
					ChangeRelationAction.ApplyPlayerRelation(i, -2, affectRelatives: false, showQuickNotification: false);
					Aii.Note(i, string.Concat("Your squire ", Hero.MainHero.Name, " held back when you fought ", foe, "."));
				}, "He will remember it.")
			});
		}
	}

	private void JoinFight(MapEvent ev)
	{
		Show();
		MobileParty kParty = KParty;
		if (kParty == null || kParty.MapEvent == null)
		{
			Cfg.Say("The fight is over.");
			return;
		}
		try
		{
			if (kParty.BesiegerCamp != null && kParty.SiegeEvent != null && kParty.SiegeEvent.BesiegedSettlement != null)
			{
				EncounterManager.StartSettlementEncounter(MobileParty.MainParty, kParty.SiegeEvent.BesiegedSettlement);
			}
			else
			{
				EncounterManager.StartPartyEncounter(PartyBase.MainParty, kParty.Party);
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("join fight: " + ex);
			Cfg.Say("Couldn't reach the fight - ride to him on the map.");
		}
	}

	private void OnLeft(MobileParty p, Settlement s)
	{
		if (!WithHim || p == null || p != KParty)
		{
			return;
		}
		MobileParty mainParty = MobileParty.MainParty;
		if (mainParty.CurrentSettlement == s)
		{
			Hero i = Knight;
			Ui.ChooseNow(string.Concat(i.Name, " rides out"), string.Concat(i.Name, "'s company rides out of ", s.Name, "."), new Pick[2]
			{
				new Pick("Ride out with him", delegate
				{
					LeaveWith(s);
				}, string.Concat("You leave ", s.Name, " now.")),
				new Pick("Stay a while", delegate
				{
					GoAway(string.Concat("You stay in ", s.Name, ". Catch ", i.Name, " up on the road - ride up to him to fall back in."));
				}, "You'll catch him up later.")
			});
		}
	}

	private void LeaveWith(Settlement s)
	{
		try
		{
			if (Mission.Current != null)
			{
				Cfg.Say("Leave the scene first, then ride out.");
				GoAway(null);
				return;
			}
			if (MobileParty.MainParty.CurrentSettlement == s && PlayerEncounter.Current != null)
			{
				PlayerEncounter.LeaveSettlement();
				PlayerEncounter.Finish();
			}
			_ordered = null;
		}
		catch (Exception ex)
		{
			Cfg.Log("ride out: " + ex);
			GoAway(null);
		}
	}

	public override void Hourly()
	{
		if (_asked.Count > 20)
		{
			_asked.Clear();
		}
		if (!St.Riding)
		{
			return;
		}
		Hero hero = W.H(St.KnightId);
		if (hero == null || !hero.IsAlive)
		{
			Stop("Your knight is gone.");
			return;
		}
		if (RotRead.Enlisted)
		{
			Stop(string.Concat("You are in Realm of Thrones' own enlistment now - Westeros Kings stops leading you behind ", hero.Name, "."));
			return;
		}
		if (W.AtWar(Clan.PlayerClan.MapFaction, hero.MapFaction))
		{
			Stop(string.Concat("Your house and ", hero.Name, "'s realm are at war. You cannot ride in his company."));
			return;
		}
		if (hero.IsPrisoner)
		{
			Stop(string.Concat(hero.Name, " is a prisoner."));
			return;
		}
		if (St.Away)
		{
			double num = W.Hours - St.AwaySince;
			if (!St.Noticed && num > (double)Cfg.S.FollowAwayHours)
			{
				St.Noticed = true;
				ChangeRelationAction.ApplyPlayerRelation(hero, -1, affectRelatives: false, showQuickNotification: false);
				Aii.Note(hero, string.Concat("Your squire ", Hero.MainHero.Name, " has been away from your company for some days without leave."));
				Ui.Tell("away", 2, "Without leave", string.Concat(hero.Name, " has noticed you are gone from his company. A squire who wanders is no squire long.\n\n(Ride up to his company to fall back in.)"));
			}
			if (num > (double)Cfg.S.FollowLapseHours)
			{
				Stop(string.Concat(hero.Name, " no longer looks for you on the road. You are still his squire - find him and ask to ride with him again."));
			}
		}
		_snapId = ((!St.Away) ? St.KnightId : string.Empty);
	}

	public override IEnumerable<Hero> Subjects()
	{
		Hero i = Knight;
		if (i != null)
		{
			yield return i;
		}
	}

	public override string Notes(Hero h)
	{
		Hero knight = Knight;
		if (knight == null || h != knight)
		{
			return null;
		}
		TextObject name = Hero.MainHero.Name;
		return (!St.Away) ? string.Concat(name, " rides in your company, at your side. You lead; where you ride, ", name, " rides, and when you fight, they fight beside you.") : string.Concat(name, " rides in your company as your squire, but is away from it just now.");
	}
}
