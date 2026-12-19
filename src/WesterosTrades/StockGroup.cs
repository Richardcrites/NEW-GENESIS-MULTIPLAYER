using System;
using System.Collections.Generic;
using System.Linq;

namespace WesterosTrades;

public class StockGroup
{
	public HashSet<string> Types = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	public List<string> Match = new List<string>();

	public List<string> Not = new List<string>();

	public int Civil;

	public int TMin;

	public int TMax = 9;

	public int Kinds = 4;

	public int QMin = 1;

	public int QMax = 3;

	public bool Local;

	public static StockGroup Parse(string spec)
	{
		StockGroup stockGroup = new StockGroup();
		string[] array = spec.Split(new char[2] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
		foreach (string text in array)
		{
			int num = text.IndexOf(':');
			string text2 = ((num <= 0) ? text.ToLowerInvariant() : text.Substring(0, num).ToLowerInvariant());
			string text3 = ((num <= 0) ? string.Empty : text.Substring(num + 1));
			switch (text2)
			{
			case "type":
			{
				string[] array2 = text3.Split(',');
				foreach (string text4 in array2)
				{
					if (text4.Trim().Length > 0)
					{
						stockGroup.Types.Add(text4.Trim());
					}
				}
				break;
			}
			case "match":
				stockGroup.Match.AddRange(from x in text3.Split(',')
					select x.Trim().ToLowerInvariant() into x
					where x.Length > 0
					select x);
				break;
			case "not":
				stockGroup.Not.AddRange(from x in text3.Split(',')
					select x.Trim().ToLowerInvariant() into x
					where x.Length > 0
					select x);
				break;
			case "civil":
				stockGroup.Civil = 1;
				break;
			case "war":
				stockGroup.Civil = 2;
				break;
			case "local":
				stockGroup.Local = true;
				break;
			case "tier":
				Range(text3, ref stockGroup.TMin, ref stockGroup.TMax);
				break;
			case "qty":
				Range(text3, ref stockGroup.QMin, ref stockGroup.QMax);
				break;
			case "kinds":
			{
				if (int.TryParse(text3, out var result))
				{
					stockGroup.Kinds = Math.Max(1, result);
				}
				break;
			}
			}
		}
		if (stockGroup.Types.Count == 0)
		{
			stockGroup.Types.Add("Goods");
		}
		return stockGroup;
	}

	private static void Range(string v, ref int a, ref int b)
	{
		string[] array = v.Split('-');
		if (array.Length >= 1 && int.TryParse(array[0], out var result))
		{
			a = result;
			b = result;
		}
		if (array.Length >= 2 && int.TryParse(array[1], out var result2))
		{
			b = Math.Max(a, result2);
		}
	}

	public bool Fits(string type, string id, string category, string name, int tier, bool civilian, int maxTier)
	{
		if (!Types.Contains(type))
		{
			return false;
		}
		if (Civil == 1 && !civilian)
		{
			return false;
		}
		if (Civil == 2 && civilian)
		{
			return false;
		}
		if (type != "Goods" && type != "Book" && (tier < TMin || tier > Math.Min(TMax, maxTier)))
		{
			return false;
		}
		string a = (id ?? string.Empty).ToLowerInvariant();
		string b = (category ?? string.Empty).ToLowerInvariant();
		string c = (name ?? string.Empty).ToLowerInvariant();
		if (Match.Count > 0 && !Match.Any((string m) => a.Contains(m) || b.Contains(m) || c.Contains(m)))
		{
			return false;
		}
		if (Not.Count > 0 && Not.Any((string m) => a.Contains(m) || b.Contains(m) || c.Contains(m)))
		{
			return false;
		}
		return true;
	}
}
