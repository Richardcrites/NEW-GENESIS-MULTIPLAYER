using System;
using System.Text.RegularExpressions;
using TaleWorlds.CampaignSystem;

namespace WesterosKings;

public class DuelTerms
{
	public string OppId = string.Empty;

	public string Weapon = "sword";

	public string Kind = "friendly";

	public string IfWin = "none";

	public string IfLose = "none";

	public string SettlementId = string.Empty;

	public string Place = string.Empty;

	public string Loc = string.Empty;

	public static string LocFor(string place)
	{
		string text = (place ?? string.Empty).ToLowerInvariant();
		if (text.Length == 0)
		{
			return string.Empty;
		}
		if (text.Contains("arena") || text.Contains("lists") || text.Contains("tourney"))
		{
			return "arena";
		}
		return "center";
	}

	public string Text(Hero o)
	{
		string text = ((Kind == "honour") ? "a duel of honour - until one of you cannot fight on" : ((!(Kind == "first_blood")) ? "a friendly bout, until one of you yields" : "to first blood"));
		return text + ", with " + WeaponText(Weapon) + ".\n\nIf you win: " + StakeText(IfWin, o, youWin: true) + ".\nIf you lose: " + StakeText(IfLose, o, youWin: false) + ".";
	}

	public static string WeaponText(string w)
	{
		return w switch
		{
			"spear" => "spears", 
			"greatsword" => "greatswords", 
			"axe" => "axes", 
			"mace" => "maces", 
			"dagger" => "daggers", 
			"fists" => "bare hands", 
			_ => "swords", 
		};
	}

	public static string StakeText(string s, Hero o, bool youWin)
	{
		string text = ((o == null) ? "your opponent" : o.Name.ToString());
		int num = Gold(s);
		switch (s)
		{
		case "take_squire":
			return (!youWin) ? ("you serve " + text + " as his squire") : (text + " takes you as his squire");
		case "serve_as_squire":
			return "you serve " + text + " as his squire";
		case "knight_player":
			return text + " knights you";
		default:
			if (num > 0)
			{
				return (!youWin) ? ("you pay " + text + " " + num + " gold") : (text + " pays you " + num + " gold");
			}
			return s switch
			{
				"horse" => (!youWin) ? ("you give " + text + " your horse") : (text + " gives you his horse"), 
				"weapon" => (!youWin) ? "your weapon is his" : "his weapon is yours", 
				"apology" => (!youWin) ? "you apologise before witnesses" : (text + " apologises before witnesses"), 
				_ => "only the honour of it", 
			};
		}
	}

	public static int Gold(string s)
	{
		Match match = Regex.Match(s ?? string.Empty, "gold\\D*(\\d+)");
		return match.Success ? Math.Min(20000, int.Parse(match.Groups[1].Value)) : 0;
	}
}
