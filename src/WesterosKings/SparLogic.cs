using System;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace WesterosKings;

public class SparLogic : MissionLogic
{
	public static int LastHitsLanded;

	public static int LastHitsTaken;

	public static bool LastWon;

	public static bool LastHappened;

	private readonly Hero _knight;

	private float _t;

	private int _phase;

	private Agent _k;

	private Agent _me;

	private Team _ta;

	private Team _tb;

	private Team _myTeam;

	private Team _hisTeam;

	private float _kMax;

	private float _meMax;

	private float _kLost;

	private float _meLost;

	private const float Reserve = 2000f;

	private float _kPrev;

	private float _mePrev;

	public bool Running => _phase == 1;

	private string Addr
	{
		get
		{
			try
			{
				return (!Squire.I.IsMentor(_knight)) ? "ser" : "squire";
			}
			catch
			{
				return "ser";
			}
		}
	}

	public SparLogic(Hero knight)
	{
		_knight = knight;
		LastHitsLanded = (LastHitsTaken = 0);
		LastWon = false;
		LastHappened = false;
	}

	public override void OnMissionTick(float dt)
	{
		_t += dt;
		try
		{
			if (_phase == 0 && _t > 8f)
			{
				Begin();
			}
			else
			{
				if (_phase != 1)
				{
					return;
				}
				if (_k == null || !_k.IsActive() || _me == null || !_me.IsActive())
				{
					End("The bout is broken off.");
					return;
				}
				Watch();
				if (_meLost >= _meMax * 0.6f)
				{
					End(string.Concat(_knight.Name, " stops, blade lowered. \"Yield. You're dead twice over, ", (!(Addr == "squire")) ? "ser." : "squire - again tomorrow.", "\""));
				}
				else if (_kLost >= _kMax * 0.5f)
				{
					LastWon = true;
					End(string.Concat(_knight.Name, " steps back, breathing hard, and laughs. \"Enough! You'd have had me. Well struck.\""));
				}
				else if (_t > 120f)
				{
					End(string.Concat(_knight.Name, " calls it. \"That'll do. You'll feel that in the morning.\""));
				}
				else if (_k.GetTargetAgent() != _me)
				{
					try
					{
						_k.SetTargetAgent(_me);
						return;
					}
					catch
					{
						return;
					}
				}
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("spar: " + ex.Message);
			End(null);
		}
	}

	private void Begin()
	{
		_phase = 2;
		_me = base.Mission.MainAgent;
		_k = ((_knight == null) ? null : base.Mission.Agents.FirstOrDefault((Agent a) => a.IsHuman && a.IsActive() && a.Character == _knight.CharacterObject));
		if (_me == null || _k == null)
		{
			Cfg.Log("Spar: " + ((_k != null) ? "you" : "knight") + " not in the scene.");
			return;
		}
		if (_me.HasMount || _k.HasMount)
		{
			Cfg.Say(string.Concat("(Spar on foot: dismount to cross swords with ", _knight.Name, ".)"));
		}
		_myTeam = _me.Team;
		_hisTeam = _k.Team;
		_ta = base.Mission.Teams.Add(BattleSideEnum.Defender, 4282019493u, uint.MaxValue, null, isPlayerGeneral: false, isPlayerSergeant: false, isSettingRelations: false);
		_tb = base.Mission.Teams.Add(BattleSideEnum.Attacker, 4289018426u, uint.MaxValue, null, isPlayerGeneral: false, isPlayerSergeant: false, isSettingRelations: false);
		_ta.SetIsEnemyOf(_tb, isEnemyOf: true);
		_kMax = _k.HealthLimit;
		_meMax = _me.HealthLimit;
		_k.HealthLimit = _kMax + 2000f;
		_k.Health = _k.HealthLimit;
		_me.HealthLimit = _meMax + 2000f;
		_me.Health = _me.HealthLimit;
		_me.SetTeam(_ta, sync: true);
		_k.SetTeam(_tb, sync: true);
		_k.SetWatchState(Agent.WatchState.Alarmed);
		_k.SetAutomaticTargetSelection(enable: false);
		_k.SetTargetAgent(_me);
		_kPrev = _k.Health;
		_mePrev = _me.Health;
		_phase = 1;
		_t = 0f;
		LastHappened = true;
		Show(string.Concat(_knight.Name, " draws and comes at you. ", (!(Addr == "squire")) ? "\"On guard, ser. Let's see if the stories are true.\"" : "\"On guard, squire. Show me what you've learned.\""));
		Cfg.Log("Spar begun with " + _knight.Name);
	}

	private void Watch()
	{
		float health = _k.Health;
		float health2 = _me.Health;
		if (health < _kPrev - 0.5f)
		{
			_kLost += _kPrev - health;
			LastHitsLanded++;
		}
		if (health2 < _mePrev - 0.5f)
		{
			_meLost += _mePrev - health2;
			LastHitsTaken++;
		}
		_kPrev = health;
		_mePrev = health2;
	}

	private void End(string line)
	{
		if (_phase != 1)
		{
			_phase = 2;
			return;
		}
		_phase = 2;
		try
		{
			if (_k != null && _k.IsActive())
			{
				_k.SetTeam(_hisTeam, sync: true);
				_k.HealthLimit = _kMax;
				_k.Health = Math.Max(1f, _kMax - Math.Min(_kLost, _kMax * 0.3f));
				_k.SetAutomaticTargetSelection(enable: true);
				_k.SetWatchState(Agent.WatchState.Patrolling);
			}
			if (_me != null && _me.IsActive())
			{
				_me.SetTeam(_myTeam, sync: true);
				_me.HealthLimit = _meMax;
				_me.Health = Math.Max(1f, _meMax - Math.Min(_meLost, _meMax * 0.3f));
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("spar end: " + ex.Message);
		}
		if (line != null)
		{
			Show(line);
		}
		Show("Blows landed: " + LastHitsLanded + ", taken: " + LastHitsTaken + ".");
		Cfg.Log("Spar ended: landed " + LastHitsLanded + ", taken " + LastHitsTaken + ((!LastWon) ? string.Empty : ", you won"));
	}

	protected override void OnEndMission()
	{
		base.OnEndMission();
		if (_phase == 1)
		{
			End(null);
		}
	}

	private void Show(string text)
	{
		try
		{
			MBInformationManager.AddQuickInformation(new TextObject("{=!}" + text), 3000, (_knight == null) ? null : _knight.CharacterObject, null, string.Empty);
		}
		catch
		{
			Cfg.Say(text);
		}
	}
}
