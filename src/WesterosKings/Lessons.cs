using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ObjectSystem;

namespace WesterosKings;

public class Lessons : WkSystem
{
	public LessonsState St = new LessonsState();

	private DateTime _pendingAt;

	private static readonly Dictionary<string, string[]> Words = new Dictionary<string, string[]>
	{
		{
			"Scholarship",
			new string[8] { "read", "letter", "writ", "book", "history", "law", "heraldry", "scholar" }
		},
		{
			"OneHanded",
			new string[4] { "sword", "blade", "one-hand", "longsword" }
		},
		{
			"TwoHanded",
			new string[3] { "greatsword", "two-hand", "axe" }
		},
		{
			"Polearm",
			new string[4] { "lance", "spear", "joust", "tilt" }
		},
		{
			"Riding",
			new string[3] { "rid", "horse", "saddle" }
		},
		{
			"Bow",
			new string[2] { "bow", "arrow" }
		},
		{
			"Athletics",
			new string[4] { "run", "climb", "swim", "footwork" }
		},
		{
			"Charm",
			new string[4] { "courtesy", "manners", "court", "charm" }
		},
		{
			"Leadership",
			new string[2] { "lead", "command" }
		},
		{
			"Tactics",
			new string[4] { "tactic", "battle", "war", "strategy" }
		},
		{
			"Medicine",
			new string[3] { "wound", "heal", "bandag" }
		},
		{
			"Scouting",
			new string[3] { "track", "scout", "hunt" }
		},
		{
			"Steward",
			new string[3] { "steward", "accounts", "supply" }
		},
		{
			"Theology",
			new string[4] { "seven", "faith", "prayer", "septon" }
		}
	};

	private volatile string _teachers = string.Empty;

	public override string Name => "lessons";

	public static Lessons I => WkBehavior.Get<Lessons>();

	private static int Today => (int)CampaignTime.Now.ToDays;

	private Hero Teacher
	{
		get
		{
			Hero mentor = Squire.I.Mentor;
			if (mentor == null || Squire.I.St.IsKnight || mentor.IsWounded)
			{
				return null;
			}
			return (!Follow.I.IsFollowing(mentor) && (mentor.PartyBelongedTo == null || mentor.PartyBelongedTo != MobileParty.MainParty)) ? null : mentor;
		}
	}

	public override object SaveState()
	{
		return St;
	}

	public override void LoadState(string json)
	{
		St = WkSystem.FromJson<LessonsState>(json);
		if (St.Taught == null)
		{
			St.Taught = new List<string>();
		}
		St.Pending = false;
	}

	private static float Factor(Hero t, SkillObject s)
	{
		int num = t.GetSkillValue(s) - Hero.MainHero.GetSkillValue(s);
		return Math.Max(0.5f, Math.Min(2f, 1f + (float)num / 100f));
	}

	public override void Daily()
	{
		Hero teacher = Teacher;
		if (teacher != null && Cfg.S.DailySquireXp > 0)
		{
			Hero.MainHero.AddSkillXp(DefaultSkills.Riding, Cfg.S.DailySquireXp);
			Hero.MainHero.AddSkillXp(W.BestMeleeSkill(Hero.MainHero), Cfg.S.DailySquireXp);
		}
	}

	public override void Hourly()
	{
		Hero teacher = Teacher;
		if (teacher == null)
		{
			return;
		}
		MobileParty partyBelongedTo = teacher.PartyBelongedTo;
		if (partyBelongedTo == null || partyBelongedTo.MapEvent != null || partyBelongedTo.SiegeEvent != null || (partyBelongedTo.CurrentSettlement == null && partyBelongedTo.IsMoving))
		{
			return;
		}
		float hourOfDay = W.HourOfDay;
		if (hourOfDay < 7f || hourOfDay > 19f)
		{
			return;
		}
		if (St.CampDay != Today)
		{
			St.CampDay = Today;
			St.CampHours = 0;
		}
		if (St.CampHours < Cfg.S.CampLessonHoursPerDay)
		{
			St.CampHours++;
			SkillObject skillObject = W.BestMeleeSkill(Hero.MainHero);
			int num = (int)((float)Cfg.S.CampXpPerHour * Factor(teacher, skillObject));
			Hero.MainHero.AddSkillXp(skillObject, num);
			Hero.MainHero.AddSkillXp(DefaultSkills.Riding, num / 2);
			Hero.MainHero.AddSkillXp(DefaultSkills.Athletics, num / 2);
			if (St.CampHours == 1)
			{
				Cfg.Say((partyBelongedTo.CurrentSettlement == null) ? string.Concat(teacher.Name, "'s company rests; he has you at the pells and in the saddle while the men see to the horses.") : string.Concat(teacher.Name, " has you in the yard at ", partyBelongedTo.CurrentSettlement.Name, ", at the pells and the quintain."));
			}
		}
	}

	public string CantLesson()
	{
		Hero teacher = Teacher;
		if (teacher == null)
		{
			return "Your knight must be with you.";
		}
		if (St.LessonDay == Today)
		{
			return string.Concat(teacher.Name, " has already drilled you today.");
		}
		MobileParty mainParty = MobileParty.MainParty;
		if (mainParty == null || mainParty.MapEvent != null || mainParty.SiegeEvent != null)
		{
			return "Not in the middle of a fight.";
		}
		if (Mission.Current != null)
		{
			return "Not now.";
		}
		return null;
	}

	private static Settlement Settlement()
	{
		return MobileParty.MainParty.CurrentSettlement;
	}

	public void StartLesson()
	{
		string text = CantLesson();
		if (text != null)
		{
			Cfg.Say(text);
			return;
		}
		Hero t = Teacher;
		if (!Cfg.S.OwnCamp && Mods.Drills && Settlement() == null && PracticeDrills.CanStart() == null)
		{
			St.Pending = true;
			_pendingAt = DateTime.UtcNow;
			if (PracticeDrills.Start(march: true))
			{
				return;
			}
			St.Pending = false;
		}
		Cfg.Log(string.Concat("Lesson: one on one with ", t.Name, " on the practice ground."));
		Ground.Open("Lesson", delegate(Mission m)
		{
			try
			{
				m.AddMissionBehavior(new LessonLogic(t));
			}
			catch (Exception ex)
			{
				Cfg.Log("lesson ground: " + ex.Message);
			}
		});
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
			Hero teacher = Teacher;
			if (teacher != null)
			{
				m.AddMissionBehavior(new LessonLogic(teacher));
			}
		}
	}

	public void LessonDone(Hero m, float seconds, int landed, int taken, bool won, SkillObject used = null)
	{
		if (seconds < (float)Cfg.S.LessonMinSeconds && landed + taken == 0)
		{
			Cfg.Say(string.Concat("The lesson was cut short - ", m.Name, " shakes his head."));
			return;
		}
		St.LessonDay = Today;
		Hero mainHero = Hero.MainHero;
		SkillObject skillObject = used ?? W.BestMeleeSkill(mainHero);
		float num = Factor(m, skillObject);
		int num2 = (int)((float)Cfg.S.LessonXp * num) + landed * Cfg.S.SparXpPerBlow * ((!won) ? 1 : 2);
		mainHero.AddSkillXp(skillObject, num2);
		mainHero.AddSkillXp(DefaultSkills.Riding, num2 / 2);
		mainHero.AddSkillXp(DefaultSkills.Athletics, num2 / 3);
		if (Cfg.S.MentorRelationPerLesson > 0)
		{
			ChangeRelationAction.ApplyPlayerRelation(m, Cfg.S.MentorRelationPerLesson, affectRelatives: false, showQuickNotification: false);
		}
		Squire.I.St.LastLesson = string.Concat(skillObject.Name, won ? ", and you beat him in the bout" : ((num >= 1.5f) ? " - he still outclasses you" : ((!(num <= 0.75f)) ? " - you are improving" : " - you are close to his match")));
		Aii.Note(m, string.Concat("You drilled your squire ", mainHero.Name, " in the camp: ", Squire.I.St.LastLesson, ". Your squire landed ", landed, " blows on you, and took ", taken, "."));
		Cfg.Say(string.Concat(m.Name, "'s lesson: ", skillObject.Name, " +", num2, ", Riding +", num2 / 2, ", Athletics +", num2 / 3, " XP."));
	}

	private static SkillObject SkillFor(string subject, out string id)
	{
		id = null;
		string t = (subject ?? string.Empty).ToLowerInvariant();
		foreach (KeyValuePair<string, string[]> word in Words)
		{
			if (word.Value.Any((string w) => t.Contains(w)))
			{
				id = word.Key;
				break;
			}
		}
		if (id == null)
		{
			return null;
		}
		string key = id;
		try
		{
			return MBObjectManager.Instance.GetObjectTypeList<SkillObject>().FirstOrDefault((SkillObject s) => string.Equals(s.StringId, key, StringComparison.OrdinalIgnoreCase));
		}
		catch
		{
			return null;
		}
	}

	private void Teach(Hero t, string subject)
	{
		string id;
		SkillObject skillObject = SkillFor(subject, out id);
		if (t != null && skillObject != null && !St.Taught.Contains(t.StringId + "|" + id + "|" + Today))
		{
			int skillValue = t.GetSkillValue(skillObject);
			int skillValue2 = Hero.MainHero.GetSkillValue(skillObject);
			float num = ((skillValue > skillValue2) ? Math.Max(0.25f, Math.Min(2f, 1f + (float)(skillValue - skillValue2) / 100f)) : 0.25f);
			int num2 = (int)((float)Cfg.S.ConversationLessonXp * num);
			Hero.MainHero.AddSkillXp(skillObject, num2);
			St.Taught.Add(t.StringId + "|" + id + "|" + Today);
			while (St.Taught.Count > 100)
			{
				St.Taught.RemoveAt(0);
			}
			Cfg.Say(string.Concat(t.Name, " teaches you", (skillValue > skillValue2) ? string.Empty : " a little", ": ", skillObject.Name, " +", num2, " xp."));
		}
	}

	public override void Session(CampaignGameStarter st)
	{
		AiAction aiAction = new AiAction();
		aiAction.Name = "teach_squire";
		aiAction.Usage = "teach_squire:subject=<reading|letters|swordplay|the lance|riding|archery|courtesy|tactics|medicine|tracking|the Seven>";
		aiAction.Description = "Use when you actually teach your squire something in what you say - so the lesson truly counts. To sit down together over a book, use study_with_squire instead.";
		aiAction.Who = (string id) => Follow.I.IsFollowingSafe(id) || id == _teachers;
		aiAction.Run = delegate(string id, Func<string, string> get, string raw)
		{
			Teach(W.H(id), get("subject") ?? raw);
		};
		Aii.Declare(aiAction);
	}

	public override void Tick(float dt)
	{
		Hero mentor = Squire.I.Mentor;
		_teachers = ((mentor == null || Squire.I.St.IsKnight) ? string.Empty : mentor.StringId);
	}
}
