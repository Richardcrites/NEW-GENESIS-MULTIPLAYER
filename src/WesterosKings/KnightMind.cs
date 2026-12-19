using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace WesterosKings;

public class KnightMind : WkSystem
{
	[Flags]
	public enum T
	{
		None = 0,
		Jouster = 1,
		Courtier = 2,
		Dutiful = 4,
		Errant = 8,
		Homebody = 0x10,
		Reaver = 0x20
	}

	private class Lore
	{
		public T Tags;

		public List<string> Haunts = new List<string>();
	}

	public KnightMindState St = new KnightMindState();

	private bool _reapply;

	private static Dictionary<string, Lore> _lore;

	private static Settlement _suggested;

	public override string Name => "knightmind";

	public static KnightMind I => WkBehavior.Get<KnightMind>();

	public override object SaveState()
	{
		try
		{
			MobileParty mobileParty = CampParty();
			if (mobileParty != null)
			{
				mobileParty.Ai.SetDoNotMakeNewDecisions(doNotMakeNewDecisions: false);
				_reapply = true;
			}
		}
		catch
		{
		}
		return St;
	}

	public override void LoadState(string json)
	{
		St = WkSystem.FromJson<KnightMindState>(json);
		if (St.Plans == null)
		{
			St.Plans = new Dictionary<string, Plan>();
		}
		if (St.NextIdle == null)
		{
			St.NextIdle = new Dictionary<string, double>();
		}
		if (St.LastDone == null)
		{
			St.LastDone = new Dictionary<string, string>();
		}
		_reapply = St.CampedId.Length > 0;
	}

	private static Lore LoreOf(Hero h)
	{
		if (_lore == null)
		{
			_lore = new Dictionary<string, Lore>(StringComparer.OrdinalIgnoreCase);
			string[] array = (Cfg.S.LoreTemperaments ?? string.Empty).Split(';');
			foreach (string text in array)
			{
				int num = text.IndexOf('=');
				if (num <= 0)
				{
					continue;
				}
				string key = text.Substring(0, num).Trim();
				string text2 = text.Substring(num + 1);
				Lore lore = new Lore();
				int num2 = text2.IndexOf('@');
				string text3 = ((num2 < 0) ? text2 : text2.Substring(0, num2));
				string[] array2 = text3.Split(',');
				foreach (string text4 in array2)
				{
					if (Enum.TryParse<T>(text4.Trim(), ignoreCase: true, out var result))
					{
						lore.Tags |= result;
					}
				}
				if (num2 >= 0)
				{
					lore.Haunts.AddRange(from x in text2.Substring(num2 + 1).Split(',')
						select x.Trim() into x
						where x.Length > 0
						select x);
				}
				_lore[key] = lore;
			}
		}
		foreach (KeyValuePair<string, Lore> item in _lore)
		{
			if (W.NameListed(h, item.Key))
			{
				return item.Value;
			}
		}
		return null;
	}

	public static T Temper(Hero h)
	{
		Lore lore = LoreOf(h);
		if (lore != null && lore.Tags != 0)
		{
			return lore.Tags;
		}
		T t = T.None;
		int num = W.Trait(h, DefaultTraits.Valor);
		int num2 = W.Trait(h, DefaultTraits.Honor);
		int num3 = W.Trait(h, DefaultTraits.Calculating);
		int num4 = W.Trait(h, DefaultTraits.Mercy);
		int num5 = W.Trait(h, DefaultTraits.Generosity);
		if (num >= 1 || h.GetSkillValue(DefaultSkills.Riding) >= 150)
		{
			t |= T.Jouster;
		}
		if (num3 >= 1 || (h.Clan != null && h.Clan.Kingdom != null && h.Clan.Kingdom.Leader != null && h.Clan.Kingdom.Leader.Clan == h.Clan))
		{
			t |= T.Courtier;
		}
		if (num2 >= 1)
		{
			t |= T.Dutiful;
		}
		if ((num2 >= 1 && num4 >= 1) || Squire.IsHedgeKnight(h))
		{
			t |= T.Errant;
		}
		if (num <= 0 && num5 >= 1)
		{
			t |= T.Homebody;
		}
		if (num4 <= -1 && num2 <= -1)
		{
			t |= T.Reaver;
		}
		return (t != 0) ? t : T.Dutiful;
	}

	public static string TemperText(Hero h)
	{
		T t = Temper(h);
		List<string> list = new List<string>();
		if ((t & T.Jouster) != 0)
		{
			list.Add("loves the lists");
		}
		if ((t & T.Courtier) != 0)
		{
			list.Add("keeps close to court and his liege");
		}
		if ((t & T.Dutiful) != 0)
		{
			list.Add("is dutiful to his lands and lord");
		}
		if ((t & T.Errant) != 0)
		{
			list.Add("rides out against outlaws as a knight's vows demand");
		}
		if ((t & T.Homebody) != 0)
		{
			list.Add("is happiest at his own hearth");
		}
		if ((t & T.Reaver) != 0)
		{
			list.Add("is hard and cruel");
		}
		Lore lore = LoreOf(h);
		if (lore != null && lore.Haunts.Count > 0)
		{
			list.Add("is most often found at " + string.Join(" or ", lore.Haunts));
		}
		return string.Join(", ", list);
	}

	public static int Care(Hero k)
	{
		int num = 40 + 12 * W.Trait(k, DefaultTraits.Honor) + 8 * W.Trait(k, DefaultTraits.Generosity) + 6 * W.Trait(k, DefaultTraits.Mercy) + 6 * W.Trait(k, DefaultTraits.Valor) - 6 * W.Trait(k, DefaultTraits.Calculating);
		try
		{
			num += (int)k.GetRelationWithPlayer() / 3;
		}
		catch
		{
		}
		if (Squire.I.IsMentor(k))
		{
			num += 20;
		}
		return Math.Max(0, Math.Min(100, num));
	}

	private Plan PlanOf(Hero k)
	{
		Plan value;
		return (k == null || !St.Plans.TryGetValue(k.StringId, out value)) ? null : value;
	}

	public void SetPlan(Hero k, string kind, Settlement dest, float score, string why, bool promised, double days = 6.0, double stayHours = 12.0)
	{
		if (k == null || dest == null)
		{
			return;
		}
		St.Plans[k.StringId] = new Plan
		{
			Kind = kind,
			DestId = dest.StringId,
			Score = score,
			Why = why,
			Promised = promised,
			Until = W.Hours + days * 24.0,
			StayHours = stayHours
		};
		MobileParty partyBelongedTo = k.PartyBelongedTo;
		if (partyBelongedTo != null && partyBelongedTo.LeaderHero == k)
		{
			try
			{
				partyBelongedTo.Ai.RethinkAtNextHourlyTick = true;
			}
			catch
			{
			}
		}
		Cfg.Log(string.Concat(k.Name, " plans: ", kind, " -> ", dest.Name, " (", why, ")", (!promised) ? string.Empty : " [promised]"));
		if (Follow.I.IsFollowing(k))
		{
			Ui.Quick(string.Concat(k.Name, ": ", why), k);
		}
	}

	public void ClearPlan(Hero k)
	{
		if (k != null)
		{
			St.Plans.Remove(k.StringId);
		}
	}

	public Settlement PlanDest(Hero k)
	{
		Plan plan = PlanOf(k);
		return (plan == null) ? null : W.S(plan.DestId);
	}

	public bool HasPromise(Hero k)
	{
		return PlanOf(k)?.Promised ?? false;
	}

	public string Doing(Hero k)
	{
		if (k == null)
		{
			return null;
		}
		if (IsCamped(k))
		{
			return "camped for the night near " + St.CampNear + ".";
		}
		Plan plan = PlanOf(k);
		Settlement settlement = ((plan == null) ? null : W.S(plan.DestId));
		if (plan == null || settlement == null)
		{
			return null;
		}
		string text = ((!plan.Arrived) ? "riding to " : "at ");
		return plan.Kind switch
		{
			"knighting" => string.Concat(text, "the sept at ", settlement.Name, " to knight his squire before the Seven - he has promised it."), 
			"tourney" => string.Concat(text, "the tourney at ", settlement.Name, "."), 
			"liege" => string.Concat((!plan.Arrived) ? "riding to attend his liege at " : "attending his liege at ", settlement.Name, "."), 
			"home" => string.Concat((!plan.Arrived) ? "riding home to " : "resting his men at ", settlement.Name, "."), 
			"shelter" => string.Concat("seeking a roof for the night at ", settlement.Name, "."), 
			_ => string.Concat(text, settlement.Name, (plan.Why.Length <= 0) ? string.Empty : (" (" + plan.Why + ")"), "."), 
		};
	}

	private bool Shapes(Hero k)
	{
		if (k == null || !Cfg.S.KnightTemperaments)
		{
			return false;
		}
		if (Follow.I.IsFollowing(k) || Squire.I.IsMentor(k) || St.Plans.ContainsKey(k.StringId))
		{
			return true;
		}
		return Cfg.S.AllKnightsChooseTheirRoad && Squire.IsKnight(k);
	}

	public override void Register()
	{
		CampaignEvents.AiHourlyTickEvent.AddNonSerializedListener(this, delegate(MobileParty party, PartyThinkParams think)
		{
			try
			{
				Think(party, think);
			}
			catch (Exception ex)
			{
				Cfg.Log("knight think: " + ex.Message);
			}
		});
	}

	private void Think(MobileParty party, PartyThinkParams think)
	{
		if (party == null || think == null || !party.IsLordParty)
		{
			return;
		}
		Hero leaderHero = party.LeaderHero;
		if (leaderHero == null || leaderHero == Hero.MainHero || party.Army != null || party.MapEvent != null || party.SiegeEvent != null || party.IsCurrentlyAtSea || !Shapes(leaderHero))
		{
			return;
		}
		Plan plan = PlanOf(leaderHero);
		if (plan == null && !Follow.I.IsFollowing(leaderHero) && !Squire.I.IsMentor(leaderHero) && Cfg.S.OtherKnightsOnlyInPeace && W.RealmAtWar(party.MapFaction))
		{
			return;
		}
		if (plan == null)
		{
			plan = ChooseIdle(leaderHero, party);
		}
		if (plan != null)
		{
			Settlement settlement = W.S(plan.DestId);
			if (settlement == null || settlement.IsUnderSiege || W.AtWar(settlement.MapFaction, party.MapFaction) || W.Hours > plan.Until)
			{
				ClearPlan(leaderHero);
			}
			else if (plan.Promised || !EnemyLordsNear(party))
			{
				float item = plan.Score * Math.Max(0.1f, Cfg.S.KnightPlanWeight);
				AIBehaviorData item2 = new AIBehaviorData(settlement, (!(plan.Kind == "patrol")) ? AiBehavior.GoToSettlement : AiBehavior.PatrolAroundPoint, MobileParty.NavigationType.Default, willGatherArmy: false, isFromPort: false, isTargetingPort: false);
				(AIBehaviorData, float) value = (item2, item);
				think.AddBehaviorScore(in value);
			}
		}
	}

	private static bool EnemyLordsNear(MobileParty p)
	{
		if (!(p.MapFaction is Kingdom b))
		{
			return false;
		}
		Vec2 getPosition2D = p.GetPosition2D;
		float num = Cfg.S.KnightWarRadius * Cfg.S.KnightWarRadius;
		foreach (MobileParty allLordParty in MobileParty.AllLordParties)
		{
			if (allLordParty != null && allLordParty.IsActive && allLordParty.MapFaction != null && W.AtWar(allLordParty.MapFaction, b) && allLordParty.GetPosition2D.DistanceSquared(getPosition2D) < num)
			{
				return true;
			}
		}
		return false;
	}

	private IEnumerable<Settlement> Near(MobileParty p, Func<Settlement, bool> ok, float max)
	{
		bool essos = W.InEssos(p);
		Vec2 me = p.GetPosition2D;
		return from s in Settlement.All
			where s != null && (s.IsTown || s.IsCastle) && !s.IsUnderSiege && W.IsEssos(s) == essos && !W.AtWar(s.MapFaction, p.MapFaction) && s.GetPosition2D.Distance(me) <= max && ok(s)
			orderby s.GetPosition2D.DistanceSquared(me)
			select s;
	}

	private void Rest(Hero k, Settlement d)
	{
		St.LastDone[k.StringId] = d.StringId + "|" + W.Hours.ToString(CultureInfo.InvariantCulture);
	}

	private bool JustDone(Hero k, Settlement s)
	{
		if (s == null || !St.LastDone.TryGetValue(k.StringId, out var value))
		{
			return false;
		}
		int num = value.LastIndexOf('|');
		if (num <= 0 || !double.TryParse(value.Substring(num + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			return false;
		}
		return value.Substring(0, num) == s.StringId && W.Hours - result < (double)Math.Max(24, Cfg.S.KnightRestHours);
	}

	private Plan ChooseIdle(Hero k, MobileParty p)
	{
		if (St.NextIdle.TryGetValue(k.StringId, out var value) && W.Hours < value)
		{
			return null;
		}
		St.NextIdle[k.StringId] = W.Hours + (double)Math.Max(6, Cfg.S.KnightIdleHours);
		if (!Cfg.S.KnightTravelsWhenIdle)
		{
			return null;
		}
		T t = Temper(k);
		List<Tuple<float, string, Settlement, string, double>> list = new List<Tuple<float, string, Settlement, string, double>>();
		Settlement settlement = Near(p, W.HasTourney, Cfg.S.KnightTourneyMaxDistance).FirstOrDefault();
		if (settlement != null)
		{
			list.Add(Tuple.Create(((t & T.Jouster) == 0) ? 1f : 3f, "tourney", settlement, "a tourney is called at " + settlement.Name, 24.0));
		}
		Lore lore = LoreOf(k);
		if (lore != null)
		{
			foreach (string hn in lore.Haunts)
			{
				Settlement settlement2 = Settlement.All.FirstOrDefault((Settlement x) => x.Name.ToString().Equals(hn, StringComparison.OrdinalIgnoreCase));
				if (settlement2 != null && settlement2 != p.CurrentSettlement && !W.AtWar(settlement2.MapFaction, p.MapFaction) && W.Dist(p, settlement2) <= Cfg.S.KnightFarRide * 1.5f)
				{
					list.Add(Tuple.Create(2.5f, "haunt", settlement2, "back to " + settlement2.Name, 36.0));
				}
			}
		}
		Settlement settlement3 = ((k.Clan == null) ? null : (from s in k.Clan.Settlements
			where (s.IsTown || s.IsCastle) && !s.IsUnderSiege
			orderby W.Dist(p, s)
			select s).FirstOrDefault());
		if (settlement3 != null && settlement3 != p.CurrentSettlement)
		{
			list.Add(Tuple.Create(((t & T.Homebody) != 0) ? 2.5f : ((p.MemberRoster.TotalWounded <= p.MemberRoster.TotalManCount / 4) ? 0.7f : 2f), "home", settlement3, string.Concat("home to ", settlement3.Name, " to rest his men"), 24.0));
		}
		Hero hero = ((k.Clan == null || k.Clan.Kingdom == null) ? null : k.Clan.Kingdom.Leader);
		Settlement settlement4 = ((hero == null || hero == k) ? null : (hero.CurrentSettlement ?? ((hero.Clan == null) ? null : hero.Clan.Settlements.FirstOrDefault((Settlement s) => s.IsTown))));
		if (settlement4 != null && settlement4 != p.CurrentSettlement && W.Dist(p, settlement4) <= Cfg.S.KnightFarRide)
		{
			list.Add(Tuple.Create(((t & T.Courtier) == 0) ? 0.5f : 2.5f, "liege", settlement4, string.Concat("to attend ", hero.Name, " at ", settlement4.Name), 18.0));
		}
		if ((t & (T.Dutiful | T.Errant)) != 0 && settlement3 != null)
		{
			list.Add(Tuple.Create(1.2f, "patrol", settlement3, string.Concat("riding the roads about ", settlement3.Name, " against outlaws"), 0.0));
		}
		list.RemoveAll((Tuple<float, string, Settlement, string, double> o) => o.Item2 != "tourney" && JustDone(k, o.Item3));
		if (list.Count == 0)
		{
			return null;
		}
		float num = list.Sum((Tuple<float, string, Settlement, string, double> o) => o.Item1);
		float num2 = MBRandom.RandomFloat * num;
		foreach (Tuple<float, string, Settlement, string, double> item in list)
		{
			num2 -= item.Item1;
			if (num2 <= 0f)
			{
				SetPlan(k, item.Item2, item.Item3, (!(item.Item2 == "patrol")) ? 1.4f : 0.9f, item.Item4, promised: false, 5.0, item.Item5);
				return PlanOf(k);
			}
		}
		return null;
	}

	public override void Hourly()
	{
		foreach (string item in St.Plans.Keys.ToList())
		{
			Hero hero = W.H(item);
			Plan plan = St.Plans[item];
			Settlement settlement = W.S(plan.DestId);
			if (hero == null || !hero.IsAlive || settlement == null || W.Hours > plan.Until)
			{
				St.Plans.Remove(item);
				if (hero != null && settlement != null)
				{
					Rest(hero, settlement);
				}
				continue;
			}
			MobileParty partyBelongedTo = hero.PartyBelongedTo;
			if (!plan.Arrived && partyBelongedTo != null && (partyBelongedTo.CurrentSettlement == settlement || (plan.Kind == "patrol" && W.Dist(partyBelongedTo, settlement) < 8f)))
			{
				plan.Arrived = true;
				plan.StayUntil = W.Hours + plan.StayHours;
				Cfg.Log(string.Concat(hero.Name, " arrived: ", plan.Kind, " at ", settlement.Name));
			}
			if (plan.Arrived && plan.Kind != "knighting" && W.Hours > plan.StayUntil)
			{
				St.Plans.Remove(item);
				Rest(hero, settlement);
				if (Follow.I.IsFollowing(hero))
				{
					Cfg.Say(string.Concat(hero.Name, " is done at ", settlement.Name, "."));
				}
			}
		}
		NightCamp();
	}

	private MobileParty CampParty()
	{
		Hero hero = W.H(St.CampedId);
		MobileParty mobileParty = hero?.PartyBelongedTo;
		return (mobileParty == null || mobileParty.LeaderHero != hero) ? null : mobileParty;
	}

	public bool IsCamped(Hero k)
	{
		return k != null && St.CampedId == k.StringId && St.CampUntil > W.Hours;
	}

	private static bool Night(float h)
	{
		return (Cfg.S.CampFromHour > Cfg.S.CampBreakHour) ? (h >= Cfg.S.CampFromHour || h < Cfg.S.CampBreakHour) : (h >= Cfg.S.CampFromHour && h < Cfg.S.CampBreakHour);
	}

	private void NightCamp()
	{
		MobileParty mobileParty = CampParty();
		if (St.CampedId.Length > 0)
		{
			bool flag = !Night(W.HourOfDay) || W.Hours > St.CampUntil;
			bool flag2 = mobileParty == null || mobileParty.MapEvent != null || mobileParty.Army != null || mobileParty.SiegeEvent != null || W.Threatened(mobileParty) || EnemyLordsNear(mobileParty);
			if (!flag && !flag2)
			{
				try
				{
					if (!mobileParty.Ai.DoNotMakeNewDecisions)
					{
						mobileParty.Ai.SetDoNotMakeNewDecisions(doNotMakeNewDecisions: true);
						mobileParty.SetMoveModeHold();
					}
					return;
				}
				catch
				{
					return;
				}
			}
			BreakCamp(mobileParty, (!flag) ? "breaks camp - there is danger near" : "breaks camp at first light");
		}
		else
		{
			if (!Cfg.S.NightCamp || !Night(W.HourOfDay))
			{
				return;
			}
			Hero hero = ((!Follow.I.WithHim) ? null : Follow.I.Knight);
			MobileParty p = hero?.PartyBelongedTo;
			if (p == null || p.LeaderHero != hero || p.CurrentSettlement != null || p.Army != null || p.MapEvent != null || p.SiegeEvent != null || p.IsCurrentlyAtSea || W.Threatened(p) || EnemyLordsNear(p))
			{
				return;
			}
			Settlement settlement = PlanDest(hero);
			if (settlement != null && W.Dist(p, settlement) <= Cfg.S.CampPushOnDistance)
			{
				return;
			}
			Settlement settlement2 = (from s in Settlement.All
				where (s.IsTown || s.IsCastle) && !s.IsUnderSiege && !W.AtWar(s.MapFaction, p.MapFaction) && W.Dist(p, s) <= 4f
				orderby W.Dist(p, s)
				select s).FirstOrDefault();
			if (settlement2 != null && PlanOf(hero) == null)
			{
				SetPlan(hero, "shelter", settlement2, 4f, "a roof for the night at " + settlement2.Name, promised: false, 0.6, 9.0);
				return;
			}
			try
			{
				p.Ai.SetDoNotMakeNewDecisions(doNotMakeNewDecisions: true);
				p.SetMoveModeHold();
			}
			catch (Exception ex)
			{
				Cfg.Log("camp: " + ex.Message);
				return;
			}
			St.CampedId = hero.StringId;
			St.CampNear = W.NearName(p);
			float hourOfDay = W.HourOfDay;
			St.CampUntil = W.Hours + (double)((Cfg.S.CampBreakHour - hourOfDay + 24f) % 24f) + 0.5;
			Cfg.Log(string.Concat(hero.Name, " makes camp near ", St.CampNear, " until ", Cfg.S.CampBreakHour, ":00."));
			Ui.Quick(string.Concat(hero.Name, " calls a halt and makes camp near ", St.CampNear, " for the night."), hero);
			RoadScenes.I.OnCamp(hero);
		}
	}

	private void BreakCamp(MobileParty p, string how)
	{
		Hero hero = W.H(St.CampedId);
		if (p != null)
		{
			try
			{
				p.Ai.SetDoNotMakeNewDecisions(doNotMakeNewDecisions: false);
				p.Ai.RethinkAtNextHourlyTick = true;
			}
			catch
			{
			}
		}
		St.CampedId = string.Empty;
		St.CampUntil = -1.0;
		if (hero != null)
		{
			Cfg.Log(string.Concat(hero.Name, " ", how, "."));
			if (Follow.I.IsFollowing(hero))
			{
				Cfg.Say(string.Concat(hero.Name, " ", how, "."));
			}
		}
	}

	public override void Tick(float dt)
	{
		if (!_reapply)
		{
			return;
		}
		_reapply = false;
		MobileParty mobileParty = CampParty();
		if (mobileParty == null || !(St.CampUntil > W.Hours))
		{
			return;
		}
		try
		{
			mobileParty.Ai.SetDoNotMakeNewDecisions(doNotMakeNewDecisions: true);
			mobileParty.SetMoveModeHold();
		}
		catch
		{
		}
	}

	public override void Session(CampaignGameStarter st)
	{
		if (St.CampedId.Length > 0 && (St.CampUntil < W.Hours || CampParty() == null))
		{
			BreakCamp(CampParty(), "breaks camp");
		}
		AddDialogs(st);
		DeclareActions();
	}

	public void OnSquireJoined(Hero k)
	{
	}

	public void OnSquireLeft(Hero k)
	{
		if (IsCamped(k))
		{
			BreakCamp(CampParty(), "breaks camp");
		}
		Plan plan = PlanOf(k);
		if (plan != null && plan.Promised && plan.Kind != "knighting")
		{
			ClearPlan(k);
		}
	}

	private void AddDialogs(CampaignGameStarter st)
	{
		st.AddPlayerLine("wk2_suggest_tourney", "hero_main_options", "wk2_suggest_reply", "{=!}{WK2_TOURNEY_LINE}", delegate
		{
			Hero oneToOneConversationHero4 = Hero.OneToOneConversationHero;
			_suggested = null;
			if (!Follow.I.IsFollowing(oneToOneConversationHero4) || oneToOneConversationHero4.PartyBelongedTo == null)
			{
				return false;
			}
			_suggested = Near(oneToOneConversationHero4.PartyBelongedTo, W.HasTourney, Cfg.S.KnightTourneyMaxDistance).FirstOrDefault();
			if (_suggested == null || PlanDest(oneToOneConversationHero4) == _suggested)
			{
				return false;
			}
			MBTextManager.SetTextVariable("WK2_TOURNEY_LINE", string.Concat("Ser, there's a tourney at ", _suggested.Name, ". Shall we ride for it?"));
			return true;
		}, null, 110);
		st.AddDialogLine("wk2_suggest_yes", "wk2_suggest_reply", "close_window", "{=!}{WK2_SUGGEST_ANSWER}", delegate
		{
			Hero oneToOneConversationHero3 = Hero.OneToOneConversationHero;
			string text = WouldRefuse(oneToOneConversationHero3, "tourney");
			MBTextManager.SetTextVariable("WK2_SUGGEST_ANSWER", text ?? Agree(oneToOneConversationHero3, "tourney"));
			return text == null;
		}, delegate
		{
			Hero oneToOneConversationHero2 = Hero.OneToOneConversationHero;
			Ui.LeaveMapEncounter();
			SetPlan(oneToOneConversationHero2, "tourney", _suggested, 2.5f, "his squire asked to see the tourney at " + _suggested.Name, promised: true, 6.0, 24.0);
		});
		st.AddDialogLine("wk2_suggest_no", "wk2_suggest_reply", "close_window", "{=!}{WK2_SUGGEST_ANSWER}", () => true, delegate
		{
			Ui.LeaveMapEncounter();
		}, 90);
		st.AddPlayerLine("wk2_suggest_camp", "hero_main_options", "wk2_camp_reply", "{=!}It's getting dark, ser. Should we make camp?", delegate
		{
			Hero oneToOneConversationHero = Hero.OneToOneConversationHero;
			return Follow.I.IsFollowing(oneToOneConversationHero) && !IsCamped(oneToOneConversationHero) && W.HourOfDay >= 17f && oneToOneConversationHero.PartyBelongedTo != null && oneToOneConversationHero.PartyBelongedTo.CurrentSettlement == null;
		}, null, 109);
		st.AddDialogLine("wk2_camp_yes", "wk2_camp_reply", "close_window", "{=!}Aye. Here's as good as anywhere - see to the horses.", delegate
		{
			MobileParty partyBelongedTo = Hero.OneToOneConversationHero.PartyBelongedTo;
			return partyBelongedTo != null && !W.Threatened(partyBelongedTo) && !EnemyLordsNear(partyBelongedTo);
		}, delegate
		{
			Ui.LeaveMapEncounter();
			CampNow(Hero.OneToOneConversationHero);
		});
		st.AddDialogLine("wk2_camp_no", "wk2_camp_reply", "close_window", "{=!}Not here. There's danger about - we ride on.", () => true, delegate
		{
			Ui.LeaveMapEncounter();
		}, 90);
	}

	private string WouldRefuse(Hero k, string what)
	{
		MobileParty partyBelongedTo = k.PartyBelongedTo;
		if (partyBelongedTo == null)
		{
			return "I have no company to lead anywhere just now.";
		}
		if (EnemyLordsNear(partyBelongedTo))
		{
			return "Not with the enemy this close. My liege needs me here.";
		}
		if (HasPromise(k) && PlanOf(k).Kind == "knighting")
		{
			return "We ride for the sept first. I made you a promise.";
		}
		int num = Care(k);
		T t = Temper(k);
		if (what == "tourney" && (t & T.Jouster) == 0 && num < 50)
		{
			return "Tourneys are for peacocks. We have work.";
		}
		if (num < 30)
		{
			return "I lead this company, squire, not you.";
		}
		return null;
	}

	private static string Agree(Hero k, string what)
	{
		return ((Temper(k) & T.Jouster) == 0) ? "Very well. It'll do you good to see how it's done." : "Ha! I'd hoped you'd say that. We ride for the lists.";
	}

	public void CampNow(Hero k)
	{
		MobileParty mobileParty = k?.PartyBelongedTo;
		if (mobileParty != null && mobileParty.LeaderHero == k && mobileParty.CurrentSettlement == null)
		{
			if (St.CampedId.Length > 0)
			{
				BreakCamp(CampParty(), "breaks camp");
			}
			try
			{
				mobileParty.Ai.SetDoNotMakeNewDecisions(doNotMakeNewDecisions: true);
				mobileParty.SetMoveModeHold();
			}
			catch
			{
				return;
			}
			St.CampedId = k.StringId;
			St.CampNear = W.NearName(mobileParty);
			float hourOfDay = W.HourOfDay;
			St.CampUntil = W.Hours + ((!Night(hourOfDay)) ? 6.0 : ((double)((Cfg.S.CampBreakHour - hourOfDay + 24f) % 24f) + 0.5));
			Ui.Quick(string.Concat(k.Name, " calls a halt near ", St.CampNear, "."), k);
			RoadScenes.I.OnCamp(k);
		}
	}

	private void DeclareActions()
	{
		AiAction aiAction = new AiAction();
		aiAction.Name = "ride_with_squire_to";
		aiAction.Usage = "ride_with_squire_to:destination=<town or castle name>";
		aiAction.Description = "Your company (your squire riding with it) sets out for a town or castle. Use only when you truly agree or decide to travel there.";
		aiAction.Who = (string id) => Follow.I.IsFollowingSafe(id);
		aiAction.Run = delegate(string id, Func<string, string> get, string raw)
		{
			Hero hero2 = W.H(id);
			string name = (get("destination") ?? get("to") ?? raw ?? string.Empty).Trim();
			MobileParty p = hero2?.PartyBelongedTo;
			if (p != null && name.Length != 0)
			{
				Settlement settlement = (from x in Settlement.All
					where (x.IsTown || x.IsCastle) && name.IndexOf(x.Name.ToString(), StringComparison.OrdinalIgnoreCase) >= 0
					orderby W.Dist(p, x)
					select x).FirstOrDefault();
				if (settlement == null)
				{
					Cfg.Log("AI ride: no place matches '" + name + "'");
				}
				else if (W.IsEssos(settlement) != W.InEssos(p))
				{
					Cfg.Log(string.Concat("AI ride: ", settlement.Name, " is across the Narrow Sea - ignored."));
				}
				else
				{
					SetPlan(hero2, "ride", settlement, 2.2f, "as he told his squire", promised: true);
				}
			}
		};
		Aii.Declare(aiAction);
		aiAction = new AiAction();
		aiAction.Name = "make_camp";
		aiAction.Usage = "make_camp";
		aiAction.Description = "You call a halt and make camp where you are, for the night or for a rest.";
		aiAction.Who = (string id) => Follow.I.IsFollowingSafe(id);
		aiAction.Run = delegate(string id, Func<string, string> get, string raw)
		{
			Hero hero = W.H(id);
			MobileParty mobileParty = hero?.PartyBelongedTo;
			if (mobileParty != null && !W.Threatened(mobileParty))
			{
				CampNow(hero);
			}
		};
		Aii.Declare(aiAction);
	}

	public override IEnumerable<Hero> Subjects()
	{
		Hero i = Follow.I.Knight;
		if (i != null)
		{
			yield return i;
		}
		Hero j = Squire.I.Mentor;
		if (j != null && j != i)
		{
			yield return j;
		}
	}

	public override string Notes(Hero h)
	{
		if (h == null || (!Follow.I.IsFollowing(h) && !Squire.I.IsMentor(h)))
		{
			return null;
		}
		string text = Doing(h);
		return "Your nature, as others would describe you: " + TemperText(h).Replace(" his ", " your ") + "." + ((text == null) ? string.Empty : (" Right now you are " + text)) + ((!Follow.I.IsFollowing(h)) ? string.Empty : " If you agree or decide to set out somewhere, use ride_with_squire_to so your company truly goes; to halt for the night, use make_camp. Never promise to travel without the action.");
	}
}
