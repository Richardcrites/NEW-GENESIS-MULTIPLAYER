using HarmonyLib;
using TaleWorlds.CampaignSystem;

namespace BookTime;

[HarmonyPatch(typeof(CampaignTime), "ToString")]
public static class DatePatch
{
	public static void Postfix(ref CampaignTime __instance, ref string __result)
	{
		if (!Cfg.S.BookCalendar || Campaign.Current == null)
		{
			return;
		}
		try
		{
			__result = BookCalendar.Of(__instance);
		}
		catch
		{
		}
	}
}
