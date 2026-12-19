using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using MCM.Abstractions.Base.Global;
using MCM.Abstractions.FluentBuilder;
using MCM.Abstractions.FluentBuilder.Models;
using MCM.Common;

namespace WesterosTrades;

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

	private const string G1 = "Westeros Trades";

	private static readonly P[] Spec = new P[9]
	{
		B("Westeros Trades", "Shops", "Shops behind the house doors", "Three house doors in each town become shops, the trader inside. Who trades where is in traders.txt."),
		B("Westeros Trades", "Street", "Traders in the square", "The rest stand in the town square; a castle's smith and stablemaster in its yard."),
		B("Westeros Trades", "TradeKey", "Trade key", "Near a trader, press this to see their wares (Y by default)."),
		N("Westeros Trades", "NearDistance", "How near (metres)", 1f, 10f, string.Empty),
		B("Westeros Trades", "Hints", "Tell me when I'm near one", "A line on screen the first time you come near each trader."),
		N("Westeros Trades", "RestockDays", "Days between restocking", 1f, 60f, "They keep half of what's left and take in new goods."),
		N("Westeros Trades", "StockScale", "Goods (x)", 0.2f, 4f, "More or fewer kinds of goods."),
		N("Westeros Trades", "PurseScale", "Traders' coin (x)", 0.1f, 10f, "How much they can pay for what you sell them."),
		B("Westeros Trades", "AiNotes", "AI Influence knows them", "Their name, trade, where they work and what they sell - and they can set out their wares when you ask.")
	};

	public static void Register()
	{
		if (!AppDomain.CurrentDomain.GetAssemblies().Any((Assembly a) => a.GetName().Name == "MCMv5"))
		{
			Cfg.Log("MCM not loaded - settings stay in westeros_trades.json.");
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
		ISettingsBuilder settingsBuilder = BaseSettingsBuilder.Create("WesterosTrades_v1", "Westeros Trades");
		if (settingsBuilder == null)
		{
			Cfg.Log("MCM isn't ready - settings stay in westeros_trades.json.");
			return;
		}
		ISettingsBuilder settingsBuilder2 = settingsBuilder.SetFolderName("WesterosTrades").SetFormat("json2");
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
						string id = "wtr_" + item2.F;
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
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("MCM set " + f.Name + ": " + ex.Message);
		}
	}
}
