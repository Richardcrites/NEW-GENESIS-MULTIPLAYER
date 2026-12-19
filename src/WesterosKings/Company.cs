using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Party.PartyComponents;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.ObjectSystem;

namespace WesterosKings;

public class Company : Ported
{
	internal class CoOffer
	{
		public Kingdom K;

		public int Days;

		public int Pay;

		public int Purse;

		public int Bonus;

		public string Enemies;
	}

	internal class Job
	{
		public string Id;

		public string Kind;

		public string Giver;

		public string GiverTown;

		public string TargetTown;

		public string TargetHero;

		public string Data;

		public string Text;

		public int Reward;

		public double Deadline;
	}

	internal string _purpose = string.Empty;

	internal List<string> _upgrades = new List<string>();

	internal List<string> _officers = new List<string>();

	internal int _fame;

	internal static readonly string[][] Purposes = new string[6][]
	{
		new string[3] { "freecompany", "A free company", "Swords for hire. More soldiering contracts and war offers; the training yard works harder." },
		new string[3] { "errant", "Knights errant", "Protect the smallfolk, ride in the lists. Smallfolk contracts; honour and renown come easier." },
		new string[3] { "outlaws", "An outlaw band", "The Brotherhood way, or the other way. Smuggling, robbery and bounties; more gold, less honour." },
		new string[3] { "pilgrims", "Pilgrims and scholars", "Escort septons, carry letters, find books and remedies. Learning contracts; the chapel and healer's tent do more." },
		new string[3] { "wanderers", "Wanderers", "See the Seven Kingdoms and beyond. More road events, scouting and odd jobs." },
		new string[3] { "claimant", "A claimant's cause", "A house to restore or a seat to win. Lords' favour contracts; friendships with nobles grow faster." }
	};

	internal static readonly string[][] Posts = new string[9][]
	{
		new string[4] { "champion", "Champion", "OneHanded", "Fights your duels and bouts; the company's best sword." },
		new string[4] { "physician", "Physician", "Medicine", "Heals the wounded each day." },
		new string[4] { "quartermaster", "Quartermaster", "Steward", "Keeps the stores - lower costs, better morale." },
		new string[4] { "master", "Master-at-arms", "Leadership", "Trains the men each day." },
		new string[4] { "chaplain", "Chaplain", "Charm", "Septon or septa - eases your stress and the men's fears." },
		new string[4] { "smith", "Smith", "Crafting", "Keeps the gear - the armorer's work comes cheaper, and inspiration may strike." },
		new string[4] { "huntsman", "Huntsman", "Scouting", "Hunts for the pot and scouts the road." },
		new string[4] { "herald", "Herald", "Charm", "Sings your name - your tales travel faster." },
		new string[4] { "cook", "Cook", "Steward", "Feeds the camp - morale." }
	};

	internal static readonly string[][] Upgrades = new string[7][]
	{
		new string[4] { "forge", "A field forge", "1500", "The armorer's prices fall; your smith can work here." },
		new string[4] { "healer", "A healer's tent", "1200", "More wounded mend each day." },
		new string[4] { "chapel", "A chapel tent", "800", "Stress eases each day; the faithful trust you." },
		new string[4] { "yard", "A training yard", "1500", "Your men and companions train each day." },
		new string[4] { "kennels", "Kennels", "700", "Hounds for hunting and the road." },
		new string[4] { "cookfire", "A proper cook-fire", "500", "Morale." },
		new string[4] { "banner", "A herald's banner", "1000", "Your name is known - tales travel faster, renown comes easier." }
	};

	internal bool _coFounded;

	internal string _coName = string.Empty;

	internal int _coRep;

	internal int _coContracts;

	internal int _coBroken;

	internal int _coBattles;

	internal string _coKingdomId = string.Empty;

	internal CampaignTime _coEnds = CampaignTime.Zero;

	internal int _coBonus;

	internal int _coDaysNoWar;

	internal static readonly int[] RepTiers = new int[5] { 0, 15, 40, 80, 150 };

	internal static readonly string[] RepNames = new string[5] { "an unknown band", "sellswords of some note", "a free company of good name", "a renowned free company", "a legendary free company" };

	internal List<string> _contracts = new List<string>();

	internal static readonly Dictionary<string, string[]> KindsFor = new Dictionary<string, string[]>
	{
		{
			"freecompany",
			new string[5] { "hunt", "hunt", "guard", "recruits", "escort" }
		},
		{
			"errant",
			new string[4] { "hunt", "dispute", "escort", "guard" }
		},
		{
			"outlaws",
			new string[4] { "smuggle", "smuggle", "debt", "hunt" }
		},
		{
			"pilgrims",
			new string[4] { "escort", "escort", "deliver", "dispute" }
		},
		{
			"wanderers",
			new string[4] { "deliver", "escort", "hunt", "smuggle" }
		},
		{
			"claimant",
			new string[4] { "deliver", "dispute", "recruits", "hunt" }
		},
		{
			string.Empty,
			new string[6] { "hunt", "deliver", "escort", "dispute", "guard", "debt" }
		}
	};

	private static readonly Dictionary<string, string[]> OutlawsOf = new Dictionary<string, string[]>
	{
		{
			"aserai",
			new string[2] { "desert_bandits", "mountain_bandits" }
		},
		{
			"dorne",
			new string[2] { "desert_bandits", "mountain_bandits" }
		},
		{
			"battania",
			new string[2] { "forest_bandits", "mountain_bandits" }
		},
		{
			"north",
			new string[2] { "forest_bandits", "mountain_bandits" }
		},
		{
			"freefolk",
			new string[2] { "forest_bandits", "mountain_bandits" }
		},
		{
			"skagosi",
			new string[2] { "mountain_bandits", "forest_bandits" }
		},
		{
			"sturgia",
			new string[1] { "sea_raiders" }
		},
		{
			"ironborn",
			new string[1] { "sea_raiders" }
		},
		{
			"vale",
			new string[1] { "mountain_bandits" }
		},
		{
			"vlandia",
			new string[2] { "mountain_bandits", "forest_bandits" }
		},
		{
			"reach",
			new string[2] { "forest_bandits", "looters" }
		},
		{
			"river",
			new string[2] { "forest_bandits", "looters" }
		},
		{
			"riverlands",
			new string[2] { "forest_bandits", "looters" }
		},
		{
			"crownlands",
			new string[2] { "forest_bandits", "looters" }
		},
		{
			"stormlands",
			new string[2] { "forest_bandits", "mountain_bandits" }
		},
		{
			"dragonstone",
			new string[2] { "sea_raiders", "looters" }
		},
		{
			"nightswatch",
			new string[1] { "forest_bandits" }
		},
		{
			"khuzait",
			new string[1] { "steppe_bandits" }
		},
		{
			"yiti",
			new string[2] { "yiti_bandits", "steppe_bandits" }
		}
	};

	public override string Name => "company";

	public static Company I => WkBehavior.Get<Company>();

	internal string PurposeName
	{
		get
		{
			string[] array = Purposes.FirstOrDefault((string[] x) => x[0] == _purpose);
			return (array == null) ? "no purpose yet" : array[1];
		}
	}

	internal float TaleSpeedBonus => ((Officer("herald") == null) ? 0f : (0.2f + (float)OfficerSkill("herald") / 1000f)) + ((!Has("banner")) ? 0f : 0.25f);

	internal float ArmorerDiscount => ((!Has("forge")) ? 0f : 0.15f) + ((Officer("smith") == null) ? 0f : Math.Min(0.15f, (float)OfficerSkill("smith") / 1000f));

	internal int RepTier
	{
		get
		{
			int result = 0;
			for (int i = 0; i < RepTiers.Length; i++)
			{
				if (_coRep >= RepTiers[i])
				{
					result = i;
				}
			}
			return result;
		}
	}

	internal float RepFactor => 1f + 0.15f * (float)RepTier;

	internal Kingdom Employer => (!string.IsNullOrEmpty(_coKingdomId)) ? Kingdom.All.FirstOrDefault((Kingdom k) => k.StringId == _coKingdomId) : null;

	internal bool UnderContract => Employer != null;

	public override void Daily()
	{
		CompanyDaily();
		CampDaily();
	}

	public override void Hourly()
	{
		ContractsHourly();
	}

	public override void Register()
	{
		CampaignEvents.MapEventEnded.AddNonSerializedListener(this, delegate(MapEvent me)
		{
			if (Ported.NotHunt(me))
			{
				try
				{
					CompanyBattle(me);
					ContractsBattle(me);
				}
				catch (Exception ex)
				{
					Cfg.Log("company battle: " + ex.Message);
				}
			}
		});
	}

	public override void Session(CampaignGameStarter st)
	{
		CompanyMenus(st);
		AddCompanyCampMenus(st);
		AddContractMenus(st);
	}

	public override string Notes(Hero h)
	{
		return Ported.Join(CampNotes(h.StringId), JobNotes(h.StringId));
	}

	public override object SaveState()
	{
		CompanyState companyState = new CompanyState();
		companyState._coFounded = _coFounded;
		companyState._coName = _coName;
		companyState._coRep = _coRep;
		companyState._coContracts = _coContracts;
		companyState._coBroken = _coBroken;
		companyState._coBattles = _coBattles;
		companyState._coKingdomId = _coKingdomId;
		companyState._coEnds = _coEnds.ToMilliseconds;
		companyState._coBonus = _coBonus;
		companyState._contracts = _contracts;
		companyState._purpose = _purpose;
		companyState._upgrades = _upgrades;
		companyState._officers = _officers;
		companyState._fame = _fame;
		return companyState;
	}

	public override void LoadState(string json)
	{
		if (!string.IsNullOrEmpty(json))
		{
			CompanyState companyState = WkSystem.FromJson<CompanyState>(json);
			_coFounded = companyState._coFounded;
			_coName = companyState._coName ?? string.Empty;
			_coRep = companyState._coRep;
			_coContracts = companyState._coContracts;
			_coBroken = companyState._coBroken;
			_coBattles = companyState._coBattles;
			_coKingdomId = companyState._coKingdomId ?? string.Empty;
			_coEnds = CampaignTime.Milliseconds((long)Math.Round(companyState._coEnds));
			_coBonus = companyState._coBonus;
			_contracts = companyState._contracts ?? new List<string>();
			_purpose = companyState._purpose ?? string.Empty;
			_upgrades = companyState._upgrades ?? new List<string>();
			_officers = companyState._officers ?? new List<string>();
			_fame = companyState._fame;
		}
	}

	internal bool Has(string up)
	{
		return _upgrades.Contains(up);
	}

	internal Hero Officer(string post)
	{
		string text = _officers.FirstOrDefault((string x) => x.StartsWith(post + "|"));
		Hero hero = ((text == null) ? null : Radiant.RH(text.Split('|')[1]));
		return (hero == null || !hero.IsAlive || hero.PartyBelongedTo != MobileParty.MainParty) ? null : hero;
	}

	internal string PostOf(Hero h)
	{
		if (h == null)
		{
			return null;
		}
		string e = _officers.FirstOrDefault((string x) => x.EndsWith("|" + h.StringId));
		return (e == null) ? null : Posts.First((string[] p) => p[0] == e.Split('|')[0])[1];
	}

	internal int OfficerSkill(string post)
	{
		Hero hero = Officer(post);
		if (hero == null)
		{
			return 0;
		}
		string[] array = Posts.First((string[] p) => p[0] == post);
		SkillObject @object = MBObjectManager.Instance.GetObject<SkillObject>(array[2]);
		return (@object != null) ? hero.GetSkillValue(@object) : 0;
	}

	internal void CampDaily()
	{
		if (!Cfg.S.CompanyCamp || RotEnlist.IsEnlisted)
		{
			return;
		}
		MobileParty mainParty = MobileParty.MainParty;
		if (mainParty == null || mainParty.MapEvent != null)
		{
			return;
		}
		TroopRoster memberRoster = mainParty.MemberRoster;
		int num = OfficerSkill("physician") / 40 + (Has("healer") ? 3 : 0) + ((_purpose == "pilgrims" && Has("healer")) ? 2 : 0);
		if (num > 0)
		{
			foreach (TroopRosterElement item in (from x in memberRoster.GetTroopRoster()
				where x.Character != null && !x.Character.IsHero && x.WoundedNumber > 0
				select x).ToList())
			{
				if (num <= 0)
				{
					break;
				}
				int num2 = Math.Min(num, item.WoundedNumber);
				memberRoster.AddToCounts(item.Character, 0, insertAtFront: false, -num2);
				num -= num2;
			}
		}
		int num3 = OfficerSkill("master") / 2 + (Has("yard") ? 60 : 0) + ((_purpose == "freecompany" && Has("yard")) ? 40 : 0);
		if (num3 > 0)
		{
			foreach (TroopRosterElement item2 in (from x in memberRoster.GetTroopRoster()
				where x.Character != null && !x.Character.IsHero
				select x).ToList())
			{
				memberRoster.AddXpToTroop(item2.Character, num3);
			}
			if (Has("yard"))
			{
				foreach (Hero item3 in Life.Companions())
				{
					item3.AddSkillXp(DefaultSkills.OneHanded, 30f);
					item3.AddSkillXp(DefaultSkills.Athletics, 20f);
				}
			}
		}
		float num4 = ((Officer("cook") == null) ? 0f : 2f) + ((Officer("quartermaster") == null) ? 0f : 1f) + ((!Has("cookfire")) ? 0f : 2f);
		if (num4 > 0f)
		{
			try
			{
				mainParty.RecentEventsMorale = Math.Min(mainParty.RecentEventsMorale + num4, 20f);
			}
			catch
			{
			}
		}
		int num5 = ((Officer("chaplain") != null) ? (1 + OfficerSkill("chaplain") / 100) : 0) + (Has("chapel") ? 1 : 0);
		if (num5 > 0 && Life.I._stress > 0)
		{
			Life.I._stress = Math.Max(0, Life.I._stress - num5);
		}
		if ((Officer("huntsman") != null || Has("kennels")) && MBRandom.RandomFloat < 0.4f)
		{
			ItemObject itemObject = MBObjectManager.Instance.GetObject<ItemObject>("meat") ?? MBObjectManager.Instance.GetObject<ItemObject>("grain");
			if (itemObject != null)
			{
				mainParty.ItemRoster.AddToCounts(itemObject, 1 + (Has("kennels") ? 1 : 0) + OfficerSkill("huntsman") / 100);
			}
		}
		string[][] posts = Posts;
		foreach (string[] array in posts)
		{
			Hero hero = Officer(array[0]);
			SkillObject skillObject = ((hero == null) ? null : MBObjectManager.Instance.GetObject<SkillObject>(array[2]));
			if (skillObject != null)
			{
				hero.AddSkillXp(skillObject, 40f);
			}
		}
	}

	internal void AddCompanyCampMenus(CampaignGameStarter starter)
	{
		string[] array = new string[4] { "practice_drills_menu", "town", "castle", "village" };
		foreach (string text in array)
		{
			try
			{
				starter.AddGameMenuOption(text, "wk_company_" + text, "{=!}Your company" + ((!(text == "practice_drills_menu")) ? string.Empty : " (the camp)"), delegate(MenuCallbackArgs a)
				{
					if (!Cfg.S.CompanyCamp || RotEnlist.IsEnlisted)
					{
						return false;
					}
					a.optionLeaveType = GameMenuOption.LeaveType.Manage;
					return true;
				}, delegate
				{
					Later.Run(ShowCamp);
				});
			}
			catch (Exception ex)
			{
				Cfg.Log("camp menu (" + text + "): " + ex.Message);
			}
		}
	}

	internal void ShowCamp()
	{
		List<InquiryElement> list = new List<InquiryElement>();
		list.Add(new InquiryElement("purpose", "Purpose: " + PurposeName, null, isEnabled: true, "What the company is for - it shapes your work."));
		list.Add(new InquiryElement("officers", "Officers (" + _officers.Count((string x) => Radiant.RH(x.Split('|')[1]) != null) + ")", null, isEnabled: true, "Give your companions posts."));
		list.Add(new InquiryElement("upgrades", "Improve the camp (" + _upgrades.Count + "/" + Upgrades.Length + ")", null, isEnabled: true, "Forge, healer's tent, chapel, training yard..."));
		list.Add(new InquiryElement("work", "Seek work", null, Settlement.CurrentSettlement != null, (Settlement.CurrentSettlement == null) ? "Ask in a town, castle or village." : "Contracts on offer here."));
		list.Add(new InquiryElement("contracts", "Your contracts (" + _contracts.Count + ")", null, _contracts.Count > 0, "What you've taken on."));
		List<InquiryElement> inquiryElements = list;
		string descriptionText = ((!_coFounded || _coName.Length <= 0) ? string.Concat(Hero.MainHero.Name, "'s company") : _coName) + " - " + PurposeName + ". Fame " + _fame + ".\n" + ((_officers.Count <= 0) ? "No officers yet." : string.Join(", ", from p in Posts
			where Officer(p[0]) != null
			select p[1] + ": " + Officer(p[0]).Name)) + ((_upgrades.Count <= 0) ? string.Empty : ("\nCamp: " + string.Join(", ", from u in Upgrades
			where Has(u[0])
			select u[1].Replace("A ", string.Empty).Replace("a ", string.Empty))));
		Pace.Multi(new MultiSelectionInquiryData("Your company", descriptionText, inquiryElements, isExitShown: true, 1, 1, "Open", "Close", delegate(List<InquiryElement> sel)
		{
			if (sel != null && sel.Count != 0)
			{
				string id = (string)sel[0].Identifier;
				Later.Run(delegate
				{
					if (id == "purpose")
					{
						ChoosePurpose();
					}
					else if (id == "officers")
					{
						ChooseOfficers();
					}
					else if (id == "upgrades")
					{
						ChooseUpgrade();
					}
					else if (id == "work")
					{
						SeekWork();
					}
					else
					{
						ShowContracts();
					}
				});
			}
		}, null, string.Empty), pause: true);
	}

	internal void ChoosePurpose()
	{
		List<InquiryElement> inquiryElements = Purposes.Select((string[] p) => new InquiryElement(p[0], p[1] + ((!(p[0] == _purpose)) ? string.Empty : " (now)"), null, p[0] != _purpose, p[2])).ToList();
		Pace.Multi(new MultiSelectionInquiryData("The company's purpose", "What is your company for? You can change it later, but your men will grumble.", inquiryElements, isExitShown: true, 1, 1, "Choose", "Back", delegate(List<InquiryElement> sel)
		{
			if (sel != null && sel.Count != 0)
			{
				string purpose = _purpose;
				_purpose = (string)sel[0].Identifier;
				if (purpose.Length > 0)
				{
					try
					{
						MobileParty.MainParty.RecentEventsMorale -= 10f;
					}
					catch
					{
					}
				}
				if (_purpose == "outlaws")
				{
					Life.I.TraitPts("Honor", -20);
				}
				if (_purpose == "errant")
				{
					Life.I.TraitPts("Honor", 10);
				}
				Cfg.Log("Company purpose: " + _purpose);
				World.I.Tell("now leads " + PurposeName.ToLowerInvariant().Replace("a ", "a company of ").Replace("an outlaw band", "an outlaw band"), (_purpose == "outlaws") ? (-1) : 0);
				Later.Run(ShowCamp);
			}
		}, delegate
		{
			Later.Run(ShowCamp);
		}, string.Empty), pause: true);
	}

	internal void ChooseOfficers()
	{
		List<InquiryElement> inquiryElements = Posts.Select(delegate(string[] p)
		{
			Hero hero = Officer(p[0]);
			return new InquiryElement(p[0], p[1] + ": " + ((hero == null) ? "-" : hero.Name.ToString()), null, isEnabled: true, p[3] + " (" + p[2] + ")");
		}).ToList();
		Pace.Multi(new MultiSelectionInquiryData("Officers", "Choose a post to fill.", inquiryElements, isExitShown: true, 1, 1, "Choose", "Back", delegate(List<InquiryElement> sel)
		{
			if (sel != null && sel.Count != 0)
			{
				string post = (string)sel[0].Identifier;
				Later.Run(delegate
				{
					PickOfficer(post);
				});
			}
		}, delegate
		{
			Later.Run(ShowCamp);
		}, string.Empty), pause: true);
	}

	internal void PickOfficer(string post)
	{
		string[] row = Posts.First((string[] p) => p[0] == post);
		SkillObject sk = MBObjectManager.Instance.GetObject<SkillObject>(row[2]);
		List<Hero> source = (from x in MobileParty.MainParty.MemberRoster.GetTroopRoster()
			where x.Character != null && x.Character.IsHero && x.Character.HeroObject != Hero.MainHero
			select x.Character.HeroObject).ToList();
		List<InquiryElement> list = source.Select((Hero h) => new InquiryElement(h.StringId, string.Concat(h.Name, " - ", row[2], " ", (sk != null) ? h.GetSkillValue(sk) : 0, (PostOf(h) == null) ? string.Empty : (" (" + PostOf(h) + ")")), null, isEnabled: true, string.Empty)).ToList();
		list.Insert(0, new InquiryElement("none", "Nobody", null, isEnabled: true, string.Empty));
		Pace.Multi(new MultiSelectionInquiryData(row[1], row[3], list, isExitShown: true, 1, 1, "Appoint", "Back", delegate(List<InquiryElement> sel)
		{
			if (sel != null && sel.Count != 0)
			{
				string id = (string)sel[0].Identifier;
				_officers.RemoveAll((string x) => x.StartsWith(post + "|"));
				if (id != "none")
				{
					_officers.RemoveAll((string x) => x.EndsWith("|" + id));
					_officers.Add(post + "|" + id);
					Hero hero = Radiant.RH(id);
					if (hero != null)
					{
						Life.Rel(hero, 2);
						World.Remember(string.Concat(Hero.MainHero.Name, " made ", hero.Name, " the company's ", row[1].ToLowerInvariant(), "."), new Hero[1] { hero });
					}
				}
				Later.Run(ChooseOfficers);
			}
		}, delegate
		{
			Later.Run(ChooseOfficers);
		}, string.Empty), pause: true);
	}

	internal void ChooseUpgrade()
	{
		List<InquiryElement> inquiryElements = Upgrades.Select((string[] u) => new InquiryElement(u[0], u[1] + ((!Has(u[0])) ? (" - " + u[2] + " gold") : " (built)"), null, !Has(u[0]) && Hero.MainHero.Gold >= int.Parse(u[2]), u[3])).ToList();
		Pace.Multi(new MultiSelectionInquiryData("Improve the camp", "Gold: " + Hero.MainHero.Gold, inquiryElements, isExitShown: true, 1, 1, "Build", "Back", delegate(List<InquiryElement> sel)
		{
			if (sel != null && sel.Count != 0)
			{
				string id = (string)sel[0].Identifier;
				string[] array = Upgrades.First((string[] x) => x[0] == id);
				int num = int.Parse(array[2]);
				if (Hero.MainHero.Gold >= num)
				{
					Hero.MainHero.ChangeHeroGold(-num);
					_upgrades.Add(id);
					_fame += 2;
					Cfg.Say(array[1] + " - built.");
					Cfg.Log("Camp upgrade: " + id);
					Later.Run(ChooseUpgrade);
				}
			}
		}, delegate
		{
			Later.Run(ShowCamp);
		}, string.Empty), pause: true);
	}

	internal string CampNotes(string id)
	{
		if (!Cfg.S.CompanyCamp)
		{
			return null;
		}
		Hero hero = Radiant.RH(id);
		if (hero == null)
		{
			return null;
		}
		string text = PostOf(hero);
		if (text != null && hero.PartyBelongedTo == MobileParty.MainParty)
		{
			return string.Concat("You are the ", text.ToLowerInvariant(), " of ", Hero.MainHero.Name, "'s company (", PurposeName.ToLowerInvariant(), ").");
		}
		if (_fame >= 20 && _purpose.Length > 0)
		{
			return string.Concat(Hero.MainHero.Name, " leads ", PurposeName.ToLowerInvariant(), " of some fame.");
		}
		return null;
	}

	internal void AddRep(int n, string why)
	{
		if (!_coFounded || n == 0)
		{
			return;
		}
		int repTier = RepTier;
		_coRep = Math.Max(0, _coRep + n);
		Cfg.Log("Company reputation " + ((n <= 0) ? string.Empty : "+") + n + " (" + why + ") = " + _coRep);
		if (RepTier > repTier)
		{
			Later.Run(delegate
			{
				Pace.Inquiry(new InquiryData(_coName, "Word travels the roads and the taverns: " + _coName + " are now spoken of as " + RepNames[RepTier] + ".\n\nBetter contracts will find you, and better pay.", isAffirmativeOptionShown: true, isNegativeOptionShown: false, "Good", null, null, null, string.Empty), pause: true);
			});
		}
		else if (n < 0)
		{
			Cfg.Say(_coName + "'s name suffers: " + why + ".");
		}
	}

	internal void CompanyMenus(CampaignGameStarter starter)
	{
		string[] array = new string[2] { "town", "castle" };
		foreach (string text in array)
		{
			starter.AddGameMenuOption(text, "wk_co_found_" + text, "{=!}Raise a free company", delegate(MenuCallbackArgs args)
			{
				if (!Cfg.S.SellswordPath || _coFounded)
				{
					return false;
				}
				args.optionLeaveType = GameMenuOption.LeaveType.Recruit;
				string text3 = FoundRefusal();
				if (text3 != null)
				{
					args.IsEnabled = false;
					args.Tooltip = new TextObject("{=!}" + text3);
				}
				return true;
			}, delegate
			{
				Later.Run(AskCompanyName);
			});
			starter.AddGameMenuOption(text, "wk_co_seek_" + text, "{=!}Seek a contract for your company", delegate(MenuCallbackArgs args)
			{
				if (!Cfg.S.SellswordPath || !_coFounded)
				{
					return false;
				}
				args.optionLeaveType = GameMenuOption.LeaveType.Mission;
				string text2 = SeekRefusal();
				if (text2 != null)
				{
					args.IsEnabled = false;
					args.Tooltip = new TextObject("{=!}" + text2);
				}
				return true;
			}, delegate
			{
				Later.Run(ShowOffers);
			});
		}
	}

	internal string FoundRefusal()
	{
		Clan playerClan = Clan.PlayerClan;
		if (playerClan.Kingdom != null && !playerClan.IsUnderMercenaryService)
		{
			return "A sworn vassal can't raise a free company. Leave your realm first.";
		}
		int num = MobileParty.MainParty.MemberRoster.TotalManCount - 1;
		if (num < Cfg.S.CompanyMinTroops)
		{
			return "You need at least " + Cfg.S.CompanyMinTroops + " fighting men (you have " + num + ").";
		}
		if (Hero.MainHero.Gold < Cfg.S.CompanyFoundingCost)
		{
			return "Banners, contracts and a war chest: " + Cfg.S.CompanyFoundingCost + " gold.";
		}
		return null;
	}

	internal string SeekRefusal()
	{
		Clan playerClan = Clan.PlayerClan;
		if (UnderContract)
		{
			return string.Concat("You are under contract to ", Employer.Name, " for ", Math.Max(0, (int)Math.Ceiling(_coEnds.RemainingDaysFromNow)), " more days.");
		}
		if (playerClan.Kingdom != null)
		{
			return (!playerClan.IsUnderMercenaryService) ? "A sworn vassal takes no contracts." : string.Concat("You already serve ", playerClan.Kingdom.Name, " as sellswords. Leave that service first.");
		}
		if (RotEnlist.IsEnlisted)
		{
			return "Not while you ride in another lord's company.";
		}
		int num = MobileParty.MainParty.MemberRoster.TotalManCount - 1;
		if (num < Cfg.S.CompanyMinTroops / 2)
		{
			return "Your company is too thin to hire out (" + num + " men).";
		}
		return null;
	}

	internal void AskCompanyName()
	{
		string suggestion = ((Ported.Orig == Origin.Bastard || Ported.Orig == Origin.Orphan) ? "The Nameless Swords" : ((Ported._houseName.Length <= 0) ? "The Free Swords" : ("The " + Ported._houseName + " Free Company")));
		if (Ported._houseName == "Dayne")
		{
			suggestion = "The Morning Company";
		}
		InformationManager.ShowTextInquiry(new TextInquiryData("Raise a free company", "Every company needs a name to be sung - or cursed - in taverns from Oldtown to Pentos.\n\nRaising it costs " + Cfg.S.CompanyFoundingCost + " gold. Your men become its first sworn swords.", isAffirmativeOptionShown: true, isNegativeOptionShown: true, "Raise the banner", "Not yet", delegate(string name)
		{
			Later.Run(delegate
			{
				FoundCompany((!string.IsNullOrWhiteSpace(name)) ? name.Trim() : suggestion);
			});
		}, null, shouldInputBeObfuscated: false, (string s) => new Tuple<bool, string>(s != null && s.Trim().Length >= 3 && s.Trim().Length <= 40, "3 to 40 letters."), string.Empty, suggestion), pauseGameActiveState: true);
	}

	internal void FoundCompany(string name)
	{
		string text = FoundRefusal();
		if (text != null)
		{
			Pace.Inquiry(new InquiryData("Not yet", text, isAffirmativeOptionShown: true, isNegativeOptionShown: false, "Close", null, null, null, string.Empty), pause: true);
			return;
		}
		GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, Cfg.S.CompanyFoundingCost);
		_coFounded = true;
		_coName = name;
		_coRep = Math.Max(_coRep, Ported._isKnight ? 10 : 0) + Ported._tourneyWins * 2;
		Cfg.Log("Founded company: " + name + " rep=" + _coRep);
		World.Remember(string.Concat(Hero.MainHero.Name, " raised a free company, ", name, ", and you are among its first sworn swords."));
		Pace.Inquiry(new InquiryData(name, "You raise your banner over " + name + ".\n\nFrom now on, realms at war will pay for your swords. Look for \"Seek a contract\" in any town or castle." + ((!Ported._isKnight) ? string.Empty : "\n\nA knight leading sellswords is a rare thing - your name opens doors (+10 reputation).") + "\n\nAlso name your clan after the company?", isAffirmativeOptionShown: true, isNegativeOptionShown: true, "Yes, rename my clan", "Keep my clan's name", delegate
		{
			try
			{
				TextObject textObject = new TextObject("{=!}" + name);
				Clan.PlayerClan.ChangeClanName(textObject, textObject);
			}
			catch (Exception ex2)
			{
				Cfg.Log("rename: " + ex2.Message);
			}
		}, null, string.Empty), pause: true);
		try
		{
			Ported.SyncAIInfluence();
		}
		catch (Exception ex)
		{
			Cfg.Log("AII sync: " + ex.Message);
		}
	}

	internal List<CoOffer> MakeOffers()
	{
		Settlement here = Settlement.CurrentSettlement;
		Hero me = Hero.MainHero;
		List<CoOffer> list = new List<CoOffer>();
		List<Kingdom> source = Kingdom.All.Where((Kingdom k) => k != null && !k.IsEliminated && k.Leader != null && k != Clan.PlayerClan.Kingdom && Kingdom.All.Any((Kingdom o) => o != k && !o.IsEliminated && FactionManager.IsAtWarAgainstFaction(k, o)) && me.GetRelation(k.Leader) > Cfg.S.CompanyMinRelationWithKing).ToList();
		List<Kingdom> list2 = (from k in source
			orderby here != null && here.MapFaction == k descending, MBRandom.RandomFloat
			select k).Take(3 + RepTier / 2).ToList();
		int num = Math.Max(1, MobileParty.MainParty.MemberRoster.TotalManCount - 1);
		foreach (Kingdom i in list2)
		{
			int num2;
			try
			{
				num2 = Campaign.Current.Models.MinorFactionsModel.GetMercenaryAwardFactorToJoinKingdom(Clan.PlayerClan, i);
			}
			catch
			{
				num2 = 50;
			}
			CoOffer coOffer = new CoOffer();
			coOffer.K = i;
			CoOffer coOffer2 = coOffer;
			coOffer2.Days = (new int[4] { 20, 30, 45, 60 })[MBRandom.RandomInt(4)];
			coOffer2.Pay = Math.Max(1, (int)((float)num2 * RepFactor * Cfg.S.CompanyPayFactor));
			coOffer2.Purse = (int)((float)(num * Cfg.S.CompanyPursePerMan) * RepFactor * ((float)coOffer2.Days / 30f));
			coOffer2.Bonus = coOffer2.Purse;
			coOffer2.Enemies = string.Join(", ", (from x in Kingdom.All
				where x != i && !x.IsEliminated && FactionManager.IsAtWarAgainstFaction(i, x)
				select x.Name.ToString()).Take(3));
			list.Add(coOffer2);
		}
		return list;
	}

	internal void ShowOffers()
	{
		string text = SeekRefusal();
		if (text != null)
		{
			Pace.Inquiry(new InquiryData("No contract", text, isAffirmativeOptionShown: true, isNegativeOptionShown: false, "Close", null, null, null, string.Empty), pause: true);
			return;
		}
		List<CoOffer> offers = MakeOffers();
		if (offers.Count == 0)
		{
			Pace.Inquiry(new InquiryData("No contract", "No realm at war will hire " + _coName + " just now. Peace is bad for business - try again in a few days, or mend fences with a king.", isAffirmativeOptionShown: true, isNegativeOptionShown: false, "Close", null, null, null, string.Empty), pause: true);
			return;
		}
		List<InquiryElement> inquiryElements = offers.Select((CoOffer o, int i) => new InquiryElement(i, string.Concat(o.K.Name, ": ", o.Days, " days, purse ", o.Purse, " + ", o.Bonus, " on completion"), null, isEnabled: true, "At war with " + o.Enemies + ".\nDaily pay at x" + o.Pay + " (the realm's mercenary rate).\nPurse now: " + o.Purse + " gold. Completion bonus: " + o.Bonus + " gold.\nBreaking the contract early costs your company's name.")).ToList();
		Pace.Multi(new MultiSelectionInquiryData(_coName + " - contracts", "Your name: " + RepNames[RepTier] + " (" + _coRep + "). Contracts honored: " + _coContracts + ((_coBroken <= 0) ? string.Empty : (", broken: " + _coBroken)) + ".\n\nWhich realm buys your swords?", inquiryElements, isExitShown: true, 1, 1, "Sign", "Walk away", delegate(List<InquiryElement> sel)
		{
			if (sel != null && sel.Count != 0)
			{
				CoOffer o2 = offers[(int)sel[0].Identifier];
				Later.Run(delegate
				{
					Sign(o2);
				});
			}
		}, null, string.Empty), pause: true);
	}

	internal void Sign(CoOffer o)
	{
		if (SeekRefusal() != null || o.K.IsEliminated)
		{
			return;
		}
		try
		{
			ChangeKingdomAction.ApplyByJoinFactionAsMercenary(Clan.PlayerClan, o.K, CampaignTime.DaysFromNow(o.Days), o.Pay);
		}
		catch (Exception ex)
		{
			Cfg.Log("contract join: " + ex);
			Pace.Inquiry(new InquiryData("No contract", "The contract fell through.", isAffirmativeOptionShown: true, isNegativeOptionShown: false, "Close", null, null, null, string.Empty), pause: true);
			return;
		}
		if (Clan.PlayerClan.Kingdom != o.K)
		{
			Cfg.Log("contract: join did not take");
			return;
		}
		GiveGoldAction.ApplyBetweenCharacters(null, Hero.MainHero, o.Purse);
		_coKingdomId = o.K.StringId;
		_coEnds = CampaignTime.DaysFromNow(o.Days);
		_coBonus = o.Bonus;
		_coBattles = 0;
		_coDaysNoWar = 0;
		Cfg.Log(string.Concat("Contract signed: ", o.K.Name, " ", o.Days, "d pay x", o.Pay, " purse ", o.Purse, " bonus ", o.Bonus));
		Cfg.Say(string.Concat(_coName, " now fights for ", o.K.Name, " for ", o.Days, " days."));
		World.Remember(string.Concat(_coName, " signed a ", o.Days, "-day contract with ", o.K.Name, " in ", (Settlement.CurrentSettlement == null) ? "the field" : Settlement.CurrentSettlement.Name.ToString(), "."));
		try
		{
			Ported.SyncAIInfluence();
		}
		catch (Exception ex2)
		{
			Cfg.Log("AII sync: " + ex2.Message);
		}
	}

	internal void CompanyDaily()
	{
		if (!_coFounded || string.IsNullOrEmpty(_coKingdomId))
		{
			return;
		}
		Kingdom i = Employer;
		Clan playerClan = Clan.PlayerClan;
		if (i == null || i.IsEliminated)
		{
			Cfg.Say("Your employer's realm is no more. The contract ends - unpaid.");
			EndContract(paid: false, leave: false);
			return;
		}
		if (playerClan.Kingdom != i)
		{
			if (_coEnds.RemainingDaysFromNow > 0.5f)
			{
				_coBroken++;
				AddRep(-Cfg.S.CompanyRepForBreaking, "broke a contract with " + i.Name);
				try
				{
					if (i.Leader != null)
					{
						ChangeRelationAction.ApplyPlayerRelation(i.Leader, -10);
					}
				}
				catch
				{
				}
			}
			EndContract(paid: false, leave: false);
			return;
		}
		bool flag = Kingdom.All.Any((Kingdom o) => o != i && !o.IsEliminated && FactionManager.IsAtWarAgainstFaction(i, o));
		_coDaysNoWar = ((!flag) ? (_coDaysNoWar + 1) : 0);
		if (_coDaysNoWar >= 3)
		{
			Later.Run(delegate
			{
				Pace.Inquiry(new InquiryData("The war is over", string.Concat(i.Name, " is at peace and has no more need of ", _coName, ". You are released with your due."), isAffirmativeOptionShown: true, isNegativeOptionShown: false, "Collect your pay", null, delegate
				{
					EndContract(paid: true, leave: true);
				}, null, string.Empty), pause: true);
			});
			_coDaysNoWar = -999;
		}
		else if (_coEnds.IsPast)
		{
			Later.Run(delegate
			{
				ContractDue(i);
			});
		}
	}

	internal void ContractDue(Kingdom k)
	{
		if (Employer == k && _coEnds.IsPast)
		{
			int renewBonus = (int)((float)_coBonus * 1.1f);
			Pace.Inquiry(new InquiryData("Contract fulfilled", string.Concat("Your term with ", k.Name, " is done. ", _coName, " fought ", _coBattles, " battle", (_coBattles != 1) ? "s" : string.Empty, " under their banner.\n\nYou are owed ", _coBonus, " gold. ", (k.Leader == null) ? "Their" : string.Concat(k.Leader.Name, "'s"), " steward offers to renew for another 30 days."), isAffirmativeOptionShown: true, isNegativeOptionShown: true, "Renew (30 days)", "Take your pay and go", delegate
			{
				Pay(k);
				_coEnds = CampaignTime.DaysFromNow(30f);
				_coBonus = renewBonus;
				_coBattles = 0;
				Cfg.Say(string.Concat(_coName, " renews its contract with ", k.Name, "."));
			}, delegate
			{
				EndContract(paid: true, leave: true);
			}, string.Empty), pause: true);
			_coEnds = CampaignTime.DaysFromNow(1f);
		}
	}

	internal void Pay(Kingdom k)
	{
		GiveGoldAction.ApplyBetweenCharacters(null, Hero.MainHero, _coBonus);
		_coContracts++;
		AddRep(Cfg.S.CompanyRepPerContract + Math.Min(10, _coBattles), "honored a contract with " + k.Name);
		Ported.AddDeeds(Cfg.S.DeedsPerContract, "honored a sellsword contract with " + k.Name);
		if (Cfg.S.DeedsPerContract <= 0)
		{
			Rewards.I.EarnMerit(1, "contract honored");
		}
		World.Remember(string.Concat(_coName, " honored its contract with ", k.Name, " and was paid ", _coBonus, " gold."));
		try
		{
			if (k.Leader != null)
			{
				ChangeRelationAction.ApplyPlayerRelation(k.Leader, 3);
			}
		}
		catch
		{
		}
	}

	internal void EndContract(bool paid, bool leave)
	{
		Kingdom employer = Employer;
		if (paid && employer != null)
		{
			Pay(employer);
		}
		if (leave && employer != null && Clan.PlayerClan.Kingdom == employer)
		{
			try
			{
				ChangeKingdomAction.ApplyByLeaveKingdomAsMercenary(Clan.PlayerClan);
			}
			catch (Exception ex)
			{
				Cfg.Log("leave: " + ex.Message);
			}
		}
		Cfg.Log("Contract ended with " + ((employer == null) ? "?" : employer.Name.ToString()) + " paid=" + paid);
		_coKingdomId = string.Empty;
		_coBonus = 0;
		_coBattles = 0;
		_coDaysNoWar = 0;
		try
		{
			Ported.SyncAIInfluence();
		}
		catch (Exception ex2)
		{
			Cfg.Log("AII sync: " + ex2.Message);
		}
	}

	internal void CompanyBattle(MapEvent me)
	{
		if (!_coFounded || me == null || !me.IsPlayerMapEvent || !me.HasWinner || me.WinningSide != me.PlayerSide)
		{
			return;
		}
		bool flag = false;
		int num = 0;
		MapEventSide mapEventSide = me.GetMapEventSide((me.PlayerSide != BattleSideEnum.Attacker) ? BattleSideEnum.Attacker : BattleSideEnum.Defender);
		if (mapEventSide != null)
		{
			foreach (MapEventParty party in mapEventSide.Parties)
			{
				if (party?.Party != null)
				{
					num += party.Party.MemberRoster.TotalManCount;
					if (party.Party.LeaderHero != null && party.Party.LeaderHero.IsLord)
					{
						flag = true;
					}
				}
			}
		}
		if (num >= Cfg.S.MinEnemyTroopsForBattleDeed || flag)
		{
			if (UnderContract)
			{
				_coBattles++;
			}
			AddRep((!flag) ? 1 : 3, (!flag) ? "victory in battle" : "victory over a lord's host");
		}
	}

	internal IEnumerable<string> CompanyStory(string who)
	{
		if (_coFounded)
		{
			yield return who + " captains " + _coName + ", " + RepNames[RepTier] + ((_coContracts <= 0) ? string.Empty : (", which has honored " + _coContracts + " contract" + ((_coContracts != 1) ? "s" : string.Empty))) + ((_coBroken <= 0) ? string.Empty : (" (and broken " + _coBroken + ")")) + ".";
			if (UnderContract)
			{
				yield return string.Concat(_coName, " is currently in the pay of ", Employer.Name, ".");
			}
		}
	}

	internal IEnumerable<string> CompanyStanding()
	{
		if (!Cfg.S.SellswordPath)
		{
			yield break;
		}
		if (!_coFounded)
		{
			string why = FoundRefusal();
			yield return "Sellsword road: " + ((why != null) ? ("to raise a free company - " + why) : "you can raise a free company in any town or castle.");
			yield break;
		}
		int next = ((RepTier + 1 >= RepTiers.Length) ? (-1) : RepTiers[RepTier + 1]);
		yield return "Company: " + _coName + " - " + RepNames[RepTier] + " (" + _coRep + ((next <= 0) ? string.Empty : ("/" + next)) + ")   Contracts: " + _coContracts + ((_coBroken <= 0) ? string.Empty : ("  Broken: " + _coBroken));
		if (UnderContract)
		{
			yield return string.Concat("Under contract to ", Employer.Name, ": ", Math.Max(0, (int)Math.Ceiling(_coEnds.RemainingDaysFromNow)), " days left, ", _coBattles, " battles, ", _coBonus, " gold due.");
		}
	}

	internal static Job ParseJob(string e)
	{
		string[] array = e.Split(new char[1] { '|' }, 10);
		if (array.Length < 10)
		{
			return null;
		}
		int.TryParse(array[6], out var result);
		double.TryParse(array[7], NumberStyles.Float, CultureInfo.InvariantCulture, out var result2);
		Job job = new Job();
		job.Id = array[0];
		job.Kind = array[1];
		job.Giver = array[2];
		job.GiverTown = array[3];
		job.TargetTown = array[4];
		job.TargetHero = array[5];
		job.Reward = result;
		job.Deadline = result2;
		job.Data = array[8];
		job.Text = array[9];
		return job;
	}

	internal static string Pack(Job j)
	{
		return string.Join("|", j.Id, j.Kind, j.Giver, j.GiverTown, j.TargetTown, j.TargetHero, j.Reward.ToString(), j.Deadline.ToString(CultureInfo.InvariantCulture), World.Esc(j.Data), World.Esc(j.Text));
	}

	internal IEnumerable<Job> Jobs()
	{
		return from j in _contracts.Select(ParseJob)
			where j != null
			select j;
	}

	internal void SaveJob(Job j)
	{
		_contracts.RemoveAll((string x) => x.StartsWith(j.Id + "|"));
		_contracts.Add(Pack(j));
	}

	internal void DropJob(Job j)
	{
		_contracts.RemoveAll((string x) => x.StartsWith(j.Id + "|"));
	}

	internal void SeekWork()
	{
		Settlement currentSettlement = Settlement.CurrentSettlement;
		if (currentSettlement == null)
		{
			return;
		}
		if (_contracts.Count >= Cfg.S.MaxContracts)
		{
			Cfg.Say("You've taken on all the work your company can manage (" + _contracts.Count + ").");
			return;
		}
		List<Hero> givers = (from h in Life.Near(lordsOnly: false)
			where (h.IsLord || h.IsNotable) && h.Clan != Clan.PlayerClan
			select h).ToList();
		givers.AddRange(currentSettlement.Notables.Where((Hero h) => h.IsAlive && !givers.Contains(h)));
		if (givers.Count == 0)
		{
			Cfg.Say("Nobody here has work for you.");
			return;
		}
		string[] array = ((!KindsFor.ContainsKey(_purpose)) ? KindsFor[string.Empty] : KindsFor[_purpose]);
		List<Job> offers = new List<Job>();
		for (int l = 0; l < 6; l++)
		{
			if (offers.Count >= 4)
			{
				break;
			}
			Hero g = givers[MBRandom.RandomInt(givers.Count)];
			Job k = MakeJob(array[MBRandom.RandomInt(array.Length)], g, currentSettlement);
			if (k != null && !offers.Any((Job o) => o.Kind == k.Kind && o.Giver == k.Giver))
			{
				offers.Add(k);
			}
		}
		if (offers.Count == 0)
		{
			Cfg.Say("Nobody here has work for you today.");
			return;
		}
		List<InquiryElement> inquiryElements = offers.Select((Job j, int i) => new InquiryElement(i, Short(j), null, isEnabled: true, j.Text + "\n\nPay: " + j.Reward + " gold. " + (int)((j.Deadline - Radiant.Now) / 24.0) + " days.")).ToList();
		Pace.Multi(new MultiSelectionInquiryData("Work in " + currentSettlement.Name, "Your company is " + PurposeName.ToLowerInvariant() + ". Fame " + _fame + ". Take one?", inquiryElements, isExitShown: true, 1, 1, "Take it", "Not now", delegate(List<InquiryElement> sel)
		{
			if (sel != null && sel.Count != 0)
			{
				Job m = offers[(int)sel[0].Identifier];
				Later.Run(delegate
				{
					TakeJob(m);
				});
			}
		}, null, string.Empty), pause: true);
	}

	internal string Short(Job j)
	{
		Hero hero = Radiant.RH(j.Giver);
		Settlement settlement = Settlement.Find(j.TargetTown ?? string.Empty);
		return j.Kind switch
		{
			"hunt" => "Hunt " + j.Data + ((settlement == null) ? string.Empty : (" near " + settlement.Name)), 
			"deliver" => "Letters to " + ((Radiant.RH(j.TargetHero) == null) ? "?" : Radiant.RH(j.TargetHero).Name.ToString()) + ((settlement == null) ? string.Empty : (" at " + settlement.Name)), 
			"escort" => "Escort " + j.Data + ((settlement == null) ? string.Empty : (" to " + settlement.Name)), 
			"smuggle" => "Carry " + j.Data + ((settlement == null) ? string.Empty : (" to " + settlement.Name)) + ", quietly", 
			"debt" => "Collect " + ((hero == null) ? "a" : string.Concat(hero.Name, "'s")) + " debt" + ((settlement == null) ? string.Empty : (" in " + settlement.Name)), 
			"dispute" => "Settle a dispute" + ((settlement == null) ? string.Empty : (" at " + settlement.Name)), 
			"guard" => "Stand guard at " + ((Settlement.Find(j.GiverTown) == null) ? "?" : Settlement.Find(j.GiverTown).Name.ToString()), 
			"recruits" => "Deliver " + j.Data + " trained men to " + ((hero == null) ? "?" : hero.Name.ToString()), 
			_ => j.Kind, 
		};
	}

	internal Job MakeJob(string kind, Hero g, Settlement s)
	{
		Job job = new Job();
		job.Id = "c" + MBRandom.RandomInt(10000000);
		job.Kind = kind;
		job.Giver = g.StringId;
		job.GiverTown = s.StringId;
		job.TargetTown = string.Empty;
		job.TargetHero = string.Empty;
		job.Data = string.Empty;
		Job job2 = job;
		int num = Math.Min(100, _fame) * 5;
		List<Settlement> source = (from x in Settlement.All
			where (x.IsTown || x.IsCastle) && x != s
			orderby x.GetPosition2D.DistanceSquared(s.GetPosition2D)
			select x).Take(10).ToList();
		List<Settlement> list = (from x in Settlement.All
			where x.IsVillage
			orderby x.GetPosition2D.DistanceSquared(s.GetPosition2D)
			select x).Take(8).ToList();
		string text = g.Name.ToString();
		switch (kind)
		{
		case "hunt":
		{
			Settlement settlement2 = ((list.Count <= 0) ? null : list[MBRandom.RandomInt(list.Count)]);
			if (settlement2 == null)
			{
				return null;
			}
			string[] array2 = new string[6] { "the Red Hand", "the Crows", "Black Walder's men", "the Weeping Men", "the Mummer's lot", "the Hungry Boys" };
			job2.Data = array2[MBRandom.RandomInt(array2.Length)];
			job2.TargetTown = settlement2.StringId;
			job2.Reward = 600 + MBRandom.RandomInt(700) + num;
			job2.Deadline = Radiant.Now + 288.0;
			job2.Text = string.Concat(text, " wants ", job2.Data, ", an outlaw band troubling ", settlement2.Name, ", hunted down.");
			break;
		}
		case "deliver":
		{
			Settlement settlement5 = (from _ in source.Skip(2)
				orderby MBRandom.RandomFloat
				select _).FirstOrDefault();
			if (settlement5 == null)
			{
				return null;
			}
			Hero hero2 = (from h in settlement5.Notables.Concat(settlement5.HeroesWithoutParty.Where((Hero h) => h.IsLord))
				where h.IsAlive
				select h into _
				orderby MBRandom.RandomFloat
				select _).FirstOrDefault();
			if (hero2 == null)
			{
				return null;
			}
			job2.TargetTown = settlement5.StringId;
			job2.TargetHero = hero2.StringId;
			job2.Reward = 250 + MBRandom.RandomInt(400) + num / 2;
			job2.Deadline = Radiant.Now + 240.0;
			job2.Text = string.Concat(text, " has sealed letters for ", hero2.Name, " at ", settlement5.Name, ", and wants them carried by someone who won't read them.");
			break;
		}
		case "escort":
		{
			Settlement settlement4 = (from _ in source.Skip(1)
				orderby MBRandom.RandomFloat
				select _).FirstOrDefault();
			if (settlement4 == null)
			{
				return null;
			}
			string[] array3 = new string[6] { "septa", "septon", "novice", "widow", "singer", "herbwoman" };
			job2.Data = array3[MBRandom.RandomInt(array3.Length)];
			job2.TargetTown = settlement4.StringId;
			job2.Reward = 300 + MBRandom.RandomInt(500) + num / 2;
			job2.Deadline = Radiant.Now + 288.0;
			job2.Text = string.Concat(text, " asks your company to see a ", job2.Data, " safely to ", settlement4.Name, ". The roads are bad.");
			job2.Data = "a " + job2.Data + "|" + job2.Data;
			break;
		}
		case "smuggle":
		{
			Settlement settlement3 = (from _ in source.Skip(1)
				orderby MBRandom.RandomFloat
				select _).FirstOrDefault();
			if (settlement3 == null)
			{
				return null;
			}
			string[] source2 = new string[6] { "velvet", "wine", "jewelry", "spice", "silk", "dyes" };
			ItemObject itemObject = source2.Select((string id) => MBObjectManager.Instance.GetObject<ItemObject>(id)).FirstOrDefault((ItemObject x) => x != null && MBRandom.RandomFloat < 0.6f) ?? source2.Select((string id) => MBObjectManager.Instance.GetObject<ItemObject>(id)).FirstOrDefault((ItemObject x) => x != null);
			if (itemObject == null)
			{
				return null;
			}
			int num4 = 3 + MBRandom.RandomInt(6);
			job2.Data = string.Concat(num4, " ", itemObject.Name, "|", itemObject.StringId, "|", num4);
			job2.TargetTown = settlement3.StringId;
			job2.Reward = 500 + MBRandom.RandomInt(900) + num;
			job2.Deadline = Radiant.Now + 240.0;
			job2.Text = string.Concat(text, " needs ", num4, " loads of ", itemObject.Name, " in ", settlement3.Name, " without the tax-men knowing. Don't ask whose.");
			break;
		}
		case "debt":
		{
			Settlement settlement6 = source.OrderBy((Settlement _) => MBRandom.RandomFloat).FirstOrDefault();
			if (settlement6 == null)
			{
				return null;
			}
			Hero hero3 = (from h in settlement6.Notables
				where h.IsAlive
				select h into _
				orderby MBRandom.RandomFloat
				select _).FirstOrDefault();
			if (hero3 == null)
			{
				return null;
			}
			job2.TargetTown = settlement6.StringId;
			job2.TargetHero = hero3.StringId;
			job2.Data = (800 + MBRandom.RandomInt(1500)).ToString();
			job2.Reward = int.Parse(job2.Data) / 4 + num / 2;
			job2.Deadline = Radiant.Now + 336.0;
			job2.Text = string.Concat(hero3.Name, " in ", settlement6.Name, " owes ", text, " ", job2.Data, " gold and won't pay. A quarter of it is yours if you collect.");
			break;
		}
		case "dispute":
		{
			Settlement settlement = list.OrderBy((Settlement _) => MBRandom.RandomFloat).FirstOrDefault();
			if (settlement == null)
			{
				return null;
			}
			Hero hero = settlement.Notables.FirstOrDefault((Hero h) => h.IsHeadman) ?? settlement.Notables.FirstOrDefault();
			if (hero == null)
			{
				return null;
			}
			string[] array = new string[4] { "a boundary stone moved in the night", "a stolen ox and a broken betrothal", "who owns the mill pond", "a widow's land her husband's brothers want" };
			job2.Data = array[MBRandom.RandomInt(array.Length)];
			job2.TargetTown = settlement.StringId;
			job2.TargetHero = hero.StringId;
			job2.Reward = 300 + MBRandom.RandomInt(400) + num / 2;
			job2.Deadline = Radiant.Now + 288.0;
			job2.Text = string.Concat(text, " wants a quarrel at ", settlement.Name, " settled before it turns to blood: ", job2.Data, ".");
			break;
		}
		case "guard":
		{
			int num3 = 24 * (2 + MBRandom.RandomInt(3));
			job2.Data = num3 + "|0";
			job2.Reward = 150 * num3 / 24 + MBRandom.RandomInt(200) + num / 3;
			job2.Deadline = Radiant.Now + 192.0;
			job2.Text = string.Concat(text, " wants your company in ", s.Name, " for ", num3 / 24, " days - there's trouble expected.");
			break;
		}
		case "recruits":
		{
			int num2 = 5 + MBRandom.RandomInt(10);
			job2.Data = num2.ToString();
			job2.Reward = num2 * (120 + MBRandom.RandomInt(80)) + num / 2;
			job2.Deadline = Radiant.Now + 360.0;
			job2.Text = text + " needs " + num2 + " trained men (tier 3 or better) for his own service.";
			break;
		}
		default:
			return null;
		}
		return job2;
	}

	internal void TakeJob(Job j)
	{
		Hero hero = Radiant.RH(j.Giver);
		if (j.Kind == "hunt")
		{
			Settlement v = Settlement.Find(j.TargetTown);
			MobileParty mobileParty = SpawnBand(v, j.Data);
			if (mobileParty == null)
			{
				Cfg.Say("The band can't be found.");
				return;
			}
			j.Data = j.Data + "|" + mobileParty.StringId;
		}
		else if (j.Kind == "escort")
		{
			string key = j.Data.Split('|')[1];
			Arche a = People.Arches.FirstOrDefault((Arche x) => x.Key == key) ?? People.Arches.First((Arche x) => x.Key == "septa");
			Hero hero2 = People.I.MakePerson(a, Settlement.CurrentSettlement, string.Concat("they escorted her to ", Settlement.Find(j.TargetTown).Name, " for ", (hero == null) ? "a patron" : hero.Name.ToString()));
			if (hero2 == null)
			{
				Cfg.Say("No one to escort after all.");
				return;
			}
			try
			{
				if (hero2.CurrentSettlement != null)
				{
					LeaveSettlementAction.ApplyForCharacterOnly(hero2);
				}
				AddHeroToPartyAction.Apply(hero2, MobileParty.MainParty);
			}
			catch (Exception ex)
			{
				Cfg.Log("escort join: " + ex.Message);
			}
			j.TargetHero = hero2.StringId;
			j.Data = hero2.Name.ToString();
			Life.I.Bond(hero2, 1);
		}
		else if (j.Kind == "smuggle")
		{
			string[] array = j.Data.Split('|');
			ItemObject @object = MBObjectManager.Instance.GetObject<ItemObject>(array[1]);
			int.TryParse(array[2], out var result);
			if (@object != null)
			{
				MobileParty.MainParty.ItemRoster.AddToCounts(@object, result);
			}
		}
		SaveJob(j);
		Cfg.Log("Contract taken: " + Short(j) + " (" + j.Reward + "g)");
		Cfg.Say("Contract: " + Short(j) + ".");
		if (hero != null)
		{
			World.Remember(string.Concat(Hero.MainHero.Name, "'s company took on work from ", hero.Name, ": ", Short(j).ToLowerInvariant(), "."), new Hero[1] { hero });
		}
	}

	internal static Clan OutlawClan(Settlement v)
	{
		if (v == null)
		{
			return null;
		}
		List<Clan> source = Clan.BanditFactions.Where((Clan c) => c != null && !c.IsEliminated).ToList();
		string key = ((v.Culture == null) ? string.Empty : v.Culture.StringId);
		if (OutlawsOf.TryGetValue(key, out var value))
		{
			string[] array = value;
			foreach (string id in array)
			{
				Clan clan = source.FirstOrDefault((Clan x) => x.StringId == id);
				if (clan != null)
				{
					return clan;
				}
			}
		}
		return source.FirstOrDefault((Clan c) => c.Culture == v.Culture && c.StringId != "sea_raiders") ?? source.FirstOrDefault((Clan c) => c.StringId.Contains("looter")) ?? source.FirstOrDefault();
	}

	internal MobileParty SpawnBand(Settlement v, string name)
	{
		try
		{
			if (v == null)
			{
				return null;
			}
			Clan clan = OutlawClan(v);
			if (clan == null)
			{
				return null;
			}
			Cfg.Log(string.Concat("job band: ", clan.Name, " (", clan.StringId, ") for ", v.Name, " (", (v.Culture == null) ? "?" : v.Culture.StringId, ")"));
			Hideout hideout = (from h in Hideout.All
				where h != null && h.Settlement != null
				orderby h.Settlement.GetPosition2D.DistanceSquared(v.GetPosition2D)
				select h).FirstOrDefault();
			Vec2 pos = v.GetPosition2D + new Vec2(MBRandom.RandomFloat * 8f - 4f, MBRandom.RandomFloat * 8f - 4f);
			string stringId = "wk_job_" + MBRandom.RandomInt(10000000);
			MobileParty mobileParty = ((hideout == null) ? BanditPartyComponent.CreateLooterParty(stringId, clan, v, isBossParty: false, clan.DefaultPartyTemplate, new CampaignVec2(pos, isOnLand: true)) : BanditPartyComponent.CreateBanditParty(stringId, clan, hideout, isBossParty: false, clan.DefaultPartyTemplate, new CampaignVec2(pos, isOnLand: true)));
			if (mobileParty == null)
			{
				return null;
			}
			int num = Math.Max(12, (int)((float)MobileParty.MainParty.MemberRoster.TotalManCount * Cfg.S.OutlawBandSize));
			CharacterObject basicTroop = clan.BasicTroop;
			int num2 = 0;
			while (mobileParty.MemberRoster.TotalManCount < num && basicTroop != null && num2++ < 400)
			{
				mobileParty.MemberRoster.AddToCounts(basicTroop, 1);
			}
			mobileParty.Party.SetCustomName(new TextObject("{=!}" + char.ToUpper(name[0]) + name.Substring(1)));
			mobileParty.SetMovePatrolAroundPoint(new CampaignVec2(v.GetPosition2D, isOnLand: true), MobileParty.NavigationType.Default);
			try
			{
				mobileParty.Ai.SetDoNotMakeNewDecisions(doNotMakeNewDecisions: true);
			}
			catch
			{
			}
			return mobileParty;
		}
		catch (Exception ex)
		{
			Cfg.Log("job band: " + ex.Message);
			return null;
		}
	}

	internal void ContractsHourly()
	{
		if (_contracts.Count == 0)
		{
			return;
		}
		Settlement currentSettlement = MobileParty.MainParty.CurrentSettlement;
		foreach (Job item in Jobs().ToList())
		{
			if (Radiant.Now > item.Deadline)
			{
				FailJob(item, "ran out of time");
			}
			else if (item.Kind == "hunt")
			{
				string pid = ((!item.Data.Contains("|")) ? string.Empty : item.Data.Split('|')[1]);
				if (pid.Length > 0 && !MobileParty.All.Any((MobileParty p) => p.StringId == pid))
				{
					DoneJob(item, "hunted down " + item.Data.Split('|')[0]);
				}
			}
			else if (item.Kind == "deliver" && currentSettlement != null && currentSettlement.StringId == item.TargetTown)
			{
				Hero hero = Radiant.RH(item.TargetHero);
				if (hero != null)
				{
					World.Remember(string.Concat(Hero.MainHero.Name, " brought ", hero.Name, " sealed letters from ", (Radiant.RH(item.Giver) == null) ? "someone" : Radiant.RH(item.Giver).Name.ToString(), "."), new Hero[1] { hero });
				}
				DoneJob(item, "carried letters to " + ((hero == null) ? currentSettlement.Name.ToString() : hero.Name.ToString()));
			}
			else if (item.Kind == "escort" && currentSettlement != null && currentSettlement.StringId == item.TargetTown)
			{
				Hero hero2 = Radiant.RH(item.TargetHero);
				if (hero2 != null && hero2.PartyBelongedTo == MobileParty.MainParty && !hero2.IsPlayerCompanion)
				{
					try
					{
						MobileParty.MainParty.MemberRoster.RemoveTroop(hero2.CharacterObject);
						EnterSettlementAction.ApplyForCharacterOnly(hero2, currentSettlement);
					}
					catch (Exception ex)
					{
						Cfg.Log("escort leave: " + ex.Message);
					}
				}
				if (hero2 != null)
				{
					Life.I.Bond(hero2, 2);
					Life.Rel(hero2, 6);
				}
				DoneJob(item, "saw " + item.Data + " safely to " + currentSettlement.Name);
			}
			else if (item.Kind == "smuggle" && currentSettlement != null && currentSettlement.StringId == item.TargetTown)
			{
				string[] array = item.Data.Split('|');
				ItemObject @object = MBObjectManager.Instance.GetObject<ItemObject>(array[1]);
				int.TryParse(array[2], out var result);
				if (@object != null && MobileParty.MainParty.ItemRoster.GetItemNumber(@object) >= result)
				{
					MobileParty.MainParty.ItemRoster.AddToCounts(@object, -result);
					Life.I.TraitPts("Honor", -10);
					DoneJob(item, null);
				}
			}
			else if (item.Kind == "guard" && currentSettlement != null && currentSettlement.StringId == item.GiverTown)
			{
				string[] array2 = item.Data.Split('|');
				int.TryParse(array2[0], out var result2);
				int.TryParse(array2[1], out var result3);
				result3++;
				item.Data = result2 + "|" + result3;
				SaveJob(item);
				if (result3 >= result2)
				{
					DoneJob(item, "stood guard over " + currentSettlement.Name);
				}
			}
		}
	}

	internal void DoneJob(Job j, string tale)
	{
		DropJob(j);
		Hero g = Radiant.RH(j.Giver);
		Hero mainHero = Hero.MainHero;
		int pay = j.Reward;
		try
		{
			if (g != null && g.Gold >= pay)
			{
				GiveGoldAction.ApplyBetweenCharacters(g, mainHero, pay);
			}
			else
			{
				GiveGoldAction.ApplyBetweenCharacters(null, mainHero, pay);
			}
		}
		catch
		{
			mainHero.ChangeHeroGold(pay);
		}
		if (g != null)
		{
			Life.Rel(g, Cfg.S.RadiantRelation);
		}
		_fame += 1 + pay / 800;
		if (j.Kind != "smuggle")
		{
			Ported.AddDeeds(1, Short(j).ToLowerInvariant());
		}
		if (tale != null)
		{
			World.I.Tell(tale, 1);
		}
		if (g != null)
		{
			World.Remember(string.Concat(mainHero.Name, "'s company did the work ", g.Name, " hired them for: ", Short(j).ToLowerInvariant(), "."), new Hero[1] { g });
		}
		Cfg.Log("Contract done: " + Short(j) + " +" + pay);
		Later.Run(delegate
		{
			Pace.Inquiry(new InquiryData("Contract done", Short(j) + ".\n\n" + ((g == null) ? "You're paid" : string.Concat(g.Name, " pays")) + " " + pay + " gold. Your company's fame grows.", isAffirmativeOptionShown: true, isNegativeOptionShown: false, "Good", null, null, null, string.Empty), pause: true);
		});
	}

	internal void FailJob(Job j, string why)
	{
		DropJob(j);
		Hero hero = Radiant.RH(j.Giver);
		if (hero != null)
		{
			Life.Rel(hero, -4);
			World.Remember(string.Concat(Hero.MainHero.Name, "'s company failed the work ", hero.Name, " hired them for (", why, ")."), new Hero[1] { hero });
		}
		if (j.Kind == "escort")
		{
			Hero hero2 = Radiant.RH(j.TargetHero);
			if (hero2 != null && hero2.PartyBelongedTo == MobileParty.MainParty && !hero2.IsPlayerCompanion)
			{
				try
				{
					MobileParty.MainParty.MemberRoster.RemoveTroop(hero2.CharacterObject);
				}
				catch
				{
				}
			}
		}
		_fame = Math.Max(0, _fame - 2);
		Cfg.Log("Contract failed: " + Short(j) + " (" + why + ")");
		Cfg.Say("Contract failed: " + Short(j) + " - " + why + ".");
	}

	internal void ContractsBattle(MapEvent me)
	{
		if (me == null || !me.IsPlayerMapEvent || me.WinningSide != me.PlayerSide || _contracts.Count == 0)
		{
			return;
		}
		List<string> list = (from p in me.GetMapEventSide(me.DefeatedSide).Parties
			select (p == null || p.Party == null || p.Party.MobileParty == null) ? null : p.Party.MobileParty.StringId into x
			where x != null
			select x).ToList();
		foreach (Job item2 in (from x in Jobs()
			where x.Kind == "hunt"
			select x).ToList())
		{
			string item = ((!item2.Data.Contains("|")) ? string.Empty : item2.Data.Split('|')[1]);
			if (list.Contains(item))
			{
				DoneJob(item2, "hunted down " + item2.Data.Split('|')[0]);
			}
		}
	}

	internal bool IsJobTarget(string heroId)
	{
		return Jobs().Any((Job j) => (j.Kind == "debt" || j.Kind == "dispute") && j.TargetHero == heroId);
	}

	internal void ResolveJob(string heroId, bool good, string summary)
	{
		Job job = Jobs().FirstOrDefault((Job x) => (x.Kind == "debt" || x.Kind == "dispute") && x.TargetHero == heroId);
		if (job != null)
		{
			if (good)
			{
				DoneJob(job, (!(job.Kind == "debt")) ? ("settled a quarrel at " + ((Settlement.Find(job.TargetTown) == null) ? "a village" : Settlement.Find(job.TargetTown).Name.ToString()) + ((!string.IsNullOrWhiteSpace(summary)) ? (": " + summary) : string.Empty)) : ("collected a debt in " + ((Settlement.Find(job.TargetTown) == null) ? "town" : Settlement.Find(job.TargetTown).Name.ToString())));
			}
			else
			{
				FailJob(job, (!(job.Kind == "debt")) ? "the quarrel wasn't settled" : "the debt wasn't paid");
			}
		}
	}

	internal string JobNotes(string id)
	{
		Hero mainHero = Hero.MainHero;
		List<string> list = new List<string>();
		foreach (Job item in Jobs())
		{
			if (item.Giver == id)
			{
				list.Add(string.Concat("You hired ", mainHero.Name, "'s company: ", item.Text, " (", item.Reward, " gold when it's done.)"));
			}
			if (item.TargetHero == id && item.Kind == "debt")
			{
				list.Add(string.Concat(mainHero.Name, " has come to collect the ", item.Data, " gold you owe ", (Radiant.RH(item.Giver) == null) ? "someone" : Radiant.RH(item.Giver).Name.ToString(), ". Pay, bargain or refuse as you would; when it's settled, use radiant_resolve (helped = paid)."));
			}
			if (item.TargetHero == id && item.Kind == "dispute")
			{
				list.Add(string.Concat(mainHero.Name, " has come to settle a quarrel among your people: ", item.Data, ". Invent the people in it. When it's settled one way or another, use radiant_resolve."));
			}
			if (item.TargetHero == id && item.Kind == "escort")
			{
				list.Add(string.Concat(mainHero.Name, "'s company is escorting you to ", (Settlement.Find(item.TargetTown) == null) ? "the next town" : Settlement.Find(item.TargetTown).Name.ToString(), "."));
			}
		}
		return (list.Count <= 0) ? null : string.Join(" ", list);
	}

	internal void AddContractMenus(CampaignGameStarter starter)
	{
		string[] array = new string[3] { "town", "castle", "village" };
		foreach (string text in array)
		{
			try
			{
				starter.AddGameMenuOption(text, "wk_job_here_" + text, "{=!}{WK_JOB_HERE}", delegate(MenuCallbackArgs a)
				{
					Job job = JobHere();
					if (job == null)
					{
						return false;
					}
					MBTextManager.SetTextVariable("WK_JOB_HERE", (job.Kind == "debt") ? ("Collect the debt from " + Radiant.RH(job.TargetHero).Name) : ((!(job.Kind == "dispute")) ? ("Hand over " + job.Data + " trained men to " + Radiant.RH(job.Giver).Name) : "Settle the quarrel"));
					a.optionLeaveType = GameMenuOption.LeaveType.Conversation;
					return true;
				}, delegate
				{
					Later.Run(delegate
					{
						ActJob(JobHere());
					});
				});
			}
			catch (Exception ex)
			{
				Cfg.Log("job menu (" + text + "): " + ex.Message);
			}
		}
	}

	internal Job JobHere()
	{
		Settlement s = Settlement.CurrentSettlement;
		if (s == null)
		{
			return null;
		}
		return Jobs().FirstOrDefault((Job j) => ((j.Kind == "debt" || j.Kind == "dispute") && j.TargetTown == s.StringId && Radiant.RH(j.TargetHero) != null) || (j.Kind == "recruits" && j.GiverTown == s.StringId && Radiant.RH(j.Giver) != null));
	}

	internal void ActJob(Job j)
	{
		if (j == null)
		{
			return;
		}
		Hero me = Hero.MainHero;
		if (j.Kind == "recruits")
		{
			int.TryParse(j.Data, out var result);
			TroopRoster memberRoster = MobileParty.MainParty.MemberRoster;
			int num = (from x in memberRoster.GetTroopRoster()
				where x.Character != null && !x.Character.IsHero && x.Character.Tier >= 3
				select x).Sum((TroopRosterElement x) => x.Number - x.WoundedNumber);
			if (num < result)
			{
				Cfg.Say("You have " + num + " men of tier 3 or better fit to hand over; " + result + " are wanted.");
				return;
			}
			int num2 = result;
			foreach (TroopRosterElement item in (from x in memberRoster.GetTroopRoster()
				where x.Character != null && !x.Character.IsHero && x.Character.Tier >= 3
				orderby x.Character.Tier
				select x).ToList())
			{
				if (num2 <= 0)
				{
					break;
				}
				int num3 = Math.Min(num2, item.Number - item.WoundedNumber);
				if (num3 > 0)
				{
					memberRoster.AddToCounts(item.Character, -num3);
					num2 -= num3;
				}
			}
			DoneJob(j, null);
			return;
		}
		Hero t = Radiant.RH(j.TargetHero);
		if (j.Kind == "debt")
		{
			int.TryParse(j.Data, out var owed);
			Life.I.Choose("A debt", string.Concat(t.Name, " owes ", (Radiant.RH(j.Giver) == null) ? "your patron" : Radiant.RH(j.Giver).Name.ToString(), " ", owed, " gold, and doesn't mean to pay."), new List<Life.LifePick>
			{
				new Life.LifePick("Talk him round", "Charm check", delegate
				{
					bool flag = me.GetSkillValue(DefaultSkills.Charm) + MBRandom.RandomInt(100) > 100;
					me.AddSkillXp(DefaultSkills.Charm, 150f);
					if (flag)
					{
						DoneJob(j, "talked a debt out of " + t.Name);
					}
					else
					{
						Cfg.Say(string.Concat(t.Name, " won't budge."));
					}
				}),
				new Life.LifePick("Lean on him", "Mercy -, relation with him falls", delegate
				{
					Life.I.TraitPts("Mercy", -15);
					Life.Rel(t, -10);
					DoneJob(j, string.Concat("collected a debt from ", t.Name, " the hard way"));
				}),
				new Life.LifePick("Take half and call it done", "Generosity +", delegate
				{
					Life.I.TraitPts("Generosity", 10);
					j.Reward /= 2;
					DoneJob(j, null);
				}),
				new Life.LifePick("Forgive it - pay it yourself", "Mercy ++, it costs you " + owed / 4, delegate
				{
					Life.I.TraitPts("Mercy", 20);
					Life.I.TraitPts("Generosity", 10);
					me.ChangeHeroGold(-Math.Min(me.Gold, owed / 4));
					Life.Rel(t, 10);
					DoneJob(j, "paid a poor man's debt out of their own purse");
				})
			});
			return;
		}
		Life.I.Choose("The quarrel at " + Settlement.CurrentSettlement.Name, "The headman lays it out: " + j.Data + ". Both sides are shouting.", new List<Life.LifePick>
		{
			new Life.LifePick("Judge it fairly", "Honor +, Steward xp", delegate
			{
				Life.I.TraitPts("Honor", 15);
				me.AddSkillXp(DefaultSkills.Steward, 200f);
				DoneJob(j, "judged a village quarrel fairly at " + Settlement.CurrentSettlement.Name);
			}),
			new Life.LifePick("Side with the weaker party", "Mercy +", delegate
			{
				Life.I.TraitPts("Mercy", 15);
				DoneJob(j, "took the weaker side in a quarrel at " + Settlement.CurrentSettlement.Name);
			}),
			new Life.LifePick("Side with whoever pays", "Honor -, more gold", delegate
			{
				Life.I.TraitPts("Honor", -15);
				j.Reward += 200;
				DoneJob(j, null);
			}),
			new Life.LifePick("Bang heads together", "Valor +, Calculating -", delegate
			{
				Life.I.TraitPts("Valor", 10);
				Life.I.TraitPts("Calculating", -10);
				if (MBRandom.RandomFloat < 0.6f)
				{
					DoneJob(j, "knocked a village quarrel flat at " + Settlement.CurrentSettlement.Name);
				}
				else
				{
					FailJob(j, "it turned to blows");
				}
			})
		});
	}

	internal void ShowContracts()
	{
		string text = string.Join("\n\n", from j in Jobs()
			select "- " + Short(j) + " (" + j.Reward + " gold, " + Math.Max(0, (int)((j.Deadline - Radiant.Now) / 24.0)) + " days left)\n  " + j.Text);
		Pace.Inquiry(new InquiryData("Your contracts", (text.Length <= 0) ? "None." : text, isAffirmativeOptionShown: true, isNegativeOptionShown: false, "Close", null, null, null, string.Empty), pause: true);
	}
}
