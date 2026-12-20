using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using MCM.Abstractions.Base.Global;
using MCM.Abstractions.FluentBuilder;
using MCM.Abstractions.FluentBuilder.Models;
using MCM.Common;

namespace Coin;

internal static class Mcm
{
	private class P
	{
		public string G;

		public string F;

		public string Name;

		public string Hint;

		public float Min;

		public float Max;
	}

	private static readonly P[] Spec = new P[]
	{
		B("1. Coin", "CoinIsStar", "A coin is a copper star", "Off: each of the game's coins is a silver stag (210 to the gold dragon). On: a copper star (7 to the stag, 1470 to the dragon) - everything feels seven times dearer."),
		N("1. Coin", "BreakdownFrom", "Count in dragons from", 1f, 10000f, "Sums of at least this many coins are told in dragons (and moons) and the rest in stags. 210 = from one dragon."),
		B("1. Coin", "ShowMoons", "Count silver moons too", "A moon is 7 stags; 30 make a dragon."),
		B("2. Looks", "UseIcons", "Coin pictures in text", "Off: the coins are named in words."),
		B("2. Looks", "SwapCoinIcon", "Replace the game's coin picture", "With the stag (or star). Takes effect when the game restarts."),
		B("2. Looks", "RenameDenars", "Say coin, not denars", "Where a text says denars with no sum before it."),
		B("3. Book prices", "BookPrices", "Book prices for gear", "Armour, weapons and horses cost what they do in the books: a plain suit of steel about 800 stags, a palfrey 750. Off: the game's own prices."),
		B("3. Book prices", "BookGoods", "Book prices for goods, food and drink", "From prices.txt in the mod folder: bread, fish and ale cheap; wine, spice, silk and fur dear; Arbor gold and saffron dearest."),
		B("4. Book pay", "BookPay", "Book pay and income", "Wages, hiring, upgrades and clan income on the books' scale: a levy a few pennies a day, a man-at-arms a stag or two, a knight a handful. Each shows as its own line in the game's tooltips."),
		N("4. Book pay", "WageFactor", "Troop wages (x game)", 0.05f, 2f, "0.4: a party the game pays 250 a day costs 100 stags. Garrisons too."),
		N("4. Book pay", "RecruitFactor", "Hiring troops (x game)", 0.05f, 2f, "What a recruit or sellsword costs to take on."),
		N("4. Book pay", "UpgradeFactor", "Upgrading troops (x game)", 0.05f, 2f, string.Empty),
		N("4. Book pay", "IncomeFactor", "Clan income (x game)", 0.05f, 2f, "Taxes, tariffs, workshops, caravans, mercenary pay and the kingdom's purse. Kept equal to wages, a lord keeps the same size of host; lower it and armies shrink."),
		N("3. Book prices", "ArmourFrom", "Armour: dearer than this is cheaper", 0f, 5000f, "Armour, helms, gloves, boots, cloaks and barding worth less than this keep their price."),
		N("3. Book prices", "ArmourCurve", "Armour: how hard (lower = cheaper)", 0.1f, 1f, "Above the line, price = line x (price / line) ^ this. 1 = the game's prices. 0.4: a 30,000 coat costs about 980, the dearest about 2,000."),
		N("3. Book prices", "WeaponFrom", "Weapons: dearer than this is cheaper", 0f, 5000f, "Weapons, shields and ammunition."),
		N("3. Book prices", "WeaponCurve", "Weapons: how hard (lower = cheaper)", 0.1f, 1f, "0.45: a 3,000 sword costs about 460."),
		N("3. Book prices", "HorseFrom", "Horses: dearer than this is cheaper", 0f, 10000f, "Riding horses are already near the books' price; only war horses come down."),
		N("3. Book prices", "HorseCurve", "Horses: how hard (lower = cheaper)", 0.1f, 1f, "0.7: a 4,000 war horse costs about 2,600.")
	};

	public static void Register()
	{
		if (!AppDomain.CurrentDomain.GetAssemblies().Any((Assembly a) => a.GetName().Name == "MCMv5"))
		{
			Cfg.Log("MCM not loaded - settings stay in coin.json.");
			return;
		}
		try
		{
			RegisterImpl();
		}
		catch (Exception ex)
		{
			Cfg.Log("MCM page: " + ex.Message);
		}
	}

	private static P B(string g, string f, string n, string h)
	{
		P p = new P();
		p.G = g;
		p.F = f;
		p.Name = n;
		p.Hint = h;
		return p;
	}

	private static P N(string g, string f, string n, float min, float max, string h)
	{
		P p = new P();
		p.G = g;
		p.F = f;
		p.Name = n;
		p.Hint = h;
		p.Min = min;
		p.Max = max;
		return p;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void RegisterImpl()
	{
		Type t = typeof(Settings);
		ISettingsBuilder settingsBuilder = BaseSettingsBuilder.Create("CoinOfTheRealm_v1", "Coin of the Realm");
		if (settingsBuilder == null)
		{
			Cfg.Log("MCM isn't ready - settings stay in coin.json.");
			return;
		}
		ISettingsBuilder settingsBuilder2 = settingsBuilder.SetFolderName("CoinOfTheRealm").SetFormat("json2");
		int order = 0;
		int added = 0;
		foreach (IGrouping<string, P> item in from p in Spec
			group p by p.G)
		{
			List<P> items = item.ToList();
			settingsBuilder2 = settingsBuilder2.CreateGroup(item.Key, delegate(ISettingsPropertyGroupBuilder g)
			{
				foreach (P item2 in items)
				{
					FieldInfo f = t.GetField(item2.F);
					if (f == null)
					{
						Cfg.Log("MCM: no setting " + item2.F);
					}
					else
					{
						int num;
						order = (num = order) + 1;
						int o = num;
						string hint = ((!string.IsNullOrEmpty(item2.Hint)) ? item2.Hint : item2.Name);
						string id = "cotr_" + item2.F;
						if (f.FieldType == typeof(bool))
						{
							g.AddBool(id, item2.Name, new ProxyRef<bool>(() => (bool)f.GetValue(Cfg.S), delegate(bool v)
							{
								Set(f, v);
							}), delegate(ISettingsPropertyBoolBuilder x)
							{
								x.SetOrder(o).SetHintText(hint);
							});
						}
						else if (f.FieldType == typeof(int))
						{
							g.AddInteger(id, item2.Name, (int)item2.Min, (int)item2.Max, new ProxyRef<int>(() => (int)f.GetValue(Cfg.S), delegate(int v)
							{
								Set(f, v);
							}), delegate(ISettingsPropertyIntegerBuilder x)
							{
								x.SetOrder(o).SetHintText(hint);
							});
						}
						else if (f.FieldType == typeof(float))
						{
							g.AddFloatingInteger(id, item2.Name, item2.Min, item2.Max, new ProxyRef<float>(() => (float)f.GetValue(Cfg.S), delegate(float v)
							{
								Set(f, v);
							}), delegate(ISettingsPropertyFloatingIntegerBuilder x)
							{
								x.SetOrder(o).SetHintText(hint);
							});
						}
						else
						{
							if (!(f.FieldType == typeof(string)))
							{
								continue;
							}
							g.AddText(id, item2.Name, new ProxyRef<string>(() => ((string)f.GetValue(Cfg.S)) ?? string.Empty, delegate(string v)
							{
								Set(f, v ?? string.Empty);
							}), delegate(ISettingsPropertyTextBuilder x)
							{
								x.SetOrder(o).SetHintText(hint);
							});
						}
						added++;
					}
				}
			});
		}
		FluentGlobalSettings fluentGlobalSettings = settingsBuilder2.BuildAsGlobal();
		fluentGlobalSettings.Register();
		Cfg.Log("MCM page registered (" + added + " options).");
	}

	private static void Set(FieldInfo f, object v)
	{
		try
		{
			if (!object.Equals(f.GetValue(Cfg.S), v))
			{
				f.SetValue(Cfg.S, v);
				Cfg.Save();
				if (f.Name.StartsWith("Armour") || f.Name.StartsWith("Weapon") || f.Name.StartsWith("Horse") || f.Name == "BookPrices" || f.Name == "BookGoods" || f.Name == "CoinIsStar")
				{
					Prices.ApplyAll(report: false);
				}
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("MCM set " + f.Name + ": " + ex.Message);
		}
	}
}
