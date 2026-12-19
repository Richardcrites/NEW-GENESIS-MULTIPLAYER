using System;
using System.Collections.Generic;
using System.Linq;
using SandBox;
using SandBox.Missions.AgentBehaviors;
using SandBox.Missions.MissionLogics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ObjectSystem;

namespace WesterosKings;

public class DuelLogic : MissionLogic
{
	private readonly Hero _o;

	private readonly DuelTerms _t;

	private float _t0;

	private int _phase;

	private Agent _a;

	private Agent _me;

	private Team _myTeam;

	private Team _hisTeam;

	private float _aMax;

	private float _meMax;

	private float _aLost;

	private float _meLost;

	private float _aPrev;

	private float _mePrev;

	private int _landed;

	private int _taken;

	private bool _won;

	private bool _fought;

	private const float Reserve = 3000f;

	private MissionFightHandler _fh;

	private string _why = string.Empty;

	private static readonly Dictionary<string, WeaponClass[]> Classes = new Dictionary<string, WeaponClass[]>
	{
		{
			"spear",
			new WeaponClass[3]
			{
				WeaponClass.TwoHandedPolearm,
				WeaponClass.OneHandedPolearm,
				WeaponClass.LowGripPolearm
			}
		},
		{
			"sword",
			new WeaponClass[1] { WeaponClass.OneHandedSword }
		},
		{
			"greatsword",
			new WeaponClass[1] { WeaponClass.TwoHandedSword }
		},
		{
			"axe",
			new WeaponClass[2]
			{
				WeaponClass.OneHandedAxe,
				WeaponClass.TwoHandedAxe
			}
		},
		{
			"mace",
			new WeaponClass[2]
			{
				WeaponClass.Mace,
				WeaponClass.TwoHandedMace
			}
		},
		{
			"dagger",
			new WeaponClass[1] { WeaponClass.Dagger }
		}
	};

	private float _cool;

	private bool _restored;

	private bool _reported;

	public DuelLogic(Hero o, DuelTerms t)
	{
		_o = o;
		_t = t;
		Duel.I._lastWeapon = t.Weapon;
	}

	public override void OnMissionTick(float dt)
	{
		_t0 += dt;
		try
		{
			if (_phase == 0 && _t0 > 5f)
			{
				_a = SceneCast.Bring(_o, 5f);
				if (_a != null || _t0 > 9f)
				{
					Begin();
				}
				return;
			}
			if (_phase == 3)
			{
				if ((_cool += dt) >= 4f)
				{
					Restore();
				}
				return;
			}
			if (_phase != 1)
			{
				return;
			}
			if (_a == null || !_a.IsActive() || _me == null || !_me.IsActive())
			{
				End(null);
				return;
			}
			float health = _a.Health;
			float health2 = _me.Health;
			if (health < _aPrev - 0.5f)
			{
				_aLost += _aPrev - health;
				_landed++;
			}
			if (health2 < _mePrev - 0.5f)
			{
				_meLost += _mePrev - health2;
				_taken++;
			}
			_aPrev = health;
			_mePrev = health2;
			float num = ((_t.Kind == "honour") ? 0.95f : ((!(_t.Kind == "first_blood")) ? 0.6f : 0.12f));
			bool num2;
			if (_t.Kind == "first_blood")
			{
				if (!(_aLost >= _aMax * num))
				{
					goto IL_02b2;
				}
				num2 = _aLost > 0f;
			}
			else
			{
				num2 = _aLost >= _aMax * num;
			}
			if (num2)
			{
				_won = true;
				End((_t.Kind == "honour") ? string.Concat(_o.Name, " goes down and does not rise. \"Enough... enough. It's yours.\"") : ((!(_t.Kind == "first_blood")) ? string.Concat(_o.Name, " lowers his weapon. \"I yield. Well fought.\"") : string.Concat("Blood on ", _o.Name, " - first blood is yours.")));
				return;
			}
			goto IL_02b2;
			IL_02b2:
			if (_meLost >= _meMax * num)
			{
				End((_t.Kind == "honour") ? "You go down, and the world spins. It's over." : ((!(_t.Kind == "first_blood")) ? string.Concat("You yield. ", _o.Name, " offers his hand.") : string.Concat("Your blood first. ", _o.Name, " steps back.")));
			}
			else if (_t0 > 300f)
			{
				End("Neither of you can finish it. Those watching call it a draw - which is to say, his.");
			}
			else if (_a.GetTargetAgent() != _me)
			{
				try
				{
					_a.SetTargetAgent(_me);
					return;
				}
				catch
				{
					return;
				}
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("duel: " + ex.Message);
			End(null);
		}
	}

	private void Begin()
	{
		_phase = 2;
		_me = base.Mission.MainAgent;
		if (_me == null || _a == null)
		{
			Cfg.Log("duel: " + ((_a != null) ? "you're not" : string.Concat(_o.Name, " couldn't be brought")) + " in the scene.");
			return;
		}
		if (SceneCast.ArenaFloor(out var spot, out var face))
		{
			try
			{
				_me.TeleportToPosition(spot);
				_me.LookDirection = face;
				Vec3 position = spot + face * 6f;
				_a.TeleportToPosition(position);
				_a.LookDirection = -face;
				Cfg.Log("duel: down onto the arena floor.");
			}
			catch (Exception ex)
			{
				Cfg.Log("duel arena floor: " + ex.Message);
			}
		}
		if (Cfg.S.DuelInArmour)
		{
			Dress(_me, Hero.MainHero);
			Dress(_a, _o);
		}
		Arm(_me, Hero.MainHero);
		Arm(_a, _o);
		_myTeam = _me.Team;
		_hisTeam = _a.Team;
		_aMax = _a.HealthLimit;
		_meMax = _me.HealthLimit;
		_a.HealthLimit = _aMax + 3000f;
		_a.Health = _a.HealthLimit;
		_me.HealthLimit = _meMax + 3000f;
		_me.Health = _me.HealthLimit;
		_fh = Sanctioned(_me, _a);
		if (_fh != null)
		{
			try
			{
				_fh.StartCustomFight(new List<Agent> { _me }, new List<Agent> { _a }, dropWeapons: false, isItemUseDisabled: false, delegate
				{
				}, 0f);
				Cfg.Log("duel: a sanctioned fight (the game's own).");
			}
			catch (Exception ex2)
			{
				Cfg.Log("duel: sanctioned fight failed (" + ex2.Message + ") - own sides.");
				_fh = null;
			}
		}
		if (_fh == null)
		{
			Team playerTeam = base.Mission.PlayerTeam;
			Team playerEnemyTeam = base.Mission.PlayerEnemyTeam;
			string text;
			if (playerTeam != null && playerEnemyTeam != null)
			{
				playerTeam.SetIsEnemyOf(playerEnemyTeam, isEnemyOf: true);
				_me.SetTeam(playerTeam, sync: true);
				_a.SetTeam(playerEnemyTeam, sync: true);
				text = "the game's player and enemy sides";
			}
			else
			{
				Team team = base.Mission.Teams.Add(BattleSideEnum.Defender, 4282019493u, uint.MaxValue, null, isPlayerGeneral: false, isPlayerSergeant: false, isSettingRelations: false);
				Team team2 = base.Mission.Teams.Add(BattleSideEnum.Attacker, 4289018426u, uint.MaxValue, null, isPlayerGeneral: false, isPlayerSergeant: false, isSettingRelations: false);
				team.SetIsEnemyOf(team2, isEnemyOf: true);
				_me.SetTeam(team, sync: true);
				_a.SetTeam(team2, sync: true);
				text = "two sides of its own";
			}
			Cfg.Log("duel: no sanctioned fight (" + _why + ") - " + text + ".");
		}
		_a.SetWatchState(Agent.WatchState.Alarmed);
		_a.SetAutomaticTargetSelection(enable: false);
		_a.SetTargetAgent(_me);
		_aPrev = _a.Health;
		_mePrev = _me.Health;
		_phase = 1;
		_t0 = 0f;
		_fought = true;
		SceneCast.Say(string.Concat(_o.Name, " takes up ", (!(_t.Weapon == "fists")) ? ("his " + DuelTerms.WeaponText(_t.Weapon).TrimEnd('s')) : "his stance", ". ", (!(_t.Kind == "honour")) ? "\"Whenever you're ready.\"" : "\"Defend yourself.\""), _o);
	}

	private MissionFightHandler Sanctioned(Agent me, Agent a)
	{
		try
		{
			MissionFightHandler missionBehavior = base.Mission.GetMissionBehavior<MissionFightHandler>();
			if (missionBehavior == null)
			{
				_why = "the scene has no fight handler";
				return null;
			}
			if (missionBehavior.IsThereActiveFight())
			{
				_why = "another fight is on";
				return null;
			}
			if (base.Mission.PlayerTeam == null || base.Mission.PlayerEnemyTeam == null)
			{
				_why = "no " + ((base.Mission.PlayerTeam != null) ? "enemy" : "player") + " side in the scene";
				return null;
			}
			Agent[] array = new Agent[2] { me, a };
			foreach (Agent agent in array)
			{
				string text = ((agent != me) ? "he" : "you");
				CampaignAgentComponent component = agent.GetComponent<CampaignAgentComponent>();
				if (component == null)
				{
					_why = text + ": not a town character";
					return null;
				}
				if (component.AgentNavigator == null)
				{
					_why = text + ": no town behaviour";
					return null;
				}
				if (component.AgentNavigator.GetBehaviorGroup<AlarmedBehaviorGroup>() == null)
				{
					_why = text + ": no alarm behaviour";
					return null;
				}
			}
			return missionBehavior;
		}
		catch (Exception ex)
		{
			_why = ex.Message;
			return null;
		}
	}

	private static void Dress(Agent a, Hero h)
	{
		try
		{
			if (a == null || h == null || h.BattleEquipment == null)
			{
				return;
			}
			Equipment equipment = ((a.SpawnEquipment == null) ? new Equipment(Equipment.EquipmentType.Battle) : a.SpawnEquipment.Clone());
			string text = Name(equipment[EquipmentIndex.Body]);
			List<string> list = new List<string>();
			EquipmentIndex[] array = new EquipmentIndex[5]
			{
				EquipmentIndex.NumAllWeaponSlots,
				EquipmentIndex.Body,
				EquipmentIndex.Leg,
				EquipmentIndex.Gloves,
				EquipmentIndex.Cape
			};
			foreach (EquipmentIndex index in array)
			{
				EquipmentElement value = h.BattleEquipment[index];
				if (!value.IsEmpty && (equipment[index].IsEmpty || equipment[index].Item != value.Item))
				{
					equipment[index] = value;
					list.Add(value.Item.Name.ToString());
				}
			}
			EquipmentElement equipmentElement = equipment[EquipmentIndex.Body];
			if (equipmentElement.IsEmpty || equipmentElement.Item.ArmorComponent == null || equipmentElement.Item.ArmorComponent.BodyArmor < 15)
			{
				string c = ((h.Culture == null) ? string.Empty : h.Culture.StringId);
				ItemObject itemObject = (from x in MBObjectManager.Instance.GetObjectTypeList<ItemObject>()
					where x != null && x.ItemType == ItemObject.ItemTypeEnum.BodyArmor && x.ArmorComponent != null && x.ArmorComponent.BodyArmor >= 20 && x.ArmorComponent.BodyArmor <= 38 && x.Culture != null && x.Culture.StringId == c && !x.StringId.Contains("nightswatch")
					orderby Math.Abs(x.ArmorComponent.BodyArmor - 28)
					select x).FirstOrDefault();
				if (itemObject != null)
				{
					equipment[EquipmentIndex.Body] = new EquipmentElement(itemObject);
					list.Add(itemObject.Name.ToString() + " (his battle gear is only cloth)");
				}
			}
			if (list.Count == 0)
			{
				Cfg.Log(string.Concat("duel armour: ", h.Name, " - already in his battle gear (", text, ")."));
				return;
			}
			a.UpdateSpawnEquipmentAndRefreshVisuals(equipment);
			string text2 = ((a.SpawnEquipment == null) ? "?" : Name(a.SpawnEquipment[EquipmentIndex.Body]));
			Cfg.Log(string.Concat("duel armour: ", h.Name, " - ", string.Join(", ", list), " (body was ", text, ", now ", text2, ")."));
		}
		catch (Exception ex)
		{
			Cfg.Log(string.Concat("duel armour (", h.Name, "): ", ex.Message));
		}
	}

	private static string Name(EquipmentElement e)
	{
		return (!e.IsEmpty) ? e.Item.Name.ToString() : "nothing";
	}

	public static ItemObject PickWeapon(Hero h, string kind)
	{
		if (!Classes.TryGetValue(kind ?? string.Empty, out var cls))
		{
			return null;
		}
		for (EquipmentIndex equipmentIndex = EquipmentIndex.WeaponItemBeginSlot; equipmentIndex <= EquipmentIndex.Weapon3; equipmentIndex++)
		{
			EquipmentElement equipmentElement = h.BattleEquipment[equipmentIndex];
			if (!equipmentElement.IsEmpty && equipmentElement.Item.PrimaryWeapon != null && cls.Contains(equipmentElement.Item.PrimaryWeapon.WeaponClass))
			{
				return equipmentElement.Item;
			}
		}
		List<ItemObject> list = (from x in MBObjectManager.Instance.GetObjectTypeList<ItemObject>()
			where x != null && x.PrimaryWeapon != null && cls.Contains(x.PrimaryWeapon.WeaponClass) && !x.IsCraftedByPlayer && x.Tier >= ItemObject.ItemTiers.Tier3 && x.Tier <= ItemObject.ItemTiers.Tier5
			orderby x.Value
			select x).ToList();
		return (list.Count != 0) ? list[list.Count / 2] : null;
	}

	private void Arm(Agent a, Hero h)
	{
		try
		{
			for (EquipmentIndex equipmentIndex = EquipmentIndex.WeaponItemBeginSlot; equipmentIndex <= EquipmentIndex.Weapon3; equipmentIndex++)
			{
				if (!a.Equipment[equipmentIndex].IsEmpty)
				{
					a.RemoveEquippedWeapon(equipmentIndex);
				}
			}
			if (_t.Weapon == "fists")
			{
				return;
			}
			ItemObject itemObject = PickWeapon(h, _t.Weapon);
			if (itemObject == null)
			{
				return;
			}
			MissionWeapon weapon = new MissionWeapon(itemObject, null, null);
			a.EquipWeaponWithNewEntity(EquipmentIndex.WeaponItemBeginSlot, ref weapon);
			if (_t.Weapon == "sword" || _t.Weapon == "axe" || _t.Weapon == "mace")
			{
				for (EquipmentIndex equipmentIndex2 = EquipmentIndex.WeaponItemBeginSlot; equipmentIndex2 <= EquipmentIndex.Weapon3; equipmentIndex2++)
				{
					EquipmentElement equipmentElement = h.BattleEquipment[equipmentIndex2];
					if (!equipmentElement.IsEmpty && equipmentElement.Item.PrimaryWeapon != null && equipmentElement.Item.PrimaryWeapon.IsShield)
					{
						MissionWeapon weapon2 = new MissionWeapon(equipmentElement.Item, null, null);
						a.EquipWeaponWithNewEntity(EquipmentIndex.Weapon1, ref weapon2);
						break;
					}
				}
			}
			a.TryToWieldWeaponInSlot(EquipmentIndex.WeaponItemBeginSlot, Agent.WeaponWieldActionType.WithAnimation, isWieldedOnSpawn: false);
		}
		catch (Exception ex)
		{
			Cfg.Log(string.Concat("duel arm ", h.Name, ": ", ex.Message));
		}
	}

	private void End(string line)
	{
		if (_phase != 1)
		{
			_phase = 2;
			return;
		}
		_phase = 3;
		_cool = 0f;
		try
		{
			if (_a != null && _a.IsActive())
			{
				_a.SetAutomaticTargetSelection(enable: false);
				try
				{
					_a.SetTargetAgent(null);
				}
				catch
				{
				}
				Sheathe(_a);
				if (_fh != null)
				{
					try
					{
						_a.SetIsAIPaused(isPaused: true);
					}
					catch
					{
					}
				}
			}
			if (_me != null && _me.IsActive())
			{
				Sheathe(_me);
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("duel stand down: " + ex.Message);
		}
		if (line != null)
		{
			SceneCast.Say(line, _o);
		}
		Later.Run(delegate
		{
			Duel i = Duel.I;
			if (i != null)
			{
				i.Done(_o, _t, _fought, _won, _landed, _taken);
			}
			else
			{
				Cfg.Log("duel end: no duel system");
			}
		});
		_reported = true;
	}

	private static void Sheathe(Agent a)
	{
		try
		{
			a.TryToSheathWeaponInHand(Agent.HandIndex.MainHand, Agent.WeaponWieldActionType.WithAnimation);
		}
		catch
		{
		}
		try
		{
			a.TryToSheathWeaponInHand(Agent.HandIndex.OffHand, Agent.WeaponWieldActionType.WithAnimation);
		}
		catch
		{
		}
	}

	private void Restore()
	{
		if (_restored)
		{
			return;
		}
		_restored = true;
		_phase = 2;
		bool flag = false;
		if (_fh != null)
		{
			try
			{
				if (_fh.IsThereActiveFight())
				{
					_fh.EndFight(_won);
				}
				flag = true;
			}
			catch (Exception ex)
			{
				Cfg.Log("duel: ending the sanctioned fight - " + ex.Message);
			}
			try
			{
				if (_a != null && _a.IsActive())
				{
					_a.SetIsAIPaused(isPaused: false);
				}
			}
			catch
			{
			}
		}
		try
		{
			if (_a != null && _a.IsActive())
			{
				if (!flag)
				{
					_a.SetTeam(_hisTeam, sync: true);
				}
				_a.HealthLimit = _aMax;
				_a.Health = Math.Max(1f, _aMax - Math.Min(_aLost, _aMax * 0.5f));
				_a.SetAutomaticTargetSelection(enable: true);
				_a.SetWatchState(Agent.WatchState.Patrolling);
			}
			if (_me != null && _me.IsActive())
			{
				if (!flag)
				{
					_me.SetTeam(_myTeam, sync: true);
				}
				_me.HealthLimit = _meMax;
				_me.Health = Math.Max(1f, _meMax - Math.Min(_meLost, _meMax * 0.5f));
			}
		}
		catch (Exception ex2)
		{
			Cfg.Log("duel end: " + ex2.Message);
		}
	}

	protected override void OnEndMission()
	{
		base.OnEndMission();
		if (_phase == 1)
		{
			End(null);
			Restore();
		}
		else if (_phase == 3)
		{
			Restore();
		}
		else if (!_reported)
		{
			_reported = true;
			Later.Run(delegate
			{
				Duel.I?.Done(_o, _t, fought: false, won: false, 0, 0);
			});
		}
	}
}
