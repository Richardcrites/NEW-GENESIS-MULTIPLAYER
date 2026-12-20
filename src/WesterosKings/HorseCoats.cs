using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.ObjectSystem;

namespace WesterosKings;

// Horse coats. Each horse item carries its own list of coats it can be drawn with. The Horses
// mod rewrites those lists to make its coloured horses, and leaves every horse of a kind in one
// coat. Each list is saved as the game reads it from the item files - before any mod runs - and
// put back once the campaign is going, as a list of its own, so the Horses mod's own coloured
// horses keep the coats it gave them.
internal static class HorseCoats
{
	private static readonly ConditionalWeakTable<HorseComponent, List<HorseComponent.MaterialProperty>> Saved = new ConditionalWeakTable<HorseComponent, List<HorseComponent.MaterialProperty>>();

	private static readonly FieldInfo ListField = AccessTools.Field(typeof(HorseComponent), "_monsterMaterialNames");

	public static void Patch(Harmony h)
	{
		try
		{
			MethodInfo m = AccessTools.Method(typeof(HorseComponent), "Deserialize");
			if (m == null || ListField == null)
			{
				Cfg.Log("horse coats: can't find the coat list - left alone.");
				return;
			}
			h.Patch(m, null, new HarmonyMethod(typeof(HorseCoats), "ReadPost"));
		}
		catch (Exception ex)
		{
			Cfg.Log("horse coats patch: " + ex.Message);
		}
	}

	public static void ReadPost(HorseComponent __instance)
	{
		try
		{
			Saved.Remove(__instance);
			Saved.Add(__instance, Copy(__instance.HorseMaterialNames));
		}
		catch
		{
		}
	}

	private static List<HorseComponent.MaterialProperty> Copy(IEnumerable<HorseComponent.MaterialProperty> from)
	{
		List<HorseComponent.MaterialProperty> list = new List<HorseComponent.MaterialProperty>();
		if (from == null)
		{
			return list;
		}
		foreach (HorseComponent.MaterialProperty p in from)
		{
			HorseComponent.MaterialProperty c = new HorseComponent.MaterialProperty(p.Name);
			c.MeshMultiplier = (p.MeshMultiplier == null) ? new List<Tuple<uint, float>>() : new List<Tuple<uint, float>>(p.MeshMultiplier);
			list.Add(c);
		}
		return list;
	}

	private static bool Same(IReadOnlyList<HorseComponent.MaterialProperty> now, List<HorseComponent.MaterialProperty> was)
	{
		if (now == null || now.Count != was.Count)
		{
			return false;
		}
		for (int i = 0; i < was.Count; i++)
		{
			if (now[i].Name != was[i].Name || (now[i].MeshMultiplier?.Count ?? 0) != (was[i].MeshMultiplier?.Count ?? 0))
			{
				return false;
			}
		}
		return true;
	}

	// Put back every horse's own coats. Safe to run again: unchanged horses are skipped.
	public static void Restore(string when)
	{
		if (!Cfg.S.RestoreHorseCoats || ListField == null)
		{
			return;
		}
		try
		{
			var items = MBObjectManager.Instance?.GetObjectTypeList<ItemObject>();
			if (items == null)
			{
				return;
			}
			int n = 0;
			int seen = 0;
			foreach (ItemObject it in items)
			{
				HorseComponent hc = it?.HorseComponent;
				if (hc == null || !Saved.TryGetValue(hc, out List<HorseComponent.MaterialProperty> was) || was.Count == 0)
				{
					continue;
				}
				seen++;
				if (Same(hc.HorseMaterialNames, was))
				{
					continue;
				}
				MBList<HorseComponent.MaterialProperty> fresh = new MBList<HorseComponent.MaterialProperty>();
				foreach (HorseComponent.MaterialProperty p in Copy(was))
				{
					fresh.Add(p);
				}
				ListField.SetValue(hc, fresh);
				n++;
			}
			if (n > 0 || when == "session")
			{
				Cfg.Log("horse coats (" + when + "): " + seen + " horses read from the game's files, " + n + " given their own coats back.");
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("horse coats: " + ex.Message);
		}
	}
}
