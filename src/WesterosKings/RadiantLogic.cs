using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.AgentOrigins;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace WesterosKings;

public class RadiantLogic : MissionLogic
{
	private RadScene _e;

	private float _t;

	private float _hint;

	private float _stay;

	private int _phase;

	private Vec3 _spot;

	private Agent _voice;

	private readonly List<Agent> _crowd = new List<Agent>();

	private readonly List<Agent> _culprits = new List<Agent>();

	private readonly HashSet<Agent> _done = new HashSet<Agent>();

	private Team _enemy;

	private bool SparActive => base.Mission.GetMissionBehavior<SparLogic>()?.Running ?? false;

	public override void OnMissionTick(float dt)
	{
		try
		{
			_t += dt;
			if (_phase == 0)
			{
				if (_t > 4f)
				{
					Stage();
				}
			}
			else
			{
				if (_phase != 1)
				{
					return;
				}
				Agent me = base.Mission.MainAgent;
				if (me == null || !me.IsActive() || _e.Done)
				{
					if (_e.Done)
					{
						_phase = 2;
					}
					return;
				}
				switch (_e.Mech)
				{
				case "fight":
					if (_culprits.Count > 0 && _culprits.All((Agent a) => !a.IsActive() || a.Health <= 1f))
					{
						Done(good: true, _e.DoneText ?? "drove off the outlaws who had stopped a farmer's cart");
					}
					break;
				case "chase":
					foreach (Agent culprit in _culprits)
					{
						if (culprit.IsActive() && !_done.Contains(culprit) && culprit.Position.Distance(me.Position) < 2.4f)
						{
							_done.Add(culprit);
							Quick((_e.Type == "thief") ? "You catch him by the collar. The takings spill on the cobbles." : ((_e.Type == "brawl") ? "You haul one of them off the other." : ((!(_e.Type == "horse")) ? "You catch hold of one of them." : "You catch the bridle and the beast calms under your hand.")));
							try
							{
								culprit.SetLookAgent(me);
								culprit.DisableScriptedMovement();
							}
							catch
							{
							}
						}
					}
					if (_culprits.Count > 0 && _done.Count >= _culprits.Count)
					{
						Done(good: true, _e.DoneText ?? ((!(_e.Type == "thief")) ? "broke up a brawl in the square" : "caught a thief in the market square"));
					}
					else if ((_hint += dt) > 6f)
					{
						_hint = 0f;
						Agent agent = (from a in _culprits
							where a.IsActive() && !_done.Contains(a)
							orderby a.Position.Distance(me.Position)
							select a).FirstOrDefault();
						if (agent != null)
						{
							Quick(((!(_e.Type == "thief")) ? "The brawlers" : "The thief") + ": " + (int)agent.Position.Distance(me.Position) + " paces " + Bearing(me, agent.Position) + ".");
						}
					}
					break;
				case "give":
					foreach (Agent item in _crowd)
					{
						if (item.IsActive() && !_done.Contains(item) && item.Position.Distance(me.Position) < 2.2f)
						{
							_done.Add(item);
							Quick((!(_e.Type == "wounded")) ? "You do what you can for them." : "You bind his wounds and give him water.");
						}
					}
					if (_crowd.Count == 0 || _done.Count >= Math.Max(1, (int)Math.Ceiling((double)_crowd.Count * 0.6)))
					{
						Done(good: true, _e.DoneText ?? ((!(_e.Type == "wounded")) ? "tended the sick at the sept steps" : "tended a wounded man by the road"));
					}
					break;
				case "stay":
					if (me.Position.Distance(_spot) < 14f)
					{
						_stay += dt;
					}
					if (_stay >= (float)Cfg.S.RadiantStaySeconds)
					{
						Done(good: true, _e.DoneText ?? ((_e.Type == "fire") ? "helped fight a fire near the square" : ((_e.Type == "wedding") ? "shared a cup at a smallfolk wedding" : ((!(_e.Type == "pilgrims")) ? "helped a merchant right his cart" : "saw a band of pilgrims safely on their way"))));
					}
					else if ((_hint += dt) > 8f && me.Position.Distance(_spot) >= 14f)
					{
						_hint = 0f;
						Quick("It's " + (int)me.Position.Distance(_spot) + " paces " + Bearing(me, _spot) + ".");
					}
					break;
				case "talk":
					if (_t > 240f)
					{
						Done(good: true, _e.DoneText ?? "heard out a petitioner in the square");
					}
					break;
				case "bout":
					if (_t > 6f && SparLogic.LastHappened && !SparActive)
					{
						BoutDone();
					}
					break;
				}
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("radiant scene: " + ex.Message);
			_phase = 2;
		}
	}

	private void Stage()
	{
		_phase = 2;
		_e = RadScene.Current;
		Agent mainAgent = base.Mission.MainAgent;
		if (_e == null || _e.Staged || mainAgent == null)
		{
			return;
		}
		_e.Staged = true;
		_phase = 1;
		Vec3 vec = mainAgent.LookDirection;
		vec.z = 0f;
		if (vec.Length < 0.1f)
		{
			vec = new Vec3(0f, 1f);
		}
		vec.Normalize();
		_spot = ((!_e.RoadCol) ? PickSpot(mainAgent) : (mainAgent.Position + vec * 30f));
		Team team = mainAgent.Team;
		Settlement settlement = _e.Town ?? Settlement.CurrentSettlement;
		CultureObject c = ((settlement == null) ? Hero.MainHero.Culture : settlement.Culture);
		Hero v = _e.Voice;
		if (v != null && v != Hero.MainHero)
		{
			_voice = base.Mission.Agents.FirstOrDefault((Agent a) => a.IsActive() && a.Character == v.CharacterObject);
			if (_voice == null)
			{
				_voice = Spawn(v.CharacterObject, (!_e.VoiceAtSpot) ? (mainAgent.Position + new Vec3(0f - vec.y, vec.x) * 1.6f) : (_spot + new Vec3(1.2f, 0.6f)), (!_e.VoiceAtSpot) ? vec : (mainAgent.Position - _spot), (!_e.RoadCol) ? v.CivilianEquipment : v.BattleEquipment, !_e.RoadCol, team);
			}
			if (_voice != null && _e.VoiceAtSpot && _e.Mech == "give")
			{
				_crowd.Add(_voice);
			}
			if (_voice != null && _e.VoiceAtSpot)
			{
				try
				{
					_voice.SetMortalityState(Agent.MortalityState.Immortal);
				}
				catch
				{
				}
			}
		}
		for (int i = 0; i < _e.Crowd; i++)
		{
			float num = (float)((double)(i * 2) * Math.PI / (double)Math.Max(1, _e.Crowd)) + MBRandom.RandomFloat * 0.4f;
			float num2 = 2f + MBRandom.RandomFloat * 3.5f;
			CharacterObject characterObject = Who(c, _e.CrowdKind);
			if (characterObject != null)
			{
				Agent agent = Spawn(characterObject, _spot + new Vec3((float)Math.Cos(num) * num2, (float)Math.Sin(num) * num2), _spot - mainAgent.Position, null, civilian: true, team);
				if (agent != null)
				{
					_crowd.Add(agent);
				}
			}
		}
		if (_e.Culprits > 0)
		{
			if (_e.Mech == "fight")
			{
				BattleSideEnum side = ((mainAgent.Team == null || mainAgent.Team.Side != BattleSideEnum.Attacker) ? BattleSideEnum.Attacker : BattleSideEnum.Defender);
				_enemy = base.Mission.Teams.Add(side, 4285213226u, uint.MaxValue, null, isPlayerGeneral: false);
				try
				{
					_enemy.SetIsEnemyOf(mainAgent.Team, isEnemyOf: true);
				}
				catch
				{
				}
			}
			for (int j = 0; j < _e.Culprits; j++)
			{
				CharacterObject characterObject2 = ((!(_e.CulpritKind == "bandit")) ? Who(c, "folk") : Bandit(settlement));
				if (characterObject2 == null)
				{
					continue;
				}
				Vec3 vec2 = _spot + new Vec3(MBRandom.RandomFloat * 6f - 3f, MBRandom.RandomFloat * 6f - 3f);
				Agent agent2 = Spawn(characterObject2, vec2, mainAgent.Position - vec2, (!(_e.Mech == "fight")) ? null : characterObject2.FirstBattleEquipment, _e.Mech != "fight", (!(_e.Mech == "fight")) ? team : _enemy);
				if (agent2 == null)
				{
					continue;
				}
				_culprits.Add(agent2);
				if (_e.Mech == "fight")
				{
					try
					{
						agent2.SetWatchState(Agent.WatchState.Alarmed);
					}
					catch
					{
					}
				}
				else if (_e.Type == "thief")
				{
					Walk(agent2, _spot + (_spot - mainAgent.Position).NormalizedCopy() * 25f);
				}
			}
		}
		if (_e.Mech == "bout")
		{
			Hero hero = Hero.FindFirst((Hero h) => h.StringId == _e.ChallengerId);
			if (hero != null && _voice == null)
			{
				_voice = Spawn(hero.CharacterObject, mainAgent.Position + vec * 6f, -vec, hero.BattleEquipment, civilian: false, team);
			}
		}
		Cfg.Log("Radiant staged: " + _e.Type + " (" + _crowd.Count + " people, " + _culprits.Count + " culprits, voice " + ((v == null) ? "none" : v.Name.ToString()) + ")");
		bool flag = v != null && Aii.Approach(v, Radiant.Role(_e.Situation));
		Cfg.Log("Radiant voice: " + ((v == null) ? "none" : ((!flag) ? "refused" : "speaking")));
		string text = ((!string.IsNullOrEmpty(_e.Tip)) ? _e.Tip : ((_e.Mech == "chase") ? ((!(_e.Type == "thief")) ? "Break up the brawl: get to each of them." : "Catch the thief.") : ((_e.Mech == "fight") ? "Drive off the outlaws." : ((_e.Mech == "give") ? "Go to them and help." : ((_e.Mech == "stay") ? "Stay and help a while." : ((!(_e.Mech == "bout")) ? "Hear them out." : "Face him."))))));
		Quick(((v == null) ? string.Empty : ((!flag) ? string.Concat(v.Name, " is here. ") : string.Empty)) + text + ((v == null) ? string.Empty : " (Alt+T to talk.)"));
	}

	private void Done(bool good, string what)
	{
		if (_e.Done)
		{
			_phase = 2;
			return;
		}
		if (_e.Type != null && _e.Type.StartsWith("meet_") && !string.IsNullOrEmpty(_e.How))
		{
			what = _e.How;
		}
		_phase = 2;
		Radiant i = Radiant.I;
		if (i != null)
		{
			Radiant.I.FinishScene(_e, good, what, (good && _e.Mech == "fight") ? (50 + MBRandom.RandomInt(250)) : 0, 0);
		}
		foreach (Agent item in _crowd)
		{
			try
			{
				if (item.IsActive())
				{
					item.SetLookAgent(base.Mission.MainAgent);
				}
			}
			catch
			{
			}
		}
	}

	private void BoutDone()
	{
		_phase = 2;
		Hero hero = Hero.FindFirst((Hero h) => h.StringId == _e.ChallengerId);
		Radiant i = Radiant.I;
		if (i != null && hero != null)
		{
			Radiant.I.BoutOver(hero, SparLogic.LastWon, SparLogic.LastHitsLanded, SparLogic.LastHitsTaken);
		}
		_e.Done = true;
		SparLogic.LastHappened = false;
	}

	protected override void OnEndMission()
	{
		base.OnEndMission();
		try
		{
			if (_e != null && !_e.Done && _phase == 1)
			{
				if (_e.Mech == "bout")
				{
					if (SparLogic.LastHappened)
					{
						BoutDone();
					}
					else
					{
						_e.Done = true;
					}
				}
				else
				{
					Radiant i = Radiant.I;
					if (i != null)
					{
						Radiant.I.FinishScene(_e, _e.Mech == "talk" && _t > 60f, (!(_e.Mech == "talk")) ? null : (_e.DoneText ?? "heard out a petitioner in the square"), 0, 0);
					}
				}
			}
			if (RadScene.Current == _e)
			{
				RadScene.Current = null;
			}
		}
		catch
		{
		}
	}

	private static CharacterObject Who(CultureObject c, string kind)
	{
		if (c == null)
		{
			return null;
		}
		List<CharacterObject> list = new List<CharacterObject>();
		if (kind == "poor")
		{
			if (c.Beggar != null)
			{
				list.Add(c.Beggar);
			}
			if (c.FemaleBeggar != null)
			{
				list.Add(c.FemaleBeggar);
			}
		}
		if (kind == "villager")
		{
			if (c.Villager != null)
			{
				list.Add(c.Villager);
			}
			if (c.VillageWoman != null)
			{
				list.Add(c.VillageWoman);
			}
		}
		if (list.Count == 0)
		{
			if (c.Townsman != null)
			{
				list.Add(c.Townsman);
			}
			if (c.Townswoman != null)
			{
				list.Add(c.Townswoman);
			}
		}
		return (list.Count <= 0) ? null : list[MBRandom.RandomInt(list.Count)];
	}

	private static CharacterObject Bandit(Settlement near)
	{
		try
		{
			Vec2 pos = MobileParty.MainParty.GetPosition2D;
			Hideout hideout = (from x in Hideout.All
				where x != null && x.Settlement != null && x.Settlement.Culture != null
				orderby x.Settlement.GetPosition2D.DistanceSquared(pos)
				select x).FirstOrDefault();
			Clan clan = Company.OutlawClan(near ?? hideout?.Settlement);
			return (clan ?? Clan.BanditFactions.FirstOrDefault((Clan c) => c.StringId.Contains("looter")) ?? Clan.BanditFactions.FirstOrDefault())?.BasicTroop;
		}
		catch
		{
			return null;
		}
	}

	private Vec3 PickSpot(Agent me)
	{
		List<Vec3> list = (from a in base.Mission.Agents
			where a != me && a.IsHuman && a.IsActive() && !a.HasMount
			select a.Position).Where(delegate(Vec3 p)
		{
			float num = p.Distance(me.Position);
			return num > 14f && num < 45f;
		}).ToList();
		if (list.Count > 0)
		{
			return list[MBRandom.RandomInt(list.Count)];
		}
		Vec3 lookDirection = me.LookDirection;
		lookDirection.z = 0f;
		return me.Position + lookDirection * 12f;
	}

	private Agent Spawn(CharacterObject ch, Vec3 pos, Vec3 face, Equipment eq, bool civilian, Team team)
	{
		try
		{
			Vec3 position = pos;
			try
			{
				position.z = base.Mission.Scene.GetGroundHeightAtPosition(pos);
			}
			catch
			{
			}
			Vec2 direction = face.AsVec2;
			if (direction.LengthSquared < 0.01f)
			{
				direction = new Vec2(0f, 1f);
			}
			direction.Normalize();
			AgentBuildData agentBuildData = new AgentBuildData(ch).TroopOrigin(new SimpleAgentOrigin(ch)).InitialPosition(in position).InitialDirection(in direction)
				.NoHorses(noHorses: true);
			if (eq != null)
			{
				agentBuildData = agentBuildData.Equipment(eq);
			}
			else if (civilian)
			{
				agentBuildData = agentBuildData.Equipment(ch.FirstCivilianEquipment);
			}
			if (civilian)
			{
				agentBuildData = agentBuildData.CivilianEquipment(civilianEquipment: true);
			}
			if (team != null)
			{
				agentBuildData = agentBuildData.Team(team);
			}
			return base.Mission.SpawnAgent(agentBuildData, false, (Equipment)null, (ItemObject)null);
		}
		catch (Exception ex)
		{
			Cfg.Log("radiant spawn: " + ex.Message);
			return null;
		}
	}

	private void Walk(Agent a, Vec3 to)
	{
		try
		{
			WorldPosition position = new WorldPosition(base.Mission.Scene, UIntPtr.Zero, to, hasValidZ: false);
			a.SetScriptedPosition(ref position, addHumanLikeDelay: false);
		}
		catch
		{
		}
	}

	private static string Bearing(Agent me, Vec3 target)
	{
		Vec2 asVec = (target - me.Position).AsVec2;
		Vec2 asVec2 = me.LookDirection.AsVec2;
		if (asVec.LengthSquared < 0.01f || asVec2.LengthSquared < 0.01f)
		{
			return "away";
		}
		asVec.Normalize();
		asVec2.Normalize();
		float num = asVec.x * asVec2.x + asVec.y * asVec2.y;
		float num2 = asVec2.x * asVec.y - asVec2.y * asVec.x;
		if (num > 0.7f)
		{
			return "ahead";
		}
		if (num < -0.5f)
		{
			return "behind you";
		}
		return (!(num2 > 0f)) ? "to your right" : "to your left";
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
