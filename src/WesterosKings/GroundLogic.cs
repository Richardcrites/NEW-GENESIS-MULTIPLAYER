using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.AgentOrigins;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace WesterosKings;

public class GroundLogic : MissionLogic
{
	private readonly string _what;

	private readonly string _walls;

	private readonly Action<Mission> _then;

	private float _t;

	private bool _done;

	private bool _ready;

	public GroundLogic(string what, string walls, Action<Mission> then)
	{
		_what = what;
		_walls = walls;
		_then = then;
	}

	private float Terrain(Vec2 p)
	{
		try
		{
			return base.Mission.Scene.GetTerrainHeight(p);
		}
		catch
		{
			return 0f;
		}
	}

	private float GroundAt(Vec2 p)
	{
		float num = Terrain(p);
		try
		{
			return base.Mission.Scene.GetGroundHeightAtPosition(new Vec3(p.x, p.y, num + 1.5f));
		}
		catch
		{
			return num;
		}
	}

	public override void AfterStart()
	{
		base.AfterStart();
		try
		{
			try
			{
				base.Mission.SetMissionMode(MissionMode.StartUp, atStart: true);
			}
			catch
			{
			}
			Clan playerClan = Clan.PlayerClan;
			Team team = base.Mission.Teams.Add(BattleSideEnum.Defender, (uint)(((int?)playerClan?.Color) ?? (-7706054)), (uint)(((int?)playerClan?.Color2) ?? (-12965350)), playerClan?.Banner);
			base.Mission.PlayerTeam = team;
			Vec2 vec = Vec2.Zero;
			int num = 0;
			try
			{
				foreach (KeyValuePair<string, ICollection<Vec2>> boundary in base.Mission.Boundaries)
				{
					foreach (Vec2 item in boundary.Value)
					{
						vec += item;
						num++;
					}
				}
			}
			catch
			{
			}
			if (num > 0)
			{
				vec *= 1f / (float)num;
			}
			else
			{
				base.Mission.Scene.GetSceneLimits(out var min, out var max);
				vec = new Vec2((min.x + max.x) / 2f, (min.y + max.y) / 2f);
			}
			float num2 = MBRandom.RandomFloat * 6.28f;
			Vec2 direction = new Vec2((float)Math.Cos(num2), (float)Math.Sin(num2));
			Hero mainHero = Hero.MainHero;
			Vec3 position = new Vec3(vec.x, vec.y, GroundAt(vec));
			AgentBuildData agentBuildData = new AgentBuildData(CharacterObject.PlayerCharacter).TroopOrigin(new SimpleAgentOrigin(CharacterObject.PlayerCharacter)).Team(team).InitialPosition(in position)
				.InitialDirection(in direction)
				.Controller(AgentControllerType.Player)
				.NoHorses(noHorses: true)
				.Equipment(mainHero.BattleEquipment)
				.CivilianEquipment(civilianEquipment: false);
			Agent agent = base.Mission.SpawnAgent(agentBuildData, false, (Equipment)null, (ItemObject)null);
			if (base.Mission.MainAgent == null && agent != null)
			{
				base.Mission.MainAgent = agent;
			}
			Vec2 vec2 = new Vec2(direction.y, 0f - direction.x);
			Place(vec - direction * 4f + vec2 * 3f, direction, "weapon_rack_a", "weapon_rack_vlandia_a");
			Place(vec - direction * 4.5f - vec2 * 3f, direction, "bd_barrel_a");
			_ready = true;
			Cfg.Say((_walls == null) ? "Open ground, out of anyone's way. Hold Tab to go back." : ("You go out to the practice ground beyond the walls of " + _walls + " - out here, nobody calls the guard. Hold Tab to go back."));
		}
		catch (Exception ex)
		{
			Cfg.Log("ground: " + ex);
		}
	}

	private void Place(Vec2 at, Vec2 face, params string[] names)
	{
		foreach (string text in names)
		{
			try
			{
				MatrixFrame identity = MatrixFrame.Identity;
				identity.rotation.RotateAboutUp((float)Math.Atan2(0f - face.x, face.y));
				identity.origin = new Vec3(at.x, at.y, Terrain(at) - 0.05f);
				if (GameEntity.Instantiate(base.Mission.Scene, text, identity, true) != null)
				{
					break;
				}
			}
			catch
			{
			}
		}
	}

	public override void OnMissionTick(float dt)
	{
		if (!_ready || _done || (_t += dt) < 0.5f)
		{
			return;
		}
		_done = true;
		try
		{
			if (_then != null)
			{
				_then(base.Mission);
			}
		}
		catch (Exception ex)
		{
			Cfg.Log(_what + " on the ground: " + ex.Message);
		}
	}
}
