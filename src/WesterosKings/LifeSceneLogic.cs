using System;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.AgentOrigins;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace WesterosKings;

public class LifeSceneLogic : MissionLogic
{
	private LifeScene _e;

	private float _t;

	private int _phase;

	private Agent _who;

	public override void OnMissionTick(float dt)
	{
		try
		{
			_t += dt;
			if (_phase == 0 && _t > 4f)
			{
				Stage();
			}
			else
			{
				if (_phase != 1)
				{
					return;
				}
				if (_e.Done)
				{
					_phase = 2;
					return;
				}
				if (_who != null && _who.IsActive() && base.Mission.MainAgent != null && _who.Position.Distance(base.Mission.MainAgent.Position) > 4f && _t < 30f)
				{
					try
					{
						WorldPosition position = new WorldPosition(base.Mission.Scene, UIntPtr.Zero, base.Mission.MainAgent.Position, hasValidZ: false);
						_who.SetScriptedPosition(ref position, addHumanLikeDelay: false);
					}
					catch
					{
					}
				}
				if (_t > (float)Cfg.S.LifeSceneSeconds)
				{
					_phase = 2;
					Cfg.Say("(Decide how it ends.)");
					LifeScene e = _e;
					e.Done = true;
					Later.Run(e.Fallback);
				}
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("life scene: " + ex.Message);
			_phase = 2;
		}
	}

	private void Stage()
	{
		_phase = 2;
		_e = LifeScene.Current;
		Agent mainAgent = base.Mission.MainAgent;
		Hero h = ((_e == null) ? null : _e.Hero);
		if (_e == null || _e.Staged || mainAgent == null || h == null)
		{
			return;
		}
		_e.Staged = true;
		_phase = 1;
		_t = 0f;
		_who = base.Mission.Agents.FirstOrDefault((Agent a) => a.IsActive() && a.Character == h.CharacterObject);
		if (_who == null)
		{
			try
			{
				Vec3 vec = mainAgent.LookDirection;
				vec.z = 0f;
				if (vec.Length < 0.1f)
				{
					vec = new Vec3(0f, 1f);
				}
				vec.Normalize();
				Vec3 position = mainAgent.Position + vec * 2.5f;
				try
				{
					position.z = base.Mission.Scene.GetGroundHeightAtPosition(position);
				}
				catch
				{
				}
				Vec2 direction = (-vec).AsVec2;
				direction.Normalize();
				bool flag = _e.Where != "camp";
				AgentBuildData agentBuildData = new AgentBuildData(h.CharacterObject).TroopOrigin(new SimpleAgentOrigin(h.CharacterObject)).InitialPosition(in position).InitialDirection(in direction)
					.NoHorses(noHorses: true)
					.Equipment((!flag) ? h.BattleEquipment : h.CivilianEquipment)
					.CivilianEquipment(flag);
				if (mainAgent.Team != null)
				{
					agentBuildData = agentBuildData.Team(mainAgent.Team);
				}
				_who = base.Mission.SpawnAgent(agentBuildData, false, (Equipment)null, (ItemObject)null);
			}
			catch (Exception ex)
			{
				Cfg.Log("life spawn: " + ex.Message);
			}
		}
		if (_who != null)
		{
			try
			{
				_who.SetLookAgent(mainAgent);
			}
			catch
			{
			}
		}
		bool flag2 = Aii.Approach(h, _e.Situation);
		Cfg.Log(string.Concat("Life scene ", _e.Id, " with ", h.Name, ": ", (!flag2) ? "refused - written choices" : "speaking"));
		if (!flag2)
		{
			LifeScene e = _e;
			e.Done = true;
			_phase = 2;
			Later.Run(e.Fallback);
		}
		else
		{
			Quick(string.Concat(h.Name, " comes to you. (Alt+T to answer.)"));
		}
	}

	protected override void OnEndMission()
	{
		base.OnEndMission();
		try
		{
			LifeScene e = _e;
			if (e != null && e.Staged && !e.Done)
			{
				e.Done = true;
				Later.Run(e.Fallback);
			}
			if (LifeScene.Current == e)
			{
				LifeScene.Current = null;
			}
		}
		catch
		{
		}
	}

	private static void Quick(string text)
	{
		try
		{
			MBInformationManager.AddQuickInformation(new TextObject("{=!}" + text), 3000, null, null, string.Empty);
		}
		catch
		{
			Cfg.Say(text);
		}
	}
}
