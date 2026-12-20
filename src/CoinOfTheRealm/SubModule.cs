using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace Coin;

public class SubModule : MBSubModuleBase
{
	public const string Version = "1.3.0";

	private static bool _installed;

	protected override void OnSubModuleLoad()
	{
		base.OnSubModuleLoad();
		Cfg.Load();
		Cfg.Log("Coin of the Realm " + Version + " loaded.");
		Harmony h = new Harmony("coinoftherealm");
		Patches.Install(h);
		Prices.Patch(h);
		Pay.Init(h);
	}

	protected override void OnBeforeInitialModuleScreenSetAsRoot()
	{
		base.OnBeforeInitialModuleScreenSetAsRoot();
		if (!_installed)
		{
			_installed = true;
			Mcm.Register();
		}
		Sprites.Apply();
	}

	protected override void OnGameStart(Game game, IGameStarter starter)
	{
		base.OnGameStart(game, starter);
		Sprites.Apply();
		if (game.GameType is Campaign && starter is CampaignGameStarter cs)
		{
			cs.AddBehavior(new PriceBehavior());
		}
	}
}
