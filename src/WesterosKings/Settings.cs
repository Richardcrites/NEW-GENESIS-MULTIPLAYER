namespace WesterosKings;

public class Settings
{
	public bool AddSquireStartOption = true;

	public int CampXpPerHour = 25;

	public int CampLessonHoursPerDay = 6;

	public int LessonXp = 400;

	public int LessonMinSeconds = 60;

	public int MentorRelationPerLesson = 1;

	public int ConversationLessonXp = 250;

	public int StudyXp = 300;

	public string StudyPose = "act_reader";

	public bool FightsOutsideWalls = true;

	public bool AiiDuelsInTown = true;

	public bool OwnCamp = true;

	public int CampMen = 14;

	public float CampTentTurn;

	public string CampDutyKey = "Y";

	public int CampDutyXp = 80;

	public float CampEventChance = 0.4f;

	public int CampBanterSeconds = 150;

	public bool CampInArmour;

	public string CampSitPose = "act_sit_idle_on_floor_1";

	public string CampSleepPose = "act_dungeon_prisoner_sleep_cycle";

	public string StudyBookHand = "right";

	public bool SquireTownGuard = true;

	public bool TownErrands = true;

	public bool DeedMender = true;

	public bool DeedHints = true;

	public int TownErrandMaxPeople = 16;

	public int TownErrandStaySeconds = 90;

	public int TownErrandXp = 200;

	public int TownErrandRelation = 3;

	public int TownErrandDeeds = 1;

	public bool SparInLessons = true;

	public int SparXpPerBlow = 40;

	public bool EnlistedEveningLesson = true;

	public int SquireStartAge = 16;

	public int DeedsToBeKnighted = 10;

	public int MinYearsAsSquire = 3;

	public bool KnightingCeremony = true;

	public string CeremonySeptScene = "ROT_sept_interior";

	public bool CeremonyKnightSpeaks = true;

	public int MinAgeToBeKnighted = 16;

	public int FieldValorEnemies = 150;

	public int DeedsPerTournamentWin = 3;

	public int DeedsPerBattleWon = 1;

	public int DeedsPerBattleAgainstLord = 2;

	public int MinEnemyTroopsForBattleDeed = 8;

	public int MeleeSkillToBeKnighted = 75;

	public int RidingToBeKnighted = 40;

	public int MinRelationWithKnightingLord;

	public bool AddSerToName = true;

	public int RenownForKnighthood = 50;

	public string DayneClanId = "clan_sturgia_4";

	public string EdricDayneId = "lord_2_16";

	public string StarfallId = "ROT_town9";

	public bool RequireDayneName = true;

	public bool RequireAtStarfall;

	public int TwoHandedForDawn = 125;

	public int DeedsForDawn = 30;

	public int TournamentWinsForDawn = 3;

	public int MinRelationWithDayne = 10;

	public int MinClanTierForDawn = 2;

	public bool SwordOfTheMorningInName = true;

	public int RenownForDawn = 200;

	public bool ShowMessages = true;

	public bool AskForStoryOnExistingSave = true;

	public int SquireMaxAge = 20;

	public int ExtraDeedsWithoutMentor = 5;

	public int MinRelationNonMentorKnight = 10;

	public int MentorRelationPerBattle = 1;

	public int DailySquireXp = 15;

	public bool FemaleKnightsMayTakeSquires;

	public int KnightMinMeleeSkill = 100;

	public int KnightMinRiding = 75;

	public int KnightMaxAge = 65;

	public bool StrictKnightsForRotLords = true;

	public bool SellswordPath = true;

	public int CompanyMinTroops = 20;

	public int CompanyFoundingCost = 1500;

	public float CompanyPayFactor = 1f;

	public int CompanyPursePerMan = 25;

	public int CompanyMinRelationWithKing = -20;

	public int CompanyRepPerContract = 8;

	public int CompanyRepForBreaking = 20;

	public int DeedsPerContract = 1;

	public string RoadHotkey = "F8";

	public int RoadSceneEveryHours = 12;

	public bool RoadTalk = true;

	public string RoadTalkKey = "T";

	public string JournalKey = "F7";

	public bool RoadTalkNeedsAlt = true;

	public bool RoadMemoriesToAIInfluence = true;

	public int RoadMemoriesKept = 40;

	public int RoadMemoriesPerPerson = 6;

	public string GearWishlist = string.Empty;

	public int MeritCap = 3;

	public int GiftMinRelation = 10;

	public int GiftCooldownDays = 30;

	public int GiftMaxValue = 60000;

	public float GiftCostFactor = 1f;

	public int DeedsForWarHorse = 8;

	public int DeedsForNobleHorse = 25;

	public bool KnightingGift = true;

	public bool DeedPopups = true;

	public int DeedPopupMinimum = 2;

	public bool OutlawErrands = true;

	public int OutlawRiderEveryDays = 24;

	public int OutlawErrandGapDays = 21;

	public int RoadOutlawGapDays = 10;

	public int OutlawErrandDays = 10;

	public float OutlawBandSize = 0.7f;

	public int DeedsPerOutlawHunt = 1;

	public int OutlawRelationReward = 6;

	public bool Armorer = true;

	public float ArmorerPriceFactor = 1.3f;

	public int ArmorerMaxBody = 50;

	public int ArmorerMaxHead = 51;

	public bool Artifacts = true;

	public bool Inspiration = true;

	public float InspirationChance = 0.03f;

	public bool Schemes = true;

	public int MaxSchemes = 2;

	public bool Epidemics = true;

	public float EpidemicChancePerDay = 0.0008f;

	public float EpidemicSpreadPerDay = 12f;

	public float EpidemicProsperityLoss = 8f;

	public int EpidemicDays = 90;

	public float KnightTourneyMaxDistance = 200f;

	public bool KnightInSept = true;

	public float KnightSeptMaxDistance = 150f;

	public bool NightCamp = true;

	public float CampFromHour = 20f;

	public float CampBreakHour = 6f;

	public float CampPushOnDistance = 15f;

	public bool Hunts = true;

	public bool Maesters = true;

	public bool Greyscale = true;

	public bool GreyscaleLethal;

	public bool BloodyFlux = true;

	public bool CompanyCamp = true;

	public int MaxContracts = 3;

	public int NotesMaxChars = 900;

	public bool WorldReacts = true;

	public int TalesKept = 40;

	public int TaleLifeDays = 120;

	public int TaleBattleMin = 40;

	public float TaleSpreadPerDay = 25f;

	public float TaleMaxReach = 600f;

	public float TaleLocalReach = 180f;

	public float TaleNotableReach = 320f;

	public float TaleLegendReach = 480f;

	public float TaleCultureBarrier = 1.6f;

	public float TaleNeckBarrier = 2.8f;

	public float TaleSeaBarrier = 4f;

	public bool NemesisArc = true;

	public int NemesisEveryDaysMin = 6;

	public int NemesisEveryDaysMax = 14;

	public int NemesisReckoningAt = -60;

	public int NemesisPoison = 4;

	public bool NemesisAmbush = true;

	public float NemesisBladesSize = 0.8f;

	public bool Acquaintances = true;

	public float AcqChance = 0.6f;

	public int AcqMax = 40;

	public int AcqJoinAt = 5;

	public bool PeopleOfTheRoad = true;

	public int CompanionLimitBonus = 8;

	public bool KnightsErrant = true;

	public int ErrantMax = 8;

	public int ErrantMaxMen = 3;

	public int ErrantDaysMin = 5;

	public int ErrantDaysMax = 14;

	public bool LifeEvents = true;

	public bool LifeFriends = true;

	public bool LifeMind = true;

	public bool LifeFeasts = true;

	public bool LifeTraits = true;

	public bool LifeScenes = true;

	public int LifeEveryDays = 2;

	public float LifeChance = 0.5f;

	public int LifeTraitPoints = 100;

	public int LifeFriendAt = 5;

	public float LifeWoundChance = 0.5f;

	public int LifeFeastEveryHours = 8;

	public int LifeSceneSeconds = 300;

	public bool RadiantEvents = true;

	public bool RadiantTown = true;

	public bool RadiantRoad = true;

	public bool RadiantSummons = true;

	public bool RadiantRenown = true;

	public int RadiantEveryHours = 22;

	public float RadiantChance = 0.6f;

	public int RadiantRenownDeeds = 8;

	public float RadiantSummonsRange = 70f;

	public int RadiantSummonsDays = 6;

	public int RadiantTaskDays = 10;

	public int RadiantSummonsGapDays = 14;

	public int RadiantMaxReward = 1500;

	public int RadiantRelation = 3;

	public int RadiantXp = 150;

	public int RadiantStaySeconds = 60;

	public int RadiantBoutDeeds = 1;

	public float RadiantBoutRenown = 5f;

	public bool CeremonyAIWords = true;

	public bool CeremonyCheerSound = true;

	public bool BodyChoiceInMenus;

	public bool BodyChoice = true;

	public bool ArmorerWeapons = true;

	public int ArmorerMaxWeaponTier = 5;

	public bool KnightKeepsHisWord = true;

	public bool KnightTravelsWhenIdle = true;

	public int KnightIdleHours = 12;

	public int KnightRestHours = 96;

	public int KnightTourneyChance = 60;

	public int KnightMaxTripDays = 10;

	public float KnightWarRadius = 25f;

	public float KnightHuntRadius = 18f;

	public bool AllKnightsChooseTheirRoad = true;

	public bool OtherKnightsOnlyInPeace = true;

	public int OtherKnightIdleHours = 24;

	public bool OtherKnightNews = true;

	public float KnightFarRide = 120f;

	public string AlwaysKnightNames = "Oberyn Martell,Brienne of Tarth,Jaime Lannister,Barristan Selmy,Arthur Dayne,Loras Tyrell,Garlan Tyrell,Brynden Tully,Jorah Mormont,Davos Seaworth,Kevan Lannister,Randyll Tarly,Gregor Clegane,Lyn Corbray,Vardis Egen,Rodrik Cassel,Gerold Dayne,Quentyn Martell,Andrey Dalt,Deziel Dalt,Daemon Sand,Ryon Allyrion,Gulian Qorgyle,Ulwyck Uller,Arys Oakheart,Balon Swann,Boros Blount,Meryn Trant,Osmund Kettleblack,Justin Massey,Harwood Fell,Alliser Thorne,Endrew Tarth,Marq Piper,Raymun Darry,Robin Ryger,Hendry Bracken,Addam Marbrand,Flement Brax,Beric Dondarrion,Donnel Swann,Ronnet Connington,Rolland Storm,Bryce Caron,Eldon Estermont,Aemon Estermont,Donnel Waynwood,Jasper Redfort";

	public string NotKnightNames = "Alleras,Sarella Sand,Sandor Clegane,Tyrion Lannister,Petyr Baelish,Varys,Pycelle,Doran Martell,Areo Hotah,Samwell Tarly,Qyburn,Joffrey Baratheon,High Sparrow,Gyles Rosby,Ulf,Dolf,Edric Dayne,Bowen Marsh,Cotter Pyke,Othell Yarwyck,Qhorin Halfhand,Rast,Karl Tanner,Ambrose,Fredard";

	public string NotKnightHeroIds = string.Empty;

	public bool LoreDescriptions = true;

	public bool LoreStanding = true;

	public int SettingsVersion = 10;

	public int DreamEveryHours = 60;

	public float DreamChance = 0.6f;

	public bool StressReliefTalk = true;

	public int StressTalkRelief = 3;

	public int StressTalkDailyMax = 15;

	public int StressFriendDaily = 2;

	public bool SquireAsksFitSquires = true;

	public bool WesterosCreation = true;

	public bool WesterosBkStarts = true;

	public bool WesterosLifestyles = true;

	public bool StartOutfits = true;

	public string StartArmor = "bronn_armor2";

	public string StartHorse = "sumpter_horse";

	public bool DuelInArmour = true;

	public bool TownFightsInArena = true;

	public bool TrainingYard = true;

	public int YardXpPerBlow = 6;

	public int YardBlowsPerDay = 80;

	public float YardTiredFactor = 0.25f;

	public float YardKnightBonus = 1.5f;

	public string StartArmorSellsword = "bronn_armor1";

	public int MaxPromptsPerDay = 3;

	public float MinHoursBetweenPrompts = 4f;

	public bool FollowInCompany = true;

	public bool CompanyMenu = true;

	public bool FollowEnterSettlements = true;

	public bool FollowJoinBattles = true;

	public bool RestoreHorseCoats = true;

	public bool Whistle = true;

	public string WhistleKey = "H";

	public bool KeepStolenHorses = true;

	public bool StolenHorseHarness = true;

	public float FollowJoinDistance = 8f;

	public float FollowCatchUpDistance = 3f;

	public int FollowAwayHours = 24;

	public int FollowLapseHours = 120;

	public int FollowMaxRetinue = 12;

	public bool KnightTemperaments = true;

	public float KnightPlanWeight = 1f;

	public string LoreTemperaments = "Daemon Sand=courtier,jouster@Sunspear,Godsgrace;Arys Oakheart=courtier,dutiful@King's Landing;Barristan Selmy=dutiful,courtier@King's Landing;Jaime Lannister=jouster,courtier@King's Landing;Loras Tyrell=jouster@Highgarden,King's Landing;Gerold Dayne=errant@High Hermitage;Edric Dayne=dutiful@Starfall;Brynden Tully=dutiful,errant@Riverrun;Jorah Mormont=errant;Duncan the Tall=errant,dutiful;Brienne of Tarth=errant,dutiful@Evenfall Hall;Sandor Clegane=errant;Gregor Clegane=reaver@Clegane's Keep;Beric Dondarrion=errant@Blackhaven;Garlan Tyrell=dutiful@Highgarden;Balon Swann=courtier,dutiful;Osmund Kettleblack=courtier;Meryn Trant=courtier";

	public string WesterosCultureIds = "vale,river,reach,stormlands,dragonstone,vlandia,crownlands,nightswatch,westeros";

	public string NorthCultureIds = "battania,skagosi,north,northmen,first_men";

	public string IronbornCultureIds = "sturgia,ironborn,iron_islands";

	public string NonKnightlyCultureIds = "freefolk,khuzait,valyrian,ghiscari,summer,empire,myrish,volantine,pentoshi,lyseni,tyroshi,qohorik,norvos,nord,sarnor,yiti,qartheen,ibbenese";

	public string DornishCultureIds = "aserai,dorne,dornish";

	public int DeedsToSwearSword = 8;

	public int MeleeToSwearSword = 60;

	public int DeedsPerRaid = 1;

	public int DeedsToBecomeCaptain = 15;

	public string KnownSecretKeepers = "Arthur Dayne:ROTlord_512,lord_5_5;Rhaegar Targaryen:ROTlord_512,lord_5_5";

	public bool SyncToAIInfluence = true;

	public int PublicStoryUsageChance = 70;
}
