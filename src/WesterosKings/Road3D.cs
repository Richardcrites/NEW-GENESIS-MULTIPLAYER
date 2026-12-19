using System;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace WesterosKings;

internal static class Road3D
{
	private static int _roadHours;

	private static int _quietDay = -1;

	private static bool _asking;

	private static InputKey _key = InputKey.Invalid;

	private static string _keyFor;

	public static CampaignTime LastSceneAt = CampaignTime.Never;

	private static string _lastWhy;

	private static InputKey Key
	{
		get
		{
			if (_keyFor != Cfg.S.RoadHotkey)
			{
				_keyFor = Cfg.S.RoadHotkey;
				_key = ((string.IsNullOrWhiteSpace(_keyFor) || !Enum.TryParse<InputKey>(_keyFor.Trim(), ignoreCase: true, out var result)) ? InputKey.Invalid : result);
			}
			return _key;
		}
	}

	internal static MobileParty ColumnFor(out bool host)
	{
		return Column(out host);
	}

	private static MobileParty Column(out bool host)
	{
		host = false;
		if (RotEnlist.IsEnlisted)
		{
			Hero enlistedHero = RotEnlist.EnlistedHero;
			host = true;
			return enlistedHero?.PartyBelongedTo;
		}
		return MobileParty.MainParty;
	}

	public static string Blocked()
	{
		if (!Drills.Available)
		{
			return "Practice Drills (AI Influence Immersion Plus) isn't loaded.";
		}
		if (Drills.DrillActive || Mission.Current != null)
		{
			return "Already in a scene.";
		}
		try
		{
			GameState gameState = ((Game.Current == null) ? null : Game.Current.GameStateManager.ActiveState);
			if (gameState == null || gameState.GetType().Name != "MapState")
			{
				return "Not on the campaign map yet.";
			}
		}
		catch
		{
		}
		if (Settlement.CurrentSettlement != null)
		{
			return string.Concat("You're still in ", Settlement.CurrentSettlement.Name, ".");
		}
		if (MobileParty.MainParty != null && MobileParty.MainParty.MapEvent != null)
		{
			return "You're in a battle.";
		}
		if (LastSceneAt != CampaignTime.Never && CampaignTime.Now.ToHours - LastSceneAt.ToHours < 4.0)
		{
			return "You've only just come out of a scene.";
		}
		bool host;
		MobileParty mobileParty = Column(out host);
		if (mobileParty == null || (!mobileParty.IsActive && !host))
		{
			return (!host) ? "No party." : "The lord you ride with has no company in the field.";
		}
		if (mobileParty.CurrentSettlement != null)
		{
			return string.Concat("The column is inside ", mobileParty.CurrentSettlement.Name, ".");
		}
		if (mobileParty.IsCurrentlyAtSea)
		{
			return "The company is at sea.";
		}
		if (mobileParty.MapEvent != null || mobileParty.SiegeEvent != null)
		{
			return "The company is in battle.";
		}
		if (!host && Drills.CampHere)
		{
			return "Your camp is pitched. Break camp first (click your party).";
		}
		if (host)
		{
			CampHost.Begin(mobileParty);
		}
		try
		{
			return Drills.CanStart();
		}
		finally
		{
			if (host)
			{
				CampHost.End();
			}
		}
	}

	public static void Open()
	{
		string text = Blocked();
		if (text != null)
		{
			Cfg.Say("Walk with the column: " + text);
			return;
		}
		bool host;
		MobileParty mobileParty = Column(out host);
		if (host)
		{
			CampHost.Begin(mobileParty);
		}
		try
		{
			Cfg.Log("Road scene: " + ((!host) ? "your column" : string.Concat(mobileParty.LeaderHero.Name, "'s column")) + " near " + Near(mobileParty) + " (moving=" + mobileParty.IsMoving + ", men=" + mobileParty.MemberRoster.TotalManCount + ", hour=" + CampaignTime.Now.CurrentHourInDay.ToString("0.0") + ").");
			Drills.StartMarch();
			string text2 = ((mobileParty.TargetSettlement == null) ? string.Empty : (", bound for " + mobileParty.TargetSettlement.Name));
			World.Remember(string.Concat(Hero.MainHero.Name, " walked with ", (!host || mobileParty.LeaderHero == null) ? "the column" : string.Concat(mobileParty.LeaderHero.Name, "'s column"), " on the march near ", Near(mobileParty), text2, (!CampaignTime.Now.IsNightTime) ? ", in the dust of the road." : ", by torchlight."));
			if (host && Mission.Current == null)
			{
				Later.Run(delegate
				{
					if (Mission.Current == null)
					{
						CampHost.End();
					}
				});
			}
		}
		catch (Exception ex)
		{
			if (host)
			{
				CampHost.End();
			}
			Cfg.Log("road scene: " + ex);
		}
		_roadHours = 0;
	}

	private static string Near(MobileParty p)
	{
		try
		{
			Vec2 me = p.GetPosition2D;
			Settlement settlement = (from x in Settlement.All
				where x.IsTown || x.IsCastle || x.IsVillage
				orderby x.GetPosition2D.DistanceSquared(me)
				select x).FirstOrDefault();
			return (settlement == null) ? "the road" : settlement.Name.ToString();
		}
		catch
		{
			return "the road";
		}
	}

	public static void Tick()
	{
		try
		{
			if (Campaign.Current == null || Mission.Current != null || _asking)
			{
				return;
			}
			InputKey key = Key;
			if (key != InputKey.Invalid)
			{
				MapState mapState = ((Game.Current == null) ? null : (Game.Current.GameStateManager.ActiveState as MapState));
				if (mapState != null && (!mapState.AtMenu || (RotEnlist.IsEnlisted && Campaign.Current.CurrentMenuContext != null && Campaign.Current.CurrentMenuContext.GameMenu != null && Campaign.Current.CurrentMenuContext.GameMenu.StringId.StartsWith("enlistment_wait", StringComparison.Ordinal))) && (Campaign.Current.ConversationManager == null || !Campaign.Current.ConversationManager.IsConversationInProgress) && Input.IsKeyReleased(key))
				{
					Open();
				}
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("road hotkey: " + ex.Message);
		}
	}

	public static void Hourly()
	{
		if (Cfg.S.RoadSceneEveryHours <= 0 || _asking || Mission.Current != null)
		{
			return;
		}
		bool host;
		MobileParty mobileParty = Column(out host);
		if (mobileParty == null || mobileParty.CurrentSettlement != null || mobileParty.MapEvent != null || mobileParty.IsCurrentlyAtSea || !mobileParty.IsMoving || (int)CampaignTime.Now.ToDays == _quietDay || ++_roadHours < Cfg.S.RoadSceneEveryHours)
		{
			return;
		}
		_roadHours = 0;
		string text = Blocked();
		if (text != null)
		{
			if (text != _lastWhy)
			{
				Cfg.Log("Road scene held back: " + text);
			}
			_lastWhy = text;
			return;
		}
		_lastWhy = null;
		_asking = true;
		try
		{
			Campaign.Current.TimeControlMode = CampaignTimeControlMode.Stop;
		}
		catch
		{
		}
		string text2 = ((!host || mobileParty.LeaderHero == null) ? "Your column" : string.Concat(mobileParty.LeaderHero.Name, "'s column"));
		Pace.Inquiry(new InquiryData("On the road", text2 + " is on the march near " + Near(mobileParty) + ". " + ((!CampaignTime.Now.IsNightTime) ? "Dust hangs over the road." : "Torches are lit against the dark.") + "\n\nWalk with them for a while?", isAffirmativeOptionShown: true, isNegativeOptionShown: true, "Walk with the column", "Stay on the map", delegate
		{
			_asking = false;
			Later.Run(Open);
		}, delegate
		{
			_asking = false;
			Pace.Inquiry(new InquiryData("On the road", "Ask again later today?", isAffirmativeOptionShown: true, isNegativeOptionShown: true, "Yes", "Not today", null, delegate
			{
				_quietDay = (int)CampaignTime.Now.ToDays;
			}, string.Empty), pause: true);
		}, string.Empty), pause: true);
	}
}
