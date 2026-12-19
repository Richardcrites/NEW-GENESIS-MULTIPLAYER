using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.AgentOrigins;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ObjectSystem;

namespace WesterosKings;

public class OutingLogic : MissionLogic
{
	private readonly Hero _h;

	private readonly string _kind;

	private readonly string _place;

	private readonly string _from;

	private Agent _her;

	private Agent _guard;

	private Team _team;

	private float _t;

	private float _tick;

	private float _keyWait;

	private bool _ready;

	private bool _spoke;

	private bool _typing;

	private Vec2 _fwd = new Vec2(0f, 1f);

	private Vec3 _lastMe;

	private bool Ride => _kind == "ride";

	public OutingLogic(Hero h, string kind, string place, string from)
	{
		_h = h;
		_kind = kind;
		_place = place ?? string.Empty;
		_from = from ?? "the town";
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

	private Vec2 Center()
	{
		Vec2 zero = Vec2.Zero;
		int num = 0;
		try
		{
			foreach (KeyValuePair<string, ICollection<Vec2>> boundary in base.Mission.Boundaries)
			{
				foreach (Vec2 item in boundary.Value)
				{
					zero += item;
					num++;
				}
			}
		}
		catch
		{
		}
		if (num > 0)
		{
			return zero * (1f / (float)num);
		}
		base.Mission.Scene.GetSceneLimits(out var min, out var max);
		return new Vec2((min.x + max.x) / 2f, (min.y + max.y) / 2f);
	}

	private static Equipment Gear(Hero h, CharacterObject troop, bool ride)
	{
		Equipment equipment = ((h == null) ? troop.FirstBattleEquipment.Clone() : h.CivilianEquipment.Clone());
		if (!ride)
		{
			equipment[EquipmentIndex.ArmorItemEndSlot] = EquipmentElement.Invalid;
			equipment[EquipmentIndex.HorseHarness] = EquipmentElement.Invalid;
			return equipment;
		}
		if (equipment[EquipmentIndex.ArmorItemEndSlot].IsEmpty)
		{
			Equipment equipment2 = ((h == null) ? troop.FirstBattleEquipment : h.BattleEquipment);
			if (equipment2 != null && !equipment2[EquipmentIndex.ArmorItemEndSlot].IsEmpty)
			{
				equipment[EquipmentIndex.ArmorItemEndSlot] = equipment2[EquipmentIndex.ArmorItemEndSlot];
				equipment[EquipmentIndex.HorseHarness] = equipment2[EquipmentIndex.HorseHarness];
			}
		}
		if (equipment[EquipmentIndex.ArmorItemEndSlot].IsEmpty)
		{
			ItemObject itemObject = (from i in MBObjectManager.Instance.GetObjectTypeList<ItemObject>()
				where i.ItemType == ItemObject.ItemTypeEnum.Horse && i.HorseComponent != null && !i.HorseComponent.IsPackAnimal && i.Value > 0
				orderby i.Value
				select i).Skip(2).FirstOrDefault();
			if (itemObject != null)
			{
				equipment[EquipmentIndex.ArmorItemEndSlot] = new EquipmentElement(itemObject);
			}
		}
		return equipment;
	}

	private Agent Spawn(CharacterObject ch, Hero h, Vec2 at, Vec2 face, bool player)
	{
		Vec3 position = new Vec3(at.x, at.y, GroundAt(at));
		Vec2 direction = face;
		direction.Normalize();
		AgentBuildData agentBuildData = new AgentBuildData(ch).TroopOrigin(new SimpleAgentOrigin(ch)).Team(_team).InitialPosition(in position)
			.InitialDirection(in direction)
			.Equipment(Gear(h, ch, Ride))
			.CivilianEquipment(h != null)
			.NoHorses(!Ride);
		if (player)
		{
			agentBuildData = agentBuildData.Controller(AgentControllerType.Player);
		}
		Agent agent = base.Mission.SpawnAgent(agentBuildData, false, (Equipment)null, (ItemObject)null);
		if (player && base.Mission.MainAgent == null && agent != null)
		{
			base.Mission.MainAgent = agent;
		}
		return agent;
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
			_team = base.Mission.Teams.Add(BattleSideEnum.Defender, (uint)(((int?)playerClan?.Color) ?? (-7706054)), (uint)(((int?)playerClan?.Color2) ?? (-12965350)), playerClan?.Banner);
			base.Mission.PlayerTeam = _team;
			Vec2 vec = Center();
			float num = MBRandom.RandomFloat * 6.28f;
			_fwd = new Vec2((float)Math.Cos(num), (float)Math.Sin(num));
			Vec2 vec2 = new Vec2(_fwd.y, 0f - _fwd.x);
			Agent agent = Spawn(CharacterObject.PlayerCharacter, Hero.MainHero, vec, _fwd, player: true);
			_her = Spawn(_h.CharacterObject, _h, vec + vec2 * 3f, _fwd, player: false);
			if (_her != null)
			{
				try
				{
					_her.SetMortalityState(Agent.MortalityState.Invulnerable);
				}
				catch
				{
				}
			}
			if (_h.IsFemale && _h.Spouse == null && _h.Clan != null && _h.Clan != Clan.PlayerClan && !_h.Clan.IsMinorFaction)
			{
				CharacterObject characterObject = ((_h.Culture == null) ? null : (_h.Culture.EliteBasicTroop ?? _h.Culture.BasicTroop));
				if (characterObject != null)
				{
					_guard = Spawn(characterObject, null, vec - _fwd * 12f + vec2 * 1.5f, _fwd, player: false);
				}
			}
			if (agent != null)
			{
				_lastMe = agent.Position;
			}
			_ready = true;
			Cfg.Log(string.Concat("Outing: ", _kind, " with ", _h.Name, (_guard == null) ? string.Empty : " (and a guard of her house)", "."));
			Cfg.Say(string.Concat((!Ride) ? "You walk out with " : "You ride out with ", _h.Name, ". Go where you like - ", (!Ride) ? "they walk beside you" : "they keep beside you", ". ", (!Aii.Present) ? string.Empty : ("Press " + ((!Cfg.S.RoadTalkNeedsAlt) ? string.Empty : "Alt+") + Cfg.S.RoadTalkKey + " to speak. "), "Hold Tab to go back."));
		}
		catch (Exception ex)
		{
			Cfg.Log("outing start: " + ex);
		}
	}

	public override void OnMissionTick(float dt)
	{
		if (!_ready)
		{
			return;
		}
		_t += dt;
		try
		{
			Agent mainAgent = base.Mission.MainAgent;
			if (mainAgent == null || !mainAgent.IsActive())
			{
				return;
			}
			if (!_spoke && _t > 4f)
			{
				_spoke = true;
				Speak();
			}
			if ((_tick += dt) >= 0.4f)
			{
				_tick = 0f;
				Vec2 fwd = mainAgent.Position.AsVec2 - _lastMe.AsVec2;
				if (fwd.LengthSquared > 0.09f)
				{
					fwd.Normalize();
					_fwd = fwd;
				}
				_lastMe = mainAgent.Position;
				Vec2 vec = new Vec2(_fwd.y, 0f - _fwd.x);
				Keep(_her, mainAgent.Position.AsVec2 + vec * ((!Ride) ? 1.6f : 3.2f) + _fwd * 0.4f, mainAgent);
				Keep(_guard, mainAgent.Position.AsVec2 - _fwd * 14f + vec * 1.5f, mainAgent);
			}
			TalkKey();
		}
		catch (Exception ex)
		{
			Cfg.Log("outing tick: " + ex.Message);
		}
	}

	private void Keep(Agent a, Vec2 at, Agent me)
	{
		if (a == null || !a.IsActive())
		{
			return;
		}
		try
		{
			if (a.Position.AsVec2.Distance(at) > 1.2f)
			{
				WorldPosition position = new WorldPosition(base.Mission.Scene, new Vec3(at.x, at.y, GroundAt(at)));
				a.SetScriptedPosition(ref position, addHumanLikeDelay: false);
				return;
			}
			a.DisableScriptedMovement();
			if (a == _her)
			{
				a.SetLookAgent(me);
			}
		}
		catch
		{
		}
	}

	private void Speak()
	{
		string text = ((!(_place != string.Empty)) ? string.Empty : (_place + ", ")) + "outside " + _from;
		if (!Aii.Approach(_h, string.Concat("You and ", Hero.MainHero.Name, " have ", (!Ride) ? "walked" : "ridden", " out together, ", text, ", as you agreed", (_guard == null) ? string.Empty : " (a guard of your house trails at a discreet distance, as is proper)", ". ", (!Ride) ? "Walk" : "Ride", " beside them and talk as people do on such an outing - easy and curious about each other: the country you pass through, yourselves, your houses, what you hope for. Keep it proper; be yourself.")))
		{
			SceneCast.Say(string.Concat(_h.Name, " ", (!Ride) ? "falls into step beside you." : "draws up beside you, the reins loose in one hand."), _h);
		}
	}

	private void TalkKey()
	{
		if (_typing || (_keyWait -= 0.016f) > 0f || !Aii.Present || !Enum.TryParse<InputKey>((Cfg.S.RoadTalkKey ?? "T").Trim(), ignoreCase: true, out var result) || result == InputKey.Invalid || !Input.IsKeyReleased(result) || (Cfg.S.RoadTalkNeedsAlt && !Input.IsKeyDown(InputKey.LeftAlt) && !Input.IsKeyDown(InputKey.RightAlt)))
		{
			return;
		}
		_keyWait = 1f;
		_typing = true;
		InformationManager.ShowTextInquiry(new TextInquiryData("Say to " + _h.Name, string.Empty, isAffirmativeOptionShown: true, isNegativeOptionShown: true, "Speak", "Never mind", delegate(string txt)
		{
			_typing = false;
			if (!string.IsNullOrWhiteSpace(txt))
			{
				if (!Aii.SayAsPlayer(txt))
				{
					Cfg.Say(string.Concat(Hero.MainHero.Name, ": ", txt));
					Aii.Approach(_h, string.Concat("On your ", (!Ride) ? "walk" : "ride", " together ", Hero.MainHero.Name, " says to you: \"", txt.Replace("\"", "'"), "\" Answer them."));
				}
			}
		}, delegate
		{
			_typing = false;
		}, shouldInputBeObfuscated: false, null, string.Empty, string.Empty), pauseGameActiveState: true);
	}

	protected override void OnEndMission()
	{
		base.OnEndMission();
		Hero h = _h;
		string i = _kind;
		string p = _place;
		string f = _from;
		float s = _t;
		Later.Run(delegate
		{
			Outing.I?.After(h, i, p, f, s);
		});
	}
}
