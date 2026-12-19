using System;
using SandBox.Missions.MissionLogics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Map;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.Source.Missions;
using TaleWorlds.MountAndBlade.Source.Missions.Handlers;

namespace Tourneys;

public static class Scene
{
	public static bool Open(MissionLogic logic, string what)
	{
		try
		{
			if (Mission.Current != null)
			{
				return false;
			}
			MobileParty mainParty = MobileParty.MainParty;
			CampaignVec2 position = mainParty.Position;
			MapPatchData mapPatchAtPosition = Campaign.Current.MapSceneWrapper.GetMapPatchAtPosition(in position);
			string battleSceneForMapPatch = Campaign.Current.Models.SceneModel.GetBattleSceneForMapPatch(mapPatchAtPosition, isNavalEncounter: false);
			MissionInitializerRecord rec = new MissionInitializerRecord(battleSceneForMapPatch);
			try
			{
				rec.TerrainType = (int)Campaign.Current.MapSceneWrapper.GetFaceTerrainType(mainParty.CurrentNavigationFace);
			}
			catch
			{
			}
			rec.DamageToFriendsMultiplier = 1f;
			rec.DamageFromPlayerToFriendsMultiplier = 1f;
			rec.NeedsRandomTerrain = false;
			rec.PlayingInCampaignMode = true;
			rec.RandomTerrainSeed = MBRandom.RandomInt(10000);
			rec.AtmosphereOnCampaign = Campaign.Current.Models.MapWeatherModel.GetAtmosphereModel(position);
			rec.SceneHasMapPatch = true;
			rec.DecalAtlasGroup = 2;
			rec.SceneLevels = string.Empty;
			rec.PatchCoordinates = mapPatchAtPosition.normalizedCoordinates;
			rec.PatchEncounterDir = new Vec2(0f, 1f);
			Cfg.Log(what + ": opening " + battleSceneForMapPatch + ".");
			MissionState.OpenNew("Village", rec, (Mission m) => new MissionBehavior[9]
			{
				new CampaignMissionComponent(),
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
			Cfg.Say("The lists couldn't be set up here.");
			return false;
		}
	}
}
