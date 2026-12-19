using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.AgentOrigins;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace WesterosKings;

public class TownErrandLogic : MissionLogic
{
	private float _t;

	private float _hint;

	private float _stay;

	private int _phase;

	private Vec3 _spot;

	private TownErrand _e;

	private Agent _giver;

	private readonly List<Agent> _crowd = new List<Agent>();

	private readonly HashSet<Agent> _served = new HashSet<Agent>();

	public override void OnMissionTick(float dt)
	{
		try
		{
			_t += dt;
			if (_phase == 0)
			{
				if (_t > 3f)
				{
					TryStage();
				}
			}
			else
			{
				if (_phase != 1 && _phase != 2)
				{
					return;
				}
				Agent mainAgent = base.Mission.MainAgent;
				if (mainAgent == null || !mainAgent.IsActive())
				{
					return;
				}
				float num = mainAgent.Position.Distance(_spot);
				if (_phase == 1)
				{
					if ((_hint += dt) > 5f)
					{
						_hint = 0f;
						Quick(_e.Place + ": " + (int)num + " paces " + Bearing(mainAgent) + ".");
					}
					if (num < 8f)
					{
						Arrive();
					}
				}
				else if (_e.Task == "give")
				{
					foreach (Agent item in _crowd)
					{
						if (item.IsActive() && !_served.Contains(item) && item.Position.Distance(mainAgent.Position) < 2.2f)
						{
							_served.Add(item);
							Quick(Thanks(item));
							try
							{
								Vec3 position = item.Position + (item.Position - _spot).NormalizedCopy() * 14f;
								WorldPosition position2 = new WorldPosition(base.Mission.Scene, UIntPtr.Zero, position, hasValidZ: false);
								item.SetScriptedPosition(ref position2, addHumanLikeDelay: false);
							}
							catch
							{
							}
						}
					}
					int num2 = Math.Max(1, (int)Math.Ceiling((double)_crowd.Count * 0.7));
					if (_crowd.Count == 0 || _served.Count >= num2)
					{
						Finish(full: true);
					}
				}
				else
				{
					if (num < 12f)
					{
						_stay += dt;
					}
					if ((_hint += dt) > 20f && _stay < (float)Cfg.S.TownErrandStaySeconds)
					{
						_hint = 0f;
						Quick(_e.Activity + " - " + (int)((float)Cfg.S.TownErrandStaySeconds - _stay) + "s more. (Alt+T to talk.)");
					}
					if (_stay >= (float)Cfg.S.TownErrandStaySeconds)
					{
						Finish(full: true);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("errand scene: " + ex.Message);
			_phase = 3;
		}
	}

	private void TryStage()
	{
		_phase = 3;
		TownErrand current = TownErrand.Current;
		if (current == null || current.Done || current.Staged || Settlement.CurrentSettlement != current.Town)
		{
			return;
		}
		string text = null;
		try
		{
			text = ((CampaignMission.Current == null || CampaignMission.Current.Location == null) ? null : CampaignMission.Current.Location.StringId);
		}
		catch
		{
		}
		if (text != current.Where && (!(text == "center") || !(current.Where != "lordshall") || !(current.Where != "tavern") || !(current.Where != "arena")))
		{
			return;
		}
		Agent me = base.Mission.MainAgent;
		if (me == null)
		{
			return;
		}
		_e = current;
		current.Staged = true;
		_spot = PickSpot(me);
		Team team = (from a in base.Mission.Agents
			where a != me && a.IsHuman && a.IsActive() && a.Team != null
			select a.Team).FirstOrDefault() ?? base.Mission.PlayerTeam;
		Hero g = current.Giver;
		if (g != null && g != Hero.MainHero)
		{
			_giver = base.Mission.Agents.FirstOrDefault((Agent a) => a.IsActive() && a.Character == g.CharacterObject);
			if (_giver == null)
			{
				_giver = Spawn(g.CharacterObject, me.Position + Side(me) * 1.6f, team);
			}
			if (_giver != null)
			{
				Walk(_giver, _spot + new Vec3(1.2f, 0.8f));
			}
		}
		List<CharacterObject> list = CrowdCharacters(current).ToList();
		for (int i = 0; i < current.Count; i++)
		{
			if (list.Count <= 0)
			{
				break;
			}
			float num = (float)((double)(i * 2) * Math.PI / (double)Math.Max(1, current.Count)) + MBRandom.RandomFloat * 0.5f;
			float num2 = 2.5f + MBRandom.RandomFloat * 3.5f;
			Vec3 pos = _spot + new Vec3((float)Math.Cos(num) * num2, (float)Math.Sin(num) * num2);
			Agent agent = Spawn(list[MBRandom.RandomInt(list.Count)], pos, team);
			if (agent != null)
			{
				_crowd.Add(agent);
			}
		}
		_phase = 1;
		string text2 = ((g == null) ? null : g.Name.ToString());
		Cfg.Log("Errand staged at " + current.Place + " (" + text + "): " + _crowd.Count + " people, " + (int)me.Position.Distance(_spot) + "m away.");
		Pace.Inquiry(new InquiryData(current.Place, ((text2 == null) ? string.Empty : (text2 + " leads you toward " + current.Place + ".\n\n")) + ((current.Description.Length <= 0) ? string.Empty : (current.Description + "\n\n")) + ((!(current.Task == "give")) ? ("Stay a while: " + current.Activity + ".") : ("Go among them: " + current.Activity + ".")) + "\nAlt+T to talk to anyone there.", isAffirmativeOptionShown: true, isNegativeOptionShown: false, "Go", string.Empty, null, null, string.Empty), pause: true);
	}

	private void Arrive()
	{
		_phase = 2;
		Quick((!(_e.Task == "give")) ? ("You've reached " + _e.Place + ".") : ("You've reached " + _e.Place + ". Go to each of them."));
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

	private void Finish(bool full)
	{
		if (_phase == 4)
		{
			return;
		}
		_phase = 4;
		Errands errands = ((Campaign.Current == null) ? null : Errands.I);
		if (errands != null)
		{
			Errands.I.FinishTownErrand(_e, _served.Count, full);
		}
		if (!full || _giver == null || !_giver.IsActive())
		{
			return;
		}
		try
		{
			_giver.SetLookAgent(base.Mission.MainAgent);
		}
		catch
		{
		}
	}

	protected override void OnEndMission()
	{
		base.OnEndMission();
		try
		{
			if (_e != null && !_e.Done && (_phase == 1 || _phase == 2))
			{
				Finish(full: false);
			}
		}
		catch
		{
		}
	}

	private Vec3 PickSpot(Agent me)
	{
		List<Vec3> list = (from a in base.Mission.Agents
			where a != me && a.IsHuman && a.IsActive() && !a.HasMount
			select a.Position).Where(delegate(Vec3 p)
		{
			float num = p.Distance(me.Position);
			return num > 18f && num < 60f;
		}).ToList();
		if (list.Count > 0)
		{
			return list[MBRandom.RandomInt(list.Count)];
		}
		List<Vec3> list2 = (from a in base.Mission.Agents
			where a != me && a.IsHuman && a.IsActive()
			select a.Position into p
			orderby p.Distance(me.Position) descending
			where p.Distance(me.Position) < 80f
			select p).ToList();
		return (list2.Count <= 0) ? (me.Position + me.LookDirection * 12f) : list2[0];
	}

	private IEnumerable<CharacterObject> CrowdCharacters(TownErrand e)
	{
		CultureObject culture = e.Town.Culture;
		List<CharacterObject> list = new List<CharacterObject>();
		string w = (e.Crowd + " " + e.Activity).ToLowerInvariant();
		bool flag = new string[10] { "beggar", "poor", "hungry", "starv", "orphan", "sick", "alms", "bread", "smallfolk", "needy" }.Any((string x) => w.Contains(x));
		bool flag2 = new string[5] { "guard", "soldier", "watch", "gold cloak", "men-at-arms" }.Any((string x) => w.Contains(x));
		Action<CharacterObject> action = delegate(CharacterObject x)
		{
			if (x != null)
			{
				list.Add(x);
			}
		};
		if (flag)
		{
			action(culture.Beggar);
			action(culture.FemaleBeggar);
		}
		if (flag2)
		{
			action(culture.Guard);
		}
		if (!flag || w.Contains("folk") || w.Contains("children") || w.Contains("women") || list.Count == 0)
		{
			action(culture.Townsman);
			action(culture.Townswoman);
		}
		return list;
	}

	private Agent Spawn(CharacterObject ch, Vec3 pos, Team team)
	{
		try
		{
			Vec2 direction = (_spot - pos).AsVec2;
			if (direction.LengthSquared < 0.01f)
			{
				direction = new Vec2(1f, 0f);
			}
			direction.Normalize();
			Vec3 position = pos;
			position.z = base.Mission.Scene.GetGroundHeightAtPosition(pos);
			AgentBuildData agentBuildData = new AgentBuildData(ch).TroopOrigin(new SimpleAgentOrigin(ch)).InitialPosition(in position).InitialDirection(in direction)
				.Equipment(ch.FirstCivilianEquipment)
				.CivilianEquipment(civilianEquipment: true)
				.NoHorses(noHorses: true);
			if (team != null)
			{
				agentBuildData = agentBuildData.Team(team);
			}
			return base.Mission.SpawnAgent(agentBuildData, false, (Equipment)null, (ItemObject)null);
		}
		catch (Exception ex)
		{
			Cfg.Log("errand spawn: " + ex.Message);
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
		catch (Exception ex)
		{
			Cfg.Log("errand walk: " + ex.Message);
		}
	}

	private static Vec3 Side(Agent me)
	{
		Vec3 lookDirection = me.LookDirection;
		return new Vec3(0f - lookDirection.y, lookDirection.x);
	}

	private string Bearing(Agent me)
	{
		Vec2 asVec = (_spot - me.Position).AsVec2;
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

	private string Thanks(Agent a)
	{
		bool isFemale = a.IsFemale;
		string[] array = ((_e.Task == "give") ? new string[5] { "takes it with both hands and murmurs a blessing.", "bows low. \"The Seven keep you, m'lord.\"", "can't speak for a moment, then nods her thanks.", "grins up at you, gap-toothed.", "presses your hand before shuffling off." } : new string[1] { "nods to you." });
		string text = array[MBRandom.RandomInt(array.Length)];
		if (!isFemale)
		{
			text = text.Replace(" her ", " his ");
		}
		return ((!isFemale) ? "A man " : "A woman ") + text;
	}

	private static void Quick(string text)
	{
		try
		{
			MBInformationManager.AddQuickInformation(new TextObject("{=!}" + text), 2500, null, null, string.Empty);
		}
		catch
		{
			Cfg.Say(text);
		}
	}
}
