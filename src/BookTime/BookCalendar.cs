using System;
using TaleWorlds.CampaignSystem;

namespace BookTime;

public static class BookCalendar
{
	private static int _offset = int.MinValue;

	public static int GameDaysPerYear
	{
		get
		{
			try
			{
				int num = CampaignTime.DaysInWeek * CampaignTime.WeeksInSeason * CampaignTime.SeasonsInYear;
				return (num <= 0) ? 84 : num;
			}
			catch
			{
				return 84;
			}
		}
	}

	public static bool OneToOne => Cfg.S.DayScale <= 1.01f;

	public static float BookDaysPerGameDay => (!OneToOne) ? (365f / (float)GameDaysPerYear) : 1f;

	public static void ResetOffset()
	{
		_offset = int.MinValue;
	}

	private static int Offset()
	{
		if (_offset != int.MinValue)
		{
			return _offset;
		}
		int num = -1;
		try
		{
			num = Campaign.Current.Models.CampaignTimeModel.CampaignStartTime.GetYear;
		}
		catch
		{
		}
		if (num < 0)
		{
			return 0;
		}
		_offset = ((num < 150 || num > 450) ? (Cfg.S.StartYearAC - num) : 0);
		Cfg.Log("Calendar: campaign began in game year " + num + " -> " + (num + _offset) + " AC; " + ((!OneToOne) ? (GameDaysPerYear + " game days a year = 365 book days.") : ("a night is a day; " + GameDaysPerYear + " days, " + (GameDaysPerYear + 27) / 28 + " moons of 28 a year.")));
		return _offset;
	}

	public static string Ordinal(int n)
	{
		int num = n % 100;
		if (num >= 11 && num <= 13)
		{
			return n + "th";
		}
		return (n % 10) switch
		{
			1 => n + "st", 
			2 => n + "nd", 
			3 => n + "rd", 
			_ => n + "th", 
		};
	}

	public static void Book(double dayOfYear, out int moon, out int day)
	{
		int gameDaysPerYear = GameDaysPerYear;
		if (OneToOne)
		{
			int num = (int)Math.Floor(dayOfYear);
			if (num < 0)
			{
				num = 0;
			}
			if (num > gameDaysPerYear - 1)
			{
				num = gameDaysPerYear - 1;
			}
			moon = num / 28 + 1;
			day = num % 28 + 1;
			return;
		}
		int num2 = (int)Math.Floor(dayOfYear * 365.0 / (double)gameDaysPerYear);
		if (num2 < 0)
		{
			num2 = 0;
		}
		if (num2 > 364)
		{
			num2 = 364;
		}
		moon = 1;
		while (moon < 12 && MoonStart(moon + 1) <= num2)
		{
			moon++;
		}
		day = num2 - MoonStart(moon) + 1;
	}

	private static int MoonStart(int moon)
	{
		return (int)Math.Floor((double)(moon - 1) * 365.0 / 12.0);
	}

	public static string Format(int moon, int day, int yearAC, bool longForm)
	{
		string text = ((yearAC < 1) ? (1 - yearAC + " BC") : (yearAC + " AC"));
		return (!longForm) ? (Ordinal(day) + " of the " + Ordinal(moon) + " moon, " + text) : ("the " + Ordinal(day) + " day of the " + Ordinal(moon) + " moon of " + text);
	}

	public static string Of(CampaignTime t)
	{
		double dayOfYear = (double)t.GetDayOfYear + Math.Max(0.0, Math.Min(0.999, (double)t.CurrentHourInDay / 24.0));
		Book(dayOfYear, out var moon, out var day);
		return Format(moon, day, t.GetYear + Offset(), Cfg.S.LongDates);
	}

	public static string Days(float bookDays)
	{
		int num = (int)Math.Round(bookDays);
		if (num < 2)
		{
			return "a day";
		}
		if (num >= 13 && num <= 15)
		{
			return "a fortnight";
		}
		if (num >= 26 && num <= 34)
		{
			return "a month (" + num + " days)";
		}
		return num + " days";
	}
}
