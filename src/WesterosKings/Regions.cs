using System;
using TaleWorlds.CampaignSystem;

namespace WesterosKings;

internal static class Regions
{
	private static bool InList(string id, string list)
	{
		if (string.IsNullOrEmpty(id))
		{
			return false;
		}
		string[] array = list.Split(',');
		foreach (string text in array)
		{
			if (text.Trim().Length > 0 && id.Equals(text.Trim(), StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}
		return false;
	}

	public static Region Of(CultureObject c)
	{
		if (c == null)
		{
			return Region.Other;
		}
		string id = c.StringId ?? string.Empty;
		string text = ((!(c.Name != null)) ? string.Empty : c.Name.ToString());
		Settings s = Cfg.S;
		if (InList(id, s.NorthCultureIds) || text.IndexOf("North", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("First Men", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return Region.North;
		}
		if (InList(id, s.IronbornCultureIds) || text.IndexOf("Iron", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return Region.Ironborn;
		}
		if (InList(id, s.DornishCultureIds) || text.IndexOf("Dorn", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return Region.Dorne;
		}
		if (InList(id, s.NonKnightlyCultureIds) || text.IndexOf("Free Folk", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return Region.Other;
		}
		if (InList(id, s.WesterosCultureIds))
		{
			return Region.Westeros;
		}
		return Region.Other;
	}

	public static bool Knightly(Region r)
	{
		return r == Region.Westeros || r == Region.Dorne;
	}

	public static string BastardName(CultureObject c)
	{
		string text = ((c == null) ? string.Empty : c.StringId) ?? string.Empty;
		switch (Of(c))
		{
		case Region.Dorne:
			return "Sand";
		case Region.North:
			return "Snow";
		case Region.Ironborn:
			return "Pyke";
		default:
			if (text.IndexOf("river", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return "Rivers";
			}
			if (text.IndexOf("reach", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return "Flowers";
			}
			if (text.IndexOf("crown", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return "Waters";
			}
			if (text.IndexOf("vale", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return "Stone";
			}
			if (text.IndexOf("storm", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return "Storm";
			}
			if (text.IndexOf("west", StringComparison.OrdinalIgnoreCase) >= 0 || text == "vlandia")
			{
				return "Hill";
			}
			return "Waters";
		}
	}
}
