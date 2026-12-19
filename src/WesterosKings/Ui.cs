using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace WesterosKings;

internal static class Ui
{
	public static void Choose(string key, int priority, string title, string text, IList<Pick> picks, double validHours = 48.0)
	{
		List<Pick> list = picks.Where((Pick p) => p != null).ToList();
		if (list.Count != 0)
		{
			Scheduler.Offer(key, priority, delegate
			{
				ShowChoice(title, text, list);
			}, validHours);
		}
	}

	public static void ChooseNow(string title, string text, IList<Pick> picks)
	{
		List<Pick> i = picks.Where((Pick p) => p != null).ToList();
		if (i.Count > 0)
		{
			Scheduler.Now_(delegate
			{
				ShowChoice(title, text, i);
			});
		}
	}

	private static void ShowChoice(string title, string text, List<Pick> list)
	{
		List<InquiryElement> inquiryElements = list.Select((Pick p, int i) => new InquiryElement(i, p.Label, null, p.WhyNot == null, p.WhyNot ?? p.Hint ?? string.Empty)).ToList();
		MBInformationManager.ShowMultiSelectionInquiry(new MultiSelectionInquiryData(title, text, inquiryElements, isExitShown: false, 1, 1, "Choose", null, delegate(List<InquiryElement> sel)
		{
			try
			{
				Pick pick = list[(int)sel[0].Identifier];
				if (pick.Do != null)
				{
					Later.Run(pick.Do);
				}
			}
			catch (Exception ex)
			{
				Cfg.Log("choice '" + title + "': " + ex);
			}
		}, null, string.Empty), pauseGameActiveState: true, prioritize: true);
	}

	public static void Tell(string key, int priority, string title, string text, string button = "Ride on", Action after = null, double validHours = 48.0)
	{
		Scheduler.Offer(key, priority, delegate
		{
			InformationManager.ShowInquiry(new InquiryData(title, text, isAffirmativeOptionShown: true, isNegativeOptionShown: false, button, null, after, null, string.Empty), pauseGameActiveState: true, prioritize: true);
		}, validHours);
	}

	public static void TellNow(string title, string text, string button = "Ride on", Action after = null)
	{
		Scheduler.Now_(delegate
		{
			InformationManager.ShowInquiry(new InquiryData(title, text, isAffirmativeOptionShown: true, isNegativeOptionShown: false, button, null, after, null, string.Empty), pauseGameActiveState: true, prioritize: true);
		});
	}

	public static void YesNo(string key, int priority, string title, string text, string yes, string no, Action onYes, Action onNo = null, double validHours = 24.0)
	{
		Scheduler.Offer(key, priority, delegate
		{
			InformationManager.ShowInquiry(new InquiryData(title, text, isAffirmativeOptionShown: true, isNegativeOptionShown: true, yes, no, delegate
			{
				if (onYes != null)
				{
					Later.Run(onYes);
				}
			}, delegate
			{
				if (onNo != null)
				{
					Later.Run(onNo);
				}
			}, string.Empty), pauseGameActiveState: true, prioritize: true);
		}, validHours);
	}

	public static void Quick(string text, Hero who = null)
	{
		try
		{
			MBInformationManager.AddQuickInformation(new TextObject("{=!}" + text), 3500, who?.CharacterObject, null, string.Empty);
		}
		catch
		{
			Cfg.Say(text);
		}
	}

	public static void LeaveMapEncounter()
	{
		try
		{
			if (PlayerEncounter.Current != null && !PlayerEncounter.InsideSettlement && Settlement.CurrentSettlement == null)
			{
				PlayerEncounter.LeaveEncounter = true;
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("leave encounter: " + ex.Message);
		}
	}
}
