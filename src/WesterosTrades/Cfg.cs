using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Web.Script.Serialization;
using TaleWorlds.Library;

namespace WesterosTrades;

public static class Cfg
{
	public static Settings S = new Settings();

	private static readonly JavaScriptSerializer Js = new JavaScriptSerializer();

	private static string Dir => Path.Combine(BasePath.Name, "Modules", "WesterosTrades");

	private static string JsonPath => Path.Combine(Dir, "westeros_trades.json");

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
		S.NearDistance = Math.Max(1f, Math.Min(10f, S.NearDistance));
		S.RestockDays = Math.Max(1, S.RestockDays);
		S.StockScale = Math.Max(0.2f, Math.Min(4f, S.StockScale));
		S.PurseScale = Math.Max(0.1f, Math.Min(10f, S.PurseScale));
		if (string.IsNullOrWhiteSpace(S.TradeKey))
		{
			S.TradeKey = "Y";
		}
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
			File.AppendAllText(Path.Combine(Dir, "westeros_trades.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss  ") + t + "\n");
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
