using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using MCM.Abstractions.Base.Global;
using MCM.Abstractions.FluentBuilder;
using MCM.Abstractions.FluentBuilder.Models;
using MCM.Common;

namespace BookTime;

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

	private const string G1 = "1. Calendar";

	private const string G2 = "2. Night camps";

	private const string G3 = "3. Tourneys and feasts";

	private const string G4 = "4. Sieges and marches";

	private static readonly P[] Spec = new P[33]
	{
		B("1. Calendar", "BookCalendar", "Dates as in the books", "\"5th of the 2nd moon, 299 AC\" everywhere the game writes a date. Only the words change."),
		B("1. Calendar", "LongDates", "Long form", "\"the 5th day of the 2nd moon of 299 AC\""),
		N("1. Calendar", "DayScale", "Book days per game day", 1f, 4.35f, "1 = a night is a day; the game's 84-day year is three moons of 28. 4.35 = the year shows as twelve moons, 365 days (each game day counts about four)."),
		N("1. Calendar", "StartYearAC", "Campaign start year (AC)", 1f, 400f, "Used only if the game's own years aren't AC already."),
		B("2. Night camps", "NightCamps", "Parties make camp at night", "From dusk to first light a party on the road halts, then rides on for where it was bound. Not if it's nearly there, fighting, fleeing, besieging, at sea, or a stronger enemy is near. Speed is never changed."),
		B("2. Night camps", "CampYourParty", "You make camp", "Travelling on your own. Give any order to ride on through the night."),
		B("2. Night camps", "CampYourHost", "The lord or army you ride in makes camp", "Enlisted with a lord, or marching in an army."),
		B("2. Night camps", "CampEveryLord", "Every lord makes camp", "All lords' parties and armies halt at night. Wars and armies move more slowly - as in the books."),
		N("2. Night camps", "CampFromHour", "Make camp from (hour)", 16f, 23f, string.Empty),
		N("2. Night camps", "CampBreakHour", "Break camp at (hour)", 3f, 10f, string.Empty),
		N("2. Night camps", "CampPushOn", "Ride on if this near (map units)", 0f, 40f, "Nearly there: ride on through the dark rather than camp in sight of the walls."),
		N("2. Night camps", "CampDangerRange", "No camp with enemies this near (map units)", 0f, 20f, "A stronger enemy this close: keep moving (or break camp)."),
		B("2. Night camps", "CampMessages", "Tell me", "A line on the map when you, or the host you ride in, make and break camp."),
		B("3. Tourneys and feasts", "OccasionTourneys", "Tourneys for an occasion", "Weddings, an heir born, a new king, a peace - and now and then a lord's tourney, cried weeks ahead so knights can ride to it."),
		B("3. Tourneys and feasts", "VanillaTournaments", "The game's own random tourneys too", "Off = only cried tourneys (and Convivium's royal feast tourneys)."),
		N("3. Tourneys and feasts", "TourneysPerYear", "Lord's tourneys a year (besides occasions)", 0f, 20f, string.Empty),
		N("3. Tourneys and feasts", "TourneyLeadDays", "Days between the heralds and the first tilt", 3f, 60f, string.Empty),
		N("3. Tourneys and feasts", "TourneyDays", "Days the lists stay open", 1f, 10f, string.Empty),
		N("3. Tourneys and feasts", "LordsToTourney", "Lords who ride to a tourney", 0f, 20f, string.Empty),
		B("3. Tourneys and feasts", "OccasionFeasts", "Feasts for an occasion", "Through Convivium's own feast, if it's installed."),
		B("3. Tourneys and feasts", "HostToFeasts", "The lord you ride with goes to feasts", "When a feast is cried within reach and his realm isn't at war with the host's, the knight or lord you serve sets out in time to arrive. With Convivium he joins its guest list, and you may enter the hall as his squire."),
		N("3. Tourneys and feasts", "FeastLeadDays", "Days between the news and the feast", 0f, 30f, string.Empty),
		B("3. Tourneys and feasts", "Announce", "Tell me of tourneys and feasts", "Those cried in your realm or within reach."),
		B("4. Sieges and marches", "PaceMatchCamps", "Pace sieges and armies to the night camps", "Book Time measures how much of the day the hosts spend camped and slows sieges and armies to match - so relief can ride in time."),
		B("4. Sieges and marches", "PaceSieges", "Longer sieges", "Siege engines are built slower: by the camp measure, then by the setting below."),
		N("4. Sieges and marches", "SiegeLength", "Sieges last this much longer again", 0.5f, 4f, "1 = only the camp measure. 1.5 (default) = half again."),
		B("4. Sieges and marches", "PaceArmies", "Armies keep longer", "Armies wait longer for their lords to come in, and hold together longer on the march."),
		N("4. Sieges and marches", "ArmyGatherWait", "Army gathering wait (x the camp measure)", 0.5f, 3f, string.Empty),
		N("4. Sieges and marches", "ArmyCohesionLoss", "Army cohesion loss (x the camp measure)", 0.2f, 1.5f, string.Empty),
		B("4. Sieges and marches", "SteadyMarches", "Lords keep to their road", "A lord who has set out for a place keeps to it unless something clearly better comes up - steadier the further he's come."),
		N("4. Sieges and marches", "SteadyCommit", "How much better it must be to turn about", 0f, 2f, "0.35 = a third better at the start of the road, two thirds near the end."),
		N("4. Sieges and marches", "SteadyMaxDays", "A march older than this lets go (days)", 1f, 20f, string.Empty),
		N("4. Sieges and marches", "DistanceCare", "Far targets weigh less", 0f, 3f, "Beyond two towns' ride, each further ride lowers a siege, raid or defence target's appeal. 0 = the game's own.")
	};

	public static void Register()
	{
		if (!AppDomain.CurrentDomain.GetAssemblies().Any((Assembly a) => a.GetName().Name == "MCMv5"))
		{
			Cfg.Log("MCM not loaded - settings stay in book_time.json.");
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
		ISettingsBuilder settingsBuilder = BaseSettingsBuilder.Create("BookTime_v2", "Book Time");
		if (settingsBuilder == null)
		{
			Cfg.Log("MCM isn't ready - settings stay in book_time.json.");
			return;
		}
		ISettingsBuilder settingsBuilder2 = settingsBuilder.SetFolderName("BookTime").SetFormat("json2");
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
						string id = "bt2_" + item2.F;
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
						else
						{
							if (!(f.FieldType == typeof(float)))
							{
								continue;
							}
							g.AddFloatingInteger(id, item2.Name, item2.Min, item2.Max, new ProxyRef<float>(() => (float)f.GetValue(Cfg.S), delegate(float v)
							{
								Set(f, v);
							}), delegate(ISettingsPropertyFloatingIntegerBuilder x)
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
				if (f.Name == "DayScale" || f.Name == "StartYearAC")
				{
					BookCalendar.ResetOffset();
				}
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("MCM set " + f.Name + ": " + ex.Message);
		}
	}
}
