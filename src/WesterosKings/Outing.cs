using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace WesterosKings;

public class Outing : WkSystem
{
	public OutingState St = new OutingState();

	private volatile HashSet<string> _near = new HashSet<string>();

	private float _nt;

	public override string Name => "outing";

	public static Outing I => WkBehavior.Get<Outing>();

	private static int Today => (int)CampaignTime.Now.ToDays;

	public override object SaveState()
	{
		return St;
	}

	public override void LoadState(string json)
	{
		St = WkSystem.FromJson<OutingState>(json) ?? new OutingState();
	}

	public override void Session(CampaignGameStarter st)
	{
		AiAction aiAction = new AiAction();
		aiAction.Name = "outing_with_player";
		aiAction.Usage = "outing_with_player:kind=<ride|walk>;place=<where you agreed to go, e.g. along the river, the cliffs, the orchards, the shore>";
		aiAction.Description = "Use when you and the player agree to go out together, now or soon - a ride, a walk, a turn along the shore. Westeros Kings takes you both out in person: you ride or walk beside them and talk as you go.";
		aiAction.Who = (string id) => _near.Contains(id);
		aiAction.Run = delegate(string id, Func<string, string> get, string raw)
		{
			I?.Agreed(W.H(id), (!(get("kind") ?? "ride").ToLowerInvariant().Contains("walk")) ? "ride" : "walk", get("place") ?? string.Empty);
		};
		Aii.Declare(aiAction);
	}

	public override void Tick(float dt)
	{
		if (!((_nt += dt) > 3f))
		{
			return;
		}
		_nt = 0f;
		try
		{
			_near = new HashSet<string>(from h in Nearby.Heroes().Where(CanGo)
				select h.StringId);
		}
		catch
		{
		}
	}

	private static bool CanGo(Hero h)
	{
		return h != null && h.IsAlive && !h.IsChild && h.Age >= 16f && !h.IsPrisoner && h != Hero.MainHero && (h.PartyBelongedTo == null || h.PartyBelongedTo.MapEvent == null);
	}

	public static string CantGo(Hero h)
	{
		if (h == null || !CanGo(h))
		{
			return "They can't go out now.";
		}
		MobileParty mainParty = MobileParty.MainParty;
		if (mainParty == null)
		{
			return "No campaign is running.";
		}
		if (Mission.Current != null)
		{
			return "Not from inside a scene.";
		}
		if (mainParty.MapEvent != null || mainParty.SiegeEvent != null)
		{
			return "Not in the middle of a battle or siege.";
		}
		try
		{
			if (mainParty.IsCurrentlyAtSea || mainParty.IsTransitionInProgress)
			{
				return "Only on land.";
			}
		}
		catch
		{
		}
		if (!Nearby.Heroes().Contains(h))
		{
			return string.Concat(h.Name, " isn't here.");
		}
		return null;
	}

	private void Agreed(Hero h, string kind, string place)
	{
		if (h == null)
		{
			return;
		}
		St.PendingId = h.StringId;
		St.PendingKind = kind;
		St.PendingPlace = place ?? string.Empty;
		St.PendingUntil = CampaignTime.Now.ToDays + 3.0;
		Cfg.Log(string.Concat("outing agreed with ", h.Name, ": ", kind, (!(place != string.Empty)) ? string.Empty : (" - " + place)));
		Scheduler.Offer("outing_" + h.StringId, 80, delegate
		{
			string whyNot = CantGo(h);
			Ui.ChooseNow(((!(kind == "ride")) ? "A walk with " : "A ride with ") + h.Name, string.Concat(h.Name, " has agreed to ", (!(kind == "ride")) ? "walk out" : "ride out", " with you", (!(place != string.Empty)) ? string.Empty : (" - " + place), "."), new Pick[2]
			{
				new Pick((!(kind == "ride")) ? "Walk out together now" : "Ride out together now", delegate
				{
					Go(h, kind, place);
				}, "Out beyond the walls, the two of you (and a guard of her house trailing, if she's a lady of one).", whyNot),
				new Pick("Later", delegate
				{
					Cfg.Say(string.Concat("Whenever you're both ready: F7, \"Go out with ", h.Name, "\"."));
				}, "It stays agreed for a few days.")
			});
		}, 6.0);
	}

	public IEnumerable<Pick> Picks()
	{
		Hero p = null;
		try
		{
			if (St.PendingUntil > CampaignTime.Now.ToDays && St.PendingId != string.Empty)
			{
				p = W.H(St.PendingId);
			}
		}
		catch
		{
		}
		if (p != null)
		{
			yield return new Pick(string.Concat("Go out with ", p.Name, " (as agreed)"), delegate
			{
				Go(p, St.PendingKind, St.PendingPlace);
			}, (!(St.PendingKind == "ride")) ? "The walk you agreed." : "The ride you agreed.", CantGo(p));
		}
		yield return new Pick("Go out with someone...", ChooseWho, "A ride or a walk with someone who's here.", (!Nearby.Heroes().Any(CanGo)) ? "Nobody here to ask." : null);
	}

	private void ChooseWho()
	{
		List<Hero> source = (from h in Nearby.Heroes().Where(CanGo)
			orderby h.GetRelationWithPlayer() descending
			select h).Take(24).ToList();
		Ui.ChooseNow("Go out with...", "Who do you go out with?", source.Select((Hero h) => new Pick(h.Name.ToString(), delegate
		{
			ChooseKind(h);
		}, ((h.Clan == null) ? string.Empty : string.Concat(h.Clan.Name, ". ")) + "Relation " + h.GetRelationWithPlayer().ToString("0") + ".", CantGo(h))).ToList());
	}

	private void ChooseKind(Hero h)
	{
		Ui.ChooseNow("With " + h.Name, "How?", new Pick[2]
		{
			new Pick("A ride", delegate
			{
				Go(h, "ride", string.Empty);
			}, "On horseback, out into the country."),
			new Pick("A walk", delegate
			{
				Go(h, "walk", string.Empty);
			}, "On foot, beyond the walls.")
		});
	}

	public void Go(Hero h, string kind, string place)
	{
		string text = CantGo(h);
		if (text != null)
		{
			Cfg.Say(text);
			return;
		}
		if (St.PendingId == h.StringId)
		{
			St.PendingUntil = 0.0;
		}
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
			Cfg.Log("outing leave: " + ex.Message);
		}
		string from = W.NearName(MobileParty.MainParty);
		Later.Run(delegate
		{
			CampNight.OpenWith(new OutingLogic(h, kind, place, from), "Outing");
		});
	}

	public void After(Hero h, string kind, string place, string from, float secs)
	{
		try
		{
			if (h == null)
			{
				return;
			}
			if (secs < 45f)
			{
				Cfg.Say("You turn back almost at once.");
				return;
			}
			int value;
			bool flag = !St.LastDay.TryGetValue(h.StringId, out value) || value != Today;
			St.LastDay[h.StringId] = Today;
			List<string> list = new List<string>();
			if (flag)
			{
				ChangeRelationAction.ApplyPlayerRelation(h, (!(secs > 180f)) ? 1 : 2, affectRelatives: false, showQuickNotification: false);
				Hero.MainHero.AddSkillXp(DefaultSkills.Charm, 40f);
				list.Add("Charm +40");
				if (kind == "ride")
				{
					Hero.MainHero.AddSkillXp(DefaultSkills.Riding, 40f);
					list.Add("Riding +40");
				}
			}
			int num = (int)(secs / 60f);
			Aii.Note(h, string.Concat("You went ", (!(kind == "ride")) ? "walking" : "riding", " with ", Hero.MainHero.Name, " outside ", from, (!(place != string.Empty)) ? string.Empty : (", " + place), ", the two of you, ", (num < 5) ? "for a short while" : "for a good while", ", talking as you went."));
			Cfg.Log(string.Concat("Outing with ", h.Name, ": ", kind, ", ", (int)secs, " s", (!flag) ? " (already today)" : string.Empty));
			Cfg.Say(string.Concat("You come back from your ", (!(kind == "ride")) ? "walk" : "ride", " with ", h.Name, ".", (list.Count <= 0) ? string.Empty : (" " + string.Join(", ", list) + ".")));
		}
		catch (Exception ex)
		{
			Cfg.Log("outing after: " + ex.Message);
		}
	}
}
