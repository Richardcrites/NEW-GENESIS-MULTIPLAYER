using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;

namespace WesterosKings;

public class WkBehavior : CampaignBehaviorBase
{
	public static readonly List<WkSystem> Systems = new List<WkSystem>();

	private string _blob = string.Empty;

	public WkBehavior()
	{
		Systems.Clear();
		Systems.Add(new Hunts());
		Systems.Add(new Story());
		Systems.Add(new Starts());
		Systems.Add(new Squire());
		Systems.Add(new Follow());
		Systems.Add(new KnightMind());
		Systems.Add(new Knighting());
		Systems.Add(new Lessons());
		Systems.Add(new TrainingYard());
		Systems.Add(new Study());
		Systems.Add(new CampNight());
		Systems.Add(new Outing());
		Systems.Add(new RoadScenes());
		Systems.Add(new Duel());
		Systems.Add(new World());
		Systems.Add(new Life());
		Systems.Add(new People());
		Systems.Add(new Company());
		Systems.Add(new Rewards());
		Systems.Add(new Radiant());
		Systems.Add(new Intrigue());
		Systems.Add(new Sickness());
		Systems.Add(new Errands());
		Systems.Add(new Body());
		Systems.Add(new Column());
		Systems.Add(new Lore());
	}

	public static T Get<T>() where T : WkSystem
	{
		return Systems.OfType<T>().FirstOrDefault();
	}

	private static void RaceOrderCheck()
	{
		try
		{
			string[] raceNames = FaceGen.GetRaceNames();
			Cfg.Log("Races: " + string.Join(", ", raceNames.Select((string x, int i) => i + " " + x)));
			if (Mods.Rot && raceNames.Length >= 2)
			{
				string text = (raceNames[1] ?? string.Empty).ToLowerInvariant();
				if (text.Contains("anu") || text.Contains("male") || text.Contains("female") || text.Contains("elf") || text.Contains("dwarf") || text.Contains("orc"))
				{
					Ui.Tell("race_order", 50, "Load order: Realm of Thrones", "Another mod's race ('" + raceNames[1] + "') loaded before Realm of Thrones and took the slot ROT uses for its White Walkers.\n\nROT will treat anyone with that body as a White Walker, and the Night King as an ordinary man - he can die of old age.\n\nFix: in the launcher, move that mod (e.g. Anu Male Race) below Realm of Thrones, then start a new game or load a save from before the Night King died.", "Understood");
				}
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("race order: " + ex.Message);
		}
	}

	public override void RegisterEvents()
	{
		CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, delegate(CampaignGameStarter st)
		{
			Aii.OnReady.Clear();
			Scheduler.NewSession();
			foreach (WkSystem system in Systems)
			{
				try
				{
					system.Session(st);
				}
				catch (Exception ex4)
				{
					Cfg.Log(system.Name + " session: " + ex4);
				}
			}
			Aii.Start();
			RefreshNotes();
			BkLifestyles.RenamePerks();
			BkStarts.Apply();
			RaceOrderCheck();
			HorseCoats.Restore("session");
			Cfg.Log("Session: " + string.Join(", ", Systems.Select((WkSystem s) => s.Name + ((!s.Enabled) ? " (off)" : string.Empty))) + ". Mods: " + Mods.Summary());
		});
		CampaignEvents.HourlyTickEvent.AddNonSerializedListener(this, delegate
		{
			Scheduler.Ambient = true;
			foreach (WkSystem system2 in Systems)
			{
				if (system2.Enabled)
				{
					try
					{
						system2.Hourly();
					}
					catch (Exception ex3)
					{
						Cfg.Log(system2.Name + " hourly: " + ex3);
					}
				}
			}
			Scheduler.Ambient = false;
			RefreshNotes();
			HorseCoats.Restore("hour");
		});
		CampaignEvents.DailyTickEvent.AddNonSerializedListener(this, delegate
		{
			Scheduler.Ambient = true;
			foreach (WkSystem system3 in Systems)
			{
				if (system3.Enabled)
				{
					try
					{
						system3.Daily();
					}
					catch (Exception ex2)
					{
						Cfg.Log(system3.Name + " daily: " + ex2);
					}
				}
			}
			Scheduler.Ambient = false;
		});
		foreach (WkSystem system4 in Systems)
		{
			try
			{
				system4.Register();
			}
			catch (Exception ex)
			{
				Cfg.Log(system4.Name + " register: " + ex);
			}
		}
	}

	public override void SyncData(IDataStore d)
	{
		if (d.IsSaving)
		{
			_blob = Store.Save(Systems);
		}
		d.SyncData("wk2_state", ref _blob);
		if (d.IsLoading)
		{
			Store.Load(_blob, Systems);
		}
	}

	public static void RefreshNotes()
	{
		if (!Aii.Present)
		{
			return;
		}
		try
		{
			Aii.Notes.Refresh(Systems.Where((WkSystem s) => s.Enabled).SelectMany(delegate(WkSystem s)
			{
				try
				{
					return s.Subjects().ToList();
				}
				catch
				{
					return new List<Hero>();
				}
			}));
		}
		catch (Exception ex)
		{
			Cfg.Log("notes: " + ex.Message);
		}
	}

	public static string NotesFor(Hero h)
	{
		if (h == null)
		{
			return null;
		}
		List<string> list = new List<string>();
		foreach (WkSystem system in Systems)
		{
			if (!system.Enabled)
			{
				continue;
			}
			try
			{
				string text = system.Notes(h);
				if (!string.IsNullOrWhiteSpace(text))
				{
					list.Add(text.Trim());
				}
			}
			catch (Exception ex)
			{
				Cfg.Log(system.Name + " notes: " + ex.Message);
			}
		}
		if (list.Count == 0)
		{
			return null;
		}
		string text2 = string.Join(" ", list);
		int num = Math.Max(200, Cfg.S.NotesMaxChars);
		return (text2.Length > num) ? (text2.Substring(0, num).TrimEnd() + "...") : text2;
	}
}
