using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ObjectSystem;

namespace WesterosKings;

public class CeremonyLogic : MissionLogic
{
	private float _t;

	private int _step = -1;

	private Agent _knight;

	private Agent _me;

	private Agent _septon;

	private List<Tuple<string, string>> _lines;

	private bool _done;

	private bool _ai;

	private bool _aiTried;

	private bool _vowed;

	private bool _typing;

	private bool _asked;

	private float _sinceVow;

	private float _keyWait;

	private readonly List<Hero> _witnesses = new List<Hero>();

	private static readonly string[] Cheers = new string[4] { "act_cheer_1", "act_cheer_2", "act_cheer_3", "act_cheer_4" };

	private static Knighting K => Knighting.I;

	private static CharacterObject Septon()
	{
		try
		{
			MBObjectManager instance = MBObjectManager.Instance;
			return instance.GetObject<CharacterObject>("bannerkings_preacher_seven_1") ?? instance.GetObject<CharacterObject>("bannerkings_preacher_seven_2");
		}
		catch
		{
			return null;
		}
	}

	public override void OnMissionTick(float dt)
	{
		if (_done)
		{
			return;
		}
		_t += dt;
		try
		{
			if (_step < 0)
			{
				Stage();
				return;
			}
			if (_step == 1 && _t > 1.6f && _me != null)
			{
				SceneCast.Act(_me, "act_main_story_conspirator_kneel_down_1_continue");
			}
			int num = ((_lines.Count > 0 && _lines[0].Item1 == "septon") ? 1 : 0);
			if (!_aiTried && _step >= num && ((_step <= 0) ? (_t > 0.5f) : (_t > 6.5f)) && _knight != null && Cfg.S.CeremonyAIWords)
			{
				_aiTried = true;
				_ai = BeginAI();
				_t = 0f;
			}
			if (_ai)
			{
				TickAI(dt);
			}
			else if (_step < _lines.Count)
			{
				if (!(_t < ((_step != 0) ? 6.5f : 0.5f)))
				{
					Tuple<string, string> tuple = _lines[_step];
					Hero knight = K.Knight;
					if (tuple.Item1 == "septon" && _septon != null)
					{
						SceneCast.Act(_septon, "act_cutscene_heir_coming_of_age_father");
					}
					SceneCast.Say((!(tuple.Item1 == "septon")) ? tuple.Item2 : ("The septon: " + tuple.Item2), (tuple.Item1 == "knight") ? knight : ((!(tuple.Item1 == "you")) ? null : Hero.MainHero));
					if (tuple.Item1 == "you" && _me != null)
					{
						SceneCast.Act(_me, "act_main_story_conspirator_kneel_down_1_continue");
					}
					_step++;
					_t = 0f;
				}
			}
			else if (_t > 3f)
			{
				Finish(speak: true);
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("ceremony scene: " + ex);
			_done = true;
			if (_me != null)
			{
				try
				{
					_me.Controller = AgentControllerType.Player;
				}
				catch
				{
				}
			}
			K.After(_witnesses);
		}
	}

	private void Stage()
	{
		if (_t < 2.5f)
		{
			return;
		}
		Hero knight = K.Knight;
		_me = base.Mission.MainAgent;
		_knight = SceneCast.Find(knight);
		if (_knight == null && _me != null && _t > 4f)
		{
			_knight = SceneCast.Bring(knight);
		}
		if ((_me == null || _knight == null) && _t < 8f)
		{
			return;
		}
		_lines = Knighting.Lines(K.Kind);
		CharacterObject characterObject = default(CharacterObject);
		foreach (Agent agent in base.Mission.Agents)
		{
			object obj2;
			if (agent.IsHuman)
			{
				object obj = agent.Character as CharacterObject;
				if (obj != null)
				{
					characterObject = (CharacterObject)obj;
					obj = characterObject;
				}
				if (obj != null)
				{
					obj2 = characterObject.HeroObject;
					goto IL_00fa;
				}
			}
			obj2 = null;
			goto IL_00fa;
			IL_00fa:
			Hero hero = (Hero)obj2;
			if (hero != null && hero != Hero.MainHero && hero != knight && hero.IsLord && !_witnesses.Contains(hero))
			{
				_witnesses.Add(hero);
			}
		}
		if (_knight != null && _me != null)
		{
			Vec3 position = _knight.Position;
			Vec3 vec = _knight.LookDirection;
			vec.z = 0f;
			if (vec.Length < 0.1f)
			{
				vec = new Vec3(0f, 1f);
			}
			vec.Normalize();
			_me.TeleportToPosition(position + vec * 1.3f);
			_me.LookDirection = -vec;
			try
			{
				WorldPosition position2 = new WorldPosition(base.Mission.Scene, position);
				_knight.SetScriptedPosition(ref position2, addHumanLikeDelay: false);
			}
			catch
			{
			}
			_knight.SetLookAgent(_me);
			_me.Controller = AgentControllerType.None;
			SceneCast.Act(_me, "act_main_story_conspirator_kneel_down_1");
			SceneCast.Act(_knight, "act_cutscene_heir_coming_of_age_father");
			if (K.Kind == CerKind.Sept)
			{
				CharacterObject characterObject2 = Septon();
				if (characterObject2 != null)
				{
					Vec3 vec2 = new Vec3(0f - vec.y, vec.x);
					_septon = SceneCast.Spawn(characterObject2, position + vec2 * 1.4f + vec * 0.4f, (_me.Position - (position + vec2 * 1.4f)).NormalizedCopy(), characterObject2.FirstCivilianEquipment, civilian: true);
					if (_septon != null)
					{
						_septon.SetLookAgent(_me);
					}
				}
			}
		}
		_step = 0;
		_t = 0f;
	}

	private bool BeginAI()
	{
		Hero knight = K.Knight;
		if (knight == null || !Aii.Present)
		{
			return false;
		}
		Aii.Listen(knight);
		Hero mainHero = Hero.MainHero;
		string text = ((K.Kind == CerKind.Sept) ? "in the sept, before the altar of the Seven, with witnesses watching; your squire kept their vigil through the night and the septon has just anointed them with the seven oils" : ((K.Kind != CerKind.Roadside) ? "on the field after battle, among the dead, for their valor this day" : "by the roadside, with no sept, no septon and no oils, as a hedge knight makes a knight"));
		string situation = string.Concat("You are knighting your squire ", mainHero.Name, ", ", text, ". They kneel before you now. Speak the knighting yourself. Lay your sword on their shoulder and say these words exactly, in this order: \"In the name of the Warrior, I charge you to be brave. In the name of the Father, I charge you to be just. In the name of the Mother, I charge you to defend the innocent.\" After the charges you may say a few words of your own about what you have seen in them. Then ask them to swear. When they have sworn, touch your sword to their other shoulder and say exactly: \"", Knighting.AriseLine, "\" Say it only once they have sworn. What you know of them: ", K.Context());
		bool flag = Aii.Approach(knight, situation);
		Cfg.Log(string.Concat("Ceremony AI: ", knight.Name, " speaks the knighting - ", (!flag) ? "refused, using the written words" : "started"));
		if (flag)
		{
			Cfg.Say(string.Concat(knight.Name, " speaks the words. (Press ", (!Cfg.S.RoadTalkNeedsAlt) ? string.Empty : "Alt+", Cfg.S.RoadTalkKey, " to answer him.)"));
		}
		return flag;
	}

	private void TickAI(float dt)
	{
		Hero knight = K.Knight;
		string text = Hero.MainHero.FirstName.ToString().ToLowerInvariant();
		Tuple<string, string> result;
		while (Aii.Spoken.TryDequeue(out result))
		{
			string text2 = (result.Item2 ?? string.Empty).ToLowerInvariant();
			if ((text2.Contains("arise") || text2.Contains("rise, ser") || (text2.Contains("rise") && text2.Contains("ser " + text))) && (_vowed || _t > 45f))
			{
				Finish(speak: false);
				return;
			}
			if (!_vowed && !_typing && (text2.Contains("swear") || text2.Contains("vow") || text2.TrimEnd().EndsWith("?")))
			{
				_asked = true;
				AskVow(knight);
			}
		}
		if (_vowed)
		{
			_sinceVow += dt;
		}
		if ((_keyWait -= dt) <= 0f && !_typing && Enum.TryParse<InputKey>((Cfg.S.RoadTalkKey ?? "T").Trim(), ignoreCase: true, out var result2) && result2 != InputKey.Invalid && Input.IsKeyReleased(result2) && (!Cfg.S.RoadTalkNeedsAlt || Input.IsKeyDown(InputKey.LeftAlt) || Input.IsKeyDown(InputKey.RightAlt)))
		{
			_keyWait = 1f;
			AskVow(knight);
		}
		if (!_asked && !_vowed && !_typing && _t > 120f)
		{
			_asked = true;
			AskVow(knight);
		}
		if ((_vowed && _sinceVow > 75f) || _t > 360f)
		{
			SceneCast.Say(Knighting.AriseLine, knight);
			Finish(speak: false);
		}
	}

	private void AskVow(Hero k)
	{
		if (k == null)
		{
			return;
		}
		_typing = true;
		InformationManager.ShowTextInquiry(new TextInquiryData("Your vow to " + k.Name, string.Concat("Kneeling before ", k.Name, ", you answer:"), isAffirmativeOptionShown: true, isNegativeOptionShown: true, "Speak", "Stay silent", delegate(string text)
		{
			_typing = false;
			if (!string.IsNullOrWhiteSpace(text))
			{
				if (!Aii.SayAsPlayer(text))
				{
					Cfg.Say(string.Concat(Hero.MainHero.Name, ": ", text));
					Aii.Approach(k, string.Concat("Your squire ", Hero.MainHero.Name, " kneels before you at their knighting and says: \"", text.Replace("\"", "'"), "\" Answer them, and if they have sworn, bid them arise as Ser ", Hero.MainHero.FirstName, "."));
				}
				if (!_vowed)
				{
					_vowed = true;
					_sinceVow = 0f;
					if (_me != null)
					{
						SceneCast.Act(_me, "act_main_story_conspirator_kneel_down_1_continue");
					}
				}
			}
		}, delegate
		{
			_typing = false;
		}, shouldInputBeObfuscated: false, null, string.Empty, "I swear it, by the Seven."), pauseGameActiveState: true);
	}

	private void Finish(bool speak)
	{
		if (_done)
		{
			return;
		}
		_done = true;
		try
		{
			if (_me != null)
			{
				SceneCast.Act(_me, "act_none");
				_me.Controller = AgentControllerType.Player;
			}
			foreach (Agent item in base.Mission.Agents.Where((Agent a) => a.IsHuman && a.IsActive() && a != _me && a != _knight && a != _septon).Take(40))
			{
				SceneCast.Act(item, Cheers[MBRandom.RandomInt(Cheers.Length)]);
				if (Cfg.S.CeremonyCheerSound)
				{
					try
					{
						item.MakeVoice((!(MBRandom.RandomFloat < 0.75f)) ? SkinVoiceManager.VoiceType.Yell : SkinVoiceManager.VoiceType.Victory, SkinVoiceManager.CombatVoiceNetworkPredictionType.NoPrediction);
					}
					catch
					{
					}
				}
			}
			if (_knight != null)
			{
				try
				{
					_knight.DisableScriptedMovement();
				}
				catch
				{
				}
			}
			if (_septon != null)
			{
				SceneCast.Act(_septon, "act_none");
			}
			Aii.Listen(null);
			K.After(_witnesses);
			if (speak && Cfg.S.CeremonyKnightSpeaks)
			{
				Aii.Approach(K.Knight, string.Concat("You have just knighted ", Hero.MainHero.Name, ". They have risen as Ser ", Hero.MainHero.FirstName, ". Go to them and speak briefly, from the heart, in your own manner: what the vows mean, what you saw in them, what you expect of them."));
			}
			Cfg.Say("Hold Tab to leave when you are ready.");
		}
		catch (Exception ex)
		{
			Cfg.Log("ceremony finish: " + ex);
			if (_me != null)
			{
				try
				{
					_me.Controller = AgentControllerType.Player;
				}
				catch
				{
				}
			}
			K.After(_witnesses);
		}
	}

	protected override void OnEndMission()
	{
		base.OnEndMission();
		if (_done)
		{
			return;
		}
		_done = true;
		if (_me != null)
		{
			try
			{
				_me.Controller = AgentControllerType.Player;
			}
			catch
			{
			}
		}
		Aii.Listen(null);
		K.After(_witnesses);
	}
}
