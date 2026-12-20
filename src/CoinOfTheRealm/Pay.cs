using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.Localization;

namespace Coin;

// Book pay: troops' wages, the price of hiring and upgrading them, and a clan's income, each
// scaled by its own factor. The game's models are patched where they actually are (Realm of
// Thrones may replace them), and each change shows as its own line in the game's tooltips.
//
// Westeros is paid on the old scale its coins come from: a levy a few pennies a day, a
// man-at-arms a stag or two, a knight a handful. The game pays two to three times that. Wages
// and income are cut alike by default, so a lord keeps the same size of host while gear and
// goods - now priced as in the books - cost far less against his purse.
public static class Pay
{
	private static readonly TextObject Label = new TextObject("{=!}Coin of the Realm (book pay)");

	private static readonly HashSet<MethodBase> Done = new HashSet<MethodBase>();

	private static Harmony _h;

	public static void Init(Harmony h)
	{
		_h = h;
	}

	// At session start, once the game's models are known.
	public static void PatchModels()
	{
		if (_h == null || Campaign.Current?.Models == null)
		{
			return;
		}
		PartyWageModel wage = Campaign.Current.Models.PartyWageModel;
		ClanFinanceModel fin = Campaign.Current.Models.ClanFinanceModel;
		PartyTroopUpgradeModel up = Campaign.Current.Models.PartyTroopUpgradeModel;
		Post(wage?.GetType(), "GetTotalWage", "WagePost");
		Post(wage?.GetType(), "GetTroopRecruitmentCost", "RecruitPost");
		Post(up?.GetType(), "GetGoldCostForUpgrade", "UpgradePost");
		Type ft = fin?.GetType();
		MethodInfo inc = (ft == null) ? null : AccessTools.Method(ft, "CalculateClanIncomeInternal");
		if (inc == null)
		{
			Cfg.Log("pay: " + (ft?.FullName ?? "no finance model") + " has no CalculateClanIncomeInternal - income is not scaled.");
		}
		else if (Done.Add(inc))
		{
			try
			{
				_h.Patch(inc, new HarmonyMethod(typeof(Pay), "IncomePre"), new HarmonyMethod(typeof(Pay), "IncomePost"));
				Cfg.Log("pay: income via " + inc.DeclaringType.FullName);
			}
			catch (Exception ex)
			{
				Cfg.Log("pay: income patch: " + ex.Message);
			}
		}
	}

	private static void Post(Type t, string name, string post)
	{
		if (t == null)
		{
			return;
		}
		MethodInfo m = AccessTools.Method(t, name);
		if (m == null)
		{
			Cfg.Log("pay: " + t.FullName + " has no " + name);
			return;
		}
		if (!Done.Add(m))
		{
			return;
		}
		try
		{
			_h.Patch(m, null, new HarmonyMethod(typeof(Pay), post));
			Cfg.Log("pay: " + name + " via " + m.DeclaringType.FullName);
		}
		catch (Exception ex)
		{
			Cfg.Log("pay: " + name + ": " + ex.Message);
		}
	}

	private static float F(float f)
	{
		if (!Cfg.S.BookPay)
		{
			return 1f;
		}
		return Math.Max(0.05f, Math.Min(3f, f));
	}

	private static void Scale(ref ExplainedNumber n, float f)
	{
		f = F(f);
		if (Math.Abs(f - 1f) > 0.001f)
		{
			// Added to the base, so the game's own percentages (perks and the like) still apply
			// on top and the whole comes out at f times what it was.
			float k = 1f + n.SumOfFactors;
			if (k > 0.01f)
			{
				n.Add((f - 1f) * n.ResultNumber / k, Label);
			}
			else
			{
				n.AddFactor(f - 1f, Label);
			}
		}
	}

	public static void WagePost(ref ExplainedNumber __result)
	{
		Scale(ref __result, Cfg.S.WageFactor);
	}

	public static void RecruitPost(ref ExplainedNumber __result)
	{
		Scale(ref __result, Cfg.S.RecruitFactor);
	}

	public static void UpgradePost(ref ExplainedNumber __result)
	{
		Scale(ref __result, Cfg.S.UpgradeFactor);
	}

	public static void IncomePre(ref ExplainedNumber goldChange, out float __state)
	{
		__state = goldChange.ResultNumber;
	}

	// Only what was earned is cut; the money still leaves the towns and caravans in full.
	public static void IncomePost(ref ExplainedNumber goldChange, float __state)
	{
		float f = F(Cfg.S.IncomeFactor);
		float earned = goldChange.ResultNumber - __state;
		float k = 1f + goldChange.SumOfFactors;
		if (earned > 0f && k > 0.01f && Math.Abs(f - 1f) > 0.001f)
		{
			goldChange.Add((f - 1f) * earned / k, Label);
		}
	}
}
