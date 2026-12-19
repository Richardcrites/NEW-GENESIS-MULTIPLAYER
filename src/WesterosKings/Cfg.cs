using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Web.Script.Serialization;
using TaleWorlds.Library;

namespace WesterosKings;

internal static class Cfg
{
	public static Settings S = new Settings();

	public static string Dir => Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)));

	public static void Load()
	{
		string path = Path.Combine(Dir, "westeros_kings.json");
		JavaScriptSerializer js = new JavaScriptSerializer();
		try
		{
			if (File.Exists(path))
			{
				Dictionary<string, object> dictionary = js.Deserialize<Dictionary<string, object>>(File.ReadAllText(path));
				object value;
				int num = ((dictionary == null || !dictionary.TryGetValue("SettingsVersion", out value) || value == null) ? 1 : Convert.ToInt32(value));
				HashSet<string> hashSet = new HashSet<string>();
				if (num < 10)
				{
					hashSet.UnionWith(new string[4] { "SettingsVersion", "OutlawRiderEveryDays", "RadiantEveryHours", "LifeEveryDays" });
					Log("Settings v10: outlaw hunts come far less often; more radiant events and life events, more dreams.");
				}
				if (num < 9)
				{
					hashSet.UnionWith(new string[3] { "SettingsVersion", "RadiantSummonsRange", "RadiantSummonsDays" });
					Log("Settings v9: lords' summons come less often, from nearer, with time to ride there.");
				}
				if (num < 8)
				{
					hashSet.Add("SettingsVersion");
					Log("Settings v8: Oberyn Martell is a knight (he knighted Daemon Sand).");
				}
				if (num < 7)
				{
					hashSet.UnionWith(new string[1] { "SettingsVersion" });
					Log("Settings v7: Westeros Kings 2 - riding with your knight is its own system now.");
				}
				if (num < 6)
				{
					hashSet.UnionWith(new string[3] { "SettingsVersion", "EpidemicChancePerDay", "EpidemicDays" });
					Log("Settings v6: great plagues are rare now (lore).");
				}
				if (num < 5)
				{
					hashSet.UnionWith(new string[1] { "SettingsVersion" });
					if (dictionary.TryGetValue("RoadHotkey", out var value2) && "J".Equals(value2 as string, StringComparison.OrdinalIgnoreCase))
					{
						hashSet.Add("RoadHotkey");
						Log("Settings v5: road hotkey J -> F8 (J is Immersive Camera Overhaul's).");
					}
				}
				if (num < 4)
				{
					hashSet.UnionWith(new string[3] { "SettingsVersion", "AlwaysKnightNames", "NotKnightNames" });
					Log("Settings updated to v4: lore knight lists from Realm of Thrones' lords.");
				}
				if (num < 3)
				{
					hashSet.UnionWith(new string[2] { "SettingsVersion", "FemaleKnightsMayTakeSquires" });
					Log("Settings updated to v3: who counts as a knight.");
				}
				if (num < 2)
				{
					hashSet.UnionWith(new string[3] { "SettingsVersion", "NorthCultureIds", "NonKnightlyCultureIds" });
					Log("Settings updated to v2: culture lists now use ROT's culture ids.");
				}
				FieldInfo[] fields = typeof(Settings).GetFields();
				foreach (FieldInfo fieldInfo in fields)
				{
					if (!hashSet.Contains(fieldInfo.Name) && dictionary != null && dictionary.TryGetValue(fieldInfo.Name, out var value3) && value3 != null)
					{
						try
						{
							fieldInfo.SetValue(S, Convert.ChangeType(value3, fieldInfo.FieldType));
						}
						catch
						{
							Log("bad value for " + fieldInfo.Name);
						}
					}
				}
				if (num < 8)
				{
					FixKnightLists();
				}
			}
			IEnumerable<string> values = from f in typeof(Settings).GetFields()
				select "  \"" + f.Name + "\": " + js.Serialize(f.GetValue(S));
			File.WriteAllText(path, "{\r\n" + string.Join(",\r\n", values) + "\r\n}\r\n");
		}
		catch (Exception ex)
		{
			Log("settings: " + ex.Message);
		}
	}

	private static void FixKnightLists()
	{
		List<string> values = (from x in (S.NotKnightNames ?? string.Empty).Split(',')
			select x.Trim() into x
			where x.Length > 0 && !x.Equals("Oberyn Martell", StringComparison.OrdinalIgnoreCase) && !x.Equals("Oberyn", StringComparison.OrdinalIgnoreCase)
			select x).ToList();
		S.NotKnightNames = string.Join(",", values);
		List<string> list = (from x in (S.AlwaysKnightNames ?? string.Empty).Split(',')
			select x.Trim() into x
			where x.Length > 0
			select x).ToList();
		if (!list.Any((string x) => x.Equals("Oberyn Martell", StringComparison.OrdinalIgnoreCase)))
		{
			list.Insert(0, "Oberyn Martell");
		}
		S.AlwaysKnightNames = string.Join(",", list);
	}

	public static void Save()
	{
		try
		{
			JavaScriptSerializer js = new JavaScriptSerializer();
			IEnumerable<string> values = from f in typeof(Settings).GetFields()
				select "  \"" + f.Name + "\": " + js.Serialize(f.GetValue(S));
			File.WriteAllText(Path.Combine(Dir, "westeros_kings.json"), "{\r\n" + string.Join(",\r\n", values) + "\r\n}\r\n");
		}
		catch (Exception ex)
		{
			Log("settings save: " + ex.Message);
		}
	}

	public static void Log(string m)
	{
		try
		{
			File.AppendAllText(Path.Combine(Dir, "westeros_kings.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + m + Environment.NewLine);
		}
		catch
		{
		}
	}

	public static void Say(string m)
	{
		if (S.ShowMessages)
		{
			try
			{
				InformationManager.DisplayMessage(new InformationMessage(m, new Color(0.95f, 0.85f, 0.55f)));
			}
			catch
			{
			}
		}
	}
}
