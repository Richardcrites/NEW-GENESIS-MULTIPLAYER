using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Web.Script.Serialization;
using TaleWorlds.Library;

namespace BookTime;

public static class Cfg
{
	public static Settings S = new Settings();

	private static readonly JavaScriptSerializer Js = new JavaScriptSerializer();

	private static string Dir => Path.Combine(BasePath.Name, "Modules", "BookTime");

	private static string JsonPath => Path.Combine(Dir, "book_time.json");

	private static string OldTxtPath => Path.Combine(Dir, "book_time.txt");

	public static void Load()
	{
		try
		{
			if (File.Exists(JsonPath))
			{
				Dictionary<string, object> dictionary = Js.Deserialize<Dictionary<string, object>>(File.ReadAllText(JsonPath));
				Settings settings = new Settings();
				if (dictionary != null)
				{
					foreach (KeyValuePair<string, object> item in dictionary)
					{
						FieldInfo field = typeof(Settings).GetField(item.Key);
						if (!(field == null) && item.Value != null)
						{
							try
							{
								field.SetValue(settings, Convert.ChangeType(item.Value, field.FieldType, CultureInfo.InvariantCulture));
							}
							catch
							{
							}
						}
					}
				}
				settings.SettingsVersion = new Settings().SettingsVersion;
				S = settings;
			}
			else
			{
				S = new Settings();
				if (File.Exists(OldTxtPath))
				{
					FromOldText(File.ReadAllText(OldTxtPath));
				}
				Save();
			}
			Clamp();
		}
		catch (Exception ex)
		{
			Log("settings: " + ex.Message);
			S = new Settings();
		}
	}

	private static void FromOldText(string text)
	{
		int num = 0;
		string[] array = text.Split('\n');
		foreach (string text2 in array)
		{
			string text3 = text2.Trim();
			if (text3.Length == 0 || text3.StartsWith("#"))
			{
				continue;
			}
			int num2 = text3.IndexOf('=');
			if (num2 <= 0)
			{
				continue;
			}
			string i = text3.Substring(0, num2).Trim();
			string text4 = text3.Substring(num2 + 1).Trim();
			FieldInfo fieldInfo = typeof(Settings).GetFields().FirstOrDefault((FieldInfo x) => x.Name.Equals(i, StringComparison.OrdinalIgnoreCase));
			if (!(fieldInfo == null) && !(fieldInfo.Name == "SettingsVersion"))
			{
				try
				{
					object value = ((!(fieldInfo.FieldType == typeof(bool))) ? Convert.ChangeType(text4, fieldInfo.FieldType, CultureInfo.InvariantCulture) : ((object)(!text4.Equals("false", StringComparison.OrdinalIgnoreCase) && !(text4 == "0"))));
					fieldInfo.SetValue(S, value);
					num++;
				}
				catch
				{
				}
			}
		}
		Log("Settings: " + num + " carried over from book_time.txt (calendar, tourneys and feasts). Travel speed is no longer Book Time's.");
	}

	private static void Clamp()
	{
		S.DayScale = Math.Max(1f, Math.Min(6f, S.DayScale));
		S.CampFromHour = Math.Max(0, Math.Min(23, S.CampFromHour));
		S.CampBreakHour = Math.Max(0, Math.Min(23, S.CampBreakHour));
		S.CampPushOn = Math.Max(0f, S.CampPushOn);
		S.CampDangerRange = Math.Max(0f, S.CampDangerRange);
		S.SiegeLength = Math.Max(0.5f, Math.Min(4f, S.SiegeLength));
		S.ArmyGatherWait = Math.Max(0.5f, Math.Min(3f, S.ArmyGatherWait));
		S.ArmyCohesionLoss = Math.Max(0.2f, Math.Min(1.5f, S.ArmyCohesionLoss));
		S.SteadyCommit = Math.Max(0f, Math.Min(2f, S.SteadyCommit));
		S.SteadyMaxDays = Math.Max(1f, S.SteadyMaxDays);
		S.DistanceCare = Math.Max(0f, Math.Min(3f, S.DistanceCare));
		S.TourneyDays = Math.Max(1f, S.TourneyDays);
		S.TourneyLeadDays = Math.Max(1f, S.TourneyLeadDays);
		S.FeastLeadDays = Math.Max(0f, S.FeastLeadDays);
	}

	public static void Save()
	{
		try
		{
			Directory.CreateDirectory(Dir);
			Dictionary<string, object> obj = typeof(Settings).GetFields(BindingFlags.Instance | BindingFlags.Public).ToDictionary((FieldInfo f) => f.Name, (FieldInfo f) => f.GetValue(S));
			File.WriteAllText(JsonPath, Pretty(Js.Serialize(obj)));
		}
		catch (Exception ex)
		{
			Log("save settings: " + ex.Message);
		}
	}

	private static string Pretty(string json)
	{
		return json.Replace(",\"", ",\n  \"").Replace("{\"", "{\n  \"").Replace("}", "\n}");
	}

	public static void Log(string t)
	{
		try
		{
			Directory.CreateDirectory(Dir);
			File.AppendAllText(Path.Combine(Dir, "book_time.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss  ") + t + "\n");
		}
		catch
		{
		}
	}

	public static void Say(string t)
	{
		try
		{
			InformationManager.DisplayMessage(new InformationMessage(t, Color.FromUint(4292397216u)));
		}
		catch
		{
		}
	}
}
