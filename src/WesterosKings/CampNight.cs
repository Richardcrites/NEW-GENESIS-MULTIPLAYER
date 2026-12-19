using System;
using System.Collections.Generic;
using System.Linq;
using SandBox.Conversation.MissionLogics;
using SandBox.Missions.MissionLogics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Map;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.Source.Missions;
using TaleWorlds.MountAndBlade.Source.Missions.Handlers;
using TaleWorlds.ObjectSystem;

namespace WesterosKings;

public class CampNight : WkSystem
{
	public CampNightState St = new CampNightState();

	private static readonly Dictionary<string, string[]> DutyInfo = new Dictionary<string, string[]>
	{
		{
			"horse",
			new string[2] { "Riding", "saw to your horse" }
		},
		{
			"arms",
			new string[2] { "Crafting", "saw to your arms and harness" }
		},
		{
			"watch",
			new string[2] { "Scouting", "kept the first watch" }
		}
	};

	public override string Name => "campnight";

	public static CampNight I => WkBehavior.Get<CampNight>();

	private static int Evening => (int)(CampaignTime.Now.ToHours / 24.0 + 0.3);

	public override object SaveState()
	{
		return St;
	}

	public override void LoadState(string json)
	{
		St = WkSystem.FromJson<CampNightState>(json) ?? new CampNightState();
	}

	public static string CantOpen()
	{
		if (Campaign.Current == null || MobileParty.MainParty == null)
		{
			return "No campaign is running.";
		}
		if (Mission.Current != null)
		{
			return "Already in a scene.";
		}
		MobileParty mainParty = MobileParty.MainParty;
		if (mainParty.MapEvent != null || mainParty.SiegeEvent != null || PlayerEncounter.Current != null)
		{
			return "Not while in a battle or siege.";
		}
		if (mainParty.CurrentSettlement != null)
		{
			return "Leave the settlement first.";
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
		return null;
	}

	public bool Open(Hero knight, Action<Mission> then = null)
	{
		string text = CantOpen();
		if (text != null)
		{
			Cfg.Say(text);
			return false;
		}
		try
		{
			MissionInitializerRecord rec = Record();
			Cfg.Log("Camp: opening " + rec.SceneName + " near " + W.NearName(MobileParty.MainParty) + ((knight == null) ? string.Empty : (" with " + knight.Name)) + ".");
			MissionState.OpenNew("Village", rec, (Mission m) => Behaviors(knight, then));
			return true;
		}
		catch (Exception ex)
		{
			Cfg.Log("camp open: " + ex);
			Cfg.Say("The camp scene couldn't open.");
			return false;
		}
	}

	public static bool OpenWith(MissionLogic logic, string what)
	{
		string text = CantOpen();
		if (text != null)
		{
			Cfg.Say(text);
			return false;
		}
		try
		{
			MissionInitializerRecord rec = Record();
			Cfg.Log(what + ": opening " + rec.SceneName + " near " + W.NearName(MobileParty.MainParty) + ".");
			MissionState.OpenNew("Village", rec, (Mission m) => new MissionBehavior[10]
			{
				new CampaignMissionComponent(),
				new MissionConversationLogic(),
				new BasicLeaveMissionLogic(askBeforeLeave: false),
				new MissionOptionsComponent(),
				new MissionBoundaryPlacer(),
				new MissionHardBorderPlacer(),
				new MissionBoundaryCrossingHandler(),
				new AgentHumanAILogic(),
				new MissionFacialAnimationHandler(),
				logic
			});
			return true;
		}
		catch (Exception ex)
		{
			Cfg.Log(what + " open: " + ex);
			Cfg.Say("The scene couldn't open.");
			return false;
		}
	}

	private static MissionInitializerRecord Record()
	{
		MobileParty mainParty = MobileParty.MainParty;
		CampaignVec2 position = mainParty.Position;
		MapPatchData mapPatchAtPosition = Campaign.Current.MapSceneWrapper.GetMapPatchAtPosition(in position);
		string battleSceneForMapPatch = Campaign.Current.Models.SceneModel.GetBattleSceneForMapPatch(mapPatchAtPosition, isNavalEncounter: false);
		MissionInitializerRecord result = new MissionInitializerRecord(battleSceneForMapPatch);
		try
		{
			result.TerrainType = (int)Campaign.Current.MapSceneWrapper.GetFaceTerrainType(mainParty.CurrentNavigationFace);
		}
		catch
		{
		}
		float num = 1f;
		try
		{
			num = Campaign.Current.Models.DifficultyModel.GetPlayerTroopsReceivedDamageMultiplier();
		}
		catch
		{
		}
		result.DamageToFriendsMultiplier = num;
		result.DamageFromPlayerToFriendsMultiplier = num;
		result.NeedsRandomTerrain = false;
		result.PlayingInCampaignMode = true;
		result.RandomTerrainSeed = MBRandom.RandomInt(10000);
		result.AtmosphereOnCampaign = Campaign.Current.Models.MapWeatherModel.GetAtmosphereModel(position);
		result.SceneHasMapPatch = true;
		result.DecalAtlasGroup = 2;
		result.SceneLevels = string.Empty;
		result.PatchCoordinates = mapPatchAtPosition.normalizedCoordinates;
		result.PatchEncounterDir = new Vec2(0f, 1f);
		return result;
	}

	private static IEnumerable<MissionBehavior> Behaviors(Hero knight, Action<Mission> then)
	{
		return new MissionBehavior[10]
		{
			new CampaignMissionComponent(),
			new MissionConversationLogic(),
			new BasicLeaveMissionLogic(askBeforeLeave: false),
			new MissionOptionsComponent(),
			new MissionBoundaryPlacer(),
			new MissionHardBorderPlacer(),
			new MissionBoundaryCrossingHandler(),
			new AgentHumanAILogic(),
			new MissionFacialAnimationHandler(),
			new CampLogic(knight, then)
		};
	}

	public void After(CampReport r)
	{
		if (r == null)
		{
			return;
		}
		try
		{
			Hero mainHero = Hero.MainHero;
			Hero knight = r.Knight;
			bool flag = St.LastNight != Evening;
			St.LastNight = Evening;
			St.Nights++;
			List<string> list = new List<string>();
			List<string> list2 = new List<string>();
			foreach (string duty in r.Duties)
			{
				if (DutyInfo.TryGetValue(duty, out var info))
				{
					SkillObject skillObject = MBObjectManager.Instance.GetObjectTypeList<SkillObject>().FirstOrDefault((SkillObject s) => s.StringId == info[0]) ?? DefaultSkills.Scouting;
					int num = (int)((float)Cfg.S.CampDutyXp * ((!(duty == "watch")) ? 1f : 1.5f) * ((!flag) ? 0.3f : 1f));
					if (num > 0)
					{
						mainHero.AddSkillXp(skillObject, num);
						list.Add(string.Concat(skillObject.Name, " +", num));
					}
					list2.Add(info[1]);
				}
			}
			if (knight != null && flag)
			{
				int num2 = 0;
				if (r.Ordered != null && r.Duties.Contains(r.Ordered))
				{
					num2++;
				}
				if (r.Duties.Count >= 2)
				{
					num2++;
				}
				if (r.Event == "ambush" && r.Fought)
				{
					num2 += 2;
				}
				if (r.Event == "deserter" && r.Caught)
				{
					num2++;
				}
				if (num2 > 0)
				{
					ChangeRelationAction.ApplyPlayerRelation(knight, Math.Min(3, num2), affectRelatives: false, showQuickNotification: false);
				}
				if (r.Ordered != null && !r.Duties.Contains(r.Ordered) && r.Seconds > 60f)
				{
					ChangeRelationAction.ApplyPlayerRelation(knight, -1, affectRelatives: false, showQuickNotification: false);
					list.Add(string.Concat(knight.Name, " notes what was left undone"));
				}
				List<string> list3 = new List<string>();
				if (list2.Count > 0)
				{
					list3.Add(string.Concat("at the camp near ", KnightMind.I.St.CampNear, " your squire ", mainHero.Name, " ", string.Join(", ", list2), (r.Ordered == null || !r.Duties.Contains(r.Ordered)) ? string.Empty : " as you asked"));
				}
				if (r.Event == "ambush")
				{
					list3.Add((!r.Won) ? "outlaws fell on your camp in the night" : ("outlaws fell on your camp in the night and were beaten off" + ((!r.Fought) ? string.Empty : ("; your squire fought at your side" + ((r.Kills <= 0) ? string.Empty : (" and cut down " + r.Kills))))));
				}
				if (r.Event == "deserter")
				{
					list3.Add((!r.Caught) ? "one of your men deserted in the night" : "your squire caught a man slipping away from the camp in the night and brought him back");
				}
				if (r.Event == "stranger" && r.Stranger != null)
				{
					list3.Add(string.Concat(r.Stranger.Name, " shared your fire for a night on the road"));
				}
				if (list3.Count > 0)
				{
					Aii.Note(knight, char.ToUpper(list3[0][0]) + string.Join("; ", list3).Substring(1) + ".");
				}
			}
			if (r.Event == "deserter" && !r.Caught && r.Deserter != null && knight != null && knight.PartyBelongedTo != null)
			{
				CharacterObject ch = MBObjectManager.Instance.GetObject<CharacterObject>(r.Deserter);
				TroopRoster memberRoster = knight.PartyBelongedTo.MemberRoster;
				if (ch != null && memberRoster.GetTroopRoster().Any((TroopRosterElement e) => e.Character == ch && e.Number - e.WoundedNumber > 0))
				{
					memberRoster.AddToCounts(ch, -1);
					list.Add(string.Concat("a ", ch.Name, " deserted ", knight.Name, "'s company"));
				}
			}
			if (r.Event == "ambush" && r.Won)
			{
				mainHero.AddSkillXp(DefaultSkills.Tactics, 40 + 20 * r.Kills);
				if (r.Kills > 0)
				{
					list.Add("you cut down " + r.Kills + " in the dark");
				}
			}
			if (r.Down)
			{
				try
				{
					mainHero.HitPoints = Math.Max(1, Math.Min(mainHero.HitPoints, mainHero.MaxHitPoints / 5));
				}
				catch
				{
				}
				list.Add("you wake at first light with your head bound up");
			}
			if (r.Event == "deserter" && r.Caught)
			{
				mainHero.AddSkillXp(DefaultSkills.Leadership, 80f);
				list.Add("Leadership +80");
			}
			if (r.Solo && flag && !r.Down && r.Seconds > 30f)
			{
				try
				{
					MobileParty mainParty = MobileParty.MainParty;
					foreach (TroopRosterElement item in mainParty.MemberRoster.GetTroopRoster())
					{
						if (item.Character != null && item.Character.IsHero)
						{
							Hero heroObject = item.Character.HeroObject;
							heroObject.HitPoints = Math.Min(heroObject.MaxHitPoints, heroObject.HitPoints + heroObject.MaxHitPoints / 4);
						}
					}
					mainParty.RecentEventsMorale += 3f;
					mainParty.SetMoveModeHold();
					list.Add("rested (wounds eased, morale up)");
				}
				catch (Exception ex)
				{
					Cfg.Log("camp rest: " + ex.Message);
				}
			}
			Cfg.Log("Camp night: " + (int)r.Seconds + " s, duties [" + string.Join(",", r.Duties) + "], ordered " + (r.Ordered ?? "-") + ", event " + (r.Event ?? "-") + ((!(r.Event == "ambush")) ? string.Empty : (((!r.Won) ? " not won" : " won") + ", kills " + r.Kills)) + ((!flag) ? " (already reckoned tonight)" : string.Empty));
			Cfg.Say("You sleep by the fire till first light." + ((list.Count <= 0) ? string.Empty : (" " + string.Join("; ", list) + ".")));
		}
		catch (Exception ex2)
		{
			Cfg.Log("camp after: " + ex2);
		}
	}
}
