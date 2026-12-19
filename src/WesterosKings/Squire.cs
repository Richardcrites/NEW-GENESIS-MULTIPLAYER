using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace WesterosKings;

public class Squire : WkSystem
{
	public SquireState St = new SquireState();

	private volatile string _mentorSnap = string.Empty;

	private volatile bool _knightSnap;

	private volatile HashSet<string> _knightsNear = new HashSet<string>();

	private float _kt;

	private string _promised;

	private static readonly Regex PromiseRx = new Regex("\\b(take|have|make)\\s+(you|thee)\\b[^.!?]{0,40}\\bsquire|\\b(you'll|you will|you shall|you are|you're|you'd)\\s+(now\\s+)?(be\\s+)?my\\s+squire|\\bmy\\s+squire\\s+(now|from\\s+(this|today))|\\bserve\\s+(me\\s+)?as\\s+my\\s+squire|\\bi('ll| will| shall)\\s+take\\s+you\\s+on\\b", RegexOptions.IgnoreCase);

	private static readonly Regex NotRx = new Regex("\\b(not|never|won't|wont|cannot|can't|no|perhaps|maybe|might|could|would you|will you)\\b", RegexOptions.IgnoreCase);

	private static readonly Regex IfRx = new Regex("\\b(if|unless|should you|once you|when you|after you|until|win|wins|beat|best me|defeat|prove)\\b|\\?", RegexOptions.IgnoreCase);

	public override string Name => "squire";

	public static Squire I => WkBehavior.Get<Squire>();

	public Hero Mentor
	{
		get
		{
			Hero hero = W.H(St.MentorId);
			return (hero == null || !hero.IsAlive) ? null : hero;
		}
	}

	public double ServiceYears
	{
		get
		{
			if (St.SquireSince < 0.0)
			{
				return 0.0;
			}
			int num = 84;
			try
			{
				num = CampaignTime.DaysInYear;
			}
			catch
			{
			}
			return Math.Max(0.0, (W.Hours - St.SquireSince) / 24.0 / (double)num);
		}
	}

	public override object SaveState()
	{
		return St;
	}

	public override void LoadState(string json)
	{
		St = WkSystem.FromJson<SquireState>(json);
	}

	public bool IsMentor(Hero h)
	{
		return h != null && !St.IsKnight && Mentor == h;
	}

	public static bool IsKnight(Hero h)
	{
		if (h == null || !h.IsAlive || h.IsChild || h == Hero.MainHero || h.Age < 18f)
		{
			return false;
		}
		if (W.NameListed(h, Cfg.S.AlwaysKnightNames))
		{
			return true;
		}
		if (NotAKnight(h))
		{
			return false;
		}
		if (h.IsFemale && !Cfg.S.FemaleKnightsMayTakeSquires)
		{
			return false;
		}
		if (!Regions.Knightly(Regions.Of(h.Culture)))
		{
			return false;
		}
		if (IsHedgeKnight(h))
		{
			return true;
		}
		if (!h.IsLord)
		{
			return false;
		}
		if (Cfg.S.StrictKnightsForRotLords && IsRotOriginal(h))
		{
			return false;
		}
		if (h.Age > (float)Cfg.S.KnightMaxAge)
		{
			return false;
		}
		return W.BestMelee(h) >= Cfg.S.KnightMinMeleeSkill && h.GetSkillValue(DefaultSkills.Riding) >= Cfg.S.KnightMinRiding;
	}

	private static bool IsRotOriginal(Hero h)
	{
		string text = h.StringId ?? string.Empty;
		return text.StartsWith("lord_", StringComparison.Ordinal) || text.StartsWith("ROTlord_", StringComparison.Ordinal) || text.StartsWith("ROTunique", StringComparison.Ordinal) || text.StartsWith("dead_lord_", StringComparison.Ordinal);
	}

	public static bool NotAKnight(Hero h)
	{
		if (h == null)
		{
			return false;
		}
		if (W.NameListed(h, Cfg.S.NotKnightNames))
		{
			return true;
		}
		return (Cfg.S.NotKnightHeroIds ?? string.Empty).Split(',').Any((string x) => x.Trim().Length > 0 && h.StringId == x.Trim());
	}

	public static bool IsHedgeKnight(Hero h)
	{
		if (h == null || !h.IsAlive || h.IsChild)
		{
			return false;
		}
		if (h.Clan != null && h.Clan.StringId.StartsWith("hedge_knights", StringComparison.Ordinal))
		{
			return true;
		}
		if (!h.IsWanderer || !Regions.Knightly(Regions.Of(h.Culture)))
		{
			return false;
		}
		if (NotAKnight(h) || h.Age < 18f || (h.IsFemale && !Cfg.S.FemaleKnightsMayTakeSquires))
		{
			return false;
		}
		return W.BestMelee(h) >= 75 && h.GetSkillValue(DefaultSkills.Riding) >= 40;
	}

	public void AddDeeds(int n, string why)
	{
		if (n <= 0)
		{
			return;
		}
		St.Deeds += n;
		Cfg.Log("Deed: " + why + " (+" + n + ", " + St.Deeds + ")");
		Cfg.Say("Deed: " + why + " (+" + n + ")");
		try
		{
			Rewards i = Rewards.I;
			if (i != null)
			{
				i.EarnMerit(1, why);
				i.DeedPopup(n, why);
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("merit: " + ex.Message);
		}
	}

	public override void Register()
	{
		CampaignEvents.TournamentFinished.AddNonSerializedListener(this, delegate(CharacterObject winner, MBReadOnlyList<CharacterObject> parts, Town town, ItemObject prize)
		{
			if (winner == CharacterObject.PlayerCharacter)
			{
				St.TourneyWins++;
				AddDeeds(Cfg.S.DeedsPerTournamentWin, "won the tournament at " + ((town == null) ? "a town" : town.Name.ToString()));
				if (town != null)
				{
					Aii.Regional(town.Settlement, Cfg.S.TaleNotableReach, string.Concat(Hero.MainHero.Name, " won the tourney at ", town.Name, "."));
				}
			}
		});
		CampaignEvents.MapEventEnded.AddNonSerializedListener(this, OnBattle);
		CampaignEvents.RaidCompletedEvent.AddNonSerializedListener(this, delegate(BattleSideEnum winner, RaidEventComponent raid)
		{
			try
			{
				if (Story.I.Region == Region.Ironborn && raid != null && raid.MapEvent != null && raid.MapEvent.IsPlayerMapEvent && winner == raid.MapEvent.PlayerSide)
				{
					St.Raids++;
					AddDeeds(Cfg.S.DeedsPerRaid, "paid the iron price in a raid");
				}
			}
			catch (Exception ex)
			{
				Cfg.Log("raid: " + ex.Message);
			}
		});
	}

	private void OnBattle(MapEvent me)
	{
		if (me == null || !me.IsPlayerMapEvent || !me.HasWinner || me.WinningSide != me.PlayerSide || Hunts.IsHunt(me))
		{
			return;
		}
		MapEventSide mapEventSide = me.GetMapEventSide((me.PlayerSide != BattleSideEnum.Attacker) ? BattleSideEnum.Attacker : BattleSideEnum.Defender);
		MapEventSide mapEventSide2 = me.GetMapEventSide(me.PlayerSide);
		if (mapEventSide == null)
		{
			return;
		}
		int num = 0;
		bool flag = false;
		foreach (MapEventParty party in mapEventSide.Parties)
		{
			if (party != null && party.Party != null)
			{
				num += party.Party.MemberRoster.TotalManCount;
				if (party.Party.LeaderHero != null && party.Party.LeaderHero.IsLord)
				{
					flag = true;
				}
			}
		}
		if (num < Cfg.S.MinEnemyTroopsForBattleDeed && !flag)
		{
			return;
		}
		if (flag && !St.IsKnight && !St.FieldValor && St.IsSquire && Cfg.S.FieldValorEnemies > 0 && num >= Cfg.S.FieldValorEnemies)
		{
			St.FieldValor = true;
			Ui.Tell("valor", 3, "Valor in the field", "Men will speak of this battle. Squires have been knighted young for less - Jaime Lannister was dubbed at fifteen, on the field, for his part against the Kingswood Brotherhood.\n\nThe years of service you still owe are halved.");
		}
		AddDeeds((!flag) ? Cfg.S.DeedsPerBattleWon : Cfg.S.DeedsPerBattleAgainstLord, (!flag) ? "victory in battle" : "victory over a lord's host");
		Hero i = Mentor;
		if (!St.IsKnight && i != null && mapEventSide2 != null && mapEventSide2.Parties.Any((MapEventParty p) => p != null && p.Party != null && p.Party.LeaderHero == i))
		{
			AddDeeds(1, "fought beside your knight, " + i.Name);
			if (Cfg.S.MentorRelationPerBattle > 0)
			{
				ChangeRelationAction.ApplyPlayerRelation(i, Cfg.S.MentorRelationPerBattle, affectRelatives: false, showQuickNotification: false);
			}
			Aii.Note(i, string.Concat("Your squire ", Hero.MainHero.Name, " fought at your side near ", W.NearName(MobileParty.MainParty), ", and you won."));
		}
	}

	public override void Daily()
	{
		Hero mentor = Mentor;
		if (mentor != null && !St.IsKnight && !IsKnight(mentor))
		{
			St.MentorId = string.Empty;
			Follow.I.Stop(null);
			Ui.Tell("no_knight", 3, "No knight", string.Concat(mentor.Name, " is no anointed knight, and cannot make one of you. You part as friends - but you must find a true knight to serve.\n\nYour deeds stay with you."), "So be it");
		}
		if (St.IsSquire && !St.IsKnight && St.SquireSince < 0.0)
		{
			St.SquireSince = W.Hours;
		}
	}

	public string Refusal(Hero k)
	{
		Hero mainHero = Hero.MainHero;
		Settings s = Cfg.S;
		Story i = Story.I;
		Region region = i.Region;
		if (!i.St.Set)
		{
			return "Tell your story first (" + Journal.Hint + ").";
		}
		if (!Regions.Knightly(region))
		{
			return string.Concat(k.Name, " will not train a ", region switch
			{
				Region.North => "Northman who keeps the Old Gods", 
				Region.Ironborn => "son of the Iron Islands", 
				_ => "foreigner", 
			}, " for knighthood.");
		}
		if (mainHero.Age > (float)s.SquireMaxAge)
		{
			return "\"You are too old to be anyone's squire.\"";
		}
		if (W.AtWar(k.MapFaction, mainHero.MapFaction))
		{
			return "\"Our realms are at war. I'll not take an enemy into my service.\"";
		}
		float relationWithPlayer = k.GetRelationWithPlayer();
		if (relationWithPlayer < -10f)
		{
			return string.Concat(k.Name, " dislikes you too much to take you on.");
		}
		Clan house = i.House;
		if (house != null && k.Clan != null && k.Clan.Leader != null && house.Leader != null && k.Clan != house && k.MapFaction != house.MapFaction && k.Clan.Leader.GetRelation(house.Leader) < -40)
		{
			return string.Concat("\"There is bad blood between House ", k.Clan.Name, " and House ", house.Name, ".\"");
		}
		int num = W.Trait(k, DefaultTraits.Honor);
		int num2 = W.Trait(k, DefaultTraits.Generosity);
		if (num >= 1 && W.Trait(mainHero, DefaultTraits.Mercy) <= -1)
		{
			return "\"I've heard what you've done. I don't train cruel men.\"";
		}
		if (num >= 1 && W.Trait(mainHero, DefaultTraits.Honor) <= -1)
		{
			return "\"A knight's word is his bond, and yours is worth nothing.\"";
		}
		bool flag = Regions.Of(k.Culture) == Region.Dorne;
		bool flag2 = i.Orig == Origin.Orphan || i.Orig == Origin.Smallfolk;
		if ((i.Orig == Origin.Bastard || i.Orig == Origin.HedgeBorn || i.Orig == Origin.Merchant) && !flag && !IsHedgeKnight(k) && num2 < 1 && relationWithPlayer < 10f)
		{
			return ((i.Orig == Origin.Bastard) ? "\"A bastard as my squire? Find another knight.\"" : ((i.Orig != Origin.Merchant) ? "\"A hedge-born nobody as my squire? Find another knight.\"" : "\"A merchant's get as my squire? Find another knight.\"")) + " (Dornish knights, hedge knights and generous lords care less - or win his favour.)";
		}
		if (flag2 && !IsHedgeKnight(k) && (num2 < 1 || !(relationWithPlayer >= 10f)))
		{
			return "\"I don't take smallfolk as squires.\" (A hedge knight might - or a generous lord who likes you.)";
		}
		return null;
	}

	public void TakeOn(Hero k)
	{
		if (Follow.I.Riding && Follow.I.Knight != k)
		{
			Follow.I.Stop(null);
		}
		St.MentorId = k.StringId;
		if (!St.IsSquire || St.SquireSince < 0.0)
		{
			St.SquireSince = W.Hours;
		}
		St.IsSquire = true;
		ChangeRelationAction.ApplyPlayerRelation(k, 5);
		Cfg.Log(string.Concat("Squire to ", k.Name, " (", k.StringId, ")."));
		Aii.Note(k, string.Concat("You took ", Hero.MainHero.Name, " as your squire. You mean to make a knight of them."));
		WkBehavior.RefreshNotes();
	}

	private static TextObject Why(string r)
	{
		return (r != null) ? new TextObject("{=!}" + r) : TextObject.GetEmpty();
	}

	public override void Tick(float dt)
	{
		Hero mentor = Mentor;
		_mentorSnap = ((mentor == null) ? string.Empty : mentor.StringId);
		_knightSnap = St.IsKnight;
		Hear();
		if ((_kt += dt) < 3f)
		{
			return;
		}
		_kt = 0f;
		try
		{
			_knightsNear = new HashSet<string>(from h in Nearby.Heroes().Where(IsKnight)
				select h.StringId);
		}
		catch
		{
		}
	}

	private void Accept(Hero k, string how)
	{
		if (k == null || St.IsKnight || Mentor == k)
		{
			return;
		}
		string text = ((!IsKnight(k)) ? string.Concat(k.Name, " is no anointed knight, and cannot make one of you.") : ((!W.AtWar(k.MapFaction, Hero.MainHero.MapFaction)) ? null : "Your realms are at war."));
		if (text != null)
		{
			Cfg.Log(string.Concat("take_squire by ", k.Name, " refused: ", text));
			Ui.TellNow("Not a squire yet", string.Concat(k.Name, " spoke of taking you on, but ", text));
			return;
		}
		Hero mentor = Mentor;
		TakeOn(k);
		Cfg.Log(string.Concat("take_squire: ", k.Name, " took you on ", how, (mentor == null) ? string.Empty : string.Concat(" (you leave ", mentor.Name, "'s service)"), "."));
		string text2 = Follow.I.Refusal(k);
		Ui.ChooseNow("Squire to " + k.Name, string.Concat((mentor == null) ? string.Empty : string.Concat("You leave ", mentor.Name, "'s service. "), "You are ", k.Name, "'s squire now.", (text2 != null) ? ("\n\n(" + text2 + ")") : " Will you ride in his company?"), new Pick[2]
		{
			(text2 != null) ? null : new Pick("Ride with him now", delegate
			{
				Follow.I.Ask(k);
			}, "You keep your own party and ride in his company."),
			new Pick((text2 != null) ? "So be it" : "Not yet - I'll find him", null, "Ask him in conversation when you're ready to ride.")
		});
	}

	internal static bool Promises(string text)
	{
		if (string.IsNullOrEmpty(text) || (text.IndexOf("squire", StringComparison.OrdinalIgnoreCase) < 0 && text.IndexOf("take you on", StringComparison.OrdinalIgnoreCase) < 0))
		{
			return false;
		}
		string[] array = Regex.Split(text, "(?<=[.!?])\\s+|\\n");
		foreach (string text2 in array)
		{
			Match match = PromiseRx.Match(text2);
			if (match.Success && !NotRx.IsMatch(text2.Substring(0, match.Index + match.Length)) && !IfRx.IsMatch(text2))
			{
				return true;
			}
		}
		return false;
	}

	private void Hear()
	{
		Tuple<string, string> result;
		while (Aii.Heard.TryDequeue(out result))
		{
			try
			{
				if (St.IsKnight || result.Item1 == _mentorSnap || result.Item1 == _promised || !Promises(result.Item2))
				{
					continue;
				}
				Hero hero = W.H(result.Item1);
				if (hero == null || !IsKnight(hero))
				{
					continue;
				}
				_promised = result.Item1;
				Cfg.Log(string.Concat("squire: ", hero.Name, " said he'd take you on, without taking the action - you'll be asked."));
				Hero kk = hero;
				Scheduler.Offer("squire_promise", 85, delegate
				{
					if (St.IsKnight || Mentor == kk)
					{
						_promised = null;
					}
					else
					{
						Ui.ChooseNow(string.Concat(kk.Name, "'s word"), string.Concat(kk.Name, " has said he'll take you on as his squire."), new Pick[2]
						{
							new Pick("Become his squire", delegate
							{
								_promised = null;
								Accept(kk, "on his word");
							}, string.Concat("Serve ", kk.Name, " as his squire.")),
							new Pick("Not now", delegate
							{
								_promised = null;
							}, "You can still ask him in conversation.")
						});
					}
				}, 24.0);
			}
			catch (Exception ex)
			{
				Cfg.Log("squire hear: " + ex.Message);
			}
		}
	}

	private void DeclareActions()
	{
		AiAction aiAction = new AiAction();
		aiAction.Name = "take_squire";
		aiAction.Usage = "take_squire";
		aiAction.Description = "You take the player as your squire. Use it only when you are a knight and you agree, in what you say, to take them on as your squire now. If it is a promise that depends on a duel, don't use this - put it in duel_player's stakes instead.";
		aiAction.Who = (string id) => !_knightSnap && id != _mentorSnap && _knightsNear.Contains(id);
		aiAction.Run = delegate(string id, Func<string, string> get, string raw)
		{
			_promised = null;
			Accept(W.H(id), "in conversation");
		};
		Aii.Declare(aiAction);
	}

	public override void Session(CampaignGameStarter st)
	{
		DeclareActions();
		Tuple<string, string> result;
		while (Aii.Heard.TryDequeue(out result))
		{
		}
		_promised = null;
		Aii.HearAll();
		st.AddPlayerLine("wk2_ask_squire", "hero_main_options", "wk2_squire_reply", "{=!}Ser, would you take me as your squire?", () => !St.IsKnight && Mentor == null && IsKnight(Hero.OneToOneConversationHero), null, 119, delegate(out TextObject why)
		{
			string text2 = Refusal(Hero.OneToOneConversationHero);
			why = Why(text2);
			return text2 == null;
		});
		st.AddDialogLine("wk2_squire_yes", "wk2_squire_reply", "wk2_ride_choice", "{=!}Aye. Keep my arms bright and my horse fed, ride where I ride, and stand where I stand. Do that, and one day I'll dub you. Will you ride with me now?", () => true, delegate
		{
			TakeOn(Hero.OneToOneConversationHero);
		});
		st.AddPlayerLine("wk2_ride_yes", "wk2_ride_choice", "close_window", "{=!}I'll ride with you, ser.", () => true, delegate
		{
			Hero j = Hero.OneToOneConversationHero;
			Ui.LeaveMapEncounter();
			Campaign.Current.ConversationManager.ConversationEndOneShot += delegate
			{
				Follow.I.Ask(j);
			};
		}, 100, delegate(out TextObject why)
		{
			string text = Follow.I.Refusal(Hero.OneToOneConversationHero);
			why = Why(text);
			return text == null;
		});
		st.AddPlayerLine("wk2_ride_no", "wk2_ride_choice", "close_window", "{=!}Not yet, ser. I have my own road for now - I'll find you.", () => true, delegate
		{
			Ui.LeaveMapEncounter();
		}, 99);
		st.AddPlayerLine("wk2_ask_swear", "hero_main_options", "wk2_swear_reply", "{=!}My lord, I would swear my sword to you.", delegate
		{
			Hero oneToOneConversationHero3 = Hero.OneToOneConversationHero;
			return !St.SwornSword && Story.I.Region == Region.North && oneToOneConversationHero3 != null && oneToOneConversationHero3.IsLord && Regions.Of(oneToOneConversationHero3.Culture) == Region.North && oneToOneConversationHero3.Clan != Clan.PlayerClan;
		}, null, 120, delegate(out TextObject why)
		{
			List<string> list2 = new List<string>();
			if (St.Deeds < Cfg.S.DeedsToSwearSword)
			{
				list2.Add("deeds " + St.Deeds + "/" + Cfg.S.DeedsToSwearSword);
			}
			if (W.BestMelee(Hero.MainHero) < Cfg.S.MeleeToSwearSword)
			{
				list2.Add("best melee " + W.BestMelee(Hero.MainHero) + "/" + Cfg.S.MeleeToSwearSword);
			}
			if (Hero.OneToOneConversationHero.GetRelationWithPlayer() < 0f)
			{
				list2.Add("he must think well of you");
			}
			why = Why((list2.Count != 0) ? ("Not yet: " + string.Join(", ", list2)) : null);
			return list2.Count == 0;
		});
		st.AddDialogLine("wk2_swear_yes", "wk2_swear_reply", "close_window", "{=!}Then kneel, and swear it before the old gods and the heart tree. Your sword is mine; my roof and my bread are yours.", () => true, delegate
		{
			Ui.LeaveMapEncounter();
			Hero oneToOneConversationHero2 = Hero.OneToOneConversationHero;
			St.SwornSword = true;
			St.SwornToId = oneToOneConversationHero2.StringId;
			ChangeRelationAction.ApplyPlayerRelation(oneToOneConversationHero2, 10);
			GainRenownAction.Apply(Hero.MainHero, 30f);
			Cfg.Say(string.Concat("You are now a sworn sword of ", oneToOneConversationHero2.Name, "."));
			Aii.Note(oneToOneConversationHero2, string.Concat(Hero.MainHero.Name, " knelt before the heart tree and swore their sword to you."));
		});
		st.AddPlayerLine("wk2_ask_captain", "hero_main_options", "wk2_captain_reply", "{=!}I have paid the iron price. Give me a ship and a crew of my own.", delegate
		{
			Hero oneToOneConversationHero = Hero.OneToOneConversationHero;
			return !St.Captain && Story.I.Region == Region.Ironborn && oneToOneConversationHero != null && oneToOneConversationHero.IsLord && Regions.Of(oneToOneConversationHero.Culture) == Region.Ironborn && oneToOneConversationHero.Clan != Clan.PlayerClan;
		}, null, 120, delegate(out TextObject why)
		{
			bool flag = St.Deeds >= Cfg.S.DeedsToBecomeCaptain;
			why = Why((!flag) ? ("Not yet: deeds " + St.Deeds + "/" + Cfg.S.DeedsToBecomeCaptain + " (raids and battles)") : null);
			return flag;
		});
		st.AddDialogLine("wk2_captain_yes", "wk2_captain_reply", "close_window", "{=!}What is dead may never die. Go, captain - and bring back salt and iron.", () => true, delegate
		{
			Ui.LeaveMapEncounter();
			St.Captain = true;
			ChangeRelationAction.ApplyPlayerRelation(Hero.OneToOneConversationHero, 10);
			GainRenownAction.Apply(Hero.MainHero, 50f);
			Cfg.Say("You are now an ironborn captain.");
		});
		st.AddPlayerLine("wk2_ask_dawn", "hero_main_options", "wk2_dawn_reply", "{=!}I ask House Dayne to judge whether I am worthy of Dawn.", () => St.IsKnight && !St.IsSwordOfMorning && IsHouseDayne(Hero.OneToOneConversationHero) && !Hero.OneToOneConversationHero.IsChild, null, 121, delegate(out TextObject why)
		{
			List<string> list = DawnGaps(Hero.OneToOneConversationHero);
			why = Why((list.Count != 0) ? ("Not worthy yet: " + string.Join(", ", list)) : null);
			return list.Count == 0;
		});
		st.AddDialogLine("wk2_dawn_yes", "wk2_dawn_reply", "close_window", "{=!}The pale blade has waited at Starfall for one worthy of it. We have watched you. You are that knight. Take Dawn, Sword of the Morning.", () => true, delegate
		{
			Ui.LeaveMapEncounter();
			Hero i = Hero.OneToOneConversationHero;
			Campaign.Current.ConversationManager.ConversationEndOneShot += delegate
			{
				GrantDawn(i);
			};
		});
		Cfg.Log("Squire: mentor=" + ((Mentor == null) ? "-" : Mentor.Name.ToString()) + " knight=" + St.IsKnight + " deeds=" + St.Deeds + " years=" + ServiceYears.ToString("0.0"));
	}

	public List<string> KnightingGaps(Hero knight)
	{
		List<string> list = new List<string>();
		Settings s = Cfg.S;
		Region region = Story.I.Region;
		if (!Regions.Knightly(region))
		{
			list.Add("your people do not make knights");
			return list;
		}
		Hero mentor = Mentor;
		bool flag = mentor != null && knight == mentor;
		int num = s.DeedsToBeKnighted + ((!flag) ? s.ExtraDeedsWithoutMentor : 0);
		if (St.Deeds < num)
		{
			list.Add("deeds " + St.Deeds + "/" + num + ((!flag) ? " (more, not being his squire)" : string.Empty));
		}
		if (s.MinYearsAsSquire > 0)
		{
			double num2 = (double)s.MinYearsAsSquire * ((!St.FieldValor) ? 1.0 : 0.5);
			if (ServiceYears < num2)
			{
				list.Add("years of service " + ServiceYears.ToString("0.0") + "/" + num2.ToString("0.#") + ((!St.FieldValor) ? string.Empty : " (halved for valor)"));
			}
		}
		if (Hero.MainHero.Age < (float)s.MinAgeToBeKnighted)
		{
			list.Add("age " + (int)Hero.MainHero.Age + "/" + s.MinAgeToBeKnighted);
		}
		if (W.BestMelee(Hero.MainHero) < s.MeleeSkillToBeKnighted)
		{
			list.Add("best melee " + W.BestMelee(Hero.MainHero) + "/" + s.MeleeSkillToBeKnighted);
		}
		if (W.Skill(DefaultSkills.Riding) < s.RidingToBeKnighted)
		{
			list.Add("riding " + W.Skill(DefaultSkills.Riding) + "/" + s.RidingToBeKnighted);
		}
		if (knight != null && !flag && knight.GetRelationWithPlayer() < (float)s.MinRelationNonMentorKnight)
		{
			list.Add(string.Concat("relation with ", knight.Name, " ", (int)knight.GetRelationWithPlayer(), "/", s.MinRelationNonMentorKnight));
		}
		if (knight != null && !flag)
		{
			string text = Refusal(knight);
			if (text != null)
			{
				list.Add("he would not knight you: " + text);
			}
		}
		return list;
	}

	private static Clan DayneClan()
	{
		return Clan.All.FirstOrDefault((Clan c) => c.StringId == Cfg.S.DayneClanId);
	}

	private static bool IsHouseDayne(Hero h)
	{
		if (h == null)
		{
			return false;
		}
		if (h.StringId == Cfg.S.EdricDayneId)
		{
			return true;
		}
		Clan clan = DayneClan();
		return clan != null && h.Clan == clan;
	}

	private bool PlayerIsDayne()
	{
		if (Story.I.St.HouseId == Cfg.S.DayneClanId)
		{
			return true;
		}
		string text = string.Concat(Hero.MainHero.Name, " ", (Clan.PlayerClan == null) ? string.Empty : Clan.PlayerClan.Name.ToString(), " ", Story.I.St.SecretParent);
		return text.IndexOf("Dayne", StringComparison.OrdinalIgnoreCase) >= 0;
	}

	private List<string> DawnGaps(Hero judge)
	{
		List<string> list = new List<string>();
		Settings s = Cfg.S;
		if (!St.IsKnight)
		{
			list.Add("you must be a knight");
		}
		if (s.RequireDayneName && !PlayerIsDayne())
		{
			list.Add("only a knight of House Dayne may bear Dawn");
		}
		if (W.Skill(DefaultSkills.TwoHanded) < s.TwoHandedForDawn)
		{
			list.Add("Two-Handed " + W.Skill(DefaultSkills.TwoHanded) + "/" + s.TwoHandedForDawn);
		}
		if (St.Deeds < s.DeedsForDawn)
		{
			list.Add("deeds " + St.Deeds + "/" + s.DeedsForDawn);
		}
		if (St.TourneyWins < s.TournamentWinsForDawn)
		{
			list.Add("tournament wins " + St.TourneyWins + "/" + s.TournamentWinsForDawn);
		}
		if (Clan.PlayerClan == null || Clan.PlayerClan.Tier < s.MinClanTierForDawn)
		{
			list.Add("clan tier " + ((Clan.PlayerClan != null) ? Clan.PlayerClan.Tier : 0) + "/" + s.MinClanTierForDawn);
		}
		if (judge != null && judge.GetRelationWithPlayer() < (float)s.MinRelationWithDayne)
		{
			list.Add(string.Concat("relation with ", judge.Name, " ", (int)judge.GetRelationWithPlayer(), "/", s.MinRelationWithDayne));
		}
		if (s.RequireAtStarfall && (Settlement.CurrentSettlement == null || Settlement.CurrentSettlement.StringId != s.StarfallId))
		{
			list.Add("the judgement must happen at Starfall");
		}
		return list;
	}

	private void GrantDawn(Hero judge)
	{
		try
		{
			EquipmentElement rosterElement = DawnFactory.Find();
			if (rosterElement.Item == null)
			{
				Cfg.Say("No greatsword exists to be Dawn - see westeros_kings.log.");
				return;
			}
			MobileParty.MainParty.ItemRoster.AddToCounts(rosterElement, 1);
			St.IsSwordOfMorning = true;
			Hero h = Hero.MainHero;
			if (Cfg.S.SwordOfTheMorningInName)
			{
				h.SetName(new TextObject("{=!}" + ((!Cfg.S.AddSerToName) ? h.FirstName.ToString() : ("Ser " + h.FirstName)) + ", Sword of the Morning"), h.FirstName);
			}
			if (Cfg.S.RenownForDawn > 0)
			{
				GainRenownAction.Apply(h, Cfg.S.RenownForDawn);
			}
			Clan clan = DayneClan();
			if (clan != null)
			{
				foreach (Hero item in clan.Heroes.Where((Hero x) => x.IsAlive && x != h))
				{
					ChangeRelationAction.ApplyPlayerRelation(item, 15, affectRelatives: false, showQuickNotification: false);
				}
			}
			if (judge != null && (clan == null || judge.Clan != clan))
			{
				ChangeRelationAction.ApplyPlayerRelation(judge, 15);
			}
			Aii.Regional(Settlement.CurrentSettlement ?? W.Here(), Cfg.S.TaleLegendReach, string.Concat("House Dayne has a Sword of the Morning again: ", h.Name, " bears Dawn."));
			Ui.TellNow("The Sword of the Morning", "The blade is pale as milkglass and seems to hold the light of the morning within it.\n\nWord will spread from Starfall: House Dayne has a Sword of the Morning again.\n\n(Dawn is in your inventory.)", "Take up Dawn");
		}
		catch (Exception ex)
		{
			Cfg.Log("dawn: " + ex);
		}
	}

	public void ShowStanding()
	{
		Story i = Story.I;
		Region region = i.Region;
		Hero mentor = Mentor;
		string text = (St.IsSwordOfMorning ? "Sword of the Morning" : (St.IsKnight ? "Knight" : (St.Captain ? "Ironborn captain" : (St.SwornSword ? "Sworn sword" : ((mentor != null) ? ("Squire to " + mentor.Name) : ((!St.IsSquire) ? "Unproven" : "Squire without a knight"))))));
		List<string> list = new List<string>();
		list.Add(string.Concat("Origin: ", i.Orig, (i.St.HouseName.Length <= 0) ? string.Empty : (" of House " + i.St.HouseName), "    Road: ", region));
		list.Add("Rank: " + text + ((!St.IsKnight || St.KnightedBy.Length <= 0) ? string.Empty : (" (dubbed by " + St.KnightedBy + ")")));
		list.Add("Deeds: " + St.Deeds + "    Tournament wins: " + St.TourneyWins + ((region != Region.Ironborn) ? string.Empty : ("    Raids: " + St.Raids)) + ((!St.IsSquire || St.IsKnight) ? string.Empty : ("    Service: " + ServiceYears.ToString("0.0") + " years")));
		list.Add("One-Handed " + W.Skill(DefaultSkills.OneHanded) + "  Two-Handed " + W.Skill(DefaultSkills.TwoHanded) + "  Polearm " + W.Skill(DefaultSkills.Polearm) + "  Riding " + W.Skill(DefaultSkills.Riding));
		list.Add(string.Empty);
		List<string> list2 = list;
		Follow i2 = Follow.I;
		if (i2.Riding)
		{
			list2.Add(string.Concat("You ride in ", i2.Knight.Name, "'s company", (!i2.Away) ? string.Empty : " - but you are away from it (ride up to him to fall back in)", ". ", KnightMind.I.Doing(i2.Knight) ?? string.Empty));
		}
		if (region == Region.North && !St.SwornSword)
		{
			list2.Add("Swear your sword to a Northern lord: deeds " + St.Deeds + "/" + Cfg.S.DeedsToSwearSword + ", melee " + W.BestMelee(Hero.MainHero) + "/" + Cfg.S.MeleeToSwearSword + ".");
		}
		else if (region == Region.Ironborn && !St.Captain)
		{
			list2.Add("Earn a captaincy from an Ironborn lord: deeds " + St.Deeds + "/" + Cfg.S.DeedsToBecomeCaptain + ".");
		}
		else if (!St.IsKnight && Regions.Knightly(region))
		{
			if (mentor == null)
			{
				list2.Add("Find a knight to take you as squire (" + ((i.Orig != Origin.Orphan && i.Orig != Origin.Smallfolk) ? "a Westerosi or Dornish knight" : "a hedge knight") + "). Some will refuse you, and say why.");
			}
			List<string> list3 = KnightingGaps(mentor);
			list2.Add((list3.Count != 0) ? ("To be knighted" + ((mentor == null) ? string.Empty : (" by " + mentor.Name)) + ": " + string.Join(", ", list3) + ".") : ("You are ready. Ask " + ((mentor == null) ? "a knight" : mentor.Name.ToString()) + " to knight you."));
		}
		else if (St.IsKnight && !St.IsSwordOfMorning)
		{
			List<string> list4 = DawnGaps(null);
			list2.Add((list4.Count != 0) ? ("For Dawn: " + string.Join(", ", list4) + ".") : "House Dayne may judge you worthy of Dawn.");
		}
		try
		{
			List<string> list5 = ((Company.I == null) ? new List<string>() : Company.I.CompanyStanding().ToList());
			if (list5.Count > 0)
			{
				list2.Add(string.Empty);
				list2.AddRange(list5);
			}
		}
		catch
		{
		}
		InformationManager.ShowInquiry(new InquiryData("Knightly standing", string.Join("\n", list2), isAffirmativeOptionShown: true, isNegativeOptionShown: false, "Close", null, null, null, string.Empty));
	}

	public override IEnumerable<Hero> Subjects()
	{
		Hero i = Mentor;
		if (i != null)
		{
			yield return i;
		}
	}

	public override string Notes(Hero h)
	{
		Hero mentor = Mentor;
		if (mentor == null || h != mentor || St.IsKnight)
		{
			return null;
		}
		Hero mainHero = Hero.MainHero;
		SkillObject skillObject = W.BestMeleeSkill(mainHero);
		string text = ((Cfg.S.MinYearsAsSquire <= 0) ? string.Empty : (", " + ServiceYears.ToString("0.#") + " of the " + ((double)Cfg.S.MinYearsAsSquire * ((!St.FieldValor) ? 1.0 : 0.5)).ToString("0.#") + " years of service you require"));
		return string.Concat(mainHero.Name, " is your squire; you took them on yourself and mean to make a knight of them. You are demanding but fair, and speak to them as a knight to his squire. Their progress as you see it: ", St.Deeds, " of the ", Cfg.S.DeedsToBeKnighted, " deeds a squire needs", text, (St.TourneyWins <= 0) ? string.Empty : (", " + St.TourneyWins + " tourney win(s)"), "; ", skillObject.Name, " ", mainHero.GetSkillValue(skillObject), " against your ", mentor.GetSkillValue(skillObject), ", riding ", mainHero.GetSkillValue(DefaultSkills.Riding), ".", (St.LastLesson.Length <= 0) ? string.Empty : (" Their last lesson: " + St.LastLesson + "."), " When they are ready, you will knight them yourself - no squire is knighted in a season, whatever their deeds.", (Story.I.PublicLine() == null) ? string.Empty : (" " + Story.I.PublicLine()));
	}
}
