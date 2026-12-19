using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace WesterosKings;

public class LessonLogic : MissionLogic
{
	private readonly Hero _knight;

	private float _t;

	private float _start;

	private int _phase;

	private Agent _k;

	private Agent _me;

	private Team _myTeam;

	private Team _hisTeam;

	private float _kMax;

	private float _meMax;

	private float _kLost;

	private float _meLost;

	private float _kPrev;

	private float _mePrev;

	private int _landed;

	private int _taken;

	private bool _won;

	private const float Reserve = 2000f;

	private const float HitWeight = 3f;

	private readonly Dictionary<SkillObject, float> _use = new Dictionary<SkillObject, float>();

	public LessonLogic(Hero k)
	{
		_knight = k;
	}

	public override void AfterStart()
	{
		_start = base.Mission.CurrentTime;
	}

	public override void OnMissionTick(float dt)
	{
		_t += dt;
		try
		{
			if (_phase == 0 && _t > 6f)
			{
				_k = SceneCast.Bring(_knight, 4f);
				if (_t > 8f || _k != null)
				{
					Begin();
				}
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
				SkillObject held = HeldSkill(_me);
				Use(held, dt);
				float health = _k.Health;
				float health2 = _me.Health;
				if (health < _kPrev - 0.5f)
				{
					_kLost += _kPrev - health;
					_landed++;
					Use(held, HitWeight);
				}
				if (health2 < _mePrev - 0.5f)
				{
					_meLost += _mePrev - health2;
					_taken++;
				}
				_kPrev = health;
				_mePrev = health2;
				if (_meLost >= _meMax * 0.6f)
				{
					End(string.Concat(_knight.Name, " lowers his blade. \"Yield. You're dead twice over, squire - again tomorrow.\""));
				}
				else if (_kLost >= _kMax * 0.5f)
				{
					_won = true;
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
			Cfg.Log("lesson: " + ex.Message);
			End(null);
		}
	}

	private void Use(SkillObject s, float w)
	{
		if (s != null)
		{
			_use.TryGetValue(s, out float v);
			_use[s] = v + w;
		}
	}

	internal static SkillObject HeldSkill(Agent a)
	{
		try
		{
			if (a == null || !a.IsActive())
			{
				return null;
			}
			EquipmentIndex i = a.GetPrimaryWieldedItemIndex();
			if (i < EquipmentIndex.WeaponItemBeginSlot || i > EquipmentIndex.Weapon3)
			{
				return null;
			}
			SkillObject s = a.Equipment[i].CurrentUsageItem?.RelevantSkill;
			return (s == DefaultSkills.OneHanded || s == DefaultSkills.TwoHanded || s == DefaultSkills.Polearm) ? s : null;
		}
		catch
		{
			return null;
		}
	}

	private SkillObject UsedSkill()
	{
		if (_use.Count == 0)
		{
			Use(HeldSkill(_me ?? Mission.Current?.MainAgent), 1f);
		}
		return (_use.Count == 0) ? null : _use.OrderByDescending((KeyValuePair<SkillObject, float> kv) => kv.Value).First().Key;
	}

	private void Begin()
	{
		_phase = 2;
		_me = base.Mission.MainAgent;
		Use(HeldSkill(_me), 1f);
		if (_me == null || _k == null || !Cfg.S.SparInLessons)
		{
			if (_k != null)
			{
				SceneCast.Say(string.Concat(_knight.Name, " watches you at the pells, correcting your feet and your guard."), _knight);
			}
			return;
		}
		if (_me.HasMount || _k.HasMount)
		{
			Cfg.Say(string.Concat("(Dismount to cross swords with ", _knight.Name, ".)"));
		}
		_myTeam = _me.Team;
		_hisTeam = _k.Team;
		Team team = base.Mission.Teams.Add(BattleSideEnum.Defender, 4282019493u, uint.MaxValue, null, isPlayerGeneral: false, isPlayerSergeant: false, isSettingRelations: false);
		Team team2 = base.Mission.Teams.Add(BattleSideEnum.Attacker, 4289018426u, uint.MaxValue, null, isPlayerGeneral: false, isPlayerSergeant: false, isSettingRelations: false);
		team.SetIsEnemyOf(team2, isEnemyOf: true);
		_kMax = _k.HealthLimit;
		_meMax = _me.HealthLimit;
		_k.HealthLimit = _kMax + 2000f;
		_k.Health = _k.HealthLimit;
		_me.HealthLimit = _meMax + 2000f;
		_me.Health = _me.HealthLimit;
		_me.SetTeam(team, sync: true);
		_k.SetTeam(team2, sync: true);
		_k.SetWatchState(Agent.WatchState.Alarmed);
		_k.SetAutomaticTargetSelection(enable: false);
		_k.SetTargetAgent(_me);
		_kPrev = _k.Health;
		_mePrev = _me.Health;
		_phase = 1;
		_t = 0f;
		SceneCast.Say(string.Concat(_knight.Name, " draws and comes at you. \"On guard, squire. Show me what you've learned.\""), _knight);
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
			Cfg.Log("lesson end: " + ex.Message);
		}
		if (line != null)
		{
			SceneCast.Say(line, _knight);
		}
		Cfg.Say("Blows landed: " + _landed + ", taken: " + _taken + ".");
	}

	protected override void OnEndMission()
	{
		base.OnEndMission();
		if (_phase == 1)
		{
			End(null);
		}
		float seconds = ((Mission.Current == null) ? 0f : (Mission.Current.CurrentTime - _start));
		try
		{
			Lessons.I.LessonDone(_knight, seconds, _landed, _taken, _won, UsedSkill());
		}
		catch (Exception ex)
		{
			Cfg.Log("lesson done: " + ex.Message);
		}
	}
}
