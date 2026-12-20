using System;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace WesterosKings;

public class TrainingYard : WkSystem
{
	public YardState St = new YardState();

	private bool _ask;

	private bool _opening;

	private float _wait;

	public override string Name => "yard";

	public override bool Enabled => Cfg.S.TrainingYard;

	public static TrainingYard I => WkBehavior.Get<TrainingYard>();

	private static int Today => (int)CampaignTime.Now.ToDays;

	public override object SaveState()
	{
		return St;
	}

	public override void LoadState(string json)
	{
		St = WkSystem.FromJson<YardState>(json);
	}

	public static Hero KnightHere()
	{
		Settlement currentSettlement = Settlement.CurrentSettlement;
		Hero[] array = new Hero[2]
		{
			Squire.I.Mentor,
			Follow.I.Knight
		};
		foreach (Hero hero in array)
		{
			if (hero != null && hero.IsAlive && !hero.IsPrisoner)
			{
				if (currentSettlement != null && hero.CurrentSettlement == currentSettlement)
				{
					return hero;
				}
				if (hero.PartyBelongedTo != null && hero.PartyBelongedTo == MobileParty.MainParty)
				{
					return hero;
				}
			}
		}
		return null;
	}

	public string CantGo()
	{
		Settlement currentSettlement = Settlement.CurrentSettlement;
		if (currentSettlement == null || (!currentSettlement.IsCastle && !currentSettlement.IsTown))
		{
			return "There's no yard here.";
		}
		if (currentSettlement.IsTown && KnightHere() == null)
		{
			return "A town's yards are the garrison's - your knight would have to take you.";
		}
		if (Hero.MainHero.IsWounded)
		{
			return "You're too badly hurt to drill.";
		}
		return null;
	}

	public override void Session(CampaignGameStarter st)
	{
		string[] array = new string[2] { "castle", "town" };
		foreach (string text in array)
		{
			st.AddGameMenuOption(text, "wk2_yard_" + text, "{=!}Go to the training yard", delegate(MenuCallbackArgs a)
			{
				if (!Enabled)
				{
					return false;
				}
				Settlement currentSettlement = Settlement.CurrentSettlement;
				if (currentSettlement == null)
				{
					return false;
				}
				if (currentSettlement.IsTown && KnightHere() == null)
				{
					return false;
				}
				a.optionLeaveType = GameMenuOption.LeaveType.Mission;
				string text2 = ((!Hero.MainHero.IsWounded) ? null : "You're too badly hurt to drill.");
				if (text2 != null)
				{
					a.IsEnabled = false;
					a.Tooltip = new TextObject("{=!}" + text2);
				}
				return true;
			}, delegate
			{
				Go();
			});
		}
		AiAction aiAction = new AiAction();
		aiAction.Name = "drill_squire_at_yard";
		aiAction.Usage = "drill_squire_at_yard";
		aiAction.Description = "Use when you take your squire to the training yard right now to drill at the pells - in this town or castle. Westeros Kings takes you both there; you watch and correct them as they work.";
		aiAction.Who = delegate(string id)
		{
			Hero hero = KnightHere();
			return hero != null && hero.StringId == id;
		};
		aiAction.Run = delegate
		{
			_ask = true;
			_wait = 0f;
		};
		Aii.Declare(aiAction);
	}

	public void Go()
	{
		string text = CantGo();
		if (text != null)
		{
			Cfg.Say(text);
			return;
		}
		Settlement currentSettlement = Settlement.CurrentSettlement;
		if (Ground.OutsideFor(currentSettlement))
		{
			Hero i = KnightHere();
			Settlement s0 = currentSettlement;
			Ground.Open("Training yard", delegate(Mission m)
			{
				m.AddMissionBehavior(new YardLogic(i, s0));
			});
			Cfg.Log(string.Concat("Training yard: ", currentSettlement.Name, " (the practice ground outside the walls)"));
			return;
		}
		try
		{
			_opening = true;
			MethodInfo methodInfo = AccessTools.Method(typeof(PlayerTownVisitCampaignBehavior), "OpenMissionWithSettingPreviousLocation");
			Settlement currentSettlement2 = Settlement.CurrentSettlement;
			string text2 = ((!Cfg.S.TownFightsInArena || currentSettlement2 == null || !currentSettlement2.IsTown || currentSettlement2.LocationComplex == null || currentSettlement2.LocationComplex.GetLocationWithId("arena") == null) ? "center" : "arena");
			methodInfo.Invoke(null, new object[2] { "center", text2 });
			Cfg.Log(string.Concat("Training yard: ", currentSettlement2.Name, (!(text2 == "arena")) ? string.Empty : " (the arena's practice ground)"));
		}
		catch (Exception ex)
		{
			_opening = false;
			Cfg.Log("training yard: " + (ex.InnerException ?? ex).Message);
			Cfg.Say("The yard couldn't be opened just now.");
		}
	}

	public override void Tick(float dt)
	{
		if (!_ask)
		{
			return;
		}
		if (Mission.Current != null)
		{
			if ((_wait += dt) > 1f)
			{
				_wait = -999f;
				try
				{
					Mission.Current.EndMission();
				}
				catch
				{
				}
			}
		}
		else if (Scheduler.ScreenFree() || PlayerEncounter.Current != null)
		{
			_ask = false;
			Go();
		}
	}

	public override void OnMission(Mission m)
	{
		if (_opening)
		{
			_opening = false;
			m.AddMissionBehavior(new YardLogic(KnightHere(), Settlement.CurrentSettlement));
		}
	}

	public void Done(Hero knight, int blows, int clean, SkillObject skill)
	{
		try
		{
			DoneInner(knight, blows, clean, skill);
		}
		catch (Exception ex)
		{
			Cfg.Log("yard done: " + ex);
		}
	}

	private void DoneInner(Hero knight, int blows, int clean, SkillObject skill)
	{
		if (blows <= 0)
		{
			return;
		}
		if (St == null)
		{
			St = new YardState();
		}
		if (St.Day != Today)
		{
			St.Day = Today;
			St.Blows = 0;
		}
		int num = Math.Max(0, Math.Min(blows, Cfg.S.YardBlowsPerDay - St.Blows));
		St.Blows += num;
		Hero mainHero = Hero.MainHero;
		if (mainHero == null)
		{
			return;
		}
		skill = skill ?? W.BestMeleeSkill(mainHero) ?? DefaultSkills.OneHanded;
		float num2 = ((blows <= 0) ? 0f : ((float)clean / (float)blows));
		float num3 = ((knight == null) ? 1f : Cfg.S.YardKnightBonus);
		float tired = Math.Max(0f, Math.Min(1f, Cfg.S.YardTiredFactor));
		int num4 = (int)(((float)num + (float)(blows - num) * tired) * (float)Cfg.S.YardXpPerBlow * num3 * (0.5f + num2));
		if (num4 > 0)
		{
			mainHero.AddSkillXp(skill, num4);
			mainHero.AddSkillXp(DefaultSkills.Athletics, num4 / 4);
		}
		string text = ((num2 >= 0.7f) ? "clean, hard work" : ((!(num2 >= 0.4f)) ? "more flailing than fighting" : "honest work, if ragged"));
		if (knight != null)
		{
			if (St.RelDay != Today && blows >= 20)
			{
				St.RelDay = Today;
				ChangeRelationAction.ApplyPlayerRelation(knight, 1, affectRelatives: false, showQuickNotification: false);
			}
			Aii.Note(knight, string.Concat("You watched your squire ", mainHero.Name, " drill at the pells in the yard: ", blows, " blows, ", clean, " of them clean - ", text, "."));
		}
		Cfg.Log(string.Concat("Training yard: ", blows, " blows (", clean, " clean), ", num, " counted full, ", blows - num, " tired, ", skill.Name, " +", num4));
		Cfg.Say(string.Concat("At the pells: ", blows, " blows, ", clean, " clean - ", text, ". ", skill.Name, " +", num4, ", Athletics +", num4 / 4, " XP", (num >= blows) ? string.Empty : ((tired <= 0f) ? ((num != 0) ? " (the rest was past the day's good)" : " (you've had all the good of the pells today)") : (" (past " + Cfg.S.YardBlowsPerDay + " blows today, your arms are tired: those teach " + (int)Math.Round(tired * 100f) + "% as much)")), "."));
	}
}
