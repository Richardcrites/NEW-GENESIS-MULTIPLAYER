using System;
using TaleWorlds.Engine;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace WesterosKings;

// Whistle for your horse: on foot in a fight, press the key and the last horse you rode comes
// running to you, if it is alive and no one else has it.
public class WhistleLogic : MissionLogic
{
	private Agent _horse;

	private bool _coming;

	private float _since;

	private float _cool;

	private float _push;

	public override void OnAgentMount(Agent agent)
	{
		try
		{
			Agent main = Agent.Main;
			if (main == null || agent == null)
			{
				return;
			}
			Agent m = (agent == main) ? agent.MountAgent : ((agent.IsMount && agent.RiderAgent == main) ? agent : null);
			if (m != null)
			{
				_horse = m;
				Arrived(silent: true);
			}
		}
		catch
		{
		}
	}

	public override void OnMissionTick(float dt)
	{
		try
		{
			Tick(dt);
		}
		catch (Exception ex)
		{
			Cfg.Log("whistle: " + ex.Message);
			_coming = false;
		}
	}

	private void Tick(float dt)
	{
		Agent me = Agent.Main;
		if (!Cfg.S.Whistle || me == null || !me.IsActive())
		{
			return;
		}
		if (me.MountAgent != null)
		{
			_horse = me.MountAgent;
			if (_coming)
			{
				Arrived(silent: true);
			}
			return;
		}
		_cool -= dt;
		if (_coming)
		{
			Follow(me, dt);
		}
		if (_cool <= 0f && Enum.TryParse<InputKey>((Cfg.S.WhistleKey ?? "H").Trim(), ignoreCase: true, out var key) && key != InputKey.Invalid && Input.IsKeyReleased(key))
		{
			_cool = 2f;
			Whistle(me);
		}
	}

	private void Whistle(Agent me)
	{
		if (_horse == null)
		{
			Cfg.Say("You whistle, but you brought no horse to this fight.");
			return;
		}
		if (!_horse.IsActive() || _horse.Health <= 0f)
		{
			Cfg.Say("You whistle - but your horse is down.");
			return;
		}
		if (_horse.RiderAgent != null && _horse.RiderAgent != me)
		{
			Cfg.Say("You whistle, but someone else is in your saddle.");
			return;
		}
		WorldPosition wp = me.GetWorldPosition();
		_horse.SetScriptedPosition(ref wp, addHumanLikeDelay: false);
		_coming = true;
		_since = 0f;
		_push = 1f;
		Cfg.Say("You whistle. Your horse is on the way.");
	}

	// Keep it coming to where you are now; it stops beside you, or gives up after half a minute.
	private void Follow(Agent me, float dt)
	{
		if (_horse == null || !_horse.IsActive() || _horse.Health <= 0f || (_horse.RiderAgent != null && _horse.RiderAgent != me))
		{
			_coming = false;
			return;
		}
		_since += dt;
		float d = _horse.Position.Distance(me.Position);
		if (d < 3f)
		{
			Arrived(silent: false);
			return;
		}
		if (_since > 30f)
		{
			Arrived(silent: true);
			Cfg.Say("Your horse won't come through this - go to it.");
			return;
		}
		if ((_push -= dt) <= 0f)
		{
			_push = 1f;
			WorldPosition wp = me.GetWorldPosition();
			_horse.SetScriptedPosition(ref wp, addHumanLikeDelay: false);
		}
	}

	private void Arrived(bool silent)
	{
		if (!_coming)
		{
			return;
		}
		_coming = false;
		try
		{
			_horse?.DisableScriptedMovement();
		}
		catch
		{
		}
		if (!silent)
		{
			Cfg.Say("Your horse is here.");
		}
	}
}
