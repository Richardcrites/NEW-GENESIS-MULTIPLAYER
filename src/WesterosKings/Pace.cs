using System;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace WesterosKings;

internal static class Pace
{
	public static void Inquiry(InquiryData d, bool pause = false, bool prior = false)
	{
		if (Scheduler.Ambient)
		{
			Scheduler.Offer("p_" + Guid.NewGuid(), 1, delegate
			{
				InformationManager.ShowInquiry(d, pauseGameActiveState: true, prior);
			}, 36.0);
		}
		else
		{
			InformationManager.ShowInquiry(d, pause, prior);
		}
	}

	public static void Multi(MultiSelectionInquiryData d, bool pause = false, bool prior = false)
	{
		if (Scheduler.Ambient)
		{
			Scheduler.Offer("p_" + Guid.NewGuid(), 1, delegate
			{
				MBInformationManager.ShowMultiSelectionInquiry(d, pauseGameActiveState: true, prior);
			}, 36.0);
		}
		else
		{
			MBInformationManager.ShowMultiSelectionInquiry(d, pause, prior);
		}
	}
}
