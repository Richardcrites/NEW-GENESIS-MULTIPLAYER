using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace WesterosKings;

internal static class Mods
{
	public static bool Rot;

	public static bool BannerKings;

	public static bool AIInfluence;

	public static bool Drills;

	public static bool ArtemsHunts;

	public static bool MasterStrikes;

	public static bool Mcm;

	public static bool HedgeKnights;

	private static bool Has(string asm)
	{
		return AppDomain.CurrentDomain.GetAssemblies().Any(delegate(Assembly a)
		{
			try
			{
				return a.GetName().Name == asm;
			}
			catch
			{
				return false;
			}
		});
	}

	private static bool HasType(string t)
	{
		try
		{
			return AccessTools.TypeByName(t) != null;
		}
		catch
		{
			return false;
		}
	}

	public static void Detect()
	{
		Rot = HasType("ROT.CampaignBehaviors.ROTEnlistmentBehavior") || Has("ROT");
		BannerKings = Has("BannerKings");
		AIInfluence = Has("AIInfluence.Modding");
		Drills = PracticeDrills.Available;
		ArtemsHunts = Has("ArtemsHunts") || HasType("ArtemsHunts.SubModule");
		MasterStrikes = HasType("MasterStrikes.MasterStrikesBehavior");
		HedgeKnights = Has("HedgeKnights");
		Mcm = Has("MCMv5") || HasType("MCM.Abstractions.Base.Global.GlobalSettings`1");
		Cfg.Log("Mods: " + Summary());
	}

	public static string Summary()
	{
		List<string> list = new List<string>();
		if (Rot)
		{
			list.Add("Realm of Thrones (read only)");
		}
		if (BannerKings)
		{
			list.Add("Banner Kings");
		}
		if (AIInfluence)
		{
			list.Add("AI Influence (public API)");
		}
		if (Drills)
		{
			list.Add("Practice Drills (public calls)");
		}
		if (ArtemsHunts)
		{
			list.Add("Artem's Hunts");
		}
		if (MasterStrikes)
		{
			list.Add("MasterStrikes (guarded)");
		}
		if (Mcm)
		{
			list.Add("MCM");
		}
		if (HedgeKnights)
		{
			list.Add("Hedge Knights");
		}
		return (list.Count != 0) ? string.Join(", ", list) : "none";
	}
}
