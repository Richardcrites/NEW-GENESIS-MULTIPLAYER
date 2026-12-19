using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace WesterosKings;

public class Duel : WkSystem
{
	public DuelState St = new DuelState();

	private static DuelTerms _terms;

	private static bool _openYard;

	private static bool _here;

	private static bool _repeatLogged;

	private static bool _waitLogged;

	private static bool _opening;

	private static bool _leftOnce;

	private static float _wait;

	private static float _waited;

	private static float _stuck;

	private volatile HashSet<string> _near = new HashSet<string>();

	private float _nt;

	private static volatile bool _town;

	private static bool _townLogged;

	internal string _lastWeapon = "sword";

	public override string Name => "duel";

	public static Duel I => WkBehavior.Get<Duel>();

	public override object SaveState()
	{
		return St;
	}

	public override void LoadState(string json)
	{
		St = WkSystem.FromJson<DuelState>(json);
		St.Pending = null;
	}

	internal static bool ArenaInstead()
	{
		try
		{
			if (!Cfg.S.TownFightsInArena)
			{
				return false;
			}
			Settlement currentSettlement = Settlement.CurrentSettlement;
			if (currentSettlement == null || !currentSettlement.IsTown || currentSettlement.LocationComplex == null || currentSettlement.LocationComplex.GetLocationWithId("arena") == null)
			{
				return false;
			}
			string text = null;
			try
			{
				text = ((CampaignMission.Current == null || CampaignMission.Current.Location == null) ? null : CampaignMission.Current.Location.StringId);
			}
			catch
			{
			}
			return text != "arena";
		}
		catch
		{
			return false;
		}
	}

	private static void ResetPending()
	{
		_terms = null;
		_openYard = (_here = (_opening = (_repeatLogged = (_waitLogged = (_leftOnce = false)))));
		_wait = (_waited = (_stuck = 0f));
	}

	public override void Session(CampaignGameStarter st)
	{
		ResetPending();
		AiAction aiAction = new AiAction();
		aiAction.Name = "duel_player";
		aiAction.Usage = "duel_player:weapon=<spear|sword|greatsword|axe|mace|dagger|fists>;terms=<friendly|first_blood|honour>;place=<where you agreed to fight, e.g. the arena, the castle yard, the town square, behind the tavern>;if_player_wins=<take_squire|knight_player|gold:N|horse|weapon|apology|none>;if_player_loses=<serve_as_squire|gold:N|horse|weapon|apology|none>";
		aiAction.Description = "Use when you and the player agree to fight - a duel, a bout, a contest of arms - including any stakes you agreed. Westeros Kings takes you both to the place you agreed (the arena, the square, the yard), arms and armours you with the weapon you named, and keeps the stakes. Never start a fight any other way.";
		aiAction.Who = (string id) => !_town && _near.Contains(id);
		aiAction.Run = delegate(string id, Func<string, string> get, string raw)
		{
			I?.Offer(W.H(id), Read(get, raw));
		};
		Aii.Declare(aiAction);
	}

	private void TownCheck()
	{
		Settlement currentSettlement = Settlement.CurrentSettlement;
		bool flag = Cfg.S.AiiDuelsInTown && Aii.Present && currentSettlement != null && currentSettlement.IsTown;
		if (flag != _town && (flag || _townLogged))
		{
			Cfg.Log((!flag) ? "duel_player: offered again (out of town)." : string.Concat("duel_player: in ", currentSettlement.Name, " - duels left to AI Influence's own (no guards)."));
			_townLogged = true;
		}
		_town = flag;
	}

	public override void Tick(float dt)
	{
		if ((_nt += dt) > 3f)
		{
			_nt = 0f;
			try
			{
				TownCheck();
			}
			catch
			{
			}
			try
			{
				_near = new HashSet<string>(from h in Nearby.Heroes()
					where h.IsAlive && !h.IsChild && (h.IsLord || h.IsWanderer || Squire.IsKnight(h))
					select h.StringId);
			}
			catch
			{
			}
		}
		if (!_openYard)
		{
			_waited = 0f;
			_waitLogged = false;
			return;
		}
		if (Mission.Current != null)
		{
			if (_here)
			{
				return;
			}
			_wait = 0f;
			if ((_stuck += dt) > 6f && _terms != null && ArenaInstead() && !_leftOnce)
			{
				_leftOnce = true;
				_stuck = 0f;
				try
				{
					Mission.Current.EndMission();
					Cfg.Log("duel: leaving the streets for the arena.");
					return;
				}
				catch (Exception ex)
				{
					Cfg.Log("duel leave scene: " + ex.Message);
					return;
				}
			}
			if ((_stuck += dt) > 6f && _terms != null)
			{
				Hero hero = W.H(_terms.OppId);
				_openYard = false;
				_stuck = 0f;
				if (hero != null)
				{
					_here = true;
					Mission.Current.AddMissionBehavior(new DuelLogic(hero, _terms));
					Cfg.Log("duel: couldn't leave this scene - fighting here instead.");
					SceneCast.Say("No need to go anywhere. Here will do.", hero);
				}
				else
				{
					_terms = null;
					St.Pending = null;
				}
			}
			return;
		}
		_stuck = 0f;
		_waited += dt;
		if ((_wait += dt) < 1f)
		{
			return;
		}
		if (!Scheduler.ScreenFree() && PlayerEncounter.Current == null)
		{
			if (_waited > 20f && !_waitLogged)
			{
				_waitLogged = true;
				string text = ((Game.Current == null || Game.Current.GameStateManager.ActiveState == null) ? "?" : Game.Current.GameStateManager.ActiveState.GetType().Name);
				bool flag = Campaign.Current != null && Campaign.Current.ConversationManager != null && Campaign.Current.ConversationManager.IsConversationInProgress;
				bool flag2 = false;
				try
				{
					flag2 = InformationManager.IsAnyInquiryActive();
				}
				catch
				{
				}
				Cfg.Log("duel: waiting to open the scene (screen " + text + ((!flag) ? string.Empty : ", in a conversation") + ((!flag2) ? string.Empty : ", a window is open") + ").");
			}
			if (_waited > 90f)
			{
				_openYard = false;
				_terms = null;
				St.Pending = null;
				Cfg.Log("duel: gave up waiting for the scene.");
				Ui.TellNow("The duel", "The meeting couldn't be arranged just now. Agree it again when you're both in a town or castle - or fight where you stand.");
			}
		}
		else
		{
			_openYard = false;
			OpenYard();
		}
	}

	private static string P(Func<string, string> get, string raw, string key)
	{
		string text = get(key);
		if (!string.IsNullOrWhiteSpace(text))
		{
			return text.Trim().ToLowerInvariant();
		}
		Match match = Regex.Match(raw ?? string.Empty, key + "\\s*[=:]\\s*([^;,\\n\\]\\)]+)", RegexOptions.IgnoreCase);
		return (!match.Success) ? null : match.Groups[1].Value.ToLowerInvariant();
	}

	private static DuelTerms Read(Func<string, string> get, string raw)
	{
		DuelTerms duelTerms = new DuelTerms();
		string text = P(get, raw, "weapon") ?? string.Empty;
		duelTerms.Weapon = ((!text.Contains("spear") && !text.Contains("lance") && !text.Contains("pole")) ? ((!text.Contains("great") && !text.Contains("two")) ? (text.Contains("axe") ? "axe" : ((!text.Contains("mace") && !text.Contains("hammer")) ? ((!text.Contains("dagger") && !text.Contains("knife")) ? ((!text.Contains("fist") && !text.Contains("hand") && !text.Contains("unarmed")) ? "sword" : "fists") : "dagger") : "mace")) : "greatsword") : "spear");
		string text2 = P(get, raw, "terms") ?? string.Empty;
		duelTerms.Kind = ((text2.Contains("honour") || text2.Contains("honor") || text2.Contains("death")) ? "honour" : ((!text2.Contains("blood")) ? "friendly" : "first_blood"));
		duelTerms.IfWin = Stake(P(get, raw, "if_player_wins"));
		duelTerms.IfLose = Stake(P(get, raw, "if_player_loses"));
		string text3 = get("place");
		duelTerms.Place = ((!string.IsNullOrWhiteSpace(text3)) ? text3.Trim() : string.Empty);
		duelTerms.Loc = DuelTerms.LocFor(duelTerms.Place);
		return duelTerms;
	}

	public static bool IsFight(string activity)
	{
		string input = (activity ?? string.Empty).ToLowerInvariant();
		return Regex.IsMatch(input, "\\b(bout|duel|spar|sparring|fight|fighting|joust|tilt|wrestl\\w*|melee|swordplay|cross swords|trial of arms|first[- ]touch|first blood|single combat)\\b");
	}

	public static DuelTerms FromErrand(string activity, string place)
	{
		string text = (activity ?? string.Empty).ToLowerInvariant();
		DuelTerms duelTerms = new DuelTerms();
		duelTerms.Weapon = (text.Contains("spear") ? "spear" : (text.Contains("great") ? "greatsword" : (text.Contains("axe") ? "axe" : (text.Contains("mace") ? "mace" : ((!text.Contains("dagger") && !text.Contains("knife")) ? ((!text.Contains("fist") && !text.Contains("wrestl") && !text.Contains("unarmed")) ? "sword" : "fists") : "dagger")))));
		duelTerms.Kind = ((text.Contains("honour") || text.Contains("honor")) ? "honour" : ((!text.Contains("blood")) ? "friendly" : "first_blood"));
		duelTerms.Place = place ?? string.Empty;
		duelTerms.Loc = DuelTerms.LocFor(duelTerms.Place);
		if (duelTerms.Loc == string.Empty)
		{
			duelTerms.Loc = "center";
		}
		return duelTerms;
	}

	private static string Stake(string s)
	{
		s = s ?? string.Empty;
		int num = DuelTerms.Gold(s);
		if (s.Contains("knight"))
		{
			return "knight_player";
		}
		if (s.Contains("serve"))
		{
			return "serve_as_squire";
		}
		if (s.Contains("squire"))
		{
			return "take_squire";
		}
		if (num > 0)
		{
			return "gold:" + num;
		}
		if (s.Contains("horse"))
		{
			return "horse";
		}
		if (s.Contains("weapon") || s.Contains("sword") || s.Contains("spear"))
		{
			return "weapon";
		}
		if (s.Contains("apolog"))
		{
			return "apology";
		}
		return "none";
	}

	public void Offer(Hero o, DuelTerms t)
	{
		if (o == null || o == Hero.MainHero || !o.IsAlive)
		{
			return;
		}
		if (_terms != null)
		{
			if ((!_here || Mission.Current != null) && (_here || _openYard || _opening))
			{
				if (_terms.OppId == o.StringId)
				{
					if (!_repeatLogged)
					{
						_repeatLogged = true;
						Cfg.Log(string.Concat("duel: ", o.Name, " offered again - the one you agreed is still on."));
					}
				}
				else
				{
					Cfg.Log(string.Concat("duel: ", o.Name, " offered one, but you've already agreed one with someone else."));
				}
				return;
			}
			Cfg.Log("duel: the last one never happened - cleared.");
			_terms = null;
			St.Pending = null;
			_openYard = (_here = (_opening = false));
		}
		_repeatLogged = false;
		t.OppId = o.StringId;
		Settlement currentSettlement = Settlement.CurrentSettlement;
		t.SettlementId = ((currentSettlement == null) ? string.Empty : currentSettlement.StringId);
		bool flag = ArenaInstead();
		string where = ((currentSettlement == null) ? "on open ground beside the road" : (flag ? string.Concat("in the arena at ", currentSettlement.Name, (t.Place.Length <= 0 || !(t.Loc != "arena")) ? string.Empty : (" (not " + t.Place + ": the town guard would come running)")) : ((t.Place.Length > 0) ? ("at " + t.Place + " in " + currentSettlement.Name) : ((currentSettlement.IsTown && !Ground.OutsideFor(currentSettlement)) ? ("in the arena at " + currentSettlement.Name) : ((!Ground.OutsideFor(currentSettlement)) ? ("in the yard of " + currentSettlement.Name) : ("on the practice ground outside the walls of " + currentSettlement.Name))))));
		if (flag)
		{
			t.Loc = "arena";
		}
		Cfg.Log(string.Concat("duel offered by ", o.Name, ": ", t.Kind, ", ", t.Weapon, ", win=", t.IfWin, ", lose=", t.IfLose));
		List<InquiryElement> list = new List<InquiryElement>();
		list.Add(new InquiryElement("yard", "Accept - meet " + where, null, isEnabled: true, "You both go armed as agreed."));
		list.Add(new InquiryElement("here", "Accept - here and now", null, Mission.Current != null && !flag, flag ? "Not in the streets: the town guard would come running." : ((Mission.Current == null) ? "You're not in a scene." : "Fight where you stand, armed as agreed.")));
		list.Add(new InquiryElement("no", "Decline", null, isEnabled: true, (!(t.Kind == "honour")) ? "No harm done." : "Refusing a duel of honour costs you in his eyes."));
		List<InquiryElement> inquiryElements = list;
		MBInformationManager.ShowMultiSelectionInquiry(new MultiSelectionInquiryData(string.Concat(o.Name, "'s challenge"), string.Concat(o.Name, " will fight you: ", t.Text(o)), inquiryElements, isExitShown: false, 1, 1, "Choose", null, delegate(List<InquiryElement> sel)
		{
			string text = (string)sel[0].Identifier;
			Cfg.Log(string.Concat("duel with ", o.Name, ": ", (text == "here") ? "accepted - here and now" : ((!(text == "yard")) ? "declined" : ("accepted - meet " + where))));
			if (text == "no")
			{
				if (t.Kind == "honour")
				{
					ChangeRelationAction.ApplyPlayerRelation(o, -3, affectRelatives: false, showQuickNotification: false);
				}
				Aii.Note(o, string.Concat(Hero.MainHero.Name, " declined the duel you offered."));
			}
			else
			{
				_terms = t;
				St.Pending = t;
				if (text == "here" && Mission.Current != null)
				{
					_here = true;
					Mission.Current.AddMissionBehavior(new DuelLogic(o, t));
				}
				else
				{
					_here = false;
					_openYard = true;
					_wait = 0f;
					_leftOnce = false;
					if (Mission.Current != null)
					{
						Cfg.Say(string.Concat("You go to meet ", o.Name, " ", where, "."));
						try
						{
							Mission.Current.EndMission();
						}
						catch (Exception ex)
						{
							Cfg.Log("duel leave scene: " + ex.Message);
						}
					}
				}
			}
		}, null, string.Empty), pauseGameActiveState: true, prioritize: true);
	}

	private void OpenYard()
	{
		DuelTerms t = _terms;
		Hero o = ((t == null) ? null : W.H(t.OppId));
		if (o == null)
		{
			_terms = null;
			return;
		}
		Settlement currentSettlement = Settlement.CurrentSettlement;
		try
		{
			if ((currentSettlement != null && Ground.OutsideFor(currentSettlement)) || (currentSettlement == null && (Cfg.S.OwnCamp || !Mods.Drills)))
			{
				_here = true;
				Ground.Open("Duel", delegate(Mission m)
				{
					m.AddMissionBehavior(new DuelLogic(o, t));
				});
				Cfg.Log("duel: " + ((currentSettlement == null) ? "open ground by the road" : ("the practice ground outside the walls of " + currentSettlement.Name)));
				return;
			}
			if (currentSettlement != null && (currentSettlement.IsTown || currentSettlement.IsCastle))
			{
				string text = ((!currentSettlement.IsTown || currentSettlement.LocationComplex == null || currentSettlement.LocationComplex.GetLocationWithId("arena") == null || (!(t.Loc != "center") && !Cfg.S.TownFightsInArena)) ? "center" : "arena");
				_opening = true;
				MethodInfo methodInfo = AccessTools.Method(typeof(PlayerTownVisitCampaignBehavior), "OpenMissionWithSettingPreviousLocation");
				methodInfo.Invoke(null, new object[2] { "center", text });
				Cfg.Log("duel: " + text + " of " + currentSettlement.Name);
				return;
			}
			if (currentSettlement == null && Mods.Drills && PracticeDrills.CanStart() == null)
			{
				_opening = true;
				if (PracticeDrills.Start(march: true))
				{
					Cfg.Log("duel: on the road");
					return;
				}
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("duel scene: " + (ex.InnerException ?? ex).Message);
		}
		_opening = false;
		_terms = null;
		St.Pending = null;
		Ui.TellNow("No place to fight", string.Concat("There was nowhere to meet ", o.Name, " just now. Agree it with him again when you're both in a town or castle - or fight where you stand."));
	}

	public override void OnMission(Mission m)
	{
		if (_opening && _terms != null)
		{
			_opening = false;
			Hero hero = W.H(_terms.OppId);
			if (hero != null)
			{
				m.AddMissionBehavior(new DuelLogic(hero, _terms));
			}
		}
	}

	public void Done(Hero o, DuelTerms t, bool fought, bool won, int landed, int taken)
	{
		ResetPending();
		St.Pending = null;
		try
		{
			DoneImpl(o, t, fought, won, landed, taken);
		}
		catch (Exception ex)
		{
			Cfg.Log("duel end: " + ex);
		}
	}

	private void DoneImpl(Hero o, DuelTerms t, bool fought, bool won, int landed, int taken)
	{
		if (o == null || t == null)
		{
			return;
		}
		if (!fought)
		{
			Cfg.Log(string.Concat("duel with ", o.Name, " never happened."));
			Ui.TellNow("No duel", string.Concat("The duel with ", o.Name, " never came to blows. Agree it again if you still mean to fight."));
			return;
		}
		St.Fought++;
		if (won)
		{
			St.Won++;
		}
		Hero mainHero = Hero.MainHero;
		List<string> list = new List<string>();
		list.Add((!won) ? string.Concat(o.Name, " beat you.") : string.Concat("You beat ", o.Name, "."));
		if (t.Kind == "honour")
		{
			try
			{
				Hero hero = ((!won) ? mainHero : o);
				hero.HitPoints = Math.Max(1, hero.HitPoints / 4);
				list.Add(((!won) ? "You" : o.Name.ToString()) + " will carry the wounds for a while.");
			}
			catch
			{
			}
		}
		string text = ((!won) ? t.IfLose : t.IfWin);
		list.Add(Keep(o, text, won));
		bool flag = o.IsLord || Squire.IsKnight(o);
		if (won && flag)
		{
			Squire.I.AddDeeds((!(t.Kind == "honour")) ? 1 : 2, string.Concat("bested ", o.Name, " in ", (!(t.Kind == "honour")) ? "a bout" : "a duel of honour"));
		}
		ChangeRelationAction.ApplyPlayerRelation(o, (t.Kind == "friendly") ? 2 : ((!won) ? 1 : (-1)), affectRelatives: false, showQuickNotification: false);
		if (flag)
		{
			try
			{
				World.I.Tell((!won) ? string.Concat("was beaten by ", o.Name, " in a duel") : string.Concat("bested ", o.Name, " in a duel"), won ? 1 : 0, null, Settlement.CurrentSettlement);
			}
			catch
			{
			}
		}
		Aii.Note(o, string.Concat("You fought ", (t.Kind == "honour") ? "a duel of honour" : ((!(t.Kind == "first_blood")) ? "a friendly bout" : "a duel to first blood"), " with ", mainHero.Name, " using ", DuelTerms.WeaponText(t.Weapon), ", and ", (!won) ? "won" : "lost", " (blows landed on you: ", landed, ", blows you landed: ", taken, "). As agreed: ", TheirSide(text, mainHero.Name.ToString(), won), "."));
		WkBehavior.RefreshNotes();
		Cfg.Log(string.Concat("duel with ", o.Name, ": ", (!won) ? "lost" : "won", ", stake ", text));
		Ui.TellNow((!won) ? "Defeat" : "Victory", string.Join("\n\n", list.Where((string x) => !string.IsNullOrEmpty(x))), "So it is");
	}

	private string Keep(Hero o, string stake, bool won)
	{
		Hero mainHero = Hero.MainHero;
		Squire i = Squire.I;
		int num = DuelTerms.Gold(stake);
		try
		{
			switch (stake)
			{
			case "take_squire":
			case "serve_as_squire":
				if (i.St.IsKnight)
				{
					return "You're a knight already - there's no squire's service in it.";
				}
				if (!Squire.IsKnight(o))
				{
					return string.Concat(o.Name, " is no knight, and can't take a squire.");
				}
				i.TakeOn(o);
				Later.Run(delegate
				{
					Follow.I.Ask(o);
				});
				return (!won) ? string.Concat("As agreed, you serve ", o.Name, " as his squire now.") : string.Concat("As he swore, ", o.Name, " takes you as his squire.");
			case "knight_player":
			{
				if (i.St.IsKnight)
				{
					return "You're a knight already.";
				}
				if (!Squire.IsKnight(o))
				{
					return string.Concat(o.Name, " is no knight, and can't make one.");
				}
				List<string> list = (from x in i.KnightingGaps(o)
					where x.StartsWith("age") || x.Contains("do not make knights")
					select x).ToList();
				if (list.Count > 0)
				{
					i.TakeOn(o);
					return string.Concat(o.Name, " keeps his word as far as he can: you're too ", (!list[0].StartsWith("age")) ? "far from the Faith" : "young", " to be knighted yet, so he takes you as his squire until you're ready.");
				}
				Later.Run(delegate
				{
					Knighting.I.Dub(o);
				});
				return string.Concat(o.Name, " keeps his word: kneel.");
			}
			default:
				if (num > 0)
				{
					Hero hero = ((!won) ? mainHero : o);
					Hero recipientHero = ((!won) ? o : mainHero);
					int num2 = Math.Min(num, Math.Max(0, hero.Gold));
					if (num2 > 0)
					{
						GiveGoldAction.ApplyBetweenCharacters(hero, recipientHero, num2, disableNotification: true);
					}
					return (num2 >= num) ? ((!won) ? string.Concat("You pay ", o.Name, " ", num, " gold.") : string.Concat(o.Name, " pays you ", num, " gold.")) : ((!won) ? ("You pay what you have: " + num2 + " gold.") : string.Concat(o.Name, " pays what he has: ", num2, " gold."));
				}
				switch (stake)
				{
				case "horse":
				{
					Hero hero2 = ((!won) ? mainHero : o);
					EquipmentElement rosterElement = hero2.BattleEquipment[EquipmentIndex.ArmorItemEndSlot];
					if (rosterElement.IsEmpty)
					{
						return "There was no horse to give.";
					}
					if (won)
					{
						MobileParty.MainParty.ItemRoster.AddToCounts(rosterElement, 1);
					}
					else
					{
						int num3 = MobileParty.MainParty.ItemRoster.FindIndexOfElement(rosterElement);
						if (num3 >= 0)
						{
							MobileParty.MainParty.ItemRoster.AddToCounts(rosterElement, -1);
						}
						else
						{
							mainHero.BattleEquipment[EquipmentIndex.ArmorItemEndSlot] = EquipmentElement.Invalid;
						}
					}
					return (!won) ? string.Concat("Your ", rosterElement.Item.Name, " is ", o.Name, "'s now.") : string.Concat(o.Name, "'s ", rosterElement.Item.Name, " is yours.");
				}
				case "weapon":
				{
					Hero h = ((!won) ? mainHero : o);
					ItemObject itemObject = DuelLogic.PickWeapon(h, _lastWeapon);
					if (itemObject == null)
					{
						return "There was no weapon to give.";
					}
					if (won)
					{
						MobileParty.MainParty.ItemRoster.AddToCounts(itemObject, 1);
					}
					else
					{
						bool flag = false;
						for (EquipmentIndex equipmentIndex = EquipmentIndex.WeaponItemBeginSlot; equipmentIndex <= EquipmentIndex.Weapon3; equipmentIndex++)
						{
							if (flag)
							{
								break;
							}
							if (!mainHero.BattleEquipment[equipmentIndex].IsEmpty && mainHero.BattleEquipment[equipmentIndex].Item == itemObject)
							{
								mainHero.BattleEquipment[equipmentIndex] = EquipmentElement.Invalid;
								flag = true;
							}
						}
						if (!flag && MobileParty.MainParty.ItemRoster.GetItemNumber(itemObject) > 0)
						{
							MobileParty.MainParty.ItemRoster.AddToCounts(itemObject, -1);
						}
					}
					return (!won) ? string.Concat("Your ", itemObject.Name, " goes to ", o.Name, ".") : string.Concat(o.Name, "'s ", itemObject.Name, " is yours.");
				}
				case "apology":
					if (won)
					{
						ChangeRelationAction.ApplyPlayerRelation(o, 3, affectRelatives: false, showQuickNotification: false);
						GainRenownAction.Apply(mainHero, 5f);
						return string.Concat(o.Name, " apologises before witnesses.");
					}
					ChangeRelationAction.ApplyPlayerRelation(o, 3, affectRelatives: false, showQuickNotification: false);
					return "You apologise before witnesses.";
				}
				break;
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("duel stake " + stake + ": " + ex.Message);
		}
		return null;
	}

	private static string TheirSide(string s, string them, bool theyWon)
	{
		int num = DuelTerms.Gold(s);
		switch (s)
		{
		case "take_squire":
		case "serve_as_squire":
			return "you took " + them + " as your squire";
		case "knight_player":
			return "you knight " + them;
		default:
			if (num > 0)
			{
				return (!theyWon) ? (them + " paid you " + num + " gold") : ("you paid " + them + " " + num + " gold");
			}
			return s switch
			{
				"horse" => (!theyWon) ? (them + " gave you their horse") : ("you gave " + them + " your horse"), 
				"weapon" => (!theyWon) ? (them + "'s weapon is yours") : ("your weapon went to " + them), 
				"apology" => (!theyWon) ? (them + " apologised to you before witnesses") : ("you apologised to " + them + " before witnesses"), 
				_ => "only the honour of it", 
			};
		}
	}
}
