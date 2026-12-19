using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterCreationContent;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Localization;

namespace WesterosKings;

internal class Builder
{
	private readonly CharacterCreationManager _m;

	private readonly Dictionary<string, List<NarrativeMenuOption>> _rot = new Dictionary<string, List<NarrativeMenuOption>>();

	private readonly Dictionary<string, NarrativeMenuOption> _borrowed = new Dictionary<string, NarrativeMenuOption>();

	private const string Parent = "narrative_parent_menu";

	private const string Child = "narrative_childhood_menu";

	private const string Edu = "narrative_education_menu";

	private const string Youth = "narrative_youth_menu";

	private const string Adult = "narrative_adulthood_menu";

	private const string Age = "narrative_age_selection_menu";

	private const string Liege = "wk_liege_menu";

	private const string Start = "wk_start_menu";

	public Builder(CharacterCreationManager m)
	{
		_m = m;
	}

	private static CultureObject Culture(CharacterCreationManager m)
	{
		return m.CharacterCreationContent.SelectedCulture;
	}

	private static Rg RegionOf(CultureObject c)
	{
		if (c == null)
		{
			return Rg.K;
		}
		string text = (c.StringId ?? string.Empty).ToLowerInvariant();
		if (text.Contains("freefolk") || text.Contains("wildling") || text.Contains("whitewalker"))
		{
			return Rg.N;
		}
		return Regions.Of(c) switch
		{
			Region.North => Rg.N, 
			Region.Ironborn => Rg.I, 
			Region.Other => Rg.E, 
			_ => Rg.K, 
		};
	}

	private static Rg Here(CharacterCreationManager m)
	{
		CultureObject cultureObject = Culture(m);
		Clan clan = W.C(CCPick.LiegeId);
		return RegionOf((clan == null || clan.Culture == null || cultureObject == null || !(clan.Culture.StringId == cultureObject.StringId)) ? cultureObject : clan.Culture);
	}

	public void Build()
	{
		string[] array = new string[6] { "narrative_parent_menu", "narrative_childhood_menu", "narrative_education_menu", "narrative_youth_menu", "narrative_adulthood_menu", "narrative_age_selection_menu" };
		foreach (string text in array)
		{
			if (_m.GetNarrativeMenuWithId(text) == null)
			{
				throw new Exception("ROT page " + text + " is missing");
			}
		}
		string text2 = _m.GetNarrativeMenuWithId("narrative_age_selection_menu").OutputMenuId ?? string.Empty;
		Replace("narrative_parent_menu", "start", "wk_liege_menu", "Your Birth", "You were born...");
		Replace("narrative_childhood_menu", "wk_liege_menu", "narrative_education_menu", "Childhood", "As a child, your days were spent...");
		Replace("narrative_education_menu", "narrative_childhood_menu", "narrative_youth_menu", "Adolescence", "At twelve and thirteen, you were...");
		Replace("narrative_youth_menu", "narrative_education_menu", "narrative_adulthood_menu", "Coming of Age", "By the time you were grown, you had...");
		Replace("narrative_adulthood_menu", "narrative_youth_menu", "narrative_age_selection_menu", "A Deed of Note", "Before your story began, men already spoke of how you...");
		bool flag = !BkStarts.Active;
		NarrativeMenu narrativeMenu = Replace("narrative_age_selection_menu", "narrative_adulthood_menu", (!flag) ? text2 : "wk_start_menu", null, null);
		foreach (NarrativeMenuOption item in _rot["narrative_age_selection_menu"])
		{
			narrativeMenu.AddNarrativeMenuOption(item);
		}
		AddBirth();
		AddLiegePage();
		AddChildhood();
		AddEducation();
		AddYouth();
		AddDeeds();
		if (flag)
		{
			AddStartPage(text2);
		}
		Cfg.Log("Westeros character creation: pages built (" + _rot.Where((KeyValuePair<string, List<NarrativeMenuOption>> kv) => kv.Key != "narrative_age_selection_menu").Sum((KeyValuePair<string, List<NarrativeMenuOption>> kv) => kv.Value.Count) + " of ROT's choices kept for their look).");
	}

	private NarrativeMenu Replace(string id, string input, string output, string title, string desc)
	{
		NarrativeMenu narrativeMenuWithId = _m.GetNarrativeMenuWithId(id);
		_rot[id] = narrativeMenuWithId.CharacterCreationMenuOptions.ToList();
		NarrativeMenu narrativeMenu = new NarrativeMenu(id, input, output, (title == null) ? narrativeMenuWithId.Title : new TextObject("{=!}" + title), (desc == null) ? narrativeMenuWithId.Description : new TextObject("{=!}" + desc), narrativeMenuWithId.Characters, narrativeMenuWithId.GetNarrativeMenuCharacterArgs);
		_m.DeleteNarrativeMenuWithId(id);
		_m.AddNewMenu(narrativeMenu);
		return narrativeMenu;
	}

	private void Add(string menuId, string id, Rg where, string title, string desc, SkillObject[] skills, CharacterAttribute attr, int attrLevel, string[] borrow, Action pick, TraitObject[] traits = null, int renown = 0, int gold = 0, Func<CharacterCreationManager, bool> extra = null)
	{
		NarrativeMenu narrativeMenuWithId = _m.GetNarrativeMenuWithId(menuId);
		narrativeMenuWithId.AddNarrativeMenuOption(new NarrativeMenuOption("wk_" + id + "_" + (int)where, new TextObject("{=!}" + title), new TextObject("{=!}" + desc), delegate(NarrativeMenuOptionArgs a)
		{
			if (skills != null && skills.Length > 0)
			{
				a.SetAffectedSkills(skills);
				a.SetFocusToSkills(1);
				a.SetLevelToSkills(10);
			}
			if (attr != null)
			{
				a.SetLevelToAttribute(attr, attrLevel);
			}
			if (traits != null && traits.Length > 0)
			{
				a.SetAffectedTraits(traits);
				a.SetLevelToTraits(1);
			}
			if (renown > 0)
			{
				a.SetRenownToAdd(renown);
			}
		}, (CharacterCreationManager m) => (Here(m) & where) != 0 && (extra == null || extra(m)), delegate(CharacterCreationManager m)
		{
			Borrow(menuId, borrow, m, select: true);
		}, delegate(CharacterCreationManager m)
		{
			Borrow(menuId, borrow, m, select: false);
			try
			{
				pick();
			}
			catch (Exception ex)
			{
				Cfg.Log("cc pick " + id + ": " + ex.Message);
			}
		}));
	}

	private void Borrow(string menuId, string[] keys, CharacterCreationManager m, bool select)
	{
		if (!_rot.TryGetValue(menuId, out var value))
		{
			return;
		}
		NarrativeMenuOption value2 = null;
		if (select)
		{
			Func<NarrativeMenuOption, bool> ok = delegate(NarrativeMenuOption x)
			{
				try
				{
					return x.OnCondition(m);
				}
				catch
				{
					return false;
				}
			};
			string[] array = keys ?? new string[0];
			foreach (string i in array)
			{
				value2 = value.FirstOrDefault((NarrativeMenuOption x) => x.StringId.IndexOf(i, StringComparison.OrdinalIgnoreCase) >= 0 && ok(x));
				if (value2 != null)
				{
					break;
				}
			}
			if (value2 == null)
			{
				value2 = value.FirstOrDefault(ok);
			}
			_borrowed[menuId] = value2;
		}
		else
		{
			_borrowed.TryGetValue(menuId, out value2);
		}
		if (value2 == null)
		{
			return;
		}
		try
		{
			if (select)
			{
				value2.OnSelect(m);
			}
			else
			{
				value2.OnConsequence(m);
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("cc look (" + value2.StringId + "): " + ex.Message);
		}
	}

	private static SkillObject[] S(params SkillObject[] s)
	{
		return s;
	}

	private static string[] B(params string[] s)
	{
		return s;
	}

	private static void O(Origin o)
	{
		CCPick.Origin = (int)o;
		CCPick.LiegeId = string.Empty;
	}

	private void AddBirth()
	{
		CharacterAttribute social = DefaultCharacterAttributes.Social;
		string[] borrow = B("retainer", "lanlord", "kinsfolk", "companion", "mercenary");
		string[] borrow2 = B("farmer", "herder", "slave");
		string[] borrow3 = B("merchant", "merhant", "trader");
		Add("narrative_parent_menu", "highborn", Rg.K, "Trueborn, of a knightly house", "The trueborn child of a landed knight's house - minor, but with a hall, a banner and a name men know. Knights expect to take boys like you as pages and squires.", S(DefaultSkills.Leadership, DefaultSkills.Riding, DefaultSkills.OneHanded), social, 2, borrow, delegate
		{
			O(Origin.Highborn);
		});
		Add("narrative_parent_menu", "highborn", Rg.N, "Trueborn, of a Northern house", "The trueborn child of a bannerman's house - a holdfast, a heart tree, and a name older than the Andals.", S(DefaultSkills.Leadership, DefaultSkills.Riding, DefaultSkills.TwoHanded), social, 2, borrow, delegate
		{
			O(Origin.Highborn);
		});
		Add("narrative_parent_menu", "highborn", Rg.I, "Trueborn, of an ironborn house", "The trueborn child of a house with a keep on a wet rock and longships in the cove.", S(DefaultSkills.Leadership, DefaultSkills.Athletics, DefaultSkills.TwoHanded), social, 2, borrow, delegate
		{
			O(Origin.Highborn);
		});
		Add("narrative_parent_menu", "highborn", Rg.E, "Born to a magister's family", "Coin, palaces, and enemies: the trueborn child of an old family of your city.", S(DefaultSkills.Leadership, DefaultSkills.Trade, DefaultSkills.Charm), social, 2, borrow, delegate
		{
			O(Origin.Highborn);
		});
		Add("narrative_parent_menu", "cadet", Rg.Westeros, "A cadet branch", "A lesser line of a great house - the blood and the arms, without the castle.", S(DefaultSkills.Steward, DefaultSkills.Charm, DefaultSkills.OneHanded), social, 2, borrow, delegate
		{
			O(Origin.Cadet);
		});
		Add("narrative_parent_menu", "bastard", Rg.K, "A lord's bastard", "Born on the wrong side of the blanket: a bastard's name - Sand, Flowers, Rivers, Waters, Stone, Storm or Hill - a proud house's blood, and a secret someone keeps. Proud knights may refuse you.", S(DefaultSkills.OneHanded, DefaultSkills.Athletics, DefaultSkills.Roguery), DefaultCharacterAttributes.Vigor, 2, borrow, delegate
		{
			O(Origin.Bastard);
		});
		Add("narrative_parent_menu", "bastard", Rg.N, "A lord's bastard - a Snow", "A Snow of the North: a great house's blood, and none of its name.", S(DefaultSkills.OneHanded, DefaultSkills.Athletics, DefaultSkills.Scouting), DefaultCharacterAttributes.Vigor, 2, borrow, delegate
		{
			O(Origin.Bastard);
		});
		Add("narrative_parent_menu", "bastard", Rg.I, "A lord's bastard - a Pyke", "A Pyke of the islands: salt-wife's child of a captain who never claimed you.", S(DefaultSkills.TwoHanded, DefaultSkills.Athletics, DefaultSkills.Roguery), DefaultCharacterAttributes.Vigor, 2, borrow, delegate
		{
			O(Origin.Bastard);
		});
		Add("narrative_parent_menu", "bastard", Rg.E, "A magister's bastard", "Raised on the edges of a great family that will never name you.", S(DefaultSkills.Roguery, DefaultSkills.Charm, DefaultSkills.OneHanded), DefaultCharacterAttributes.Cunning, 2, borrow, delegate
		{
			O(Origin.Bastard);
		});
		Add("narrative_parent_menu", "hedge", Rg.K, "A hedge knight's child", "Your father rode from tourney to tourney with a battered shield and no lord. You grew up on the road.", S(DefaultSkills.Polearm, DefaultSkills.Riding, DefaultSkills.Scouting), DefaultCharacterAttributes.Endurance, 2, B("mercenary", "retainer"), delegate
		{
			O(Origin.HedgeBorn);
		});
		Add("narrative_parent_menu", "hedge", Rg.N, "A sworn sword's child", "Your father served a Northern lord for his bread and his roof, and died in his service.", S(DefaultSkills.OneHanded, DefaultSkills.Riding, DefaultSkills.Scouting), DefaultCharacterAttributes.Endurance, 2, B("retainer", "mercenary"), delegate
		{
			O(Origin.HedgeBorn);
		});
		Add("narrative_parent_menu", "hedge", Rg.I, "A reaver's child", "Your father paid the iron price until the sea took him.", S(DefaultSkills.TwoHanded, DefaultSkills.Throwing, DefaultSkills.Athletics), DefaultCharacterAttributes.Vigor, 2, B("mercenary", "retainer"), delegate
		{
			O(Origin.HedgeBorn);
		});
		Add("narrative_parent_menu", "hedge", Rg.E, "A sellsword's child", "Born in the baggage of a free company, between one war and the next.", S(DefaultSkills.Polearm, DefaultSkills.Bow, DefaultSkills.Tactics), DefaultCharacterAttributes.Endurance, 2, B("mercenary", "retainer"), delegate
		{
			O(Origin.HedgeBorn);
		});
		Add("narrative_parent_menu", "smallfolk", Rg.All, "Smallfolk", "A smith's, a farmer's or an innkeeper's child: hard work and small hopes, under a lord you saw twice a year.", S(DefaultSkills.Athletics, DefaultSkills.Crafting, DefaultSkills.Trade), DefaultCharacterAttributes.Endurance, 2, borrow2, delegate
		{
			O(Origin.Smallfolk);
		});
		Add("narrative_parent_menu", "merchant", Rg.All, "A merchant's house", "Ledgers, cogs and coin - the child of a trading family of a port town.", S(DefaultSkills.Trade, DefaultSkills.Charm, DefaultSkills.Steward), DefaultCharacterAttributes.Cunning, 2, borrow3, delegate
		{
			O(Origin.Merchant);
		});
		Add("narrative_parent_menu", "orphan", Rg.All, "An orphan", "No name, no house, no coin. The streets raised you - or a septry, or no one. No lord will take you as squire; a hedge knight might.", S(DefaultSkills.Roguery, DefaultSkills.Athletics, DefaultSkills.Throwing), DefaultCharacterAttributes.Cunning, 2, borrow2, delegate
		{
			O(Origin.Orphan);
		});
	}

	private void AddLiegePage()
	{
		NarrativeMenu narrativeMenuWithId = _m.GetNarrativeMenuWithId("narrative_parent_menu");
		NarrativeMenu narrativeMenu = new NarrativeMenu("wk_liege_menu", "narrative_parent_menu", "narrative_childhood_menu", new TextObject("{=!}Your House's Lord"), new TextObject("{=!}The great house your family is sworn to - or, for a bastard, whose blood you carry. It decides your road and where you begin."), narrativeMenuWithId.Characters, narrativeMenuWithId.GetNarrativeMenuCharacterArgs);
		_m.AddNewMenu(narrativeMenu);
		int num = 0;
		List<Clan> source = Clan.All.Where((Clan c) => c != null && !c.IsEliminated && !c.IsMinorFaction && c.Kingdom != null && c.Leader != null && c.Culture != null && c != Clan.PlayerClan).ToList();
		foreach (IGrouping<string, Clan> item in from c in source
			group c by c.Culture.StringId)
		{
			foreach (Clan item2 in (from c in item
				orderby c.Kingdom.RulingClan == c descending, c.Tier descending, c.Renown descending
				select c).Take(8))
			{
				Clan clan = item2;
				string cult = item.Key;
				Settlement seat = (from s in clan.Settlements
					where s.IsTown || s.IsCastle
					orderby s.IsTown descending
					select s).FirstOrDefault();
				TextObject desc = new TextObject("{=!}{WK_LIEGE_DESC}");
				NarrativeMenuOption narrativeMenuOption = new NarrativeMenuOption("wk_liege_" + clan.StringId, new TextObject("{=!}House " + clan.Name), desc, delegate(NarrativeMenuOptionArgs a)
				{
					a.SetAffectedSkills(new SkillObject[1] { DefaultSkills.Leadership });
					a.SetFocusToSkills(0);
					a.SetLevelToSkills(5);
				}, null, delegate
				{
				}, delegate
				{
					CCPick.LiegeId = clan.StringId;
				});
				narrativeMenuOption.SetOnCondition(delegate(CharacterCreationManager m)
				{
					CultureObject cultureObject = Culture(m);
					if (cultureObject == null || cultureObject.StringId != cult)
					{
						return false;
					}
					string text = string.Concat((clan.Kingdom.RulingClan != clan) ? ("Sworn to " + clan.Kingdom.Name) : ("Rulers of " + clan.Kingdom.Name), (seat == null) ? string.Empty : (", seated at " + seat.Name), ". Led by ", clan.Leader.Name, ".");
					desc.SetTextVariable("WK_LIEGE_DESC", (CCPick.Origin == 2) ? ("Your true parent is of this house - though only a few will ever say so. " + text) : ((CCPick.Origin != 3) ? ("Your family is sworn to this house. " + text) : ("Your line branched from this house generations ago. " + text)));
					return true;
				});
				narrativeMenu.AddNarrativeMenuOption(narrativeMenuOption);
				num++;
			}
		}
		narrativeMenu.AddNarrativeMenuOption(new NarrativeMenuOption("wk_liege_none", new TextObject("{=!}No lord's oath"), new TextObject("{=!}Your family owed no lord anything, and no lord owed you. The road is your own."), delegate(NarrativeMenuOptionArgs a)
		{
			a.SetAffectedSkills(new SkillObject[1] { DefaultSkills.Scouting });
			a.SetFocusToSkills(0);
			a.SetLevelToSkills(5);
		}, (CharacterCreationManager m) => true, delegate
		{
		}, delegate
		{
			CCPick.LiegeId = string.Empty;
		}));
		Cfg.Log("Character creation: " + num + " great houses offered as lieges.");
	}

	private void AddChildhood()
	{
		Add("narrative_childhood_menu", "page", Rg.Westeros, "A page in a lord's hall", "Carrying cups and messages, learning heraldry, courtesy and which lords hate which.", S(DefaultSkills.Charm, DefaultSkills.Steward), DefaultCharacterAttributes.Social, 1, B("leader", "leadership"), delegate
		{
			CCPick.Childhood = "a page in a lord's hall";
		});
		Add("narrative_childhood_menu", "page", Rg.E, "In a magister's household", "Fetching and carrying among the slaves and guests of a great house.", S(DefaultSkills.Charm, DefaultSkills.Trade), DefaultCharacterAttributes.Social, 1, B("leader", "leadership"), delegate
		{
			CCPick.Childhood = "raised in a magister's household";
		});
		Add("narrative_childhood_menu", "yard", Rg.All, "Wooden swords in the yard", "Under the master-at-arms' eye, from first light until your arms gave out.", S(DefaultSkills.OneHanded, DefaultSkills.Athletics), DefaultCharacterAttributes.Vigor, 1, B("brawn"), delegate
		{
			CCPick.Childhood = "raised in the training yard";
		});
		Add("narrative_childhood_menu", "maester", Rg.Westeros, "Lessons with the maester", "Letters and sums, histories and the stars, herbs and their uses.", S(DefaultSkills.Medicine, DefaultSkills.Engineering), DefaultCharacterAttributes.Intelligence, 1, B("smart", "detail"), delegate
		{
			CCPick.Childhood = "taught letters by a maester";
		});
		Add("narrative_childhood_menu", "maester", Rg.E, "Lessons with tutors", "Your family's coin bought you tutors in High Valyrian, sums and the histories of the Freehold.", S(DefaultSkills.Medicine, DefaultSkills.Engineering), DefaultCharacterAttributes.Intelligence, 1, B("smart", "detail"), delegate
		{
			CCPick.Childhood = "taught by tutors";
		});
		Add("narrative_childhood_menu", "horses", Rg.All, "Among the horses", "Mucking stalls, riding bareback, and learning a horse's moods before a man's.", S(DefaultSkills.Riding, DefaultSkills.Medicine), DefaultCharacterAttributes.Endurance, 1, B("horse"), delegate
		{
			CCPick.Childhood = "raised among horses";
		});
		Add("narrative_childhood_menu", "wild", Rg.All, "Running wild", "Woods and rivers, snares and stolen apples - and a whipping when you were caught.", S(DefaultSkills.Scouting, DefaultSkills.Bow), DefaultCharacterAttributes.Cunning, 1, B("detail"), delegate
		{
			CCPick.Childhood = "ran wild as a child";
		});
		Add("narrative_childhood_menu", "faith", Rg.K, "In the sept", "Songs of the Seven, the septons' lessons, and the Maiden's patience.", S(DefaultSkills.Charm, DefaultSkills.Medicine), DefaultCharacterAttributes.Intelligence, 1, B("smart"), delegate
		{
			CCPick.Childhood = "raised close to the sept";
		});
		Add("narrative_childhood_menu", "faith", Rg.N, "Before the heart tree", "The old gods' stories, told in the godswood where the faces in the weirwoods watch.", S(DefaultSkills.Scouting, DefaultSkills.Charm), DefaultCharacterAttributes.Intelligence, 1, B("smart"), delegate
		{
			CCPick.Childhood = "raised on the old gods' stories";
		});
		Add("narrative_childhood_menu", "faith", Rg.I, "At the drowned men's knees", "What is dead may never die. You were drowned and brought back before you could swim.", S(DefaultSkills.Athletics, DefaultSkills.Charm), DefaultCharacterAttributes.Endurance, 1, B("smart"), delegate
		{
			CCPick.Childhood = "raised by drowned priests";
		});
		Add("narrative_childhood_menu", "streets", Rg.All, "The streets of a city", "Alleys, docks and markets - quick hands and quicker feet.", S(DefaultSkills.Roguery, DefaultSkills.Athletics), DefaultCharacterAttributes.Cunning, 1, B("detail", "brawn"), delegate
		{
			CCPick.Childhood = "raised on city streets";
		});
		Add("narrative_childhood_menu", "boats", Rg.I | Rg.E, "On the fishing boats", "Nets, salt and cold water - and a knife for the catch.", S(DefaultSkills.Athletics, DefaultSkills.Throwing), DefaultCharacterAttributes.Endurance, 1, B("brawn"), delegate
		{
			CCPick.Childhood = "raised on the boats";
		});
	}

	private void AddEducation()
	{
		Add("narrative_education_menu", "squire", Rg.K, "A page made squire", "You polished a knight's mail, kept his horse, and learned the lance at the quintain.", S(DefaultSkills.Polearm, DefaultSkills.Riding), DefaultCharacterAttributes.Vigor, 1, B("horser", "watcher"), delegate
		{
			CCPick.Education = "a page, then a squire";
		});
		Add("narrative_education_menu", "squire", Rg.N, "A sworn sword's boy", "You carried a Northern rider's spears and learned to ride in the snow.", S(DefaultSkills.Polearm, DefaultSkills.Riding), DefaultCharacterAttributes.Vigor, 1, B("horser", "watcher"), delegate
		{
			CCPick.Education = "a sworn sword's boy";
		});
		Add("narrative_education_menu", "squire", Rg.I, "A ship's boy on a longship", "Oars, ropes and axes - and your first raid, watching from the stern.", S(DefaultSkills.TwoHanded, DefaultSkills.Athletics), DefaultCharacterAttributes.Vigor, 1, B("docker", "watcher"), delegate
		{
			CCPick.Education = "a ship's boy on a longship";
		});
		Add("narrative_education_menu", "squire", Rg.E, "A sellsword's page", "You kept a captain's gear in a free company and learned the business of war.", S(DefaultSkills.Polearm, DefaultSkills.Tactics), DefaultCharacterAttributes.Vigor, 1, B("watcher", "horser"), delegate
		{
			CCPick.Education = "a sellsword's page";
		});
		Add("narrative_education_menu", "citadel", Rg.Westeros, "A novice at the Citadel", "You forged a link or two of a maester's chain in Oldtown - and left before the rest.", S(DefaultSkills.Medicine, DefaultSkills.Engineering), DefaultCharacterAttributes.Intelligence, 1, B("doctor", "tutor"), delegate
		{
			CCPick.Education = "a novice at the Citadel";
		});
		Add("narrative_education_menu", "citadel", Rg.E, "Apprenticed to an alchemist", "Powders, poisons and potions in a city of a hundred secrets.", S(DefaultSkills.Medicine, DefaultSkills.Engineering), DefaultCharacterAttributes.Intelligence, 1, B("doctor", "tutor"), delegate
		{
			CCPick.Education = "an alchemist's apprentice";
		});
		Add("narrative_education_menu", "forge", Rg.All, "Apprenticed at a forge", "Bellows and hammer, until the steel came to know your hands.", S(DefaultSkills.Crafting, DefaultSkills.TwoHanded), DefaultCharacterAttributes.Endurance, 1, B("smith"), delegate
		{
			CCPick.Education = "a smith's apprentice";
		});
		Add("narrative_education_menu", "poach", Rg.All, "Poaching in a lord's wood", "His deer, his rabbits, his rangers - and you, quieter than all of them.", S(DefaultSkills.Bow, DefaultSkills.Scouting), DefaultCharacterAttributes.Cunning, 1, B("hunter", "herder"), delegate
		{
			CCPick.Education = "a poacher";
		});
		Add("narrative_education_menu", "gang", Rg.All, "Running with a gang", "Cutpurses and bravos; you learned a blade in the dark and what silence costs.", S(DefaultSkills.Roguery, DefaultSkills.Throwing), DefaultCharacterAttributes.Cunning, 1, B("ganger"), delegate
		{
			CCPick.Education = "ran with a gang";
		});
		Add("narrative_education_menu", "clerk", Rg.All, "A clerk in a counting-house", "Ledgers, cargoes and the cost of everything.", S(DefaultSkills.Trade, DefaultSkills.Steward), DefaultCharacterAttributes.Intelligence, 1, B("merchant", "marketer"), delegate
		{
			CCPick.Education = "a counting-house clerk";
		});
		Add("narrative_education_menu", "faith", Rg.K, "An acolyte of the Faith", "Prayers, healing and the hours of the sept - you nearly took vows.", S(DefaultSkills.Charm, DefaultSkills.Medicine), DefaultCharacterAttributes.Social, 1, B("tutor", "doctor"), delegate
		{
			CCPick.Education = "an acolyte of the Faith";
		});
		Add("narrative_education_menu", "hunt", Rg.N, "Hunting in the wolfswood", "Weeks under the pines with the huntsmen, tracking elk and wolves.", S(DefaultSkills.Bow, DefaultSkills.Scouting), DefaultCharacterAttributes.Endurance, 1, B("hunter"), delegate
		{
			CCPick.Education = "a huntsman of the wolfswood";
		});
	}

	private void AddYouth()
	{
		Add("narrative_youth_menu", "field", Rg.K, "Squired in the field", "You rode behind your knight against outlaws and raiders, and held his horse when the fighting began.", S(DefaultSkills.Polearm, DefaultSkills.Tactics), DefaultCharacterAttributes.Vigor, 1, B("cavalry", "rider"), delegate
		{
			CCPick.Youth = "squired in the field";
		});
		Add("narrative_youth_menu", "tourney", Rg.K, "Rode the tourney circuit", "From the lists at Maidenpool to the lists at Lannisport, a hedge squire with a borrowed horse.", S(DefaultSkills.Riding, DefaultSkills.Polearm), DefaultCharacterAttributes.Control, 1, B("rider", "groom"), delegate
		{
			CCPick.Youth = "rode the tourney circuit";
		});
		Add("narrative_youth_menu", "guard", Rg.Westeros, "In the household guard", "You walked your lord's walls and kept his gates through long winters.", S(DefaultSkills.OneHanded, DefaultSkills.Leadership), DefaultCharacterAttributes.Endurance, 1, B("guard", "infantry"), delegate
		{
			CCPick.Youth = "served in a lord's household guard";
		});
		Add("narrative_youth_menu", "steward", Rg.All, "A steward's right hand", "Keys, ledgers and harvests - you learned how a lordship is really run.", S(DefaultSkills.Steward, DefaultSkills.Trade), DefaultCharacterAttributes.Intelligence, 1, B("staff", "servant"), delegate
		{
			CCPick.Youth = "a steward's right hand";
		});
		Add("narrative_youth_menu", "company", Rg.All, "With a sellsword company", "In the Disputed Lands you learned what a contract is worth, and a crossbow.", S(DefaultSkills.Tactics, DefaultSkills.Crossbow), DefaultCharacterAttributes.Cunning, 1, B("skirmisher", "camp"), delegate
		{
			CCPick.Youth = "rode with a sellsword company";
		});
		Add("narrative_youth_menu", "roads", Rg.Westeros, "Keeping the roads", "With a hedge knight you hunted the outlaws who preyed on the kingsroad.", S(DefaultSkills.Scouting, DefaultSkills.OneHanded), DefaultCharacterAttributes.Endurance, 1, B("kern", "skirmisher", "rider"), delegate
		{
			CCPick.Youth = "kept the roads against outlaws";
		});
		Add("narrative_youth_menu", "raid", Rg.I, "Raiding with the longships", "You paid the iron price along the Stony Shore and came home with a thrall.", S(DefaultSkills.TwoHanded, DefaultSkills.Throwing), DefaultCharacterAttributes.Vigor, 1, B("infantry", "kern"), delegate
		{
			CCPick.Youth = "raided with the longships";
		});
		Add("narrative_youth_menu", "wall", Rg.N, "Ranging with the Watch's brothers", "You rode with black brothers beyond the Wall one summer, and came back.", S(DefaultSkills.Scouting, DefaultSkills.Bow), DefaultCharacterAttributes.Endurance, 1, B("kern", "skirmisher"), delegate
		{
			CCPick.Youth = "ranged beyond the Wall one summer";
		});
	}

	private void AddDeeds()
	{
		Add("narrative_adulthood_menu", "lists", Rg.All, "Unhorsed a knight in the lists", "A lucky lance or a true one - men still argue which.", S(DefaultSkills.Polearm, DefaultSkills.Riding), DefaultCharacterAttributes.Control, 1, B("defeated_enemy"), delegate
		{
			CCPick.Deed = "unhorsed a knight in the lists";
		}, new TraitObject[1] { DefaultTraits.Valor }, 50);
		Add("narrative_adulthood_menu", "village", Rg.All, "Saved a village from outlaws", "You stood at a ford with a handful of smallfolk, and the outlaws broke first.", S(DefaultSkills.OneHanded, DefaultSkills.Leadership), DefaultCharacterAttributes.Vigor, 1, B("saved_village"), delegate
		{
			CCPick.Deed = "saved a village from outlaws";
		}, new TraitObject[1] { DefaultTraits.Mercy }, 25);
		Add("narrative_adulthood_menu", "raiders", Rg.All, "Hunted down a band of raiders", "Three days on their track, and none of them left to hang.", S(DefaultSkills.Scouting, DefaultSkills.Tactics), DefaultCharacterAttributes.Cunning, 1, B("manhunt"), delegate
		{
			CCPick.Deed = "hunted down a band of raiders";
		}, new TraitObject[1] { DefaultTraits.Valor }, 25);
		Add("narrative_adulthood_menu", "siege", Rg.All, "Survived a siege", "Rats, rain and the rams at the gate - and you were still on the walls at the end.", S(DefaultSkills.Engineering, DefaultSkills.Athletics), DefaultCharacterAttributes.Endurance, 1, B("siege_survivor"), delegate
		{
			CCPick.Deed = "survived a siege";
		}, null, 25);
		Add("narrative_adulthood_menu", "duel", Rg.All, "Fought a duel - and won", "A matter of honour, steel at dawn, and a man who apologised in the end.", S(DefaultSkills.OneHanded, DefaultSkills.TwoHanded), DefaultCharacterAttributes.Vigor, 1, B("defeated_enemy"), delegate
		{
			CCPick.Deed = "fought a duel and won";
		}, new TraitObject[1] { DefaultTraits.Honor }, 25);
		Add("narrative_adulthood_menu", "table", Rg.All, "Was remembered at a great lord's table", "A jest, a song or a well-placed word - and a great lord asked your name.", S(DefaultSkills.Charm, DefaultSkills.Steward), DefaultCharacterAttributes.Social, 1, B("nice_person"), delegate
		{
			CCPick.Deed = "was remembered at a great lord's table";
		}, new TraitObject[1] { DefaultTraits.Calculating }, 50);
		Add("narrative_adulthood_menu", "fortune", Rg.All, "Made a small fortune", "A cargo, a wager, a well-timed loan - and coin in your purse.", S(DefaultSkills.Trade, DefaultSkills.Steward), DefaultCharacterAttributes.Intelligence, 1, B("investor", "caravan"), delegate
		{
			CCPick.Deed = "made a small fortune";
		}, null, 0, 1000);
		Add("narrative_adulthood_menu", "scandal", Rg.All, "Escaped a scandal", "A lord's daughter, a locked door, a window - and a name you still won't say.", S(DefaultSkills.Roguery, DefaultSkills.Charm), DefaultCharacterAttributes.Cunning, 1, B("escapade"), delegate
		{
			CCPick.Deed = "escaped a scandal";
		});
	}

	private void AddStartPage(string end)
	{
		NarrativeMenu narrativeMenuWithId = _m.GetNarrativeMenuWithId("narrative_age_selection_menu");
		NarrativeMenu menu = new NarrativeMenu("wk_start_menu", "narrative_age_selection_menu", end, new TextObject("{=!}Where Your Story Begins"), new TextObject("{=!}And so your story begins..."), narrativeMenuWithId.Characters, narrativeMenuWithId.GetNarrativeMenuCharacterArgs);
		_m.AddNewMenu(menu);
		Func<CharacterCreationManager, bool> func = (CharacterCreationManager m) => m.CharacterCreationContent.StartingAge <= Cfg.S.SquireMaxAge;
		Action<string, Rg, string, string, Func<CharacterCreationManager, bool>> action = delegate(string id, Rg where, string title, string desc, Func<CharacterCreationManager, bool> ok)
		{
			menu.AddNarrativeMenuOption(new NarrativeMenuOption("wk_start_" + id + "_" + (int)where, new TextObject("{=!}" + title), new TextObject("{=!}" + desc), delegate
			{
			}, (CharacterCreationManager m) => (Here(m) & where) != 0 && (ok == null || ok(m)), delegate(CharacterCreationManager m)
			{
				try
				{
					StartingKit.Preview(menu.Characters, StartingKit.Build(Starts.KitFor(id), Culture(m), CCPick.Origin));
				}
				catch (Exception ex2)
				{
					Cfg.Log("kit: " + ex2.Message);
				}
			}, delegate(CharacterCreationManager m)
			{
				CCPick.Start = id;
				CCPick.Done = true;
				CharacterCreationHook.ReadSquireAge(m);
				try
				{
					StartingKit.Apply(StartingKit.Build(Starts.KitFor(id), Culture(m), CCPick.Origin));
				}
				catch (Exception ex)
				{
					Cfg.Log("kit: " + ex.Message);
				}
			}));
		};
		foreach (Starts.Def item in Starts.Page)
		{
			Rg arg = ((((uint)item.Where & (true ? 1u : 0u)) != 0) ? Rg.K : ((Rg)0)) | ((((uint)item.Where & 2u) != 0) ? (Rg.N | Rg.I) : ((Rg)0)) | ((((uint)item.Where & 4u) != 0) ? Rg.E : ((Rg)0));
			action(item.Id, arg, item.Title, item.Blurb, (!item.Young) ? null : func);
		}
	}
}
