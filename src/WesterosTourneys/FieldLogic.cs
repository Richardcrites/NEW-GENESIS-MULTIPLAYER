using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.AgentOrigins;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace Tourneys;

public abstract class FieldLogic : MissionLogic
{
	protected Vec2 C;

	protected Vec2 F;

	protected Vec2 R;

	protected float Terrain(Vec2 p)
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

	protected float GroundAt(Vec2 p)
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

	protected Vec3 At(Vec2 p)
	{
		return new Vec3(p.x, p.y, GroundAt(p));
	}

	protected void Lay()
	{
		Vec2 c = Vec2.Zero;
		int num = 0;
		try
		{
			foreach (KeyValuePair<string, ICollection<Vec2>> boundary in base.Mission.Boundaries)
			{
				foreach (Vec2 item in boundary.Value)
				{
					c += item;
					num++;
				}
			}
		}
		catch
		{
		}
		if (num > 0)
		{
			c *= 1f / (float)num;
		}
		else
		{
			base.Mission.Scene.GetSceneLimits(out var min, out var max);
			c = new Vec2((min.x + max.x) / 2f, (min.y + max.y) / 2f);
		}
		C = c;
		float num2 = MBRandom.RandomFloat * 6.28f;
		F = new Vec2((float)Math.Cos(num2), (float)Math.Sin(num2));
		R = new Vec2(F.y, 0f - F.x);
	}

	protected Agent Spawn(CharacterObject ch, Equipment eq, Team team, Vec2 at, Vec2 face, bool player, bool horse)
	{
		Vec3 position = At(at);
		Vec2 direction = face;
		AgentBuildData agentBuildData = new AgentBuildData(ch).TroopOrigin(new SimpleAgentOrigin(ch)).Team(team).InitialPosition(in position)
			.InitialDirection(in direction)
			.Controller((!player) ? AgentControllerType.AI : AgentControllerType.Player)
			.NoHorses(!horse)
			.Equipment(eq)
			.CivilianEquipment(civilianEquipment: false);
		Agent agent = base.Mission.SpawnAgent(agentBuildData);
		if (player && base.Mission.MainAgent == null && agent != null)
		{
			base.Mission.MainAgent = agent;
		}
		Mortal(agent, mortal: false);
		return agent;
	}

	protected static void Mortal(Agent a, bool mortal)
	{
		if (a == null)
		{
			return;
		}
		try
		{
			a.SetMortalityState((!mortal) ? Agent.MortalityState.Immortal : Agent.MortalityState.Mortal);
			if (a.MountAgent != null)
			{
				a.MountAgent.SetMortalityState((!mortal) ? Agent.MortalityState.Immortal : Agent.MortalityState.Mortal);
			}
		}
		catch
		{
		}
	}

	protected static void Heal(Agent a)
	{
		try
		{
			if (a != null && a.IsActive())
			{
				a.Health = a.HealthLimit;
				if (a.MountAgent != null)
				{
					a.MountAgent.Health = a.MountAgent.HealthLimit;
				}
			}
		}
		catch
		{
		}
	}

	protected static void Put(Agent a, Vec3 p)
	{
		try
		{
			if (a != null && a.IsActive())
			{
				if (a.MountAgent != null)
				{
					a.MountAgent.TeleportToPosition(p);
				}
				else
				{
					a.TeleportToPosition(p);
				}
			}
		}
		catch
		{
		}
	}

	protected static void Say(string t)
	{
		Cfg.Say(t);
	}
}
