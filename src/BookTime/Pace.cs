using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Localization;

namespace BookTime;

public static class Pace
{
	private class Commit
	{
		public AiBehavior B;

		public string T;

		public double Since;

		public float From;
	}

	private static bool _patched;

	private static readonly Queue<KeyValuePair<int, int>> _samples = new Queue<KeyValuePair<int, int>>();

	private static float _road = 1f;

	private static readonly TextObject CampText = new TextObject("{=!}Nights in camp (Book Time)");

	private static readonly Dictionary<string, Commit> _commit = new Dictionary<string, Commit>();

	private static readonly AiBehavior[] Kept = new AiBehavior[5]
	{
		AiBehavior.GoToSettlement,
		AiBehavior.BesiegeSettlement,
		AiBehavior.DefendSettlement,
		AiBehavior.RaidSettlement,
		AiBehavior.PatrolAroundPoint
	};

	public static int Held;

	private static Settings S => Cfg.S;

	public static float RoadShare => _road;

	private static float Road => (!S.PaceMatchCamps) ? 1f : _road;

	public static void Hourly()
	{
		try
		{
			int num = 0;
			int num2 = 0;
			foreach (MobileParty allLordParty in MobileParty.AllLordParties)
			{
				if (allLordParty != null && allLordParty.IsActive && allLordParty.LeaderHero != null && allLordParty.CurrentSettlement == null && allLordParty.MapEvent == null && allLordParty.SiegeEvent == null && (allLordParty.Army == null || allLordParty.Army.LeaderParty == allLordParty))
				{
					num2++;
					if (NightCamp.IsCamped(allLordParty.StringId))
					{
						num++;
					}
				}
			}
			_samples.Enqueue(new KeyValuePair<int, int>(num, num2));
			while (_samples.Count > 72)
			{
				_samples.Dequeue();
			}
			int num3 = _samples.Sum((KeyValuePair<int, int> x) => x.Key);
			int num4 = _samples.Sum((KeyValuePair<int, int> x) => x.Value);
			float val = ((num4 <= 0) ? 1f : (1f - (float)num3 / (float)num4));
			_road = Math.Max(0.5f, Math.Min(1f, val));
			if (CampaignTime.Now.CurrentHourInDay < 1f)
			{
				Cfg.Log("Pace: the hosts are on the road " + (int)(_road * 100f) + "% of the day; sieges build at x" + SiegeRate().ToString("0.00") + ", armies wait x" + GatherMult().ToString("0.00") + ", cohesion lost x" + CohesionMult().ToString("0.00") + ".");
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("pace: " + ex.Message);
		}
	}

	public static float SiegeRate()
	{
		return (!S.PaceSieges) ? 1f : (Road / Math.Max(0.5f, S.SiegeLength));
	}

	public static float GatherMult()
	{
		return (!S.PaceArmies) ? 1f : Math.Max(1f, S.ArmyGatherWait / Road);
	}

	public static float CohesionMult()
	{
		return (!S.PaceArmies) ? 1f : Math.Min(1f, Road * S.ArmyCohesionLoss);
	}

	public static void PatchModels(Harmony h)
	{
		if (!_patched && Campaign.Current != null)
		{
			_patched = true;
			GameModels models = Campaign.Current.Models;
			Patch(h, models.SiegeEventModel, "GetConstructionProgressPerHour", 3, "BuildPost");
			Patch(h, models.ArmyManagementCalculationModel, "get_MaximumWaitTime", 0, "WaitPost");
			Patch(h, models.ArmyManagementCalculationModel, "CalculateDailyCohesionChange", 2, "CohesionPost");
			Patch(h, models.TargetScoreCalculatingModel, "GetTargetScoreForFaction", 4, "TargetPost");
		}
	}

	private static void Patch(Harmony h, object model, string name, int n, string post)
	{
		try
		{
			if (model == null)
			{
				Cfg.Log("Pace: no model for " + name);
				return;
			}
			Type type = model.GetType();
			MethodInfo methodInfo = type.GetMethods(BindingFlags.Instance | BindingFlags.Public).FirstOrDefault((MethodInfo x) => x.Name == name && x.GetParameters().Length == n);
			if (methodInfo == null)
			{
				Cfg.Log("Pace: no " + name + " on " + type.Name);
				return;
			}
			if (methodInfo.DeclaringType != type)
			{
				methodInfo = methodInfo.DeclaringType.GetMethod(methodInfo.Name, BindingFlags.Instance | BindingFlags.Public, null, (from x in methodInfo.GetParameters()
					select x.ParameterType).ToArray(), null) ?? methodInfo;
			}
			if (methodInfo.IsAbstract)
			{
				Cfg.Log("Pace: " + name + " is abstract on " + methodInfo.DeclaringType.Name);
				return;
			}
			MethodInfo original = methodInfo;
			HarmonyMethod postfix = new HarmonyMethod(typeof(Pace).GetMethod(post, BindingFlags.Static | BindingFlags.Public));
			h.Patch(original, null, postfix);
			Cfg.Log("Pace: " + methodInfo.DeclaringType.Name + "." + name);
		}
		catch (Exception ex)
		{
			Cfg.Log("Pace patch " + name + ": " + ex.Message);
		}
	}

	public static void BuildPost(ref float __result)
	{
		try
		{
			if (__result > 0f)
			{
				__result *= SiegeRate();
			}
		}
		catch
		{
		}
	}

	public static void WaitPost(ref float __result)
	{
		try
		{
			__result *= GatherMult();
		}
		catch
		{
		}
	}

	public static void CohesionPost(ref ExplainedNumber __result)
	{
		try
		{
			float resultNumber = __result.ResultNumber;
			if (resultNumber < 0f)
			{
				float num = CohesionMult();
				if (num < 1f)
				{
					__result.Add((0f - resultNumber) * (1f - num), CampText);
				}
			}
		}
		catch
		{
		}
	}

	public static void TargetPost(object[] __args, ref float __result)
	{
		try
		{
			Settlement settlement = ((__args == null || __args.Length <= 2) ? null : (__args[0] as Settlement));
			MobileParty mobileParty = ((__args == null || __args.Length <= 2) ? null : (__args[2] as MobileParty));
			if (S.DistanceCare <= 0f || __result <= 0f || settlement == null || mobileParty == null)
			{
				return;
			}
			float averageDistanceBetweenClosestTwoTownsWithNavigationType = Campaign.Current.GetAverageDistanceBetweenClosestTwoTownsWithNavigationType(MobileParty.NavigationType.Default);
			if (!(averageDistanceBetweenClosestTwoTownsWithNavigationType <= 0.1f))
			{
				float num = settlement.GetPosition2D.Distance(mobileParty.GetPosition2D) / averageDistanceBetweenClosestTwoTownsWithNavigationType;
				if (num > 2f)
				{
					__result /= 1f + S.DistanceCare * (num - 2f) * 0.5f / Road;
				}
			}
		}
		catch
		{
		}
	}

	public static void Think(MobileParty party, PartyThinkParams think)
	{
		if (!S.SteadyMarches || party == null || think == null || !party.IsLordParty || party == MobileParty.MainParty || party.LeaderHero == null || party.LeaderHero == Hero.MainHero || party.MapEvent != null || party.SiegeEvent != null || party.CurrentSettlement != null || (party.Army != null && party.Army.LeaderParty != party) || (party.Army != null && party.Army.LeaderParty == MobileParty.MainParty))
		{
			return;
		}
		AiBehavior defaultBehavior = party.DefaultBehavior;
		Settlement targetSettlement = party.TargetSettlement;
		if (targetSettlement == null || Array.IndexOf(Kept, defaultBehavior) < 0)
		{
			_commit.Remove(party.StringId);
			return;
		}
		float num = targetSettlement.GetPosition2D.Distance(party.GetPosition2D);
		if (!_commit.TryGetValue(party.StringId, out var value) || value.B != defaultBehavior || value.T != targetSettlement.StringId)
		{
			value = (_commit[party.StringId] = new Commit
			{
				B = defaultBehavior,
				T = targetSettlement.StringId,
				Since = CampaignTime.Now.ToHours,
				From = Math.Max(1f, num)
			});
		}
		else
		{
			if (CampaignTime.Now.ToHours - value.Since > Math.Max(48.0, (double)S.SteadyMaxDays * 24.0))
			{
				return;
			}
			AIBehaviorData aiBehaviorData = new AIBehaviorData(targetSettlement, defaultBehavior, party.DesiredAiNavigationType, willGatherArmy: false, isFromPort: false, isTargetingPort: false);
			if (!think.TryGetBehaviorScore(in aiBehaviorData, out var score) || score <= 0f)
			{
				return;
			}
			float num2 = 0f;
			foreach (var aIBehaviorScore in think.AIBehaviorScores)
			{
				if (!aIBehaviorScore.Item1.Equals(aiBehaviorData) && aIBehaviorScore.Item2 > num2)
				{
					num2 = aIBehaviorScore.Item2;
				}
			}
			if (!(num2 <= score))
			{
				float num3 = Math.Max(0f, Math.Min(1f, 1f - num / value.From));
				float num4 = 1f + S.SteadyCommit * (1f + num3);
				if (num2 < score * num4)
				{
					think.SetBehaviorScore(in aiBehaviorData, num2 * 1.02f);
					Held++;
				}
			}
		}
	}

	public static void Daily()
	{
		if (Held > 0)
		{
			Cfg.Log("Pace: " + Held + " times today a lord kept to the road he was on rather than turning about.");
		}
		Held = 0;
		if (_commit.Count > 3000)
		{
			_commit.Clear();
		}
	}
}
