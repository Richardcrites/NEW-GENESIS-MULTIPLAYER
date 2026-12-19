using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using AIInfluence.Modding;
using DeedMend;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Locations;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace WesterosKings;

public class Errands : Ported
{
	public override string Name => "errands";

	public static Errands I => WkBehavior.Get<Errands>();

	public override void Tick(float dt)
	{
		ErrandTick();
	}

	public override void Session(CampaignGameStarter st)
	{
		Aii.OnReady.Add(RegisterErrandAction);
	}

	public override void OnMission(Mission m)
	{
		if (Cfg.S.TownErrands && Settlement.CurrentSettlement != null && TownErrand.Current != null && !TownErrand.Current.Done)
		{
			m.AddMissionBehavior(new TownErrandLogic());
		}
	}

	public static string TownErrandRefusal()
	{
		if (!Cfg.S.TownErrands)
		{
			return "off";
		}
		Settlement currentSettlement = Settlement.CurrentSettlement;
		if (currentSettlement == null || (!currentSettlement.IsTown && !currentSettlement.IsCastle))
		{
			return "not in a town or castle";
		}
		TownErrand current = TownErrand.Current;
		if (current != null && !current.Done && current.Town == currentSettlement && (CampaignTime.Now - current.Made).ToHours < 24.0)
		{
			return "an errand here is already under way";
		}
		return null;
	}

	internal void StartTownErrand(string giverId, string place, string activity, string description, string crowd, int count, string task)
	{
		Settlement currentSettlement = Settlement.CurrentSettlement;
		if (TownErrandRefusal() == null && currentSettlement != null)
		{
			TownErrand townErrand = new TownErrand();
			townErrand.GiverId = giverId;
			townErrand.Town = currentSettlement;
			townErrand.Made = CampaignTime.Now;
			townErrand.Place = ((!string.IsNullOrWhiteSpace(place)) ? place.Trim() : "the square");
			townErrand.Activity = ((!string.IsNullOrWhiteSpace(activity)) ? activity.Trim() : "the errand");
			townErrand.Description = (description ?? string.Empty).Trim();
			townErrand.Crowd = (crowd ?? string.Empty).Trim();
			townErrand.Count = Math.Max(0, Math.Min(Cfg.S.TownErrandMaxPeople, (count > 0) ? count : 10));
			TownErrand townErrand2 = townErrand;
			townErrand2.Where = TownErrand.LocationFor(townErrand2.Place);
			townErrand2.Task = TownErrand.TaskFor(task, townErrand2.Activity);
			TownErrand.Current = townErrand2;
			Hero giver = townErrand2.Giver;
			Cfg.Log("Town errand: " + ((giver == null) ? "?" : giver.Name.ToString()) + " - " + townErrand2.Activity + " at " + townErrand2.Place + " (" + townErrand2.Where + ", " + townErrand2.Task + ", " + townErrand2.Count + " people: " + townErrand2.Crowd + ")");
			Cfg.Say(((giver == null) ? string.Empty : string.Concat(giver.Name, ": ")) + townErrand2.Activity + " - at " + townErrand2.Place + ".");
		}
	}

	public static void ErrandTick()
	{
		TownErrand e = TownErrand.Current;
		if (e == null || e.Done || e.Staged || e.Prompted || Mission.Current != null)
		{
			return;
		}
		if ((CampaignTime.Now - e.Made).ToHours > 48.0 || Settlement.CurrentSettlement != e.Town)
		{
			if (Settlement.CurrentSettlement != e.Town)
			{
				TownErrand.Current = null;
			}
			return;
		}
		try
		{
			GameState gameState = ((Game.Current == null) ? null : Game.Current.GameStateManager.ActiveState);
			if (gameState == null || gameState.GetType().Name != "MapState" || Campaign.Current.CurrentMenuContext == null)
			{
				return;
			}
		}
		catch
		{
			return;
		}
		e.Prompted = true;
		Hero giver = e.Giver;
		string text = ((giver == null) ? "Someone" : giver.Name.ToString());
		Pace.Inquiry(new InquiryData(e.Place, text + " is waiting for you at " + e.Place + ((e.Activity == null) ? "." : (" - " + e.Activity + ".")) + "\n\nGo now?", isAffirmativeOptionShown: true, isNegativeOptionShown: true, "Go", "Not now", delegate
		{
			Later.Run(delegate
			{
				OpenErrandScene(e);
			});
		}, delegate
		{
			e.Prompted = false;
			e.Made = CampaignTime.Now - CampaignTime.Hours(47f);
		}, string.Empty), pause: true);
	}

	internal static void OpenErrandScene(TownErrand e)
	{
		try
		{
			if (Cfg.S.SquireTownGuard)
			{
				SquireTown.Repair("errand");
			}
			string text = e.Where;
			LocationComplex current = LocationComplex.Current;
			if (current == null || current.GetLocationWithId(text) == null)
			{
				text = "center";
			}
			MethodInfo methodInfo = AccessTools.Method(typeof(PlayerTownVisitCampaignBehavior), "OpenMissionWithSettingPreviousLocation");
			methodInfo.Invoke(null, new object[2] { "center", text });
		}
		catch (Exception ex)
		{
			Cfg.Log("errand scene: " + ex.Message);
			Cfg.Say("You can't reach " + e.Place + " just now.");
		}
	}

	public static void RegisterErrandAction()
	{
		try
		{
			if (AppDomain.CurrentDomain.GetAssemblies().Any((Assembly a) => a.GetName().Name == "AIInfluence.Modding"))
			{
				ErrandImpl();
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("errand action: " + ex.Message);
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void ErrandImpl()
	{
		Mender.Register("WesterosKings", new ModAction
		{
			Name = "stage_town_errand",
			Usage = "stage_town_errand:place=<where in this town, e.g. the steps of the sept>;activity=<what you will do there together, e.g. hand out bread to the poor>;description=<two to four vivid sentences describing the place as the player arrives - sights, smells, sounds, the people>;crowd=<who is there, e.g. beggars and hungry children>;count=<4-20>;task=<give|stay>",
			Description = "Use when you and the player agree to go and do something together right now somewhere in this town or castle - handing out bread or alms, tending the sick, a vigil at the sept, meeting someone at the docks or a tavern, walking the walls. The scene is staged in 3D: you lead the player there, the people you name gather, and your description is shown. task=give means going to each person (bread, alms, healing); task=stay means staying a while (prayer, a meeting, a watch). Use any errand that fits the story. Not for fights, bouts, sparring or duels - use duel_player for those.",
			IsAvailable = delegate
			{
				try
				{
					return TownErrandRefusal() == null;
				}
				catch
				{
					return false;
				}
			},
			Execute = delegate(ModActionCall c)
			{
				string sid = ((c.Line == null) ? null : c.Line.SpeakerId);
				string place = Aii.Arg(c.Raw, c.Get, "place");
				string act = Aii.Arg(c.Raw, c.Get, "activity");
				string desc = Aii.Arg(c.Raw, c.Get, "description");
				string crowd = Aii.Arg(c.Raw, c.Get, "crowd");
				string task = Aii.Arg(c.Raw, c.Get, "task");
				if (!int.TryParse(Aii.Arg(c.Raw, c.Get, "count") ?? string.Empty, out var i))
				{
					i = 0;
				}
				if (place == null && act == null)
				{
					act = Aii.Body(c.Raw);
				}
				if (Duel.IsFight(act))
				{
					Cfg.Log("Town errand '" + act + "' is a fight - arranged as a duel at " + (place ?? "the square") + ".");
					Rewards.AiiQ.Enqueue(delegate
					{
						try
						{
							Duel.I.Offer(W.H(sid), Duel.FromErrand(act, place));
						}
						catch (Exception ex)
						{
							Cfg.Log("errand duel: " + ex.Message);
						}
					});
				}
				else
				{
					Rewards.AiiQ.Enqueue(delegate
					{
						World me = World.Me;
						if (me != null)
						{
							I.StartTownErrand(sid, place, act, desc, crowd, i, task);
						}
					});
				}
			}
		});
		Cfg.Log("AI Influence: stage_town_errand offered.");
	}

	internal void FinishTownErrand(TownErrand e, int helped, bool full)
	{
		if (e.Done)
		{
			return;
		}
		e.Done = true;
		Hero giver = e.Giver;
		string text = e.Activity + " at " + e.Place + " in " + e.Town.Name;
		Cfg.Log("Town errand done: " + text + " (" + helped + " helped" + ((!full) ? ", cut short" : string.Empty) + ")");
		if (!full)
		{
			World.Remember(string.Concat(Hero.MainHero.Name, " left off ", e.Activity, " at ", e.Place, " before it was done."), (giver == null) ? null : new Hero[1] { giver });
			return;
		}
		bool flag = e.Task == "give";
		if (Cfg.S.TownErrandDeeds > 0 && flag)
		{
			Ported.AddDeeds(Cfg.S.TownErrandDeeds, e.Activity + " at " + e.Place);
		}
		Hero.MainHero.AddSkillXp(DefaultSkills.Charm, Cfg.S.TownErrandXp);
		if (giver != null && giver != Hero.MainHero)
		{
			ChangeRelationAction.ApplyPlayerRelation(giver, Cfg.S.TownErrandRelation);
		}
		Cfg.Say("Done: " + e.Activity + ((helped <= 0) ? string.Empty : (" (" + helped + " people)")) + ". Charm +" + Cfg.S.TownErrandXp + " xp.");
		World.Remember(string.Concat(Hero.MainHero.Name, (giver == null) ? string.Empty : (" and " + giver.Name), " ", PastTense(e.Activity), " at ", e.Place, " in ", e.Town.Name, (helped <= 0) ? "." : (", " + helped + " folk in all.")), (giver == null) ? null : new Hero[1] { giver });
		if (flag)
		{
			AII.LocalNews(e.Town, string.Concat(Hero.MainHero.Name, (giver == null) ? string.Empty : (" and " + giver.Name), " were seen at ", e.Place, ": ", e.Activity, "."));
		}
	}

	internal static string PastTense(string a)
	{
		string text = (a ?? string.Empty).Trim();
		string[] array = text.Split(' ');
		if (array.Length == 0 || array[0].Length < 3)
		{
			return "saw to " + text;
		}
		string text2 = array[0].ToLowerInvariant();
		string text3 = string.Join(" ", array.Skip(1));
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		dictionary.Add("give", "gave");
		dictionary.Add("hand", "handed");
		dictionary.Add("feed", "fed");
		dictionary.Add("meet", "met");
		dictionary.Add("pray", "prayed");
		dictionary.Add("keep", "kept");
		dictionary.Add("bring", "brought");
		dictionary.Add("take", "took");
		dictionary.Add("hold", "held");
		dictionary.Add("sit", "sat");
		dictionary.Add("stand", "stood");
		dictionary.Add("speak", "spoke");
		dictionary.Add("tend", "tended");
		dictionary.Add("walk", "walked");
		dictionary.Add("watch", "watched");
		Dictionary<string, string> dictionary2 = dictionary;
		if (!dictionary2.TryGetValue(text2, out var value))
		{
			value = ((!text2.EndsWith("e")) ? (text2 + "ed") : (text2 + "d"));
		}
		return (value + " " + text3).Trim();
	}
}
