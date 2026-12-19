using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace WesterosKings;

public class FireLogic : MissionLogic
{
	private readonly Hero _k;

	private float _t;

	private float _keyWait;

	private bool _started;

	private bool _typing;

	public FireLogic(Hero k)
	{
		_k = k;
	}

	public override void OnMissionTick(float dt)
	{
		_t += dt;
		try
		{
			if (!_started && _t > 5f)
			{
				_started = true;
				Agent agent = SceneCast.Bring(_k, 2.5f, civilian: true);
				if (agent != null && base.Mission.MainAgent != null)
				{
					agent.SetLookAgent(base.Mission.MainAgent);
				}
				Hero mainHero = Hero.MainHero;
				string campNear = KnightMind.I.St.CampNear;
				if (Aii.Approach(_k, string.Concat("Your company has made camp for the night near ", campNear, ". You sit at the fire with your squire ", mainHero.Name, ", the day's riding done. Talk with them as you would - about the road, the realm, knighthood, your own past, what you've seen in them - in your own manner and mood. Keep it natural and unhurried.", (!Squire.I.IsMentor(_k)) ? string.Empty : (" What you know of their progress: " + Knighting.I.Context()))))
				{
					Cfg.Say(string.Concat(_k.Name, " sits down by the fire. (Press ", (!Cfg.S.RoadTalkNeedsAlt) ? string.Empty : "Alt+", Cfg.S.RoadTalkKey, " to speak to him.)"));
				}
				else
				{
					SceneCast.Say(string.Concat(_k.Name, " sits by the fire, saying little, sharpening his sword."), _k);
				}
			}
			if (!_started || _typing || (_keyWait -= dt) > 0f || !Aii.Present || !Enum.TryParse<InputKey>((Cfg.S.RoadTalkKey ?? "T").Trim(), ignoreCase: true, out var result) || result == InputKey.Invalid || !Input.IsKeyReleased(result) || (Cfg.S.RoadTalkNeedsAlt && !Input.IsKeyDown(InputKey.LeftAlt) && !Input.IsKeyDown(InputKey.RightAlt)))
			{
				return;
			}
			_keyWait = 1f;
			_typing = true;
			InformationManager.ShowTextInquiry(new TextInquiryData("Say to " + _k.Name, string.Empty, isAffirmativeOptionShown: true, isNegativeOptionShown: true, "Speak", "Never mind", delegate(string txt)
			{
				_typing = false;
				if (!string.IsNullOrWhiteSpace(txt))
				{
					if (!Aii.SayAsPlayer(txt))
					{
						Cfg.Say(string.Concat(Hero.MainHero.Name, ": ", txt));
						Aii.Approach(_k, string.Concat("At the campfire your squire ", Hero.MainHero.Name, " says to you: \"", txt.Replace("\"", "'"), "\" Answer them."));
					}
				}
			}, delegate
			{
				_typing = false;
			}, shouldInputBeObfuscated: false, null, string.Empty, string.Empty), pauseGameActiveState: true);
		}
		catch (Exception ex)
		{
			Cfg.Log("fire scene: " + ex.Message);
		}
	}
}
