using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;

namespace WesterosKings;

internal static class Nearby
{
	private static double _at = -1.0;

	private static List<Hero> _cache = new List<Hero>();

	public static List<Hero> Heroes()
	{
		if (_at == W.Hours)
		{
			return _cache;
		}
		_at = W.Hours;
		HashSet<Hero> hashSet = new HashSet<Hero>();
		try
		{
			MobileParty me = MobileParty.MainParty;
			foreach (TroopRosterElement item in me.MemberRoster.GetTroopRoster())
			{
				if (item.Character != null && item.Character.HeroObject != null)
				{
					hashSet.Add(item.Character.HeroObject);
				}
			}
			Settlement settlement = me.CurrentSettlement ?? (from x in Settlement.All
				where x.IsTown || x.IsCastle || x.IsVillage
				orderby x.GetPosition2D.DistanceSquared(me.GetPosition2D)
				select x).FirstOrDefault((Settlement x) => x.GetPosition2D.Distance(me.GetPosition2D) < 6f);
			if (settlement != null)
			{
				foreach (Hero item2 in settlement.HeroesWithoutParty)
				{
					hashSet.Add(item2);
				}
				foreach (MobileParty party in settlement.Parties)
				{
					if (party.LeaderHero != null)
					{
						hashSet.Add(party.LeaderHero);
					}
				}
				if (settlement.Notables != null)
				{
					foreach (Hero notable in settlement.Notables)
					{
						hashSet.Add(notable);
					}
				}
			}
			foreach (MobileParty allLordParty in MobileParty.AllLordParties)
			{
				if (allLordParty.IsActive && allLordParty.LeaderHero != null && allLordParty.GetPosition2D.DistanceSquared(me.GetPosition2D) < 100f)
				{
					hashSet.Add(allLordParty.LeaderHero);
				}
			}
			if (Follow.I.Knight != null)
			{
				hashSet.Add(Follow.I.Knight);
			}
			if (Squire.I.Mentor != null)
			{
				hashSet.Add(Squire.I.Mentor);
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("nearby: " + ex.Message);
		}
		hashSet.Remove(Hero.MainHero);
		_cache = hashSet.Where((Hero h) => h?.IsAlive ?? false).Take(120).ToList();
		return _cache;
	}
}
