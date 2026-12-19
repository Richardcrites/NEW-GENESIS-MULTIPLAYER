using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.AgentOrigins;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace WesterosKings;

internal static class SceneCast
{
	public static Agent Find(Hero h)
	{
		Mission current = Mission.Current;
		if (current == null || h == null)
		{
			return null;
		}
		return current.Agents.FirstOrDefault((Agent a) => a.IsHuman && a.IsActive() && a.Character == h.CharacterObject);
	}

	public static Agent Spawn(CharacterObject ch, Vec3 pos, Vec3 face, Equipment eq, bool civilian, Team team = null)
	{
		Mission current = Mission.Current;
		if (current == null || ch == null)
		{
			return null;
		}
		try
		{
			Vec3 position = pos;
			try
			{
				position.z = current.Scene.GetGroundHeightAtPosition(pos);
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
			Agent mainAgent = current.MainAgent;
			team = team ?? mainAgent?.Team ?? (from a in current.Agents
				where a.IsHuman && a.IsActive() && a.Team != null
				select a.Team).FirstOrDefault();
			AgentBuildData agentBuildData = new AgentBuildData(ch).TroopOrigin(new SimpleAgentOrigin(ch)).InitialPosition(in position).InitialDirection(in direction)
				.NoHorses(noHorses: true);
			if (eq != null)
			{
				agentBuildData = agentBuildData.Equipment(eq);
			}
			if (civilian)
			{
				agentBuildData = agentBuildData.CivilianEquipment(civilianEquipment: true);
			}
			if (team != null)
			{
				agentBuildData = agentBuildData.Team(team);
			}
			return current.SpawnAgent(agentBuildData, false, (Equipment)null, (ItemObject)null);
		}
		catch (Exception ex)
		{
			Cfg.Log(string.Concat("scene spawn ", ch.Name, ": ", ex.Message));
			return null;
		}
	}

	public static bool ArenaFloor(out Vec3 spot, out Vec3 face)
	{
		spot = Vec3.Zero;
		face = new Vec3(0f, 1f);
		try
		{
			Mission current = Mission.Current;
			if (current == null || current.Scene == null)
			{
				return false;
			}
			string text = null;
			try
			{
				text = ((CampaignMission.Current == null || CampaignMission.Current.Location == null) ? null : CampaignMission.Current.Location.StringId);
			}
			catch
			{
			}
			if (text != "arena")
			{
				return false;
			}
			List<Vec3> list = (from e in current.Scene.FindEntitiesWithTag("sp_arena")
				select e.GlobalPosition).ToList();
			if (list.Count == 0)
			{
				list = (from e in current.Scene.FindEntitiesWithTag("sp_arena_respawn")
					select e.GlobalPosition).ToList();
			}
			if (list.Count == 0)
			{
				return false;
			}
			Vec3 mid = Vec3.Zero;
			foreach (Vec3 item in list)
			{
				mid += item;
			}
			mid *= 1f / (float)list.Count;
			Vec3 vec = list.OrderBy((Vec3 p) => p.DistanceSquared(mid)).First();
			Vec3 vec2 = mid - vec;
			vec2.z = 0f;
			if (vec2.Length < 0.5f)
			{
				vec2 = new Vec3(0f, 1f);
			}
			vec2.Normalize();
			spot = mid - vec2 * 4f;
			try
			{
				spot.z = current.Scene.GetGroundHeightAtPosition(spot);
			}
			catch
			{
			}
			face = vec2;
			return true;
		}
		catch (Exception ex)
		{
			Cfg.Log("arena floor: " + ex.Message);
			return false;
		}
	}

	public static Agent Bring(Hero h, float paces = 3f, bool civilian = false)
	{
		Agent agent = Find(h);
		if (agent != null)
		{
			return agent;
		}
		Agent agent2 = ((Mission.Current == null) ? null : Mission.Current.MainAgent);
		if (agent2 == null || h == null)
		{
			return null;
		}
		Vec3 vec = agent2.LookDirection;
		vec.z = 0f;
		if (vec.Length < 0.1f)
		{
			vec = new Vec3(0f, 1f);
		}
		vec.Normalize();
		agent = Spawn(h.CharacterObject, agent2.Position + vec * paces, -vec, (!civilian) ? h.BattleEquipment : h.CivilianEquipment, civilian);
		if (agent != null)
		{
			Cfg.Log(string.Concat(h.Name, " brought into the scene."));
		}
		return agent;
	}

	public static void Act(Agent a, string action)
	{
		try
		{
			if (a != null && a.IsActive())
			{
				ActionIndexCache actionIndexCache = ((!(action == "act_none")) ? ActionIndexCache.Create(action) : ActionIndexCache.act_none);
				a.SetActionChannel(0, in actionIndexCache, ignorePriority: true, (AnimFlags)0uL);
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("anim " + action + ": " + ex.Message);
		}
	}

	// Changing an agent's action set rebuilds its animation state. The conversation camera
	// (SandBox MissionConversationCameraView) reads every conversation agent's skeleton each
	// frame, and a set change in the middle of a conversation can leave it reading freed bone
	// data: an AccessViolationException in MakeAgentLookToSpeaker. So while a conversation is
	// running, set changes are held back and applied by Flush() once it is over.
	private static readonly List<KeyValuePair<Agent, Action>> _held = new List<KeyValuePair<Agent, Action>>();

	public static bool Talking()
	{
		try
		{
			return Campaign.Current != null && Campaign.Current.ConversationManager != null && Campaign.Current.ConversationManager.IsConversationInProgress;
		}
		catch
		{
			return false;
		}
	}

	private static bool Hold(Agent a, Action change)
	{
		if (!Talking())
		{
			return false;
		}
		_held.RemoveAll((KeyValuePair<Agent, Action> x) => x.Key == a);
		_held.Add(new KeyValuePair<Agent, Action>(a, change));
		return true;
	}

	// Call from mission ticks. Applies held set changes once no conversation is running.
	public static void Flush()
	{
		if (_held.Count == 0 || Talking())
		{
			return;
		}
		List<KeyValuePair<Agent, Action>> list = new List<KeyValuePair<Agent, Action>>(_held);
		_held.Clear();
		foreach (KeyValuePair<Agent, Action> item in list)
		{
			try
			{
				if (item.Key != null && item.Key.Mission == Mission.Current && item.Key.IsActive())
				{
					item.Value();
				}
			}
			catch (Exception ex)
			{
				Cfg.Log("held action set: " + ex.Message);
			}
		}
	}

	public static void ClearHeld()
	{
		_held.Clear();
	}

	public static bool UseSet(Agent a, string code)
	{
		if (Hold(a, delegate
		{
			UseSet(a, code);
		}))
		{
			return false;
		}
		try
		{
			MBActionSet actionSet = MBActionSet.InvalidActionSet;
			try
			{
				actionSet = MBGlobals.GetActionSetWithSuffix(a.Monster, a.IsFemale, (!code.StartsWith("as_human")) ? ("_" + code) : code.Substring("as_human".Length));
			}
			catch
			{
			}
			if (!actionSet.IsValid)
			{
				actionSet = MBGlobals.GetActionSet(code);
			}
			if (!actionSet.IsValid)
			{
				Cfg.Log("no action set " + code);
				return false;
			}
			AnimationSystemData animationSystemData = a.Monster.FillAnimationSystemData(actionSet, a.Character.GetStepSize(), hasClippingPlane: false);
			a.SetActionSet(ref animationSystemData);
			return true;
		}
		catch (Exception ex)
		{
			Cfg.Log("action set " + code + ": " + ex.Message);
			return false;
		}
	}

	public static void OwnSet(Agent a)
	{
		if (Hold(a, delegate
		{
			OwnSet(a);
		}))
		{
			return;
		}
		try
		{
			AnimationSystemData animationSystemData = a.Monster.FillAnimationSystemData(a.Character.GetStepSize(), hasClippingPlane: false, a.IsFemale);
			a.SetActionSet(ref animationSystemData);
		}
		catch (Exception ex)
		{
			Cfg.Log("own action set: " + ex.Message);
		}
	}

	// True if the agent's current action set has an animation clip for this action. Playing an
	// action the set lacks does not fail: the engine plays some other clip instead (for an
	// unarmed agent that is often a punch).
	public static bool Has(Agent a, string action)
	{
		try
		{
			ActionIndexCache actionIndexCache = ActionIndexCache.Create(action);
			return a != null && a.ActionSet.IsValid && MBActionSet.CheckActionAnimationClipExists(a.ActionSet, in actionIndexCache);
		}
		catch
		{
			return false;
		}
	}

	private static readonly Dictionary<string, string> _setForAction = new Dictionary<string, string>();

	// Find a human action set, on the agent's skeleton and preferably for its gender, that has a
	// clip for this action. Null if no set has it.
	public static string FindSet(Agent a, string action)
	{
		string key = action + (a.IsFemale ? "|f" : "|m");
		if (_setForAction.TryGetValue(key, out var value))
		{
			return value;
		}
		string text = null;
		try
		{
			ActionIndexCache actionIndexCache = ActionIndexCache.Create(action);
			string skeleton = (a.ActionSet.IsValid ? a.ActionSet.GetSkeletonName() : null);
			string fallback = null;
			int numberOfActionSets = MBActionSet.GetNumberOfActionSets();
			for (int i = 0; i < numberOfActionSets; i++)
			{
				MBActionSet actionSetWithIndex = MBActionSet.GetActionSetWithIndex(i);
				if (!actionSetWithIndex.IsValid)
				{
					continue;
				}
				string name = actionSetWithIndex.GetName();
				if (name == null || !name.StartsWith("as_human") || (skeleton != null && actionSetWithIndex.GetSkeletonName() != skeleton) || !MBActionSet.CheckActionAnimationClipExists(actionSetWithIndex, in actionIndexCache))
				{
					continue;
				}
				if (name.Contains("female") == a.IsFemale)
				{
					text = name;
					break;
				}
				fallback = fallback ?? name;
			}
			text = text ?? fallback;
		}
		catch (Exception ex)
		{
			Cfg.Log("find action set for " + action + ": " + ex.Message);
		}
		_setForAction[key] = text;
		return text;
	}

	public static bool ApplySet(Agent a, string name)
	{
		if (Talking())
		{
			return false;
		}
		try
		{
			MBActionSet actionSet = MBActionSet.GetActionSet(name);
			if (!actionSet.IsValid)
			{
				return false;
			}
			AnimationSystemData animationSystemData = a.Monster.FillAnimationSystemData(actionSet, a.Character.GetStepSize(), hasClippingPlane: false);
			a.SetActionSet(ref animationSystemData);
			return true;
		}
		catch (Exception ex)
		{
			Cfg.Log("action set " + name + ": " + ex.Message);
			return false;
		}
	}

	public static string SetFor(string action)
	{
		return (action == null || !action.StartsWith("act_dungeon_prisoner_")) ? null : "as_human_hideout_bandit";
	}

	public static void Say(string text, Hero who = null, int ms = 4000)
	{
		try
		{
			MBInformationManager.AddQuickInformation(new TextObject("{=!}" + text), ms, who?.CharacterObject, null, string.Empty);
		}
		catch
		{
			Cfg.Say(text);
		}
	}
}
