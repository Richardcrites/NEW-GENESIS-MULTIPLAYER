using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using MCM.Abstractions.Base.Global;
using MCM.Abstractions.FluentBuilder;
using MCM.Abstractions.FluentBuilder.Models;
using MCM.Common;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Library;

namespace WesterosKings;

internal static class Mcm
{
	private class P
	{
		public string G;

		public string F;

		public string Name;

		public string Hint;

		public float Min;

		public float Max;
	}

	private const string G1 = "1. Squire & knighthood";

	private const string G2 = "2. Riding with your knight";

	private const string G3 = "3. How knights choose their road";

	private const string G4 = "4. Sword of the Morning";

	private const string G5 = "5. Who is a knight";

	private const string G6 = "6. AI Influence";

	private const string G7 = "7. Pacing & general";

	private static readonly P[] Spec = new P[]
	{
		B("1. Squire & knighthood", "WesterosCreation", "Westeros character creation", "Birth, your house's lord, childhood, adolescence, coming of age, a deed of note, where your story begins. Off = Realm of Thrones' own pages."),
		B("1. Squire & knighthood", "WesterosBkStarts", "Banner Kings starts for Westeros", "Its start screen becomes the one place you choose where your story begins: Squire on the Road, Landed Knight, Sellsword of the Free Cities... Off = Banner Kings' own starts and Westeros Kings' creation page."),
		B("1. Squire & knighthood", "StartOutfits", "Dress you for where your story begins", "Bronn's leather on the road, a house gambeson at your lord's seat... Off = Realm of Thrones' creation gear."),
		B("1. Squire & knighthood", "StartArmor", "Starting armour on the road (item id)", "Default bronn_armor2 (Bronn Leather Armor). Any body armour id works."),
		B("1. Squire & knighthood", "StartArmorSellsword", "Starting armour as a sellsword (item id)", "Default bronn_armor1 (Bronn Leather Armor with Mail)."),
		B("1. Squire & knighthood", "StartHorse", "Starting horse (item id)", "sumpter_horse = the plain pack horse every start rides. Empty = keep the horse the game gives you."),
		B("1. Squire & knighthood", "AddSquireStartOption", "Squire age at character creation", "Offer the squire's age (16) on the Starting Age page."),
		N("1. Squire & knighthood", "DeedsToBeKnighted", "Deeds to be knighted", 1f, 50f, "How many deeds a squire needs before a knight will dub them."),
		N("1. Squire & knighthood", "MinYearsAsSquire", "Years of service as a squire", 0f, 10f, "Lore: squires serve for years. A game year is 84 days."),
		N("1. Squire & knighthood", "MinAgeToBeKnighted", "Youngest age to be knighted", 12f, 30f, string.Empty),
		N("1. Squire & knighthood", "FieldValorEnemies", "Valor in the field: enemy host size", 0f, 1000f, "Beating a lord's host this big halves the service you still owe (once). 0 = off."),
		N("1. Squire & knighthood", "MeleeSkillToBeKnighted", "Melee skill to be knighted", 0f, 300f, "Best of One-Handed, Two-Handed and Polearm."),
		N("1. Squire & knighthood", "RidingToBeKnighted", "Riding to be knighted", 0f, 300f, string.Empty),
		N("1. Squire & knighthood", "DeedsPerTournamentWin", "Deeds per tourney win", 0f, 10f, string.Empty),
		N("1. Squire & knighthood", "DeedsPerBattleWon", "Deeds per battle won", 0f, 5f, string.Empty),
		N("1. Squire & knighthood", "DeedsPerBattleAgainstLord", "Deeds per victory over a lord's host", 0f, 10f, string.Empty),
		B("1. Squire & knighthood", "KnightInSept", "Your knight takes you to a sept to knight you", "On the road with him, he rides for the nearest sept to do it properly."),
		N("1. Squire & knighthood", "KnightSeptMaxDistance", "Farthest sept he'll ride for", 20f, 400f, string.Empty),
		B("1. Squire & knighthood", "KnightingCeremony", "Knighting ceremony scene", "Sept (anointed), roadside or field (valor)."),
		B("1. Squire & knighthood", "AddSerToName", "Add \"Ser\" to your name when knighted", string.Empty),
		N("1. Squire & knighthood", "LessonXp", "XP for a full lesson with your knight", 0f, 2000f, "Goes to the skill of the weapon you fight with (your best melee skill if unarmed). Scaled x0.5 to x2 by how far your knight is ahead of you in it."),
		B("1. Squire & knighthood", "SparInLessons", "Your knight spars with you in lessons", "A real bout; no one is hurt."),
		N("1. Squire & knighthood", "CampXpPerHour", "XP per hour of drill while his company rests", 0f, 200f, string.Empty),
		N("1. Squire & knighthood", "DailySquireXp", "Daily XP riding with your knight", 0f, 200f, string.Empty),
		B("2. Riding with your knight", "FollowInCompany", "Ride inside his company (enlisted)", "Your party travels hidden inside his: where he rides, into an army with him, at his side when he fights. Give your own order on the map to ride out; ride up to him to fall back in. Off: you ride beside him as your own party."),
		B("2. Riding with your knight", "CompanyMenu", "Service menu in his company", "While you ride in his company you sit in a service menu, as an enlisted man: the days pass on the road, and from it you speak with him, see to your men and gear, look at the map, ride out or leave his service. Off: you watch the open map."),
		B("2. Riding with your knight", "FollowEnterSettlements", "Ride into towns and castles with him", string.Empty),
		B("2. Riding with your knight", "FollowJoinBattles", "Called to his side when he fights", "The game's own join-battle menu."),
		N("2. Riding with your knight", "FollowJoinDistance", "How close to join his fight", 2f, 30f, string.Empty),
		N("2. Riding with your knight", "FollowCatchUpDistance", "Ride this close to fall back in", 1f, 10f, string.Empty),
		N("2. Riding with your knight", "FollowAwayHours", "Hours away before he notices", 6f, 240f, string.Empty),
		N("2. Riding with your knight", "FollowLapseHours", "Hours away before he stops expecting you", 24f, 720f, "You stay his squire."),
		N("2. Riding with your knight", "FollowMaxRetinue", "Most men behind a squire before he asks", 0f, 200f, "0 = no limit."),
		B("2. Riding with your knight", "NightCamp", "He makes camp at night", "He truly halts (or seeks a roof nearby); breaks camp at dawn or at any danger."),
		N("2. Riding with your knight", "CampFromHour", "Makes camp from (hour)", 16f, 23f, string.Empty),
		N("2. Riding with your knight", "CampBreakHour", "Breaks camp at (hour)", 3f, 10f, string.Empty),
		N("2. Riding with your knight", "CampPushOnDistance", "Pushes on if this close to where he's going", 0f, 60f, string.Empty),
		B("3. How knights choose their road", "KnightTemperaments", "Knights choose their road by temperament", "Plans become scores in the game's own AI - the realm's needs come first."),
		B("3. How knights choose their road", "KnightTravelsWhenIdle", "Idle knights set out somewhere", "Tourneys, home, their liege, riding against outlaws, their haunts."),
		N("3. How knights choose their road", "KnightIdleHours", "Hours between his idle choices", 6f, 96f, string.Empty),
		N("3. How knights choose their road", "KnightPlanWeight", "How strongly plans weigh", 0.2f, 3f, "Against the game's own scores (about 0-2)."),
		N("3. How knights choose their road", "KnightTourneyMaxDistance", "Farthest tourney he'll ride for", 20f, 400f, string.Empty),
		N("3. How knights choose their road", "KnightFarRide", "Farthest he'll ride for his liege", 20f, 400f, string.Empty),
		N("3. How knights choose their road", "KnightWarRadius", "Enemy lords this close: the realm comes first", 5f, 80f, string.Empty),
		B("3. How knights choose their road", "AllKnightsChooseTheirRoad", "Every knight, not only yours", string.Empty),
		B("3. How knights choose their road", "OtherKnightsOnlyInPeace", "Other knights only in peacetime", string.Empty),
		B("3. How knights choose their road", "LoreTemperaments", "Lore temperaments", "Name=tags@haunts;... tags: jouster, courtier, dutiful, errant, homebody, reaver."),
		N("4. Sword of the Morning", "TwoHandedForDawn", "Two-Handed skill for Dawn", 0f, 330f, string.Empty),
		N("4. Sword of the Morning", "DeedsForDawn", "Deeds for Dawn", 0f, 100f, string.Empty),
		N("4. Sword of the Morning", "TournamentWinsForDawn", "Tourney wins for Dawn", 0f, 20f, string.Empty),
		N("4. Sword of the Morning", "MinRelationWithDayne", "Relation with the Lord of Starfall", -100f, 100f, string.Empty),
		N("4. Sword of the Morning", "MinClanTierForDawn", "Clan tier for Dawn", 0f, 6f, string.Empty),
		B("4. Sword of the Morning", "RequireDayneName", "Must be a Dayne", string.Empty),
		B("4. Sword of the Morning", "RequireAtStarfall", "Must be at Starfall", string.Empty),
		B("4. Sword of the Morning", "SwordOfTheMorningInName", "Take the title in your name", string.Empty),
		B("5. Who is a knight", "StrictKnightsForRotLords", "Lore list only for ROT's lords", "ROT's own lords count as knights only if on the knights list."),
		B("5. Who is a knight", "FemaleKnightsMayTakeSquires", "Ladies may be knights", "Lore: no (except those on the list, like Brienne)."),
		N("5. Who is a knight", "KnightMinMeleeSkill", "Melee skill of a knight (fallback rule)", 0f, 300f, string.Empty),
		N("5. Who is a knight", "KnightMinRiding", "Riding of a knight (fallback rule)", 0f, 300f, string.Empty),
		N("5. Who is a knight", "KnightMaxAge", "Oldest knight who takes squires", 30f, 100f, string.Empty),
		B("5. Who is a knight", "AlwaysKnightNames", "Always knights (comma separated)", string.Empty),
		B("5. Who is a knight", "NotKnightNames", "Never knights (comma separated)", string.Empty),
		B("6. AI Influence", "CeremonyAIWords", "Your knight speaks the knighting", "His own words, voiced; you answer with your vow."),
		B("6. AI Influence", "CeremonyKnightSpeaks", "He speaks to you afterwards", string.Empty),
		N("6. AI Influence", "NotesMaxChars", "Most characters added to a character's prompt", 200f, 3000f, "Tokens."),
		B("6. AI Influence", "TrainingYard", "Training yard", "In a castle (or a town, with your knight): pells to drill at. Weapon skill for the blows you land, more with your knight watching."),
		N("6. AI Influence", "YardBlowsPerDay", "Training yard: blows that count fully each day", 10f, 300f, "After this your arms are tired: blows still teach, but less (see below). A new day starts at midnight in game."),
		N("6. AI Influence", "YardTiredFactor", "Training yard: tired blows teach (0-1)", 0f, 1f, "Past the day's full blows, each blow teaches this much of a fresh one. 0 = nothing (the old way)."),
		N("6. AI Influence", "YardXpPerBlow", "Training yard: XP per blow", 1f, 30f, "Scaled by how clean your blows are."),
		B("6. AI Influence", "DuelInArmour", "Duels in battle armour", "When you and someone agree a fight, you both fight in your battle armour, not your town clothes."),
		B("6. AI Influence", "FightsOutsideWalls", "Castle drills and duels outside the walls", "At a castle (or a town with no arena) the training yard and duels are held on the practice ground outside the walls: AI Influence's guards answer any fight inside a settlement."),
		B("6. AI Influence", "AiiDuelsInTown", "Duels in towns: AI Influence's own", "In a town (tavern, streets) characters use AI Influence's own friendly duel - its guards leave that alone. Westeros Kings' duel (with stakes) stays for the road, camp and castles."),
		B("6. AI Influence", "TownFightsInArena", "Town fights in the arena", "In a town with an arena, duels and the training yard are held there, not in the streets: AI Influence's town guards answer any fight in the streets. Turn off if you have turned those guards off."),
		B("6. AI Influence", "RoadTalkKey", "Talk key in scenes", "Key name, e.g. T."),
		B("6. AI Influence", "JournalKey", "Journal key (on the map)", "Opens your journal: knightly standing, reflections, your true parent. Key name, e.g. F7. Empty = none."),
		B("6. AI Influence", "RoadTalkNeedsAlt", "Talk key needs Alt", string.Empty),
		B("7. Pacing & general", "RestoreHorseCoats", "Horses keep their own coats", "The Horses mod leaves every horse of a kind in one coat. This puts back each horse's coats from the game's files; the Horses mod's own coloured horses keep theirs."),
		B("7. Pacing & general", "Whistle", "Whistle for your horse", "On foot in a fight, press the key and the last horse you rode comes to you, if it lives and no one else has it."),
		B("7. Pacing & general", "WhistleKey", "Whistle key", "A key name: H, J, P, F7... (Horses' own whistle is on P.)"),
		B("7. Pacing & general", "KeepStolenHorses", "Keep horses taken in battle", "Mount an enemy's horse in a field battle and it is yours: if you ride it off the field, or you win and it is still alive."),
		B("7. Pacing & general", "StolenHorseHarness", "...with its saddle and barding", "The harness it wore comes with it."),
		N("7. Pacing & general", "MaxPromptsPerDay", "Popups a day", 1f, 12f, "Story beats and replies to your own actions don't count."),
		N("7. Pacing & general", "MinHoursBetweenPrompts", "Hours between popups", 0f, 24f, string.Empty),
		B("7. Pacing & general", "ShowMessages", "Show messages", string.Empty),
		B("7. Pacing & general", "BodyChoice", "Allow changing your body (race)", "From the button in this section (in a campaign). Race is only the body model, never your culture, house or story."),
		B("8a. More: Squire & Knighthood", "CeremonySeptScene", "Sept scene", "Scene for the anointing. Empty = the lord's hall."),
		N("8a. More: Squire & Knighthood", "MinEnemyTroopsForBattleDeed", "Enemies needed for a battle deed", 0f, 100f, "Skirmishes smaller than this don't count."),
		N("8a. More: Squire & Knighthood", "SquireMaxAge", "Oldest age a knight will take a squire", 14f, 40f, string.Empty),
		B("8a. More: Squire & Knighthood", "StudyPose", "Study: reading pose", "The pose you hold while studying. act_reader (default), act_childhood_book, or any action name."),
		B("8a. More: Squire & Knighthood", "StudyBookHand", "Study: book in which hand", "right, left, or none (if the pose already shows a book)."),
		B("2. Riding with your knight", "OwnCamp", "Westeros Kings' own camp scene", "Nights on the road: his camp in 3D - tents, fire, his horse and arms, duties, fireside talk, night events. Off = Practice Drills' camp."),
		N("2. Riding with your knight", "CampMen", "Camp: men in the scene", 0f, 40f, string.Empty),
		B("2. Riding with your knight", "CampDutyKey", "Camp: duty key", "Walk up to his horse, his arms or the watch post and press it. Key name, e.g. Y."),
		N("2. Riding with your knight", "CampDutyXp", "Camp: XP per duty", 0f, 500f, "Once a night in full."),
		N("2. Riding with your knight", "CampEventChance", "Camp: chance of a night event", 0f, 1f, "Outlaws out of the dark, a deserter, a stranger at the fire."),
		N("2. Riding with your knight", "CampBanterSeconds", "Camp: seconds between companions' talk", 60f, 900f, "AI Influence."),
		B("2. Riding with your knight", "CampInArmour", "Camp: in armour", "Off = camp clothes."),
		N("2. Riding with your knight", "CampTentTurn", "Camp: turn tents (degrees)", -180f, 180f, "Extra turn on top of the built-in one. 0 = doors face the fire; if a tent set still faces wrong, try 180 (or 90 / -90)."),
		B("2. Riding with your knight", "CampSitPose", "Camp: sitting pose", "Action name for sitting by the fire."),
		B("2. Riding with your knight", "CampSleepPose", "Camp: sleeping pose", "Action name for men asleep by the tents."),
		N("8a. More: Squire & Knighthood", "StudyXp", "XP for studying a book with your knight", 0f, 2000f, "Once a day in full: in the hall, a tavern or by the camp fire, the book open in your hands."),
		N("8a. More: Squire & Knighthood", "ConversationLessonXp", "XP for a lesson taught in conversation", 0f, 2000f, "AI Influence: reading trains Scholarship (Banner Kings), the sword One-Handed, and so on."),
		B("8b. AI Influence", "DeedMender", "Mend deeds written in the wrong form", "When the model writes an offered deed wrongly (name once, as its own key...), it still happens. Logged in westeros_kings.log."),
		B("8b. AI Influence", "DeedHints", "Show the model the deed form each turn", "A short line with the exact form of the deeds it is offered. Helps DeepSeek and other small models."),
		B("8b. AI Influence", "TownErrands", "NPCs can stage errands in town", "An NPC who agrees to do something with you in town (hand out bread, a vigil, a meeting) leads you there in 3D."),
		N("8b. AI Influence", "TownErrandMaxPeople", "Most people at an errand", 0f, 30f, string.Empty),
		N("8b. AI Influence", "TownErrandStaySeconds", "Seconds to stay for a 'stay' errand", 15f, 600f, "Vigils, meetings, watches."),
		N("8b. AI Influence", "TownErrandXp", "Charm XP for an errand", 0f, 2000f, string.Empty),
		N("8b. AI Influence", "TownErrandRelation", "Relation with the one who asked", 0f, 20f, string.Empty),
		N("8b. AI Influence", "TownErrandDeeds", "Deeds for charity errands", 0f, 5f, string.Empty),
		B("8a. More: Squire & Knighthood", "SquireTownGuard", "Keep town visits whole while you ride as a squire", "Fixes the stale town visits ROT's enlistment can leave behind (tourney crashes, stuck town screens)."),
		N("8a. More: Squire & Knighthood", "SparXpPerBlow", "Extra lesson XP per blow you land", 0f, 200f, "Doubled if you beat him."),
		B("8e. Sellsword company", "SellswordPath", "Sellsword captain path", string.Empty),
		N("8e. Sellsword company", "CompanyMinTroops", "Men needed to raise a company", 0f, 200f, string.Empty),
		N("8e. Sellsword company", "CompanyFoundingCost", "Cost to raise a company", 0f, 20000f, string.Empty),
		N("8e. Sellsword company", "CompanyPayFactor", "Daily pay multiplier", 0.1f, 5f, "Multiplies the realm's mercenary rate."),
		N("8e. Sellsword company", "CompanyPursePerMan", "Signing purse per man (per 30 days)", 0f, 200f, string.Empty),
		N("8e. Sellsword company", "CompanyMinRelationWithKing", "Kings below this relation won't hire you", -100f, 100f, string.Empty),
		N("8e. Sellsword company", "CompanyRepPerContract", "Reputation per contract honored", 0f, 50f, string.Empty),
		N("8e. Sellsword company", "CompanyRepForBreaking", "Reputation lost for breaking a contract", 0f, 100f, string.Empty),
		N("8e. Sellsword company", "DeedsPerContract", "Deeds per contract honored", 0f, 5f, string.Empty),
		B("8f. Gifts, errands, armorer", "GearWishlist", "Gear wishlist (comma separated)", "Item names or ids, in the order you want them. Gifts and the armorer offer these first."),
		N("8f. Gifts, errands, armorer", "GiftMinRelation", "Relation a giver needs", -100f, 100f, string.Empty),
		N("8f. Gifts, errands, armorer", "GiftCooldownDays", "Days between gifts from one giver", 1f, 120f, string.Empty),
		N("8f. Gifts, errands, armorer", "MeritCap", "Merit you can bank", 1f, 10f, "Deeds, contracts and errands earn merit; a gift spends one."),
		N("8f. Gifts, errands, armorer", "DeedsForWarHorse", "Deeds before gifts are warhorses", 0f, 100f, string.Empty),
		N("8f. Gifts, errands, armorer", "DeedsForNobleHorse", "Deeds before gifts are destriers", 0f, 200f, string.Empty),
		B("8f. Gifts, errands, armorer", "KnightingGift", "Gift from the knight who knights you", string.Empty),
		B("8f. Gifts, errands, armorer", "DeedPopups", "Popups for great deeds", string.Empty),
		N("8f. Gifts, errands, armorer", "DeedPopupMinimum", "Deeds worth a popup", 1f, 10f, string.Empty),
		B("8f. Gifts, errands, armorer", "OutlawErrands", "Outlaw errands", "Bands spawned near villages for you to hunt."),
		N("8f. Gifts, errands, armorer", "OutlawRiderEveryDays", "A rider brings word every N days (chance)", 0f, 60f, "0 = never."),
		N("8f. Gifts, errands, armorer", "OutlawErrandGapDays", "Days between outlaw hunts (unasked)", 0f, 90f, "Riders, lords and summons: after one hunt is offered, none for this long. Asking in a village always works."),
		N("8f. Gifts, errands, armorer", "RoadOutlawGapDays", "Days between outlaws on the road", 0f, 60f, "Outlaws stopping a cart: the road event."),
		N("8f. Gifts, errands, armorer", "OutlawErrandDays", "Days to hunt a band down", 3f, 30f, string.Empty),
		N("8f. Gifts, errands, armorer", "OutlawBandSize", "Band size vs your company", 0.2f, 2f, string.Empty),
		N("8f. Gifts, errands, armorer", "DeedsPerOutlawHunt", "Deeds per band hunted down", 0f, 5f, string.Empty),
		B("8f. Gifts, errands, armorer", "Armorer", "Armorer in towns", "Commission fine or masterwork pieces."),
		N("8f. Gifts, errands, armorer", "ArmorerMaxBody", "Strongest body armor the armorer sells", 20f, 80f, "Keeps overpowered kit out of the forge (your wishlist is always offered)."),
		N("8f. Gifts, errands, armorer", "ArmorerMaxHead", "Strongest helmet the armorer sells", 20f, 80f, string.Empty),
		B("8g. Intrigue & fortune", "Artifacts", "Artifacts with histories", "Gifts, prizes and masterworks gather the deeds done while you carry them."),
		B("8g. Intrigue & fortune", "Inspiration", "Inspired companions", "A smith, novice, singer or healer is inspired: fund it for a masterwork, a treatise, a song, remedies."),
		B("8g. Intrigue & fortune", "Schemes", "Schemes ('Scheme...' in towns and castles)", "Befriend, sway, uncover secrets, discredit - over days, with risk."),
		N("8g. Intrigue & fortune", "MaxSchemes", "Most schemes at once", 1f, 5f, string.Empty),
		B("8g. Intrigue & fortune", "Epidemics", "Epidemics", "Sickness breaks out in a town and spreads; your company can sicken."),
		N("8g. Intrigue & fortune", "EpidemicChancePerDay", "Chance of a great plague each day", 0f, 0.01f, "Default 0.0008 - about once in fifteen game years, as in the books."),
		N("8h. The world reacts", "TaleLocalReach", "How far an ordinary story travels", 50f, 600f, "Most deeds stay local."),
		N("8h. The world reacts", "TaleNotableReach", "How far a notable story travels", 50f, 600f, "A tourney won, a lord beaten, a bear killed."),
		N("8h. The world reacts", "TaleLegendReach", "How far a legendary story travels", 50f, 600f, "A knighting in a sept, a snow bear, a white hart."),
		N("8h. The world reacts", "TaleNeckBarrier", "How hard it is for stories to cross the Neck", 1f, 6f, "Stories travel this many times slower between the North and the south."),
		N("8h. The world reacts", "TaleSeaBarrier", "How hard it is for stories to cross the Narrow Sea", 1f, 8f, "Between Westeros and Essos."),
		N("8h. The world reacts", "TaleCultureBarrier", "How much slower stories cross into another land", 1f, 4f, "Between different cultures in Westeros."),
		B("8i. Sickness & maesters", "Hunts", "Hunts (needs Artem's Hunts)", "Invitations to hunt, troubled villages, your huntsman, go_hunting in conversation; trophies and tales."),
		B("8i. Sickness & maesters", "Maesters", "Maesters at every town and castle", "Named, serving the keep's lord. The Citadel at Oldtown."),
		B("8i. Sickness & maesters", "Greyscale", "Greyscale", "Caught only by touch, only in cold damp country, ports and the Rhoyne. Children survive; grown men rarely."),
		B("8i. Sickness & maesters", "GreyscaleLethal", "Greyscale can kill you", "Off: it stops at your face. On: it can reach your mind and end you."),
		B("8i. Sickness & maesters", "BloodyFlux", "The bloody flux", "The sickness of armies - long sieges and long marches."),
		B("8j. Your company", "CompanyCamp", "Company camp & contracts", "Purpose, officers, camp upgrades, and work from lords and notables ('Your company' in town menus and the camp)."),
		N("8j. Your company", "MaxContracts", "Most contracts at once", 1f, 10f, string.Empty),
		B("8h. The world reacts", "WorldReacts", "Tales spread town to town", "Your deeds and shames become songs and stories that travel; people know them, singers sing them."),
		N("8h. The world reacts", "TaleSpreadPerDay", "How far a tale travels each day", 5f, 100f, string.Empty),
		N("8h. The world reacts", "TaleMaxReach", "How far a tale can travel", 100f, 2000f, string.Empty),
		B("8h. The world reacts", "NemesisArc", "Nemesis", "Your worst rival works against you - slander, poisoned ears, hired blades, challenges - until a reckoning."),
		B("8h. The world reacts", "NemesisAmbush", "Nemesis can send hired blades", string.Empty),
		N("8h. The world reacts", "NemesisEveryDaysMin", "Nemesis acts at most every (days)", 2f, 60f, string.Empty),
		B("8k. People of Westeros", "Acquaintances", "People you meet become real characters", "Hedge knights, sellswords, septons, smallfolk from your events - friends, rivals, companions."),
		N("8k. People of Westeros", "AcqChance", "Chance someone from an event stays in your life", 0f, 1f, string.Empty),
		N("8k. People of Westeros", "AcqMax", "Most acquaintances at once", 1f, 40f, string.Empty),
		N("8k. People of Westeros", "AcqJoinAt", "Friendship before they ask to ride with you", 2f, 10f, string.Empty),
		B("8k. People of Westeros", "PeopleOfTheRoad", "Meet the people of the road", "A girl with a sword holding off outlaws, a midwife at a roadside birth, a singer with a smashed harp, a poacher in a snare... dozens of kinds, men and women."),
		N("8k. People of Westeros", "CompanionLimitBonus", "Extra companions your clan can keep", 0f, 40f, string.Empty),
		B("8k. People of Westeros", "KnightsErrant", "Knights errant", "Idle minor knights ride out alone or with a few men - tourneys, lords' seats, hunts - then come home."),
		N("8k. People of Westeros", "ErrantMax", "Most knights errant on the roads", 0f, 40f, string.Empty),
		N("8k. People of Westeros", "ErrantMaxMen", "Most men riding with a knight errant", 0f, 10f, "0 = he rides alone."),
		B("8l. Life events", "LifeEvents", "Life events (Crusader Kings-style)", "Friends and rivals, stress and how you cope, wounds and fevers, dreams, feasts."),
		B("8l. Life events", "LifeFriends", "Friends & rivals", string.Empty),
		B("8l. Life events", "LifeMind", "Body & mind (stress, wounds, dreams)", string.Empty),
		B("8l. Life events", "LifeFeasts", "Feast events (Banner Kings feasts)", string.Empty),
		B("8l. Life events", "LifeTraits", "Choices change your traits", "Valor, Honor, Mercy, Generosity, Calculating - slowly."),
		B("8l. Life events", "LifeScenes", "Play social moments out in 3D (AI Influence)", "Camp, square or hall; the person talks to you. Off = written choices."),
		N("8l. Life events", "LifeEveryDays", "At most one every (days)", 1f, 30f, string.Empty),
		N("8l. Life events", "LifeChance", "Chance when the time comes", 0f, 1f, string.Empty),
		N("8l. Life events", "LifeTraitPoints", "Choice points to move a trait", 20f, 400f, "Lower = traits change faster."),
		N("8l. Life events", "LifeFriendAt", "Bond to become friends / rivals", 2f, 10f, string.Empty),
		N("8l. Life events", "DreamEveryHours", "At most one dream every (hours)", 12f, 480f, "Dreams of Starfall, the Sword of the Morning, battles, the Seven, home..."),
		N("8l. Life events", "DreamChance", "Chance of a dream when the time comes", 0f, 1f, "Checked each day."),
		B("8l. Life events", "StressReliefTalk", "A good talk eases stress", "A warm conversation (AI Influence) lightens you - more with a friend."),
		N("8l. Life events", "StressTalkRelief", "Stress eased per warm talk", 0f, 15f, "More with a friend or your knight."),
		N("8l. Life events", "StressTalkDailyMax", "Most stress eased by talk in a day", 0f, 50f, string.Empty),
		N("8l. Life events", "StressFriendDaily", "Stress eased each day a friend rides with you", 0f, 10f, string.Empty),
		B("8m. Radiant events", "RadiantEvents", "Radiant events", "Things happen to you, told by the people in them through AI Influence."),
		B("8m. Radiant events", "RadiantTown", "In towns", "A thief, a brawl, a petitioner, a wedding, a fire, the sick."),
		B("8m. Radiant events", "RadiantRoad", "On the road", "Outlaws on smallfolk, a wounded man, pilgrims, a broken cart (needs Practice Drills)."),
		B("8m. Radiant events", "RadiantSummons", "Lords send for you", "A rider summons you; the lord tells you himself what he needs."),
		N("8m. Radiant events", "RadiantSummonsGapDays", "Days between lords' summons", 3f, 60f, "One summons, then this long before the next."),
		B("8m. Radiant events", "SquireAsksFitSquires", "People ask a squire's help of a squire", "Until you're knighted: no 'service a knight might do'; outlaw hunts go to your knight, and you ride with him."),
		B("8m. Radiant events", "RadiantRenown", "Renown", "Knights come to try you; people have heard of you."),
		N("8m. Radiant events", "RadiantEveryHours", "At most one event every (hours)", 6f, 240f, string.Empty),
		N("8m. Radiant events", "RadiantChance", "Chance when the time comes", 0f, 1f, string.Empty),
		N("8m. Radiant events", "RadiantRenownDeeds", "Deeds before challengers come", 1f, 50f, "Or once you're knighted."),
		N("8m. Radiant events", "RadiantMaxReward", "Most gold for an event", 0f, 10000f, string.Empty),
		N("8m. Radiant events", "RadiantStaySeconds", "Seconds to stay for 'help a while' events", 15f, 300f, string.Empty),
		B("8a. More: Squire & Knighthood", "CeremonyCheerSound", "The hall cheers aloud when you rise", "Their own voices, staggered through the hall."),
		B("7. Pacing & general", "BodyChoiceInMenus", "Also show 'Change your body' in town menus", "Off: only the button in this section."),
		B("8f. Gifts, errands, armorer", "ArmorerWeapons", "The armorer forges weapons too", "Swords, lances, greatswords and bows from the town's own smiths."),
		N("8f. Gifts, errands, armorer", "ArmorerMaxWeaponTier", "Finest weapon tier he'll forge (1-6)", 1f, 6f, "6 is the best steel in the game. Valyrian and named blades are never sold."),
		N("8f. Gifts, errands, armorer", "ArmorerPriceFactor", "Armorer price factor", 0.5f, 5f, string.Empty),
		B("8o. The road in 3D", "RoadHotkey", "Hotkey: walk with the column", "A key name like J, K or F9. Empty = no hotkey. Needs Practice Drills."),
		B("8o. The road in 3D", "RoadTalk", "Talk on the road (AI Influence)", "In march and camp scenes, the key calls the lord you ride with (or the nearest notable) over to talk."),
		N("8o. The road in 3D", "RoadSceneEveryHours", "Ask every N hours on the road", 0f, 72f, "0 = never ask."),
		B("8b. AI Influence", "SyncToAIInfluence", "Share your story with AI Influence", string.Empty),
		B("8b. AI Influence", "RoadMemoriesToAIInfluence", "Road memories", "Characters who travelled with you remember it."),
		B("8b. AI Influence", "LoreDescriptions", "Canon characters' personalities", "Writes each canon lord and lady's AI Influence character description from ModuleData/lore_characters.txt. Never overwrites one written in the Content Editor."),
		B("8b. AI Influence", "LoreStanding", "Lords and ladies know their standing", "Tells every lord and lady their house, holdings, liege, wars and family, rebuilt daily, so they decide in character."),
		N("8b. AI Influence", "RoadMemoriesKept", "Road memories kept", 5f, 200f, string.Empty),
		N("8b. AI Influence", "RoadMemoriesPerPerson", "Road memories shown to each character", 1f, 20f, string.Empty)
	};

	public static void Register()
	{
		if (!Mods.Mcm)
		{
			Cfg.Log("MCM not loaded - settings stay in westeros_kings.json.");
			return;
		}
		try
		{
			RegisterImpl();
		}
		catch (Exception ex)
		{
			Cfg.Log("MCM page: " + ex.Message);
		}
	}

	private static P B(string g, string f, string n, string h)
	{
		P p = new P();
		p.G = g;
		p.F = f;
		p.Name = n;
		p.Hint = h;
		return p;
	}

	private static P N(string g, string f, string n, float min, float max, string h)
	{
		P p = new P();
		p.G = g;
		p.F = f;
		p.Name = n;
		p.Hint = h;
		p.Min = min;
		p.Max = max;
		return p;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void RegisterImpl()
	{
		Type t = typeof(Settings);
		ISettingsBuilder settingsBuilder = BaseSettingsBuilder.Create("WesterosKings_v2", "Westeros Kings");
		if (settingsBuilder == null)
		{
			Cfg.Log("MCM isn't ready - settings stay in westeros_kings.json.");
			return;
		}
		ISettingsBuilder settingsBuilder2 = settingsBuilder.SetFolderName("WesterosKings").SetFormat("json2");
		int order = 0;
		int added = 0;
		foreach (IGrouping<string, P> grp in from p in Spec
			group p by p.G)
		{
			List<P> items = grp.ToList();
			settingsBuilder2 = settingsBuilder2.CreateGroup(grp.Key, delegate(ISettingsPropertyGroupBuilder g)
			{
				foreach (P item in items)
				{
					FieldInfo f = t.GetField(item.F);
					if (f == null)
					{
						Cfg.Log("MCM: no setting " + item.F);
					}
					else
					{
						int num;
						order = (num = order) + 1;
						int o2 = num;
						string hint = ((!string.IsNullOrEmpty(item.Hint)) ? item.Hint : item.Name);
						string id = "wk2_" + item.F;
						if (f.FieldType == typeof(bool))
						{
							g.AddBool(id, item.Name, new ProxyRef<bool>(() => (bool)f.GetValue(Cfg.S), delegate(bool v)
							{
								Set(f, v);
							}), delegate(ISettingsPropertyBoolBuilder x)
							{
								x.SetOrder(o2).SetHintText(hint);
							});
						}
						else if (f.FieldType == typeof(int))
						{
							g.AddInteger(id, item.Name, (int)item.Min, (int)item.Max, new ProxyRef<int>(() => (int)f.GetValue(Cfg.S), delegate(int v)
							{
								Set(f, v);
							}), delegate(ISettingsPropertyIntegerBuilder x)
							{
								x.SetOrder(o2).SetHintText(hint);
							});
						}
						else if (f.FieldType == typeof(float))
						{
							g.AddFloatingInteger(id, item.Name, item.Min, item.Max, new ProxyRef<float>(() => (float)f.GetValue(Cfg.S), delegate(float v)
							{
								Set(f, v);
							}), delegate(ISettingsPropertyFloatingIntegerBuilder x)
							{
								x.SetOrder(o2).SetHintText(hint);
							});
						}
						else
						{
							if (!(f.FieldType == typeof(string)))
							{
								continue;
							}
							g.AddText(id, item.Name, new ProxyRef<string>(() => ((string)f.GetValue(Cfg.S)) ?? string.Empty, delegate(string v)
							{
								Set(f, v ?? string.Empty);
							}), delegate(ISettingsPropertyTextBuilder x)
							{
								x.SetOrder(o2).SetHintText(hint);
							});
						}
						added++;
					}
				}
				if (grp.Key == "7. Pacing & general")
				{
					int num;
					order = (num = order) + 1;
					int o = num;
					g.AddButton("wk2_body_button", "Change your body (race)", new ProxyRef<Action>(() => OpenBody, null), "Choose...", delegate(ISettingsPropertyButtonBuilder x)
					{
						x.SetOrder(o).SetHintText("Opens the body choice (only in a campaign - close the options to see it). Needs a body mod such as Anu Male Race.");
					});
					added++;
				}
			});
		}
		FluentGlobalSettings fluentGlobalSettings = settingsBuilder2.BuildAsGlobal();
		fluentGlobalSettings.Register();
		Cfg.Log("MCM page registered (" + added + " options).");
	}

	private static void OpenBody()
	{
		try
		{
			Body body = ((Campaign.Current == null) ? null : Body.I);
			if (body == null || !Cfg.S.BodyChoice)
			{
				InformationManager.DisplayMessage(new InformationMessage((body != null) ? "Turn on 'Allow changing your body' first." : "Load a campaign first."));
			}
			else
			{
				Later.Run(body.OpenRaceChoice);
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("body button: " + ex.Message);
		}
	}

	private static void Set(FieldInfo f, object v)
	{
		try
		{
			if (!object.Equals(f.GetValue(Cfg.S), v))
			{
				f.SetValue(Cfg.S, v);
				Cfg.Save();
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("MCM set " + f.Name + ": " + ex.Message);
		}
	}
}
