using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ObjectSystem;

namespace WesterosKings;

public class Study : WkSystem
{
	public StudyState St = new StudyState();

	private static readonly Dictionary<string, string[]> SubjectWords = new Dictionary<string, string[]>
	{
		{
			"Scholarship",
			new string[10] { "read", "letter", "writ", "book", "history", "law", "heraldry", "lineage", "scholar", "maester" }
		},
		{
			"Tactics",
			new string[5] { "tactic", "battle", "war", "strategy", "siege" }
		},
		{
			"Charm",
			new string[4] { "courtesy", "manners", "court", "etiquette" }
		},
		{
			"Medicine",
			new string[4] { "wound", "heal", "medicine", "herb" }
		},
		{
			"Steward",
			new string[4] { "steward", "accounts", "ledger", "supply" }
		},
		{
			"Theology",
			new string[5] { "seven", "faith", "prayer", "septon", "gods" }
		},
		{
			"Leadership",
			new string[2] { "lead", "command" }
		}
	};

	private static string _subject;

	private static bool _opening;

	private static bool _ask;

	private static volatile string _knightSnap;

	private float _snapT;

	public override string Name => "study";

	public static Study I => WkBehavior.Get<Study>();

	private static int Today => (int)CampaignTime.Now.ToDays;

	internal static Hero Knight
	{
		get
		{
			Hero hero = ((Squire.I == null) ? null : Squire.I.Mentor);
			if (hero == null || Squire.I.St.IsKnight || !hero.IsAlive || hero.IsWounded)
			{
				return null;
			}
			return hero;
		}
	}

	public override object SaveState()
	{
		return St;
	}

	public override void LoadState(string json)
	{
		St = WkSystem.FromJson<StudyState>(json) ?? new StudyState();
	}

	internal static SkillObject SkillFor(string subject)
	{
		string t = (subject ?? string.Empty).ToLowerInvariant();
		string id = "Scholarship";
		foreach (KeyValuePair<string, string[]> subjectWord in SubjectWords)
		{
			if (subjectWord.Value.Any((string w) => t.Contains(w)))
			{
				id = subjectWord.Key;
				break;
			}
		}
		try
		{
			MBReadOnlyList<SkillObject> objectTypeList = MBObjectManager.Instance.GetObjectTypeList<SkillObject>();
			return objectTypeList.FirstOrDefault((SkillObject s) => string.Equals(s.StringId, id, StringComparison.OrdinalIgnoreCase)) ?? objectTypeList.FirstOrDefault((SkillObject s) => string.Equals(s.StringId, "Scholarship", StringComparison.OrdinalIgnoreCase)) ?? DefaultSkills.Steward;
		}
		catch
		{
			return DefaultSkills.Steward;
		}
	}

	private static bool Near(Hero k)
	{
		if (k == null)
		{
			return false;
		}
		if (Follow.I != null && Follow.I.IsFollowing(k))
		{
			return true;
		}
		if (k.PartyBelongedTo != null && k.PartyBelongedTo == MobileParty.MainParty)
		{
			return true;
		}
		Settlement currentSettlement = Settlement.CurrentSettlement;
		if (currentSettlement != null && (k.CurrentSettlement == currentSettlement || (k.PartyBelongedTo != null && k.PartyBelongedTo.CurrentSettlement == currentSettlement)))
		{
			return true;
		}
		try
		{
			return k.PartyBelongedTo != null && k.PartyBelongedTo.GetPosition2D.Distance(MobileParty.MainParty.GetPosition2D) < 3f;
		}
		catch
		{
			return false;
		}
	}

	public string CantStudy()
	{
		Hero knight = Knight;
		if (knight == null)
		{
			return "You have no knight to teach you.";
		}
		if (!Near(knight))
		{
			return string.Concat(knight.Name, " isn't with you.");
		}
		Settlement currentSettlement = Settlement.CurrentSettlement;
		if (Mission.Current == null && currentSettlement == null)
		{
			bool num;
			if (Cfg.S.OwnCamp)
			{
				num = CampNight.CantOpen() == null;
			}
			else
			{
				if (!Mods.Drills)
				{
					goto IL_007a;
				}
				num = PracticeDrills.CanStart() == null;
			}
			if (!num)
			{
				goto IL_007a;
			}
		}
		return null;
		IL_007a:
		return "There's nowhere to sit down with a book out here.";
	}

	public void Begin(string subject)
	{
		string text = CantStudy();
		if (text != null)
		{
			Cfg.Say(text);
			return;
		}
		_subject = ((!string.IsNullOrWhiteSpace(subject)) ? subject.Trim() : "letters");
		if (Mission.Current != null)
		{
			Mission.Current.AddMissionBehavior(new StudyLogic(Knight, _subject));
			Cfg.Log("Study: " + _subject + " - here, in this scene.");
		}
		else
		{
			_ask = true;
		}
	}

	public override void Tick(float dt)
	{
		Snap(dt);
		if (_ask && Mission.Current == null && (Scheduler.ScreenFree() || PlayerEncounter.Current != null))
		{
			_ask = false;
			Open();
		}
	}

	private void Open()
	{
		Settlement currentSettlement = Settlement.CurrentSettlement;
		Hero knight = Knight;
		try
		{
			if (currentSettlement != null && (currentSettlement.IsTown || currentSettlement.IsCastle) && currentSettlement.LocationComplex != null)
			{
				bool flag = knight != null && currentSettlement.OwnerClan == knight.Clan;
				string text = (((currentSettlement.IsCastle || flag) && currentSettlement.LocationComplex.GetLocationWithId("lordshall") != null) ? "lordshall" : ((currentSettlement.LocationComplex.GetLocationWithId("tavern") == null) ? "center" : "tavern"));
				_opening = true;
				MethodInfo methodInfo = AccessTools.Method(typeof(PlayerTownVisitCampaignBehavior), "OpenMissionWithSettingPreviousLocation");
				methodInfo.Invoke(null, new object[2] { "center", text });
				Cfg.Log(string.Concat("Study: ", _subject, " - ", text, " of ", currentSettlement.Name, "."));
				return;
			}
			if (currentSettlement == null && Cfg.S.OwnCamp && CampNight.CantOpen() == null)
			{
				string subj = _subject;
				Hero kk = knight;
				if (CampNight.I.Open(kk, delegate(Mission m)
				{
					m.AddMissionBehavior(new StudyLogic(kk, subj));
				}))
				{
					Cfg.Log("Study: " + _subject + " - by the camp fire (Westeros Kings' camp).");
					return;
				}
			}
			if (currentSettlement == null && Mods.Drills && PracticeDrills.CanStart() == null)
			{
				_opening = true;
				if (PracticeDrills.Start(march: true))
				{
					Cfg.Log("Study: " + _subject + " - by the camp fire.");
					return;
				}
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("study scene: " + (ex.InnerException ?? ex).Message);
		}
		_opening = false;
		Cfg.Say("There was nowhere quiet to sit down with a book just now.");
	}

	public override void OnMission(Mission m)
	{
		if (_opening)
		{
			_opening = false;
			Hero knight = Knight;
			if (knight != null)
			{
				m.AddMissionBehavior(new StudyLogic(knight, _subject));
			}
		}
	}

	public void Done(Hero k, string subject, float seconds)
	{
		if (k == null)
		{
			return;
		}
		if (seconds < 20f)
		{
			Cfg.Say(string.Concat("You close the book too soon - ", k.Name, " sighs."));
			return;
		}
		SkillObject skillObject = SkillFor(subject);
		Hero mainHero = Hero.MainHero;
		bool flag = St.Day != Today;
		St.Day = Today;
		int skillValue = k.GetSkillValue(skillObject);
		int skillValue2 = mainHero.GetSkillValue(skillObject);
		float num = Math.Max(0.5f, Math.Min(2f, 1f + (float)(skillValue - skillValue2) / 100f)) * Math.Min(1f, seconds / 60f);
		int num2 = (int)((float)Cfg.S.StudyXp * num * ((!flag) ? 0.25f : 1f));
		if (num2 > 0)
		{
			mainHero.AddSkillXp(skillObject, num2);
		}
		if (flag && Cfg.S.MentorRelationPerLesson > 0)
		{
			ChangeRelationAction.ApplyPlayerRelation(k, 1, affectRelatives: false, showQuickNotification: false);
		}
		Squire.I.St.LastLesson = subject + " from a book" + ((skillValue > skillValue2) ? string.Empty : " - you know as much as he does");
		Aii.Note(k, string.Concat("You sat with your squire ", mainHero.Name, " over a book and taught ", subject, (skillValue > skillValue2) ? "." : "; the squire knows it nearly as well as you."));
		Cfg.Say(string.Concat(k.Name, "'s lesson (", subject, "): ", skillObject.Name, " +", num2, " xp", (!flag) ? " (you've already studied today)." : "."));
		Cfg.Log(string.Concat("Study done: ", subject, ", ", (int)seconds, " s, ", skillObject.Name, " +", num2));
	}

	public override void Session(CampaignGameStarter st)
	{
		AiAction aiAction = new AiAction();
		aiAction.Name = "study_with_squire";
		aiAction.Usage = "study_with_squire:subject=<reading|letters|history|heraldry|law|courtesy|tactics|the Seven|medicine|accounts>";
		aiAction.Description = "Use when you and your squire agree to sit down over a book together now, to study. Westeros Kings brings you both to a quiet place (the hall, a tavern table, the camp fire) with the book open between you; then teach the lesson aloud.";
		aiAction.Who = delegate(string id)
		{
			string knightSnap = _knightSnap;
			return knightSnap != null && knightSnap == id;
		};
		aiAction.Run = delegate(string id, Func<string, string> get, string raw)
		{
			I?.Begin(get("subject") ?? Aii.Arg(raw, get, "subject"));
		};
		Aii.Declare(aiAction);
	}

	private void Snap(float dt)
	{
		if ((_snapT += dt) < 2f)
		{
			return;
		}
		_snapT = 0f;
		try
		{
			_knightSnap = Knight?.StringId;
		}
		catch
		{
		}
	}
}
