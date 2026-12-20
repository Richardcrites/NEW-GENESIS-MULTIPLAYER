using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace WesterosKings;

// Spoils of the saddle: a horse you take from the enemy in a field battle is yours to keep -
// if you are still riding it when the battle ends, or if you won and it is alive on the field.
// It comes with its saddle and barding unless that is switched off.
public class SpoilsLogic : MissionLogic
{
	private sealed class Horse
	{
		public Team Team;
		public EquipmentElement Steed;
		public EquipmentElement Harness;
	}

	// Every mount that came into the battle under a rider: whose side it was on, and its gear.
	private readonly Dictionary<Agent, Horse> _horses = new Dictionary<Agent, Horse>();

	// Enemy horses you have ridden.
	private readonly HashSet<Agent> _taken = new HashSet<Agent>();

	private bool _done;

	public override void OnAgentBuild(Agent agent, Banner banner)
	{
		try
		{
			if (agent == null || agent.IsMount || !agent.HasMount || agent.MountAgent == null)
			{
				return;
			}
			Equipment eq = agent.SpawnEquipment;
			_horses[agent.MountAgent] = new Horse
			{
				Team = agent.Team,
				Steed = (eq != null) ? eq[EquipmentIndex.Horse] : EquipmentElement.Invalid,
				Harness = (eq != null) ? eq[EquipmentIndex.HorseHarness] : EquipmentElement.Invalid
			};
		}
		catch
		{
		}
	}

	public override void OnAgentMount(Agent agent)
	{
		try
		{
			if (!Cfg.S.KeepStolenHorses || agent == null || Agent.Main == null)
			{
				return;
			}
			// The game may name the rider or the horse.
			Agent m = (agent == Agent.Main) ? agent.MountAgent : ((agent.IsMount && agent.RiderAgent == Agent.Main) ? agent : null);
			if (m == null)
			{
				return;
			}
			agent = Agent.Main;
			if (_horses.TryGetValue(m, out Horse h))
			{
				if (h.Team == null || agent.Team == null || !h.Team.IsEnemyOf(agent.Team))
				{
					return;
				}
			}
			if (_taken.Add(m))
			{
				Cfg.Log("spoils: you take " + Name(Steed(m)) + " in battle.");
			}
		}
		catch
		{
		}
	}

	private EquipmentElement Steed(Agent m)
	{
		if (_horses.TryGetValue(m, out Horse h) && !h.Steed.IsEmpty)
		{
			return h.Steed;
		}
		try
		{
			return m.SpawnEquipment?[EquipmentIndex.Horse] ?? EquipmentElement.Invalid;
		}
		catch
		{
			return EquipmentElement.Invalid;
		}
	}

	private EquipmentElement Harness(Agent m)
	{
		if (_horses.TryGetValue(m, out Horse h))
		{
			return h.Harness;
		}
		try
		{
			return m.SpawnEquipment?[EquipmentIndex.HorseHarness] ?? EquipmentElement.Invalid;
		}
		catch
		{
			return EquipmentElement.Invalid;
		}
	}

	private static string Name(EquipmentElement e)
	{
		return e.IsEmpty ? "a horse" : e.GetModifiedItemName()?.ToString();
	}

	public override void OnEndMissionInternal()
	{
		base.OnEndMissionInternal();
		try
		{
			Settle();
		}
		catch (Exception ex)
		{
			Cfg.Log("spoils: " + ex.Message);
		}
	}

	private void Settle()
	{
		if (_done || _taken.Count == 0 || MapEvent.PlayerMapEvent == null || MobileParty.MainParty == null)
		{
			return;
		}
		_done = true;
		Agent me = Agent.Main;
		bool won = false;
		try
		{
			won = base.Mission?.MissionResult?.PlayerVictory ?? false;
		}
		catch
		{
		}
		foreach (Agent m in _taken)
		{
			bool alive = m.IsActive() && m.Health > 0f;
			bool riding = me != null && me.IsActive() && m.RiderAgent == me;
			if (!alive || (!riding && !(won && m.RiderAgent == null)))
			{
				continue;
			}
			EquipmentElement steed = Steed(m);
			if (steed.IsEmpty)
			{
				continue;
			}
			MobileParty.MainParty.ItemRoster.AddToCounts(steed, 1);
			string what = Name(steed);
			EquipmentElement harness = Harness(m);
			if (Cfg.S.StolenHorseHarness && !harness.IsEmpty)
			{
				MobileParty.MainParty.ItemRoster.AddToCounts(harness, 1);
				what = what + ", with " + Name(harness);
			}
			Cfg.Say("Spoils of the saddle: you keep " + what + ", taken from the enemy in battle.");
			Cfg.Log("spoils: kept " + what + (riding ? " (ridden off the field)" : " (left on a field you won)"));
		}
	}
}
