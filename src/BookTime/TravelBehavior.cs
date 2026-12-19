using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;

namespace BookTime;

public class TravelBehavior : CampaignBehaviorBase
{
	private bool _ready;

	public override void RegisterEvents()
	{
		CampaignEvents.HourlyTickEvent.AddNonSerializedListener(this, Hourly);
		CampaignEvents.DailyTickEvent.AddNonSerializedListener(this, delegate
		{
			try
			{
				Pace.Daily();
			}
			catch
			{
			}
		});
		CampaignEvents.AiHourlyTickEvent.AddNonSerializedListener(this, delegate(MobileParty party, PartyThinkParams think)
		{
			try
			{
				Pace.Think(party, think);
			}
			catch
			{
			}
		});
		CampaignEvents.OnBeforeSaveEvent.AddNonSerializedListener(this, delegate
		{
			try
			{
				NightCamp.BeforeSave();
			}
			catch (Exception ex4)
			{
				Cfg.Log("before save: " + ex4.Message);
			}
		});
		CampaignEvents.OnSaveOverEvent.AddNonSerializedListener(this, delegate
		{
			try
			{
				NightCamp.AfterSave();
			}
			catch (Exception ex3)
			{
				Cfg.Log("after save: " + ex3.Message);
			}
		});
		CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, delegate
		{
			try
			{
				NightCamp.Resume();
			}
			catch (Exception ex2)
			{
				Cfg.Log("resume camps: " + ex2.Message);
			}
		});
		CampaignEvents.MapEventStarted.AddNonSerializedListener(this, delegate(MapEvent ev, PartyBase a, PartyBase d)
		{
			try
			{
				NightCamp.BattleBegan(ev);
			}
			catch (Exception ex)
			{
				Cfg.Log("battle began: " + ex.Message);
			}
		});
		Occasions.Register(this);
	}

	public override void SyncData(IDataStore dataStore)
	{
		string data = ((!dataStore.IsSaving) ? null : Occasions.Save());
		dataStore.SyncData("booktime_occasions", ref data);
		string data2 = ((!dataStore.IsSaving) ? null : NightCamp.Save());
		dataStore.SyncData("booktime_camp", ref data2);
		if (dataStore.IsLoading)
		{
			Occasions.Load(data);
			NightCamp.Load(data2);
		}
	}

	private void Hourly()
	{
		try
		{
			if (!_ready)
			{
				_ready = true;
				BookCalendar.ResetOffset();
				Occasions.PatchModel(SubModule.H);
				Pace.PatchModels(SubModule.H);
				Cfg.Log("Session: calendar " + ((!Cfg.S.BookCalendar) ? "off" : "on") + ", night camps " + ((!Cfg.S.NightCamps) ? "off" : (((!Cfg.S.CampEveryLord) ? "you and your host" : "every lord") + " " + Cfg.S.CampFromHour + ":00-" + Cfg.S.CampBreakHour + ":00")) + ", tourneys " + ((!Cfg.S.OccasionTourneys) ? "off" : "for occasions") + ", feasts " + ((!Cfg.S.OccasionFeasts) ? "off" : "for occasions") + ". Travel speed: the game's own.");
			}
			NightCamp.Hourly();
			Pace.Hourly();
		}
		catch (Exception ex)
		{
			Cfg.Log("hourly: " + ex);
		}
	}
}
