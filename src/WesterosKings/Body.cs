using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace WesterosKings;

public class Body : Ported
{
	internal string _myRace = string.Empty;

	internal static readonly Regex NotPlayable = new Regex("giant|child|kid|baby|wolf|dragon|horse|beast|monster|undead|wight|other", RegexOptions.IgnoreCase);

	public override string Name => "body";

	public static Body I => WkBehavior.Get<Body>();

	public override void Session(CampaignGameStarter st)
	{
		AddRaceMenus(st);
		RestoreRace();
	}

	public override object SaveState()
	{
		BodyState bodyState = new BodyState();
		bodyState._myRace = _myRace;
		return bodyState;
	}

	public override void LoadState(string json)
	{
		if (!string.IsNullOrEmpty(json))
		{
			BodyState bodyState = WkSystem.FromJson<BodyState>(json);
			_myRace = bodyState._myRace ?? string.Empty;
		}
	}

	internal static string[] PlayableRaces()
	{
		try
		{
			return (from n in FaceGen.GetRaceNames()
				where !string.IsNullOrEmpty(n) && (n == "human" || !NotPlayable.IsMatch(n))
				select n).ToArray();
		}
		catch
		{
			return new string[0];
		}
	}

	internal static int RaceIndex(string n)
	{
		try
		{
			return Array.IndexOf(FaceGen.GetRaceNames(), n);
		}
		catch
		{
			return -1;
		}
	}

	internal static string RaceName(int i)
	{
		try
		{
			string[] raceNames = FaceGen.GetRaceNames();
			return (i < 0 || i >= raceNames.Length) ? "?" : raceNames[i];
		}
		catch
		{
			return "?";
		}
	}

	internal static string Pretty(int i)
	{
		string text = RaceName(i);
		return (!(text == "human")) ? text : "Human (standard)";
	}

	internal void AddRaceMenus(CampaignGameStarter starter)
	{
		string[] array = new string[3] { "town", "castle", "enlistment_wait" };
		foreach (string text in array)
		{
			try
			{
				starter.AddGameMenuOption(text, "wk_change_body", "{=!}Change your body (race)", delegate(MenuCallbackArgs a)
				{
					if (!Cfg.S.BodyChoice || !Cfg.S.BodyChoiceInMenus || PlayableRaces().Length < 2)
					{
						return false;
					}
					a.optionLeaveType = GameMenuOption.LeaveType.Manage;
					return true;
				}, delegate
				{
					Later.Run(ShowRaceChoice);
				});
			}
			catch (Exception ex)
			{
				Cfg.Log("body menu (" + text + "): " + ex.Message);
			}
		}
	}

	internal void OpenRaceChoice()
	{
		if (PlayableRaces().Length < 2)
		{
			InformationManager.DisplayMessage(new InformationMessage("No other bodies are installed (e.g. Anu Male Race)."));
		}
		else
		{
			ShowRaceChoice();
		}
	}

	internal void ShowRaceChoice()
	{
		Hero mainHero = Hero.MainHero;
		if (mainHero == null)
		{
			return;
		}
		string[] source = PlayableRaces();
		int cur = mainHero.CharacterObject.Race;
		List<InquiryElement> inquiryElements = source.Select((string n, int k) => new InquiryElement(n, ((!(n == "human")) ? n : "Human (standard)") + ((RaceIndex(n) != cur) ? string.Empty : "  (now)"), null, RaceIndex(n) != cur, "Only your body and face change. Your culture, house, story and standing stay as they are.")).ToList();
		Pace.Multi(new MultiSelectionInquiryData("Change your body", string.Concat("You are ", mainHero.Name, " of ", mainHero.Culture.Name, ", whatever body you wear.\n\nNow: ", Pretty(cur), "."), inquiryElements, isExitShown: true, 1, 1, "Change", "Cancel", delegate(List<InquiryElement> sel)
		{
			if (sel != null && sel.Count > 0)
			{
				string i = (string)sel[0].Identifier;
				Later.Run(delegate
				{
					SetRace(i, tell: true);
				});
			}
		}, null, string.Empty), pause: true);
	}

	internal void SetRace(string name, bool tell)
	{
		Hero mainHero = Hero.MainHero;
		if (mainHero == null || string.IsNullOrEmpty(name))
		{
			return;
		}
		int num = RaceIndex(name);
		if (num < 0)
		{
			Cfg.Log("Body: race '" + name + "' isn't loaded.");
			if (tell)
			{
				Cfg.Say("That body isn't loaded (is its mod enabled?).");
			}
			return;
		}
		if (RaceName(num) != name)
		{
			Cfg.Log("Body: race '" + name + "' isn't loaded.");
			if (tell)
			{
				Cfg.Say("That body isn't loaded (is its mod enabled?).");
			}
			return;
		}
		int race = mainHero.CharacterObject.Race;
		mainHero.CharacterObject.Race = num;
		_myRace = name;
		try
		{
			if (MobileParty.MainParty != null)
			{
				MobileParty.MainParty.Party.SetVisualAsDirty();
			}
		}
		catch
		{
		}
		Cfg.Log("Body: " + RaceName(race) + " -> " + name);
		if (tell)
		{
			Pace.Inquiry(new InquiryData("Change your body", "Done: " + Pretty(num) + ".\n\nYour face settings carry over but may look a little different on the new body; a barber or the face editor can touch them up. It shows fully the next time you're in a scene.", isAffirmativeOptionShown: true, isNegativeOptionShown: false, "Good", null, null, null, string.Empty), pause: true);
		}
	}

	internal void RestoreRace()
	{
		try
		{
			if (!string.IsNullOrEmpty(_myRace) && Hero.MainHero != null)
			{
				int num = RaceIndex(_myRace);
				if (RaceName(num) != _myRace)
				{
					Cfg.Log("Body: chosen race '" + _myRace + "' isn't loaded now - left as " + RaceName(Hero.MainHero.CharacterObject.Race) + ".");
				}
				else if (Hero.MainHero.CharacterObject.Race != num)
				{
					Hero.MainHero.CharacterObject.Race = num;
					Cfg.Log("Body: restored " + _myRace + ".");
				}
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("body restore: " + ex.Message);
		}
	}
}
