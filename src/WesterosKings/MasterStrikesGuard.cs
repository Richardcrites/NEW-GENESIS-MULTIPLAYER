using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.MountAndBlade;

namespace WesterosKings;

internal static class MasterStrikesGuard
{
	private static FieldInfo _pairs;

	private static int _dropped;

	public static void Patch(Harmony h)
	{
		Type type = AccessTools.TypeByName("MasterStrikes.MasterStrikesBehavior");
		if (!(type == null))
		{
			MethodInfo methodInfo = AccessTools.Method(type, "WorkingWithMS");
			_pairs = AccessTools.Field(type, "_masterstrikeAgents");
			if (methodInfo == null || _pairs == null)
			{
				Cfg.Log("MasterStrikes guard: different version - not applied.");
				return;
			}
			h.Patch(methodInfo, new HarmonyMethod(typeof(MasterStrikesGuard).GetMethod("Pre", BindingFlags.Static | BindingFlags.NonPublic))
			{
				priority = 800
			});
			Cfg.Log("MasterStrikes guard: on.");
		}
	}

	private static void Pre(object __instance)
	{
		try
		{
			if (!(_pairs.GetValue(__instance) is Dictionary<Agent, Agent> { Count: not 0 } dictionary))
			{
				return;
			}
			Mission current = Mission.Current;
			if (current == null)
			{
				dictionary.Clear();
				return;
			}
			HashSet<Agent> hashSet = new HashSet<Agent>(current.Agents);
			foreach (Agent item in dictionary.Keys.ToList())
			{
				dictionary.TryGetValue(item, out var value);
				if (item == null || value == null || item.Mission != current || value.Mission != current || !hashSet.Contains(item) || !hashSet.Contains(value))
				{
					dictionary.Remove(item);
					if (_dropped++ < 5)
					{
						Cfg.Log("MasterStrikes guard: dropped a finishing move on a fighter no longer in the scene.");
					}
				}
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("MasterStrikes guard: " + ex.Message);
		}
	}
}
