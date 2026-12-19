using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using AIInfluence.Modding;
using DeedMend;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace WesterosKings;

public class Radiant : Ported
{
	internal string _rKind = string.Empty;

	internal string _rHero = string.Empty;

	internal string _rTown = string.Empty;

	internal string _rTask = string.Empty;

	internal string _rDetail = string.Empty;

	internal string _rTargetHero = string.Empty;

	internal string _rTargetTown = string.Empty;

	internal string _rTargetName = string.Empty;

	internal int _rReward;

	internal int _rStage;

	internal double _rMade;

	internal double _rDeadline;

	internal double _rLast;

	internal double _rLastSummons;

	internal static readonly List<RadType> TownEvents = new List<RadType>
	{
		new RadType("thief", "chase", 1, 7, "A cry of \"Thief!\" from the market square.", "A cutpurse has just robbed a stall in the market and is running through the square with the takings. You are the one who was robbed (or the one who saw it) and you appeal to the knight to catch him.", "caught a thief in the market square", "Catch the thief.")
		{
			Voice = "merchant",
			Weight = 1.2f
		},
		new RadType("brawl", "chase", 4, 6, "Shouting and the crash of a table near the square - a brawl.", "A drunken brawl has broken out in the square between two lots of men. You want it stopped before someone is killed or the watch arrives, and ask the knight to break it up.", "broke up a brawl in the square", "Break up the brawl: get to each of them.")
		{
			Voice = "gang"
		},
		new RadType("petitioner", "talk", 0, 5, "A smallfolk woman is pleading with anyone in the square who'll listen.", "A smallfolk woman with a grievance (invent it: a debt, a son taken by the watch, a stolen cow, a wrong done by a lord's man) is begging for help in the square. You know her and bring the knight to hear her out.", "heard out a petitioner in the square")
		{
			CrowdKind = "poor"
		},
		new RadType("wedding", "stay", 0, 12, "Music and laughter from the square - a smallfolk wedding.", "A smallfolk wedding is under way in the square. You are among the hosts, and you invite the knight to share a cup and bless the couple - a knight's presence is an honour to such folk.", "shared a cup at a smallfolk wedding", "Stay and share a cup.")
		{
			Voice = "artisan",
			NoDeed = true,
			Relief = 8
		},
		new RadType("fire", "stay", 0, 9, "Smoke over the rooftops - fire near the square!", "A house near the square has caught fire and the smallfolk are passing buckets. You ask the knight to help fight the blaze and get the people out.", "helped fight a fire near the square", "Help fight the fire: stay at it."),
		new RadType("sick", "give", 0, 8, "By the sept steps the sick and hungry crowd around an overwhelmed septa.", "Sickness has come to the poor quarter; the sick and hungry crowd the sept steps. You ask the knight to help tend them and hand out what food there is.", "tended the sick at the sept steps", "Go to each of them and help.")
		{
			CrowdKind = "poor",
			Relief = 2
		},
		new RadType("lostchild", "talk", 0, 4, "A little girl stands crying by the fountain, calling for her mother.", "A small child has lost her mother in the crowd of the market and is crying by the fountain. You are a stallholder who knows the child by sight; you ask the knight to help find the mother - you'll describe her and where she might be, and the child will cling to whoever is kind.", "found a lost child's mother in the market", "Hear them out and help.")
		{
			Voice = "merchant",
			NoDeed = true,
			Relief = 5
		},
		new RadType("hanging", "talk", 0, 10, "A crowd has gathered at a gibbet - a boy is to hang for stealing bread.", "A boy of fourteen is about to be hanged for stealing bread and a crowd has gathered. You are his uncle and you beg the knight to speak for him to the captain of the watch - mercy, a fine, a whipping, anything but the rope. Whether the knight can save him is for the talk to decide.", "spoke for a boy at the gibbet")
		{
			CrowdKind = "poor",
			Weight = 0.7f
		},
		new RadType("bear", "stay", 0, 14, "Drums and shrieks of laughter - a dancing bear in the square.", "A troupe has brought a dancing bear to the square and the whole town is watching. You are among the crowd and you call the knight over to watch with you, to laugh, to wager a copper on whether the bear will sit on the drummer.", "watched a dancing bear in the square with the townsfolk", "Stay and watch a while.")
		{
			Voice = "artisan",
			NoDeed = true,
			Relief = 7
		},
		new RadType("urchins", "chase", 3, 6, "A gang of ragged children has made off with a baker's whole tray.", "A pack of street children has snatched a baker's tray of loaves and scattered through the square. You are the baker, red-faced and shouting, and you ask the knight to catch them - though once he sees how thin they are he may not want them beaten.", "caught the urchins who robbed a baker - and saw what they were", "Catch the children.")
		{
			Voice = "artisan",
			CulpritKind = "folk"
		},
		new RadType("bread", "chase", 5, 10, "Men are overturning a grain cart near the square, shouting about the price of bread.", "Bread has doubled in price since the harvest and angry men are overturning a merchant's grain cart near the square. You are the merchant's factor; you want it stopped before the watch comes with spears and people die. Talk to the knight about it - and about who is really to blame for the price.", "stopped a bread riot before the watch came")
		{
			Voice = "merchant",
			Weight = 0.8f
		},
		new RadType("singers", "stay", 0, 12, "Two singers are trying to outsing each other in front of a tavern.", "Two wandering singers are in a contest before a tavern, and the crowd is to judge with coppers. You are one of them and you beg the knight to stay and hear the last song - and to say which of you is better.", "judged a singers' contest in the square")
		{
			NoDeed = true,
			Relief = 6
		},
		new RadType("funeral", "stay", 0, 8, "A small funeral procession crosses the square: a smith's widow walks behind the bier.", "A smith has died of a fever and his widow walks behind the bier to the sept. You are his journeyman; you ask the knight to walk with the procession, because the smith once made arms for knights and would have been proud of it.", "walked with a smith's funeral to the sept", "Walk with them a while.")
		{
			Voice = "artisan",
			NoDeed = true,
			Relief = 2
		},
		new RadType("cheated", "talk", 0, 5, "A Dornish spice-seller is shouting that he's been paid in clipped coin.", "A spice merchant has been paid in clipped and shaved coins by a well-dressed customer who walked off laughing. You are the merchant, outraged, and you want the knight to help you get your due - or at least to tell you where in this town a man can get justice.", "saw a cheated spice-seller paid his due")
		{
			Voice = "merchant"
		},
		new RadType("horsefair", "stay", 0, 10, "Horse-traders are showing their animals at the edge of the square.", "It is a horse fair day and the traders are showing their animals. You are a breeder and you ask the knight to look over your best stallion - and to tell you honestly whether he'd ride it to war - because a knight's word would sell it.", "looked over the horses at a horse fair", "Stay and look over the horses.")
		{
			Voice = "merchant",
			NoDeed = true,
			Relief = 4
		},
		new RadType("sellswords", "chase", 3, 5, "Drunken sellswords are hounding a serving girl outside a tavern.", "Three drunken sellswords are hounding a serving girl outside the tavern, and no one dares stop them. You are the tavern keeper and you ask the knight to put an end to it before it goes further.", "drove off drunken sellswords hounding a serving girl", "Get to each of them.")
		{
			Voice = "gang"
		},
		new RadType("septon", "talk", 0, 12, "A ragged septon is preaching against the sins of lords and knights.", "A barefoot septon is preaching in the square that the knights of the realm are sworn to the Seven but serve only gold and lust. You are one of his followers; you want the knight to hear him out - and answer him, if he can, before the crowd.", "answered a barefoot septon before the crowd")
		{
			CrowdKind = "poor",
			Weight = 0.7f
		},
		new RadType("maester", "talk", 0, 3, "An old maester is arguing with a healer-woman over a feverish boy.", "A maester and a hedge healer are arguing in the street over how to treat a feverish boy - leeches or willow bark. You are the boy's mother and you ask the knight to judge between them, because you trust neither and you're frightened.", "helped a mother choose between a maester and a healer")
		{
			Voice = "any"
		},
		new RadType("horse", "chase", 1, 6, "A runaway horse is careering through the market, scattering stalls.", "A destrier has bolted from the stables and is scattering the market stalls. You are the groom who lost it, terrified of what the master will do, and you beg the knight to catch it before someone is trampled.", "caught a runaway horse in the market", "Get to it.")
		{
			Voice = "any"
		},
		new RadType("alms", "give", 0, 9, "Beggars crowd the gate of the sept, where the alms have run out.", "The sept's alms have run out and beggars crowd the gate - the old, the maimed, mothers with babes. You are a septa and you ask the knight for whatever he can give, coin or bread or only a kind word.", "gave alms at the sept gate", "Go to each of them.")
		{
			CrowdKind = "poor",
			Relief = 3
		},
		new RadType("widow", "talk", 0, 3, "A knight's widow is trying to sell her husband's sword at a stall.", "Your husband, a hedge knight, died on the Kingsroad and you must sell his sword to feed your children. You see a young sword in the market and ask him what it's worth - and whether he'll buy it, though it breaks your heart.", "met a knight's widow selling her husband's sword")
		{
			Voice = "any",
			NoDeed = true,
			Weight = 0.6f
		},
		new RadType("dice", "stay", 0, 6, "A ring of men are dicing outside a tavern, roaring at every throw.", "Men are dicing outside the tavern and you are winning. You call the young sword over to throw a few with you - friendly, coppers only - and talk about the road.", "diced with the townsmen outside a tavern", "Stay and throw a few.")
		{
			Voice = "gang",
			NoDeed = true,
			Relief = 6
		}
	};

	internal static readonly List<RadType> RoadEvents = new List<RadType>
	{
		new RadType("outlaws", "fight", 6, 2, "Screams on the road ahead - outlaws have stopped a farmer's cart.", "Outlaws have stopped a farmer and his family on the road ahead and are robbing them. You ride with the knight and urge him on (or remark on it in your own way).", "drove off outlaws who had stopped a farmer's cart", "Drive off the outlaws.")
		{
			CrowdKind = "villager",
			CulpritKind = "bandit",
			Outlaws = true
		},
		new RadType("wounded", "give", 0, 1, "A man lies bloodied at the roadside.", "A wounded man lies at the roadside - robbed and beaten, he says. You ride with the knight and talk about what to do for him.", "tended a wounded man by the road", "Go to him and help.")
		{
			CrowdKind = "villager",
			Relief = 2
		},
		new RadType("pilgrims", "stay", 0, 6, "Pilgrims bound for a sept wave you down on the road.", "A band of pilgrims bound for a sept have waved down the company, afraid of the road ahead and asking for protection or a word of comfort. You ride with the knight and talk about it.", "saw a band of pilgrims safely on their way", "Stay with them a while.")
		{
			CrowdKind = "villager",
			Relief = 3
		},
		new RadType("cart", "stay", 0, 3, "A merchant's cart lies tipped in a rut, a wheel broken.", "A merchant's cart has lost a wheel in a rut and his goods are in the mud. You ride with the knight and talk about lending a hand.", "helped a merchant right his cart", "Stay and lend a hand.")
		{
			CrowdKind = "villager",
			NoDeed = true,
			Relief = 2
		},
		new RadType("deserters", "fight", 4, 1, "Men in torn tabards are dragging a crofter out of his hut.", "Deserters from some lord's host have fallen on a crofter's hut and are dragging the man out. You ride with the knight and say what you think should be done with men who run from battle and rob the smallfolk.", "drove off deserters robbing a crofter", "Drive them off.")
		{
			CrowdKind = "villager",
			CulpritKind = "bandit",
			Outlaws = true,
			Weight = 0.7f
		},
		new RadType("procession", "stay", 0, 8, "Silent Sisters walk the road with a cart of the dead, a septon chanting before them.", "A septon and the Silent Sisters are bringing the dead of some skirmish home on a cart. You ride with the knight and speak of it - the dead, the Stranger, who they might have been - and whether to ride beside them a while.", "rode beside the Silent Sisters and their dead", "Ride beside them a while.")
		{
			CrowdKind = "villager",
			NoDeed = true,
			Weight = 0.7f
		},
		new RadType("lostboys", "talk", 0, 2, "Two small boys are herding goats far from any village, and one is crying.", "Two shepherd boys have lost three goats and are afraid to go home. You ride with the knight and talk about whether to help them look - and what their father will do to them if you don't.", "helped two shepherd boys find their goats")
		{
			CrowdKind = "villager",
			NoDeed = true,
			Relief = 5
		},
		new RadType("satchel", "talk", 0, 0, "A dead horse lies across the road, a rider's satchel still strapped to it.", "A courier's horse lies dead across the road with an arrow in it; the satchel is still on the saddle and the rider is nowhere. You ride with the knight and talk about what's in it, whose seal it bears, and whether to carry it on or leave well alone.", "found a dead courier's horse and his satchel")
		{
			Weight = 0.6f
		},
		new RadType("toll", "talk", 0, 4, "A chain is stretched across a bridge; men in a petty lord's colours demand a toll.", "A landed knight's men have chained a bridge and demand a silver stag a head from every traveller - far more than any lord's law allows. You ride with the knight and talk about whether to pay, argue, or ride through.", "dealt with a greedy toll at a bridge")
		{
			CrowdKind = "villager",
			Weight = 0.8f
		},
		new RadType("refugees", "give", 0, 7, "Smallfolk fleeing the fighting trudge along the road with everything they own.", "Smallfolk driven from their village by the fighting are trudging along the road with carts and children. You ride with the knight and talk about what can be spared for them.", "shared bread with smallfolk fleeing the war", "Go to them and give what you can.")
		{
			CrowdKind = "villager",
			Relief = 3
		},
		new RadType("crossroads", "stay", 0, 4, "At a crossroads two hedge knights are about to fight over who has the right of way.", "Two hedge knights have met at a crossroads and, out of pride, mean to fight over who gives way. You ride with the knight and talk about it - fools, or men of honour? Do you watch, or stop it?", "watched two hedge knights settle a quarrel at a crossroads", "Stay and watch.")
		{
			NoDeed = true,
			Relief = 3
		},
		new RadType("caravan", "stay", 0, 6, "A merchant caravan is drawn up at the roadside, its master looking for guards.", "A spice caravan's guards ran off at the last town and the master is begging any armed man for escort to the next. You ride with the knight and talk about riding with them a while.", "rode guard on a merchant caravan for a stretch of road", "Ride with them a while.")
		{
			CrowdKind = "villager"
		},
		new RadType("grave", "give", 0, 1, "A boy in a too-big gambeson is digging a grave by the road; a knight's shield leans on a tree.", "A squire is burying his knight by the road - an old hedge knight, dead of a flux. The boy has no one now. You ride with the knight and talk about what's owed to him, and to the dead.", "helped a squire bury his knight by the road", "Go and help him.")
		{
			CrowdKind = "villager",
			Weight = 0.7f
		},
		new RadType("fruit", "give", 0, 3, "Children by the road are holding up baskets of figs and blood oranges.", "Barefoot children are selling fruit by the road for a copper a basket. You ride with the knight and talk about stopping - for the fruit, and because they're thin.", "bought fruit from children by the road", "Go and buy some.")
		{
			CrowdKind = "villager",
			NoDeed = true,
			Relief = 4,
			Region = "dorne"
		},
		new RadType("storm", "stay", 0, 5, "A storm breaks over the road; a holdfast offers shelter and a fire.", "A summer storm has broken over the road and a crofter's holdfast has opened its door to travellers. You ride with the knight and talk by the fire while the rain hammers down.", "sheltered from a storm in a crofter's holdfast", "Stay by the fire a while.")
		{
			CrowdKind = "villager",
			NoDeed = true,
			Relief = 6
		},
		new RadType("poachers", "talk", 0, 2, "A lord's forester has two poachers tied to a tree, and means to take their hands.", "A forester has caught two poachers with a deer and means to take a hand from each, as the law allows. You ride with the knight and talk about the law, hunger, and whether a knight should step in.", "saw how two poachers were judged by the road")
		{
			CrowdKind = "villager",
			Weight = 0.7f
		},
		new RadType("wedding_road", "stay", 0, 10, "A village wedding spills out onto the road with pipes and dancing.", "A village wedding has spilled onto the road and the dancers won't let anyone pass without a cup. You ride with the knight and laugh about it - and about who'll be asked to dance.", "danced at a village wedding on the road", "Stay and share a cup.")
		{
			CrowdKind = "villager",
			NoDeed = true,
			Relief = 8
		},
		new RadType("riverford", "stay", 0, 4, "At a swollen ford an old woman and her goats are stranded on a sandbar.", "The river has risen at the ford and an old woman and her goats are stranded on a sandbar. You ride with the knight and talk about how to get them across before the water rises more.", "brought an old woman and her goats across a swollen ford", "Stay and help them across.")
		{
			CrowdKind = "villager"
		}
	};

	internal List<string> _rSeen = new List<string>();

	internal static readonly Dictionary<string, Twist[]> Twists = new Dictionary<string, Twist[]>
	{
		{
			"thief",
			new Twist[5]
			{
				T("The thief is a child of nine or ten, barefoot and fast as a cat.", "It's only a child.", 0, 0, "caught a child thief in the market"),
				T("There are two of them - one to grab, one to run with it - and they split up.", "Two of them, running different ways.", 1),
				T("What was stolen is a little silver Seven-pointed star from the sept stall - holy, and worth more than the stall.", "A sept-stall star has been taken."),
				T("The man who was robbed is no better than the thief: everyone knows he sells short weight. Some of the crowd are cheering the thief on.", "Half the crowd is cheering the thief."),
				T("The thief runs straight toward the watch - who look the other way. He's paying them.", "The watch looks the other way.")
			}
		},
		{
			"brawl",
			new Twist[5]
			{
				T("It's two families' feud boiling over - brothers and cousins on both sides.", "Two families at each other.", 2),
				T("It started over a girl, who is standing on a barrel shouting at all of them.", "Over a girl, it seems."),
				T("Sailors off a ship against the town's dockhands - old hatred, and knives are coming out.", "Sailors against dockhands - and there are knives.", 1),
				T("One of them is a household guard of the lord of this place, out of his colours and very drunk.", "One of them is a lord's man, out of his colours."),
				T("It's the mummers - a play about the last war went wrong, and someone took the side of the wrong king.", "Mummers, of all people.")
			}
		},
		{
			"petitioner",
			new Twist[5]
			{
				T("Her grievance is against a knight - a man with spurs who took what he wanted from her farm.", "Her grievance is against a knight."),
				T("She is not a woman but an old man, a former man-at-arms, begging for the pension his lord promised.", "An old soldier, begging his due."),
				T("She has her children with her and they haven't eaten in two days.", "Her children are with her, hungry.", 0, 2),
				T("She is lying - or half lying - and a neighbour in the crowd says so loudly.", "A neighbour shouts that she's a liar."),
				T("The wrong was done by a maester, who she says poisoned her husband.", "She accuses a maester.")
			}
		},
		{
			"wedding",
			new Twist[5]
			{
				T("The bride is weeping, and not from joy: she's marrying a man her father chose for his pigs.", "The bride is weeping."),
				T("The groom is a soldier home from the war with one arm, and the whole street has turned out.", "A soldier home from the war is marrying.", 0, 4),
				T("They've no septon - he didn't come - and they want a man of standing to say the words with them.", "Their septon never came."),
				T("It's a second wedding for a merry widow of sixty, and the jokes are filthy.", "A widow of sixty is marrying again."),
				T("A rival suitor is drunk at the back, and everyone is watching him.", "A rival suitor is drunk at the back.")
			}
		},
		{
			"fire",
			new Twist[4]
			{
				T("It's a bakery, and there's a child asleep in the loft above the ovens.", "A child is in the loft.", 0, 2),
				T("It's the stables - the horses are screaming.", "The stables are burning."),
				T("Someone set it, and the crowd thinks they know who; they want him more than water.", "Someone set it."),
				T("The wind is up and it's jumping roof to roof toward the sept.", "The wind is carrying it.", 0, 3)
			}
		},
		{
			"sick",
			new Twist[4]
			{
				T("It's a flux, from bad water in the poor quarter.", "A flux, from bad water."),
				T("The septa herself is sick and won't stop working.", "The septa herself is sick."),
				T("Many of them are soldiers' wives and children - their men are away at the war.", "Soldiers' families, their men at war."),
				T("A rich man's servant is trying to buy all the bread for his master's table.", "Someone is buying up all the bread.")
			}
		},
		{
			"lostchild",
			new Twist[4]
			{
				T("The child is a boy, and he says his mother told him to wait here yesterday.", "He says he's been waiting since yesterday."),
				T("The child is a little noble girl in a silk dress, and her nurse is nowhere.", "A little noble girl - and no nurse."),
				T("The mother is found quickly - drunk in a tavern - and the child doesn't want to go to her.", "The mother is in a tavern, drunk."),
				T("The child has a dog that won't let anyone near her.", "A dog guards her.")
			}
		},
		{
			"hanging",
			new Twist[4]
			{
				T("The boy is not fourteen but ten.", "He's ten years old."),
				T("The captain will take a fine - but it's more than the family could earn in a year.", "The captain names a fine no one can pay."),
				T("It isn't bread he stole but a knight's purse - the knight is here, and wants him dead.", "The knight he robbed is here, and wants him dead."),
				T("It is a girl, not a boy, and she spits at the captain.", "It's a girl, and she spits at the captain.")
			}
		},
		{
			"bear",
			new Twist[4]
			{
				T("The bear is old and half blind, and its keeper beats it to make it dance.", "Its keeper beats it to make it dance."),
				T("The bear breaks its chain halfway through and sits down among the crowd, looking pleased with itself.", "The bear breaks its chain.", 0, 3),
				T("The bear's keeper is a little girl who sings to it.", "A little girl sings to the bear."),
				T("Some lordling wants to buy the bear to bait it with dogs.", "Some lordling wants to bait it.")
			}
		},
		{
			"urchins",
			new Twist[4]
			{
				T("There are five of them, the smallest no higher than your belt.", "Five of them.", 2),
				T("Their leader is a girl of twelve with a knife and a mouth on her.", "Their leader is a girl with a knife."),
				T("They take the bread to an old woman in an alley who's been feeding them.", "They run to an old woman in an alley."),
				T("The baker beat one of them yesterday and the boy's arm is broken.", "One of them has a broken arm.")
			}
		},
		{
			"bread",
			new Twist[4]
			{
				T("A septon is in the middle of it, telling them the gods hate a hoarder.", "A septon is egging them on.", 1),
				T("It's women, mostly - mothers - and the watch is coming with spears.", "Mothers, mostly - and the watch is coming."),
				T("The merchant's grain is rotten anyway - he was selling it as good.", "The grain is rotten."),
				T("The lord of this place bought up the harvest to sell at war prices.", "The lord bought up the harvest.")
			}
		},
		{
			"singers",
			new Twist[4]
			{
				T("One of them is singing a song about you - badly, and wrongly.", "One of them is singing about you."),
				T("The other singer is a blind old man whom everyone loves.", "The other is a blind old man."),
				T("The song they're fighting over is a Dornish one and the crowd half doesn't understand it.", "They're singing in the Dornish way."),
				T("Their song is about the Sword of the Morning.", "Their song is about the Sword of the Morning.")
			}
		},
		{
			"funeral",
			new Twist[3]
			{
				T("The widow is pregnant.", "The widow is with child."),
				T("The smith's apprentice is the one carrying the bier alone at the front, too proud to ask for help.", "The apprentice carries the front alone."),
				T("There is no money for the Silent Sisters, so the family must wash him themselves.", "There's no money for the Silent Sisters.")
			}
		},
		{
			"cheated",
			new Twist[3]
			{
				T("The cheat is a household knight of the lord of this place.", "The cheat wears a lord's colours."),
				T("The coins are not clipped - they're forgeries, and there are many more of them in the market.", "They're forgeries."),
				T("The spice-seller is a woman of the Rhoyne, and people here treat her as a foreigner.", "They treat her as a foreigner.")
			}
		},
		{
			"horsefair",
			new Twist[4]
			{
				T("There's a sand steed among the horses - small, fast, and a fortune.", "There's a sand steed for sale."),
				T("The breeder's best stallion is lame, and he's hiding it.", "His best horse is lame - he's hiding it."),
				T("A knight is about to buy a horse you can see is broken-winded.", "A knight is about to be cheated."),
				T("A child is trying to sell an old plough-horse to feed her family.", "A child is selling a plough-horse.")
			}
		},
		{
			"sellswords",
			new Twist[4]
			{
				T("One of them is a woman, and the worst of the three.", "The worst of them is a woman."),
				T("There are four of them, and one of them wears the colours of a company you've heard of.", "There are four.", 1),
				T("The girl has a knife and has already cut one of them.", "She's already cut one of them."),
				T("They're Braavosi, and very polite about it, which is somehow worse.", "They're very polite about it.")
			}
		},
		{
			"septon",
			new Twist[4]
			{
				T("He names names - a lord of this town, a knight everyone knows.", "He names names."),
				T("He's right, and half the crowd knows it.", "Half the crowd agrees with him."),
				T("A lord's men are pushing through to drag him off.", "A lord's men are coming for him."),
				T("He knows who you are, and asks you directly what your vows are worth.", "He asks you what your vows are worth.")
			}
		},
		{
			"maester",
			new Twist[3]
			{
				T("The healer is right; the maester is too proud to say so.", "The maester is too proud."),
				T("The boy is the son of the lord's steward.", "The boy is the steward's son."),
				T("The boy is getting worse while they argue.", "The boy is getting worse.")
			}
		},
		{
			"horse",
			new Twist[3]
			{
				T("It's a destrier in full barding, and it's heading for the market.", "A destrier in full barding."),
				T("It's a mare in foal, and the groom is crying.", "A mare in foal."),
				T("It's a lord's palfrey, ridden off by a boy who can't stop it.", "A boy is clinging to its neck.")
			}
		},
		{
			"alms",
			new Twist[3]
			{
				T("Among the beggars is a man who was a knight once.", "One of them was a knight once."),
				T("A lady's servant is handing out bread only to those who'll kneel.", "Bread only for those who kneel."),
				T("There are children at the gate with no one at all.", "There are children with no one.", 0, 2)
			}
		},
		{
			"widow",
			new Twist[3]
			{
				T("The sword is a good one - better than it should be. Her husband took it from someone.", "The sword is too good for a hedge knight."),
				T("She has her husband's horse too, and it won't let anyone else ride it.", "She has his horse too."),
				T("Her eldest son wants to keep the sword and become a knight himself.", "Her son wants the sword.")
			}
		},
		{
			"dice",
			new Twist[3]
			{
				T("One of them is cheating, and you see it.", "One of them is cheating."),
				T("They're playing for a girl's ribbon, and the girl is watching furious.", "They're playing for a girl's ribbon."),
				T("You win - and keep winning - and the mood turns.", "Luck is on your side - too much.")
			}
		},
		{
			"outlaws",
			new Twist[5]
			{
				T("The outlaws are boys, half-starved, with one rusty sword among them.", "They're boys, half-starved.", -2),
				T("One of the outlaws is wearing a knight's white enamelled helm - stolen, surely.", "One of them wears a knight's helm."),
				T("They're led by a woman who shouts orders like a sergeant.", "A woman leads them."),
				T("There are more of them than it seemed - two come out of the trees.", "More of them come out of the trees.", 2),
				T("The farmer is fighting back with a pitchfork and his wife with a pot.", "The farmer's fighting back.")
			}
		},
		{
			"wounded",
			new Twist[4]
			{
				T("He's no robbed traveller - he's one of the outlaws, left behind by his own.", "He may not be what he says."),
				T("He's a raven-keeper's boy and has a letter he must deliver.", "He has a letter he must deliver."),
				T("He's dying, and wants a knight to hear his confession because there's no septon.", "He wants someone to hear his last words."),
				T("He was beaten by a lord's men, and he says which lord.", "He says a lord's men did it.")
			}
		},
		{
			"pilgrims",
			new Twist[4]
			{
				T("They're bound for the Starry Sept in Oldtown, with an old woman who won't live to get there.", "Bound for Oldtown."),
				T("Their septon is drunk.", "Their septon is drunk."),
				T("They've a holy relic with them - a finger bone of a saint - and they're terrified of losing it.", "They carry a relic."),
				T("They are followers of a barefoot preacher, and they look at swords with fear.", "They fear the sword.")
			}
		},
		{
			"cart",
			new Twist[4]
			{
				T("It's an old woman with a cart of cabbages, and she's cursing in a way you've never heard.", "An old woman, cursing magnificently."),
				T("The cart is full of wine, and the carter is very generous with it.", "A cart of wine."),
				T("The cart is carrying a coffin.", "The cart carries a coffin."),
				T("The merchant swears his rival sabotaged the wheel.", "He swears someone broke the wheel.")
			}
		},
		{
			"deserters",
			new Twist[4]
			{
				T("One of the deserters is a boy younger than you, who looks like he wants to go home.", "One of them is a boy."),
				T("They wear the colours of a lord you know.", "They wear colours you know."),
				T("There are only three, and one is wounded.", "Only three, one wounded.", -1),
				T("They've already killed the crofter's dog and the crofter's wife is screaming.", "They've already killed the dog.")
			}
		},
		{
			"procession",
			new Twist[3]
			{
				T("Among the dead is a knight in his armour.", "A knight among the dead."),
				T("One of the dead is a child.", "One of the dead is a child."),
				T("The septon asks for a name to say over them, and doesn't know any.", "No one knows their names.")
			}
		},
		{
			"lostboys",
			new Twist[3]
			{
				T("The goats have gone into a lord's orchard.", "The goats are in a lord's orchard."),
				T("One of the goats has fallen down a gully and is bleating.", "One has fallen down a gully."),
				T("The boys swear a wolf took them, though there are no wolves here.", "They swear a wolf took them.")
			}
		},
		{
			"satchel",
			new Twist[4]
			{
				T("The seal is a Martell sun and spear.", "A sun and spear on the seal."),
				T("The seal has been broken already.", "The seal's been broken."),
				T("The rider is in the ditch, alive, and begging you not to read it.", "The rider's alive in the ditch."),
				T("The satchel holds gold, and no letter at all.", "There's gold in it.")
			}
		},
		{
			"toll",
			new Twist[4]
			{
				T("The toll-men are boys in borrowed mail, and terrified of you.", "Boys in borrowed mail."),
				T("The landed knight himself is there, and he's very drunk.", "The landed knight himself is there, drunk."),
				T("They let rich men through free and make the smallfolk pay double.", "Only the smallfolk pay."),
				T("A family ahead of you can't pay and they're taking the family's cow.", "They're taking a family's cow.")
			}
		},
		{
			"refugees",
			new Twist[3]
			{
				T("They're fleeing your own side's soldiers, not the enemy's.", "They're fleeing your own side."),
				T("An old man among them is carrying his wife on his back.", "An old man carries his wife."),
				T("A girl among them is a lord's bastard, and others whisper about her.", "They whisper about a girl among them.")
			}
		},
		{
			"crossroads",
			new Twist[3]
			{
				T("One of the two hedge knights is very old and the other very young.", "One's old, one's young."),
				T("They're brothers, who haven't spoken in ten years.", "They're brothers."),
				T("They ask you to judge who has the right of way.", "They ask you to judge.")
			}
		},
		{
			"caravan",
			new Twist[3]
			{
				T("The caravan carries Myrish lace and the master is terrified of thieves.", "Myrish lace - a fortune."),
				T("The caravan master is a woman and the guards ran because she wouldn't pay them.", "The guards ran - she wouldn't pay."),
				T("They're carrying slaves bound for Lys, and pretending they're servants.", "Some of the 'servants' are chained.")
			}
		},
		{
			"grave",
			new Twist[3]
			{
				T("The dead knight was famous once - you know the name.", "You know the dead man's name."),
				T("The squire is a girl dressed as a boy.", "The squire is a girl."),
				T("The squire wants to go on alone and finish his knight's vow.", "He means to finish his knight's vow.")
			}
		},
		{
			"fruit",
			new Twist[3]
			{
				T("One of the children is lame and the others are protecting her.", "One of them is lame."),
				T("Their father is watching from the trees with a bow.", "Their father watches from the trees."),
				T("The fruit is stolen from a lord's orchard, and they're proud of it.", "The fruit is stolen.")
			}
		},
		{
			"storm",
			new Twist[3]
			{
				T("The crofter's wife is giving birth in the next room.", "There's a birth in the next room."),
				T("Another traveller is sheltering there - a man who goes quiet when he sees your sword.", "Another traveller goes quiet when he sees you."),
				T("The roof leaks everywhere and the crofter is too proud to say so.", "The roof leaks everywhere.")
			}
		},
		{
			"poachers",
			new Twist[3]
			{
				T("The poachers are a father and his son.", "A father and his son."),
				T("The deer was killed on common land and the forester is lying.", "The forester's lying."),
				T("The forester is a cruel man the whole valley hates.", "The valley hates the forester.")
			}
		},
		{
			"wedding_road",
			new Twist[3]
			{
				T("The bride's father wants the young sword to dance with the bride for luck.", "They want you to dance with the bride."),
				T("A brawl is starting at the back between the two families.", "A brawl is starting at the back."),
				T("The ale is very strong, and everyone is very drunk.", "The ale is very strong.")
			}
		},
		{
			"riverford",
			new Twist[3]
			{
				T("The old woman refuses to leave her goats.", "She won't leave her goats."),
				T("A child is with her.", "A child is with her."),
				T("The water is rising fast.", "The water's rising fast.")
			}
		}
	};

	private static readonly Twist[] TownMoments = new Twist[8]
	{
		T("It is market day and the square is packed shoulder to shoulder.", null, 0, 4),
		T("Rain is coming down hard and the square is half empty.", null, 0, -3),
		T("It is evening and the lamplighters are going about."),
		T("A lord's household knight watches from a balcony and does nothing."),
		T("A septon has stopped to watch, frowning."),
		T("It is noon and the heat is crushing; tempers are short."),
		T("Bells are ringing for a holy day, and everyone is in their best.", null, 0, 2),
		T("The town is full of soldiers passing through to the war.", null, 0, 1)
	};

	private static readonly Twist[] RoadMoments = new Twist[6]
	{
		T("Dusk is falling and the shadows are long."),
		T("A light rain is falling and the road is mud."),
		T("It is early morning, mist still on the fields."),
		T("The heat lies on the road like a weight; the horses are lathered."),
		T("Crows are already circling overhead."),
		T("Wind is blowing dust down the road in sheets.")
	};

	private static readonly string[] Again = new string[4] { "Again - ", "Not for the first time: ", "You've seen this before - ", "Here too: " };

	public override string Name => "radiant";

	public static Radiant I => WkBehavior.Get<Radiant>();

	internal static double Now => CampaignTime.Now.ToHours;

	internal bool SummonsActive => _rKind == "summons" && Now < _rDeadline;

	internal bool Renowned => Ported._isKnight || Ported._deeds >= Cfg.S.RadiantRenownDeeds;

	public override void Hourly()
	{
		RadiantHourly();
	}

	public override void Session(CampaignGameStarter st)
	{
		Aii.OnReady.Add(RegisterRadiantActions);
	}

	public override string Notes(Hero h)
	{
		return RadiantNotes(h.StringId);
	}

	public override void OnMission(Mission m)
	{
		RadScene current = RadScene.Current;
		if (current == null || current.Staged)
		{
			return;
		}
		m.AddMissionBehavior(new RadiantLogic());
		if (current.Mech == "bout")
		{
			Hero hero = W.H(current.ChallengerId);
			if (hero != null && m.GetMissionBehavior<SparLogic>() == null)
			{
				m.AddMissionBehavior(new SparLogic(hero));
			}
		}
	}

	public override object SaveState()
	{
		RadiantState radiantState = new RadiantState();
		radiantState._rKind = _rKind;
		radiantState._rHero = _rHero;
		radiantState._rTown = _rTown;
		radiantState._rTask = _rTask;
		radiantState._rDetail = _rDetail;
		radiantState._rTargetHero = _rTargetHero;
		radiantState._rTargetTown = _rTargetTown;
		radiantState._rTargetName = _rTargetName;
		radiantState._rReward = _rReward;
		radiantState._rStage = _rStage;
		radiantState._rMade = _rMade;
		radiantState._rDeadline = _rDeadline;
		radiantState._rLast = _rLast;
		radiantState._rLastSummons = _rLastSummons;
		radiantState._rSeen = _rSeen;
		return radiantState;
	}

	public override void LoadState(string json)
	{
		if (!string.IsNullOrEmpty(json))
		{
			RadiantState radiantState = WkSystem.FromJson<RadiantState>(json);
			_rKind = radiantState._rKind ?? string.Empty;
			_rSeen = radiantState._rSeen ?? new List<string>();
			_rHero = radiantState._rHero ?? string.Empty;
			_rTown = radiantState._rTown ?? string.Empty;
			_rTask = radiantState._rTask ?? string.Empty;
			_rDetail = radiantState._rDetail ?? string.Empty;
			_rTargetHero = radiantState._rTargetHero ?? string.Empty;
			_rTargetTown = radiantState._rTargetTown ?? string.Empty;
			_rTargetName = radiantState._rTargetName ?? string.Empty;
			_rReward = radiantState._rReward;
			_rStage = radiantState._rStage;
			_rMade = radiantState._rMade;
			_rDeadline = radiantState._rDeadline;
			_rLast = radiantState._rLast;
			_rLastSummons = radiantState._rLastSummons;
		}
	}

	internal static Hero RH(string id)
	{
		return (!string.IsNullOrEmpty(id)) ? Hero.FindFirst((Hero h) => h.StringId == id) : null;
	}

	internal static Settlement S(string id)
	{
		return (!string.IsNullOrEmpty(id)) ? Settlement.Find(id) : null;
	}

	internal void ClearSummons()
	{
		_rKind = (_rHero = (_rTown = (_rTask = (_rDetail = (_rTargetHero = (_rTargetTown = (_rTargetName = string.Empty)))))));
		_rStage = 0;
		_rReward = 0;
	}

	internal void RadiantHourly()
	{
		if (!Cfg.S.RadiantEvents)
		{
			return;
		}
		if (_rKind == "summons")
		{
			if (Now >= _rDeadline)
			{
				Hero hero = RH(_rHero);
				Cfg.Log("Radiant: " + ((_rStage != 0) ? "the task lapsed" : "the summons lapsed") + ".");
				if (hero != null && _rStage == 1)
				{
					try
					{
						ChangeRelationAction.ApplyPlayerRelation(hero, -2);
					}
					catch
					{
					}
					World.Remember(string.Concat(Hero.MainHero.Name, " never saw to what ", hero.Name, " asked of them."), new Hero[1] { hero });
				}
				ClearSummons();
			}
			else if (_rStage == 1 && _rTask == "message")
			{
				CheckMessage();
			}
		}
		if (RadScene.Current != null && !RadScene.Current.Staged && Mission.Current == null)
		{
			RadScene.Current = null;
		}
		if (Mission.Current != null || RadScene.Current != null)
		{
			return;
		}
		if (_rLast <= 0.0)
		{
			_rLast = Now;
		}
		else
		{
			if (Now - _rLast < (double)Cfg.S.RadiantEveryHours)
			{
				return;
			}
			if (MBRandom.RandomFloat > Cfg.S.RadiantChance)
			{
				_rLast = Now - (double)Cfg.S.RadiantEveryHours * 0.5;
				return;
			}
			MobileParty mainParty = MobileParty.MainParty;
			if (mainParty == null || mainParty.MapEvent != null)
			{
				return;
			}
			try
			{
				GameState activeState = Game.Current.GameStateManager.ActiveState;
				if (activeState == null || activeState.GetType().Name != "MapState")
				{
					return;
				}
			}
			catch
			{
				return;
			}
			if (Campaign.Current.ConversationManager != null && Campaign.Current.ConversationManager.IsConversationInProgress)
			{
				return;
			}
			Settlement currentSettlement = Settlement.CurrentSettlement;
			List<Tuple<string, float>> list = new List<Tuple<string, float>>();
			if (currentSettlement != null && currentSettlement.IsTown && Cfg.S.RadiantTown)
			{
				list.Add(Tuple.Create("town", 3f));
			}
			if (currentSettlement != null && currentSettlement.IsTown && Cfg.S.PeopleOfTheRoad && People.I.Acquaintances().Count() < Cfg.S.AcqMax)
			{
				list.Add(Tuple.Create("tavern", 2f));
			}
			if (currentSettlement == null)
			{
				bool flag = mainParty.IsMoving || (RotEnlist.IsEnlisted && RotEnlist.EnlistedHero != null && RotEnlist.EnlistedHero.PartyBelongedTo != null && RotEnlist.EnlistedHero.PartyBelongedTo.IsMoving);
				if (flag && Cfg.S.RadiantRoad && Drills.Available && Drills.CanStart() == null)
				{
					list.Add(Tuple.Create("road", 2f));
				}
				if (flag && Cfg.S.PeopleOfTheRoad && Drills.Available && Drills.CanStart() == null && People.I.Acquaintances().Count() < Cfg.S.AcqMax)
				{
					list.Add(Tuple.Create("meet", 4f));
				}
				if (Cfg.S.RadiantSummons && !SummonsActive && FreeToRide() && Now - _rLastSummons >= (double)Cfg.S.RadiantSummonsGapDays * 24.0)
				{
					list.Add(Tuple.Create("summons", 1f));
				}
				if (Cfg.S.RadiantRenown && Renowned && Drills.Available && Drills.CanStart() == null)
				{
					list.Add(Tuple.Create("challenge", 1f));
				}
			}
			if (list.Count == 0)
			{
				return;
			}
			float num = list.Sum((Tuple<string, float> o) => o.Item2);
			float num2 = MBRandom.RandomFloat * num;
			string item = list[0].Item1;
			foreach (Tuple<string, float> item2 in list)
			{
				if ((num2 -= item2.Item2) <= 0f)
				{
					item = item2.Item1;
					break;
				}
			}
			_rLast = Now;
			Cfg.Log("Radiant: " + item);
			try
			{
				switch (item)
				{
				case "town":
					OfferTown(currentSettlement);
					break;
				case "road":
					OfferRoad();
					break;
				case "meet":
					People.I.OfferMeet(tavern: false);
					break;
				case "tavern":
					People.I.OfferMeet(tavern: true);
					break;
				case "summons":
					SendSummons();
					break;
				case "challenge":
					OfferChallenge();
					break;
				}
			}
			catch (Exception ex)
			{
				Cfg.Log("radiant " + item + ": " + ex);
			}
		}
	}

	internal void OfferTown(Settlement town)
	{
		RadType radType = PickEvent(TownEvents, (RadType x) => x.Mech != "fight");
		if (radType == null)
		{
			return;
		}
		Life.I.Used("rad_" + radType.Type);
		Hero hero = PickNotable(town, radType.Voice);
		RadScene e = new RadScene
		{
			Type = radType.Type,
			Hook = radType.Hook,
			Mech = radType.Mech,
			Culprits = radType.Culprits,
			Crowd = radType.Crowd,
			CrowdKind = radType.CrowdKind,
			CulpritKind = radType.CulpritKind,
			DoneText = radType.Done,
			Tip = radType.Tip,
			Relief = radType.Relief,
			NoDeed = radType.NoDeed,
			Town = town,
			Where = "center",
			VoiceId = hero?.StringId,
			Situation = string.Concat(radType.Situation, " This is happening in ", town.Name, ", right now, and ", Hero.MainHero.Name, " is close by.")
		};
		try
		{
			Vary(radType, e, town, town.Name.ToString());
		}
		catch (Exception ex)
		{
			Cfg.Log("radiant vary: " + ex.Message);
		}
		Later.Run(delegate
		{
			Pace.Inquiry(new InquiryData(town.Name.ToString(), e.Hook + "\n\nGo and see?", isAffirmativeOptionShown: true, isNegativeOptionShown: true, "Go", "Leave it", delegate
			{
				RadScene.Current = e;
				Later.Run(delegate
				{
					OpenTownPart("center");
				});
			}, null, string.Empty), pause: true);
		});
	}

	internal static Hero PickNotable(Settlement s, string pref)
	{
		List<Hero> list = s.Notables.Where((Hero h) => h != null && h.IsAlive && !h.IsPrisoner).ToList();
		if (list.Count == 0)
		{
			return null;
		}
		Func<Hero, bool> predicate = (Hero h) => true;
		switch (pref)
		{
		case "merchant":
			predicate = (Hero h) => h.IsMerchant;
			break;
		case "gang":
			predicate = (Hero h) => h.IsGangLeader;
			break;
		case "artisan":
			predicate = (Hero h) => h.IsArtisan;
			break;
		}
		List<Hero> list2 = list.Where(predicate).ToList();
		if (list2.Count == 0)
		{
			list2 = list;
		}
		return list2[MBRandom.RandomInt(list2.Count)];
	}

	internal static void OpenTownPart(string loc)
	{
		try
		{
			if (Cfg.S.SquireTownGuard)
			{
				SquireTown.Repair("radiant");
			}
			MethodInfo methodInfo = AccessTools.Method(typeof(PlayerTownVisitCampaignBehavior), "OpenMissionWithSettingPreviousLocation");
			methodInfo.Invoke(null, new object[2] { "center", loc });
		}
		catch (Exception ex)
		{
			Cfg.Log("radiant scene: " + ex.Message);
			RadScene.Current = null;
		}
	}

	internal void OfferRoad()
	{
		Hero voice = RoadVoice();
		RadType radType = PickEvent(RoadEvents, (RadType x) => (!x.Outlaws || Life.I.Cool("road_outlaws", (double)Cfg.S.RoadOutlawGapDays * 24.0)) && (x.Mech != "talk" || voice != null));
		if (radType == null)
		{
			return;
		}
		Life.I.Used("rad_" + radType.Type);
		if (radType.Outlaws)
		{
			Life.I.Used("road_outlaws");
		}
		RadScene e = new RadScene
		{
			Type = radType.Type,
			Hook = radType.Hook,
			Mech = radType.Mech,
			Culprits = radType.Culprits,
			Crowd = radType.Crowd,
			CrowdKind = radType.CrowdKind,
			CulpritKind = radType.CulpritKind,
			RoadCol = true,
			DoneText = radType.Done,
			Tip = radType.Tip,
			Relief = radType.Relief,
			NoDeed = radType.NoDeed,
			VoiceId = ((voice == null) ? null : voice.StringId),
			Situation = radType.Situation
		};
		try
		{
			Settlement settlement = People.NearestTown(MobileParty.MainParty.GetPosition2D);
			Vary(radType, e, null, (settlement == null) ? string.Empty : settlement.Name.ToString());
		}
		catch (Exception ex)
		{
			Cfg.Log("radiant vary: " + ex.Message);
		}
		Later.Run(delegate
		{
			Pace.Inquiry(new InquiryData("On the road", e.Hook + "\n\nStop and see to it?", isAffirmativeOptionShown: true, isNegativeOptionShown: true, "Stop", "Ride on", delegate
			{
				RadScene.Current = e;
				Later.Run(delegate
				{
					try
					{
						Drills.StartMarch();
					}
					catch (Exception ex2)
					{
						Cfg.Log("radiant road: " + ex2.Message);
						RadScene.Current = null;
					}
				});
			}, null, string.Empty), pause: true);
		});
	}

	internal static Hero RoadVoice()
	{
		if (RotEnlist.IsEnlisted && RotEnlist.EnlistedHero != null)
		{
			return RotEnlist.EnlistedHero;
		}
		List<Hero> list = (from x in MobileParty.MainParty.MemberRoster.GetTroopRoster()
			where x.Character != null && x.Character.IsHero && x.Character.HeroObject != Hero.MainHero
			select x.Character.HeroObject into h
			where h?.IsAlive ?? false
			select h).ToList();
		return (list.Count <= 0) ? null : list[MBRandom.RandomInt(list.Count)];
	}

	internal void OfferChallenge()
	{
		Hero me = Hero.MainHero;
		Hero c = (from h in Hero.AllAliveHeroes
			where h != me && !h.IsPrisoner && h.IsActive && !h.IsChild && h.CharacterObject != null && !h.IsFemale && (h.IsLord || h.IsWanderer) && Ported.KnightPublic(h) && h.PartyBelongedTo == null && h.Clan != Clan.PlayerClan && (h.MapFaction == null || !FactionManager.IsAtWarAgainstFaction(h.MapFaction, Clan.PlayerClan.MapFaction)) && h.GetRelationWithPlayer() > -20f && !Ported.IsMentor(h)
			select h into _
			orderby MBRandom.RandomFloat
			select _).FirstOrDefault() ?? ((!Cfg.S.Acquaintances) ? null : People.I.MakeAcquaintance("knight", null, "he rode up to their company to challenge them, having heard of their deeds", -1, force: true)) ?? (from h in Hero.AllAliveHeroes
			where h != me && h.IsActive && !h.IsChild && !h.IsFemale && h.IsWanderer && h.Clan != Clan.PlayerClan && h.PartyBelongedTo == null
			select h into _
			orderby MBRandom.RandomFloat
			select _).FirstOrDefault();
		if (c == null)
		{
			Cfg.Log("Radiant: no challenger found.");
			return;
		}
		RadScene e = new RadScene
		{
			Type = "challenge",
			Mech = "bout",
			RoadCol = true,
			VoiceId = c.StringId,
			ChallengerId = c.StringId,
			Crowd = 0,
			Hook = string.Concat(c.Name, " rides up to your company and calls for you by name. He has heard of your deeds and means to see if they are true."),
			Situation = string.Concat("You have ridden out to find ", me.Name, ", whose name you keep hearing (", RenownLine(), "). You challenge them to a bout of arms - to first yield, no killing - to see if the stories are true. Speak to them as you are: proud, courteous, mocking or curious.")
		};
		Later.Run(delegate
		{
			Pace.Inquiry(new InquiryData("A challenge", e.Hook + "\n\nAccept a bout (to yield, not to the death)?", isAffirmativeOptionShown: true, isNegativeOptionShown: true, "Accept", "Decline", delegate
			{
				RadScene.Current = e;
				Later.Run(delegate
				{
					try
					{
						Drills.StartMarch();
					}
					catch (Exception ex)
					{
						Cfg.Log("radiant bout: " + ex.Message);
						RadScene.Current = null;
					}
				});
			}, delegate
			{
				World.Remember(string.Concat(me.Name, " declined a challenge from ", c.Name, "."), new Hero[1] { c });
				try
				{
					ChangeRelationAction.ApplyPlayerRelation(c, -1);
				}
				catch
				{
				}
				World.I.Tell("refused a challenge from " + c.Name, -1);
			}, string.Empty), pause: true);
		});
	}

	internal void BoutOver(Hero c, bool won, int landed, int taken)
	{
		Hero mainHero = Hero.MainHero;
		Cfg.Log(string.Concat("Radiant bout with ", c.Name, ": ", (!won) ? "lost" : "won", " (", landed, "/", taken, ")"));
		if (won)
		{
			Ported.AddDeeds(Cfg.S.RadiantBoutDeeds, string.Concat("beat ", c.Name, " in a bout of arms"));
			try
			{
				GainRenownAction.Apply(mainHero, Cfg.S.RadiantBoutRenown);
			}
			catch
			{
			}
			World.Remember(string.Concat(mainHero.Name, " beat ", c.Name, " in a bout of arms on the road."), new Hero[1] { c });
			AII.Publish("A challenge answered", string.Concat(c.Name, " rode out to try ", mainHero.Name, " in a bout of arms and was beaten."), new Hero[2] { c, mainHero }, null, Cfg.S.TaleLocalReach);
		}
		else
		{
			World.Remember(string.Concat(c.Name, " beat ", mainHero.Name, " in a bout of arms on the road."), new Hero[1] { c });
		}
		if (World.I.Nemesis != null && c == World.I.Nemesis)
		{
			World.I.NemesisBoutOver(c, won);
		}
		else
		{
			World.I.Tell((!won) ? string.Concat("was put in the dirt by ", c.Name, " in a bout of arms") : string.Concat("beat ", c.Name, " in a bout of arms"), won ? 1 : (-1));
		}
		try
		{
			ChangeRelationAction.ApplyPlayerRelation(c, (!won) ? 2 : 3);
		}
		catch
		{
		}
		if (Cfg.S.LifeEvents)
		{
			Life.I.Stress((!won) ? (-2) : (-6));
		}
		int num = landed * Cfg.S.SparXpPerBlow * ((!won) ? 1 : 2);
		if (num > 0)
		{
			mainHero.AddSkillXp(DefaultSkills.OneHanded, num);
			Cfg.Say("One Handed +" + num + " xp from the bout.");
		}
	}

	internal string RenownLine()
	{
		List<string> list = new List<string>();
		if (Ported._isKnight)
		{
			list.Add("a knight" + ((!string.IsNullOrEmpty(Ported._knightedBy)) ? (", dubbed by " + Ported._knightedBy) : string.Empty));
		}
		if (Ported._deeds > 0)
		{
			list.Add(Ported._deeds + " deeds to their name");
		}
		if (Ported._tourneyWins > 0)
		{
			list.Add(Ported._tourneyWins + " tourney" + ((Ported._tourneyWins <= 1) ? string.Empty : "s") + " won");
		}
		if (Ported._fieldValor)
		{
			list.Add("valor shown in battle");
		}
		return (list.Count <= 0) ? "a young sword of some promise" : string.Join(", ", list);
	}

	internal static bool FreeToRide()
	{
		try
		{
			MobileParty mainParty = MobileParty.MainParty;
			if (mainParty == null || !mainParty.IsActive || RotEnlist.IsEnlisted)
			{
				return false;
			}
			if (mainParty.AttachedTo != null)
			{
				return false;
			}
			if (mainParty.Army != null && mainParty.Army.LeaderParty != mainParty)
			{
				return false;
			}
			if (Follow.I != null && Follow.I.WithHim)
			{
				return false;
			}
			return true;
		}
		catch
		{
			return false;
		}
	}

	private static int SummonsDays(Settlement s)
	{
		int num = Math.Max(2, Cfg.S.RadiantSummonsDays);
		try
		{
			MobileParty mainParty = MobileParty.MainParty;
			float num2 = s.GetPosition2D.Distance(mainParty.GetPosition2D);
			float num3 = Math.Max(0.5f, mainParty.Speed);
			double num4 = (double)(num2 / num3) / 24.0;
			return Math.Max(num, (int)Math.Ceiling(num4 * 2.0 + 1.0));
		}
		catch
		{
			return num;
		}
	}

	internal void SendSummons()
	{
		Hero me = Hero.MainHero;
		Vec2 at = MobileParty.MainParty.GetPosition2D;
		List<Hero> list = (from h in Hero.AllAliveHeroes
			where h.IsLord && h.IsActive && !h.IsChild && h.Clan != null && h.Clan != Clan.PlayerClan && !h.IsPrisoner && h.CurrentSettlement != null && (h.CurrentSettlement.IsTown || h.CurrentSettlement.IsCastle) && h.GetRelationWithPlayer() >= 0f && (h.MapFaction == null || !FactionManager.IsAtWarAgainstFaction(h.MapFaction, Clan.PlayerClan.MapFaction)) && h.CurrentSettlement.GetPosition2D.Distance(at) < Cfg.S.RadiantSummonsRange
			orderby h.GetRelationWithPlayer() + MBRandom.RandomFloat * 20f descending
			select h).Take(5).ToList();
		if (list.Count == 0)
		{
			Cfg.Log("Radiant: no lord to send for you.");
			return;
		}
		Hero i = list[MBRandom.RandomInt(list.Count)];
		Settlement s = i.CurrentSettlement;
		ClearSummons();
		int days = SummonsDays(s);
		_rKind = "summons";
		_rHero = i.StringId;
		_rTown = s.StringId;
		_rStage = 0;
		_rMade = Now;
		_rLastSummons = Now;
		_rDeadline = Now + (double)(days * 24);
		string colors = i.Clan.Name.ToString();
		bool flag = Rewards.SquiresKnight() != null || (!Ported._isKnight && Cfg.S.SquireAsksFitSquires);
		string ask = ((!flag) ? "there's a service a knight might do" : "there's a letter that wants carrying, and a squire's legs are younger than a knight's");
		Cfg.Log(string.Concat("Radiant summons: ", i.Name, " at ", s.Name, " (", days, " days", (!flag) ? string.Empty : ", a squire's errand", ")"));
		Later.Run(delegate
		{
			Pace.Inquiry(new InquiryData("A rider", string.Concat("A rider in the colours of ", colors, " finds your company and asks for ", me.Name, " by name.\n\n\"", i.Name, " asks that you come to ", s.Name, " - ", ask, ". My lord will tell you himself.\"\n\nGo to ", s.Name, " and speak with ", i.Name, " within ", days, " days."), isAffirmativeOptionShown: true, isNegativeOptionShown: false, "I'll come", null, null, null, string.Empty), pause: true);
		});
	}

	internal void AssignTask(string speakerId, string task, string target, string recipient, string details, int reward)
	{
		if (!SummonsActive || _rStage != 0 || speakerId != _rHero)
		{
			return;
		}
		Hero g = RH(_rHero);
		if (g == null)
		{
			return;
		}
		task = (task ?? string.Empty).Trim().ToLowerInvariant();
		bool flag = !Ported._isKnight && Cfg.S.SquireAsksFitSquires;
		if (flag && !task.Contains("message") && !task.Contains("letter"))
		{
			Cfg.Log("Radiant task: " + task + " asked of a squire - made a message.");
			task = "message";
		}
		reward = Math.Max(0, Math.Min(Cfg.S.RadiantMaxReward, (reward <= 0) ? ((!flag) ? 400 : 150) : ((!flag) ? reward : Math.Min(reward, 400))));
		_rDetail = (details ?? string.Empty).Trim();
		_rReward = reward;
		if (task.Contains("outlaw") || task.Contains("bandit") || task.Contains("hunt"))
		{
			Cfg.Log("Radiant task (outlaws) from " + g.Name);
			ClearSummons();
			Rewards.I.OfferErrand(g, string.Concat(g.Name, " has asked it of you himself."), asked: true);
			return;
		}
		if (task.Contains("message") || task.Contains("letter"))
		{
			Settlement settlement = FindPlace(target, villages: false);
			Hero hero = FindPerson(recipient, settlement);
			if (settlement == null && hero != null)
			{
				settlement = hero.CurrentSettlement ?? hero.HomeSettlement;
			}
			if (settlement == null && flag)
			{
				Hero hero2 = ((g.Clan == null || g.Clan.Kingdom == null) ? null : g.Clan.Kingdom.Leader);
				hero = hero ?? ((hero2 == null || hero2 == g) ? null : hero2);
				settlement = ((hero == null) ? (from x in Settlement.All
					where (x.IsTown || x.IsCastle) && x.OwnerClan != g.Clan && x.MapFaction == g.MapFaction
					orderby x.GetPosition2D.DistanceSquared((g.CurrentSettlement ?? x).GetPosition2D)
					select x).FirstOrDefault() : (hero.CurrentSettlement ?? hero.HomeSettlement));
			}
			if (settlement == null)
			{
				Cfg.Log("Radiant: message destination not found (" + target + ").");
				return;
			}
			_rTask = "message";
			_rTargetTown = settlement.StringId;
			_rTargetHero = ((hero == null) ? string.Empty : hero.StringId);
			_rTargetName = ((hero == null) ? (recipient ?? string.Empty) : hero.Name.ToString());
		}
		else
		{
			Settlement settlement2 = FindPlace(target, villages: true);
			if (settlement2 == null || !settlement2.IsVillage)
			{
				settlement2 = (from x in g.Clan.Settlements
					where x.IsVillage
					select x into _
					orderby MBRandom.RandomFloat
					select _).FirstOrDefault() ?? (from x in Settlement.All
					where x.IsVillage
					orderby x.GetPosition2D.DistanceSquared((g.CurrentSettlement ?? g.HomeSettlement ?? x).GetPosition2D)
					select x).FirstOrDefault();
			}
			if (settlement2 == null)
			{
				return;
			}
			Hero hero3 = settlement2.Notables.FirstOrDefault((Hero h) => h.IsHeadman) ?? settlement2.Notables.FirstOrDefault();
			_rTask = "dispute";
			_rTargetTown = settlement2.StringId;
			_rTargetHero = ((hero3 == null) ? string.Empty : hero3.StringId);
			_rTargetName = ((hero3 == null) ? "the headman" : hero3.Name.ToString());
		}
		_rStage = 1;
		_rDeadline = Now + (double)(Cfg.S.RadiantTaskDays * 24);
		Settlement settlement3 = S(_rTargetTown);
		Cfg.Log(string.Concat("Radiant task (", _rTask, ") from ", g.Name, ": ", (settlement3 == null) ? "?" : settlement3.Name.ToString(), ", ", _rTargetName, ", ", reward, "g - ", _rDetail));
		Cfg.Say(((!(_rTask == "message")) ? "Settle the dispute at " : string.Concat("Carry ", g.Name, "'s message to ", (_rTargetName.Length <= 0) ? string.Empty : (_rTargetName + " at "))) + ((settlement3 == null) ? "?" : settlement3.Name.ToString()) + " within " + Cfg.S.RadiantTaskDays + " days.");
		World.Remember(string.Concat(g.Name, " asked ", Hero.MainHero.Name, ": ", (_rDetail.Length <= 0) ? _rTask : _rDetail), new Hero[1] { g });
	}

	internal void CheckMessage()
	{
		Settlement settlement = S(_rTargetTown);
		if (settlement != null && MobileParty.MainParty.CurrentSettlement == settlement)
		{
			Hero hero = RH(_rHero);
			Hero hero2 = RH(_rTargetHero);
			string text = "You deliver " + ((hero == null) ? "the" : string.Concat(hero.Name, "'s")) + " message" + ((hero2 == null) ? (" at " + settlement.Name) : string.Concat(" into ", hero2.Name, "'s own hands")) + ".";
			Cfg.Log("Radiant: message delivered at " + settlement.Name);
			if (hero2 != null)
			{
				World.Remember(string.Concat(Hero.MainHero.Name, " brought ", hero2.Name, " a message from ", (hero == null) ? "a lord" : hero.Name.ToString(), (_rDetail.Length <= 0) ? "." : (": " + _rDetail)), new Hero[1] { hero2 });
			}
			CompleteTask(ok: true, text);
		}
	}

	internal void CompleteTask(bool ok, string text)
	{
		Hero g = RH(_rHero);
		int reward = _rReward;
		if (ok)
		{
			if (g != null && reward > 0)
			{
				try
				{
					GiveGoldAction.ApplyBetweenCharacters((g.Gold < reward) ? null : g, Hero.MainHero, reward);
				}
				catch
				{
					Hero.MainHero.ChangeHeroGold(reward);
				}
			}
			if (g != null)
			{
				try
				{
					ChangeRelationAction.ApplyPlayerRelation(g, Cfg.S.RadiantRelation);
				}
				catch
				{
				}
			}
			Ported.AddDeeds(1, "a service for " + ((g == null) ? "a lord" : g.Name.ToString()));
			if (g != null)
			{
				World.Remember(string.Concat(Hero.MainHero.Name, " did what ", g.Name, " asked", (_rDetail.Length <= 0) ? string.Empty : (" (" + _rDetail + ")"), "."), new Hero[1] { g });
			}
		}
		Later.Run(delegate
		{
			Pace.Inquiry(new InquiryData((!ok) ? "Not done" : "Done", text + ((!ok || reward <= 0) ? string.Empty : ("\n\n" + ((g == null) ? "You're paid" : string.Concat(g.Name, " pays")) + " " + reward + " gold.")), isAffirmativeOptionShown: true, isNegativeOptionShown: false, "Good", null, null, null, string.Empty), pause: true);
		});
		ClearSummons();
	}

	internal static Settlement FindPlace(string name, bool villages)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			return null;
		}
		string i = name.Trim().ToLowerInvariant();
		return Settlement.All.Where((Settlement s) => s.Name != null && (villages || s.IsTown || s.IsCastle) && (s.IsTown || s.IsCastle || s.IsVillage)).FirstOrDefault((Settlement s) => s.Name.ToString().ToLowerInvariant() == i) ?? Settlement.All.Where((Settlement s) => s.Name != null && (villages || s.IsTown || s.IsCastle) && (s.IsTown || s.IsCastle || s.IsVillage)).FirstOrDefault((Settlement s) => i.Contains(s.Name.ToString().ToLowerInvariant()) || s.Name.ToString().ToLowerInvariant().Contains(i));
	}

	internal static Hero FindPerson(string name, Settlement near)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			return null;
		}
		string i = name.Trim().ToLowerInvariant();
		List<Hero> list = Hero.AllAliveHeroes.Where((Hero h) => h.Name != null && (h.Name.ToString().ToLowerInvariant() == i || (i.Length > 3 && h.Name.ToString().ToLowerInvariant().Contains(i)) || i.Contains(h.Name.ToString().ToLowerInvariant()))).ToList();
		if (list.Count == 0)
		{
			return null;
		}
		return (near == null) ? list[0] : list.OrderBy((Hero h) => (h.CurrentSettlement != near) ? 1 : 0).First();
	}

	internal string RadiantNotes(string id)
	{
		List<string> list = new List<string>();
		Hero mainHero = Hero.MainHero;
		if (_rKind == "summons" && id == _rHero)
		{
			if (_rStage == 0)
			{
				if (!Ported._isKnight && Cfg.S.SquireAsksFitSquires)
				{
					list.Add(string.Concat("You sent a rider to summon ", mainHero.Name, " to you. They are only a squire", (Squire.I.Mentor == null) ? string.Empty : (", in the service of " + Squire.I.Mentor.Name), ", not a knight - so you ask a squire's service: carry a message or a letter of yours to someone (squires have always been their lords' messengers). Explain it in your own words and use assign_radiant_task (task=message) when you ask it of them. A few coins for their trouble is enough."));
				}
				else
				{
					List<string> list2 = new List<string>();
					list2.Add("carry a message to someone");
					List<string> list3 = list2;
					if (Rewards.I.ErrandRefusal() == null)
					{
						list3.Add("hunt outlaws troubling your lands");
					}
					list3.Add("settle a dispute in one of your villages");
					list.Add(string.Concat("You sent a rider to summon ", mainHero.Name, " to you, because there is a service a knight could do for you. Decide what it is - ", string.Join(", ", list3.Take(list3.Count - 1)), " or ", list3.Last(), " - explain it in your own words, and use assign_radiant_task when you ask it of them. You may offer payment."));
				}
			}
			else
			{
				list.Add(string.Concat("You asked ", mainHero.Name, " to ", (_rDetail.Length > 0) ? _rDetail : ((!(_rTask == "message")) ? "settle a dispute for you" : "carry a message for you"), ". It is not yet done."));
			}
		}
		if (_rKind == "summons" && _rStage == 1 && id == _rTargetHero)
		{
			Hero hero = RH(_rHero);
			if (_rTask == "dispute")
			{
				list.Add(string.Concat(mainHero.Name, " may come on ", (hero == null) ? "your lord" : hero.Name.ToString(), "'s behalf to settle a dispute among your people", (_rDetail.Length <= 0) ? string.Empty : (": " + _rDetail), ". You are part of it - invent the quarrel and the people in it. When the knight has settled it, one way or another, use radiant_resolve."));
			}
			else
			{
				list.Add(string.Concat(mainHero.Name, " is carrying a message to you from ", (hero == null) ? "a lord" : hero.Name.ToString(), (_rDetail.Length <= 0) ? string.Empty : (": " + _rDetail), "."));
			}
		}
		RadScene current = RadScene.Current;
		if (current != null && current.Staged && !current.Done && id == current.VoiceId)
		{
			list.Add("Right now: " + Role(current.Situation) + " When it is over - helped, failed or refused - use radiant_resolve.");
		}
		if (Cfg.S.RadiantRenown && Renowned && id != ((mainHero == null) ? string.Empty : mainHero.StringId))
		{
			list.Add(string.Concat("You may have heard of ", mainHero.Name, ": ", RenownLine(), "."));
		}
		return (list.Count <= 0) ? null : string.Join(" ", list);
	}

	internal void Resolve(string speakerId, string outcome, int reward, int cost, string summary)
	{
		outcome = (outcome ?? "helped").Trim().ToLowerInvariant();
		bool flag = outcome.StartsWith("help") || outcome.StartsWith("succe") || outcome.StartsWith("settle") || outcome.StartsWith("done") || outcome.StartsWith("good");
		reward = Math.Max(0, Math.Min(Cfg.S.RadiantMaxReward, reward));
		cost = Math.Max(0, Math.Min(Cfg.S.RadiantMaxReward, cost));
		Hero hero = RH(speakerId);
		if (_rKind == "summons" && _rStage == 1 && _rTask == "dispute" && speakerId == _rTargetHero)
		{
			CompleteTask(flag, (!flag) ? "The dispute could not be settled." : ("The dispute is settled" + ((!string.IsNullOrWhiteSpace(summary)) ? (": " + summary) : ".")));
			return;
		}
		if (Company.I.IsJobTarget(speakerId))
		{
			Company.I.ResolveJob(speakerId, flag, summary);
			return;
		}
		RadScene current = RadScene.Current;
		if (current != null && !current.Done && !(speakerId != current.VoiceId))
		{
			FinishScene(current, flag, summary, reward, cost);
		}
	}

	internal void FinishScene(RadScene sc, bool good, string summary, int reward, int cost)
	{
		if (sc.Done)
		{
			return;
		}
		sc.Done = true;
		Hero voice = sc.Voice;
		Hero mainHero = Hero.MainHero;
		string text = (string.IsNullOrWhiteSpace(summary) ? (sc.How ?? sc.Hook ?? sc.Type) : summary.Trim());
		Cfg.Log("Radiant " + sc.Type + ": " + ((!good) ? "not helped" : "helped") + " - " + text);
		if (cost > 0 && mainHero.Gold >= cost)
		{
			mainHero.ChangeHeroGold(-cost);
			if (voice != null)
			{
				try
				{
					voice.ChangeHeroGold(cost);
				}
				catch
				{
				}
			}
		}
		if (good)
		{
			if (reward > 0)
			{
				if (voice != null && voice.Gold >= reward)
				{
					try
					{
						GiveGoldAction.ApplyBetweenCharacters(voice, mainHero, reward);
					}
					catch
					{
						mainHero.ChangeHeroGold(reward);
					}
				}
				else
				{
					mainHero.ChangeHeroGold(reward);
				}
			}
			if (voice != null && voice != mainHero)
			{
				try
				{
					ChangeRelationAction.ApplyPlayerRelation(voice, Cfg.S.RadiantRelation);
				}
				catch
				{
				}
			}
			if (!sc.NoDeed && sc.Type != "wedding" && sc.Type != "cart")
			{
				Ported.AddDeeds(1, (!(sc.Type == "outlaws")) ? text : "drove off outlaws on the road");
			}
			int num = sc.Relief + 2;
			if (num > 0 && Cfg.S.LifeEvents)
			{
				Life.I.Stress(-num);
			}
			World.I.Tell(text, 1, null, sc.Town);
			mainHero.AddSkillXp(DefaultSkills.Charm, Cfg.S.RadiantXp);
		}
		World.Remember(string.Concat(mainHero.Name, (!good) ? " could not help when " : " ", text), (voice == null || voice == mainHero) ? null : new Hero[1] { voice });
		if (sc.Type != null && !sc.Type.StartsWith("meet_") && sc.Mech != "bout")
		{
			try
			{
				Met(sc.Type, sc.Twist, sc.Place, good, (!good) ? "were caught up in it" : text);
			}
			catch
			{
			}
		}
		if (good && sc.Town != null && !sc.NoDeed && sc.Mech != "talk")
		{
			AII.LocalNews(sc.Town, string.Concat(mainHero.Name, " ", text));
		}
		Cfg.Say((!good) ? "It's over." : ("Done." + ((reward <= 0) ? string.Empty : (" +" + reward + " gold."))));
		try
		{
			if (sc.Type != null && sc.Type.StartsWith("meet_"))
			{
				People.I.MeetOver(sc, good);
			}
			else
			{
				People.I.AcqFromScene(sc, good);
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("acq from scene: " + ex.Message);
		}
	}

	public static void RegisterRadiantActions()
	{
		try
		{
			if (AppDomain.CurrentDomain.GetAssemblies().Any((Assembly a) => a.GetName().Name == "AIInfluence.Modding"))
			{
				RadiantActionsImpl();
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("radiant actions: " + ex.Message);
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void RadiantActionsImpl()
	{
		Mender.Register("WesterosKings", new ModAction
		{
			Name = "radiant_resolve",
			Usage = "radiant_resolve:outcome=<helped|failed|refused>;reward=<gold you give them, 0-1000>;cost=<gold they give you, 0-1000>;summary=<one short sentence of what they did, e.g. caught the thief who robbed the spice stall>",
			Description = "End the matter you are caught up in with the player right now (the trouble in the square, on the road, or the dispute you were told they'd come to settle). Use once, when it is truly over.",
			IsAvailable = delegate(PromptTurn t)
			{
				try
				{
					World me4 = World.Me;
					if (me4 == null || t == null || t.Speaker == null)
					{
						return false;
					}
					string id = t.Speaker.Id;
					RadScene current = RadScene.Current;
					return (current != null && current.Staged && !current.Done && current.VoiceId == id) || (I._rKind == "summons" && I._rStage == 1 && I._rTask == "dispute" && I._rTargetHero == id) || Company.I.IsJobTarget(id);
				}
				catch
				{
					return false;
				}
			},
			Execute = delegate(ModActionCall c)
			{
				string sid2 = ((c.Line == null) ? null : c.Line.SpeakerId);
				string o = Aii.Arg(c.Raw, c.Get, "outcome");
				string s = Aii.Arg(c.Raw, c.Get, "summary");
				int.TryParse(Aii.Arg(c.Raw, c.Get, "reward") ?? "0", out var r2);
				int.TryParse(Aii.Arg(c.Raw, c.Get, "cost") ?? "0", out var i);
				Rewards.AiiQ.Enqueue(delegate
				{
					World me3 = World.Me;
					if (me3 != null)
					{
						I.Resolve(sid2, o, r2, i, s);
					}
				});
			}
		});
		Mender.Register("WesterosKings", new ModAction
		{
			Name = "assign_radiant_task",
			Usage = "assign_radiant_task:task=<message|outlaws|dispute>;target=<town, castle or village name>;recipient=<who gets the message>;details=<what you ask, one or two sentences>;reward=<gold, 100-2000>",
			Description = "You summoned the player for a service. Use when you ask it of them: carry a message to someone, hunt outlaws on your lands, or settle a dispute in one of your villages.",
			IsAvailable = delegate(PromptTurn t)
			{
				try
				{
					World me2 = World.Me;
					return me2 != null && t != null && t.Speaker != null && I.SummonsActive && I._rStage == 0 && I._rHero == t.Speaker.Id;
				}
				catch
				{
					return false;
				}
			},
			Execute = delegate(ModActionCall c)
			{
				string sid = ((c.Line == null) ? null : c.Line.SpeakerId);
				string task = Aii.Arg(c.Raw, c.Get, "task");
				string tg = Aii.Arg(c.Raw, c.Get, "target");
				string rc = Aii.Arg(c.Raw, c.Get, "recipient");
				string dt = Aii.Arg(c.Raw, c.Get, "details");
				int.TryParse(Aii.Arg(c.Raw, c.Get, "reward") ?? "0", out var r);
				Rewards.AiiQ.Enqueue(delegate
				{
					World me = World.Me;
					if (me != null)
					{
						I.AssignTask(sid, task, tg, rc, dt, r);
					}
				});
			}
		});
		Cfg.Log("AI Influence: radiant_resolve and assign_radiant_task offered.");
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	internal static bool Approach(Hero h, string situation)
	{
		try
		{
			if (h == null || !AppDomain.CurrentDomain.GetAssemblies().Any((Assembly a) => a.GetName().Name == "AIInfluence.Modding"))
			{
				return false;
			}
			return ApproachImpl(h, situation);
		}
		catch (Exception ex)
		{
			Cfg.Log("radiant approach: " + ex.Message);
			return false;
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static bool ApproachImpl(Hero h, string situation)
	{
		if (!AIInfluenceApi.IsReady)
		{
			return false;
		}
		return AIInfluenceApi.Scene.ApproachPlayer("WesterosKings", h.StringId, situation + " Go to them and speak of it now, in your own words.");
	}

	private static bool InDorne()
	{
		try
		{
			Settlement settlement = Settlement.CurrentSettlement ?? People.NearestTown(MobileParty.MainParty.GetPosition2D);
			return settlement != null && People.RegionOf(settlement) == "dorne";
		}
		catch
		{
			return false;
		}
	}

	internal static RadType PickEvent(List<RadType> from, Func<RadType, bool> ok)
	{
		bool dorne = InDorne();
		List<RadType> list = from.Where((RadType t) => (t.Region == "any" || (t.Region == "dorne" && dorne)) && ok(t) && Life.I.Cool("rad_" + t.Type, 72.0)).ToList();
		if (list.Count == 0)
		{
			list = from.Where((RadType t) => (t.Region == "any" || (t.Region == "dorne" && dorne)) && ok(t)).ToList();
		}
		if (list.Count == 0)
		{
			return null;
		}
		float num = list.Sum((RadType t) => t.Weight);
		float num2 = MBRandom.RandomFloat * num;
		foreach (RadType item in list)
		{
			if ((num2 -= item.Weight) <= 0f)
			{
				return item;
			}
		}
		return list[list.Count - 1];
	}

	internal static string Role(string s)
	{
		if (string.IsNullOrEmpty(s) || Ported._isKnight || !Cfg.S.SquireAsksFitSquires)
		{
			return s;
		}
		Hero mainHero = Hero.MainHero;
		if (mainHero == null)
		{
			return s;
		}
		bool isSquire = Squire.I.St.IsSquire;
		Hero mentor = Squire.I.Mentor;
		string text = ((!isSquire) ? "young sword" : "young squire");
		s = Regex.Replace(s, "\\b([Tt])his knight\\b", "$1his " + text);
		s = Regex.Replace(s, "\\b([Tt])he knight\\b", "$1he " + text);
		s = Regex.Replace(s, "\\bthe young sword\\b", "the " + text);
		return string.Concat(s, " (", mainHero.Name, " is not a knight: ", (!isSquire) ? "a young sword without a knight's spurs" : ("a squire" + ((mentor == null) ? string.Empty : (", in the service of " + mentor.Name)) + " - a knight's man in training"), ". Speak to them as such - you would not ask of a squire all you would ask of a knight.)");
	}

	private static Twist T(string text, string hook = null, int cul = 0, int crowd = 0, string done = null)
	{
		return new Twist(text, hook, cul, crowd, done);
	}

	private string[] Seen(string type)
	{
		string text = _rSeen.FirstOrDefault((string x) => x.StartsWith(type + "|"));
		if (text == null)
		{
			return null;
		}
		string[] array = text.Split('|');
		return (array.Length < 6) ? null : array;
	}

	internal void Met(string type, int twist, string place, bool good, string done)
	{
		int num = TimesMet(type);
		_rSeen.RemoveAll((string x) => x.StartsWith(type + "|"));
		_rSeen.Add(type + "|" + (num + 1) + "|" + twist + "|" + (place ?? string.Empty).Replace("|", "/") + "|" + ((!good) ? "0" : "1") + "|" + (done ?? string.Empty).Replace("|", "/"));
	}

	private int TimesMet(string type)
	{
		string[] array = Seen(type);
		int result;
		return (array != null && int.TryParse(array[1], out result)) ? result : 0;
	}

	private static string Nth(int n)
	{
		return n switch
		{
			1 => "once", 
			2 => "twice", 
			_ => n + " times", 
		};
	}

	internal void Vary(RadType t, RadScene e, Settlement town, string place)
	{
		Hero mainHero = Hero.MainHero;
		Twist twist = null;
		int num = -1;
		string[] array = Seen(t.Type);
		int num2 = TimesMet(t.Type);
		int last = -1;
		if (array != null)
		{
			int.TryParse(array[2], out last);
		}
		if (Twists.TryGetValue(t.Type, out var value) && value.Length > 0)
		{
			List<int> list = (from i in Enumerable.Range(0, value.Length)
				where i != last
				select i).ToList();
			num = list[MBRandom.RandomInt(list.Count)];
			twist = value[num];
		}
		Twist[] array2 = ((town == null) ? RoadMoments : TownMoments);
		Twist twist2 = array2[MBRandom.RandomInt(array2.Length)];
		if (town == null && twist2.Text.Contains("heat") && !InDorne() && MBRandom.RandomFloat < 0.5f)
		{
			twist2 = array2[0];
		}
		List<string> list2 = new List<string>();
		if (twist != null)
		{
			list2.Add(twist.Text);
		}
		list2.Add(twist2.Text);
		int num3 = t.Culprits;
		int num4 = t.Crowd;
		if (twist != null)
		{
			num3 += twist.Cul;
			num4 += twist.Crowd;
		}
		num4 += twist2.Crowd;
		if (num2 > 0 && (t.Mech == "chase" || t.Mech == "fight"))
		{
			num3 += Math.Min(2, num2 / 2);
		}
		num3 = ((t.Culprits > 0) ? Math.Max(1, Math.Min(10, num3)) : 0);
		num4 = Math.Max(0, Math.Min(18, num4));
		e.Culprits = num3;
		e.Crowd = num4;
		if (twist != null && twist.Done != null)
		{
			e.DoneText = twist.Done;
		}
		if (num2 > 0 && array != null)
		{
			string text = array[3];
			bool flag = array[4] == "1";
			string text2 = array[5];
			bool flag2 = !string.IsNullOrEmpty(place) && text == place;
			list2.Add(string.Concat(mainHero.Name, " has met a trouble like this ", Nth(num2), " before", (text2.Length <= 0) ? string.Empty : (" - the last time" + (flag2 ? (", here in " + place + ",") : ((text.Length <= 0) ? string.Empty : (" near " + text + ","))) + " they " + text2 + ((!flag) ? ", though it did not end well" : string.Empty)), ".", (!flag2) ? string.Empty : " People here may have heard of it, and you may have too - say so if you have."));
		}
		e.Situation = (e.Situation ?? string.Empty) + " What is different this time: " + string.Join(" ", list2);
		e.Hook = ((num2 <= 0) ? e.Hook : (Again[MBRandom.RandomInt(Again.Length)] + char.ToLowerInvariant(e.Hook[0]) + e.Hook.Substring(1))) + ((twist == null || twist.Hook == null) ? string.Empty : (" " + twist.Hook));
		e.Twist = num;
		e.Place = place;
		Cfg.Log("Radiant " + t.Type + ": twist " + num + ", " + num2 + " time(s) before, " + num3 + " culprit(s), " + num4 + " people.");
	}
}
