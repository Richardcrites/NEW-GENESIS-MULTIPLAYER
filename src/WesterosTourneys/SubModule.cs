using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace Tourneys;

public class SubModule : MBSubModuleBase
{
	public const string Version = "1.0.1";

	private static bool _installed;

	protected override void OnSubModuleLoad()
	{
		base.OnSubModuleLoad();
		Cfg.Load();
		Cfg.Log("Westeros Tourneys " + Version + " loaded.");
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
				campaignGameStarter.AddBehavior(new TourneyBehavior());
			}
		}
	}

	protected override void OnApplicationTick(float dt)
	{
		base.OnApplicationTick(dt);
		TourneyBehavior.Pump();
	}
}
