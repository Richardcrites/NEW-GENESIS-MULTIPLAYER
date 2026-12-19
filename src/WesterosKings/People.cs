using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using AIInfluence.Modding;
using DeedMend;
using HarmonyLib;
using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.ObjectSystem;

namespace WesterosKings;

public class People : Ported
{
	internal List<string> _acq = new List<string>();

	internal List<string> _errant = new List<string>();

	internal static readonly string[] LoreKnights = new string[6] { "Creighton Longbough", "Illifer the Penniless", "Shadrich of the Shady Glen", "Lothor Brune", "Patrek of King's Mountain", "Corliss Penny" };

	internal static readonly string[] KnightPlaces = new string[12]
	{
		"of the Rainwood", "of the Kingsroad", "Coldwater", "of the Crossroads", "of the Red Mountains", "of Sandstone", "of the Boneway", "the Lean", "the Grey", "Longstrider",
		"of the Prince's Pass", "the Unlucky"
	};

	internal static readonly string[] SmallfolkEpithets = new string[10] { "the Lame", "Long Jon", "Red", "Squint", "the Ox", "Two-Swords", "the Smith's Son", "Brown", "Ready", "Copper" };

	internal static readonly List<Arche> Arches = new List<Arche>
	{
		new Arche
		{
			Key = "knight",
			Female = false,
			Desc = "a hedge knight",
			Gear = "knight",
			Prefix = "Ser",
			Epithets = new string[6] { "of the Rainwood", "of the Kingsroad", "Coldwater", "the Lean", "the Grey", "Longstrider" },
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("OneHanded", 110, 170),
				Sk("Riding", 90, 150),
				Sk("Polearm", 70, 130)
			},
			AgeLo = 22,
			AgeHi = 48
		},
		new Arche
		{
			Key = "swordgirl",
			Female = true,
			Desc = "a tall young woman in boiled leather who knows how to use a sword",
			Gear = "infantry",
			Epithets = new string[5] { "the Tall", "Ironhand", "Redhand", "the Bold", "Longstride" },
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("OneHanded", 80, 130),
				Sk("Athletics", 70, 110),
				Sk("Riding", 40, 90)
			},
			AgeLo = 17,
			AgeHi = 28
		},
		new Arche
		{
			Key = "spearwoman",
			Female = true,
			Region = "dorne",
			Desc = "a Dornish woman with a spear and a temper",
			Gear = "infantry",
			SandIfDorne = true,
			Epithets = new string[3] { "of the Greenblood", "the Viper's Girl", "Sunspear" },
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("Polearm", 90, 140),
				Sk("Athletics", 70, 110),
				Sk("Throwing", 60, 110)
			},
			AgeLo = 18,
			AgeHi = 30
		},
		new Arche
		{
			Key = "spearwife",
			Female = true,
			Region = "north",
			Desc = "a spearwife of the Free Folk",
			Gear = "infantry",
			Epithets = new string[4] { "Longspear", "Ice-River", "of the Frostfangs", "the Unbowed" },
			Skills = new Tuple<string, int, int>[4]
			{
				Sk("Polearm", 80, 130),
				Sk("Bow", 60, 110),
				Sk("Athletics", 80, 120),
				Sk("Scouting", 60, 110)
			},
			AgeLo = 17,
			AgeHi = 32
		},
		new Arche
		{
			Key = "huntress",
			Female = true,
			Desc = "a hunter's daughter with a longbow",
			Gear = "archer",
			Epithets = new string[4] { "of the Wolfswood", "of the Kingswood", "Fleetfoot", "Sharpeye" },
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("Bow", 100, 150),
				Sk("Scouting", 80, 130),
				Sk("Athletics", 60, 100)
			},
			AgeLo = 16,
			AgeHi = 26
		},
		new Arche
		{
			Key = "midwife",
			Female = true,
			Desc = "a midwife with strong hands and no patience for fools",
			Epithets = new string[3] { "Goodwife", "Old", "Mother" },
			Skills = new Tuple<string, int, int>[2]
			{
				Sk("Medicine", 110, 170),
				Sk("Steward", 50, 90)
			},
			AgeLo = 30,
			AgeHi = 55
		},
		new Arche
		{
			Key = "herbwoman",
			Female = true,
			Desc = "a herbwoman who knows every root and remedy",
			Epithets = new string[3] { "Herbwife", "of the Hedges", "Greenhand" },
			Skills = new Tuple<string, int, int>[2]
			{
				Sk("Medicine", 100, 160),
				Sk("Scouting", 50, 100)
			},
			AgeLo = 25,
			AgeHi = 60
		},
		new Arche
		{
			Key = "septa",
			Female = true,
			Desc = "a septa of the Faith",
			Prefix = "Septa",
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("Medicine", 90, 150),
				Sk("Charm", 60, 120),
				Sk("Steward", 40, 90)
			},
			AgeLo = 28,
			AgeHi = 55
		},
		new Arche
		{
			Key = "septon",
			Female = false,
			Desc = "a septon of the Faith",
			Prefix = "Septon",
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("Medicine", 80, 140),
				Sk("Charm", 60, 120),
				Sk("Steward", 40, 90)
			},
			AgeLo = 30,
			AgeHi = 60
		},
		new Arche
		{
			Key = "singer",
			Desc = "a wandering singer",
			Epithets = new string[5] { "Sweetvoice", "Silvertongue", "the Bard", "of the Sixskins", "Goldenstrings" },
			Skills = new Tuple<string, int, int>[2]
			{
				Sk("Charm", 100, 160),
				Sk("Roguery", 50, 100)
			},
			AgeLo = 18,
			AgeHi = 40
		},
		new Arche
		{
			Key = "mummer",
			Desc = "a travelling mummer",
			Epithets = new string[3] { "the Mummer", "Two-Faces", "Merrymaker" },
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("Charm", 80, 140),
				Sk("Roguery", 70, 120),
				Sk("Athletics", 60, 110)
			},
			AgeLo = 18,
			AgeHi = 40
		},
		new Arche
		{
			Key = "widow",
			Female = true,
			Desc = "a carter's widow driving her dead husband's wagon",
			Epithets = new string[3] { "Wainwright", "the Widow", "Cartwheel" },
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("Trade", 100, 160),
				Sk("Steward", 70, 120),
				Sk("Riding", 50, 90)
			},
			AgeLo = 25,
			AgeHi = 45
		},
		new Arche
		{
			Key = "cook",
			Female = true,
			Desc = "a camp follower who can feed fifty men from nothing",
			Epithets = new string[3] { "Mother", "Ladle", "Bread" },
			Skills = new Tuple<string, int, int>[2]
			{
				Sk("Steward", 100, 160),
				Sk("Medicine", 50, 100)
			},
			AgeLo = 25,
			AgeHi = 50
		},
		new Arche
		{
			Key = "horsegirl",
			Female = true,
			Desc = "a horse-breaker's daughter",
			Gear = "mounted",
			Epithets = new string[3] { "Horsebreaker", "Wildmane", "Saddlesore" },
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("Riding", 120, 170),
				Sk("Scouting", 70, 120),
				Sk("Polearm", 50, 100)
			},
			AgeLo = 17,
			AgeHi = 30
		},
		new Arche
		{
			Key = "survivor",
			Female = true,
			Desc = "a smallfolk girl whose village was burned, with a bow she can use",
			Gear = "archer",
			Epithets = new string[3] { "of the Ashes", "Cinder", "the Burned" },
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("Bow", 80, 130),
				Sk("Athletics", 60, 100),
				Sk("Scouting", 50, 100)
			},
			AgeLo = 15,
			AgeHi = 22
		},
		new Arche
		{
			Key = "sandrider",
			Region = "dorne",
			Desc = "a Dornish sand-steed rider",
			Gear = "mounted",
			SandIfDorne = true,
			Epithets = new string[2] { "of the Red Dunes", "Sandstorm" },
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("Riding", 120, 170),
				Sk("Bow", 80, 130),
				Sk("Scouting", 80, 130)
			},
			AgeLo = 18,
			AgeHi = 35
		},
		new Arche
		{
			Key = "sellsword",
			Female = false,
			Desc = "a sellsword with a notched blade",
			Gear = "infantry",
			Epithets = new string[4] { "Two-Swords", "the Notched", "Copper", "Blacktongue" },
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("OneHanded", 90, 140),
				Sk("TwoHanded", 60, 120),
				Sk("Roguery", 40, 100)
			},
			AgeLo = 22,
			AgeHi = 45
		},
		new Arche
		{
			Key = "deserter",
			Female = false,
			Desc = "a deserter from some lord's host",
			Gear = "infantry",
			Epithets = new string[3] { "Brokenhelm", "the Runner", "Halfcloak" },
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("Polearm", 70, 120),
				Sk("OneHanded", 60, 110),
				Sk("Athletics", 70, 110)
			},
			AgeLo = 20,
			AgeHi = 40
		},
		new Arche
		{
			Key = "brokenman",
			Female = false,
			Desc = "one of the broken men left by the wars",
			Gear = "infantry",
			Epithets = new string[3] { "of Nowhere", "the Broken", "Rust" },
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("Polearm", 80, 130),
				Sk("Athletics", 70, 110),
				Sk("Roguery", 50, 100)
			},
			AgeLo = 28,
			AgeHi = 50
		},
		new Arche
		{
			Key = "poacher",
			Desc = "a poacher with a longbow",
			Gear = "archer",
			Epithets = new string[4] { "Longbow", "of the Kingswood", "Snare", "Greenleaf" },
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("Bow", 110, 160),
				Sk("Scouting", 80, 130),
				Sk("Roguery", 50, 100)
			},
			AgeLo = 18,
			AgeHi = 45
		},
		new Arche
		{
			Key = "outlaw",
			Female = false,
			Desc = "an outlaw who says he's done with it",
			Gear = "infantry",
			Epithets = new string[4] { "Redbeard", "Crow", "the Penitent", "Grey Jack" },
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("Roguery", 90, 140),
				Sk("OneHanded", 70, 120),
				Sk("Scouting", 60, 110)
			},
			AgeLo = 22,
			AgeHi = 45
		},
		new Arche
		{
			Key = "novice",
			Female = false,
			Desc = "a novice who left the Citadel before he forged his chain",
			Epithets = new string[3] { "the Novice", "Inkfingers", "Halfchain" },
			Skills = new Tuple<string, int, int>[4]
			{
				Sk("Medicine", 80, 130),
				Sk("Engineering", 70, 120),
				Sk("Steward", 60, 110),
				Sk("Scholarship", 90, 150)
			},
			AgeLo = 18,
			AgeHi = 30
		},
		new Arche
		{
			Key = "apprentice",
			Female = false,
			Desc = "a smith's runaway apprentice",
			Gear = "infantry",
			Epithets = new string[3] { "Smith", "Anvil", "Bellows" },
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("Crafting", 80, 140),
				Sk("TwoHanded", 60, 110),
				Sk("Athletics", 70, 110)
			},
			AgeLo = 16,
			AgeHi = 24
		},
		new Arche
		{
			Key = "sailor",
			Region = "coast",
			Desc = "a sailor washed ashore",
			Gear = "infantry",
			Epithets = new string[3] { "Saltwater", "Wavebreaker", "Gull" },
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("Athletics", 80, 120),
				Sk("Polearm", 60, 110),
				Sk("Scouting", 50, 100)
			},
			AgeLo = 20,
			AgeHi = 45
		},
		new Arche
		{
			Key = "wildling",
			Female = false,
			Region = "north",
			Desc = "a Free Folk raider south of the Wall",
			Gear = "infantry",
			Epithets = new string[3] { "Bonebreaker", "Hornfoot", "Snowbeard" },
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("TwoHanded", 80, 130),
				Sk("Athletics", 80, 130),
				Sk("Scouting", 60, 110)
			},
			AgeLo = 20,
			AgeHi = 45
		},
		new Arche
		{
			Key = "ironborn",
			Female = false,
			Region = "coast",
			Desc = "an ironborn exile",
			Gear = "infantry",
			Epithets = new string[3] { "Saltbeard", "Drowned", "Sharkstooth" },
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("OneHanded", 90, 140),
				Sk("Athletics", 80, 120),
				Sk("Roguery", 50, 100)
			},
			AgeLo = 22,
			AgeHi = 45
		},
		new Arche
		{
			Key = "falconer",
			Desc = "a lord's falconer gone wandering, a hawk on the fist",
			Gear = "archer",
			Epithets = new string[3] { "Hawkhand", "Jesses", "Featherfoot" },
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("Scouting", 100, 150),
				Sk("Bow", 70, 120),
				Sk("Riding", 60, 110)
			},
			AgeLo = 20,
			AgeHi = 50
		},
		new Arche
		{
			Key = "smuggler",
			Region = "coast",
			Desc = "a smuggler with a fast boat and a slow conscience",
			Gear = "infantry",
			Epithets = new string[4] { "Quickoar", "Blackbarrel", "the Eel", "Saltpurse" },
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("Roguery", 100, 150),
				Sk("Trade", 80, 130),
				Sk("OneHanded", 60, 110)
			},
			AgeLo = 22,
			AgeHi = 50
		},
		new Arche
		{
			Key = "fishwife",
			Female = true,
			Region = "coast",
			Desc = "a fishwife with a gutting knife and a sharper tongue",
			Epithets = new string[3] { "Netmender", "Saltcheek", "the Gull" },
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("Trade", 80, 130),
				Sk("Athletics", 60, 100),
				Sk("Throwing", 50, 100)
			},
			AgeLo = 25,
			AgeHi = 55
		},
		new Arche
		{
			Key = "orphansquire",
			Female = false,
			Desc = "a squire whose knight has died on the road",
			Gear = "infantry",
			Epithets = new string[3] { "the Squire", "Shieldboy", "Lance" },
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("OneHanded", 60, 100),
				Sk("Riding", 60, 100),
				Sk("Polearm", 40, 90)
			},
			AgeLo = 15,
			AgeHi = 19
		},
		new Arche
		{
			Key = "pitfighter",
			Desc = "a pit fighter from the fighting pits of the Free Cities",
			Gear = "infantry",
			Epithets = new string[4] { "Ironfist", "the Bull", "Scar", "Pitborn" },
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("TwoHanded", 90, 140),
				Sk("OneHanded", 90, 140),
				Sk("Athletics", 90, 130)
			},
			AgeLo = 20,
			AgeHi = 38
		},
		new Arche
		{
			Key = "tinker",
			Desc = "a tinker who mends pots and gossips for his bread",
			Epithets = new string[3] { "Potmender", "Rattle", "Old" },
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("Crafting", 90, 140),
				Sk("Trade", 70, 120),
				Sk("Charm", 60, 110)
			},
			AgeLo = 30,
			AgeHi = 60
		},
		new Arche
		{
			Key = "ferryman",
			Female = false,
			Desc = "a ferryman who knows every ford and every river rumour",
			Epithets = new string[3] { "Poleman", "Rivers", "Ferry" },
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("Athletics", 80, 120),
				Sk("Scouting", 70, 120),
				Sk("Polearm", 60, 100)
			},
			AgeLo = 25,
			AgeHi = 60
		},
		new Arche
		{
			Key = "bastard",
			Desc = "a lord's bastard with a good sword and no name to go with it",
			Gear = "infantry",
			Bastard = true,
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("OneHanded", 90, 140),
				Sk("Riding", 80, 130),
				Sk("Leadership", 40, 90)
			},
			AgeLo = 17,
			AgeHi = 30
		},
		new Arche
		{
			Key = "runaway",
			Female = true,
			Desc = "a lord's daughter in a serving girl's dress, running from a marriage",
			Epithets = new string[3] { "Brightcloak", "the Runaway", "Swift" },
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("Charm", 90, 140),
				Sk("Riding", 70, 120),
				Sk("Steward", 60, 110)
			},
			AgeLo = 16,
			AgeHi = 22
		},
		new Arche
		{
			Key = "stablehand",
			Desc = "a stablehand who has a way with horses no one else will ride",
			Gear = "mounted",
			Epithets = new string[3] { "Strawhair", "Hoof", "Bridle" },
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("Riding", 110, 160),
				Sk("Medicine", 40, 90),
				Sk("Athletics", 50, 90)
			},
			AgeLo = 15,
			AgeHi = 28
		},
		new Arche
		{
			Key = "guide",
			Region = "dorne",
			Desc = "a Dornish guide who knows every well between the mountains and the sea",
			Gear = "mounted",
			SandIfDorne = true,
			Epithets = new string[3] { "Wellfinder", "of the Brimstone", "Dustwalker" },
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("Scouting", 120, 170),
				Sk("Riding", 90, 140),
				Sk("Bow", 60, 110)
			},
			AgeLo = 22,
			AgeHi = 55
		},
		new Arche
		{
			Key = "marcher",
			Desc = "a Marcher bowman who has fought on the Dornish borders all his life",
			Gear = "archer",
			Epithets = new string[3] { "of the Marches", "Yew", "Greyfletch" },
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("Bow", 110, 160),
				Sk("Scouting", 70, 120),
				Sk("Athletics", 60, 110)
			},
			AgeLo = 22,
			AgeHi = 50
		},
		new Arche
		{
			Key = "lad",
			Female = false,
			Desc = "a boy who wants to be a squire",
			Epithets = new string[4] { "the Smith's Son", "Freckles", "Ready", "Little" },
			Skills = new Tuple<string, int, int>[3]
			{
				Sk("Athletics", 40, 80),
				Sk("OneHanded", 20, 60),
				Sk("Riding", 20, 60)
			},
			AgeLo = 14,
			AgeHi = 17
		}
	};

	internal static readonly List<Meet> Meets = new List<Meet>
	{
		new Meet
		{
			Arche = "swordgirl",
			Hook = "Ahead, a girl in boiled leather stands over a fallen man, sword up, three outlaws circling her.",
			Mech = "fight",
			Culprits = 3,
			Crowd = 1,
			Story = "You were guarding a pilgrim on the road when outlaws came; you've cut one already and mean to die on your feet if it comes to it.",
			How = "they found her holding off outlaws on the road and fought at her side",
			Bond = 4
		},
		new Meet
		{
			Arche = "spearwoman",
			Hook = "At a ford, a Dornish girl with a spear holds off men who want her horse.",
			Mech = "fight",
			Culprits = 3,
			Crowd = 0,
			Story = "Thieves want your horse and you'd sooner put a spear through them than walk to Sunspear.",
			How = "they helped her hold a ford against horse thieves",
			Bond = 4
		},
		new Meet
		{
			Arche = "spearwife",
			Hook = "Outlaws are dragging a bound wildling woman behind their horses.",
			Mech = "fight",
			Culprits = 4,
			Crowd = 0,
			Story = "You were taken by outlaws who mean to sell you or worse; you're bound, furious, and owe southrons nothing.",
			How = "they cut her free from outlaws who'd taken her",
			Bond = 4
		},
		new Meet
		{
			Arche = "huntress",
			Hook = "An arrow thunks into the road before your horse. A voice from the trees: \"That's far enough.\"",
			Mech = "talk",
			Story = "Outlaws burned your father's lodge; you've been living in the trees and you don't trust anyone with a sword, knights least of all.",
			How = "she put an arrow in the road before them and they talked her down out of the trees"
		},
		new Meet
		{
			Arche = "midwife",
			Hook = "A woman is in labour in a cart at the roadside, and a midwife is shouting for clean water and steady hands.",
			Mech = "stay",
			Crowd = 3,
			Story = "A carter's wife is giving birth on the road and you need help - water, a fire, someone to hold her hand. You'll take a knight if that's all there is.",
			How = "they helped her bring a child into the world by the roadside",
			Bond = 4
		},
		new Meet
		{
			Arche = "herbwoman",
			Hook = "An old herbwoman's cart has lost a wheel; her remedies are scattered in the mud.",
			Mech = "stay",
			Crowd = 0,
			Story = "Your cart's broken and a month's gathering is in the mud. You're too proud to beg but not too proud to accept.",
			How = "they mended her cart and gathered her remedies out of the mud"
		},
		new Meet
		{
			Arche = "septa",
			Hook = "A septa and two novices walk alone on a road known for outlaws.",
			Mech = "stay",
			Crowd = 2,
			CrowdKind = "folk",
			Story = "You're bound for a sept with two novices in your care, and the road frightens you more than you'll admit. Ask the knight for escort, in your way.",
			How = "they escorted her and her novices along a dangerous road"
		},
		new Meet
		{
			Arche = "singer",
			Hook = "A singer sits weeping in the road; outlaws smashed his harp and took his purse.",
			Mech = "give",
			Crowd = 0,
			Story = "Outlaws smashed your harp and took your purse. You're a singer with no song, and you're making the most of the drama.",
			How = "they found him weeping over a smashed harp and set him back on his feet"
		},
		new Meet
		{
			Arche = "mummer",
			Hook = "A mummer's troupe is stranded - a broken wagon and a sick player.",
			Mech = "stay",
			Crowd = 4,
			CrowdKind = "folk",
			Story = "Your troupe is stranded with a broken wagon and your best player is sick. You'll joke about it, because that's what you do.",
			How = "they helped her stranded mummer's troupe on the road"
		},
		new Meet
		{
			Arche = "widow",
			Hook = "A widow drives her dead husband's wagon alone toward town - and outlaws are trailing her.",
			Mech = "fight",
			Culprits = 3,
			Crowd = 0,
			Story = "Your husband died of a fever and you're taking his goods to market yourself. Outlaws have been trailing you since dawn.",
			How = "they drove off the outlaws trailing her wagon",
			Bond = 4
		},
		new Meet
		{
			Arche = "cook",
			Hook = "A camp follower sits by the road with a pot and a pack - her lord's host marched on without her.",
			Mech = "talk",
			Story = "Your lord's host marched on and left you behind; you've cooked for soldiers for ten years and you're not about to starve now.",
			How = "they found her left behind by a lord's host, cooking by the road"
		},
		new Meet
		{
			Arche = "horsegirl",
			Hook = "A girl is trying to break a wild horse in a roadside paddock - and losing.",
			Mech = "stay",
			Crowd = 1,
			Story = "You're breaking a horse that doesn't want breaking, and you're losing. You'd never ask for help, but you might accept it.",
			How = "they helped her break a wild horse in a roadside paddock"
		},
		new Meet
		{
			Arche = "survivor",
			Hook = "Smoke over a burned village. A girl with a bow shoots at anything that comes near.",
			Mech = "talk",
			Story = "Outlaws burned your village. You've got a bow and nine arrows and nobody left. Anyone who comes near could be them.",
			How = "they found her alone with a bow in her burned village and talked her down",
			Bond = 3
		},
		new Meet
		{
			Arche = "sandrider",
			Hook = "A rider in the dunes - her horse foundered, her waterskins empty.",
			Mech = "give",
			Crowd = 0,
			Story = "Your horse has foundered and you're out of water in the dunes. You'd rather die than beg, but you'd drink if offered.",
			How = "they found her with a foundered horse in the dunes and gave her water"
		},
		new Meet
		{
			Arche = "sellsword",
			Hook = "A sellsword with a notched blade falls in beside your column. \"Need a sword? I'm cheap.\"",
			Mech = "talk",
			Story = "You're a sellsword between employers and broke. You've heard this knight might be worth following.",
			How = "he fell in beside them on the road offering his sword"
		},
		new Meet
		{
			Arche = "deserter",
			Hook = "A man in a torn tabard hides in a ditch. Riders on the road are hunting deserters.",
			Mech = "talk",
			Story = "You ran from a lord's host after the slaughter at the last battle. If they catch you, they'll hang you. You beg the knight not to give you up.",
			How = "they found him hiding in a ditch from the men hunting deserters, and didn't give him up"
		},
		new Meet
		{
			Arche = "brokenman",
			Hook = "A broken man begs bread at the roadside, a rusted spear across his knees.",
			Mech = "give",
			Crowd = 0,
			Story = "You were a farmer, then a soldier, now you're nothing - one of the broken men. You're hungry and ashamed.",
			How = "they gave him bread when he begged at the roadside"
		},
		new Meet
		{
			Arche = "poacher",
			Hook = "A poacher hangs by one foot from a lord's snare, a longbow on his back.",
			Mech = "talk",
			Story = "You're caught in a lord's snare with a deer you shot on his land. If the knight hands you over, you'll lose a hand. You talk fast.",
			How = "they found him hanging in a lord's snare and cut him down"
		},
		new Meet
		{
			Arche = "outlaw",
			Hook = "An outlaw steps from the trees with his hands up. \"I'm done with it. Let me walk with you.\"",
			Mech = "talk",
			Story = "You've ridden with outlaws for years and you're sick of it. You want to walk with someone honest. You know they'll hang you if they choose.",
			How = "he walked out of the trees with his hands up and asked to walk with them"
		},
		new Meet
		{
			Arche = "novice",
			Hook = "A young man in a grey robe sits on a sack of books. His few chain links were stolen.",
			Mech = "give",
			Crowd = 0,
			Story = "You left the Citadel before you forged your chain; thieves took the three links you had. You talk too much about books.",
			How = "they found him robbed on the road with only his sack of books"
		},
		new Meet
		{
			Arche = "apprentice",
			Hook = "A smith's apprentice runs past you - his master's men behind him with cudgels.",
			Mech = "chase",
			Culprits = 3,
			CulpritKind = "folk",
			Story = "You ran from a master who beat you half to death. His men are behind you. You beg the knight for help.",
			How = "they stopped his master's men beating him on the road"
		},
		new Meet
		{
			Arche = "sailor",
			Hook = "A sailor lies half-drowned on the shingle below the road.",
			Mech = "give",
			Crowd = 0,
			Story = "Your ship went down in a storm and you washed up here. You're half-drowned and nobody's come.",
			How = "they pulled him half-drowned off the shingle"
		},
		new Meet
		{
			Arche = "wildling",
			Hook = "A wildling caught stealing a sheep - the farmer's sons are beating him bloody.",
			Mech = "chase",
			Culprits = 3,
			CulpritKind = "folk",
			Story = "You're a long way south of the Wall and you were hungry. The farmer's sons are beating you. You'd fight back but there are three of them.",
			How = "they pulled the farmer's sons off him when he was caught stealing a sheep"
		},
		new Meet
		{
			Arche = "ironborn",
			Hook = "An ironborn exile sits drinking alone at a waystation, every man in it giving him room.",
			Mech = "talk",
			Story = "You're an ironborn exile, paying the iron price for nothing these days. Everyone avoids you; this knight doesn't seem to.",
			How = "they shared a waystation bench with him when no one else would"
		},
		new Meet
		{
			Arche = "lad",
			Hook = "A boy with a wooden sword runs alongside your horse, begging to carry your shield.",
			Mech = "talk",
			Story = "You want to be a squire more than anything. This knight is the first one who hasn't kicked you away. You won't stop asking.",
			How = "he ran alongside their horse begging to carry their shield"
		},
		new Meet
		{
			Arche = "knight",
			Hook = "A hedge knight walks his lame horse along the road, armour and all, sweating in the heat.",
			Mech = "give",
			Crowd = 0,
			Story = "Your horse went lame and you're walking it to the next town, armour and all. You won't ask for help, but you're near done in.",
			How = "they helped him when his horse went lame on the road"
		},
		new Meet
		{
			Arche = "falconer",
			Hook = "A hawk drops onto the road in front of you with a rabbit - and a man comes running after it, shouting.",
			Mech = "talk",
			Story = "Your lord turned you out when his favourite hawk died, and you took the best of his birds with you, which may make you a thief. This one just killed on the road in front of armed riders.",
			How = "his hawk made a kill on the road in front of them",
			Bond = 2
		},
		new Meet
		{
			Arche = "smuggler",
			Hook = "A boat is drawn up in a cove below the road, men unloading casks by lantern light.",
			Mech = "talk",
			Story = "You're landing casks of Arbor gold no customs man has seen, and riders have just looked down on your cove. You talk your way out of it, or you pay.",
			How = "they came upon her landing smuggled wine in a cove",
			Bond = 2
		},
		new Meet
		{
			Arche = "fishwife",
			Hook = "A fishwife is standing in the road beating a bailiff with a dead fish.",
			Mech = "talk",
			Story = "A lord's bailiff tried to take your catch for a tax you've never heard of, so you're beating him with it. You expect the knight to take his side.",
			How = "they found her beating a bailiff with a fish on the road"
		},
		new Meet
		{
			Arche = "orphansquire",
			Hook = "A boy in a squire's tabard sits by a fresh grave, a knight's shield and sword laid on it.",
			Mech = "give",
			Crowd = 0,
			Story = "Your knight died of a flux three days ago and you've buried him with your own hands. You have his horse, his sword, and nowhere at all to go. You're trying not to cry in front of strangers.",
			How = "they found him by his dead knight's grave on the road",
			Bond = 4
		},
		new Meet
		{
			Arche = "pitfighter",
			Tavern = true,
			Hook = "A huge man with a scarred face is offering to fight anyone in the tavern for a silver - and no one will.",
			Mech = "talk",
			Story = "You fought in the pits of Meereen and Volantis and came west to find there are no pits here. You want a fight, or work, or a drink. You size the knight up.",
			How = "he offered to fight them for a silver in a tavern"
		},
		new Meet
		{
			Arche = "tinker",
			Hook = "A tinker's donkey has sat down in the middle of the road and won't move for anything.",
			Mech = "stay",
			Crowd = 0,
			Story = "Your donkey has sat down in the road and you've been begging it for an hour. You'll tell anyone who stops all the gossip of the last six towns while you wait.",
			How = "they helped him shift his stubborn donkey off the road",
			Bond = 2
		},
		new Meet
		{
			Arche = "ferryman",
			Hook = "At a river crossing the ferryman refuses to take anyone over - he says there are men waiting on the far bank.",
			Mech = "talk",
			Story = "You've seen armed men hiding in the reeds on the far side and you won't ferry anyone into that. You tell the knight what you saw, and what you think they're after.",
			How = "he warned them of men waiting on the far bank of his ferry",
			Bond = 2
		},
		new Meet
		{
			Arche = "bastard",
			Hook = "A young rider with a good sword and a plain cloak is being refused at a castle gate. The guards are laughing.",
			Mech = "talk",
			Story = "You're a lord's bastard and his trueborn sons have made it plain you're not wanted at home. You went to another lord for service and the guards laughed at your name. You're proud and angry and you notice another young sword watching.",
			How = "they saw him turned away from a castle gate for his name",
			Bond = 4
		},
		new Meet
		{
			Arche = "runaway",
			Hook = "A serving girl on a fine palfrey is riding hard - and looking back over her shoulder.",
			Mech = "talk",
			Story = "You're a lord's daughter, running from a marriage to a man three times your age, dressed as a serving girl - badly. Your father's men are a day behind. You need someone to believe your story, or a different one.",
			How = "she rode up to them fleeing a marriage, dressed as a serving girl",
			Bond = 3
		},
		new Meet
		{
			Arche = "stablehand",
			Tavern = true,
			Hook = "In the inn yard a stablehand is calming a horse that has kicked two grooms senseless.",
			Mech = "talk",
			Story = "You're the only one in this inn the beast will let near it, and the owner beats you anyway. You'd go anywhere with someone who treats horses better than men treat you.",
			How = "they watched him calm a killer horse in an inn yard"
		},
		new Meet
		{
			Arche = "guide",
			Hook = "A Dornish guide sits on a rock by a dry well, waiting as though he expected you.",
			Mech = "talk",
			Story = "You've guided travellers across the deep sand for twenty years and you can tell from their water skins who'll live. You offer to guide them - for a price, and a warning about the road ahead.",
			How = "he offered to guide them through the sands",
			Bond = 2
		},
		new Meet
		{
			Arche = "marcher",
			Hook = "An arrow takes a hare running beside your horse - from a bowman on a ridge a long way off.",
			Mech = "talk",
			Story = "You've watched the Dornish border for raiders all your life and you shoot first and ask questions after. That was a show. You come down to see who's riding through your marches.",
			How = "he shot a hare running beside their horse from a long way off"
		},
		new Meet
		{
			Arche = "orphansquire",
			Tavern = true,
			Hook = "A boy in a squire's tabard is trying to sell a knight's armour to a laughing innkeeper.",
			Mech = "talk",
			Story = "Your knight is dead and you've nothing to eat, so you're selling his armour, which feels like selling him. The innkeeper is offering a pittance. You see another squire - or a knight - and swallow your pride.",
			How = "they found him trying to sell his dead knight's armour in a tavern",
			Bond = 3
		},
		new Meet
		{
			Arche = "bastard",
			Tavern = true,
			Hook = "In the tavern a young man is being mocked for his bastard's name - and his hand is on his sword.",
			Mech = "talk",
			Story = "Three drunk lordlings are mocking your bastard's name and you're about to do something you'll hang for. Then someone else walks in.",
			How = "they stepped in when lordlings mocked his name in a tavern",
			Bond = 3
		},
		new Meet
		{
			Arche = "singer",
			Tavern = true,
			Hook = "In the tavern a singer is murdering a song - and somebody's about to throw a tankard at him.",
			Mech = "talk",
			Story = "You're singing in a tavern for your supper and the crowd hates it. The knight's table looks friendlier.",
			How = "they saved him from a tankard in a tavern"
		},
		new Meet
		{
			Arche = "swordgirl",
			Tavern = true,
			Hook = "A young woman with a sword is asking every knight in the tavern to take her into service. They're laughing at her.",
			Mech = "talk",
			Story = "You want service with a knight or lord, and every one of them has laughed at you. You try one more.",
			How = "she asked them for service in a tavern when every other knight laughed at her"
		},
		new Meet
		{
			Arche = "sellsword",
			Tavern = true,
			Hook = "A sellsword in the corner of the tavern watches you over his cup.",
			Mech = "talk",
			Story = "You're a sellsword looking for work, and you've been watching this knight. You go over and make your pitch.",
			How = "he made his pitch to them in a tavern"
		},
		new Meet
		{
			Arche = "septa",
			Tavern = true,
			Hook = "A septa sits alone in the tavern, which is not a place a septa sits.",
			Mech = "talk",
			Story = "You're a septa looking for an escort to the next town and you've had to come into a tavern to find one. You're mortified.",
			How = "she found them in a tavern looking for an escort"
		},
		new Meet
		{
			Arche = "novice",
			Tavern = true,
			Hook = "A young man in a grey robe is arguing history with three drunks in the tavern - and winning, which is a problem.",
			Mech = "talk",
			Story = "You've just won an argument with three drunks and they're about to make you regret it. You look for a friendlier table.",
			How = "they rescued him from three drunks he'd out-argued in a tavern"
		},
		new Meet
		{
			Arche = "mummer",
			Tavern = true,
			Hook = "A mummer is doing impressions of the great lords in the tavern - including one sitting very close.",
			Mech = "talk",
			Story = "You've done your impression of a lord who turned out to be in the room. You need a friend fast.",
			How = "they got her out of trouble after she mocked a lord in a tavern"
		}
	};

	internal static bool _limitPatched;

	public override string Name => "people";

	public static People I => WkBehavior.Get<People>();

	public override void Daily()
	{
		ErrantDaily();
	}

	public override void Hourly()
	{
		ErrantHourly();
	}

	public override void Session(CampaignGameStarter st)
	{
		PatchCompanionLimit();
		Aii.OnReady.Add(RegisterAcqActions);
	}

	public override string Notes(Hero h)
	{
		return AcqNotes(h.StringId);
	}

	public override object SaveState()
	{
		PeopleState peopleState = new PeopleState();
		peopleState._acq = _acq;
		peopleState._errant = _errant;
		return peopleState;
	}

	public override void LoadState(string json)
	{
		if (!string.IsNullOrEmpty(json))
		{
			PeopleState peopleState = WkSystem.FromJson<PeopleState>(json);
			_acq = peopleState._acq ?? new List<string>();
			_errant = peopleState._errant ?? new List<string>();
		}
	}

	internal IEnumerable<Tuple<Hero, string, string>> Acquaintances()
	{
		foreach (string e in _acq)
		{
			string[] p = e.Split(new char[1] { '|' }, 3);
			if (p.Length >= 3)
			{
				Hero h = Radiant.RH(p[0]);
				if (h != null && h.IsAlive)
				{
					yield return Tuple.Create(h, p[1], p[2]);
				}
			}
		}
	}

	internal bool IsAcq(Hero h)
	{
		return h != null && _acq.Any((string e) => e.StartsWith(h.StringId + "|"));
	}

	internal string AcqHow(Hero h)
	{
		string[] array = ((h == null) ? null : _acq.FirstOrDefault((string x) => x.StartsWith(h.StringId + "|")))?.Split(new char[1] { '|' }, 3);
		return (array == null || array.Length != 3) ? null : array[2];
	}

	internal Hero MakeAcquaintance(string type, Settlement near, string how, int bond, bool force = false)
	{
		if (!Cfg.S.Acquaintances)
		{
			return null;
		}
		if (Acquaintances().Count() >= Cfg.S.AcqMax)
		{
			return null;
		}
		if (!force && MBRandom.RandomFloat > Cfg.S.AcqChance)
		{
			return null;
		}
		try
		{
			Settlement settlement = near ?? Settlement.CurrentSettlement ?? NearestTown(MobileParty.MainParty.GetPosition2D);
			if (settlement != null && !settlement.IsTown)
			{
				settlement = NearestTown(settlement.GetPosition2D) ?? settlement;
			}
			if (settlement == null)
			{
				return null;
			}
			CultureObject c2 = settlement.Culture ?? Hero.MainHero.Culture;
			bool female = type == "septa";
			CharacterObject characterObject = Templates(c2, female).Concat(Templates(Hero.MainHero.Culture, female)).FirstOrDefault() ?? CharacterObject.All.Where((CharacterObject c) => c.IsTemplate && c.Occupation == Occupation.Wanderer && c.IsFemale == female).GetRandomElementInefficiently();
			if (characterObject == null)
			{
				Cfg.Log("Acquaintance: no wanderer template.");
				return null;
			}
			int num;
			switch (type)
			{
			case "lad":
				num = MBRandom.RandomInt(15, 18);
				break;
			case "septon":
			case "septa":
				num = MBRandom.RandomInt(30, 60);
				break;
			default:
				num = MBRandom.RandomInt(22, 45);
				break;
			}
			int age = num;
			Hero hero = HeroCreator.CreateSpecialHero(characterObject, settlement, null, null, age);
			hero.HeroDeveloper.InitializeHeroDeveloper(false);
			string text = ((!(hero.FirstName != null)) ? hero.Name.ToString() : hero.FirstName.ToString());
			string text2;
			switch (type)
			{
			case "knight":
			{
				string text3 = (from n in LoreKnights
					where !Hero.AllAliveHeroes.Any((Hero x) => x.Name != null && x.Name.ToString().Contains(n)) && !Hero.DeadOrDisabledHeroes.Any((Hero x) => x.Name != null && x.Name.ToString().Contains(n))
					select n into _
					orderby MBRandom.RandomFloat
					select _).FirstOrDefault();
				if (text3 != null && MBRandom.RandomFloat < 0.6f)
				{
					text = text3.Split(' ')[0];
					text2 = "Ser " + text3;
				}
				else
				{
					text2 = "Ser " + text + " " + KnightPlaces[MBRandom.RandomInt(KnightPlaces.Length)];
				}
				break;
			}
			case "septon":
				text2 = "Septon " + text;
				break;
			case "septa":
				text2 = "Septa " + text;
				break;
			default:
				text2 = text + " " + SmallfolkEpithets[MBRandom.RandomInt(SmallfolkEpithets.Length)];
				break;
			}
			hero.SetName(new TextObject("{=!}" + text2), new TextObject("{=!}" + text));
			Skills(hero, type);
			if (type == "knight")
			{
				KnightGear(hero, c2);
			}
			hero.ChangeState(Hero.CharacterStates.Active);
			try
			{
				EnterSettlementAction.ApplyForCharacterOnly(hero, settlement);
			}
			catch
			{
			}
			_acq.Add(hero.StringId + "|" + type + "|" + (how ?? string.Empty).Replace("|", "/"));
			Life.I.Bond(hero, bond);
			if (bond > 0)
			{
				Life.Rel(hero, bond * 3);
			}
			else if (bond < 0)
			{
				Life.Rel(hero, bond * 3);
			}
			World.Remember(string.Concat(Hero.MainHero.Name, " and ", text2, " met when ", how, "."), new Hero[1] { hero });
			Cfg.Log(string.Concat("Acquaintance: ", text2, " (", type, ", ", hero.StringId, ") at ", settlement.Name, " - ", how));
			if (!force)
			{
				Cfg.Say("You'll remember " + text2 + ".");
			}
			return hero;
		}
		catch (Exception ex)
		{
			Cfg.Log("acquaintance: " + ex);
			return null;
		}
	}

	internal static Settlement NearestTown(Vec2 p)
	{
		return (from x in Settlement.All
			where x.IsTown
			orderby x.GetPosition2D.DistanceSquared(p)
			select x).FirstOrDefault();
	}

	internal static IEnumerable<CharacterObject> Templates(CultureObject c, bool female)
	{
		if (c == null)
		{
			return Enumerable.Empty<CharacterObject>();
		}
		return (from t in CharacterObject.All
			where t != null && t.IsTemplate && t.Occupation == Occupation.Wanderer && t.Culture == c && t.IsFemale == female
			select t into _
			orderby MBRandom.RandomFloat
			select _).ToList();
	}

	internal static void Skills(Hero h, string type)
	{
		Action<SkillObject, int, int> action = delegate(SkillObject sk, int lo, int hi)
		{
			try
			{
				h.HeroDeveloper.SetInitialSkillLevel(sk, MBRandom.RandomInt(lo, hi + 1));
			}
			catch
			{
			}
		};
		switch (type)
		{
		case "knight":
			action(DefaultSkills.OneHanded, 110, 170);
			action(DefaultSkills.Riding, 90, 150);
			action(DefaultSkills.Polearm, 70, 130);
			action(DefaultSkills.Athletics, 60, 100);
			action(DefaultSkills.Leadership, 20, 70);
			break;
		case "sellsword":
			action(DefaultSkills.OneHanded, 90, 140);
			action(DefaultSkills.TwoHanded, 60, 120);
			action(DefaultSkills.Athletics, 70, 120);
			action(DefaultSkills.Roguery, 40, 100);
			action(DefaultSkills.Tactics, 20, 70);
			break;
		case "septon":
		case "septa":
			action(DefaultSkills.Medicine, 90, 160);
			action(DefaultSkills.Charm, 60, 120);
			action(DefaultSkills.Steward, 40, 90);
			break;
		case "lad":
			action(DefaultSkills.Athletics, 40, 80);
			action(DefaultSkills.OneHanded, 20, 60);
			action(DefaultSkills.Riding, 20, 60);
			break;
		default:
			action(DefaultSkills.Scouting, 50, 110);
			action(DefaultSkills.Bow, 50, 110);
			action(DefaultSkills.Athletics, 50, 100);
			break;
		}
	}

	internal static void KnightGear(Hero h, CultureObject c)
	{
		try
		{
			CharacterObject characterObject = c.EliteBasicTroop ?? c.BasicTroop;
			CharacterObject characterObject2 = characterObject;
			HashSet<CharacterObject> hashSet = new HashSet<CharacterObject>();
			Queue<CharacterObject> queue = new Queue<CharacterObject>();
			if (characterObject != null)
			{
				queue.Enqueue(characterObject);
			}
			while (queue.Count > 0)
			{
				CharacterObject characterObject3 = queue.Dequeue();
				if (characterObject3 == null || !hashSet.Add(characterObject3))
				{
					continue;
				}
				if (characterObject3.IsMounted && (characterObject2 == null || characterObject3.Tier > characterObject2.Tier || !characterObject2.IsMounted))
				{
					characterObject2 = characterObject3;
				}
				if (characterObject3.UpgradeTargets != null)
				{
					CharacterObject[] upgradeTargets = characterObject3.UpgradeTargets;
					foreach (CharacterObject item in upgradeTargets)
					{
						queue.Enqueue(item);
					}
				}
			}
			if (characterObject2 != null && characterObject2.FirstBattleEquipment != null)
			{
				h.BattleEquipment.FillFrom(characterObject2.FirstBattleEquipment);
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("acq gear: " + ex.Message);
		}
	}

	internal void AcqFromScene(RadScene sc, bool good)
	{
		if (sc == null)
		{
			return;
		}
		Settlement near = sc.Town ?? Settlement.CurrentSettlement;
		switch (sc.Type)
		{
		case "wounded":
			if (good)
			{
				MakeAcquaintance((!(MBRandom.RandomFloat < 0.6f)) ? "sellsword" : "knight", near, "they found him robbed and bloodied by the road and tended his wounds", 3);
			}
			break;
		case "brawl":
			MakeAcquaintance("sellsword", near, (!good) ? "they met in a brawl in the square" : "they hauled him out of a brawl in the square", good ? 1 : (-2));
			break;
		case "sick":
			if (good)
			{
				MakeAcquaintance((!(MBRandom.RandomFloat < 0.5f)) ? "septa" : "septon", near, "they tended the sick together on the sept steps", 2);
			}
			break;
		case "pilgrims":
			if (good)
			{
				MakeAcquaintance("septon", near, "they saw a band of pilgrims safely along the road", 2);
			}
			break;
		case "thief":
			if (good && MBRandom.RandomFloat < 0.4f)
			{
				MakeAcquaintance("lad", near, "they caught him cutting purses in the market and let him off with a warning", 1);
			}
			break;
		case "outlaws":
			if (good && MBRandom.RandomFloat < 0.4f)
			{
				MakeAcquaintance("lad", near, "they saved his family's cart from outlaws on the road", 3);
			}
			break;
		}
	}

	internal void AcqEvents(List<Tuple<Action, float>> pool)
	{
		if (!Cfg.S.Acquaintances)
		{
			return;
		}
		Settlement here = Settlement.CurrentSettlement;
		List<Tuple<Hero, string, string>> source = (from a in Acquaintances()
			where !a.Item1.IsPlayerCompanion && a.Item1.Clan != Clan.PlayerClan
			select a).ToList();
		List<Tuple<Hero, string, string>> list = source.Where((Tuple<Hero, string, string> a) => here != null && a.Item1.CurrentSettlement == here).ToList();
		if (list.Count <= 0 || !Life.I.Cool("acqmeet", 72.0))
		{
			return;
		}
		Tuple<Hero, string, string> a2 = list[MBRandom.RandomInt(list.Count)];
		if (Life.I.BondOf(a2.Item1) >= Cfg.S.AcqJoinAt && a2.Item1.GetRelationWithPlayer() >= 10f && CompanionRoom() && Life.I.Cool("acqjoin_" + a2.Item1.StringId, 240.0))
		{
			pool.Add(Tuple.Create<Action, float>(delegate
			{
				AcqAsksToJoin(a2.Item1, a2.Item3);
			}, 4f));
		}
		else
		{
			pool.Add(Tuple.Create<Action, float>(delegate
			{
				AcqMeet(a2.Item1, a2.Item3);
			}, 3f));
		}
	}

	internal static bool CompanionRoom()
	{
		try
		{
			return Clan.PlayerClan.Companions.Count < Clan.PlayerClan.CompanionLimit;
		}
		catch
		{
			return true;
		}
	}

	internal void AcqMeet(Hero h, string how)
	{
		Life.I.Used("acqmeet");
		bool flag = Life.I.IsRival(h);
		Life.I.StageOrChoose("acqmeet", h, "tavern", string.Concat("You run into ", Hero.MainHero.Name, " again", (Settlement.CurrentSettlement == null) ? string.Empty : (" in " + Settlement.CurrentSettlement.Name), ". You first met when ", how, ". ", (!flag) ? "Greet them as you would, talk of the road since." : "There's bad blood between you, and you let it show."), (!flag) ? "A familiar face" : "An old rival", string.Concat(h.Name, " is here. You first met when ", how, "."), (!flag) ? new List<Life.LifePick>
		{
			new Life.LifePick("Share a drink and swap stories", "Friendship ++, Generosity +", delegate
			{
				Life.I.TraitPts("Generosity", 5);
				Life.I.Bond(h, 2);
				Life.Rel(h, 4);
				Life.I.Stress(-5);
				Hero.MainHero.ChangeHeroGold(-Math.Min(Hero.MainHero.Gold, 10));
			}),
			new Life.LifePick("Ask what he's heard on the road", "Friendship +, Scouting xp", delegate
			{
				Life.I.Bond(h, 1);
				Life.Rel(h, 2);
				Hero.MainHero.AddSkillXp(DefaultSkills.Scouting, 150f);
			}),
			new Life.LifePick("A nod and nothing more", "Calculating +", delegate
			{
				Life.I.TraitPts("Calculating", 5);
				Life.I.Bond(h, -1);
			})
		} : new List<Life.LifePick>
		{
			new Life.LifePick("Buy him a drink and bury it", "Generosity +, Mercy +", delegate
			{
				Life.I.TraitPts("Generosity", 10);
				Life.I.TraitPts("Mercy", 10);
				Life.I.Bond(h, 3);
				Life.Rel(h, 6);
			}),
			new Life.LifePick("Trade barbs", "Calculating -", delegate
			{
				Life.I.TraitPts("Calculating", -5);
				Life.I.Bond(h, -1);
				Life.Rel(h, -3);
			}),
			new Life.LifePick("Ignore him", "Calculating +", delegate
			{
				Life.I.TraitPts("Calculating", 10);
			})
		});
	}

	internal void AcqAsksToJoin(Hero h, string how)
	{
		Life.I.Used("acqjoin_" + h.StringId);
		Life.I.StageOrChoose("acqjoin", h, "tavern", string.Concat("You and ", Hero.MainHero.Name, " have become friends since you met (", how, "). You've decided you'd rather ride with them than alone - ask them, in your own way, if you can join their company."), "To ride with you", string.Concat(h.Name, " has something to ask. \"I've been thinking... I'd sooner ride with you than alone. If you'll have me.\""), new List<Life.LifePick>
		{
			new Life.LifePick("Welcome him to the company", "He joins you as a companion", delegate
			{
				JoinMe(h);
			}),
			new Life.LifePick("Not yet", "He'll ask again in time", delegate
			{
				Life.Rel(h, -1);
			})
		});
	}

	internal void JoinMe(Hero h)
	{
		try
		{
			if (h == null || !h.IsAlive || h.IsPlayerCompanion)
			{
				return;
			}
			if (!CompanionRoom())
			{
				Cfg.Say("Your clan has no room for another companion.");
				return;
			}
			if (h.CurrentSettlement != null)
			{
				LeaveSettlementAction.ApplyForCharacterOnly(h);
			}
			AddCompanionAction.Apply(Clan.PlayerClan, h);
			AddHeroToPartyAction.Apply(h, MobileParty.MainParty);
			Life.I.Bond(h, 1);
			Life.Rel(h, 5);
			World.Remember(string.Concat(h.Name, " joined ", Hero.MainHero.Name, "'s company."), new Hero[1] { h });
			Cfg.Log("Acquaintance joined: " + h.Name);
			Cfg.Say(string.Concat(h.Name, " rides with you now."));
		}
		catch (Exception ex)
		{
			Cfg.Log("acq join: " + ex);
		}
	}

	internal string AcqNotes(string id)
	{
		Hero hero = Radiant.RH(id);
		if (hero == null || !IsAcq(hero))
		{
			return null;
		}
		string text = AcqHow(hero);
		return string.Concat("You first met ", Hero.MainHero.Name, " when ", text, ".", (!CompanionRoom() || Life.I.BondOf(hero) < Cfg.S.AcqJoinAt - 2 || hero.IsPlayerCompanion) ? string.Empty : " If you come to want to ride in their company, ask them, and use ask_to_join_company.");
	}

	public static void RegisterAcqActions()
	{
		try
		{
			if (AppDomain.CurrentDomain.GetAssemblies().Any((Assembly a) => a.GetName().Name == "AIInfluence.Modding"))
			{
				AcqActionsImpl();
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("acq actions: " + ex.Message);
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void AcqActionsImpl()
	{
		Mender.Register("WesterosKings", new ModAction
		{
			Name = "ask_to_join_company",
			Usage = "ask_to_join_company",
			Description = "You ask to ride with the player as one of their company. Use only when you have truly asked and they are friendly; they will decide.",
			IsAvailable = delegate(PromptTurn t)
			{
				try
				{
					World me2 = World.Me;
					if (me2 == null || t == null || t.Speaker == null)
					{
						return false;
					}
					Hero hero = Radiant.RH(t.Speaker.Id);
					return hero != null && I.IsAcq(hero) && !hero.IsPlayerCompanion && Life.I.BondOf(hero) >= Cfg.S.AcqJoinAt - 2 && CompanionRoom();
				}
				catch
				{
					return false;
				}
			},
			Execute = delegate(ModActionCall c)
			{
				string sid = ((c.Line == null) ? null : c.Line.SpeakerId);
				Rewards.AiiQ.Enqueue(delegate
				{
					World me = World.Me;
					Hero h = Radiant.RH(sid);
					if (me != null && h != null)
					{
						Pace.Inquiry(new InquiryData("To ride with you", string.Concat(h.Name, " asks to ride with you."), isAffirmativeOptionShown: true, isNegativeOptionShown: true, "Welcome him", "Not yet", delegate
						{
							I.JoinMe(h);
						}, delegate
						{
							Life.Rel(h, -1);
						}, string.Empty), pause: true);
					}
				});
			}
		});
		Cfg.Log("AI Influence: ask_to_join_company offered.");
	}

	internal void ErrantDaily()
	{
		if (!Cfg.S.KnightsErrant)
		{
			return;
		}
		foreach (string item in _errant.ToList())
		{
			string[] array = item.Split('|');
			Hero hero = Radiant.RH(array[0]);
			double.TryParse((array.Length <= 1) ? "0" : array[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var result);
			MobileParty mobileParty = hero?.PartyBelongedTo;
			if (hero == null || !hero.IsAlive || mobileParty == null || mobileParty.LeaderHero != hero)
			{
				_errant.Remove(item);
				continue;
			}
			Trim(mobileParty, Cfg.S.ErrantMaxMen);
			if (Radiant.Now > result && mobileParty.MapEvent == null && mobileParty.Army == null && mobileParty.CurrentSettlement != null)
			{
				try
				{
					DisbandPartyAction.StartDisband(mobileParty);
					Cfg.Log(string.Concat("Knight errant home: ", hero.Name, " at ", mobileParty.CurrentSettlement.Name));
				}
				catch (Exception ex)
				{
					Cfg.Log("errant disband: " + ex.Message);
				}
				_errant.Remove(item);
			}
		}
		if (_errant.Count >= Cfg.S.ErrantMax || MBRandom.RandomFloat > 0.6f)
		{
			return;
		}
		List<Hero> list = (from h in Hero.AllAliveHeroes
			where h != null && h.IsLord && h.IsActive && !h.IsPrisoner && !h.IsChild && !h.IsFemale && h != Hero.MainHero && h.Clan != null && h.Clan != Clan.PlayerClan && h.Clan.Leader != h && h.PartyBelongedTo == null && h.CurrentSettlement != null && h.GovernorOf == null && !Ported.IsHedge(h) && Ported.KnightPublic(h) && (h.MapFaction == null || !h.MapFaction.IsKingdomFaction || !AtWar(h.MapFaction)) && h.Age >= 18f && h.Age <= 55f
			select h into _
			orderby MBRandom.RandomFloat
			select _).Take(2).ToList();
		foreach (Hero item2 in list)
		{
			try
			{
				MobileParty mobileParty2 = MobilePartyHelper.SpawnLordParty(item2, item2.CurrentSettlement);
				if (mobileParty2 != null)
				{
					Trim(mobileParty2, MBRandom.RandomInt(0, Cfg.S.ErrantMaxMen + 1));
					_errant.Add(item2.StringId + "|" + (Radiant.Now + (double)(24 * MBRandom.RandomInt(Cfg.S.ErrantDaysMin, Cfg.S.ErrantDaysMax + 1))).ToString(CultureInfo.InvariantCulture));
					Cfg.Log(string.Concat("Knight errant: ", item2.Name, " rides out from ", (item2.HomeSettlement == null) ? "?" : item2.HomeSettlement.Name.ToString(), " with ", mobileParty2.MemberRoster.TotalManCount - 1, " men."));
				}
			}
			catch (Exception ex2)
			{
				Cfg.Log(string.Concat("errant spawn ", item2.Name, ": ", ex2.Message));
			}
		}
	}

	internal static bool AtWar(IFaction f)
	{
		try
		{
			return Kingdom.All.Any((Kingdom k) => k != f && FactionManager.IsAtWarAgainstFaction(f, k));
		}
		catch
		{
			return false;
		}
	}

	internal static void Trim(MobileParty p, int max)
	{
		if (p == null)
		{
			return;
		}
		TroopRoster memberRoster = p.MemberRoster;
		int num = memberRoster.TotalManCount - memberRoster.TotalHeroes - max;
		if (num <= 0)
		{
			return;
		}
		foreach (TroopRosterElement item in (from x in memberRoster.GetTroopRoster()
			where x.Character != null && !x.Character.IsHero
			orderby x.Character.Tier
			select x).ToList())
		{
			if (num <= 0)
			{
				break;
			}
			int num2 = Math.Min(num, item.Number);
			memberRoster.AddToCounts(item.Character, -num2);
			num -= num2;
		}
	}

	internal void ErrantHourly()
	{
		if (!Cfg.S.KnightsErrant || (int)Radiant.Now % 6 != 0)
		{
			return;
		}
		foreach (string item in _errant)
		{
			Hero hero = Radiant.RH(item.Split('|')[0]);
			MobileParty mobileParty = hero?.PartyBelongedTo;
			if (mobileParty != null && mobileParty.LeaderHero == hero && mobileParty.MapEvent == null)
			{
				Trim(mobileParty, Cfg.S.ErrantMaxMen);
			}
		}
	}

	internal bool IsErrant(Hero h)
	{
		return h != null && _errant.Any((string e) => e.StartsWith(h.StringId + "|"));
	}

	internal static Tuple<string, int, int> Sk(string s, int lo, int hi)
	{
		return Tuple.Create(s, lo, hi);
	}

	internal static string RegionOf(Settlement s)
	{
		switch ((s == null || s.Culture == null) ? string.Empty : s.Culture.StringId)
		{
		case "aserai":
			return "dorne";
		case "battania":
		case "freefolk":
		case "skagosi":
		case "nightswatch":
			return "north";
		case "sturgia":
			return "coast";
		default:
			return "south";
		}
	}

	internal static bool Fits(Arche a, string region)
	{
		return a.Region == "any" || a.Region == region || (a.Region == "coast" && (region == "coast" || (region == "south" && MBRandom.RandomFloat < 0.3f)));
	}

	internal void OfferMeet(bool tavern)
	{
		Settlement here = ((!tavern) ? NearestTown(MobileParty.MainParty.GetPosition2D) : Settlement.CurrentSettlement);
		string region = RegionOf(here);
		List<Meet> list = Meets.Where((Meet m) => m.Tavern == tavern).Where(delegate(Meet m)
		{
			Arche a = Arches.First((Arche x) => x.Key == m.Arche);
			return Fits(a, region);
		}).ToList();
		if (list.Count == 0)
		{
			return;
		}
		Meet mt = list[MBRandom.RandomInt(list.Count)];
		Arche arche = Arches.First((Arche x) => x.Key == mt.Arche);
		Later.Run(delegate
		{
			Pace.Inquiry(new InquiryData((!tavern) ? "On the road" : "In the tavern", mt.Hook + "\n\n" + ((!tavern) ? "Stop?" : "Go over?"), isAffirmativeOptionShown: true, isNegativeOptionShown: true, (!tavern) ? "Stop" : "Go over", (!tavern) ? "Ride on" : "Leave it", delegate
			{
				Later.Run(delegate
				{
					StartMeet(mt, arche, here, tavern);
				});
			}, null, string.Empty), pause: true);
		});
	}

	internal void StartMeet(Meet mt, Arche arche, Settlement near, bool tavern)
	{
		Hero hero = MakePerson(arche, near, mt.How);
		if (hero == null)
		{
			Cfg.Log("Meet: could not make " + arche.Key);
			return;
		}
		Hero mainHero = Hero.MainHero;
		RadScene radScene = new RadScene();
		radScene.Type = "meet_" + arche.Key;
		radScene.Hook = mt.Hook;
		radScene.Mech = mt.Mech;
		radScene.Culprits = mt.Culprits;
		radScene.Crowd = mt.Crowd;
		radScene.CrowdKind = mt.CrowdKind;
		radScene.CulpritKind = mt.CulpritKind;
		radScene.RoadCol = !tavern;
		radScene.Town = ((!tavern) ? null : near);
		radScene.VoiceId = hero.StringId;
		radScene.VoiceAtSpot = true;
		radScene.MeetBond = mt.Bond;
		radScene.How = mt.How;
		radScene.Situation = string.Concat("You are ", hero.Name, ", ", arche.Desc, ". ", mt.Story, " ", mainHero.Name, (!Ported.KnightPublic(mainHero)) ? string.Empty : ", a knight,", " has just come upon you", (!tavern) ? " on the road" : " in the tavern", ". Speak to them as yourself - your own voice, your own pride, fear or humour. This is the first time you've met.");
		RadScene current = radScene;
		RadScene.Current = current;
		Cfg.Log(string.Concat("Meet: ", hero.Name, " (", arche.Key, ") - ", mt.Mech));
		try
		{
			if (tavern)
			{
				Radiant.OpenTownPart("tavern");
			}
			else
			{
				Drills.StartMarch();
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("meet scene: " + ex.Message);
			RadScene.Current = null;
		}
	}

	internal Hero MakePerson(Arche a, Settlement near, string how)
	{
		try
		{
			Settlement settlement = ((near == null || !near.IsTown) ? NearestTown(near?.GetPosition2D ?? MobileParty.MainParty.GetPosition2D) : near);
			if (settlement == null)
			{
				return null;
			}
			CultureObject c2 = settlement.Culture ?? Hero.MainHero.Culture;
			bool? female2 = a.Female;
			bool female = ((!female2.HasValue) ? (MBRandom.RandomFloat < 0.5f) : female2.Value);
			CharacterObject characterObject = Templates(c2, female).FirstOrDefault() ?? Templates(Hero.MainHero.Culture, female).FirstOrDefault() ?? CharacterObject.All.Where((CharacterObject c) => c.IsTemplate && c.Occupation == Occupation.Wanderer && c.IsFemale == female).GetRandomElementInefficiently();
			if (characterObject == null)
			{
				return null;
			}
			Hero h = HeroCreator.CreateSpecialHero(characterObject, settlement, null, null, MBRandom.RandomInt(a.AgeLo, a.AgeHi + 1));
			h.HeroDeveloper.InitializeHeroDeveloper(false);
			string text = ((!(h.FirstName != null)) ? h.Name.ToString() : h.FirstName.ToString());
			string text3;
			if (a.Key == "knight")
			{
				string text2 = (from n in LoreKnights
					where !Hero.AllAliveHeroes.Any((Hero x) => x != h && x.Name != null && x.Name.ToString().Contains(n)) && !Hero.DeadOrDisabledHeroes.Any((Hero x) => x.Name != null && x.Name.ToString().Contains(n))
					select n into _
					orderby MBRandom.RandomFloat
					select _).FirstOrDefault();
				if (text2 != null && MBRandom.RandomFloat < 0.6f)
				{
					text = text2.Split(' ')[0];
					text3 = "Ser " + text2;
				}
				else
				{
					text3 = "Ser " + text + " " + a.Epithets[MBRandom.RandomInt(a.Epithets.Length)];
				}
			}
			else if (a.SandIfDorne && RegionOf(settlement) == "dorne")
			{
				text3 = text + " Sand";
			}
			else if (a.Bastard)
			{
				string text4 = RegionOf(settlement);
				string[] array = new string[6] { "Rivers", "Flowers", "Hill", "Stone", "Storm", "Waters" };
				string text5 = text;
				object obj;
				switch (text4)
				{
				case "dorne":
					obj = "Sand";
					break;
				case "north":
					obj = "Snow";
					break;
				case "coast":
					if (MBRandom.RandomFloat < 0.5f)
					{
						obj = "Pyke";
						break;
					}
					goto default;
				default:
					obj = array[MBRandom.RandomInt(array.Length)];
					break;
				}
				text3 = text5 + " " + (string)obj;
			}
			else if (a.Prefix != null)
			{
				text3 = a.Prefix + " " + text;
			}
			else if (a.Epithets != null && a.Epithets.Length > 0)
			{
				string text6 = a.Epithets[MBRandom.RandomInt(a.Epithets.Length)];
				string text7;
				switch (text6)
				{
				case "Goodwife":
				case "Old":
				case "Mother":
				case "Widow":
					text7 = text6 + " " + text;
					break;
				default:
					text7 = text + " " + text6;
					break;
				}
				text3 = text7;
			}
			else
			{
				text3 = text;
			}
			h.SetName(new TextObject("{=!}" + text3), new TextObject("{=!}" + text));
			Tuple<string, int, int>[] array2 = a.Skills ?? new Tuple<string, int, int>[0];
			foreach (Tuple<string, int, int> tuple in array2)
			{
				SkillObject @object = MBObjectManager.Instance.GetObject<SkillObject>(tuple.Item1);
				if (@object != null)
				{
					try
					{
						h.HeroDeveloper.SetInitialSkillLevel(@object, MBRandom.RandomInt(tuple.Item2, tuple.Item3 + 1));
					}
					catch
					{
					}
				}
			}
			Gear(h, c2, a.Gear);
			h.ChangeState(Hero.CharacterStates.Active);
			try
			{
				EnterSettlementAction.ApplyForCharacterOnly(h, settlement);
			}
			catch
			{
			}
			_acq.Add(h.StringId + "|" + a.Key + "|" + (how ?? string.Empty).Replace("|", "/"));
			Cfg.Log("Person of the road: " + text3 + " (" + a.Key + ", " + ((!female) ? "m" : "f") + ", " + h.StringId + ") near " + settlement.Name);
			return h;
		}
		catch (Exception ex)
		{
			Cfg.Log("make person: " + ex);
			return null;
		}
	}

	internal static void Gear(Hero h, CultureObject c, string role)
	{
		if (role == "none")
		{
			return;
		}
		if (role == "knight")
		{
			KnightGear(h, c);
			return;
		}
		try
		{
			Func<CharacterObject, bool> f = ((role == "archer") ? ((Func<CharacterObject, bool>)((CharacterObject x) => x.IsRanged && !x.IsMounted)) : ((!(role == "mounted")) ? ((Func<CharacterObject, bool>)((CharacterObject x) => !x.IsRanged && !x.IsMounted)) : ((Func<CharacterObject, bool>)((CharacterObject x) => x.IsMounted))));
			CharacterObject characterObject = (from x in CharacterObject.All
				where x != null && !x.IsHero && !x.IsTemplate && x.Culture == c && x.Occupation == Occupation.Soldier && x.Tier >= 2 && x.Tier <= 4 && f(x) && x.FirstBattleEquipment != null
				select x into _
				orderby MBRandom.RandomFloat
				select _).FirstOrDefault() ?? (from x in CharacterObject.All
				where x != null && !x.IsHero && !x.IsTemplate && x.Occupation == Occupation.Soldier && x.Tier >= 2 && x.Tier <= 4 && f(x) && x.FirstBattleEquipment != null
				select x into _
				orderby MBRandom.RandomFloat
				select _).FirstOrDefault();
			if (characterObject != null)
			{
				h.BattleEquipment.FillFrom(characterObject.FirstBattleEquipment);
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("person gear: " + ex.Message);
		}
	}

	internal void MeetOver(RadScene sc, bool good)
	{
		Hero voice = sc.Voice;
		if (voice != null)
		{
			int num = ((!good) ? (-1) : sc.MeetBond);
			Life.I.Bond(voice, num);
			Life.Rel(voice, num * 4);
			World.Remember(string.Concat(Hero.MainHero.Name, " and ", voice.Name, " first met when ", sc.How, (!good) ? " - it didn't end well." : "."), new Hero[1] { voice });
			Cfg.Say(string.Concat("You'll remember ", voice.Name, "."));
		}
	}

	internal static void PatchCompanionLimit()
	{
		if (_limitPatched || Campaign.Current == null)
		{
			return;
		}
		try
		{
			ClanTierModel clanTierModel = Campaign.Current.Models.ClanTierModel;
			if (clanTierModel != null)
			{
				MethodInfo methodInfo = AccessTools.Method(clanTierModel.GetType(), "GetCompanionLimit");
				if (methodInfo == null)
				{
					Cfg.Log("Companion limit: method not found on " + clanTierModel.GetType().Name);
					return;
				}
				Harmony harmony = new Harmony("westeroskings.companionlimit");
				MethodInfo original = methodInfo;
				HarmonyMethod postfix = new HarmonyMethod(typeof(People), "LimitPost");
				harmony.Patch(original, null, postfix);
				_limitPatched = true;
				Cfg.Log("Companion limit: +" + Cfg.S.CompanionLimitBonus + " (" + clanTierModel.GetType().Name + ")");
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("companion limit: " + ex.Message);
		}
	}

	internal static void LimitPost(Clan clan, ref int __result)
	{
		try
		{
			if (clan == Clan.PlayerClan)
			{
				__result += Math.Max(0, Cfg.S.CompanionLimitBonus);
			}
		}
		catch
		{
		}
	}
}
