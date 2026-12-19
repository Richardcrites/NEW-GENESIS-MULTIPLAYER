using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Web.Script.Serialization;
using TaleWorlds.Library;

namespace Tourneys;

public static class Cfg
{
	public static Settings S = new Settings();

	private static readonly JavaScriptSerializer Js = new JavaScriptSerializer();

	private static string Dir => Path.Combine(BasePath.Name, "Modules", "WesterosTourneys");

	private static string JsonPath => Path.Combine(Dir, "tourneys.json");

	public static string ModDir => Dir;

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

	private static void Clamp()
	{
		S.Jousters = ((S.Jousters <= 4) ? 4 : ((S.Jousters > 8) ? 16 : 8));
		S.Passes = Math.Max(1, Math.Min(7, S.Passes));
		S.MeleeSize = Math.Max(4, Math.Min(24, S.MeleeSize));
		S.YieldAt = Math.Max(0.05f, Math.Min(0.8f, S.YieldAt));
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
			File.AppendAllText(Path.Combine(Dir, "tourneys.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss  ") + t + "\n");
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
