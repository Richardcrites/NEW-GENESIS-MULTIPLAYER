using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace WesterosTrades;

public class SubModule : MBSubModuleBase
{
	public const string Version = "1.0.4";

	private static bool _installed;

	protected override void OnSubModuleLoad()
	{
		base.OnSubModuleLoad();
		Cfg.Load();
		Data.Load();
		Cfg.Log("Westeros Trades 1.0.2 loaded.");
	}

	protected override void OnBeforeInitialModuleScreenSetAsRoot()
	{
		base.OnBeforeInitialModuleScreenSetAsRoot();
		if (!_installed)
		{
			_installed = true;
			Mcm.Register();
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
				campaignGameStarter.AddBehavior(new Traders());
			}
		}
	}

	protected override void OnApplicationTick(float dt)
	{
		base.OnApplicationTick(dt);
		Traders.Pump();
	}

	public override void OnMissionBehaviorInitialize(Mission mission)
	{
		base.OnMissionBehaviorInitialize(mission);
		try
		{
			if (Campaign.Current != null && Traders.I != null)
			{
				Settlement currentSettlement = Settlement.CurrentSettlement;
				if (currentSettlement != null && Data.Places.ContainsKey(currentSettlement.StringId))
				{
					mission.AddMissionBehavior(new TradeLogic());
				}
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("mission: " + ex.Message);
		}
	}
}
