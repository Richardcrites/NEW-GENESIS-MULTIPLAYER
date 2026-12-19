using System;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace BookTime;

public class SubModule : MBSubModuleBase
{
	public const string Version = "2.1.3";

	internal static Harmony H;

	private static bool _installed;

	protected override void OnSubModuleLoad()
	{
		base.OnSubModuleLoad();
		Cfg.Load();
		try
		{
			H = new Harmony("booktime.rot");
			H.PatchAll(typeof(SubModule).Assembly);
			Cfg.Log("Book Time " + Version + " loaded.");
		}
		catch (Exception ex)
		{
			Cfg.Log("harmony: " + ex);
		}
	}

	protected override void OnBeforeInitialModuleScreenSetAsRoot()
	{
		base.OnBeforeInitialModuleScreenSetAsRoot();
		if (!_installed)
		{
			_installed = true;
			Mcm.Register();
			if (H != null)
			{
				Convivium.PatchInvite(H);
			}
		}
	}

	protected override void OnGameStart(Game game, IGameStarter starter)
	{
		base.OnGameStart(game, starter);
		if (game.GameType is Campaign)
		{
			object obj = starter as CampaignGameStarter;
			CampaignGameStarter campaignGameStarter = default(CampaignGameStarter);
			if (obj != null)
			{
				campaignGameStarter = (CampaignGameStarter)obj;
				obj = campaignGameStarter;
			}
			if (obj != null)
			{
				BookCalendar.ResetOffset();
				campaignGameStarter.AddBehavior(new TravelBehavior());
			}
		}
	}
}
