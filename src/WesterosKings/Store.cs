using System;
using System.Collections.Generic;
using System.Web.Script.Serialization;

namespace WesterosKings;

internal static class Store
{
	public const int Format = 1;

	public static readonly JavaScriptSerializer Js = new JavaScriptSerializer
	{
		MaxJsonLength = int.MaxValue
	};

	public static string Save(IEnumerable<WkSystem> systems)
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		dictionary.Add("format", 1);
		Dictionary<string, object> dictionary2 = dictionary;
		foreach (WkSystem system in systems)
		{
			try
			{
				object obj = system.SaveState();
				if (obj != null)
				{
					dictionary2[system.Name] = Js.Serialize(obj);
				}
			}
			catch (Exception ex)
			{
				Cfg.Log(system.Name + " save: " + ex.Message);
			}
		}
		return Js.Serialize(dictionary2);
	}

	public static void Load(string blob, IEnumerable<WkSystem> systems)
	{
		Dictionary<string, object> dictionary = null;
		try
		{
			if (!string.IsNullOrEmpty(blob))
			{
				dictionary = Js.Deserialize<Dictionary<string, object>>(blob);
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("save unreadable: " + ex.Message);
		}
		foreach (WkSystem system in systems)
		{
			object value = null;
			dictionary?.TryGetValue(system.Name, out value);
			try
			{
				system.LoadState(value as string);
			}
			catch (Exception ex2)
			{
				Cfg.Log(system.Name + " load: " + ex2.Message);
			}
		}
	}
}
