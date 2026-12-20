using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.ObjectSystem;

namespace Coin;

// Book prices for gear. In the books a palfrey sold for 750 stags and a plain, complete suit of
// steel armour cost about 800 (Ashford, The Hedge Knight); the game's armour and weapons cost ten
// to a hundred times that. Above a threshold each value is bent down on a curve:
//   new = from * (old / from) ^ curve
// so cheap gear is unchanged and the dearest is compressed most. Trade goods, food and animals
// are left alone. The game's own values are kept, so a change in settings re-prices at once.
public static class Prices
{
	private enum Kind
	{
		None,
		Armour,
		Weapon,
		Horse
	}

	private static readonly ConditionalWeakTable<ItemObject, StrongBox<int>> Base = new ConditionalWeakTable<ItemObject, StrongBox<int>>();

	private static MethodInfo _set;

	private static bool _live;

	public static void Patch(Harmony h)
	{
		try
		{
			_set = typeof(ItemObject).GetProperty("Value")?.GetSetMethod(nonPublic: true);
			MethodInfo m = AccessTools.Method(typeof(ItemObject), "DetermineValue");
			if (m != null)
			{
				h.Patch(m, null, new HarmonyMethod(typeof(Prices), "DeterminePost"));
			}
			Cfg.Log("prices: " + ((_set != null) ? "ready" : "no Value setter - prices unchanged") + ((m == null) ? ", no DetermineValue" : ""));
		}
		catch (Exception ex)
		{
			Cfg.Log("prices patch: " + ex.Message);
		}
	}

	// A crafted or re-valued item: the game has just worked out its own value.
	public static void DeterminePost(ItemObject __instance)
	{
		if (!_live || _set == null)
		{
			return;
		}
		try
		{
			Base.Remove(__instance);
			Apply(__instance);
		}
		catch
		{
		}
	}

	private static Kind KindOf(ItemObject it)
	{
		switch (it.ItemType)
		{
		case ItemObject.ItemTypeEnum.HeadArmor:
		case ItemObject.ItemTypeEnum.BodyArmor:
		case ItemObject.ItemTypeEnum.LegArmor:
		case ItemObject.ItemTypeEnum.HandArmor:
		case ItemObject.ItemTypeEnum.ChestArmor:
		case ItemObject.ItemTypeEnum.Cape:
		case ItemObject.ItemTypeEnum.HorseHarness:
			return Kind.Armour;
		case ItemObject.ItemTypeEnum.Horse:
			return Kind.Horse;
		case ItemObject.ItemTypeEnum.OneHandedWeapon:
		case ItemObject.ItemTypeEnum.TwoHandedWeapon:
		case ItemObject.ItemTypeEnum.Polearm:
		case ItemObject.ItemTypeEnum.Arrows:
		case ItemObject.ItemTypeEnum.Bolts:
		case ItemObject.ItemTypeEnum.SlingStones:
		case ItemObject.ItemTypeEnum.Shield:
		case ItemObject.ItemTypeEnum.Bow:
		case ItemObject.ItemTypeEnum.Crossbow:
		case ItemObject.ItemTypeEnum.Sling:
		case ItemObject.ItemTypeEnum.Thrown:
		case ItemObject.ItemTypeEnum.Pistol:
		case ItemObject.ItemTypeEnum.Musket:
		case ItemObject.ItemTypeEnum.Bullets:
			return Kind.Weapon;
		default:
			return Kind.None;
		}
	}

	public static int Bend(int v, int from, float curve)
	{
		if (v <= from || from <= 0 || curve >= 1f)
		{
			return v;
		}
		double r = (double)from * Math.Pow((double)v / (double)from, curve);
		return Math.Max(1, (int)Math.Round(r));
	}

	private static int Target(Kind k, int v)
	{
		Settings s = Cfg.S;
		switch (k)
		{
		case Kind.Armour:
			return Bend(v, s.ArmourFrom, s.ArmourCurve);
		case Kind.Weapon:
			return Bend(v, s.WeaponFrom, s.WeaponCurve);
		case Kind.Horse:
			return Bend(v, s.HorseFrom, s.HorseCurve);
		default:
			return v;
		}
	}

	private static void Apply(ItemObject it)
	{
		Kind k = KindOf(it);
		int orig = Base.GetValue(it, (ItemObject x) => new StrongBox<int>(x.Value)).Value;
		int v = orig;
		bool on = (k == Kind.None) ? Cfg.S.BookGoods : Cfg.S.BookPrices;
		if (on)
		{
			float? f = Rules.Factor(it, k != Kind.None);
			v = f.HasValue ? Math.Max(1, (int)Math.Round((double)orig * (double)f.Value)) : Target(k, orig);
		}
		if (v != it.Value)
		{
			_set.Invoke(it, new object[1] { v });
		}
	}

	// Price every item; at the start of each session and when a price setting changes.
	public static void ApplyAll(bool report)
	{
		if (_set == null)
		{
			return;
		}
		try
		{
			var all = MBObjectManager.Instance?.GetObjectTypeList<ItemObject>();
			if (all == null)
			{
				return;
			}
			Rules.Load();
			int n = 0;
			foreach (ItemObject it in all)
			{
				try
				{
					Apply(it);
					n++;
				}
				catch
				{
				}
			}
			_live = true;
			Cfg.Log("prices: " + n + " items priced (" + (Cfg.S.BookPrices ? "book gear" : "game gear") + ", " + (Cfg.S.BookGoods ? "book goods" : "game goods") + ").");
			if (report)
			{
				Report(all);
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("prices: " + ex.Message);
		}
	}

	// For tuning: what each kind of gear cost before and after, and every goods category.
	private static void Report(IEnumerable<ItemObject> all)
	{
		List<string> bare = new List<string>();
		foreach (IGrouping<string, ItemObject> g in from it in all
			where KindOf(it) == Kind.None && it.ItemCategory != null
			group it by it.ItemCategory.StringId into g
			orderby g.Key
			select g)
		{
			ItemObject ex = g.First();
			int was = Base.TryGetValue(ex, out StrongBox<int> b) ? b.Value : ex.Value;
			Cfg.Log("  goods " + g.Key + ": " + g.Count() + " items, e.g. " + ex.Name?.ToString() + " " + was + " -> " + ex.Value + (Rules.HasCategory(g.Key) ? "" : "  (no rule)"));
			if (!Rules.HasCategory(g.Key))
			{
				bare.Add(g.Key);
			}
		}
		if (bare.Count > 0)
		{
			Cfg.Log("  goods categories with no rule in prices.txt: " + string.Join(", ", bare));
		}
		foreach (Kind k in new Kind[3] { Kind.Armour, Kind.Weapon, Kind.Horse })
		{
			List<(ItemObject it, int was)> list = (from it in all
				where KindOf(it) == k && Base.TryGetValue(it, out StrongBox<int> _)
				select (it, Base.GetValue(it, (ItemObject x) => new StrongBox<int>(x.Value)).Value) into p
				orderby p.Item2
				select p).ToList();
			if (list.Count == 0)
			{
				continue;
			}
			string Line((ItemObject it, int was) p)
			{
				return p.it.Name?.ToString() + " (" + p.it.ItemType.ToString() + ") " + p.was + " -> " + p.it.Value;
			}
			Cfg.Log("  " + k.ToString() + ": " + list.Count + " items. Cheapest " + Line(list[0]) + "; middle " + Line(list[list.Count / 2]) + "; dearest:");
			foreach ((ItemObject, int) p in list.Skip(Math.Max(0, list.Count - 5)))
			{
				Cfg.Log("    " + Line(p));
			}
		}
	}
}

public class PriceBehavior : CampaignBehaviorBase
{
	public override void RegisterEvents()
	{
		CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, delegate
		{
			Prices.ApplyAll(report: true);
			Pay.PatchModels();
		});
	}

	public override void SyncData(IDataStore dataStore)
	{
	}
}
