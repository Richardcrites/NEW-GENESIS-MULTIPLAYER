using System;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.Localization;

namespace Coin;

public static class Patches
{
	public static void Install(Harmony h)
	{
		int n = 0;
		foreach (string name in new string[2] { "ToString", "ToStringWithoutClear" })
		{
			MethodInfo m = typeof(TextObject).GetMethod(name, BindingFlags.Instance | BindingFlags.Public, null, Type.EmptyTypes, null);
			if (m == null || m.DeclaringType != typeof(TextObject))
			{
				continue;
			}
			try
			{
				h.Patch(m, null, new HarmonyMethod(typeof(Patches), "Post"));
				n++;
			}
			catch (Exception ex)
			{
				Cfg.Log("patch " + name + ": " + ex.Message);
			}
		}
		Cfg.Log("text patches: " + n);
	}

	public static void Post(ref string __result)
	{
		__result = Money.Convert(__result);
	}
}
