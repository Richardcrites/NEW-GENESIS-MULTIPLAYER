using System;
using System.Linq;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace WesterosKings;

public class StudyLogic : MissionLogic
{
	private readonly Hero _knight;

	private readonly string _subject;

	private float _t;

	private float _began;

	private float _anim;

	private float _talk;

	private int _phase;

	private Agent _me;

	private Agent _k;

	private int _book = -1;

	private bool _spoke;

	private bool _done;

	private bool _flagsSet;

	private AgentFlag _flags;

	// The reading pose actually in use this session, or null if none could be played.
	private string _usePose;

	// True if the player's action set was switched to get the pose, and must be restored.
	private bool _setSwapped;

	private static ActionIndexCache _pose;

	private static string _poseFor;

	private static string PoseName
	{
		get
		{
			string text = (Cfg.S.StudyPose ?? string.Empty).Trim();
			return (!text.StartsWith("act_")) ? "act_reader" : text;
		}
	}

	private static string PoseInUse;

	private static ActionIndexCache BookPose
	{
		get
		{
			string text = PoseInUse ?? PoseName;
			if (_poseFor != text)
			{
				_poseFor = text;
				_pose = ActionIndexCache.Create(_poseFor);
			}
			return _pose;
		}
	}

	public StudyLogic(Hero k, string subject)
	{
		_knight = k;
		_subject = subject;
	}

	private static bool Talking()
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

	public override void OnMissionTick(float dt)
	{
		SceneCast.Flush();
		if (_done)
		{
			return;
		}
		_t += dt;
		try
		{
			if (_phase == 0)
			{
				if (_t < 4f || Talking())
				{
					return;
				}
				_me = base.Mission.MainAgent;
				if (_me == null)
				{
					if (_t > 30f)
					{
						_done = true;
					}
				}
				else
				{
					_k = SceneCast.Bring(_knight, 1.4f, civilian: true);
					Begin();
				}
			}
			else
			{
				if (_phase != 1)
				{
					return;
				}
				if (_me == null || !_me.IsActive())
				{
					End("The book is put away.");
					return;
				}
				float num = ((_k == null || !_k.IsActive()) ? 0f : _k.Position.Distance(_me.Position));
				if (num > 6f)
				{
					End(string.Concat(_knight.Name, " shuts the book. \"Another time, then.\""));
					return;
				}
				if (_t - _began > 90f)
				{
					End(string.Concat(_knight.Name, " closes the book. \"Enough for today. Read it again tonight.\""));
					return;
				}
				if ((_anim += dt) > 2.5f)
				{
					_anim = 0f;
					if (_usePose != null && !Talking() && _me.MovementVelocity.LengthSquared < 0.05f && _me.GetCurrentAction(0) != BookPose)
					{
						SceneCast.Act(_me, _usePose);
					}
					if (_k != null && !Talking())
					{
						_k.SetLookAgent(_me);
						SceneCast.Act(_k, (!(MBRandom.RandomFloat < 0.5f)) ? "act_conversation_confident_positive" : "act_conversation_normal_positive");
					}
				}
				if (!_spoke && (_talk += dt) > 3f)
				{
					_spoke = true;
					Aii.Approach(_knight, string.Concat("You and your squire ", Hero.MainHero.Name, " have sat down together with a book open between you to study ", _subject, ". Teach the lesson now, in your own words: read a passage aloud or point to it, explain it, ask your squire a question or two about it. Stay with the book."));
				}
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("study: " + ex.Message);
			End(null);
		}
	}

	private void Begin()
	{
		_phase = 1;
		_began = _t;
		try
		{
			_me.TryToSheathWeaponInHand(Agent.HandIndex.MainHand, Agent.WeaponWieldActionType.WithAnimation);
		}
		catch
		{
		}
		try
		{
			_me.TryToSheathWeaponInHand(Agent.HandIndex.OffHand, Agent.WeaponWieldActionType.WithAnimation);
		}
		catch
		{
		}
		try
		{
			_flags = _me.GetAgentFlags();
			_me.SetAgentFlags(_flags & ~(AgentFlag.CanAttack | AgentFlag.CanKick));
			_flagsSet = true;
		}
		catch (Exception ex)
		{
			Cfg.Log("study flags: " + ex.Message);
		}
		string text = (Cfg.S.StudyBookHand ?? "right").Trim().ToLowerInvariant();
		if (text != "none")
		{
			try
			{
				_book = _me.AddSynchedPrefabComponentToBone((!(text == "left")) ? "carry_book" : "carry_book_left", (!(text == "left")) ? _me.Monster.MainHandItemBoneIndex : _me.Monster.OffHandItemBoneIndex);
			}
			catch (Exception ex2)
			{
				Cfg.Log("study book: " + ex2.Message);
			}
		}
		_usePose = PickPose();
		if (_usePose != null)
		{
			SceneCast.Act(_me, _usePose);
		}
		Cfg.Log("Study pose: " + (_usePose ?? "none") + ", book " + text + ".");
		if (_k != null)
		{
			try
			{
				_k.SetLookAgent(_me);
				_me.SetLookAgent(_k);
			}
			catch
			{
			}
			try
			{
				_k.SetIsAIPaused(isPaused: true);
			}
			catch
			{
			}
		}
		SceneCast.Say(string.Concat(_knight.Name, " opens the book before you. \"", Opening(_subject), "\""), _knight);
		Cfg.Log("Study begun: " + _subject + ((_k != null) ? string.Empty : " (he couldn't be brought into the scene)") + ".");
	}

	// The configured pose first, then the two known reading poses. Use one the player's current
	// action set can play; failing that, switch to an action set that has one. Never play an
	// action the set lacks: the engine substitutes another clip, typically a punch.
	private string PickPose()
	{
		List<string> list = new List<string> { PoseName, "act_reader", "act_childhood_book" }.Distinct().ToList();
		string text = null;
		try
		{
			text = (_me.ActionSet.IsValid ? _me.ActionSet.GetName() : "?");
		}
		catch
		{
		}
		foreach (string item in list)
		{
			if (SceneCast.Has(_me, item))
			{
				PoseInUse = item;
				return item;
			}
		}
		foreach (string item2 in list)
		{
			string text2 = SceneCast.FindSet(_me, item2);
			if (text2 != null && SceneCast.ApplySet(_me, text2) && SceneCast.Has(_me, item2))
			{
				_setSwapped = true;
				PoseInUse = item2;
				Cfg.Log("Study pose " + item2 + " isn't in " + text + "; using action set " + text2 + ".");
				return item2;
			}
		}
		if (_setSwapped)
		{
			SceneCast.OwnSet(_me);
			_setSwapped = false;
		}
		PoseInUse = null;
		Cfg.Log("Study: no action set has " + string.Join(", ", list) + " - standing instead of reading.");
		return null;
	}

	private static string Opening(string s)
	{
		string text = (s ?? string.Empty).ToLowerInvariant();
		if (text.Contains("herald") || text.Contains("lineage"))
		{
			return "Every house has its arms, and every arms its story. Start with the sun and spear.";
		}
		if (text.Contains("history"))
		{
			return "Read, and remember: those who forget the Conquest are doomed to bend the knee twice.";
		}
		if (text.Contains("law"))
		{
			return "The king's justice, the lord's, and the Faith's - learn where one ends and the next begins.";
		}
		if (text.Contains("courtesy") || text.Contains("manner"))
		{
			return "A knight is judged in the hall as much as in the field. Read.";
		}
		if (text.Contains("tactic") || text.Contains("war") || text.Contains("battle"))
		{
			return "Here - how the Young Dragon took Dorne, and how Dorne took it back.";
		}
		if (text.Contains("seven") || text.Contains("faith"))
		{
			return "The Seven-Pointed Star. A knight swears before the Warrior - learn what that means.";
		}
		if (text.Contains("medic") || text.Contains("heal") || text.Contains("wound"))
		{
			return "A maester's notes on wounds. One day it's your own blood.";
		}
		if (text.Contains("account") || text.Contains("ledger") || text.Contains("steward"))
		{
			return "Coin, grain and men. A knight with land must count all three.";
		}
		return "Your letters first. Read it to me, slowly.";
	}

	private void End(string line)
	{
		if (_done)
		{
			return;
		}
		_done = true;
		_phase = 2;
		try
		{
			if (_book >= 0 && _me != null && _me.IsActive())
			{
				_me.SetSynchedPrefabComponentVisibility(_book, visibility: false);
			}
		}
		catch
		{
		}
		try
		{
			if (_me != null && _me.IsActive())
			{
				if (_setSwapped)
				{
					SceneCast.OwnSet(_me);
					_setSwapped = false;
				}
				SceneCast.Act(_me, "act_none");
			}
		}
		catch
		{
		}
		try
		{
			if (_flagsSet && _me != null && _me.IsActive())
			{
				_me.SetAgentFlags(_flags);
			}
		}
		catch
		{
		}
		try
		{
			if (_k != null && _k.IsActive())
			{
				_k.SetIsAIPaused(isPaused: false);
				SceneCast.Act(_k, "act_none");
			}
		}
		catch
		{
		}
		if (line != null)
		{
			SceneCast.Say(line, _knight);
		}
		float secs = _t - _began;
		Hero i = _knight;
		string subj = _subject;
		Later.Run(delegate
		{
			Study.I?.Done(i, subj, secs);
		});
	}

	protected override void OnEndMission()
	{
		base.OnEndMission();
		SceneCast.ClearHeld();
		if (_phase == 1)
		{
			End(null);
		}
	}
}
