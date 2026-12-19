using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace WesterosTrades;

public static class Data
{
	public static Dictionary<string, TradeDef> Trades = new Dictionary<string, TradeDef>(StringComparer.OrdinalIgnoreCase);

	public static Dictionary<string, PlaceDef> Places = new Dictionary<string, PlaceDef>(StringComparer.OrdinalIgnoreCase);

	public static void Load()
	{
		try
		{
			string path = Path.Combine(Cfg.ModDir, "traders.txt");
			if (!File.Exists(path))
			{
				Cfg.Log("No traders.txt - no traders.");
				return;
			}
			Parse(File.ReadAllText(path));
			Cfg.Log("Traders: " + Trades.Count + " trades, " + Places.Count + " places, " + Places.Values.Sum((PlaceDef p) => p.Slots.Count) + " traders.");
		}
		catch (Exception ex)
		{
			Cfg.Log("traders.txt: " + ex.Message);
		}
	}

	public static void Parse(string text)
	{
		Trades = new Dictionary<string, TradeDef>(StringComparer.OrdinalIgnoreCase);
		Places = new Dictionary<string, PlaceDef>(StringComparer.OrdinalIgnoreCase);
		string[] array = text.Split('\n');
		foreach (string text2 in array)
		{
			string text3 = text2;
			int num = text3.IndexOf('#');
			if (num >= 0)
			{
				text3 = text3.Substring(0, num);
			}
			text3 = text3.Trim();
			if (text3.Length == 0)
			{
				continue;
			}
			int num2 = text3.IndexOf('=');
			if (num2 <= 0)
			{
				continue;
			}
			string text4 = text3.Substring(0, num2).Trim().ToLowerInvariant();
			string[] array2 = (from x in text3.Substring(num2 + 1).Split('|')
				select x.Trim()).ToArray();
			if (text4 == "trade" && array2.Length >= 6)
			{
				TradeDef tradeDef = new TradeDef();
				tradeDef.Id = array2[0];
				tradeDef.Name = array2[1];
				tradeDef.Shop = array2[2];
				TradeDef tradeDef2 = tradeDef;
				string[] array3 = array2[3].Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
				foreach (string text5 in array3)
				{
					if (text5.StartsWith("f") && int.TryParse(text5.Substring(1), out var result))
					{
						tradeDef2.FemalePct = Math.Max(0, Math.Min(100, result));
					}
					else
					{
						tradeDef2.Look = text5.ToLowerInvariant();
					}
				}
				if (int.TryParse(array2[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result2))
				{
					tradeDef2.Gold = result2;
				}
				string[] array4 = array2[5].Split(';');
				foreach (string text6 in array4)
				{
					if (text6.Trim().Length > 0)
					{
						tradeDef2.Groups.Add(StockGroup.Parse(text6));
					}
				}
				Trades[tradeDef2.Id] = tradeDef2;
			}
			else
			{
				if (!(text4 == "place") || array2.Length < 3)
				{
					continue;
				}
				PlaceDef placeDef = new PlaceDef();
				placeDef.Id = array2[0];
				PlaceDef placeDef2 = placeDef;
				foreach (string item in Items(array2[1]))
				{
					placeDef2.Slots.Add(Slot(item, shop: true));
				}
				foreach (string item2 in Items(array2[2]))
				{
					placeDef2.Slots.Add(Slot(item2, shop: false));
				}
				Places[placeDef2.Id] = placeDef2;
			}
		}
	}

	private static IEnumerable<string> Items(string s)
	{
		return from x in s.Split(',')
			select x.Trim() into x
			where x.Length > 0
			select x;
	}

	private static Slot Slot(string s, bool shop)
	{
		int num = s.IndexOf('@');
		Slot slot = new Slot();
		slot.Trade = ((num <= 0) ? s : s.Substring(0, num).Trim());
		slot.OwnName = ((num <= 0) ? string.Empty : s.Substring(num + 1).Trim());
		slot.Shop = shop;
		return slot;
	}
}
