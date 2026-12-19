using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ObjectSystem;

namespace WesterosKings;

public class YardLogic : MissionLogic
{
	private readonly Hero _k;

	private readonly Settlement _s;

	private readonly List<Agent> _posts = new List<Agent>();

	private readonly Dictionary<Agent, float> _hitSeen = new Dictionary<Agent, float>();

	private Agent _kA;

	private Agent _me;

	private Team _oldTeam;

	private Vec3 _center;

	private float _t;

	private float _say;

	private bool _set;

	private bool _closed;

	private int _blows;

	private int _clean;

	private int _lastLine;

	private readonly Dictionary<SkillObject, int> _bySkill = new Dictionary<SkillObject, int>();

	private float _idle;

	private float _setT = -1f;

	private int _voiced;

	private bool _idleSaid;

	private static readonly int[] VoiceAt = new int[3] { 5, 30, 70 };

	public YardLogic(Hero knight, Settlement s)
	{
		_k = knight;
		_s = s;
	}

	public override void OnMissionTick(float dt)
	{
		_t += dt;
		try
		{
			if (!_set)
			{
				if (_t > 4f)
				{
					Setup();
				}
			}
			else
			{
				if (_closed)
				{
					return;
				}
				foreach (Agent post in _posts)
				{
					if (post != null && post.IsActive())
					{
						float num = 0f;
						try
						{
							num = Math.Max(post.LastRecievedMeleeHitTime, post.LastRecievedRangedHitTime);
						}
						catch
						{
						}
						_hitSeen.TryGetValue(post, out var value);
						float num2 = post.HealthLimit - post.Health;
						if (num2 > 0.5f || num > value + 0.05f)
						{
							_hitSeen[post] = num;
							Struck((!(num2 > 0.5f)) ? 15f : num2);
							post.Health = post.HealthLimit;
						}
					}
				}
				if (_me == null || !_me.IsActive())
				{
					Close();
				}
				else if (_me.Position.Distance(_center) > 25f)
				{
					Close();
				}
				else
				{
					Coach(dt);
				}
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("yard: " + ex.Message);
			Close();
		}
	}

	private void Setup()
	{
		_me = base.Mission.MainAgent;
		if (_me == null)
		{
			if (_t > 15f)
			{
				_set = true;
			}
			return;
		}
		_set = true;
		Vec3 vec = _me.LookDirection;
		vec.z = 0f;
		if (vec.Length < 0.1f)
		{
			vec = new Vec3(0f, 1f);
		}
		vec.Normalize();
		if (SceneCast.ArenaFloor(out var spot, out var face))
		{
			try
			{
				_me.TeleportToPosition(spot);
				_me.LookDirection = face;
				vec = face;
				Cfg.Log("Training yard: down onto the arena floor.");
			}
			catch (Exception ex)
			{
				Cfg.Log("yard arena floor: " + ex.Message);
			}
		}
		Vec3 vec2 = new Vec3(vec.y, 0f - vec.x);
		_center = _me.Position + vec * 5f;
		Team team = base.Mission.Teams.Add(BattleSideEnum.Defender, 4282019493u, uint.MaxValue, null, isPlayerGeneral: false, isPlayerSergeant: false, isSettingRelations: false);
		Team team2 = base.Mission.Teams.Add(BattleSideEnum.Attacker, 4289043066u, uint.MaxValue, null, isPlayerGeneral: false, isPlayerSergeant: false, isSettingRelations: false);
		team.SetIsEnemyOf(team2, isEnemyOf: true);
		_oldTeam = _me.Team;
		_me.SetTeam(team, sync: true);
		CultureObject cultureObject = ((_s == null) ? Hero.MainHero.Culture : _s.Culture);
		CharacterObject ch = ((cultureObject == null || cultureObject.BasicTroop == null) ? CharacterObject.All.FirstOrDefault((CharacterObject c) => c.IsSoldier && c.Tier == 1) : cultureObject.BasicTroop);
		Equipment eq = PracticeGear(cultureObject, ch);
		float[] array = new float[3] { -2.6f, 0f, 2.6f };
		foreach (float num in array)
		{
			Agent agent = SceneCast.Spawn(ch, _center + vec2 * num, -vec, eq, civilian: false, team2);
			if (agent != null)
			{
				try
				{
					agent.BaseHealthLimit = 1000f;
					agent.HealthLimit = 1000f;
					agent.Health = 1000f;
				}
				catch
				{
				}
				try
				{
					agent.SetMortalityState(Agent.MortalityState.Immortal);
				}
				catch
				{
				}
				try
				{
					_hitSeen[agent] = Math.Max(agent.LastRecievedMeleeHitTime, agent.LastRecievedRangedHitTime);
				}
				catch
				{
				}
				try
				{
					agent.SetIsAIPaused(isPaused: true);
				}
				catch
				{
				}
				try
				{
					agent.SetMaximumSpeedLimit(0f, isMultiplier: false);
				}
				catch
				{
				}
				_posts.Add(agent);
			}
		}
		if (_k != null)
		{
			_kA = SceneCast.Bring(_k);
			if (_kA != null)
			{
				try
				{
					_kA.TeleportToPosition(_me.Position + vec2 * 3.5f + vec * 1.5f);
					_kA.SetLookAgent(_me);
				}
				catch
				{
				}
			}
		}
		SceneCast.Say((_posts.Count == 0) ? "The yard is empty of pells today." : ((_kA == null) ? "Three padded practice men stand in a row in the yard. Have at them - walk away when you're done." : string.Concat(_k.Name, ": \"The pells, then. Show me your cuts - all of them, not just the one you like.\"")), _k);
		Cfg.Log("Training yard set: " + _posts.Count + " practice men" + ((_kA == null) ? string.Empty : string.Concat(", ", _k.Name, " watching")));
	}

	private static Equipment PracticeGear(CultureObject c, CharacterObject ch)
	{
		try
		{
			if (c != null)
			{
				MBEquipmentRoster @object = MBObjectManager.Instance.GetObject<MBEquipmentRoster>("gear_practice_dummy_" + c.StringId);
				if (@object != null && @object.AllEquipments != null && @object.AllEquipments.Count > 0)
				{
					return Unarmed(@object.AllEquipments[0]);
				}
			}
		}
		catch
		{
		}
		return (ch == null || ch.Equipment == null) ? null : Unarmed(ch.Equipment);
	}

	private static Equipment Unarmed(Equipment e)
	{
		Equipment equipment = e.Clone();
		for (EquipmentIndex equipmentIndex = EquipmentIndex.WeaponItemBeginSlot; equipmentIndex <= EquipmentIndex.ExtraWeaponSlot; equipmentIndex++)
		{
			equipment[equipmentIndex] = EquipmentElement.Invalid;
		}
		equipment[EquipmentIndex.ArmorItemEndSlot] = EquipmentElement.Invalid;
		equipment[EquipmentIndex.HorseHarness] = EquipmentElement.Invalid;
		return equipment;
	}

	private void Coach(float dt)
	{
		if (_kA == null || !_kA.IsActive())
		{
			return;
		}
		if (_setT < 0f)
		{
			_setT = _t;
		}
		_say += dt;
		_idle += dt;
		if (_blows == 0)
		{
			if (!_idleSaid && _t - _setT > 20f)
			{
				_idleSaid = true;
				SceneCast.Say(string.Concat(_k.Name, ": \"Well? The pells won't cut themselves.\""), _k);
			}
			return;
		}
		if (_idle > 25f && _say > 10f)
		{
			_say = 0f;
			_idle = 0f;
			SceneCast.Say(string.Concat(_k.Name, ": ", (!(MBRandom.RandomFloat < 0.5f)) ? "\"Again. Don't stand there admiring it.\"" : "\"Tired already? A battle doesn't wait for your breath.\""), _k);
			return;
		}
		int num = ((_blows >= 12) ? 6 : 3);
		if (_say > 4f && _blows - _lastLine >= num)
		{
			_say = 0f;
			_lastLine = _blows;
			SceneCast.Say(Line(), _k);
		}
		if (_voiced >= VoiceAt.Length || _blows < VoiceAt[_voiced])
		{
			return;
		}
		_voiced++;
		float num2 = (float)_clean / (float)Math.Max(1, _blows);
		string text = "a blade";
		try
		{
			MissionWeapon wieldedWeapon = _me.WieldedWeapon;
			if (!wieldedWeapon.IsEmpty && wieldedWeapon.Item != null)
			{
				text = wieldedWeapon.Item.Name.ToString();
			}
		}
		catch
		{
		}
		Aii.Approach(_k, string.Concat("You are watching your squire ", Hero.MainHero.Name, " drill at the pells (padded practice posts) with ", text, ". So far: ", _blows, " blows, ", (num2 >= 0.6f) ? "most of them clean and hard" : ((!(num2 >= 0.35f)) ? "mostly flailing" : "some clean, many ragged"), ". Say one or two short sentences of a master-at-arms' correction or praise while the squire keeps working - do not start a long talk."));
	}

	private void Struck(float damage)
	{
		_blows++;
		_idle = 0f;
		if (_blows == 1)
		{
			Cfg.Log("Training yard: first blow landed (" + (int)damage + ").");
		}
		if (damage >= 15f)
		{
			_clean++;
		}
		try
		{
			MissionWeapon wieldedWeapon = _me.WieldedWeapon;
			SkillObject skillObject = (wieldedWeapon.IsEmpty ? null : wieldedWeapon.CurrentUsageItem)?.RelevantSkill;
			if (skillObject != null)
			{
				_bySkill.TryGetValue(skillObject, out var value);
				_bySkill[skillObject] = value + 1;
			}
		}
		catch
		{
		}
	}

	private string Line()
	{
		float num = ((_blows <= 0) ? 0f : ((float)_clean / (float)_blows));
		string[] array = new string[3] { "\"Better. Again - and keep that guard up after the cut.\"", "\"Good. Now from the left. A man has two sides.\"", "\"That one would have opened him. Again.\"" };
		string[] array2 = new string[3] { "\"You're swinging, not cutting. Put your hips into it.\"", "\"Breathe. Don't chase the blow.\"", "\"Feet first, then the blade.\"" };
		string[] array3 = new string[3] { "\"You'd be dead three times over. Slower - then faster.\"", "\"Stop flailing. One clean cut is worth ten of those.\"", "\"A pell doesn't hit back. A man will.\"" };
		string[] array4 = ((num >= 0.6f) ? array : ((!(num >= 0.35f)) ? array3 : array2));
		return string.Concat(_k.Name, ": ", array4[MBRandom.RandomInt(array4.Length)]);
	}

	private void Close()
	{
		if (_closed || !_set)
		{
			return;
		}
		_closed = true;
		Cfg.Log("Training yard closed: " + _blows + " blows (" + _clean + " clean) seen.");
		try
		{
			foreach (Agent post in _posts)
			{
				if (post != null && post.IsActive())
				{
					post.FadeOut(hideInstantly: false, hideMount: true);
				}
			}
		}
		catch
		{
		}
		try
		{
			if (_me != null && _me.IsActive() && _oldTeam != null)
			{
				_me.SetTeam(_oldTeam, sync: true);
			}
		}
		catch
		{
		}
		if (_kA != null && _blows > 0)
		{
			SceneCast.Say(string.Concat(_k.Name, ": ", (_clean * 2 < _blows) ? "\"Enough. We'll be at it again tomorrow.\"" : "\"Enough for today. That was well done.\""), _k);
		}
		SkillObject skill = ((_bySkill.Count <= 0) ? null : _bySkill.OrderByDescending((KeyValuePair<SkillObject, int> kv) => kv.Value).First().Key);
		int b = _blows;
		int c = _clean;
		Hero i = ((_kA == null) ? null : _k);
		Later.Run(delegate
		{
			TrainingYard.I.Done(i, b, c, skill);
		});
	}

	protected override void OnEndMission()
	{
		base.OnEndMission();
		Close();
	}
}
