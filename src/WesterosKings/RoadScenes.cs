using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace WesterosKings;

public class RoadScenes : WkSystem
{
	public RoadScenesState St = new RoadScenesState();

	private DateTime _pendingAt;

	public override string Name => "roadscenes";

	public static RoadScenes I => WkBehavior.Get<RoadScenes>();

	private static string Key => ((!Cfg.S.RoadTalkNeedsAlt) ? string.Empty : "Alt+") + Cfg.S.RoadTalkKey;

	public override object SaveState()
	{
		return St;
	}

	public override void LoadState(string json)
	{
		St = WkSystem.FromJson<RoadScenesState>(json);
		St.Pending = false;
	}

	public void OnCamp(Hero k)
	{
		int num = (int)(CampaignTime.Now.ToHours / 24.0 + 0.3);
		if (k != null && St.LastEvening != num && Follow.I.IsFollowing(k))
		{
			St.LastEvening = num;
			string whyNot = ((!Squire.I.IsMentor(k)) ? "He is not your knight to teach you." : Lessons.I.CantLesson());
			string whyNot2 = (Cfg.S.OwnCamp ? CampNight.CantOpen() : (Mods.Drills ? PracticeDrills.CanStart() : "Needs Immersion Plus' Practice Drills (for the camp scene)."));
			Ui.Choose("camp_evening", 2, "Camp near " + KnightMind.I.St.CampNear, string.Concat(k.Name, "'s company makes camp for the night. Fires are lit, horses picketed, the cook-pots go on."), new Pick[4]
			{
				new Pick(string.Concat("Sit at ", k.Name, "'s fire"), delegate
				{
					Fire(k);
				}, ((!Cfg.S.OwnCamp) ? string.Empty : "His camp: see to his horse and arms, keep the watch, talk by the fire. ") + ((!Aii.Present) ? "A quiet hour at the fire." : ("He talks with you, in his own words. Press " + Key + " to answer.")), whyNot2),
				new Pick("Ask him for a lesson", delegate
				{
					Lessons.I.StartLesson();
				}, "He spars with you by firelight - no one is hurt.", whyNot),
				new Pick("Take the first watch", delegate
				{
					Watch(k);
				}, "Scouting experience; he notices a squire who keeps watch unasked."),
				new Pick("Sleep", null, "Rest. Dawn comes early.")
			}, 10.0);
		}
	}

	private void Watch(Hero k)
	{
		Hero.MainHero.AddSkillXp(DefaultSkills.Scouting, 120f);
		if (MBRandom.RandomFloat < 0.5f)
		{
			ChangeRelationAction.ApplyPlayerRelation(k, 1, affectRelatives: false, showQuickNotification: false);
		}
		Cfg.Say("You keep the first watch, the fire low and the dark full of small sounds. Scouting +120 xp.");
		Aii.Note(k, string.Concat("Your squire ", Hero.MainHero.Name, " kept the first watch on the road without being asked."));
	}

	private void Fire(Hero k)
	{
		if (Cfg.S.OwnCamp)
		{
			Later.Run(delegate
			{
				CampNight.I.Open(k);
			});
			return;
		}
		St.Pending = true;
		_pendingAt = DateTime.UtcNow;
		St.With = k.StringId;
		if (!PracticeDrills.Start(march: true))
		{
			St.Pending = false;
			Cfg.Say("The camp scene couldn't open.");
		}
	}

	public override void OnMission(Mission m)
	{
		if (!St.Pending)
		{
			return;
		}
		St.Pending = false;
		if (!((DateTime.UtcNow - _pendingAt).TotalSeconds > 30.0))
		{
			Hero hero = W.H(St.With);
			if (hero != null)
			{
				m.AddMissionBehavior(new FireLogic(hero));
			}
		}
	}
}
