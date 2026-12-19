using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace WesterosKings;

public class Column : Ported
{
	public override string Name => "column";

	public static Column I => WkBehavior.Get<Column>();

	public override void Hourly()
	{
		Road3D.Hourly();
	}

	public override void Tick(float dt)
	{
		try
		{
			if (Mission.Current != null)
			{
				Road3D.LastSceneAt = CampaignTime.Now;
			}
		}
		catch
		{
		}
		Road3D.Tick();
		RoadTalkLogic.Poll(dt);
	}

	public override void OnMission(Mission m)
	{
		if (!((DateTime.UtcNow - Shims.MarchAt).TotalSeconds > 30.0))
		{
			Shims.MarchAt = DateTime.MinValue;
			Hero hero = ((!Follow.I.WithHim) ? null : Follow.I.Knight);
			if (hero != null)
			{
				m.AddMissionBehavior(new BringKnightLogic(hero));
			}
		}
	}

	internal void AddRoadMenus(CampaignGameStarter starter)
	{
		if (!Drills.Available)
		{
			return;
		}
		try
		{
			starter.AddGameMenuOption("enlistment_wait", "wk_road_column", "{=!}{WK_ROAD_COL}", delegate(MenuCallbackArgs a)
			{
				Hero hero = ((!RotEnlist.IsEnlisted) ? null : RotEnlist.EnlistedHero);
				if (hero == null)
				{
					return false;
				}
				a.optionLeaveType = GameMenuOption.LeaveType.Mission;
				MBTextManager.SetTextVariable("WK_ROAD_COL", string.Concat("Ride with ", hero.Name, "'s column", Road3DKeyHint()));
				string text = Road3D.Blocked();
				if (text != null)
				{
					a.IsEnabled = false;
					a.Tooltip = new TextObject("{=!}" + text);
				}
				return true;
			}, delegate
			{
				Later.Run(Road3D.Open);
			});
		}
		catch (Exception ex)
		{
			Cfg.Log("road menu: " + ex.Message);
		}
	}

	internal static string Road3DKeyHint()
	{
		return (!string.IsNullOrWhiteSpace(Cfg.S.RoadHotkey)) ? (" [" + Cfg.S.RoadHotkey.Trim().ToUpperInvariant() + "]") : string.Empty;
	}
}
