using System;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.MountAndBlade;

namespace WesterosKings;

public static class Ground
{
	public static bool OutsideFor(Settlement s)
	{
		if (!Cfg.S.FightsOutsideWalls || s == null)
		{
			return false;
		}
		return s.IsCastle || (s.IsTown && (s.LocationComplex == null || s.LocationComplex.GetLocationWithId("arena") == null));
	}

	public static void Open(string what, Action<Mission> then)
	{
		Settlement s = Settlement.CurrentSettlement;
		string where = ((s == null) ? W.NearName(MobileParty.MainParty) : s.Name.ToString());
		try
		{
			if (PlayerEncounter.Current != null)
			{
				if (PlayerEncounter.InsideSettlement)
				{
					PlayerEncounter.LeaveSettlement();
				}
				PlayerEncounter.Finish();
			}
			if (MobileParty.MainParty.CurrentSettlement != null)
			{
				LeaveSettlementAction.ApplyForParty(MobileParty.MainParty);
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("ground leave: " + ex.Message);
		}
		Later.Run(delegate
		{
			if (CampNight.OpenWith(new GroundLogic(what, (s == null) ? null : where, then), what))
			{
				Cfg.Log(what + ": the practice ground " + ((s == null) ? ("near " + where) : ("outside the walls of " + where)) + ".");
			}
		});
	}
}
