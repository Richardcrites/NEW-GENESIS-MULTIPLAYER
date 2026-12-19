using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.TournamentGames;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace BookTime;

public static class Occasions
{
	public static List<Occasion> All = new List<Occasion>();

	private static bool _patched;

	private const float RoadFactor = 1.2f;

	private const float MilesPerUnit = 3.22f;

	private static double Now => CampaignTime.Now.ToDays;

	public static bool Riding(string partyId)
	{
		return All.Any((Occasion o) => !o.Ended && o.Lords.Contains(partyId));
	}

	public static Settlement RidingTo(string partyId)
	{
		Occasion occasion = All.FirstOrDefault((Occasion x) => !x.Ended && x.Lords.Contains(partyId));
		return (occasion == null) ? null : Settlement.Find(occasion.SettlementId);
	}

	public static string Save()
	{
		return string.Join("\n", from o in All
			where !o.Ended || Now - o.End < 30.0
			select o.Line());
	}

	public static void Load(string s)
	{
		All = new List<Occasion>();
		if (string.IsNullOrEmpty(s))
		{
			return;
		}
		string[] array = s.Split('\n');
		foreach (string text in array)
		{
			Occasion occasion = Occasion.Parse(text.Trim());
			if (occasion != null)
			{
				All.Add(occasion);
			}
		}
	}

	public static void PatchModel(Harmony h)
	{
		if (_patched)
		{
			return;
		}
		_patched = true;
		try
		{
			Type type = Campaign.Current.Models.TournamentModel.GetType();
			Patch(h, type, "GetTournamentStartChance", 1, "StartChance");
			Patch(h, type, "GetTournamentEndChance", 1, "EndChance");
			Patch(h, type, "GetRenownReward", 2, "Renown");
		}
		catch (Exception ex)
		{
			Cfg.Log("Tourney patch: " + ex.Message);
		}
	}

	private static void Patch(Harmony h, Type t, string name, int n, string post)
	{
		MethodInfo methodInfo = t.GetMethods(BindingFlags.Instance | BindingFlags.Public).FirstOrDefault((MethodInfo x) => x.Name == name && x.GetParameters().Length == n);
		if (methodInfo == null)
		{
			Cfg.Log("Tourney: no " + name + " on " + t.Name);
			return;
		}
		if (methodInfo.DeclaringType != t)
		{
			methodInfo = methodInfo.DeclaringType.GetMethod(methodInfo.Name, BindingFlags.Instance | BindingFlags.Public, null, (from x in methodInfo.GetParameters()
				select x.ParameterType).ToArray(), null) ?? methodInfo;
		}
		MethodInfo original = methodInfo;
		HarmonyMethod postfix = new HarmonyMethod(typeof(Occasions).GetMethod(post, BindingFlags.Static | BindingFlags.Public));
		h.Patch(original, null, postfix);
		Cfg.Log("Tourney: " + methodInfo.DeclaringType.Name + "." + name);
	}

	public static void StartChance(ref float __result)
	{
		if (!Cfg.S.VanillaTournaments)
		{
			__result = 0f;
		}
	}

	public static void EndChance(object[] __args, ref float __result)
	{
		try
		{
			if (__args[0] is TournamentGame { Town: not null } tournamentGame && Ours(tournamentGame.Town.Settlement) != null)
			{
				__result = 0f;
			}
		}
		catch
		{
		}
	}

	public static void Renown(object[] __args, ref int __result)
	{
		try
		{
			Occasion occasion = ((!(__args[1] is Town town)) ? null : Ours(town.Settlement));
			if (occasion != null && occasion.Tier != "modest")
			{
				__result *= 2;
			}
		}
		catch
		{
		}
	}

	private static Occasion Ours(Settlement s)
	{
		return (s != null) ? All.FirstOrDefault((Occasion o) => o.Kind == "tourney" && o.Started && !o.Ended && o.SettlementId == s.StringId) : null;
	}

	public static void Register(CampaignBehaviorBase b)
	{
		CampaignEvents.DailyTickEvent.AddNonSerializedListener(b, Daily);
		CampaignEvents.BeforeHeroesMarried.AddNonSerializedListener(b, Married);
		CampaignEvents.HeroCreated.AddNonSerializedListener(b, Born);
		CampaignEvents.RulingClanChanged.AddNonSerializedListener(b, NewRuler);
		CampaignEvents.MakePeace.AddNonSerializedListener(b, Peace);
		CampaignEvents.OnSiegeAftermathAppliedEvent.AddNonSerializedListener(b, Won);
	}

	private static Hero Lead(Clan c)
	{
		return c?.Leader;
	}

	private static bool Great(Hero h)
	{
		return h != null && h.IsAlive && h.Clan != null && !h.Clan.IsMinorFaction && ((h.Clan.Kingdom != null && h.Clan.Kingdom.Leader == h) || (h.Clan.Leader == h && h.Clan.Tier >= 4));
	}

	private static bool King(Hero h)
	{
		return h != null && h.Clan != null && h.Clan.Kingdom != null && h.Clan.Kingdom.Leader == h;
	}

	private static Settlement Seat(Hero h)
	{
		if (h == null)
		{
			return null;
		}
		Settlement settlement = null;
		try
		{
			if (King(h))
			{
				settlement = (from x in h.Clan.Kingdom.Settlements
					where x.IsTown
					orderby x.Town.Prosperity descending
					select x).FirstOrDefault((Settlement x) => x.OwnerClan == h.Clan) ?? (from x in h.Clan.Kingdom.Settlements
					where x.IsTown
					orderby x.Town.Prosperity descending
					select x).FirstOrDefault();
			}
		}
		catch
		{
		}
		try
		{
			if (settlement == null)
			{
				settlement = h.HomeSettlement;
			}
		}
		catch
		{
		}
		try
		{
			if (settlement == null && h.Clan != null)
			{
				settlement = h.Clan.HomeSettlement;
			}
		}
		catch
		{
		}
		try
		{
			if (settlement == null || !settlement.IsFortification)
			{
				settlement = ((h.Clan == null) ? settlement : (h.Clan.Settlements.FirstOrDefault((Settlement x) => x.IsFortification) ?? settlement));
			}
		}
		catch
		{
		}
		return (settlement == null || !settlement.IsFortification) ? null : settlement;
	}

	private static Settlement TourneyTown(Settlement seat)
	{
		if (seat == null)
		{
			return null;
		}
		if (seat.IsTown)
		{
			return seat;
		}
		Vec2 pos = seat.GetPosition2D;
		IFaction mf = seat.MapFaction;
		return (from x in Settlement.All
			where x.IsTown && !x.IsUnderSiege && (mf == null || x.MapFaction == mf)
			orderby x.GetPosition2D.DistanceSquared(pos)
			select x).FirstOrDefault() ?? (from x in Settlement.All
			where x.IsTown
			orderby x.GetPosition2D.DistanceSquared(pos)
			select x).FirstOrDefault();
	}

	private static bool Busy(string kind, Settlement s, double start)
	{
		return All.Any((Occasion o) => !o.Ended && o.Kind == kind && (o.SettlementId == s.StringId || (kind == "tourney" && Math.Abs(o.Start - start) < 6.0 && All.Count((Occasion x) => !x.Ended && x.Kind == "tourney") >= 3)));
	}

	public static void Cry(string kind, Hero host, Settlement where, string reason, string tier, float leadDays)
	{
		try
		{
			if (where == null || host == null || (kind == "tourney" && (!Cfg.S.OccasionTourneys || (where = TourneyTown(where)) == null)) || (kind == "feast" && !Cfg.S.OccasionFeasts))
			{
				return;
			}
			double num = Math.Ceiling(Now + (double)leadDays);
			if (!Busy(kind, where, num))
			{
				Occasion occasion = new Occasion();
				occasion.Kind = kind;
				occasion.SettlementId = where.StringId;
				occasion.HostId = host.StringId;
				occasion.Reason = reason;
				occasion.Tier = tier;
				occasion.Start = num;
				occasion.End = num + (double)((!(kind == "tourney")) ? 1f : Cfg.S.TourneyDays);
				Occasion item = occasion;
				All.Add(item);
				string text = CampaignTime.Days((float)num).ToString();
				Cfg.Log(string.Concat("Cried: ", kind, " at ", where.Name, " by ", host.Name, " - ", reason, " - ", text, " (game day ", num.ToString("0"), ")."));
				if (Cfg.S.Announce && Near(where, host))
				{
					Cfg.Say(string.Concat((!(kind == "tourney")) ? "Ravens bring word of a feast" : "Heralds cry a tourney", " at ", where.Name, ", given by ", host.Name, " ", reason, ", on the ", text, ". ", Eta(where)));
				}
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("cry: " + ex.Message);
		}
	}

	public static bool Within(Settlement s, Hero host)
	{
		return Near(s, host);
	}

	private static bool Near(Settlement s, Hero host)
	{
		try
		{
			Hero mainHero = Hero.MainHero;
			if (mainHero == null)
			{
				return false;
			}
			if (mainHero.MapFaction != null && mainHero.MapFaction == s.MapFaction)
			{
				return true;
			}
			MobileParty mainParty = MobileParty.MainParty;
			return mainParty != null && mainParty.GetPosition2D.Distance(s.GetPosition2D) * 3.22f < 900f;
		}
		catch
		{
			return false;
		}
	}

	public static float RidingHours(bool you)
	{
		Settings s = Cfg.S;
		if (!s.NightCamps || !((!you) ? s.CampEveryLord : s.CampYourParty))
		{
			return 24f;
		}
		int campFromHour = s.CampFromHour;
		int campBreakHour = s.CampBreakHour;
		float num = ((campFromHour != campBreakHour) ? ((float)((campFromHour <= campBreakHour) ? (campBreakHour - campFromHour) : (24 - campFromHour + campBreakHour))) : 0f);
		return Math.Max(6f, 24f - num);
	}

	public static float RideDays(Vec2 from, Settlement s, float speed, bool you)
	{
		return from.Distance(s.GetPosition2D) * 1.2f / Math.Max(0.5f, speed) / RidingHours(you);
	}

	private static float BookDaysTo(Settlement s, Vec2 from, float speed)
	{
		return RideDays(from, s, speed, you: true) * BookCalendar.BookDaysPerGameDay;
	}

	public static string Ride(float days)
	{
		int num = (int)Math.Round(days);
		if (num < 2)
		{
			return "a day's ride";
		}
		if (num >= 13 && num <= 15)
		{
			return "a fortnight's ride";
		}
		if (num >= 26 && num <= 34)
		{
			return "a month's ride";
		}
		return num + " days' ride";
	}

	private static string Eta(Settlement s)
	{
		try
		{
			MobileParty mainParty = MobileParty.MainParty;
			return "It's about " + Ride(BookDaysTo(s, mainParty.GetPosition2D, mainParty.SpeedExplained.ResultNumber)) + " for you, camping at night.";
		}
		catch
		{
			return string.Empty;
		}
	}

	private static void Married(Hero a, Hero b, bool notify)
	{
		if (!Great(a) && !Great(b))
		{
			int? num = a?.Clan?.Tier;
			if (!num.HasValue || num.GetValueOrDefault() < 3)
			{
				int? num2 = b?.Clan?.Tier;
				if (!num2.HasValue || num2.GetValueOrDefault() < 3)
				{
					return;
				}
			}
		}
		Hero hero = Lead(((a == null || a.IsFemale) ? b : a)?.Clan) ?? Lead(a?.Clan);
		Settlement where = Seat(hero);
		string reason = string.Concat("for the wedding of ", a.Name, " and ", b.Name);
		Cry("feast", hero, where, reason, (!King(hero)) ? "grand" : "royal", Cfg.S.FeastLeadDays);
		if (Great(a) || Great(b) || MBRandom.RandomFloat < 0.4f)
		{
			Cry("tourney", hero, where, reason, (!King(hero)) ? "grand" : "royal", Cfg.S.TourneyLeadDays);
		}
	}

	private static void Born(Hero h, bool natural)
	{
		if (!natural || h == null)
		{
			return;
		}
		Hero hero = new Hero[2] { h.Father, h.Mother }.FirstOrDefault(Great);
		if (hero != null)
		{
			Settlement where = Seat(hero);
			string reason = "for the birth of " + ((!h.IsFemale) ? "a son" : "a daughter") + ", " + h.Name;
			Cry("feast", hero, where, reason, "modest", Cfg.S.FeastLeadDays + 2f);
			if ((King(hero) && !h.IsFemale) || (King(hero) && MBRandom.RandomFloat < 0.5f))
			{
				Cry("tourney", hero, where, "in honour of the " + ((!h.IsFemale) ? "prince" : "princess") + " " + h.Name, "royal", Cfg.S.TourneyLeadDays + 4f);
			}
		}
	}

	private static void NewRuler(Kingdom k, Clan c)
	{
		Hero hero = k?.Leader;
		if (hero != null)
		{
			Settlement where = Seat(hero);
			string reason = "to mark the crowning of " + hero.Name;
			Cry("feast", hero, where, reason, "royal", Cfg.S.FeastLeadDays + 4f);
			Cry("tourney", hero, where, reason, "royal", Cfg.S.TourneyLeadDays + 4f);
		}
	}

	private static void Peace(IFaction a, IFaction b, MakePeaceAction.MakePeaceDetail d)
	{
		IFaction[] array = new IFaction[2] { a, b };
		foreach (IFaction faction in array)
		{
			if (faction is Kingdom { Leader: not null } kingdom && !(MBRandom.RandomFloat > 0.5f))
			{
				Settlement where = Seat(kingdom.Leader);
				string reason = "to celebrate the peace with " + ((faction != a) ? a : b).Name;
				Cry("feast", kingdom.Leader, where, reason, "grand", Cfg.S.FeastLeadDays);
				if (MBRandom.RandomFloat < 0.5f)
				{
					Cry("tourney", kingdom.Leader, where, reason, "grand", Cfg.S.TourneyLeadDays);
				}
			}
		}
	}

	private static void Won(MobileParty party, Settlement s, SiegeAftermathAction.SiegeAftermath after, Clan previous, Dictionary<MobileParty, float> shares)
	{
		Hero hero = party?.LeaderHero;
		if (Great(hero) && s != null && s.IsTown && !(MBRandom.RandomFloat > 0.5f))
		{
			Cry("feast", hero, s, "to celebrate the taking of " + s.Name, "grand", 1f);
		}
	}

	private static void Daily()
	{
		try
		{
			Cfg.Log("Day " + CampaignTime.Now.ToDays.ToString("0") + " (" + CampaignTime.Now.ToString() + "): cried " + All.Count((Occasion o) => !o.Ended) + ", lords riding to them " + All.Where((Occasion o) => !o.Ended).Sum((Occasion o) => o.Lords.Count) + ", camped last night " + NightCamp.Count + ".");
			if (Cfg.S.OccasionTourneys && Cfg.S.TourneysPerYear > 0f && MBRandom.RandomFloat < Cfg.S.TourneysPerYear / Math.Max(1f, BookCalendar.GameDaysPerYear) && All.Count((Occasion o) => !o.Ended && o.Kind == "tourney") < 2)
			{
				Settlement settlement = (from x in Settlement.All
					where x.IsTown && !x.IsUnderSiege && x.OwnerClan != null && x.OwnerClan.Leader != null && !x.OwnerClan.IsMinorFaction
					orderby MBRandom.RandomFloat
					select x).FirstOrDefault();
				if (settlement != null)
				{
					string[] array = new string[6] { "to show the realm its knights", "for the joy of it, the lists newly built", "in honour of his lady wife", "for his name day", "to raise his house in the realm's eyes", "at the end of the harvest" };
					Cry("tourney", settlement.OwnerClan.Leader, settlement, array[MBRandom.RandomInt(array.Length)], "modest", Cfg.S.TourneyLeadDays);
				}
			}
			foreach (Occasion o2 in All.Where((Occasion x) => !x.Ended).ToList())
			{
				Settlement settlement2 = Settlement.Find(o2.SettlementId);
				Hero hero = Hero.FindFirst((Hero x) => x.StringId == o2.HostId);
				if (settlement2 == null)
				{
					o2.Ended = true;
					continue;
				}
				if (settlement2.IsUnderSiege || hero == null || !hero.IsAlive)
				{
					Cancel(o2, settlement2, (hero != null && hero.IsAlive) ? "for the war at its gates" : "with its host dead");
					continue;
				}
				if (o2.Kind == "tourney" && !o2.Started)
				{
					Send(o2, settlement2);
				}
				if (o2.Kind == "feast" && !o2.Started)
				{
					SendHost(o2, settlement2, hero);
				}
				if (!o2.Started && Now >= o2.Start)
				{
					Begin(o2, settlement2, hero);
				}
				if (o2.Started && Now >= o2.End)
				{
					Finish(o2, settlement2);
				}
				Keep(o2);
			}
			Convivium.Daily();
		}
		catch (Exception ex)
		{
			Cfg.Log("occasions daily: " + ex);
		}
	}

	private static void Send(Occasion o, Settlement s)
	{
		if (o.Lords.Count >= Cfg.S.LordsToTourney)
		{
			return;
		}
		double num = o.Start - Now;
		if (num > 10.0)
		{
			return;
		}
		Hero hero = Hero.FindFirst((Hero x) => x.StringId == o.HostId);
		IFaction hf = ((hero == null) ? s.MapFaction : hero.MapFaction);
		MobileParty yours = NightCamp.HostParty();
		foreach (MobileParty item in (from x in MobileParty.AllLordParties
			where x != null && x.IsActive && x != MobileParty.MainParty && x.LeaderHero != null && x.Army == null && x.MapEvent == null && x.BesiegedSettlement == null && x.SiegeEvent == null && !o.Lords.Contains(x.StringId) && (!x.Ai.DoNotMakeNewDecisions || NightCamp.IsCamped(x.StringId)) && x != yours && (hf == null || x.MapFaction == hf || !x.MapFaction.IsAtWarWith(hf))
			orderby x.GetPosition2D.DistanceSquared(s.GetPosition2D)
			select x).Take(Cfg.S.LordsToTourney * 4))
		{
			if (o.Lords.Count >= Cfg.S.LordsToTourney)
			{
				break;
			}
			try
			{
				if (!item.IsCurrentlyAtSea)
				{
					float num2 = RideDays(item.GetPosition2D, s, item.SpeedExplained.ResultNumber, you: false);
					if (!((double)num2 > num + 0.5) && (!((double)num2 < num - 2.0) || !(num > 2.0)))
					{
						item.SetMoveGoToSettlement(s, MobileParty.NavigationType.Default, isTargetingThePort: false);
						item.Ai.SetDoNotMakeNewDecisions(doNotMakeNewDecisions: true);
						o.Lords.Add(item.StringId);
						Cfg.Log(string.Concat("Tourney: ", item.LeaderHero.Name, " rides for ", s.Name, " (", num2.ToString("0.0"), " days)."));
					}
				}
			}
			catch
			{
			}
		}
	}

	private static void SendHost(Occasion o, Settlement s, Hero host)
	{
		try
		{
			if (!Cfg.S.HostToFeasts || host == null)
			{
				return;
			}
			MobileParty p = NightCamp.HostParty();
			if (p == null || !p.IsActive || p == MobileParty.MainParty || p.LeaderHero == null || o.Lords.Contains(p.StringId) || Riding(p.StringId))
			{
				return;
			}
			if (p.LeaderHero == host && p.CurrentSettlement == s)
			{
				return;
			}
			if (p.Army != null || p.MapEvent != null || p.SiegeEvent != null || p.BesiegedSettlement != null || p.IsCurrentlyAtSea)
			{
				return;
			}
			IFaction hf = host.MapFaction;
			if (hf != null && p.MapFaction != null && p.MapFaction != hf && p.MapFaction.IsAtWarWith(hf))
			{
				return;
			}
			if (!Near(s, host))
			{
				return;
			}
			double left = o.Start - Now;
			float days = (p.CurrentSettlement == s) ? 0f : RideDays(p.GetPosition2D, s, p.SpeedExplained.ResultNumber, you: false);
			if ((double)days < left - 1.0)
			{
				return;
			}
			if ((double)days > left + 1.0)
			{
				Cfg.Log(string.Concat("Feast at ", s.Name, ": ", p.LeaderHero.Name, " is too far to make it (", days.ToString("0.0"), " days, ", left.ToString("0.0"), " left)."));
				return;
			}
			if (p.CurrentSettlement != s)
			{
				p.SetMoveGoToSettlement(s, MobileParty.NavigationType.Default, isTargetingThePort: false);
			}
			p.Ai.SetDoNotMakeNewDecisions(doNotMakeNewDecisions: true);
			o.Lords.Add(p.StringId);
			Cfg.Log(string.Concat("Feast: ", p.LeaderHero.Name, " (the lord you ride with) sets out for ", s.Name, " (", days.ToString("0.0"), " days, ", left.ToString("0.0"), " left)."));
			if (Cfg.S.Announce)
			{
				Cfg.Say(string.Concat(p.LeaderHero.Name, " sets out for ", host.Name, "'s feast at ", s.Name, ", and you ride with him."));
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("feast host: " + ex.Message);
		}
	}

	private static void Keep(Occasion o)
	{
		foreach (string id in o.Lords.ToList())
		{
			MobileParty mobileParty = MobileParty.All.FirstOrDefault((MobileParty x) => x.StringId == id);
			if (mobileParty == null || !mobileParty.IsActive)
			{
				o.Lords.Remove(id);
			}
			else if (mobileParty.Army != null || mobileParty.MapEvent != null || mobileParty.SiegeEvent != null)
			{
				Release(mobileParty);
				o.Lords.Remove(id);
			}
		}
	}

	private static void Release(MobileParty p)
	{
		try
		{
			p.Ai.SetDoNotMakeNewDecisions(doNotMakeNewDecisions: false);
		}
		catch
		{
		}
	}

	private static void ReleaseAll(Occasion o)
	{
		foreach (string id in o.Lords)
		{
			MobileParty mobileParty = MobileParty.All.FirstOrDefault((MobileParty x) => x.StringId == id);
			if (mobileParty != null)
			{
				Release(mobileParty);
			}
		}
		o.Lords.Clear();
	}

	private static void Begin(Occasion o, Settlement s, Hero host)
	{
		o.Started = true;
		if (o.Kind == "tourney")
		{
			try
			{
				Town town = s.Town;
				ITournamentManager tournamentManager = Campaign.Current.TournamentManager;
				if (town != null && tournamentManager.GetTournamentGame(town) == null)
				{
					tournamentManager.AddTournament(Campaign.Current.Models.TournamentModel.CreateTournament(town));
				}
				Cfg.Log(string.Concat("Tourney opens at ", s.Name, " (", o.Reason, ")."));
				if (Cfg.S.Announce && Near(s, host))
				{
					Cfg.Say(string.Concat("The lists are open at ", s.Name, ": ", host.Name, "'s tourney ", o.Reason, ". ", Eta(s)));
				}
				return;
			}
			catch (Exception ex)
			{
				Cfg.Log("tourney begin: " + ex.Message);
				return;
			}
		}
		try
		{
			if (CommandLineFunctionality.HasFunctionForCommand("convivium.start_feast"))
			{
				bool found;
				string text = CommandLineFunctionality.CallFunction("convivium.start_feast", new List<string> { s.StringId, o.Tier }, out found);
				Cfg.Log(string.Concat("Feast at ", s.Name, " (", o.Reason, ", ", o.Tier, "): Convivium says: ", text));
				HandOver(o, s);
			}
			else
			{
				Cfg.Log(string.Concat("Feast at ", s.Name, " (", o.Reason, ") - no Convivium: told only."));
			}
			if (Cfg.S.Announce && Near(s, host))
			{
				Cfg.Say(string.Concat(host.Name, " feasts at ", s.Name, " ", o.Reason, "."));
			}
		}
		catch (Exception ex2)
		{
			Cfg.Log("feast begin: " + ex2.Message);
		}
	}

	private static void HandOver(Occasion o, Settlement s)
	{
		try
		{
			if (!Convivium.Present)
			{
				return;
			}
			int num = 0;
			foreach (string id in o.Lords.ToList())
			{
				MobileParty mobileParty = MobileParty.All.FirstOrDefault((MobileParty x) => x.StringId == id);
				if (mobileParty != null && mobileParty.LeaderHero != null && Convivium.AddGuest(s, mobileParty.LeaderHero))
				{
					num++;
				}
			}
			ReleaseAll(o);
			o.Ended = true;
			Cfg.Log(string.Concat("Feast at ", s.Name, ": handed to Convivium (", num, " lord(s) of ours on its guest list)."));
		}
		catch (Exception ex)
		{
			Cfg.Log("feast hand-over: " + ex.Message);
		}
	}

	private static void Finish(Occasion o, Settlement s)
	{
		o.Ended = true;
		ReleaseAll(o);
		if (o.Kind != "tourney")
		{
			Cfg.Log(string.Concat("Feast at ", s.Name, " is over; its guests ride on."));
			return;
		}
		try
		{
			Town town = s.Town;
			ITournamentManager tournamentManager = Campaign.Current.TournamentManager;
			TournamentGame tournamentGame = ((town == null) ? null : tournamentManager.GetTournamentGame(town));
			if (tournamentGame != null)
			{
				tournamentManager.ResolveTournament(tournamentGame, town);
			}
			Cfg.Log(string.Concat("Tourney at ", s.Name, " ends."));
		}
		catch (Exception ex)
		{
			Cfg.Log("tourney end: " + ex.Message);
		}
	}

	private static void Cancel(Occasion o, Settlement s, string why)
	{
		o.Ended = true;
		ReleaseAll(o);
		Cfg.Log(string.Concat("Called off: ", o.Kind, " at ", s.Name, " ", why, "."));
		if (Cfg.S.Announce && o.Kind == "tourney")
		{
			Cfg.Say(string.Concat("The tourney at ", s.Name, " is called off ", why, "."));
		}
	}
}
