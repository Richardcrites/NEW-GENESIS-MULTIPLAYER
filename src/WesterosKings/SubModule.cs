using System;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace WesterosKings;

public class SubModule : MBSubModuleBase
{
	public const string Version = "2.10.17";

	private static bool _installed;

	protected override void OnSubModuleLoad()
	{
		base.OnSubModuleLoad();
		Cfg.Load();
		Cfg.Log("Westeros Kings " + Version + " loaded.");
		HorseCoats.Patch(new Harmony("westeroskings.horsecoats"));
	}

	protected override void OnBeforeInitialModuleScreenSetAsRoot()
	{
		base.OnBeforeInitialModuleScreenSetAsRoot();
		if (_installed)
		{
			return;
		}
		_installed = true;
		Mods.Detect();
		try
		{
			Mcm.Register();
		}
		catch (Exception ex)
		{
			Cfg.Log("mod options: " + ex.Message);
		}
		try
		{
			MasterStrikesGuard.Patch(new Harmony("westeroskings.masterstrikes"));
		}
		catch (Exception ex2)
		{
			Cfg.Log("MasterStrikes guard: " + ex2.Message);
		}
	}

	protected override void OnGameStart(Game game, IGameStarter gs)
	{
		base.OnGameStart(game, gs);
		if (gs is CampaignGameStarter campaignGameStarter)
		{
			campaignGameStarter.AddBehavior(new CharacterCreationHook());
			campaignGameStarter.AddBehavior(new WkBehavior());
		}
	}

	protected override void OnApplicationTick(float dt)
	{
		base.OnApplicationTick(dt);
		Later.Tick(dt);
		if (Campaign.Current == null)
		{
			return;
		}
		try
		{
			Scheduler.Tick(dt);
		}
		catch (Exception ex)
		{
			Cfg.Log("scheduler: " + ex.Message);
		}
		try
		{
			Journal.Tick();
		}
		catch (Exception ex2)
		{
			Cfg.Log("journal: " + ex2.Message);
		}
		try
		{
			Aii.Tick(dt);
		}
		catch (Exception ex3)
		{
			Cfg.Log("AI Influence tick: " + ex3.Message);
		}
		foreach (WkSystem system in WkBehavior.Systems)
		{
			try
			{
				system.Tick(dt);
			}
			catch (Exception ex4)
			{
				Cfg.Log(system.Name + " tick: " + ex4.Message);
			}
		}
	}

	public override void OnMissionBehaviorInitialize(Mission mission)
	{
		base.OnMissionBehaviorInitialize(mission);
		if (Campaign.Current == null)
		{
			return;
		}
		try
		{
			mission?.AddMissionBehavior(new SpoilsLogic());
			mission?.AddMissionBehavior(new WhistleLogic());
		}
		catch (Exception ex0)
		{
			Cfg.Log("spoils: " + ex0.Message);
		}
		foreach (WkSystem system in WkBehavior.Systems)
		{
			try
			{
				system.OnMission(mission);
			}
			catch (Exception ex)
			{
				Cfg.Log(system.Name + " mission: " + ex.Message);
			}
		}
	}
}
