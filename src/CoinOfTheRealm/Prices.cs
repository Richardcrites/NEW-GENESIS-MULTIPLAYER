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

// Book prices. The game's item values are left as they are - towns reckon their supply and
// demand in them - and the price is changed where every sale is priced (the trade price model),
// so the market behaves as before and only what changes hands is the books'.
//
// Gear: in The Hedge Knight a palfrey sells for 750 stags and a plain, complete suit of steel
// costs about 800; the game asks ten to a hundred times that for armour. Above a threshold the
// price is bent down: from * (value / from) ^ curve.
// Goods, food and drink: prices.txt, mostly book prices per unit (one game unit of food feeds
// twenty men for a day), which the town's supply and demand then move up or down.
public static class Prices
{
	private enum Kind
	{
		None,
		Armour,
		Weapon,
		Horse
	}

	private sealed class Cached
	{
		public int Version;
		public float F;
	}

	private static readonly ConditionalWeakTable<ItemObject, Cached> Cache = new ConditionalWeakTable<ItemObject, Cached>();

	private static int _version = 1;

	private static Harmony _h;

	private static readonly HashSet<MethodBase> Done = new HashSet<MethodBase>();

	public static void Patch(Harmony h)
	{
		_h = h;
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

	private static int Curve(Kind k, int v)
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

	private static float Coins(float stags)
	{
		return Cfg.S.CoinIsStar ? (stags * 7f) : stags;
	}

	// What this item's price is multiplied by.
	public static float Factor(ItemObject it)
	{
		if (it == null)
		{
			return 1f;
		}
		Cached c = Cache.GetOrCreateValue(it);
		if (c.Version == _version)
		{
			return c.F;
		}
		float f = 1f;
		try
		{
			int v = it.Value;
			Kind k = KindOf(it);
			bool on = (k == Kind.None) ? Cfg.S.BookGoods : Cfg.S.BookPrices;
			if (on && v > 0)
			{
				Rules.Rule? r = Rules.For(it, k != Kind.None);
				if (r.HasValue)
				{
					f = r.Value.Absolute ? (Coins(r.Value.V) / (float)v) : r.Value.V;
				}
				else if (k != Kind.None)
				{
					f = (float)Curve(k, v) / (float)v;
				}
			}
		}
		catch
		{
		}
		c.F = f;
		c.Version = _version;
		return f;
	}

	public static void PricePost(EquipmentElement itemRosterElement, ref int __result)
	{
		if (__result <= 0)
		{
			return;
		}
		float f = Factor(itemRosterElement.Item);
		if (Math.Abs(f - 1f) > 0.0001f)
		{
			__result = Math.Max(1, (int)Math.Round((double)__result * (double)f));
		}
	}

	// At the start of each session (and when a price setting changes): read prices.txt, make
	// sure the game's price model is patched, and log the prices for tuning.
	public static void ApplyAll(bool report)
	{
		try
		{
			Rules.Load();
			_version++;
			PatchModel();
			if (report)
			{
				Report();
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("prices: " + ex.Message);
		}
	}

	private static void PatchModel()
	{
		Type t = Campaign.Current?.Models?.TradeItemPriceFactorModel?.GetType();
		if (_h == null || t == null)
		{
			return;
		}
		MethodInfo m = AccessTools.Method(t, "GetPrice");
		if (m == null)
		{
			Cfg.Log("prices: " + t.FullName + " has no GetPrice - prices unchanged.");
		}
		else if (Done.Add(m))
		{
			try
			{
				_h.Patch(m, null, new HarmonyMethod(typeof(Prices), "PricePost"));
				Cfg.Log("prices: via " + m.DeclaringType.FullName);
			}
			catch (Exception ex)
			{
				Cfg.Log("prices: patch: " + ex.Message);
			}
		}
	}

	private static string Show(ItemObject it)
	{
		int v = it.Value;
		return it.Name?.ToString() + " " + v + " -> " + Math.Max(1, (int)Math.Round((double)v * (double)Factor(it)));
	}

	// For tuning: gear before and after, and every good with its category and the rule it got.
	private static void Report()
	{
		var all = MBObjectManager.Instance?.GetObjectTypeList<ItemObject>();
		if (all == null)
		{
			return;
		}
		Cfg.Log("prices (" + (Cfg.S.BookPrices ? "book gear" : "game gear") + ", " + (Cfg.S.BookGoods ? "book goods" : "game goods") + "; before the town's supply and demand):");
		foreach (Kind k in new Kind[3] { Kind.Armour, Kind.Weapon, Kind.Horse })
		{
			List<ItemObject> list = (from it in all
				where KindOf(it) == k
				orderby it.Value
				select it).ToList();
			if (list.Count != 0)
			{
				Cfg.Log("  " + k.ToString() + ": " + list.Count + " items. Cheapest " + Show(list[0]) + "; middle " + Show(list[list.Count / 2]) + "; dearest:");
				foreach (ItemObject it2 in list.Skip(Math.Max(0, list.Count - 5)))
				{
					Cfg.Log("    " + Show(it2));
				}
			}
		}
		foreach (ItemObject it3 in from it in all
			where KindOf(it) == Kind.None && it.Value > 0 && (it.IsTradeGood || it.IsFood || it.IsAnimal)
			orderby it.ItemCategory?.StringId, it.Value
			select it)
		{
			Rules.Rule? r = Rules.For(it3, gear: false);
			Cfg.Log("  goods [" + (it3.ItemCategory?.StringId ?? "-") + "] " + it3.StringId + ": " + Show(it3) + "  (" + (r.HasValue ? r.Value.From : "no rule") + ")");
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
