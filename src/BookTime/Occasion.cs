using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BookTime;

public class Occasion
{
	public string Kind = "tourney";

	public string SettlementId = string.Empty;

	public string HostId = string.Empty;

	public string Reason = string.Empty;

	public string Tier = "grand";

	public double Start;

	public double End;

	public bool Started;

	public bool Ended;

	public List<string> Lords = new List<string>();

	private static string Esc(string s)
	{
		return (s ?? string.Empty).Replace("|", "/").Replace("\n", " ").Replace(";", ",");
	}

	public string Line()
	{
		return string.Join("|", Kind, Esc(SettlementId), Esc(HostId), Esc(Reason), Esc(Tier), Start.ToString("R", CultureInfo.InvariantCulture), End.ToString("R", CultureInfo.InvariantCulture), (!Started) ? "0" : "1", (!Ended) ? "0" : "1", string.Join(",", Lords));
	}

	public static Occasion Parse(string line)
	{
		string[] array = (line ?? string.Empty).Split('|');
		if (array.Length < 10)
		{
			return null;
		}
		if (!double.TryParse(array[5], NumberStyles.Float, CultureInfo.InvariantCulture, out var result) || !double.TryParse(array[6], NumberStyles.Float, CultureInfo.InvariantCulture, out var result2))
		{
			return null;
		}
		Occasion occasion = new Occasion();
		occasion.Kind = array[0];
		occasion.SettlementId = array[1];
		occasion.HostId = array[2];
		occasion.Reason = array[3];
		occasion.Tier = array[4];
		occasion.Start = result;
		occasion.End = result2;
		occasion.Started = array[7] == "1";
		occasion.Ended = array[8] == "1";
		occasion.Lords = array[9].Split(new char[1] { ',' }, StringSplitOptions.RemoveEmptyEntries).ToList();
		return occasion;
	}
}
