using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using AIInfluence.Modding;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace WesterosKings;

public class RoadTalkLogic
{
	private static float _cool;

	private static float _inScene;

	private static Hero _talkWith;

	private static double _talkAt;

	private static bool _typing;

	private static Mission Mission => Mission.Current;

	public static void Poll(float dt)
	{
		if ((_cool -= dt) > 0f)
		{
			return;
		}
		try
		{
			Mission current = Mission.Current;
			if (!Cfg.S.RoadTalk || current == null || current.MainAgent == null || !Drills.DrillActive)
			{
				_inScene = 0f;
				_talkWith = null;
				_typing = false;
			}
			else
			{
				if ((_inScene += dt) < 5f || !Enum.TryParse<InputKey>((Cfg.S.RoadTalkKey ?? string.Empty).Trim(), ignoreCase: true, out var result) || result == InputKey.Invalid)
				{
					return;
				}
				bool flag = Input.IsKeyDown(InputKey.LeftAlt) || Input.IsKeyDown(InputKey.RightAlt);
				if ((!Cfg.S.RoadTalkNeedsAlt || flag) && Input.IsKeyReleased(result))
				{
					_cool = 1f;
					if (_talkWith != null && CampaignTime.Now.ToHours - _talkAt < 2.0 && !_typing)
					{
						Reply();
					}
					else
					{
						Talk();
					}
				}
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("road talk: " + ex.Message);
		}
	}

	private static void Reply()
	{
		Hero h = _talkWith;
		if (h == null)
		{
			return;
		}
		_typing = true;
		InformationManager.ShowTextInquiry(new TextInquiryData("Say to " + h.Name, string.Empty, isAffirmativeOptionShown: true, isNegativeOptionShown: true, "Say it", "Ride on in silence", delegate(string text)
		{
			_typing = false;
			if (!string.IsNullOrWhiteSpace(text))
			{
				Send(h, text.Trim());
			}
		}, delegate
		{
			_typing = false;
			_talkWith = null;
		}, shouldInputBeObfuscated: false, null, string.Empty, string.Empty), pauseGameActiveState: true);
	}

	private static void Send(Hero h, string text)
	{
		_talkAt = CampaignTime.Now.ToHours;
		if (!AppDomain.CurrentDomain.GetAssemblies().Any(delegate(Assembly a)
		{
			try
			{
				return a.GetName().Name == "AIInfluence.Modding";
			}
			catch
			{
				return false;
			}
		}))
		{
			return;
		}
		try
		{
			SendImpl(h, text);
		}
		catch (Exception ex)
		{
			Cfg.Log("road talk reply: " + ex.Message);
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void SendImpl(Hero h, string text)
	{
		if (AIInfluenceApi.IsReady)
		{
			bool flag = AIInfluenceApi.Scene.SubmitPlayerLine("WesterosKings", text);
			if (!flag)
			{
				Cfg.Say(string.Concat(Hero.MainHero.Name, ": ", text));
				flag = AIInfluenceApi.Scene.ApproachPlayer("WesterosKings", h.StringId, string.Concat("You are riding with your squire ", Hero.MainHero.Name, " on the march. They have just said to you: \"", text.Replace("\"", "'"), "\" Answer them, as you ride."));
			}
			Cfg.Log(string.Concat("Road talk reply to ", h.Name, ": ", (!flag) ? "refused" : "sent"));
		}
	}

	private static void Talk()
	{
		Agent mainAgent = Mission.MainAgent;
		if (mainAgent == null)
		{
			return;
		}
		Hero hero = ((!RotEnlist.IsEnlisted) ? null : RotEnlist.EnlistedHero);
		Hero hero2 = null;
		float num = float.MaxValue;
		foreach (Agent agent in Mission.Agents)
		{
			if (agent == null || agent == mainAgent || !agent.IsHuman || !agent.IsActive())
			{
				continue;
			}
			Hero hero3 = ((!(agent.Character is CharacterObject characterObject)) ? null : characterObject.HeroObject);
			if (hero3 != null && hero3 != Hero.MainHero)
			{
				float num2 = agent.Position.DistanceSquared(mainAgent.Position);
				if (hero3 == hero)
				{
					num2 -= 10000f;
				}
				if (num2 < num)
				{
					num = num2;
					hero2 = hero3;
				}
			}
		}
		if (hero2 == null)
		{
			Cfg.Say("No one of note is near enough to talk to.");
			return;
		}
		string text = Near(mainAgent);
		string sit = ((hero2 != hero) ? string.Concat(Hero.MainHero.Name, " ") : "You are on the march, leading your company, and your squire ") + "rides up beside you on the road" + ((text == null) ? string.Empty : (" near " + text)) + ((!CampaignTime.Now.IsNightTime) ? string.Empty : ", under the stars") + ". They want a word with you. Talk with them as you ride.";
		if (!AIIApproach(hero2, sit))
		{
			Cfg.Say(string.Concat("AI Influence couldn't start a talk with ", hero2.Name, " here."));
			return;
		}
		_talkWith = hero2;
		_talkAt = CampaignTime.Now.ToHours;
		Cfg.Say(string.Concat("Press ", (!Cfg.S.RoadTalkNeedsAlt) ? string.Empty : "Alt+", Cfg.S.RoadTalkKey, " again to answer ", hero2.Name, "."));
	}

	private static string Near(Agent me)
	{
		try
		{
			MobileParty mobileParty = ((!RotEnlist.IsEnlisted || RotEnlist.EnlistedHero == null || RotEnlist.EnlistedHero.PartyBelongedTo == null) ? MobileParty.MainParty : RotEnlist.EnlistedHero.PartyBelongedTo);
			Vec2 p = mobileParty.GetPosition2D;
			return (from x in Settlement.All
				where x.IsTown || x.IsCastle || x.IsVillage
				orderby x.GetPosition2D.DistanceSquared(p)
				select x).FirstOrDefault()?.Name.ToString();
		}
		catch
		{
			return null;
		}
	}

	private static bool AIIApproach(Hero h, string sit)
	{
		if (!AppDomain.CurrentDomain.GetAssemblies().Any(delegate(Assembly a)
		{
			try
			{
				return a.GetName().Name == "AIInfluence.Modding";
			}
			catch
			{
				return false;
			}
		}))
		{
			return false;
		}
		try
		{
			return Impl(h, sit);
		}
		catch (Exception ex)
		{
			Cfg.Log("road talk AII: " + ex.Message);
			return false;
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static bool Impl(Hero h, string sit)
	{
		if (!AIInfluenceApi.IsReady)
		{
			return false;
		}
		bool flag = AIInfluenceApi.Scene.ApproachPlayer("WesterosKings", h.StringId, sit);
		Cfg.Log(string.Concat("Road talk with ", h.Name, ": ", (!flag) ? "refused" : "started"));
		return flag;
	}
}
