using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using MCM.Abstractions.Base.Global;
using MCM.Abstractions.FluentBuilder;
using MCM.Abstractions.FluentBuilder.Models;
using MCM.Common;

namespace Tourneys;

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

	private const string G1 = "1. The joust";

	private const string G2 = "2. The grand melee";

	private const string G3 = "3. Prizes";

	private static readonly P[] Spec = new P[11]
	{
		N("1. The joust", "Jousters", "Knights in the draw", 4f, 16f, "4, 8 or 16. The lords in town ride, and hedge knights fill the rest."),
		N("1. The joust", "Passes", "Passes in a match", 1f, 7f, "A point for each hit on the man; a fall ends it. A tie rides up to two passes more."),
		B("1. The joust", "Barrier", "A tilt down the lists", "A fence between the riders, if the game has one to build it of."),
		B("1. The joust", "Mystery", "You may ride as a mystery knight", "Under a plain shield, unhelming only if you win - for more renown."),
		N("2. The grand melee", "MeleeSize", "Knights in the melee", 4f, 24f, "You included."),
		N("2. The grand melee", "YieldAt", "A man yields at (share of health)", 0.05f, 0.8f, "No one dies at a tourney."),
		N("3. Prizes", "JoustPurse", "Champion's purse - joust", 0f, 10000f, string.Empty),
		N("3. Prizes", "MeleePurse", "Champion's purse - melee", 0f, 10000f, string.Empty),
		N("3. Prizes", "JoustRenown", "Champion's renown - joust", 0f, 50f, string.Empty),
		N("3. Prizes", "MeleeRenown", "Champion's renown - melee", 0f, 50f, string.Empty),
		B("3. Prizes", "AiNotes", "They remember it (AI Influence)", "The lords there, your opponents and the Queen of Love and Beauty remember what happened.")
	};

	public static void Register()
	{
		if (!AppDomain.CurrentDomain.GetAssemblies().Any((Assembly a) => a.GetName().Name == "MCMv5"))
		{
			Cfg.Log("MCM not loaded - settings stay in tourneys.json.");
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
		ISettingsBuilder settingsBuilder = BaseSettingsBuilder.Create("WesterosTourneys_v1", "Westeros Tourneys");
		if (settingsBuilder == null)
		{
			Cfg.Log("MCM isn't ready - settings stay in tourneys.json.");
			return;
		}
		ISettingsBuilder settingsBuilder2 = settingsBuilder.SetFolderName("WesterosTourneys").SetFormat("json2");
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
						string id = "wto_" + item2.F;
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
