using System;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;

namespace WesterosKings;

internal static class KnightRoad
{
	public static bool IsCamped(Hero k)
	{
		return KnightMind.I.IsCamped(k);
	}

	public static int Care(Hero k)
	{
		return KnightMind.Care(k);
	}

	public static string Doing(Hero k)
	{
		return KnightMind.I.Doing(k);
	}

	public static bool KnightPublic(Hero h)
	{
		return Squire.IsKnight(h);
	}

	public static bool IsHedge(Hero h)
	{
		return Squire.IsHedgeKnight(h);
	}

	public static bool IsMentor(Hero h)
	{
		return Squire.I.IsMentor(h);
	}

	public static int DeedsShort()
	{
		return Math.Max(0, Cfg.S.DeedsToBeKnighted - Squire.I.St.Deeds);
	}

	public static string PlanText(Hero k)
	{
		Settlement settlement = KnightMind.I.PlanDest(k);
		return (settlement == null) ? null : string.Concat("You mean to ride for ", settlement.Name, ".");
	}

	public static Settlement SquireHouseSeat()
	{
		return Story.I.House?.Settlements.FirstOrDefault((Settlement s) => s.IsTown || s.IsCastle);
	}
}
