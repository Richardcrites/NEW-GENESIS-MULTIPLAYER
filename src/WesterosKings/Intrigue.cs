using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ObjectSystem;

namespace WesterosKings;

public class Intrigue : Ported
{
	internal List<string> _artifacts = new List<string>();

	internal List<string> _inspired = new List<string>();

	internal static readonly string[] PlagueArrivals = new string[10] { "The streets are quiet; there are chalk marks on doors, and the septs are full.", "Smoke hangs over the poor quarter, where they're burning bedding. Men wear rags over their faces.", "The gates are half shut and the guards won't come near you. A bell tolls for the dead, and tolls again.", "The market is empty. A dog eats something in the gutter you don't look at twice.", "Silent sisters move through the streets in grey, and the death carts creak behind them.", "Every inn has a sick man in it. The rest stand outside and drink in the cold rather than go in.", "A septon is preaching in the square that the Stranger has come for the town's sins. Nobody is arguing.", "There's a stink of vinegar and lye over everything. Half the shops are boarded up.", "Children are playing in the street - a game where one of them falls down and the others carry him.", "Mass graves outside the walls. You can see them from the road." };

	internal static readonly Dictionary<string, string[]> InspPitch = new Dictionary<string, string[]>
	{
		{
			"smith",
			new string[3] { "a blade better than anything {he}'s ever made", "a harness that would turn a lance at full gallop", "a sword with a fuller so fine it sings" }
		},
		{
			"scholar",
			new string[3] { "a treatise: everything {he}'s learned, set down properly", "a history of your house, true and complete", "a book on the old roads and castles of the realm" }
		},
		{
			"singer",
			new string[3] { "a song about you, the one people will still sing when you're dead", "a lament for your fallen that will make lords weep", "a bawdy song about your company that every tavern will want" }
		},
		{
			"healer",
			new string[3] { "a book of remedies, every cure {he}'s seen work", "a salve for burns and cuts that heals in half the time", "a way of setting bones {he}'s sure is better than the maesters'" }
		},
		{
			"bowyer",
			new string[3] { "a bow of Dornish yew with a draw like a warhorse", "a crossbow that a child could span", "arrows that fly straight in any wind" }
		},
		{
			"horse",
			new string[2] { "a destrier trained like no other, steady under fire", "a courser bred for speed out of two great lines" }
		},
		{
			"captain",
			new string[2] { "a treatise on war: how your company fights, why it wins", "a drill to teach green boys to hold a line in a month" }
		},
		{
			"cook",
			new string[2] { "a feast for the company the realm will talk about", "a way of salting and storing food so it lasts a whole campaign" }
		},
		{
			"herald",
			new string[2] { "a banner for your company that men will follow anywhere", "a device and a war cry for your house" }
		}
	};

	internal static readonly Dictionary<string, int> InspCost = new Dictionary<string, int>
	{
		{ "smith", 1500 },
		{ "scholar", 600 },
		{ "singer", 300 },
		{ "healer", 500 },
		{ "bowyer", 900 },
		{ "horse", 2000 },
		{ "captain", 400 },
		{ "cook", 800 },
		{ "herald", 600 }
	};

	internal List<string> _schemesMine = new List<string>();

	internal List<string> _secrets = new List<string>();

	internal List<string> _rumors = new List<string>();

	internal static readonly string[][] SchemeKinds = new string[6][]
	{
		new string[5] { "befriend", "Befriend", "Charm", "0", "Win their friendship, slowly and honestly." },
		new string[5] { "sway", "Sway", "Charm", "0", "Bring them round to think well of you (a lord's favour)." },
		new string[5] { "secrets", "Uncover their secrets", "Roguery", "2", "Servants, letters, old debts. Risky if you're caught." },
		new string[5] { "discredit", "Discredit them", "Roguery", "3", "Whispers that spread town to town. Risky if you're caught." },
		new string[5] { "alienate", "Turn their friends against them", "Charm", "2", "A word here, a doubt there, until their own allies cool on them (lords only)." },
		new string[5] { "rob", "Rob them", "Roguery", "4", "Their strongroom, their tolls, their strongbox. Gold - and great risk." }
	};

	internal static readonly string[][] SecretTexts = new string[30][]
	{
		new string[2] { "has secret debts to the Iron Bank", "have secret debts to the Iron Bank" },
		new string[2] { "has a bastard child kept hidden and paid for", "have a bastard child kept hidden and paid for" },
		new string[2] { "ran from the field at a battle and let another take the blame", "ran from the field at a battle and let another take the blame" },
		new string[2] { "has been skimming {his} liege's revenues", "have been skimming your liege's revenues" },
		new string[2] { "keeps to the old gods in secret", "keep to the old gods in secret" },
		new string[2] { "sold a prisoner's ransom twice", "sold a prisoner's ransom twice" },
		new string[2] { "had a rival's horse lamed before a tourney", "had a rival's horse lamed before a tourney" },
		new string[2] { "takes coin from a foreign power", "take coin from a foreign power" },
		new string[2] { "poisoned {his} own uncle for the inheritance", "poisoned your own uncle for the inheritance" },
		new string[2] { "is not {his} father's child", "are not your father's child" },
		new string[2] { "rode with outlaws as a youth, and killed for them", "rode with outlaws as a youth, and killed for them" },
		new string[2] { "has been writing secretly to {his} liege's enemies", "have been writing secretly to your liege's enemies" },
		new string[2] { "bought {his} knighthood with a purse of gold", "bought your knighthood with a purse of gold" },
		new string[2] { "keeps a lover in the next town", "keep a lover in the next town" },
		new string[2] { "lost {his} family's ancestral sword at dice and had a copy made", "lost your family's ancestral sword at dice and had a copy made" },
		new string[2] { "drowned a stableboy in a rage and paid the family to be silent", "drowned a stableboy in a rage and paid the family to be silent" },
		new string[2] { "can't read, and has hidden it all {his} life", "can't read, and have hidden it all your life" },
		new string[2] { "worships the Red God in secret", "worship the Red God in secret" },
		new string[2] { "is deep in debt to a Pentoshi magister", "are deep in debt to a Pentoshi magister" },
		new string[2] { "forged the seal on a land grant", "forged the seal on a land grant" },
		new string[2] { "deserted from a lord's host and changed {his} name", "deserted from a lord's host and changed your name" },
		new string[2] { "takes milk of the poppy every night and can't stop", "take milk of the poppy every night and can't stop" },
		new string[2] { "hid a fugitive from the king's justice", "hid a fugitive from the king's justice" },
		new string[2] { "cheated in the tourney that made {his} name", "cheated in the tourney that made your name" },
		new string[2] { "has a second family across the Narrow Sea", "have a second family across the Narrow Sea" },
		new string[2] { "sold grain meant for the poor during the last famine", "sold grain meant for the poor during the last famine" },
		new string[2] { "murdered a septon who knew too much", "murdered a septon who knew too much" },
		new string[2] { "is in the pay of the Faceless Men - or says so when drunk", "are in the pay of the Faceless Men - or say so when drunk" },
		new string[2] { "was born a commoner and took a dead knight's name", "were born a commoner and took a dead knight's name" },
		new string[2] { "burned a village and blamed the ironborn", "burned a village and blamed the ironborn" }
	};

	internal static readonly string[] RumorTexts = new string[30]
	{
		"cheats at dice and in the lists", "beats {his} servants", "ran from the field at {his} last battle", "drinks from noon till night", "owes money to half the town", "breaks {his} oaths when it suits {him}", "is a craven who hides behind {his} men", "doesn't pay {his} sworn swords", "waters the wine at {his} own feasts", "is mad, like {his} grandsire",
		"beds anyone who'll have {him}", "has the pox", "sold {his} sister's hand for a horse", "fell off {his} horse at the last tourney and wept", "prays to trees", "takes bribes to hang the wrong man", "is a sworn friend of outlaws", "starves {his} smallfolk while {he} feasts", "is too stupid to read {his} own letters", "lets {his} steward rule in {his} name",
		"kicked a dying man on the field", "wears a breastplate under {his} doublet at feasts, out of fear", "is a Lannister spy", "had {his} own brother killed", "can't sit a horse without being tied on", "pays mummers to sing about {him}", "keeps {his} wife locked in a tower", "tried to buy a Valyrian sword and was cheated with painted steel", "cries in the sept every night", "smells"
	};

	public override string Name => "intrigue";

	public static Intrigue I => WkBehavior.Get<Intrigue>();

	public override void Daily()
	{
		InspirationDaily();
		ArtifactDaily();
		SchemesDaily();
	}

	public override void Register()
	{
		CampaignEvents.TournamentFinished.AddNonSerializedListener(this, delegate(CharacterObject winner, MBReadOnlyList<CharacterObject> parts, Town town, ItemObject prize)
		{
			if (winner == CharacterObject.PlayerCharacter && prize != null)
			{
				try
				{
					Artifact(prize, string.Concat("the ", prize.Name, " of the ", (town == null) ? string.Empty : town.Name.ToString(), " tourney"), "won in the lists at " + ((town == null) ? "a tourney" : town.Name.ToString()));
				}
				catch
				{
				}
			}
		});
	}

	public override void Session(CampaignGameStarter st)
	{
		AddSchemeMenus(st);
	}

	public override string Notes(Hero h)
	{
		return Ported.Join(ArtifactNotes(h.StringId), SchemeNotes(h.StringId));
	}

	public override object SaveState()
	{
		IntrigueState intrigueState = new IntrigueState();
		intrigueState._artifacts = _artifacts;
		intrigueState._inspired = _inspired;
		intrigueState._schemesMine = _schemesMine;
		intrigueState._secrets = _secrets;
		intrigueState._rumors = _rumors;
		return intrigueState;
	}

	public override void LoadState(string json)
	{
		if (!string.IsNullOrEmpty(json))
		{
			IntrigueState intrigueState = WkSystem.FromJson<IntrigueState>(json);
			_artifacts = intrigueState._artifacts ?? new List<string>();
			_inspired = intrigueState._inspired ?? new List<string>();
			_schemesMine = intrigueState._schemesMine ?? new List<string>();
			_secrets = intrigueState._secrets ?? new List<string>();
			_rumors = intrigueState._rumors ?? new List<string>();
		}
	}

	internal static string He(Hero h)
	{
		return (h == null || !h.IsFemale) ? "he" : "she";
	}

	internal static string His(Hero h)
	{
		return (h == null || !h.IsFemale) ? "his" : "her";
	}

	internal static string Him(Hero h)
	{
		return (h == null || !h.IsFemale) ? "him" : "her";
	}

	internal void Artifact(ItemObject it, string name, string first)
	{
		if (Cfg.S.Artifacts && (it != null || !string.IsNullOrEmpty(name)))
		{
			string text = "a" + MBRandom.RandomInt(10000000);
			_artifacts.Add(text + "|" + ((it == null) ? string.Empty : it.StringId) + "|" + World.Esc(name) + "|" + World.Esc(first));
			while (_artifacts.Count > 30)
			{
				_artifacts.RemoveAt(0);
			}
			Cfg.Log("Artifact: " + name + " - " + first);
		}
	}

	internal void ArtifactsWitness(string deed)
	{
		if (!Cfg.S.Artifacts || _artifacts.Count == 0)
		{
			return;
		}
		Equipment battleEquipment = Hero.MainHero.BattleEquipment;
		HashSet<string> hashSet = new HashSet<string>();
		for (int i = 0; i < 12; i++)
		{
			try
			{
				EquipmentElement equipmentElement = battleEquipment[(EquipmentIndex)i];
				if (equipmentElement.Item != null)
				{
					hashSet.Add(equipmentElement.Item.StringId);
				}
			}
			catch
			{
			}
		}
		for (int j = 0; j < _artifacts.Count; j++)
		{
			string[] array = _artifacts[j].Split(new char[1] { '|' }, 4);
			if (array.Length >= 4 && array[1].Length != 0 && hashSet.Contains(array[1]))
			{
				List<string> list = array[3].Split(';').ToList();
				list.Add(string.Concat("with ", Hero.MainHero.FirstName, " when ", He(Hero.MainHero), " ", deed).Replace(";", ",").Replace("|", "/"));
				if (list.Count > 6)
				{
					list.RemoveAt(1);
				}
				_artifacts[j] = array[0] + "|" + array[1] + "|" + array[2] + "|" + string.Join(";", list);
			}
		}
	}

	internal IEnumerable<Tuple<string, string, List<string>>> ArtifactList()
	{
		foreach (string e in _artifacts)
		{
			string[] p = e.Split(new char[1] { '|' }, 4);
			if (p.Length == 4)
			{
				yield return Tuple.Create(p[1], p[2], (from x in p[3].Split(';')
					where x.Length > 0
					select x).ToList());
			}
		}
	}

	internal string ArtifactNotes(string id)
	{
		if (!Cfg.S.Artifacts || _artifacts.Count == 0)
		{
			return null;
		}
		Hero hero = Radiant.RH(id);
		if (hero == null)
		{
			return null;
		}
		bool close = Life.I.IsFriend(hero) || Life.Companions().Contains(hero) || People.I.IsAcq(hero);
		Tuple<string, string, List<string>> tuple = (from x in ArtifactList()
			where x.Item3.Count > 1 || close
			select x).LastOrDefault();
		if (tuple == null || (!close && tuple.Item3.Count < 3))
		{
			return null;
		}
		return string.Concat(Hero.MainHero.Name, " carries ", tuple.Item2, " - ", string.Join("; ", tuple.Item3.Take(3)), (tuple.Item3.Count <= 3) ? string.Empty : "; and more since", ".");
	}

	internal string ArtifactPage()
	{
		List<Tuple<string, string, List<string>>> list = ArtifactList().ToList();
		if (list.Count == 0)
		{
			return string.Empty;
		}
		return "\n\nYour artifacts (deeds done while you carry them are added):\n" + string.Join("\n", list.Select((Tuple<string, string, List<string>> a) => "- " + a.Item2 + ": " + string.Join("; ", a.Item3)));
	}

	internal void InspirationDaily()
	{
		if (!Cfg.S.Inspiration)
		{
			return;
		}
		for (int num = _inspired.Count - 1; num >= 0; num--)
		{
			string[] array = _inspired[num].Split('|');
			double.TryParse(array[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var result);
			Hero h2 = Radiant.RH(array[0]);
			if (h2 == null || !h2.IsAlive)
			{
				_inspired.RemoveAt(num);
			}
			else
			{
				string flags = ((array.Length <= 4) ? string.Empty : array[4]);
				if (Radiant.Now >= result)
				{
					_inspired.RemoveAt(num);
					string kind = array[1];
					Later.Run(delegate
					{
						InspiredWork(h2, kind, flags);
					});
				}
				else
				{
					int num2 = flags.Split(',').Count((string f) => f == "ev");
					if (num2 < 2 && MBRandom.RandomFloat < 0.12f && Mission.Current == null)
					{
						List<string> list = array.ToList();
						while (list.Count < 5)
						{
							list.Add(string.Empty);
						}
						list[4] = (list[4] + ",ev").Trim(',');
						_inspired[num] = string.Join("|", list);
						int idx = num;
						Later.Run(delegate
						{
							if (idx < _inspired.Count)
							{
								InspirationComplication(idx);
							}
						});
					}
				}
			}
		}
		if (!(MBRandom.RandomFloat > Cfg.S.InspirationChance) && _inspired.Count <= 0)
		{
			List<Tuple<Hero, string>> list2 = (from h in Life.Companions()
				where h.IsPlayerCompanion && Life.I.Cool("insp_" + h.StringId, 2160.0)
				select Tuple.Create(h, InspKind2(h)) into t
				where t.Item2 != null
				select t).ToList();
			if (list2.Count != 0)
			{
				Tuple<Hero, string> tuple = list2[MBRandom.RandomInt(list2.Count)];
				Life.I.Used("insp_" + tuple.Item1.StringId);
				OfferInspiration(tuple.Item1, tuple.Item2);
			}
		}
	}

	internal string InspKind(Hero h)
	{
		string text = People.I._acq.FirstOrDefault((string x) => x.StartsWith(h.StringId + "|"));
		string text2 = ((text == null) ? string.Empty : text.Split('|')[1]);
		if (text2 == "apprentice" || h.GetSkillValue(DefaultSkills.Crafting) >= 80)
		{
			return "smith";
		}
		switch (text2)
		{
		case "novice":
			return "scholar";
		case "singer":
		case "mummer":
			return "singer";
		default:
			if (h.GetSkillValue(DefaultSkills.Medicine) < 100)
			{
				return null;
			}
			goto case "herbwoman";
		case "herbwoman":
		case "midwife":
		case "septa":
		case "septon":
			return "healer";
		}
	}

	internal void OfferInspiration(Hero h, string kind)
	{
		int cost = ((!InspCost.ContainsKey(kind)) ? 500 : InspCost[kind]);
		string text = Any(InspPitch[kind]).Replace("{he}", He(h));
		string text2 = Any(new string[5]
		{
			"eyes bright",
			"hardly able to sit still",
			"with ink - or soot - still on " + His(h) + " hands",
			"after a night without sleep",
			"almost shy about it"
		});
		Life.I.StageOrChoose("inspired", h, "camp", string.Concat("You've been struck with inspiration - you can see it clear as day: ", text, ". You need ", cost, " gold for materials and time. Tell ", Hero.MainHero.Name, " about it, eager as you are."), "Inspired", string.Concat(h.Name, " comes to you, ", text2, ": an idea - ", text, ". It will need ", cost, " gold and a few weeks."), new List<Life.LifePick>
		{
			new Life.LifePick("Fund it (" + cost + " gold)", "Generosity +. The work takes a few weeks, and things may come up along the way", delegate
			{
				if (Hero.MainHero.Gold < cost)
				{
					Cfg.Say("You can't afford it.");
				}
				else
				{
					Hero.MainHero.ChangeHeroGold(-cost);
					Life.I.TraitPts("Generosity", 10);
					Life.Rel(h, 5);
					Life.I.Bond(h, 1);
					_inspired.Add(h.StringId + "|" + kind + "|" + (Radiant.Now + (double)(24 * MBRandom.RandomInt(10, 25))).ToString(CultureInfo.InvariantCulture) + "|" + cost + "|");
					Cfg.Log(string.Concat("Inspiration funded: ", h.Name, " (", kind, ")"));
					Cfg.Say(string.Concat(h.Name, " sets to work. It'll be a few weeks."));
				}
			})
			{
				Can = () => Hero.MainHero.Gold >= cost
			},
			new Life.LifePick("Fund half, and let " + Him(h) + " find the rest (" + cost / 2 + " gold)", "Cheaper - the work may be lesser", delegate
			{
				if (Hero.MainHero.Gold >= cost / 2)
				{
					Hero.MainHero.ChangeHeroGold(-cost / 2);
					Life.I.Bond(h, 1);
					_inspired.Add(h.StringId + "|" + kind + "|" + (Radiant.Now + (double)(24 * MBRandom.RandomInt(14, 30))).ToString(CultureInfo.InvariantCulture) + "|" + cost / 2 + "|" + ((!(MBRandom.RandomFloat < 0.5f)) ? string.Empty : "poor"));
					Cfg.Say(string.Concat(h.Name, " sets to work on a shoestring."));
				}
			})
			{
				Can = () => Hero.MainHero.Gold >= cost / 2
			},
			new Life.LifePick("Not now", Rewards.Cap(He(h)) + "'ll be disappointed", delegate
			{
				Life.Rel(h, -3);
			}),
			new Life.LifePick("Never - get back to your duties", "Bond -1", delegate
			{
				Life.Rel(h, -8);
				Life.I.Bond(h, -1);
			})
		});
	}

	internal void InspiredWork(Hero h, string kind, string flags)
	{
		Hero mainHero = Hero.MainHero;
		string[] source = flags.Split(',');
		bool flag = source.Contains("fine") && !source.Contains("poor");
		bool flag2 = source.Contains("poor") && !source.Contains("fine");
		float num = (flag ? 1.5f : ((!flag2) ? 1f : 0.6f));
		string text = (source.Contains("ded_fallen") ? ", dedicated to the fallen of the company" : (source.Contains("ded_seven") ? ", dedicated to the Seven" : ((!source.Contains("ded_maker")) ? string.Empty : string.Empty)));
		string text2 = ((!source.Contains("ded_maker")) ? string.Concat(h.FirstName, "'s ") : string.Concat(h.FirstName, "'s own "));
		if (source.Contains("sold"))
		{
			World.Remember(string.Concat(h.Name, "'s inspired work for ", mainHero.Name, " was sold before it was finished."), new Hero[1] { h });
			Pace.Inquiry(new InquiryData("Sold", string.Concat(h.Name, " finishes the work and hands it to the buyer's man without a word. ", Rewards.Cap(He(h)), "'ll get over it. Probably."), isAffirmativeOptionShown: true, isNegativeOptionShown: false, "Continue", null, null, null, string.Empty), pause: true);
			return;
		}
		string text4;
		switch (kind)
		{
		case "smith":
		case "bowyer":
		case "horse":
		{
			ItemObject itemObject = MasterworkItem(kind);
			ItemModifier itemModifier = null;
			try
			{
				List<ItemModifier> list2 = ((itemObject == null || itemObject.ItemComponent == null || itemObject.ItemComponent.ItemModifierGroup == null) ? null : itemObject.ItemComponent.ItemModifierGroup.ItemModifiers.OrderByDescending((ItemModifier m) => m.PriceMultiplier).ToList());
				if (list2 != null && list2.Count > 0)
				{
					itemModifier = (flag2 ? list2[Math.Min(list2.Count - 1, list2.Count / 2)] : ((!flag) ? list2[Math.Min(1, list2.Count - 1)] : list2[0]));
				}
			}
			catch
			{
			}
			if (itemObject == null)
			{
				text4 = string.Concat(h.Name, "'s work came to nothing - ", (!(kind == "horse")) ? "the materials were bad" : "the colt went lame", ". ", Rewards.Cap(He(h)), " can't meet your eye.");
				break;
			}
			MobileParty.MainParty.ItemRoster.AddToCounts(new EquipmentElement(itemObject, itemModifier), 1);
			string text7 = ((!(kind == "horse")) ? (text2 + ((itemObject.ItemType == ItemObject.ItemTypeEnum.BodyArmor) ? "harness" : ((itemObject.ItemType == ItemObject.ItemTypeEnum.Bow) ? "bow" : ((itemObject.ItemType == ItemObject.ItemTypeEnum.Crossbow) ? "crossbow" : ((itemObject.WeaponComponent == null) ? "work" : "blade"))))) : Any(new string[7] { "Thunder", "Ashfoot", "Sunrise", "Old Iron", "Widowmaker", "Red Wind", "Dawnrunner" }));
			Artifact(itemObject, string.Concat(text7, " (", (itemModifier == null) ? string.Empty : string.Concat(itemModifier.Name, " "), itemObject.Name, ")"), string.Concat((!(kind == "horse")) ? "made for " : "bred and trained for ", mainHero.Name, " by ", h.Name, " in an inspired season", text));
			string[] l = ((kind == "horse") ? new string[2]
			{
				string.Concat(h.Name, " leads ", Him(h), "self out of the horse lines with a great beast behind: ", text7, ". Steady as a wall, and fast."),
				string.Concat("You hear ", text7, " before you see him - a stamp and a snort that sets the other horses shifting. ", h.Name, " is grinning.")
			} : (flag ? new string[2]
			{
				string.Concat(h.Name, " sets it before you: ", (itemModifier == null) ? string.Empty : string.Concat(itemModifier.Name, " "), itemObject.Name, ". The finest thing ", He(h), " has ever made, and ", He(h), " knows it."),
				string.Concat("The whole camp gathers to see it. ", h.Name, " just stands there, hands black to the elbow, smiling.")
			} : (flag2 ? new string[2]
			{
				string.Concat(h.Name, " hands it over with a shrug: ", (itemModifier == null) ? string.Empty : string.Concat(itemModifier.Name, " "), itemObject.Name, ". Good work - not the great work ", He(h), " dreamed of."),
				"It's good. It isn't what it might have been, and you both know why."
			} : new string[1] { string.Concat(h.Name, " sets it before you: ", (itemModifier == null) ? string.Empty : string.Concat(itemModifier.Name, " "), itemObject.Name, ". Better than anything ", He(h), "'s made before.") })));
			text4 = string.Concat(Any(l), "\n\n(", (itemModifier == null) ? string.Empty : string.Concat(itemModifier.Name, " "), itemObject.Name, " is in your inventory, and it's now one of your artifacts.)");
			break;
		}
		case "scholar":
		{
			mainHero.AddSkillXp(DefaultSkills.Steward, 600f * num);
			try
			{
				SkillObject @object = MBObjectManager.Instance.GetObject<SkillObject>("Scholarship");
				if (@object != null)
				{
					mainHero.AddSkillXp(@object, 1000f * num);
				}
			}
			catch
			{
			}
			string text6 = Any(new string[3] { "treatise", "history of your house", "book of roads and castles" });
			Artifact(null, string.Concat(h.FirstName, "'s ", text6), string.Concat("written by ", h.Name, " in ", mainHero.Name, "'s camp", text));
			text4 = Any(new string[2]
			{
				string.Concat(h.Name, " hands you a stack of close-written pages. Reading them teaches you more than a year of tutors."),
				string.Concat(h.Name, " has bound it in leather with your arms on the cover. You read it by the fire until the candles gutter.")
			}) + "\n\n(Steward and Scholarship experience" + (flag ? ", more than you hoped" : ((!flag2) ? string.Empty : ", though it's thinner than promised")) + ".)";
			break;
		}
		case "singer":
		{
			int count = World.I.Tales().Count;
			World.I._lastTale = -999.0;
			string text5 = Any(new string[3] { "song", "lament", "ballad" });
			World.I.Tell(string.Concat("was made the hero of ", h.FirstName, "'s new ", text5), 1);
			try
			{
				GainRenownAction.Apply(mainHero, 6f * num);
			}
			catch
			{
			}
			List<World.Tale> list = World.I.Tales();
			World.Tale tale = ((list.Count <= count) ? null : list.OrderByDescending((World.Tale x) => x.Day).FirstOrDefault());
			if (tale != null)
			{
				tale.Reach = (flag ? 200 : ((!flag2) ? 120 : 60));
				tale.Cap = ((!flag) ? Cfg.S.TaleNotableReach : Cfg.S.TaleLegendReach);
				tale.Title = string.Concat(h.FirstName, "'s ", Rewards.Cap(text5));
				World.I.SaveTales(list);
			}
			text4 = Any(new string[3]
			{
				string.Concat(h.Name, " sings it for the camp. By the last verse the men are on their feet."),
				string.Concat(h.Name, " sings it once, quietly, by the fire. Nobody speaks after. Then someone asks for it again."),
				string.Concat("Half the camp is singing the chorus before ", h.Name, " has finished the first verse.")
			}) + "\n\n(The " + text5 + " will spread " + (flag ? "very far" : ((!flag2) ? "far" : "a little")) + ", and your renown grows.)";
			break;
		}
		case "healer":
		{
			foreach (TroopRosterElement item in (from x in MobileParty.MainParty.MemberRoster.GetTroopRoster()
				where x.Character != null && !x.Character.IsHero && x.WoundedNumber > 0
				select x).ToList())
			{
				MobileParty.MainParty.MemberRoster.AddToCounts(item.Character, 0, insertAtFront: false, -item.WoundedNumber);
			}
			mainHero.AddSkillXp(DefaultSkills.Medicine, 600f * num);
			Hero hero = Company.I.Officer("physician");
			hero?.AddSkillXp(DefaultSkills.Medicine, 500f * num);
			Artifact(null, string.Concat(h.FirstName, "'s book of remedies"), string.Concat("every cure ", h.Name, " has seen work, written down", text));
			text4 = string.Concat(h.Name, " gives you a book of remedies - and every wounded man in the company is back on his feet.\n\n(Medicine experience for you", (hero == null) ? string.Empty : " and your physician", ".)");
			break;
		}
		case "captain":
			mainHero.AddSkillXp(DefaultSkills.Tactics, 700f * num);
			mainHero.AddSkillXp(DefaultSkills.Leadership, 400f * num);
			foreach (TroopRosterElement item2 in (from x in MobileParty.MainParty.MemberRoster.GetTroopRoster()
				where x.Character != null && !x.Character.IsHero
				select x).ToList())
			{
				MobileParty.MainParty.MemberRoster.AddXpToTroop(item2.Character, (int)(150f * num * (float)item2.Number));
			}
			Artifact(null, string.Concat(h.FirstName, "'s book of war"), string.Concat("written by ", h.Name, " for ", mainHero.Name, "'s company", text));
			text4 = string.Concat(h.Name, " has the whole company drilling by the new way before you've finished reading it.\n\n(Tactics and Leadership experience, and experience for every man.)");
			break;
		case "cook":
			foreach (Hero item3 in Life.Companions())
			{
				Life.Rel(item3, (int)(5f * num));
			}
			foreach (Hero item4 in Life.Near(lordsOnly: true).Take(8))
			{
				Life.Rel(item4, (int)(4f * num));
			}
			Life.I.Stress(-10);
			try
			{
				MobileParty.MainParty.RecentEventsMorale += 15f * num;
			}
			catch
			{
			}
			World.I.Tell("held a feast for " + His(mainHero) + " company that people are still talking about", 1);
			text4 = Any(new string[2] { "Three courses, then six, then you lose count. The men will talk of it for years.", "Roast swan, lampreys in pie, honeyed figs. Someone weeps into the pie. It's that good." }) + "\n\n(Morale up, stress down, and everyone at the table thinks better of you.)";
			break;
		default:
		{
			try
			{
				GainRenownAction.Apply(mainHero, 4f * num);
				MobileParty.MainParty.RecentEventsMorale += 10f * num;
			}
			catch
			{
			}
			string text3 = Any(new string[5] { "\"Steel and Starlight!\"", "\"The Morning Comes!\"", "\"Stand Fast!\"", "\"For the Fallen!\"", "\"None Shall Pass Unbroken!\"" });
			Artifact(null, "the company banner, made by " + h.FirstName, string.Concat("sewn by ", h.Name, ", with the war cry ", text3, text));
			text4 = string.Concat(h.Name, " unfurls it in the wind: your banner, and a war cry to go with it - ", text3, ". The men roar it back.\n\n(Renown and morale up. The banner is now one of your artifacts.)");
			break;
		}
		}
		World.Remember(string.Concat(h.Name, " finished an inspired work for ", mainHero.Name, "."), new Hero[1] { h });
		Pace.Inquiry(new InquiryData("An inspired work", text4, isAffirmativeOptionShown: true, isNegativeOptionShown: false, "Remarkable", null, null, null, string.Empty), pause: true);
	}

	internal ItemObject MasterworkItem(string kind)
	{
		try
		{
			CultureObject c = Hero.MainHero.Culture;
			bool flag = MBRandom.RandomFloat < 0.5f;
			Func<ItemObject, bool> fits = ((kind == "bowyer") ? ((Func<ItemObject, bool>)((ItemObject i) => i.ItemType == ItemObject.ItemTypeEnum.Bow || i.ItemType == ItemObject.ItemTypeEnum.Crossbow)) : ((kind == "horse") ? ((Func<ItemObject, bool>)((ItemObject i) => i.ItemType == ItemObject.ItemTypeEnum.Horse && i.HorseComponent != null && !i.HorseComponent.IsPackAnimal)) : ((!flag) ? ((Func<ItemObject, bool>)((ItemObject i) => i.ItemType == ItemObject.ItemTypeEnum.BodyArmor && i.ArmorComponent != null && i.ArmorComponent.BodyArmor <= Cfg.S.ArmorerMaxBody)) : ((Func<ItemObject, bool>)((ItemObject i) => Rewards.WeaponType(i) && (int)(i.Tier + 1) <= Cfg.S.ArmorerMaxWeaponTier)))));
			List<ItemObject> list = (from i in MBObjectManager.Instance.GetObjectTypeList<ItemObject>()
				where i != null && i.Value > 0 && !i.NotMerchandise && (i.Culture == c || i.Culture == null) && !Rewards.Forbidden.IsMatch(((!(i.Name != null)) ? string.Empty : i.Name.ToString()) + " " + i.StringId) && fits(i)
				select i).ToList();
			if (list.Count == 0)
			{
				list = (from i in MBObjectManager.Instance.GetObjectTypeList<ItemObject>()
					where i != null && i.Value > 0 && !Rewards.Forbidden.IsMatch(((!(i.Name != null)) ? string.Empty : i.Name.ToString()) + " " + i.StringId) && fits(i)
					select i).ToList();
			}
			return (from _ in list.OrderByDescending((ItemObject i) => i.Value).Take(8)
				orderby MBRandom.RandomFloat
				select _).FirstOrDefault();
		}
		catch
		{
			return null;
		}
	}

	internal static T Any<T>(IList<T> l)
	{
		return l[MBRandom.RandomInt(l.Count)];
	}

	internal static bool Check(SkillObject s, int need)
	{
		return Hero.MainHero.GetSkillValue(s) + MBRandom.RandomInt(80) >= need;
	}

	internal static void Gold(int n)
	{
		if (n < 0)
		{
			Hero.MainHero.ChangeHeroGold(-Math.Min(Hero.MainHero.Gold, -n));
		}
		else
		{
			Hero.MainHero.ChangeHeroGold(n);
		}
	}

	internal static bool CanPay(int n)
	{
		return Hero.MainHero.Gold >= n;
	}

	internal static void Popup(string title, string text)
	{
		Pace.Inquiry(new InquiryData(title, text, isAffirmativeOptionShown: true, isNegativeOptionShown: false, "Continue", null, null, null, string.Empty), pause: true);
	}

	internal static int KillMen(int n)
	{
		int num = 0;
		TroopRoster memberRoster = MobileParty.MainParty.MemberRoster;
		for (int i = 0; i < n; i++)
		{
			List<TroopRosterElement> list = (from x in memberRoster.GetTroopRoster()
				where x.Character != null && !x.Character.IsHero && x.Number > 0
				select x).ToList();
			if (list.Count == 0)
			{
				break;
			}
			memberRoster.AddToCounts(Any(list).Character, -1);
			num++;
		}
		return num;
	}

	internal static void AddMen(int n)
	{
		try
		{
			CharacterObject basicTroop = Hero.MainHero.Culture.BasicTroop;
			if (basicTroop != null)
			{
				MobileParty.MainParty.MemberRoster.AddToCounts(basicTroop, n);
			}
		}
		catch
		{
		}
	}

	internal static Hero BestCompanion(SkillObject s)
	{
		return (from h in Life.Companions()
			where h.IsPlayerCompanion
			orderby h.GetSkillValue(s) descending
			select h).FirstOrDefault();
	}

	internal static string N(Hero h)
	{
		return (h == null) ? "someone" : h.Name.ToString();
	}

	internal static bool AtSeat()
	{
		Settlement currentSettlement = Settlement.CurrentSettlement;
		return currentSettlement != null && (currentSettlement.IsTown || currentSettlement.IsCastle);
	}

	internal static string RoadHealer()
	{
		return Any(new string[5] { "a hedge healer", "a woods witch from the hills", "a travelling septa who knows herbs", "a barber-surgeon", "an old camp-follower who's set a hundred bones" });
	}

	internal void Progress(Hero t, int n)
	{
		for (int i = 0; i < _schemesMine.Count; i++)
		{
			string[] array = _schemesMine[i].Split('|');
			if (!(array[1] != t.StringId))
			{
				int.TryParse(array[2], out var result);
				_schemesMine[i] = array[0] + "|" + array[1] + "|" + Math.Max(0, Math.Min(99, result + n)) + "|" + array[3];
			}
		}
		if (n != 0)
		{
			if (Ledger.On)
			{
				Ledger.Add("scheme:" + t.Name, n);
				return;
			}
			Cfg.Say(string.Concat("Your scheme against ", t.Name, ": ", (n <= 0) ? string.Empty : "+", n, "%."));
		}
	}

	internal void EndScheme(Hero t)
	{
		_schemesMine.RemoveAll((string s) => s.Split('|')[1] == t.StringId);
	}

	internal void MaybeCaught(Hero t, string kind, float chance)
	{
		if (MBRandom.RandomFloat < chance)
		{
			EndScheme(t);
			Caught(t, kind);
		}
	}

	internal void SchemeEvent(Hero t, string kind)
	{
		if (t == null)
		{
			return;
		}
		List<Action> list = new List<Action>();
		bool flag = kind == "befriend" || kind == "sway";
		bool flag2 = kind == "secrets";
		bool flag3 = kind == "discredit" || kind == "alienate";
		bool flag4 = kind == "rob";
		if (flag)
		{
			list.AddRange(new Action[10]
			{
				delegate
				{
					SeHunt(t);
				},
				delegate
				{
					SeDine(t);
				},
				delegate
				{
					SeQuarrel(t);
				},
				delegate
				{
					SeSickKin(t);
				},
				delegate
				{
					SeDice(t);
				},
				delegate
				{
					SeDebt(t);
				},
				delegate
				{
					SeSong(t);
				},
				delegate
				{
					SeYoungSword(t);
				},
				delegate
				{
					SeToast(t);
				},
				delegate
				{
					SeGift(t);
				}
			});
		}
		if (flag2)
		{
			list.AddRange(new Action[7]
			{
				delegate
				{
					SeSteward(t, kind);
				},
				delegate
				{
					SeLetters(t, kind);
				},
				delegate
				{
					SeOldServant(t);
				},
				delegate
				{
					SeMaester(t, kind);
				},
				delegate
				{
					SeFollow(t, kind);
				},
				delegate
				{
					SeBrothel(t);
				},
				delegate
				{
					SeOtherDigger(t, kind);
				}
			});
		}
		if (flag3)
		{
			list.AddRange(new Action[6]
			{
				delegate
				{
					SeMockSong(t);
				},
				delegate
				{
					SeForge(t, kind);
				},
				delegate
				{
					SeBrawl(t);
				},
				delegate
				{
					SeSermon(t);
				},
				delegate
				{
					SeTrueGrievance(t);
				},
				delegate
				{
					SeKindness(t);
				}
			});
		}
		if (flag4)
		{
			list.AddRange(new Action[4]
			{
				delegate
				{
					SeSteward(t, kind);
				},
				delegate
				{
					SeVault(t);
				},
				delegate
				{
					SeCaravan(t);
				},
				delegate
				{
					SeFollow(t, kind);
				}
			});
		}
		if (!flag)
		{
			list.AddRange(new Action[2]
			{
				delegate
				{
					SeAgent(t, kind);
				},
				delegate
				{
					SeConscience(t, kind);
				}
			});
		}
		list.AddRange(new Action[3]
		{
			delegate
			{
				SeWary(t, kind);
			},
			delegate
			{
				SeGoBetween(t, kind);
			},
			delegate
			{
				SeRumorOfYou(t, kind);
			}
		});
		try
		{
			Any(list)();
		}
		catch (Exception ex)
		{
			Cfg.Log("scheme event: " + ex);
		}
	}

	internal void SeHunt(Hero t)
	{
		string text = Any(new string[4]
		{
			"hawking along the river",
			"after a boar in the kingswood scrub",
			"after red deer at first light",
			"coursing hares with " + His(t) + " greyhounds"
		});
		Life.I.Choose("An invitation", string.Concat(t.Name, " is going ", text, " and asks if you'd ride along."), new List<Life.LifePick>
		{
			new Life.LifePick("Ride with " + Him(t), "Riding check. Good company is the quickest way to a friendship", delegate
			{
				Hero.MainHero.AddSkillXp(DefaultSkills.Riding, 150f);
				if (Check(DefaultSkills.Riding, 80))
				{
					Progress(t, 18);
					Popup("The hunt", string.Concat("You ride well and bring down your share. ", t.Name, " laughs and claps you on the back."));
				}
				else
				{
					Progress(t, 4);
					Life.I.Stress(5);
					Popup("The hunt", string.Concat("Your horse refuses a ditch and you go over its head. ", t.Name, " is kind about it - mostly."));
				}
			}),
			new Life.LifePick("Ride along, and let " + Him(t) + " take the best of it", "Calculating +, steady progress", delegate
			{
				Progress(t, 14);
				Life.I.TraitPts("Calculating", 5);
			}),
			(!Artem.Available) ? null : new Life.LifePick("Hunt it for real, together", "The quarry will be on the map - win the hunt within three days for a big step", delegate
			{
				if (!Hunts.I.SchemeHunt(t, Any(new string[2] { "deer", "boar" })))
				{
					Progress(t, 10);
				}
				else
				{
					Cfg.Say("The hunt is on - the quarry is on the map nearby.");
				}
			}),
			new Life.LifePick("Make an excuse", "No progress", delegate
			{
			})
		});
	}

	internal void SeDine(Hero t)
	{
		Life.I.Choose("A table", string.Concat("There's a chance to share a meal with ", t.Name, "."), new List<Life.LifePick>
		{
			new Life.LifePick("Host a proper supper (250 gold)", "Big progress", delegate
			{
				Gold(-250);
				Progress(t, 22);
			})
			{
				Can = () => CanPay(250)
			},
			new Life.LifePick("A cup together at the tavern (20 gold)", "Some progress", delegate
			{
				Gold(-20);
				Progress(t, 8);
			}),
			new Life.LifePick("Let " + Him(t) + " host you, and praise everything", "Charm check", delegate
			{
				Hero.MainHero.AddSkillXp(DefaultSkills.Charm, 100f);
				Progress(t, (!Check(DefaultSkills.Charm, 90)) ? 5 : 18);
			}),
			new Life.LifePick("Not tonight", string.Empty, delegate
			{
			})
		});
	}

	internal void SeQuarrel(Hero t)
	{
		Hero other = (from h in Life.Near(lordsOnly: true)
			where h != t && h.IsLord
			select h into _
			orderby MBRandom.RandomFloat
			select _).FirstOrDefault();
		string text = ((other == null) ? "a neighbour over a stretch of river" : other.Name.ToString());
		Life.I.Choose("A quarrel", string.Concat(t.Name, " is at odds with ", text, ", and ", He(t), " wants to know whose side you're on."), new List<Life.LifePick>
		{
			new Life.LifePick("Take " + His(t) + " side, loudly", "Big progress" + ((other == null) ? string.Empty : string.Concat("; ", other.Name, " won't like it")), delegate
			{
				Progress(t, 25);
				if (other != null)
				{
					Life.Rel(other, -10);
				}
			}),
			new Life.LifePick("Offer to make the peace between them", "Charm check; both may think better of you", delegate
			{
				Hero.MainHero.AddSkillXp(DefaultSkills.Charm, 200f);
				if (Check(DefaultSkills.Charm, 110))
				{
					Progress(t, 15);
					if (other != null)
					{
						Life.Rel(other, 5);
					}
					Life.I.TraitPts("Honor", 5);
				}
				else
				{
					Progress(t, -5);
				}
			}),
			new Life.LifePick("Stay out of it", string.Empty, delegate
			{
			})
		});
	}

	internal void SeSickKin(Hero t)
	{
		string text = Any(new string[7] { "son", "daughter", "wife", "husband", "mother", "old master-at-arms", "favourite niece" });
		Hero doc = Company.I.Officer("physician");
		Life.I.Choose("A sickroom", string.Concat(t.Name, "'s ", text, " has a fever that won't break."), new List<Life.LifePick>
		{
			new Life.LifePick((doc == null) ? "Tend them yourself" : string.Concat("Send ", doc.Name, " to them"), "Medicine check. If it goes well, " + He(t) + " won't forget it", delegate
			{
				if ((doc == null) ? Check(DefaultSkills.Medicine, 110) : (doc.GetSkillValue(DefaultSkills.Medicine) + MBRandom.RandomInt(80) >= 90))
				{
					Progress(t, 30);
					Life.Rel(t, 5);
					Life.I.TraitPts("Mercy", 10);
					Popup("The fever breaks", string.Concat("By morning the fever has broken. ", t.Name, " has tears in ", His(t), " eyes."));
				}
				else
				{
					Progress(t, 5);
					Popup("The fever", string.Concat("Nothing you do helps, but ", t.Name, " saw that you tried."));
				}
			}),
			new Life.LifePick("Pay for prayers at the sept (100 gold)", "Some progress", delegate
			{
				Gold(-100);
				Progress(t, 10);
				Life.I.TraitPts("Generosity", 5);
			})
			{
				Can = () => CanPay(100)
			},
			new Life.LifePick("Send your sympathies", string.Empty, delegate
			{
				Progress(t, 3);
			})
		});
	}

	internal void SeDice(Hero t)
	{
		Life.I.Choose("Dice", string.Concat(t.Name, " is at the dice and calls you over."), new List<Life.LifePick>
		{
			new Life.LifePick("Lose to " + Him(t) + " gracefully (150 gold)", "Progress, Calculating +", delegate
			{
				Gold(-150);
				Progress(t, 16);
				Life.I.TraitPts("Calculating", 5);
			})
			{
				Can = () => CanPay(150)
			},
			new Life.LifePick("Play to win", "Roguery check: win gold, little progress", delegate
			{
				if (Check(DefaultSkills.Roguery, 70))
				{
					Gold(150);
					Progress(t, 3);
				}
				else
				{
					Gold(-150);
					Progress(t, 6);
				}
			}),
			new Life.LifePick("Decline - dice are a fool's game", string.Empty, delegate
			{
			})
		});
	}

	internal void SeDebt(Hero t)
	{
		int g = MBRandom.RandomInt(4, 9) * 100;
		Life.I.Choose("A debt", string.Concat("You learn ", t.Name, " owes ", g, " gold to a moneylender, and the man is pressing."), new List<Life.LifePick>
		{
			new Life.LifePick("Pay it quietly (" + g + " gold)", "Very big progress, Generosity +", delegate
			{
				Gold(-g);
				Progress(t, 35);
				Life.I.TraitPts("Generosity", 10);
			})
			{
				Can = () => CanPay(g)
			},
			new Life.LifePick("Lean on the moneylender", "Valor +, some progress, Honor -", delegate
			{
				Progress(t, 15);
				Life.I.TraitPts("Valor", 5);
				Life.I.TraitPts("Honor", -5);
			}),
			new Life.LifePick("It's no affair of yours", string.Empty, delegate
			{
			})
		});
	}

	internal void SeSong(Hero t)
	{
		Hero singer = Life.Companions().FirstOrDefault((Hero h) => InspKind(h) == "singer");
		string song = Any(new string[5] { "\"The Dornishman's Wife\"", "\"Jonquil's Lament\"", "\"Florian and Jonquil\"", "\"The Bear and the Maiden Fair\"", "an old song about the Dance of the Dragons" });
		Life.I.Choose("A song", string.Concat(t.Name, " is fond of ", song, "."), new List<Life.LifePick>
		{
			(singer == null) ? new Life.LifePick("Hire a singer (80 gold)", "Progress", delegate
			{
				Gold(-80);
				Progress(t, 14);
			})
			{
				Can = () => CanPay(80)
			} : new Life.LifePick(string.Concat("Have ", singer.Name, " sing it for ", Him(t)), "Big progress", delegate
			{
				Progress(t, 20);
				Life.I.Bond(singer, 1);
			}),
			new Life.LifePick("Sing it yourself", "Charm check", delegate
			{
				if (Check(DefaultSkills.Charm, 100))
				{
					Progress(t, 22);
					World.I.Tell(string.Concat("sang ", song, " for ", t.Name, ", and sang it well"), 1);
				}
				else
				{
					Progress(t, 6);
					Life.I.Stress(5);
				}
			}),
			new Life.LifePick("Let it be", string.Empty, delegate
			{
			})
		});
	}

	internal void SeYoungSword(Hero t)
	{
		Life.I.Choose("A young sword", string.Concat("A boy of ", t.Name, "'s household watches you train every morning. ", t.Name, " asks if you'd show him a thing or two."), new List<Life.LifePick>
		{
			new Life.LifePick("Teach him properly, for a few mornings", "Progress, Valor +, Leadership xp", delegate
			{
				Progress(t, 18);
				Life.I.TraitPts("Valor", 5);
				Hero.MainHero.AddSkillXp(DefaultSkills.Leadership, 200f);
			}),
			new Life.LifePick("Knock him down and tell him to get up", "Some progress", delegate
			{
				Progress(t, 9);
			}),
			new Life.LifePick("You've no time", string.Empty, delegate
			{
				Progress(t, -3);
			})
		});
	}

	internal void SeToast(Hero t)
	{
		Life.I.Choose("A toast", "There's a feast in the hall, and a toast is called for. Eyes turn to you.", new List<Life.LifePick>
		{
			new Life.LifePick("Toast " + t.Name, "Charm check, progress", delegate
			{
				Hero.MainHero.AddSkillXp(DefaultSkills.Charm, 150f);
				Progress(t, (!Check(DefaultSkills.Charm, 80)) ? 6 : 15);
			}),
			new Life.LifePick(string.Concat("Toast your host, then ", t.Name, " - subtle"), "Calculating +, progress", delegate
			{
				Progress(t, 10);
				Life.I.TraitPts("Calculating", 5);
			}),
			new Life.LifePick("Toast the fallen", "Honor +", delegate
			{
				Life.I.TraitPts("Honor", 5);
				Progress(t, 4);
			})
		});
	}

	internal void SeGift(Hero t)
	{
		string text = Any(new string[6] { "a Myrish far-eye", "a cask of Arbor gold", "a hooded falcon", "a book of Andal histories", "a Lyseni silk cloak", "a fine pair of riding gloves" });
		Life.I.Choose("A fitting gift", string.Concat("You come across ", text, " - exactly the sort of thing ", t.Name, " would treasure. It costs 300 gold."), new List<Life.LifePick>
		{
			new Life.LifePick("Buy it and send it (300 gold)", "Big progress, Generosity +", delegate
			{
				Gold(-300);
				Progress(t, 24);
				Life.I.TraitPts("Generosity", 5);
			})
			{
				Can = () => CanPay(300)
			},
			new Life.LifePick("Haggle it down first", "Trade check", delegate
			{
				Hero.MainHero.AddSkillXp(DefaultSkills.Trade, 150f);
				int num = ((!Check(DefaultSkills.Trade, 90)) ? 280 : 150);
				if (CanPay(num))
				{
					Gold(-num);
					Progress(t, 22);
				}
			}),
			new Life.LifePick("Leave it", string.Empty, delegate
			{
			})
		});
	}

	internal void SeSteward(Hero t, string kind)
	{
		Life.I.Choose("A loose tongue", string.Concat(t.Name, "'s steward drinks at the same tavern you do, and he talks when he drinks."), new List<Life.LifePick>
		{
			new Life.LifePick("Keep his cup full (50 gold)", "Progress", delegate
			{
				Gold(-50);
				Progress(t, 20);
			}),
			new Life.LifePick("Lean on him once he's drunk", "Big progress, Honor -, he might talk", delegate
			{
				Progress(t, 30);
				Life.I.TraitPts("Honor", -5);
				MaybeCaught(t, kind, 0.12f);
			}),
			new Life.LifePick("Let him drink in peace", string.Empty, delegate
			{
			})
		});
	}

	internal void SeLetters(Hero t, string kind)
	{
		Life.I.Choose("Letters", string.Concat("You learn ", t.Name, " keeps ", His(t), " letters in a chest in ", His(t), " solar, and the room is empty during the evening meal."), new List<Life.LifePick>
		{
			new Life.LifePick("Slip in yourself", "Roguery check: a big step or you're caught", delegate
			{
				Hero.MainHero.AddSkillXp(DefaultSkills.Roguery, 200f);
				if (Check(DefaultSkills.Roguery, 100))
				{
					Progress(t, 35);
				}
				else
				{
					EndScheme(t);
					Caught(t, kind);
				}
			}),
			new Life.LifePick("Bribe a chambermaid (250 gold)", "Progress, small risk", delegate
			{
				Gold(-250);
				Progress(t, 25);
				MaybeCaught(t, kind, 0.06f);
			})
			{
				Can = () => CanPay(250)
			},
			new Life.LifePick("Too much risk", string.Empty, delegate
			{
			})
		});
	}

	internal void SeOldServant(Hero t)
	{
		Life.I.Choose("A grudge", string.Concat("An old servant, turned out of ", t.Name, "'s household after thirty years, is begging near the gate. He has things to say."), new List<Life.LifePick>
		{
			new Life.LifePick("Hear him out and give him coin (100 gold)", "Big progress, Mercy +", delegate
			{
				Gold(-100);
				Progress(t, 25);
				Life.I.TraitPts("Mercy", 5);
			}),
			new Life.LifePick("Hear him out, and give him nothing", "Progress, Mercy -", delegate
			{
				Progress(t, 18);
				Life.I.TraitPts("Mercy", -5);
			}),
			new Life.LifePick("Find him a place in your company", "Progress, Generosity +", delegate
			{
				Progress(t, 20);
				Life.I.TraitPts("Generosity", 5);
				AddMen(1);
			})
		});
	}

	internal void SeMaester(Hero t, string kind)
	{
		if (!t.IsLord)
		{
			Life.I.Choose("A clerk", string.Concat(t.Name, "'s clerk keeps the accounts, and hates his master."), new List<Life.LifePick>
			{
				new Life.LifePick("Bribe him (200 gold)", "Big progress", delegate
				{
					Gold(-200);
					Progress(t, 30);
					MaybeCaught(t, kind, 0.05f);
				})
				{
					Can = () => CanPay(200)
				},
				new Life.LifePick("Promise him a place in your service", "Progress", delegate
				{
					Progress(t, 18);
				}),
				new Life.LifePick("Leave him to his ledgers", string.Empty, delegate
				{
				})
			});
			return;
		}
		Life.I.Choose("A grey man", string.Concat(t.Name, "'s maester keeps the accounts up at ", His(t), " seat. He has the look of a man who wishes he'd stayed at the Citadel."), new List<Life.LifePick>
		{
			new Life.LifePick("Bribe him (400 gold)", "Very big progress", delegate
			{
				Gold(-400);
				Progress(t, 40);
				MaybeCaught(t, kind, 0.05f);
			})
			{
				Can = () => CanPay(400)
			},
			new Life.LifePick("Appeal to his conscience", "Charm check", delegate
			{
				Hero.MainHero.AddSkillXp(DefaultSkills.Charm, 150f);
				if (Check(DefaultSkills.Charm, 120))
				{
					Progress(t, 25);
				}
				else
				{
					MaybeCaught(t, kind, 0.25f);
				}
			}),
			new Life.LifePick("Leave him to his ledgers", string.Empty, delegate
			{
			})
		});
	}

	internal void SeFollow(Hero t, string kind)
	{
		Life.I.Choose("By night", string.Concat(t.Name, " leaves by a side gate after dark, hooded, alone."), new List<Life.LifePick>
		{
			new Life.LifePick("Follow", "Roguery check", delegate
			{
				Hero.MainHero.AddSkillXp(DefaultSkills.Roguery, 150f);
				if (Check(DefaultSkills.Roguery, 90))
				{
					Progress(t, 30);
				}
				else
				{
					MaybeCaught(t, kind, 0.4f);
				}
			}),
			new Life.LifePick("Send your best man after " + Him(t), "Progress, less risk", delegate
			{
				BestCompanion(DefaultSkills.Roguery)?.AddSkillXp(DefaultSkills.Roguery, 200f);
				Progress(t, 18);
				MaybeCaught(t, kind, 0.1f);
			}),
			new Life.LifePick("Let " + Him(t) + " go", string.Empty, delegate
			{
			})
		});
	}

	internal void SeBrothel(Hero t)
	{
		Life.I.Choose("A house on the waterfront", "The woman who keeps the pillow house by the docks hears everything worth hearing. Everything costs.", new List<Life.LifePick>
		{
			new Life.LifePick("Pay her (150 gold)", "Big progress, Honor -", delegate
			{
				Gold(-150);
				Progress(t, 25);
				Life.I.TraitPts("Honor", -5);
			})
			{
				Can = () => CanPay(150)
			},
			new Life.LifePick("Offer her protection instead", "Progress, Valor +", delegate
			{
				Progress(t, 15);
				Life.I.TraitPts("Valor", 5);
			}),
			new Life.LifePick("Not that sort of place", "Honor +", delegate
			{
				Life.I.TraitPts("Honor", 5);
			})
		});
	}

	internal void SeOtherDigger(Hero t, string kind)
	{
		Life.I.Choose("Someone else is digging", string.Concat("You're not the only one looking into ", t.Name, ". A sallow man in a merchant's cloak has been asking the same questions."), new List<Life.LifePick>
		{
			new Life.LifePick("Share what you know", "Big progress - but he knows it too", delegate
			{
				Progress(t, 30);
				MaybeCaught(t, kind, 0.1f);
			}),
			new Life.LifePick("Warn " + t.Name, "Ends your scheme, Honor +, relation +15", delegate
			{
				EndScheme(t);
				Life.Rel(t, 15);
				Life.I.TraitPts("Honor", 10);
				Popup("A warning", string.Concat(t.Name, " goes pale, then grips your hand. ", Rewards.Cap(He(t)), " won't forget this."));
			}),
			new Life.LifePick("Scare him off", "Valor +", delegate
			{
				Life.I.TraitPts("Valor", 5);
				Progress(t, 8);
			})
		});
	}

	internal void SeMockSong(Hero t)
	{
		Life.I.Choose("A cruel song", string.Concat("A singer in the common room says he can make a song about ", t.Name, " that every alehouse will be howling by the new moon."), new List<Life.LifePick>
		{
			new Life.LifePick("Pay him (200 gold)", "Big progress, the whispers travel faster", delegate
			{
				Gold(-200);
				Progress(t, 30);
				Life.I.TraitPts("Honor", -5);
			})
			{
				Can = () => CanPay(200)
			},
			new Life.LifePick("Write the verses yourself", "Charm check", delegate
			{
				if (Check(DefaultSkills.Charm, 100))
				{
					Progress(t, 28);
				}
				else
				{
					Progress(t, 6);
				}
			}),
			new Life.LifePick("That's too low even for this", "Honor +", delegate
			{
				Life.I.TraitPts("Honor", 5);
			})
		});
	}

	internal void SeForge(Hero t, string kind)
	{
		Life.I.Choose("A letter", string.Concat("A letter in ", t.Name, "'s hand, to the wrong person, saying the wrong things, would do more than a year of whispers."), new List<Life.LifePick>
		{
			new Life.LifePick("Forge it", "Roguery check: a huge step, or disaster", delegate
			{
				Hero.MainHero.AddSkillXp(DefaultSkills.Roguery, 250f);
				if (Check(DefaultSkills.Roguery, 120))
				{
					Progress(t, 45);
					Life.I.TraitPts("Honor", -15);
				}
				else
				{
					EndScheme(t);
					Caught(t, kind);
				}
			}),
			new Life.LifePick("Pay a clerk to forge it (500 gold)", "Big progress, some risk", delegate
			{
				Gold(-500);
				Progress(t, 35);
				Life.I.TraitPts("Honor", -15);
				MaybeCaught(t, kind, 0.15f);
			})
			{
				Can = () => CanPay(500)
			},
			new Life.LifePick("No", "Honor +", delegate
			{
				Life.I.TraitPts("Honor", 5);
			})
		});
	}

	internal void SeBrawl(Hero t)
	{
		Life.I.Choose("A brawl", string.Concat("A pair of sellswords will start a brawl in the market wearing ", t.Name, "'s colours, for coin."), new List<Life.LifePick>
		{
			new Life.LifePick("Pay them (100 gold)", "Progress, Honor -", delegate
			{
				Gold(-100);
				Progress(t, 20);
				Life.I.TraitPts("Honor", -5);
				MaybeCaught(t, "discredit", 0.08f);
			}),
			new Life.LifePick("Send them off", string.Empty, delegate
			{
			})
		});
	}

	internal void SeSermon(Hero t)
	{
		Life.I.Choose("The pulpit", "The septon of the town sept is preaching on pride next sevenday. A donation might turn his thoughts to a particular proud man.", new List<Life.LifePick>
		{
			new Life.LifePick("Donate (300 gold)", "Big progress", delegate
			{
				Gold(-300);
				Progress(t, 28);
				Life.I.TraitPts("Honor", -5);
			})
			{
				Can = () => CanPay(300)
			},
			new Life.LifePick("Leave the gods out of it", "Honor +", delegate
			{
				Life.I.TraitPts("Honor", 5);
			})
		});
	}

	internal void SeTrueGrievance(Hero t)
	{
		string text = Any(new string[4] { "burned her husband's mill over a boundary stone", "hanged his brother without a trial", "took their land for a hunting park", "never paid for a season's grain" });
		Life.I.Choose("A true grievance", string.Concat("A villager says ", t.Name, " ", text, ". It's true, and no one has ever listened."), new List<Life.LifePick>
		{
			new Life.LifePick("Help them be heard in the hall", "Big progress, Honor + (it's the truth)", delegate
			{
				Progress(t, 30);
				Life.I.TraitPts("Honor", 10);
				Life.I.TraitPts("Mercy", 5);
			}),
			new Life.LifePick("Use the story, not them", "Progress, Calculating +", delegate
			{
				Progress(t, 18);
				Life.I.TraitPts("Calculating", 5);
			}),
			new Life.LifePick("Give them coin and leave it (50 gold)", "Mercy +", delegate
			{
				Gold(-50);
				Life.I.TraitPts("Mercy", 5);
			})
		});
	}

	internal void SeKindness(Hero t)
	{
		Life.I.Choose("A good deed", string.Concat(t.Name, " has just done something generous in front of the whole town - fed the poor at ", His(t), " own table. The whispers aren't sticking."), new List<Life.LifePick>
		{
			new Life.LifePick("Wait for it to be forgotten", "Setback", delegate
			{
				Progress(t, -10);
			}),
			new Life.LifePick("Say it was bought goodwill", "Charm check", delegate
			{
				if (Check(DefaultSkills.Charm, 100))
				{
					Progress(t, 10);
				}
				else
				{
					Progress(t, -20);
				}
			}),
			new Life.LifePick("Maybe you've misjudged " + Him(t), "Abandon it, Honor +", delegate
			{
				EndScheme(t);
				Life.I.TraitPts("Honor", 10);
			})
		});
	}

	internal void SeVault(Hero t)
	{
		Life.I.Choose("The strongroom", string.Concat("You've found where ", t.Name, " keeps ", His(t), " gold: a strongroom under the old tower, two guards, one key."), new List<Life.LifePick>
		{
			new Life.LifePick("Copy the key", "Roguery check: big step", delegate
			{
				if (Check(DefaultSkills.Roguery, 110))
				{
					Progress(t, 40);
				}
				else
				{
					MaybeCaught(t, "rob", 0.35f);
				}
			}),
			new Life.LifePick("Bribe one guard (300 gold)", "Progress", delegate
			{
				Gold(-300);
				Progress(t, 25);
				MaybeCaught(t, "rob", 0.1f);
			})
			{
				Can = () => CanPay(300)
			},
			new Life.LifePick("Watch and wait", "Some progress", delegate
			{
				Progress(t, 8);
			})
		});
	}

	internal void SeCaravan(Hero t)
	{
		Life.I.Choose("A strongbox on the road", string.Concat(t.Name, " is sending a strongbox to ", His(t), " liege, guarded by four men."), new List<Life.LifePick>
		{
			new Life.LifePick("Take it on the road", "Valor +, gold now (600), ends the scheme, risky", delegate
			{
				EndScheme(t);
				if (MBRandom.RandomFloat < 0.3f)
				{
					Caught(t, "rob");
				}
				else
				{
					Gold(600);
					Life.I.TraitPts("Honor", -15);
					Life.I.TraitPts("Valor", 5);
					Popup("The strongbox", "Four men, a short fight, and a box of gold. 600 gold is yours.");
				}
			}),
			new Life.LifePick("Let it go - the strongroom is the prize", string.Empty, delegate
			{
				Progress(t, 5);
			})
		});
	}

	internal void SeAgent(Hero t, string kind)
	{
		Hero c = BestCompanion(DefaultSkills.Roguery);
		if (c == null)
		{
			SeWary(t, kind);
			return;
		}
		Life.I.StageOrChoose("scheme_agent", c, "tavern", string.Concat("You know about ", Hero.MainHero.Name, "'s quiet business with ", t.Name, ". CoOffer to take over the dirty part yourself - you're better at it."), "An offer", string.Concat(c.Name, " draws you aside: ", Rewards.Cap(He(c)), " knows what you're about with ", t.Name, ", and offers to do the dirty part."), new List<Life.LifePick>
		{
			new Life.LifePick("Let " + Him(c) + " handle it", "Big progress, " + N(c) + " gains Roguery", delegate
			{
				Progress(t, 28);
				c.AddSkillXp(DefaultSkills.Roguery, 300f);
				Life.I.Bond(c, 1);
			}),
			new Life.LifePick("Work together", "Progress, less risk", delegate
			{
				Progress(t, 18);
				Life.I.Bond(c, 1);
			}),
			new Life.LifePick("Keep " + Him(c) + " out of it", string.Empty, delegate
			{
			})
		});
	}

	internal void SeConscience(Hero t, string kind)
	{
		Hero c = (from h in Life.Companions()
			where h.IsPlayerCompanion
			orderby h.GetTraitLevel(DefaultTraits.Honor) descending
			select h).FirstOrDefault();
		if (c == null || c.GetTraitLevel(DefaultTraits.Honor) <= 0)
		{
			SeWary(t, kind);
			return;
		}
		Life.I.StageOrChoose("scheme_conscience", c, "camp", string.Concat("You've found out what ", Hero.MainHero.Name, " is doing to ", t.Name, " and it sits wrong with you. Say so, honestly."), "Second thoughts", string.Concat(c.Name, " has found out what you're doing to ", t.Name, ", and ", He(c), " doesn't like it."), new List<Life.LifePick>
		{
			new Life.LifePick("You're right. I'll stop", "Ends the scheme, Honor +, bond +", delegate
			{
				EndScheme(t);
				Life.I.TraitPts("Honor", 10);
				Life.I.Bond(c, 2);
				Life.Rel(c, 5);
			}),
			new Life.LifePick("It's necessary", "Calculating +, " + N(c) + " is unhappy", delegate
			{
				Life.I.TraitPts("Calculating", 10);
				Life.I.Bond(c, -1);
				Life.Rel(c, -5);
			}),
			new Life.LifePick("Tell " + Him(c) + " to mind " + His(c) + " own business", "Bond -2", delegate
			{
				Life.I.Bond(c, -2);
				Life.Rel(c, -10);
			})
		});
	}

	internal void SeWary(Hero t, string kind)
	{
		Life.I.Choose("Wary", string.Concat(t.Name, " has grown wary - ", He(t), " watches you a beat too long when you come into a room."), new List<Life.LifePick>
		{
			new Life.LifePick("Lie low for a while", "Setback, but safe", delegate
			{
				Progress(t, -10);
			}),
			new Life.LifePick("Press on", "Small progress, risk of being caught", delegate
			{
				Progress(t, 5);
				if (kind != "befriend" && kind != "sway")
				{
					MaybeCaught(t, kind, 0.15f);
				}
				else
				{
					Progress(t, -8);
				}
			}),
			new Life.LifePick("Disarm " + Him(t) + " with frankness", "Charm check", delegate
			{
				if (Check(DefaultSkills.Charm, 110))
				{
					Progress(t, 10);
				}
				else
				{
					Progress(t, -15);
				}
			})
		});
	}

	internal void SeGoBetween(Hero t, string kind)
	{
		Life.I.Choose("A greedy go-between", "The man who's been carrying your messages wants more - 200 gold more, or he walks.", new List<Life.LifePick>
		{
			new Life.LifePick("Pay (200 gold)", string.Empty, delegate
			{
				Gold(-200);
			})
			{
				Can = () => CanPay(200)
			},
			new Life.LifePick("Threaten him", "Valor +, risk he talks", delegate
			{
				Life.I.TraitPts("Valor", 5);
				if (kind != "befriend" && kind != "sway")
				{
					MaybeCaught(t, kind, 0.2f);
				}
			}),
			new Life.LifePick("Let him walk", "Setback", delegate
			{
				Progress(t, -20);
			})
		});
	}

	internal void SeRumorOfYou(Hero t, string kind)
	{
		Life.I.Choose("Talk", string.Concat("Someone has told ", t.Name, " that you've been asking about ", Him(t), "."), new List<Life.LifePick>
		{
			new Life.LifePick("Deny it smoothly", "Charm check", delegate
			{
				if (!Check(DefaultSkills.Charm, 100))
				{
					if (kind == "befriend" || kind == "sway")
					{
						Progress(t, -10);
					}
					else
					{
						EndScheme(t);
						Caught(t, kind);
					}
				}
			}),
			new Life.LifePick("Own it: you admire " + Him(t), "Fine for friendship, awkward otherwise", delegate
			{
				if (kind == "befriend" || kind == "sway")
				{
					Progress(t, 12);
				}
				else
				{
					Progress(t, -15);
				}
			}),
			new Life.LifePick("Leave town for a few days", "Setback, safe", delegate
			{
				Progress(t, -12);
			})
		});
	}

	internal void PlagueEvent(Settlement s)
	{
		string name = Sickness.I.PlagueName;
		List<Action> list = new List<Action>();
		list.Add(delegate
		{
			PeDeathCart(s, name);
		});
		list.Add(delegate
		{
			PeQuack(s, name);
		});
		list.Add(delegate
		{
			PeMother(s, name);
		});
		list.Add(delegate
		{
			PeSeptons(s, name);
		});
		list.Add(delegate
		{
			PeSealGates(s, name);
		});
		list.Add(delegate
		{
			PeLooters(s, name);
		});
		list.Add(delegate
		{
			PeMenWantToGo(s, name);
		});
		list.Add(delegate
		{
			PeHerbs(s, name);
		});
		list.Add(delegate
		{
			PeVigil(s, name);
		});
		list.Add(delegate
		{
			PeMob(s, name);
		});
		list.Add(delegate
		{
			PeDyingMerchant(s, name);
		});
		list.Add(delegate
		{
			PeCompanionSick(s, name);
		});
		list.Add(delegate
		{
			PeBurning(s, name);
		});
		list.Add(delegate
		{
			PeEscort(s, name);
		});
		list.Add(delegate
		{
			PeOrphans(s, name);
		});
		list.Add(delegate
		{
			PeMaesterTheory(s, name);
		});
		list.Add(delegate
		{
			PeWell(s, name);
		});
		list.Add(delegate
		{
			PeLordFlees(s, name);
		});
		list.Add(delegate
		{
			PeHealerAsks(s, name);
		});
		list.Add(delegate
		{
			PeGravediggers(s, name);
		});
		List<Action> l = list;
		try
		{
			Any(l)();
		}
		catch (Exception ex)
		{
			Cfg.Log("plague event: " + ex);
		}
	}

	internal void PeDeathCart(Settlement s, string name)
	{
		Life.I.Choose("The death cart", "A death cart has lost a wheel in the street, and the bodies are spilled across the cobbles. The carter is weeping.", new List<Life.LifePick>
		{
			new Life.LifePick("Help him load them", "Mercy +, a small chance of fever", delegate
			{
				Life.I.TraitPts("Mercy", 10);
				Life.I.Stress(5);
				if (MBRandom.RandomFloat < 0.12f)
				{
					Later.Run(delegate
					{
						Life.I.Fever(fromWound: false);
					});
				}
			}),
			new Life.LifePick("Order your men to do it", "Mercy +, your men are at risk", delegate
			{
				Life.I.TraitPts("Mercy", 5);
				if (MBRandom.RandomFloat < 0.4f)
				{
					Cfg.Say(KillMen(MBRandom.RandomInt(1, 3)) + " of your men later sicken and die.");
				}
			}),
			new Life.LifePick("Go round", string.Empty, delegate
			{
			})
		});
	}

	internal void PeQuack(Settlement s, string name)
	{
		string text = Any(new string[5] { "powdered dragonbone", "a tincture of nightshade and honey", "a charm blessed by the red priests", "Qartheen 'shade water'", "a poultice of wolfsbane" });
		Life.I.Choose("A cure", "A man in a fine coat is selling " + text + " as a sure cure for " + name + ", at ten silver a flask. People are fighting to buy it.", new List<Life.LifePick>
		{
			new Life.LifePick("Expose him", "Honor +, Medicine check to prove it", delegate
			{
				if (Check(DefaultSkills.Medicine, 70) || Check(DefaultSkills.Charm, 100))
				{
					Life.I.TraitPts("Honor", 10);
					World.I.Tell("exposed a false plague cure in " + s.Name, 1, null, s);
				}
				else
				{
					Popup("The crowd", "The crowd doesn't want to hear it. Someone throws a stone.");
				}
			}),
			new Life.LifePick("Buy a flask for your men (50 gold)", "Stress - (it does nothing, but they feel better)", delegate
			{
				Gold(-50);
				Life.I.Stress(-5);
			}),
			new Life.LifePick("Ignore him", string.Empty, delegate
			{
			})
		});
	}

	internal void PeMother(Settlement s, string name)
	{
		Hero doc = Company.I.Officer("physician");
		Life.I.Choose("A mother", "A woman stops your horse, holding out a child with a burning face. She begs for any help at all.", new List<Life.LifePick>
		{
			new Life.LifePick((doc == null) ? "See to the child yourself" : string.Concat("Have ", doc.Name, " see to the child"), "Medicine check, Mercy +", delegate
			{
				bool flag = ((doc == null) ? Check(DefaultSkills.Medicine, 100) : (doc.GetSkillValue(DefaultSkills.Medicine) + MBRandom.RandomInt(80) >= 80));
				Life.I.TraitPts("Mercy", 10);
				if (flag)
				{
					World.I.Tell(string.Concat("saved a sick child in ", s.Name, " during ", name), 1, null, s);
					Popup("The child", "Two days later the fever breaks. The mother finds you to thank you, and can't speak.");
				}
				else
				{
					Life.I.Stress(10);
					Popup("The child", "The child dies the next morning. You did what you could.");
					if (doc == null && MBRandom.RandomFloat < 0.15f)
					{
						Later.Run(delegate
						{
							Life.I.Fever(fromWound: false);
						});
					}
				}
			}),
			new Life.LifePick("Give her coin for a healer (100 gold)", "Mercy +", delegate
			{
				Gold(-100);
				Life.I.TraitPts("Mercy", 5);
			}),
			new Life.LifePick("Ride on", "Mercy -, stress +", delegate
			{
				Life.I.TraitPts("Mercy", -10);
				Life.I.Stress(10);
			})
		});
	}

	internal void PeSeptons(Settlement s, string name)
	{
		Life.I.Choose("The septons", "The septons need strong backs to carry the sick into the sept, where they're laid on the floor in rows. They ask for your men.", new List<Life.LifePick>
		{
			new Life.LifePick("Lend ten men for a week", "Mercy ++, the town remembers, some men may die", delegate
			{
				Life.I.TraitPts("Mercy", 15);
				World.I.Tell(string.Concat("lent ", His(Hero.MainHero), " men to the septons of ", s.Name, " in the plague"), 1, null, s);
				foreach (Hero notable in s.Notables)
				{
					Life.Rel(notable, 5);
				}
				if (MBRandom.RandomFloat < 0.5f)
				{
					Cfg.Say(KillMen(MBRandom.RandomInt(1, 4)) + " of the men you lent have died of it.");
				}
			}),
			new Life.LifePick("Give silver instead (200 gold)", "Generosity +", delegate
			{
				Gold(-200);
				Life.I.TraitPts("Generosity", 10);
				foreach (Hero notable2 in s.Notables)
				{
					Life.Rel(notable2, 2);
				}
			})
			{
				Can = () => CanPay(200)
			},
			new Life.LifePick("Your men aren't for that", string.Empty, delegate
			{
			})
		});
	}

	internal void PeSealGates(Settlement s, string name)
	{
		Life.I.Choose("The gates", "The castellan wants to seal the gates - no one in or out until it's over. The people inside are frantic. He asks your opinion.", new List<Life.LifePick>
		{
			new Life.LifePick("Seal them - it saves the countryside", "Calculating +, Mercy -", delegate
			{
				Life.I.TraitPts("Calculating", 10);
				Life.I.TraitPts("Mercy", -5);
			}),
			new Life.LifePick("Keep them open - you can't cage people to die", "Mercy +", delegate
			{
				Life.I.TraitPts("Mercy", 10);
				foreach (Hero notable in s.Notables)
				{
					Life.Rel(notable, 3);
				}
			}),
			new Life.LifePick("Not your town, not your call", string.Empty, delegate
			{
			})
		});
	}

	internal void PeLooters(Settlement s, string name)
	{
		Life.I.Choose("Looters", "Men are stripping the houses of the dead - and of the dying, who can't stop them.", new List<Life.LifePick>
		{
			new Life.LifePick("Stop them", "Valor +, Honor +", delegate
			{
				Life.I.TraitPts("Valor", 10);
				Life.I.TraitPts("Honor", 5);
				World.I.Tell("drove off looters in plague-struck " + s.Name, 1, null, s);
				if (MBRandom.RandomFloat < 0.2f)
				{
					KillMen(1);
				}
			}),
			new Life.LifePick("Take a share yourself", "300 gold, Honor --", delegate
			{
				Gold(300);
				Life.I.TraitPts("Honor", -20);
				Life.I.TraitPts("Mercy", -10);
			}),
			new Life.LifePick("Look away", string.Empty, delegate
			{
				Life.I.Stress(5);
			})
		});
	}

	internal void PeMenWantToGo(Settlement s, string name)
	{
		Life.I.Choose("Mutters", "Your men are frightened. Some are talking about slipping away before " + name + " takes them.", new List<Life.LifePick>
		{
			new Life.LifePick("Speak to them", "Leadership check", delegate
			{
				Hero.MainHero.AddSkillXp(DefaultSkills.Leadership, 200f);
				if (!Check(DefaultSkills.Leadership, 90))
				{
					Cfg.Say(KillMen(MBRandom.RandomInt(2, 5)) + " men desert in the night.");
				}
			}),
			new Life.LifePick("Pay a bonus (200 gold)", "No one leaves", delegate
			{
				Gold(-200);
			})
			{
				Can = () => CanPay(200)
			},
			new Life.LifePick("Let any who want to go, go", "You lose some men", delegate
			{
				Cfg.Say(KillMen(MBRandom.RandomInt(3, 7)) + " men take you at your word.");
			})
		});
	}

	internal void PeHerbs(Settlement s, string name)
	{
		Life.I.Choose("Herbs", Sickness.I.MaesterName(s) + " has sent down word from the keep: he's out of everything - feverfew, willow bark, milk of the poppy - and asks if your company can ride out and gather what grows wild.", new List<Life.LifePick>
		{
			new Life.LifePick("Ride out yourself", "Medicine xp, Mercy +, less risk to your men here", delegate
			{
				Hero.MainHero.AddSkillXp(DefaultSkills.Medicine, 300f);
				Life.I.TraitPts("Mercy", 5);
				Sickness.I._plagueStance = s.StringId + "|careful";
			}),
			new Life.LifePick("Send your huntsman", "Less risk to your men here", delegate
			{
				Company.I.Officer("huntsman")?.AddSkillXp(DefaultSkills.Medicine, 200f);
				Sickness.I._plagueStance = s.StringId + "|careful";
			}),
			new Life.LifePick("No time", string.Empty, delegate
			{
			})
		});
	}

	internal void PeVigil(Settlement s, string name)
	{
		Life.I.Choose("A vigil", "There's a vigil at the sept tonight for everyone the town has lost. Your own men have lost friends too.", new List<Life.LifePick>
		{
			new Life.LifePick("Stand vigil with your men", "Stress -, your men take heart", delegate
			{
				Life.I.Stress(-10);
			}),
			new Life.LifePick("Pay for candles for every name (50 gold)", "Generosity +, stress -", delegate
			{
				Gold(-50);
				Life.I.TraitPts("Generosity", 5);
				Life.I.Stress(-5);
			}),
			new Life.LifePick("You've no use for vigils", string.Empty, delegate
			{
			})
		});
	}

	internal void PeMob(Settlement s, string name)
	{
		string who = Any(new string[5] { "a family of Braavosi merchants", "two Myrish lace-sellers", "a Summer Islander and his wife", "a band of mummers", "a woods witch from the hills" });
		Life.I.Choose("A mob", "Word has gone round that " + who + " brought " + name + " to town. A mob is gathering outside their door.", new List<Life.LifePick>
		{
			new Life.LifePick("Stand in the door", "Valor +, Mercy +, a tale", delegate
			{
				Life.I.TraitPts("Valor", 10);
				Life.I.TraitPts("Mercy", 10);
				World.I.Tell(string.Concat("faced down a mob in ", s.Name, " to protect ", who), 1, null, s);
			}),
			new Life.LifePick("Get them out quietly at night", "Mercy +, Calculating +", delegate
			{
				Life.I.TraitPts("Mercy", 5);
				Life.I.TraitPts("Calculating", 5);
			}),
			new Life.LifePick("Not your fight", "Mercy -, stress +", delegate
			{
				Life.I.TraitPts("Mercy", -10);
				Life.I.Stress(5);
			})
		});
	}

	internal void PeDyingMerchant(Settlement s, string name)
	{
		Life.I.Choose("A last wish", "A dying merchant asks you to carry his purse - 500 gold - to his daughter in another town. There's no one else he trusts.", new List<Life.LifePick>
		{
			new Life.LifePick("Swear to do it", "Honor ++", delegate
			{
				Life.I.TraitPts("Honor", 15);
				Popup("A promise", "You carry it to her. She weeps on the purse. It's a long ride, and it's the right thing.");
			}),
			new Life.LifePick("Swear to do it - and keep it", "500 gold, Honor ---", delegate
			{
				Gold(500);
				Life.I.TraitPts("Honor", -30);
				Life.I.Stress(10);
			}),
			new Life.LifePick("Refuse - you can't promise that", string.Empty, delegate
			{
			})
		});
	}

	internal void PeCompanionSick(Settlement s, string name)
	{
		Hero c = (from h in Life.Companions()
			where h.IsPlayerCompanion
			select h into _
			orderby MBRandom.RandomFloat
			select _).FirstOrDefault();
		if (c == null)
		{
			PeMenWantToGo(s, name);
			return;
		}
		Life.I.Choose("One of yours", string.Concat(c.Name, " has ", name, ". ", Rewards.Cap(He(c)), "'s shaking and soaked through, and asking for you."), new List<Life.LifePick>
		{
			new Life.LifePick("Sit with " + Him(c) + " through the worst", "Bond ++, you may catch it", delegate
			{
				Life.I.Bond(c, 3);
				Life.Rel(c, 10);
				Life.I.TraitPts("Mercy", 5);
				if (MBRandom.RandomFloat < 0.25f)
				{
					Later.Run(delegate
					{
						Life.I.Fever(fromWound: false);
					});
				}
				Popup(c.Name.ToString(), string.Concat("Three nights. On the fourth morning ", c.Name, " asks for bread, and you laugh for the first time in a week."));
			}),
			new Life.LifePick("Leave " + Him(c) + " to the physician", string.Empty, delegate
			{
				if (Company.I.Officer("physician") == null && MBRandom.RandomFloat < 0.15f)
				{
					c.HitPoints = Math.Max(1, c.HitPoints / 3);
					Cfg.Say(string.Concat(c.Name, " pulls through, barely."));
				}
			}),
			new Life.LifePick("Keep the rest of the company away from " + Him(c), "Calculating +, bond -", delegate
			{
				Life.I.TraitPts("Calculating", 5);
				Life.I.Bond(c, -1);
				Sickness.I._plagueStance = s.StringId + "|careful";
			})
		});
	}

	internal void PeBurning(Settlement s, string name)
	{
		Life.I.Choose("Fire", "They're burning the houses where the sickness was worst, and the fire has jumped a lane.", new List<Life.LifePick>
		{
			new Life.LifePick("Get your men on the buckets", "Valor +, a tale", delegate
			{
				Life.I.TraitPts("Valor", 5);
				World.I.Tell(string.Concat("fought the fire in ", s.Name, " in the plague year"), 1, null, s);
			}),
			new Life.LifePick("Pull back", string.Empty, delegate
			{
			})
		});
	}

	internal void PeEscort(Settlement s, string name)
	{
		Life.I.Choose("A rich man's offer", "A wealthy merchant offers 600 gold to have your men get him and his family past the guards and out of town.", new List<Life.LifePick>
		{
			new Life.LifePick("Take the coin", "600 gold, Honor -", delegate
			{
				Gold(600);
				Life.I.TraitPts("Honor", -10);
				if (MBRandom.RandomFloat < 0.25f)
				{
					foreach (Hero notable in s.Notables)
					{
						Life.Rel(notable, -5);
					}
				}
			}),
			new Life.LifePick("Refuse", "Honor +", delegate
			{
				Life.I.TraitPts("Honor", 5);
			})
		});
	}

	internal void PeOrphans(Settlement s, string name)
	{
		Life.I.Choose("Orphans", "A gaggle of children who've lost everyone follow your company through the streets.", new List<Life.LifePick>
		{
			new Life.LifePick("Pay the motherhouse to take them in (150 gold)", "Mercy +, Generosity +", delegate
			{
				Gold(-150);
				Life.I.TraitPts("Mercy", 10);
				Life.I.TraitPts("Generosity", 5);
			})
			{
				Can = () => CanPay(150)
			},
			new Life.LifePick("Take the oldest boys as camp hands", "Mercy +, a few new men", delegate
			{
				Life.I.TraitPts("Mercy", 5);
				AddMen(MBRandom.RandomInt(2, 4));
			}),
			new Life.LifePick("Shoo them off", "Mercy -", delegate
			{
				Life.I.TraitPts("Mercy", -5);
			})
		});
	}

	internal void PeMaesterTheory(Settlement s, string name)
	{
		Life.I.Choose("A theory", Sickness.I.MaesterName(s) + " believes " + name + " spreads through the water, not bad air. " + Sickness.Lord(s) + " won't listen to him, and he's come down from the keep to find someone who will.", new List<Life.LifePick>
		{
			new Life.LifePick("Listen - and have your men drink only boiled water", "Much less risk to your men here, Medicine xp", delegate
			{
				Sickness.I._plagueStance = s.StringId + "|careful";
				Hero.MainHero.AddSkillXp(DefaultSkills.Medicine, 200f);
			}),
			new Life.LifePick("Back him in front of the town", "Charm check, a tale if it works", delegate
			{
				if (Check(DefaultSkills.Charm, 110))
				{
					World.I.Tell("took up a maester's cause in plague-struck " + s.Name, 1, null, s);
				}
			}),
			new Life.LifePick("Nonsense", string.Empty, delegate
			{
			})
		});
	}

	internal void PeWell(Settlement s, string name)
	{
		Life.I.Choose("The well", "Someone has thrown a body down the common well.", new List<Life.LifePick>
		{
			new Life.LifePick("Have it hauled out and the well shut", "Mercy +, less risk to everyone", delegate
			{
				Life.I.TraitPts("Mercy", 5);
				Sickness.I._plagueStance = s.StringId + "|careful";
			}),
			new Life.LifePick("Find out who did it", "Roguery check, Honor +", delegate
			{
				if (Check(DefaultSkills.Roguery, 80))
				{
					Life.I.TraitPts("Honor", 5);
					Popup("The well", "A grieving son, out of his mind. You hand him to the septons, not the gallows.");
				}
			}),
			new Life.LifePick("Water your men elsewhere", string.Empty, delegate
			{
			})
		});
	}

	internal void PeLordFlees(Settlement s, string name)
	{
		Hero lord = ((s.OwnerClan == null) ? null : s.OwnerClan.Leader);
		Life.I.Choose("The lord's carriage", "The " + ((lord == null) ? "lord's" : string.Concat(lord.Name, "'s")) + " household is leaving by the north gate in a hurry, wagons piled high, while the town dies behind them.", new List<Life.LifePick>
		{
			new Life.LifePick("Block the gate and shame them", "Valor +, Honor +, the lord won't thank you", delegate
			{
				Life.I.TraitPts("Valor", 5);
				Life.I.TraitPts("Honor", 5);
				if (lord != null)
				{
					Life.Rel(lord, -10);
				}
				foreach (Hero notable in s.Notables)
				{
					Life.Rel(notable, 5);
				}
				World.I.Tell("shamed a fleeing lord at the gates of plague-struck " + s.Name, 1, null, s);
			}),
			new Life.LifePick("Ask them for grain for the town", "Charm check", delegate
			{
				if (Check(DefaultSkills.Charm, 110))
				{
					foreach (Hero notable2 in s.Notables)
					{
						Life.Rel(notable2, 5);
					}
					Life.I.TraitPts("Mercy", 5);
				}
			}),
			new Life.LifePick("Stand aside", string.Empty, delegate
			{
			})
		});
	}

	internal void PeHealerAsks(Settlement s, string name)
	{
		Hero c = Life.Companions().FirstOrDefault((Hero h) => InspKind(h) == "healer");
		if (c == null)
		{
			PeHerbs(s, name);
			return;
		}
		Life.I.StageOrChoose("plague_healer", c, "center", string.Concat("The town is dying of ", name, " and you can help. Ask ", Hero.MainHero.Name, " to let you stay and work among the sick for a few days."), "A healer's duty", string.Concat(c.Name, " wants to stay and work among the sick for a few days."), new List<Life.LifePick>
		{
			new Life.LifePick("Go - and take what you need", "Mercy ++, " + N(c) + " gains Medicine, risk to " + Him(c), delegate
			{
				Life.I.TraitPts("Mercy", 15);
				Life.I.Bond(c, 2);
				c.AddSkillXp(DefaultSkills.Medicine, 600f);
				World.I.Tell(string.Concat("let ", c.Name, " nurse the sick of ", s.Name), 1, null, s);
			}),
			new Life.LifePick("No - I can't lose you", "Bond +1, but " + He(c) + "'s unhappy", delegate
			{
				Life.I.Bond(c, 1);
				Life.Rel(c, -5);
			})
		});
	}

	internal void PeGravediggers(Settlement s, string name)
	{
		Life.I.Choose("Gravediggers", "The gravediggers have stopped work; they want double pay or they won't touch another body. The dead are piling up.", new List<Life.LifePick>
		{
			new Life.LifePick("Pay them yourself (150 gold)", "Generosity +, Mercy +", delegate
			{
				Gold(-150);
				Life.I.TraitPts("Generosity", 5);
				Life.I.TraitPts("Mercy", 5);
			})
			{
				Can = () => CanPay(150)
			},
			new Life.LifePick("Have your men dig", "Mercy +, risk to your men", delegate
			{
				Life.I.TraitPts("Mercy", 5);
				if (MBRandom.RandomFloat < 0.35f)
				{
					KillMen(MBRandom.RandomInt(1, 3));
				}
			}),
			new Life.LifePick("Not your concern", string.Empty, delegate
			{
			})
		});
	}

	internal void PlagueNews(Settlement origin, string name)
	{
		List<Action> list = new List<Action>();
		list.Add(delegate
		{
			Life.I.Choose("Refugees", string.Concat("A column of people fleeing ", name, " in ", origin.Name, " is on the road - carts, children, old folk on foot."), new List<Life.LifePick>
			{
				new Life.LifePick("Share your food (100 gold worth)", "Mercy +, Generosity +", delegate
				{
					Gold(-100);
					Life.I.TraitPts("Mercy", 5);
					Life.I.TraitPts("Generosity", 5);
				}),
				new Life.LifePick("Take on the strong ones as recruits", "A few new men - who might carry it", delegate
				{
					AddMen(MBRandom.RandomInt(3, 7));
					if (MBRandom.RandomFloat < 0.25f)
					{
						Later.Run(delegate
						{
							Cfg.Say(KillMen(MBRandom.RandomInt(1, 4)) + " of your men have fallen sick and died - the refugees brought it.");
						});
					}
				}),
				new Life.LifePick("Keep your distance", "Calculating +", delegate
				{
					Life.I.TraitPts("Calculating", 5);
				})
			});
		});
		list.Add(delegate
		{
			Life.I.Choose("A septon on the road", "A wandering septon is preaching that " + name + " is the Seven's judgement on the lords of the realm.", new List<Life.LifePick>
			{
				new Life.LifePick("Listen", "Stress -", delegate
				{
					Life.I.Stress(-5);
				}),
				new Life.LifePick("Argue with him", "Charm xp", delegate
				{
					Hero.MainHero.AddSkillXp(DefaultSkills.Charm, 150f);
				}),
				new Life.LifePick("Ride on", string.Empty, delegate
				{
				})
			});
		});
		list.Add(delegate
		{
			Life.I.Choose("A physician on the road", string.Concat("A physician fleeing ", origin.Name, " offers to teach you what he's learned of ", name, ", for his supper and a little silver."), new List<Life.LifePick>
			{
				new Life.LifePick("Pay him (150 gold)", "Medicine xp", delegate
				{
					Gold(-150);
					Hero.MainHero.AddSkillXp(DefaultSkills.Medicine, 500f);
					Company.I.Officer("physician")?.AddSkillXp(DefaultSkills.Medicine, 400f);
				})
				{
					Can = () => CanPay(150)
				},
				new Life.LifePick("Feed him and wish him well", "Mercy +", delegate
				{
					Life.I.TraitPts("Mercy", 5);
				})
			});
		});
		list.Add(delegate
		{
			Life.I.Choose("Grain", string.Concat("With ", name, " in ", origin.Name, ", grain merchants are hoarding. A merchant offers you a share of the profit if your men guard his granary."), new List<Life.LifePick>
			{
				new Life.LifePick("Take the job", "300 gold, Mercy -", delegate
				{
					Gold(300);
					Life.I.TraitPts("Mercy", -10);
				}),
				new Life.LifePick("Refuse", "Mercy +", delegate
				{
					Life.I.TraitPts("Mercy", 5);
				})
			});
		});
		list.Add(delegate
		{
			Hero f = Life.I.Friends().FirstOrDefault((Hero h) => Sickness.I.Sick(h.CurrentSettlement ?? h.HomeSettlement));
			if (f == null)
			{
				Cfg.Say(string.Concat("News on the road: ", name, " still spreads from ", origin.Name, "."));
			}
			else
			{
				Life.I.Choose("A letter", string.Concat("A letter from ", f.Name, ": ", He(f), "'s in the middle of ", name, ", and frightened."), new List<Life.LifePick>
				{
					new Life.LifePick("Send coin and a physician's advice (200 gold)", "Bond +", delegate
					{
						Gold(-200);
						Life.I.Bond(f, 2);
						Life.Rel(f, 5);
					})
					{
						Can = () => CanPay(200)
					},
					new Life.LifePick("Write back with all your heart", "Bond +", delegate
					{
						Life.I.Bond(f, 1);
					}),
					new Life.LifePick("Ride to " + Him(f), "Bond ++, Valor +", delegate
					{
						Life.I.Bond(f, 3);
						Life.I.TraitPts("Valor", 5);
						Cfg.Say(string.Concat("You'll find ", f.Name, " at ", (f.CurrentSettlement == null) ? "home" : f.CurrentSettlement.Name.ToString(), "."));
					})
				});
			}
		});
		List<Action> l = list;
		try
		{
			Any(l)();
		}
		catch (Exception ex)
		{
			Cfg.Log("plague news: " + ex);
		}
	}

	internal string InspKind2(Hero h)
	{
		string text = InspKind(h);
		if (text != null)
		{
			return text;
		}
		if (h.GetSkillValue(DefaultSkills.Bow) >= 150 || h.GetSkillValue(DefaultSkills.Crossbow) >= 150)
		{
			return "bowyer";
		}
		if (h.GetSkillValue(DefaultSkills.Riding) >= 150)
		{
			return "horse";
		}
		if (h.GetSkillValue(DefaultSkills.Tactics) >= 120)
		{
			return "captain";
		}
		if (h.GetSkillValue(DefaultSkills.Steward) >= 120)
		{
			return "cook";
		}
		if (h.GetSkillValue(DefaultSkills.Charm) >= 120)
		{
			return "herald";
		}
		return null;
	}

	internal void InspirationComplication(int idx)
	{
		string[] array = _inspired[idx].Split('|');
		Hero h = Radiant.RH(array[0]);
		if (h == null)
		{
			return;
		}
		string text = array[1];
		Action<string> flag = delegate(string f)
		{
			List<string> list3 = _inspired[idx].Split('|').ToList();
			while (list3.Count < 5)
			{
				list3.Add(string.Empty);
			}
			list3[4] = (list3[4] + "," + f).Trim(',');
			_inspired[idx] = string.Join("|", list3);
		};
		Action<int> delay = delegate(int d)
		{
			List<string> list2 = _inspired[idx].Split('|').ToList();
			double.TryParse(list2[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var result);
			list2[2] = (result + (double)(d * 24)).ToString(CultureInfo.InvariantCulture);
			_inspired[idx] = string.Join("|", list2);
		};
		int cost = ((!InspCost.ContainsKey(text)) ? 500 : InspCost[text]);
		string material = text switch
		{
			"smith" => Any(new string[3] { "Qohorik steel", "a seam of good ore from the Westerlands", "a master's anvil" }), 
			"scholar" => Any(new string[3] { "old texts from the Citadel", "a copy of a lost chronicle", "fine Myrish paper" }), 
			"singer" => Any(new string[2] { "a woodharp from Braavos", "a real story from someone who was there" }), 
			"bowyer" => "Dornish yew staves", 
			"horse" => "a stud fee for a famous sire", 
			"cook" => Any(new string[2] { "saffron and pepper from the Free Cities", "a dozen casks of Arbor red" }), 
			"herald" => "Lysene dyes and Myrish silk", 
			_ => "rare herbs from the Summer Isles", 
		};
		List<Action> list = new List<Action>();
		list.Add(delegate
		{
			Life.I.StageOrChoose("insp_more", h, "camp", string.Concat("Your inspired work for ", Hero.MainHero.Name, " needs more money than you thought: ", cost / 2, " gold more. Ask, a little embarrassed."), "More coin", string.Concat(h.Name, " needs another ", cost / 2, " gold to finish the work properly."), new List<Life.LifePick>
			{
				new Life.LifePick("Pay it (" + cost / 2 + " gold)", "The work will be finer", delegate
				{
					Gold(-cost / 2);
					flag("fine");
				})
				{
					Can = () => CanPay(cost / 2)
				},
				new Life.LifePick("Make do with what you have", "The work will be lesser", delegate
				{
					flag("poor");
				})
			});
		});
		list.Add(delegate
		{
			Life.I.StageOrChoose("insp_material", h, "camp", string.Concat("To make your work truly great you need ", material, ". Ask ", Hero.MainHero.Name, " for it."), "A rare thing", string.Concat(h.Name, " says it would be truly great with ", material, "."), new List<Life.LifePick>
			{
				new Life.LifePick("Get it (300 gold)", "The work will be finer", delegate
				{
					Gold(-300);
					flag("fine");
				})
				{
					Can = () => CanPay(300)
				},
				new Life.LifePick("Use what's to hand", string.Empty, delegate
				{
				})
			});
		});
		list.Add(delegate
		{
			Life.I.StageOrChoose("insp_doubt", h, "camp", string.Concat("You've lost faith in the work. It's no good. You think you should give it up. Tell ", Hero.MainHero.Name, " so, miserably."), "Doubt", string.Concat(h.Name, " has lost heart: the work is no good, ", He(h), " says, and wants to give it up."), new List<Life.LifePick>
			{
				new Life.LifePick("Talk " + Him(h) + " round", "Charm check: fine work if it lands", delegate
				{
					Hero.MainHero.AddSkillXp(DefaultSkills.Charm, 200f);
					if (Check(DefaultSkills.Charm, 100))
					{
						flag("fine");
						Life.I.Bond(h, 1);
					}
				}),
				new Life.LifePick("Give " + Him(h) + " a week of rest", "Takes longer", delegate
				{
					delay(7);
					Life.I.Bond(h, 1);
				}),
				new Life.LifePick("Tell " + Him(h) + " to stop whining and finish it", "Faster, but lesser", delegate
				{
					delay(-4);
					flag("poor");
					Life.Rel(h, -5);
				})
			});
		});
		list.Add(delegate
		{
			Life.I.Choose("A drinker", string.Concat(h.Name, " has been drinking through the work - long nights, red eyes, shouting at the camp boys."), new List<Life.LifePick>
			{
				new Life.LifePick("Have it out with " + Him(h), "Bond -1, the work goes on", delegate
				{
					Life.I.Bond(h, -1);
				}),
				new Life.LifePick("Cover for " + Him(h), "Bond +1, takes longer", delegate
				{
					Life.I.Bond(h, 1);
					delay(5);
				}),
				new Life.LifePick("Some do their best work drunk", "Who knows", delegate
				{
					flag((!(MBRandom.RandomFloat < 0.5f)) ? "poor" : "fine");
				})
			});
		});
		list.Add(delegate
		{
			Life.I.Choose("An accident", string.Concat("A fire in the camp has damaged ", h.Name, "'s work."), new List<Life.LifePick>
			{
				new Life.LifePick("Pay to start again (200 gold)", "Takes longer", delegate
				{
					Gold(-200);
					delay(7);
				})
				{
					Can = () => CanPay(200)
				},
				new Life.LifePick("Salvage what's left", "The work will be lesser", delegate
				{
					flag("poor");
				})
			});
		});
		list.Add(delegate
		{
			Hero lord = (from x in Life.Near(lordsOnly: true)
				where x.IsLord
				orderby x.Gold descending
				select x).FirstOrDefault();
			string text2 = ((lord == null) ? "a wealthy lord" : lord.Name.ToString());
			Life.I.Choose("An offer", string.Concat(text2, " has heard of ", h.Name, "'s work and offers ", cost * 2, " gold for it when it's done."), new List<Life.LifePick>
			{
				new Life.LifePick("Sell it (" + cost * 2 + " gold)", "No masterwork for you, but a fat purse; " + N(h) + " is hurt", delegate
				{
					Gold(cost * 2);
					flag("sold");
					Life.Rel(h, -5);
					if (lord != null)
					{
						Life.Rel(lord, 5);
					}
				}),
				new Life.LifePick("It's not for sale", N(h) + " is proud", delegate
				{
					Life.I.Bond(h, 1);
				})
			});
		});
		list.Add(delegate
		{
			Life.I.StageOrChoose("insp_dedicate", h, "camp", string.Concat("You want to dedicate the work you're making for ", Hero.MainHero.Name, ". Ask who it should be dedicated to."), "A dedication", string.Concat(h.Name, " asks to whom the work should be dedicated."), new List<Life.LifePick>
			{
				new Life.LifePick("To me", string.Empty, delegate
				{
					flag("ded_me");
				}),
				new Life.LifePick("To the fallen of the company", "Honor +", delegate
				{
					flag("ded_fallen");
					Life.I.TraitPts("Honor", 5);
				}),
				new Life.LifePick("To the Seven", string.Empty, delegate
				{
					flag("ded_seven");
				}),
				new Life.LifePick("To " + Him(h) + " - it's " + His(h) + " work", "Bond +2", delegate
				{
					flag("ded_maker");
					Life.I.Bond(h, 2);
				})
			});
		});
		list.Add(delegate
		{
			Hero rival = (from x in Life.Companions()
				where x != h && x.IsPlayerCompanion
				select x into _
				orderby MBRandom.RandomFloat
				select _).FirstOrDefault();
			if (rival == null)
			{
				Cfg.Say(string.Concat(h.Name, " is hard at work."));
			}
			else
			{
				Life.I.Choose("Mockery", string.Concat(rival.Name, " has been mocking ", h.Name, "'s work in front of the whole camp."), new List<Life.LifePick>
				{
					new Life.LifePick("Silence " + rival.Name, "Bond with " + N(h) + " +1, with " + N(rival) + " -1", delegate
					{
						Life.I.Bond(h, 1);
						Life.I.Bond(rival, -1);
					}),
					new Life.LifePick("Let them settle it themselves", "Either one might come out the better", delegate
					{
						if (MBRandom.RandomFloat < 0.5f)
						{
							flag("fine");
						}
						else
						{
							Life.I.Stress(3);
						}
					}),
					new Life.LifePick("Laugh along", "Bond with " + N(h) + " -1", delegate
					{
						Life.I.Bond(h, -1);
					})
				});
			}
		});
		list.Add(delegate
		{
			Life.I.Choose("Help wanted", string.Concat(h.Name, " would work faster with an extra pair of hands - one of your men, taken off duties."), new List<Life.LifePick>
			{
				new Life.LifePick("Lend a man", "Takes less time", delegate
				{
					delay(-5);
				}),
				new Life.LifePick("No", string.Empty, delegate
				{
				})
			});
		});
		list.Add(delegate
		{
			Life.I.Choose("A visit", string.Concat("A master of the craft from the nearest town comes to see ", h.Name, "'s work, and can't stop talking about it."), new List<Life.LifePick>
			{
				new Life.LifePick("Show it off", "A small tale", delegate
				{
					World.I.Tell("has a master craftsman's work under way in " + His(Hero.MainHero) + " camp", 1);
				}),
				new Life.LifePick("Keep it secret until it's done", string.Empty, delegate
				{
				})
			});
		});
		List<Action> l = list;
		try
		{
			Any(l)();
		}
		catch (Exception ex)
		{
			Cfg.Log("insp complication: " + ex);
		}
	}

	internal int ArtPick()
	{
		return (_artifacts.Count != 0) ? MBRandom.RandomInt(_artifacts.Count) : (-1);
	}

	internal string ArtName(int i)
	{
		string[] array = _artifacts[i].Split(new char[1] { '|' }, 4);
		return (array.Length <= 2) ? "it" : array[2];
	}

	internal void ArtAdd(int i, string line)
	{
		string[] array = _artifacts[i].Split(new char[1] { '|' }, 4);
		if (array.Length >= 4)
		{
			List<string> list = array[3].Split(';').ToList();
			list.Add(line.Replace(";", ",").Replace("|", "/"));
			if (list.Count > 7)
			{
				list.RemoveAt(1);
			}
			_artifacts[i] = array[0] + "|" + array[1] + "|" + array[2] + "|" + string.Join(";", list);
		}
	}

	internal void ArtLose(int i)
	{
		string[] array = _artifacts[i].Split(new char[1] { '|' }, 4);
		_artifacts.RemoveAt(i);
		if (array.Length < 2 || array[1].Length == 0)
		{
			return;
		}
		ItemObject @object = MBObjectManager.Instance.GetObject<ItemObject>(array[1]);
		if (@object == null)
		{
			return;
		}
		ItemRoster itemRoster = MobileParty.MainParty.ItemRoster;
		int num = itemRoster.FindIndexOfItem(@object);
		if (num >= 0)
		{
			itemRoster.AddToCounts(@object, -1);
			return;
		}
		Equipment battleEquipment = Hero.MainHero.BattleEquipment;
		for (int j = 0; j < 12; j++)
		{
			try
			{
				if (battleEquipment[(EquipmentIndex)j].Item == @object)
				{
					battleEquipment[(EquipmentIndex)j] = default(EquipmentElement);
					break;
				}
			}
			catch
			{
			}
		}
	}

	internal int ArtValue(int i)
	{
		string[] array = _artifacts[i].Split(new char[1] { '|' }, 4);
		return Math.Max(800, (((array.Length <= 1 || array[1].Length <= 0) ? null : MBObjectManager.Instance.GetObject<ItemObject>(array[1]))?.Value ?? 500) * 3);
	}

	internal void ArtifactDaily()
	{
		if (!Cfg.S.Artifacts || _artifacts.Count == 0 || Mission.Current != null || MBRandom.RandomFloat > 0.05f || !Life.I.Cool("artifactEv", 192.0))
		{
			return;
		}
		Life.I.Used("artifactEv");
		int i = ArtPick();
		if (i < 0)
		{
			return;
		}
		Settlement here = World.HereOrNearest();
		string where = ((here == null) ? "the road" : here.Name.ToString());
		string j = ArtName(i);
		int v = ArtValue(i);
		List<Action> list = new List<Action>();
		list.Add(delegate
		{
			Life.I.Choose("A buyer", "A collector from Pentos has heard of " + j + " and offers " + v + " gold for it.", new List<Life.LifePick>
			{
				new Life.LifePick("Sell it (" + v + " gold)", "It's gone for good", delegate
				{
					Gold(v);
					ArtLose(i);
				}),
				new Life.LifePick("Not for any price", "Its story grows", delegate
				{
					ArtAdd(i, "refused for " + v + " gold at " + where);
				})
			});
		});
		list.Add(delegate
		{
			Life.I.Choose("A chronicler", ((!AtSeat()) ? ("A septon who keeps the chronicle of his sept near " + where + ",") : (Sickness.I.MaesterName(Settlement.CurrentSettlement) + ", who keeps the chronicle at " + where + ",")) + " wants to set the history of " + j + " down.", new List<Life.LifePick>
			{
				new Life.LifePick("Tell everything", "A tale, its story grows", delegate
				{
					ArtAdd(i, ((!AtSeat()) ? "written into a septon's chronicle near " : "written into the chronicle of ") + where);
					World.I.Tell("had the story of " + j + " written into a chronicle", 1, null, here);
				}),
				new Life.LifePick("Some things are private", string.Empty, delegate
				{
				})
			});
		});
		list.Add(delegate
		{
			Hero h2 = (from x in Life.Near(lordsOnly: true)
				where x.IsLord && !x.IsFemale && x.Age < 50f
				select x into _
				orderby MBRandom.RandomFloat
				select _).FirstOrDefault();
			if (h2 == null)
			{
				Cfg.Say("People stare at " + j + ".");
			}
			else
			{
				Life.I.Choose("Covetous", string.Concat(h2.Name, " can't take his eyes off ", j, ". He offers a bout for it - his best horse against it."), new List<Life.LifePick>
				{
					new Life.LifePick("Accept the bout", "Win and your renown grows", delegate
					{
						ArtAdd(i, "wagered in a bout against " + h2.Name);
						Life.I.OfferBoutWith(h2, string.Concat(h2.Name, " has challenged ", Hero.MainHero.Name, " to a friendly bout, wagering his best horse against ", j, "."));
					}),
					new Life.LifePick("Decline politely", string.Empty, delegate
					{
						Life.Rel(h2, -2);
					})
				});
			}
		});
		list.Add(delegate
		{
			Life.I.Choose("A child", "A small boy at " + where + " asks, very seriously, if he can hold " + j + ".", new List<Life.LifePick>
			{
				new Life.LifePick("Let him", "Mercy +, its story grows", delegate
				{
					Life.I.TraitPts("Mercy", 5);
					ArtAdd(i, "held by a boy at " + where + " who swore to be a knight");
				}),
				new Life.LifePick("Ruffle his hair and ride on", string.Empty, delegate
				{
				})
			});
		});
		list.Add(delegate
		{
			Life.I.Choose("A blessing", "A septon offers to bless " + j + " before the Warrior's altar.", new List<Life.LifePick>
			{
				new Life.LifePick("Accept (100 gold to the sept)", "Stress -, its story grows", delegate
				{
					Gold(-100);
					Life.I.Stress(-5);
					ArtAdd(i, "blessed at the Warrior's altar in " + where);
				})
				{
					Can = () => CanPay(100)
				},
				new Life.LifePick("No need", string.Empty, delegate
				{
				})
			});
		});
		list.Add(delegate
		{
			Life.I.Choose("A claim", "A hard-faced woman at " + where + " says " + j + " was taken from her family years ago, and wants it back.", new List<Life.LifePick>
			{
				new Life.LifePick("Give it back", "Honor ++, it's gone", delegate
				{
					Life.I.TraitPts("Honor", 20);
					ArtLose(i);
					World.I.Tell("gave " + j + " back to a family who said it was theirs", 1, null, here);
				}),
				new Life.LifePick("Ask for proof", "Charm check", delegate
				{
					if (Check(DefaultSkills.Charm, 90))
					{
						ArtAdd(i, "claimed by a stranger at " + where + ", who had no proof");
					}
					else
					{
						Life.I.TraitPts("Honor", -5);
						World.I.Tell("refused to return " + j + " to the family that claimed it", -1, null, here);
					}
				}),
				new Life.LifePick("Refuse", "Honor -", delegate
				{
					Life.I.TraitPts("Honor", -10);
				})
			});
		});
		list.Add(delegate
		{
			Life.I.Choose("An engraver", "A craftsman at " + where + " offers to engrave " + j + ".", new List<Life.LifePick>
			{
				new Life.LifePick("Your arms (300 gold)", "Its story grows", delegate
				{
					Gold(-300);
					ArtAdd(i, string.Concat("engraved with ", Hero.MainHero.Name, "'s arms at ", where));
				})
				{
					Can = () => CanPay(300)
				},
				new Life.LifePick("The names of your fallen (300 gold)", "Honor +, its story grows", delegate
				{
					Gold(-300);
					Life.I.TraitPts("Honor", 5);
					ArtAdd(i, string.Concat("engraved with the names of ", Hero.MainHero.FirstName, "'s fallen"));
				})
				{
					Can = () => CanPay(300)
				},
				new Life.LifePick("A prayer to the Warrior (300 gold)", "Stress -", delegate
				{
					Gold(-300);
					Life.I.Stress(-5);
					ArtAdd(i, "engraved with a prayer to the Warrior");
				})
				{
					Can = () => CanPay(300)
				},
				new Life.LifePick("Leave it plain", string.Empty, delegate
				{
				})
			});
		});
		list.Add(delegate
		{
			Hero f = Life.I.Friends().FirstOrDefault() ?? Life.Companions().FirstOrDefault((Hero x) => x.IsPlayerCompanion);
			if (f == null)
			{
				Cfg.Say("You polish " + j + " by the fire.");
			}
			else
			{
				Life.I.Choose("A loan", string.Concat(f.Name, " asks to borrow ", j, " for a tourney."), new List<Life.LifePick>
				{
					new Life.LifePick("Lend it", "Bond ++, a small chance it's lost", delegate
					{
						Life.I.Bond(f, 2);
						if (MBRandom.RandomFloat < 0.12f)
						{
							ArtLose(i);
							Popup("Lost", string.Concat(f.Name, " comes back without it - lost in the melee. ", Rewards.Cap(He(f)), " can't look at you."));
						}
						else
						{
							ArtAdd(i, string.Concat("carried by ", f.Name, " in a tourney"));
						}
					}),
					new Life.LifePick("Some things you don't lend", "Bond -1", delegate
					{
						Life.I.Bond(f, -1);
					})
				});
			}
		});
		list.Add(delegate
		{
			Life.I.Choose("A thief", "You wake to a shape in your tent, reaching for " + j + ".", new List<Life.LifePick>
			{
				new Life.LifePick("Grab him", "Valor +", delegate
				{
					Life.I.TraitPts("Valor", 5);
					Life.I.Choose("The thief", "It's a boy, half-starved. What now?", new List<Life.LifePick>
					{
						new Life.LifePick("Let him go with a coin", "Mercy +", delegate
						{
							Life.I.TraitPts("Mercy", 10);
							Gold(-10);
							ArtAdd(i, "nearly stolen by a starving boy who was let go");
						}),
						new Life.LifePick("Hand him to the watch", string.Empty, delegate
						{
						}),
						new Life.LifePick("Take him on as a camp hand", "Mercy +", delegate
						{
							Life.I.TraitPts("Mercy", 5);
							AddMen(1);
						})
					});
				}),
				new Life.LifePick("Shout for the guard", string.Empty, delegate
				{
					if (MBRandom.RandomFloat < 0.2f && !Company.I.Has("kennels"))
					{
						ArtLose(i);
						Popup("Gone", "By the time the guards come, the thief is gone - and so is " + j + ".");
					}
				})
			});
		});
		list.Add(delegate
		{
			Life.I.Choose("A singer's question", "A singer at " + where + " wants the story of " + j + " for a song.", new List<Life.LifePick>
			{
				new Life.LifePick("Tell it true", "Honor +, a tale", delegate
				{
					Life.I.TraitPts("Honor", 5);
					World.I.Tell("is the subject of a new song about " + j, 1, null, here);
				}),
				new Life.LifePick("Make it better than it was", "Honor -, a bigger tale", delegate
				{
					Life.I.TraitPts("Honor", -5);
					World.I._lastTale = -999.0;
					World.I.Tell("is the hero of a tall tale about " + j, 1, null, here);
					ArtAdd(i, "the subject of a song, mostly lies");
				}),
				new Life.LifePick("No songs", string.Empty, delegate
				{
				})
			});
		});
		list.Add(delegate
		{
			Hero h = (from x in Life.Near(lordsOnly: false)
				where x.IsLord && x.IsFemale != Hero.MainHero.IsFemale && x.Spouse == null && x.Age >= 18f && x.Age < 40f
				select x into _
				orderby MBRandom.RandomFloat
				select _).FirstOrDefault();
			if (h == null)
			{
				Cfg.Say("Someone asks about " + j + ".");
			}
			else
			{
				Life.I.Choose("A favour", string.Concat(h.Name, " asks, half in jest, if ", j, " might be given as a favour."), new List<Life.LifePick>
				{
					new Life.LifePick("Give it to " + Him(h), "Relation +25, it's gone", delegate
					{
						Life.Rel(h, 25);
						ArtLose(i);
						World.Remember(string.Concat(Hero.MainHero.Name, " gave ", h.Name, " ", j, " as a favour."), new Hero[1] { h });
					}),
					new Life.LifePick("Offer something else", "Charm check", delegate
					{
						Life.Rel(h, (!Check(DefaultSkills.Charm, 80)) ? (-3) : 8);
					}),
					new Life.LifePick("Laugh it off", string.Empty, delegate
					{
					})
				});
			}
		});
		list.Add(delegate
		{
			Life.I.Choose("Scars", j + " took a hard blow in your last fight - a notch, a dent, a tear.", new List<Life.LifePick>
			{
				new Life.LifePick("Have it repaired (200 gold)", string.Empty, delegate
				{
					Gold(-200);
				})
				{
					Can = () => CanPay(200)
				},
				new Life.LifePick("Keep the scar", "Its story grows", delegate
				{
					ArtAdd(i, "scarred in a fight near " + where);
				})
			});
		});
		list.Add(delegate
		{
			Life.I.Choose("Recognised", "An old armorer at " + where + " recognises " + j + " - or says he does. He tells a story about it from long before it was yours.", new List<Life.LifePick>
			{
				new Life.LifePick("Believe him", "Its story grows", delegate
				{
					ArtAdd(i, "said by an old armorer to have " + Any(new string[4] { "been at the Trident", "belonged to a knight of the Kingsguard", "come out of Old Valyria's last days", "been carried on the Field of Fire" }));
				}),
				new Life.LifePick("Thank him and move on", string.Empty, delegate
				{
				})
			});
		});
		list.Add(delegate
		{
			Life.I.Choose("A dream", "You dream of " + j + " in other hands - someone long dead, fighting somewhere you've never been.", new List<Life.LifePick>
			{
				new Life.LifePick("Pray on it", "Stress -", delegate
				{
					Life.I.Stress(-5);
				}),
				new Life.LifePick("Shake it off", string.Empty, delegate
				{
				})
			});
		});
		List<Action> l = list;
		try
		{
			Any(l)();
		}
		catch (Exception ex)
		{
			Cfg.Log("artifact event: " + ex);
		}
	}

	internal string Secret(Hero t, string idx, bool toThem)
	{
		int.TryParse(idx, out var result);
		result = Math.Max(0, Math.Min(SecretTexts.Length - 1, result));
		return Pron(t, SecretTexts[result][toThem ? 1 : 0]);
	}

	internal static string Pron(Hero t, string s)
	{
		return s.Replace("{his}", (t == null || !t.IsFemale) ? "his" : "her").Replace("{him}", (t == null || !t.IsFemale) ? "him" : "her").Replace("{he}", (t == null || !t.IsFemale) ? "he" : "she");
	}

	internal void AddSchemeMenus(CampaignGameStarter starter)
	{
		string[] array = new string[2] { "town", "castle" };
		foreach (string text in array)
		{
			try
			{
				starter.AddGameMenuOption(text, "wk_scheme_" + text, "{=!}Intrigue", delegate(MenuCallbackArgs a)
				{
					if (!Cfg.S.Schemes)
					{
						return false;
					}
					a.optionLeaveType = GameMenuOption.LeaveType.Manage;
					if (_schemesMine.Count > 0)
					{
						a.Tooltip = new TextObject("{=!}" + _schemesMine.Count + " scheme" + ((_schemesMine.Count != 1) ? "s" : string.Empty) + " under way.");
					}
					return true;
				}, delegate
				{
					Later.Run(delegate
					{
						Life.I.OpenMenu("wk_ui_intrigue");
					});
				});
			}
			catch (Exception ex)
			{
				Cfg.Log("scheme menu: " + ex.Message);
			}
		}
	}

	internal void SchemeMenu()
	{
		List<InquiryElement> list = new List<InquiryElement>();
		list.Add(new InquiryElement("new", "Start a scheme" + ((_schemesMine.Count < Cfg.S.MaxSchemes) ? string.Empty : " (you're at your limit)"), null, _schemesMine.Count < Cfg.S.MaxSchemes, "Pick someone here."));
		List<InquiryElement> list2 = list;
		foreach (string item in _schemesMine)
		{
			string[] p = item.Split('|');
			Hero hero = Radiant.RH(p[1]);
			if (hero != null)
			{
				list2.Add(new InquiryElement("drop|" + item, string.Concat(SchemeKinds.First((string[] k) => k[0] == p[0])[1], ": ", hero.Name, " - ", p[2], "% done"), null, isEnabled: true, "Under way. Select it if you want to abandon it."));
			}
		}
		foreach (string item2 in _secrets.Where((string x) => x.EndsWith("|known")))
		{
			string[] array = item2.Split('|');
			Hero hero2 = Radiant.RH(array[0]);
			if (hero2 != null)
			{
				list2.Add(new InquiryElement("use|" + item2, "Use what you know about " + hero2.Name, null, isEnabled: true, string.Concat("That ", hero2.Name, " ", Secret(hero2, array[1], toThem: false), ".")));
			}
		}
		Pace.Multi(new MultiSelectionInquiryData("Schemes", "Your schemes move forward a little each day - faster when you're near your target. Charm " + Hero.MainHero.GetSkillValue(DefaultSkills.Charm) + ", Roguery " + Hero.MainHero.GetSkillValue(DefaultSkills.Roguery) + ".", list2, isExitShown: true, 1, 1, "Choose", "Close", delegate(List<InquiryElement> sel)
		{
			if (sel != null && sel.Count != 0)
			{
				string id = (string)sel[0].Identifier;
				if (id == "new")
				{
					Later.Run(PickSchemeTarget);
				}
				else if (id.StartsWith("drop|"))
				{
					string e = id.Substring(5);
					Hero tt = Radiant.RH(e.Split('|')[1]);
					Later.Run(delegate
					{
						Pace.Inquiry(new InquiryData("Abandon it?", "Give up your scheme against " + ((tt == null) ? "them" : tt.Name.ToString()) + "? The progress is lost.", isAffirmativeOptionShown: true, isNegativeOptionShown: true, "Abandon", "Keep at it", delegate
						{
							_schemesMine.Remove(e);
							Cfg.Say("You let it go.");
						}, null, string.Empty), pause: true);
					});
				}
				else
				{
					Later.Run(delegate
					{
						UseSecret(id.Substring(4));
					});
				}
			}
		}, null, string.Empty), pause: true);
	}

	internal void PickSchemeTarget()
	{
		List<Hero> list = (from h in Life.I.SchemeTargets()
			orderby h.IsLord descending, h.Name.ToString()
			select h).Take(30).ToList();
		if (list.Count == 0)
		{
			Cfg.Say("No one here worth the trouble.");
			return;
		}
		List<InquiryElement> inquiryElements = list.Select((Hero h) => new InquiryElement(h.StringId, string.Concat(h.Name, (h.IsLord && h.Clan != null) ? (" of " + h.Clan.Name) : ((!h.IsNotable) ? string.Empty : " (notable)")), Life.Face(h), isEnabled: true, (h.IsLord ? ("A lord" + ((h.MapFaction == null) ? string.Empty : (" of " + h.MapFaction.Name))) : ((!h.IsNotable) ? "A wanderer" : ("A person of standing in " + ((h.CurrentSettlement == null) ? "these parts" : h.CurrentSettlement.Name.ToString())))) + ".\nRelation with you: " + (int)h.GetRelationWithPlayer() + "." + ((!_secrets.Any((string x) => x.StartsWith(h.StringId + "|"))) ? string.Empty : ("\nYou already hold a secret of " + His(h) + ".")) + (Life.I.IsFriend(h) ? "\nYour friend." : (Life.I.IsNemesis(h) ? "\nYour nemesis." : ((!Life.I.Rivals().Contains(h)) ? string.Empty : "\nYour rival."))))).ToList();
		Pace.Multi(new MultiSelectionInquiryData("Scheme against whom?", "People here, or close by. Hover over someone to learn more.", inquiryElements, isExitShown: true, 1, 1, "Choose", "Back", delegate(List<InquiryElement> sel)
		{
			if (sel != null && sel.Count > 0)
			{
				Hero t = Radiant.RH((string)sel[0].Identifier);
				Later.Run(delegate
				{
					PickSchemeKind(t);
				});
			}
		}, null, string.Empty), pause: true);
	}

	internal void PickSchemeKind(Hero t)
	{
		List<InquiryElement> inquiryElements = SchemeKinds.Where((string[] k) => (k[0] != "sway" && k[0] != "alienate") || t.IsLord).Select(delegate(string[] k)
		{
			bool near;
			float val = Life.I.SchemeRate(t, k[0], out near);
			int num = (int)Math.Ceiling(100f / Math.Max(0.5f, val));
			return new InquiryElement(k[0], k[1], null, isEnabled: true, k[4] + "\n\nDriven by your " + k[2] + ". About " + num + " days" + ((!near) ? (" (slower - " + He(t) + "'s not close by)") : string.Empty) + ", " + Life.Risk(k[0]) + ".");
		}).ToList();
		Pace.Multi(new MultiSelectionInquiryData(t.Name.ToString(), "What do you mean to do? Hover over each for how long it may take and how risky it is.", inquiryElements, isExitShown: true, 1, 1, "Begin", "Back", delegate(List<InquiryElement> sel)
		{
			if (sel != null && sel.Count != 0)
			{
				string text = (string)sel[0].Identifier;
				_schemesMine.Add(text + "|" + t.StringId + "|0|0");
				Cfg.Log("Scheme: " + text + " on " + t.Name);
				Cfg.Say(string.Concat("You begin to work on ", t.Name, "."));
				Life.I.Refresh("wk_ui_intrigue");
			}
		}, null, string.Empty), pause: true);
	}

	internal void SchemesDaily()
	{
		if (!Cfg.S.Schemes)
		{
			return;
		}
		Hero mainHero = Hero.MainHero;
		for (int num = _schemesMine.Count - 1; num >= 0; num--)
		{
			string[] p = _schemesMine[num].Split('|');
			Hero hero = Radiant.RH(p[1]);
			string[] array = SchemeKinds.FirstOrDefault((string[] k) => k[0] == p[0]);
			if (hero == null || !hero.IsAlive || array == null)
			{
				_schemesMine.RemoveAt(num);
			}
			else
			{
				int.TryParse(p[2], out var result);
				bool flag = p[3] == "1";
				bool near;
				float num2 = Life.I.SchemeRate(hero, p[0], out near);
				result = Math.Min(100, result + (int)Math.Round(num2));
				float num3 = (float)int.Parse(array[3]) / 100f * Math.Max(0.3f, 1f - (float)mainHero.GetSkillValue(DefaultSkills.Roguery) / 300f);
				if (num3 > 0f && MBRandom.RandomFloat < num3)
				{
					_schemesMine.RemoveAt(num);
					Caught(hero, p[0]);
				}
				else
				{
					if (!flag && result >= 50)
					{
						flag = true;
						Hero tt3 = hero;
						string kk3 = p[0];
						Later.Run(delegate
						{
							SchemeEvent(tt3, kk3);
						});
					}
					else if (result > 10 && result < 90 && MBRandom.RandomFloat < 0.12f && Life.I.Cool("schemeEv", 36.0))
					{
						Life.I.Used("schemeEv");
						Hero tt2 = hero;
						string kk2 = p[0];
						Later.Run(delegate
						{
							SchemeEvent(tt2, kk2);
						});
					}
					if (result >= 100)
					{
						_schemesMine.RemoveAt(num);
						Hero tt = hero;
						string kk = p[0];
						Later.Run(delegate
						{
							SchemeDone(tt, kk);
						});
					}
					else
					{
						_schemesMine[num] = p[0] + "|" + p[1] + "|" + result + "|" + ((!flag) ? "0" : "1");
					}
				}
			}
		}
		for (int i = 0; i < _rumors.Count; i++)
		{
			string[] array2 = _rumors[i].Split(new char[1] { '|' }, 5);
			if (array2.Length >= 5)
			{
				double.TryParse(array2[4], NumberStyles.Float, CultureInfo.InvariantCulture, out var result2);
				result2 = Math.Min(Cfg.S.TaleNotableReach, result2 + (double)Cfg.S.TaleSpreadPerDay);
				_rumors[i] = array2[0] + "|" + array2[1] + "|" + array2[2] + "|" + array2[3] + "|" + result2.ToString(CultureInfo.InvariantCulture);
			}
		}
		while (_rumors.Count > 20)
		{
			_rumors.RemoveAt(0);
		}
	}

	internal void Opportunity(Hero t, string kind)
	{
		Hero me = Hero.MainHero;
		if (kind == "befriend" || kind == "sway")
		{
			Life.I.Choose("An opportunity", string.Concat("You learn ", t.Name, " loves ", (new string[5] { "hawks", "old songs", "good Arbor gold", "a story well told", "hunting dogs" })[MBRandom.RandomInt(5)], "."), new List<Life.LifePick>
			{
				new Life.LifePick("Send a fitting gift (300 gold)", "Much faster", delegate
				{
					me.ChangeHeroGold(-Math.Min(me.Gold, 300));
					Bump(t, 25);
				})
				{
					Can = () => me.Gold >= 300
				},
				new Life.LifePick("Bide your time", string.Empty, delegate
				{
				})
			});
			return;
		}
		Life.I.Choose("An opportunity", string.Concat("One of ", t.Name, "'s servants could be bought."), new List<Life.LifePick>
		{
			new Life.LifePick("Bribe the servant (200 gold)", "Much faster, Honor -, a chance you're caught", delegate
			{
				me.ChangeHeroGold(-Math.Min(me.Gold, 200));
				Bump(t, 30);
				Life.I.TraitPts("Honor", -5);
				if (MBRandom.RandomFloat < 0.15f)
				{
					_schemesMine.RemoveAll((string s) => s.Split('|')[1] == t.StringId);
					Caught(t, kind);
				}
			})
			{
				Can = () => me.Gold >= 200
			},
			new Life.LifePick("Too dangerous", string.Empty, delegate
			{
			})
		});
	}

	internal void Bump(Hero t, int n)
	{
		for (int i = 0; i < _schemesMine.Count; i++)
		{
			string[] array = _schemesMine[i].Split('|');
			if (array[1] == t.StringId)
			{
				int.TryParse(array[2], out var result);
				_schemesMine[i] = array[0] + "|" + array[1] + "|" + Math.Min(99, result + n) + "|1";
			}
		}
	}

	internal void Caught(Hero t, string kind)
	{
		Life.Rel(t, -15);
		Life.I.Bond(t, -2);
		World.I.Tell("was caught scheming against " + t.Name, -1);
		World.Remember(string.Concat(Hero.MainHero.Name, " was caught trying to ", (!(kind == "secrets")) ? string.Concat("blacken ", t.Name, "'s name") : string.Concat("dig up ", t.Name, "'s secrets"), "."), new Hero[1] { t });
		Cfg.Log("Scheme caught: " + kind + " on " + t.Name);
		Pace.Inquiry(new InquiryData("Caught", string.Concat(t.Name, " has found out what you were doing. ", (!t.IsFemale) ? "He" : "She", " won't forget it, and the story is already going round.\n\n(Relation -15. The scheme is over.)"), isAffirmativeOptionShown: true, isNegativeOptionShown: false, "Damn", null, null, null, string.Empty), pause: true);
	}

	internal void SchemeDone(Hero t, string kind)
	{
		Hero mainHero = Hero.MainHero;
		Cfg.Log("Scheme done: " + kind + " on " + t.Name);
		switch (kind)
		{
		case "befriend":
			Life.Rel(t, 15);
			Life.I.Bond(t, 3);
			World.Remember(string.Concat(mainHero.Name, " and ", t.Name, " have grown close."), new Hero[1] { t });
			Pace.Inquiry(new InquiryData("A friendship", Any(new string[5]
			{
				string.Concat("You and ", t.Name, " have grown close."),
				string.Concat(t.Name, " calls you friend in front of ", His(t), " whole household. It's done."),
				string.Concat("Late one night, over the last of the wine, ", t.Name, " tells you about ", His(t), " father. You understand that you're friends now."),
				string.Concat(t.Name, " sends you a gift: a good knife, with a note: \"for a friend\"."),
				string.Concat("You realise you look for ", t.Name, " when you come into a hall now, and ", He(t), " looks for you.")
			}) + "\n\n(Relation +15, and you're closer.)", isAffirmativeOptionShown: true, isNegativeOptionShown: false, "Good", null, null, null, string.Empty), pause: true);
			break;
		case "sway":
			Life.Rel(t, 20);
			World.Remember(string.Concat(t.Name, " has come to think well of ", mainHero.Name, "."), new Hero[1] { t });
			Pace.Inquiry(new InquiryData("Swayed", Any(new string[3]
			{
				string.Concat(t.Name, " has come to think well of you."),
				string.Concat(t.Name, " speaks for you in ", His(t), " liege's hall now."),
				string.Concat("When your name comes up, ", t.Name, " nods. That's worth more than gold.")
			}) + "\n\n(Relation +20.)", isAffirmativeOptionShown: true, isNegativeOptionShown: false, "Good", null, null, null, string.Empty), pause: true);
			break;
		case "alienate":
		{
			int num = 0;
			foreach (Hero item in (from x in Hero.AllAliveHeroes
				where x.IsLord && x != t && x.IsAlive && x.GetRelation(t) > 0
				orderby x.GetRelation(t) descending
				select x).Take(6))
			{
				try
				{
					ChangeRelationAction.ApplyRelationChangeBetweenHeroes(item, t, -12, showQuickNotification: false);
					num++;
				}
				catch
				{
				}
			}
			Life.I.TraitPts("Calculating", 10);
			Life.I.TraitPts("Honor", -5);
			Pace.Inquiry(new InquiryData("Friends no more", Any(new string[3]
			{
				string.Concat("One by one, ", t.Name, "'s friends have cooled on ", Him(t), "."),
				string.Concat(t.Name, " sits alone at the next feast and doesn't understand why."),
				string.Concat("The letters ", t.Name, " sends go unanswered now.")
			}) + "\n\n(" + num + " of " + His(t) + " allies think less of " + Him(t) + ".)", isAffirmativeOptionShown: true, isNegativeOptionShown: false, "Good", null, null, null, string.Empty), pause: true);
			break;
		}
		case "rob":
		{
			int num2 = Math.Min(Math.Max(300, t.Gold / 3), 3000);
			if (t.Gold > 0)
			{
				GiveGoldAction.ApplyBetweenCharacters(t, mainHero, Math.Min(num2, t.Gold));
			}
			else
			{
				Gold(num2);
			}
			Life.I.TraitPts("Honor", -20);
			Pace.Inquiry(new InquiryData("The take", Any(new string[3]
			{
				"The strongroom door swings open. By dawn you're " + num2 + " gold richer and long gone.",
				string.Concat("A sack of coin, a guard who'll swear he saw nothing, and ", t.Name, " none the wiser - yet. ", num2, " gold."),
				"It goes off without a hitch. " + num2 + " gold, and a story you can never tell."
			}) + "\n\n(" + num2 + " gold. Honor --.)", isAffirmativeOptionShown: true, isNegativeOptionShown: false, "Good", null, null, null, string.Empty), pause: true);
			break;
		}
		case "secrets":
		{
			string text = MBRandom.RandomInt(SecretTexts.Length).ToString();
			_secrets.RemoveAll((string x) => x.StartsWith(t.StringId + "|"));
			_secrets.Add(t.StringId + "|" + text + "|known");
			Pace.Inquiry(new InquiryData("A secret", string.Concat("You've found it: ", t.Name, " ", Secret(t, text, toThem: false), ".\n\nYou can use it from \"Scheme...\" whenever you choose."), isAffirmativeOptionShown: true, isNegativeOptionShown: false, "Good", null, null, null, string.Empty), pause: true);
			break;
		}
		case "discredit":
		{
			string[] array = RumorTexts.Select((string x) => Pron(t, x)).ToArray();
			Settlement settlement = t.CurrentSettlement ?? t.HomeSettlement ?? World.HereOrNearest();
			_rumors.Add(t.StringId + "|" + array[MBRandom.RandomInt(array.Length)] + "|" + ((settlement == null) ? string.Empty : settlement.StringId) + "|" + CampaignTime.Now.ToDays.ToString(CultureInfo.InvariantCulture) + "|0");
			foreach (Hero item2 in Hero.AllAliveHeroes.Where((Hero x) => x.IsLord && x != t && x.MapFaction == t.MapFaction).Take(6))
			{
				try
				{
					ChangeRelationAction.ApplyRelationChangeBetweenHeroes(item2, t, -4, showQuickNotification: false);
				}
				catch
				{
				}
			}
			Life.I.TraitPts("Honor", -10);
			Pace.Inquiry(new InquiryData("Whispers", string.Concat("The whispers about ", t.Name, " are out, and spreading town to town. ", (!t.IsFemale) ? "His" : "Her", " own people think less of ", (!t.IsFemale) ? "him" : "her", ".\n\n(Honor -.)"), isAffirmativeOptionShown: true, isNegativeOptionShown: false, "So be it", null, null, null, string.Empty), pause: true);
			break;
		}
		}
	}

	internal void UseSecret(string entry)
	{
		string[] p = entry.Split('|');
		Hero t = Radiant.RH(p[0]);
		if (t == null)
		{
			return;
		}
		Hero me = Hero.MainHero;
		string text = ((!t.IsFemale) ? "him" : "her");
		string text2 = ((!t.IsFemale) ? "he" : "she");
		string sec = Secret(t, p[1], toThem: false);
		Action mark = delegate
		{
			_secrets.Remove(entry);
		};
		Life.I.Choose("What you know", string.Concat("You know that ", t.Name, " ", sec, ". What will you do with it?"), new List<Life.LifePick>
		{
			new Life.LifePick("Blackmail " + text + " for gold", "Up to 1500 gold. Honor --, relation -20", delegate
			{
				mark();
				int num = Math.Min(t.Gold, 1500);
				if (num > 0)
				{
					GiveGoldAction.ApplyBetweenCharacters(t, me, num);
				}
				Life.Rel(t, -20);
				Life.I.TraitPts("Honor", -25);
				World.Remember(string.Concat(me.Name, " blackmailed ", t.Name, " over the secret that ", t.Name, " ", sec, "."), new Hero[1] { t });
				_secrets.Add(p[0] + "|" + p[1] + "|used");
			}),
			new Life.LifePick("Ask a quiet favour for your silence", "Relation +10 (" + text2 + " owes you), Calculating +", delegate
			{
				mark();
				Life.Rel(t, 10);
				Life.I.TraitPts("Calculating", 10);
				_secrets.Add(p[0] + "|" + p[1] + "|used");
				World.Remember(string.Concat(me.Name, " knows that ", t.Name, " ", sec, ", and keeps quiet in exchange for a favour."), new Hero[1] { t });
			}),
			new Life.LifePick("Expose " + text, "Honor +, relation -30, " + ((!t.IsFemale) ? "his" : "her") + " own people turn on " + text, delegate
			{
				mark();
				_secrets.Add(p[0] + "|" + p[1] + "|exposed");
				Settlement settlement = t.CurrentSettlement ?? t.HomeSettlement ?? World.HereOrNearest();
				_rumors.Add(t.StringId + "|" + sec + "|" + ((settlement == null) ? string.Empty : settlement.StringId) + "|" + CampaignTime.Now.ToDays.ToString(CultureInfo.InvariantCulture) + "|120");
				Life.Rel(t, -30);
				Life.I.TraitPts("Honor", 10);
				foreach (Hero item in Hero.AllAliveHeroes.Where((Hero x) => x.IsLord && x != t && x.MapFaction == t.MapFaction).Take(10))
				{
					try
					{
						ChangeRelationAction.ApplyRelationChangeBetweenHeroes(item, t, -8, showQuickNotification: false);
					}
					catch
					{
					}
				}
				AII.Publish("A secret out", string.Concat("It's said that ", t.Name, " ", sec, ". ", me.Name, " brought it to light."), new Hero[2] { t, me }, settlement, Cfg.S.TaleNotableReach);
			}),
			new Life.LifePick("Keep it to yourself", "Honor +. You can still use it later", delegate
			{
				Life.I.TraitPts("Honor", 10);
			})
		});
	}

	internal string SchemeNotes(string id)
	{
		if (!Cfg.S.Schemes)
		{
			return null;
		}
		Hero hero = Radiant.RH(id);
		if (hero == null)
		{
			return null;
		}
		List<string> list = new List<string>();
		string text = _secrets.FirstOrDefault((string s) => s.StartsWith(id + "|") && !s.EndsWith("|exposed"));
		if (text != null)
		{
			string[] array = text.Split('|');
			list.Add(string.Concat(Hero.MainHero.Name, " knows your secret - that you ", Secret(hero, array[1], toThem: true), (!(array[2] == "used")) ? ". You fear what they'll do with it." : ". They have already used it against you."));
		}
		Settlement settlement = hero.CurrentSettlement ?? hero.HomeSettlement;
		if (settlement != null)
		{
			foreach (string rumor in _rumors)
			{
				string[] array2 = rumor.Split(new char[1] { '|' }, 5);
				if (array2.Length >= 5 && !(array2[0] == id))
				{
					Settlement settlement2 = Settlement.Find(array2[2]);
					Hero hero2 = Radiant.RH(array2[0]);
					double.TryParse(array2[4], NumberStyles.Float, CultureInfo.InvariantCulture, out var result);
					if (settlement2 != null && hero2 != null && World.TaleDist(settlement2, settlement) <= result && Math.Abs((hero.StringId + array2[0] + array2[3]).GetHashCode()) % 100 < (int)(100.0 * (1.0 - 0.7 * World.TaleDist(settlement2, settlement) / Math.Max(1.0, result)) * ((!hero.IsLord) ? 0.75 : 1.0)))
					{
						list.Add(string.Concat("People say ", hero2.Name, " ", array2[1], "."));
						break;
					}
				}
			}
		}
		return (list.Count <= 0) ? null : string.Join(" ", list);
	}
}
