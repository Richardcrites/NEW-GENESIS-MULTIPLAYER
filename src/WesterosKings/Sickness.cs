using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ObjectSystem;

namespace WesterosKings;

public class Sickness : Ported
{
	internal int _gs;

	internal double _gsNext;

	internal bool _gsImmune;

	internal string _gsCare = string.Empty;

	internal string _gsHow = string.Empty;

	internal List<string> _gsKnow = new List<string>();

	internal List<string> _gsComp = new List<string>();

	internal int _gsScarred;

	internal int _flux;

	internal double _fluxCool;

	internal double _lastSettled;

	internal static readonly string[] RhoyneNames = new string[9] { "Selhorys", "Volon Therys", "Chroyane", "Ar Noy", "Ghoyan Drohe", "Sar Mell", "Valysar", "Volantis", "Sorrows" };

	internal static readonly string[] Where = new string[6]
	{
		string.Empty,
		"a finger",
		"your hand",
		"your arm",
		"your face",
		"your mind"
	};

	internal List<string> _maesters = new List<string>();

	internal static readonly string[][] LoreMaesters = new string[10][]
	{
		new string[4] { "Winterfell", "Luwin", "62", "Maester" },
		new string[4] { "Dragonstone", "Cressen", "80", "Maester" },
		new string[4] { "Castle Black", "Aemon", "100", "Maester" },
		new string[4] { "King's Landing", "Pycelle", "80", "Grand Maester" },
		new string[4] { "Riverrun", "Vyman", "55", "Maester" },
		new string[4] { "Eyrie", "Colemon", "50", "Maester" },
		new string[4] { "Sunspear", "Caleotte", "60", "Maester" },
		new string[4] { "Pyke", "Wendamyr", "55", "Maester" },
		new string[4] { "Highgarden", "Lomys", "60", "Maester" },
		new string[4] { "Twins", "Brenett", "55", "Maester" }
	};

	internal static readonly string[] MaesterNames = new string[36]
	{
		"Allard", "Benedict", "Bryce", "Castos", "Corwen", "Denys", "Dunstan", "Ebrin", "Edwin", "Galen",
		"Gareth", "Harmen", "Hollis", "Ivo", "Jarmen", "Kellan", "Lucan", "Merrel", "Norbert", "Odo",
		"Quenton", "Raymun", "Symond", "Tobias", "Ulmer", "Willem", "Wymond", "Yoren", "Arlan", "Clement",
		"Damon", "Elric", "Florian", "Gormund", "Hubard", "Jothos"
	};

	private static bool? _ravens;

	internal string _plague = string.Empty;

	internal List<string> _plagueSeen = new List<string>();

	internal string _plagueStance = string.Empty;

	internal static readonly string[] PlagueNames = new string[4] { "the Great Spring Sickness", "the Shivers", "the Winter Fever", "the grey plague" };

	public override string Name => "sickness";

	public static Sickness I => WkBehavior.Get<Sickness>();

	private static bool RavensMod
	{
		get
		{
			bool? ravens = _ravens;
			if (!ravens.HasValue)
			{
				_ravens = AppDomain.CurrentDomain.GetAssemblies().Any((Assembly x) => x.GetName().Name == "Ravens");
			}
			return _ravens.Value;
		}
	}

	internal bool ImmuneToPlague => PlagueName == "the grey plague" && _gsImmune;

	internal string PlagueName
	{
		get
		{
			string[] array = _plague.Split('|');
			return (array.Length <= 0) ? "the sickness" : array[0];
		}
	}

	public override void Daily()
	{
		GreyscaleDaily();
		FluxDaily();
		PlagueDaily();
	}

	public override void Hourly()
	{
		PlagueArrive();
		FluxHourly();
	}

	public override void Session(CampaignGameStarter st)
	{
		AddMaesterMenus(st);
	}

	public override string Notes(Hero h)
	{
		return Ported.Join(PlagueNotes(h.StringId), GreyscaleNotes(h.StringId));
	}

	public override object SaveState()
	{
		SicknessState sicknessState = new SicknessState();
		sicknessState._plague = _plague;
		sicknessState._plagueSeen = _plagueSeen;
		sicknessState._plagueStance = _plagueStance;
		sicknessState._maesters = _maesters;
		sicknessState._gs = _gs;
		sicknessState._gsNext = _gsNext;
		sicknessState._gsImmune = _gsImmune;
		sicknessState._gsCare = _gsCare;
		sicknessState._gsHow = _gsHow;
		sicknessState._gsKnow = _gsKnow;
		sicknessState._gsComp = _gsComp;
		sicknessState._gsScarred = _gsScarred;
		sicknessState._flux = _flux;
		sicknessState._fluxCool = _fluxCool;
		sicknessState._lastSettled = _lastSettled;
		return sicknessState;
	}

	public override void LoadState(string json)
	{
		if (!string.IsNullOrEmpty(json))
		{
			SicknessState sicknessState = WkSystem.FromJson<SicknessState>(json);
			_plague = sicknessState._plague ?? string.Empty;
			_plagueSeen = sicknessState._plagueSeen ?? new List<string>();
			_plagueStance = sicknessState._plagueStance ?? string.Empty;
			_maesters = sicknessState._maesters ?? new List<string>();
			_gs = sicknessState._gs;
			_gsNext = sicknessState._gsNext;
			_gsImmune = sicknessState._gsImmune;
			_gsCare = sicknessState._gsCare ?? string.Empty;
			_gsHow = sicknessState._gsHow ?? string.Empty;
			_gsKnow = sicknessState._gsKnow ?? new List<string>();
			_gsComp = sicknessState._gsComp ?? new List<string>();
			_gsScarred = sicknessState._gsScarred;
			_flux = sicknessState._flux;
			_fluxCool = sicknessState._fluxCool;
			_lastSettled = sicknessState._lastSettled;
		}
	}

	internal static bool GreyCountry(Settlement s)
	{
		if (s == null)
		{
			return false;
		}
		string i = s.Name.ToString();
		Region region = Regions.Of(s.Culture);
		return region == Region.North || region == Region.Ironborn || i.IndexOf("Dragonstone", StringComparison.OrdinalIgnoreCase) >= 0 || RhoyneNames.Any((string x) => i.IndexOf(x, StringComparison.OrdinalIgnoreCase) >= 0);
	}

	internal static bool Port(Settlement s)
	{
		try
		{
			return s != null && s.IsTown && s.HasPort;
		}
		catch
		{
			return false;
		}
	}

	internal static bool HasGloves()
	{
		try
		{
			return Hero.MainHero.BattleEquipment[EquipmentIndex.Gloves].Item != null;
		}
		catch
		{
			return false;
		}
	}

	internal static string RiskNote(float chance)
	{
		return "You'd be touching someone with greyscale" + ((!HasGloves()) ? " - with bare hands" : " - your gloves help") + " (" + (int)Math.Round(chance * (float)((!HasGloves()) ? 100 : 35)) + "% chance to catch it)";
	}

	internal void GreyscaleRisk(float chance, string how)
	{
		if (Cfg.S.Greyscale && !_gsImmune && _gs == 0 && MBRandom.RandomFloat < chance * ((!HasGloves()) ? 1f : 0.35f))
		{
			_gs = -1;
			_gsHow = how;
			_gsNext = Radiant.Now + (double)(24 * MBRandom.RandomInt(6, 16));
			Cfg.Log("Greyscale caught: " + how);
		}
	}

	internal void CompanionRisk(Hero c, float chance)
	{
		if (c != null && !_gsComp.Any((string x) => x.StartsWith(c.StringId + "|")) && MBRandom.RandomFloat < chance)
		{
			_gsComp.Add(c.StringId + "|" + (Radiant.Now + (double)(24 * MBRandom.RandomInt(8, 20))).ToString(CultureInfo.InvariantCulture));
		}
	}

	internal double StageDays()
	{
		double num = MBRandom.RandomInt(25, 40);
		if (_gsCare == "vinegar")
		{
			num *= 2.2;
		}
		else if (_gsCare == "maester")
		{
			num *= 2.5;
		}
		else if (_gsCare == "wine")
		{
			num *= 1.6;
		}
		return num * 24.0;
	}

	internal void GreyscaleDaily()
	{
		if (!Cfg.S.Greyscale)
		{
			return;
		}
		if (_gs == -1 && Radiant.Now >= _gsNext)
		{
			_gs = 1;
			_gsNext = Radiant.Now + StageDays();
			Later.Run(GsOnset);
		}
		else if (_gs >= 1 && Radiant.Now >= _gsNext && _gs < ((!Cfg.S.GreyscaleLethal) ? 4 : 5))
		{
			_gs++;
			_gsNext = Radiant.Now + StageDays();
			int st = _gs;
			Later.Run(delegate
			{
				GsWorse(st);
			});
		}
		if (_gs >= 1)
		{
			Life.I.Stress(1);
		}
		if (_gs >= 2 && _gs < 4 && MBRandom.RandomFloat < 0.03f)
		{
			Hero c = (from h in Life.Companions()
				where h.IsPlayerCompanion && !_gsKnow.Contains(h.StringId)
				orderby Life.I.BondOf(h) descending
				select h).FirstOrDefault();
			if (c != null)
			{
				Later.Run(delegate
				{
					GsNoticed(c);
				});
			}
		}
		if (_gs >= 2 && _gsCare != "maester" && MBRandom.RandomFloat < 0.004f)
		{
			CompanionRisk((from h in Life.Companions()
				where h.IsPlayerCompanion
				select h into _
				orderby MBRandom.RandomFloat
				select _).FirstOrDefault(), 1f);
		}
		foreach (string item in _gsComp.ToList())
		{
			string[] array = item.Split('|');
			double.TryParse(array[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var result);
			Hero h2 = Radiant.RH(array[0]);
			if (h2 == null || !h2.IsAlive)
			{
				_gsComp.Remove(item);
			}
			else if (Radiant.Now >= result)
			{
				_gsComp.Remove(item);
				Later.Run(delegate
				{
					GsCompanion(h2);
				});
			}
		}
		Settlement here = World.HereOrNearest();
		if ((GreyCountry(here) || Port(here)) && MBRandom.RandomFloat < 0.015f && Life.I.Cool("gsWorld", 1080.0) && Mission.Current == null)
		{
			Life.I.Used("gsWorld");
			Later.Run(delegate
			{
				GsWorld(here);
			});
		}
	}

	internal void GsOnset()
	{
		Life.I.Choose("Grey", "It's been days since you " + _gsHow + ". This morning the tip of your finger is stiff and grey, and cracked like old leather. When you prick it with your dagger, you feel nothing.\n\nGreyscale. In children it often passes. In grown men it almost never does.", new List<Life.LifePick>
		{
			new Life.LifePick("Cut the finger off, now", "Valor rises a lot. You'll be weak for a while. If you're quick enough, it ends here", delegate
			{
				Life.I.TraitPts("Valor", 25);
				Hero.MainHero.HitPoints = Math.Max(1, Hero.MainHero.MaxHitPoints / 4);
				Life.I.Stress(10);
				if (MBRandom.RandomFloat < 0.75f)
				{
					GsCured(immune: false);
					Intrigue.Popup("The finger", "You do it yourself, by the fire, with a cleaver and a strap between your teeth. Then you watch the stump for a month. It stays pink.");
					World.I.Tell("cut off " + Intrigue.His(Hero.MainHero) + " own finger to stop greyscale", 1);
				}
				else
				{
					Intrigue.Popup("The finger", "You do it yourself, with a cleaver and a strap between your teeth. A week later there's grey under the nail of the next one. Too late.");
				}
			}),
			new Life.LifePick("Soak it in vinegar every night", "Slows it a lot - but men ask why you want vinegar", delegate
			{
				_gsCare = "vinegar";
				if (MBRandom.RandomFloat < 0.3f)
				{
					Hero c = Life.Companions().FirstOrDefault((Hero h) => h.IsPlayerCompanion);
					if (c != null)
					{
						Later.Run(delegate
						{
							GsNoticed(c);
						});
					}
				}
			}),
			new Life.LifePick("Soak it in wine, so no one asks", "Slows it a little, and keeps your secret", delegate
			{
				_gsCare = "wine";
				Life.I.TraitPts("Calculating", 5);
			}),
			new Life.LifePick("Pray, and tell no one", string.Empty, delegate
			{
				Life.I.Stress(5);
			})
		});
	}

	internal void GsWorse(int st)
	{
		string text = st switch
		{
			2 => "The grey has crept across the back of your hand. The fingers are stiff in the mornings. A gauntlet hides it.", 
			3 => "It's past your wrist now. Your arm is stiff; the skin cracks when you grip the sword hard. You've started to keep your sleeve down in all weathers.", 
			4 => "There's a patch of it at your jaw, grey and hard as stone. Men look and then look away. There's no hiding it now.", 
			_ => "Your thoughts come slow and grey. Some mornings you don't know where you are.", 
		};
		List<Life.LifePick> list = new List<Life.LifePick>();
		if (st == 2)
		{
			list.Add(new Life.LifePick("Take the hand", "Valor rises greatly. You'll be badly weakened. Maybe it ends here", delegate
			{
				Life.I.TraitPts("Valor", 35);
				Hero.MainHero.HitPoints = Math.Max(1, Hero.MainHero.MaxHitPoints / 10);
				Life.I.Stress(20);
				if (MBRandom.RandomFloat < 0.55f)
				{
					GsCured(immune: false);
					World.I.Tell("took off " + Intrigue.His(Hero.MainHero) + " own hand to stop greyscale", 1);
					Intrigue.Popup("The hand", "A barber-surgeon, a cleaver, boiling pitch. You don't remember most of it. The stump heals clean.");
				}
				else
				{
					Intrigue.Popup("The hand", "It was already in the arm. You gave the hand for nothing.");
				}
			}));
		}
		list.Add(new Life.LifePick("Keep up the treatment", (!(_gsCare == string.Empty)) ? string.Empty : "You haven't been treating it - start with vinegar", delegate
		{
			if (_gsCare == string.Empty)
			{
				_gsCare = "vinegar";
			}
		}));
		list.Add(new Life.LifePick("Ride for the Citadel in Oldtown", "The archmaesters are the only hope left - find them in the maester's menu at Oldtown", delegate
		{
			Cfg.Say("Oldtown, then. Send for the maester there and ask for the archmaesters.");
		}));
		if (st == 4)
		{
			list.Add(new Life.LifePick("Face it in the open", "Valor rises. People will keep their distance", delegate
			{
				Life.I.TraitPts("Valor", 10);
				foreach (Hero item in Life.Companions())
				{
					if (!_gsKnow.Contains(item.StringId))
					{
						_gsKnow.Add(item.StringId);
					}
				}
			}));
		}
		if (st == 5)
		{
			List<Life.LifePick> list2 = new List<Life.LifePick>();
			list2.Add(new Life.LifePick("Ride north while you still can", string.Empty, delegate
			{
				Later.Run(GsEnd);
			}));
			list = list2;
		}
		if (st == 4)
		{
			foreach (Hero item2 in Life.Companions())
			{
				if (!_gsKnow.Contains(item2.StringId))
				{
					_gsKnow.Add(item2.StringId);
				}
			}
		}
		Life.I.Choose("Greyscale - " + Where[Math.Min(5, st)], text, list);
	}

	internal void GsEnd()
	{
		Intrigue.Popup("The grey", "The grey takes the rest of you in the end, as it takes every grown man who carries it. The stories say there are men in the Sorrows who still walk, long after. Perhaps.");
		try
		{
			KillCharacterAction.ApplyByDeathMarkForced(Hero.MainHero, showNotification: true);
		}
		catch (Exception ex)
		{
			Cfg.Log("gs end: " + ex.Message);
		}
	}

	internal void GsCured(bool immune)
	{
		_gs = 0;
		_gsCare = string.Empty;
		if (immune)
		{
			_gsImmune = true;
		}
		Ledger.Note((!immune) ? "The greyscale is gone" : "The greyscale is gone - and you can never take it again", 1);
	}

	internal void GsNoticed(Hero c)
	{
		if (_gs <= 0 || _gsKnow.Contains(c.StringId))
		{
			return;
		}
		Life.I.StageOrChoose("gs_noticed", c, "camp", string.Concat("You've seen it: ", Hero.MainHero.Name, " has greyscale - the grey on ", Where[Math.Min(4, _gs)].Replace("your", Intrigue.His(Hero.MainHero)), ". You're frightened and shaken. Say so, quietly, when you're alone together."), "Found out", string.Concat(c.Name, " has seen the grey on ", Where[Math.Min(4, _gs)], ". ", Rewards.Cap(Intrigue.He(c)), "'s frightened."), new List<Life.LifePick>
		{
			new Life.LifePick("Swear " + Intrigue.Him(c) + " to secrecy", "Closer to " + Intrigue.N(c) + ", if " + Intrigue.He(c) + " keeps it", delegate
			{
				_gsKnow.Add(c.StringId);
				Life.I.Bond(c, 1);
				World.Remember(string.Concat(c.Name, " knows that ", Hero.MainHero.Name, " has greyscale, and has sworn to keep it secret."), new Hero[1] { c });
			}),
			new Life.LifePick("Tell the whole company yourself", "Honor rises. Some will keep their distance", delegate
			{
				Life.I.TraitPts("Honor", 10);
				foreach (Hero item in Life.Companions())
				{
					if (!_gsKnow.Contains(item.StringId))
					{
						_gsKnow.Add(item.StringId);
					}
					if (MBRandom.RandomFloat < 0.3f)
					{
						Life.I.Bond(item, -1);
					}
				}
			}),
			new Life.LifePick("Tell " + Intrigue.Him(c) + " " + Intrigue.He(c) + "'s mistaken", "Honor falls. " + Rewards.Cap(Intrigue.He(c)) + " won't believe you", delegate
			{
				_gsKnow.Add(c.StringId);
				Life.I.TraitPts("Honor", -10);
				Life.I.Bond(c, -1);
			})
		});
	}

	internal void GsCompanion(Hero c)
	{
		Life.I.StageOrChoose("gs_companion", c, "camp", string.Concat("You've found grey, stiff skin on your hand - greyscale. You caught it somewhere on the road with ", Hero.MainHero.Name, ". You're terrified. Show ", Intrigue.Him(Hero.MainHero), "."), "Greyscale", string.Concat(c.Name, " shows you ", Intrigue.His(c), " hand. The skin of two fingers is grey and cracked. Greyscale."), new List<Life.LifePick>
		{
			new Life.LifePick("Cut it out, now", "A good chance it ends there - if not, " + Intrigue.He(c) + "'ll have to leave", delegate
			{
				Life.I.Bond(c, 1);
				if (MBRandom.RandomFloat < 0.7f)
				{
					Intrigue.Popup(c.Name.ToString(), "You hold " + Intrigue.Him(c) + " down while it's done. " + Rewards.Cap(Intrigue.He(c)) + " doesn't speak to you for a week. Then " + Intrigue.He(c) + " thanks you.");
				}
				else
				{
					Later.Run(delegate
					{
						GsCompanionLeaves(c);
					});
				}
			}),
			new Life.LifePick("Send " + Intrigue.Him(c) + " to the Citadel with a fat purse (1000 gold)", "Most likely cured, and back within the month", delegate
			{
				Intrigue.Gold(-1000);
				Life.I.Bond(c, 2);
				if (MBRandom.RandomFloat < 0.75f)
				{
					Intrigue.Popup(c.Name.ToString(), "A month later " + Intrigue.He(c) + " rides back into camp, pale and scarred and whole.");
				}
				else
				{
					Later.Run(delegate
					{
						GsCompanionLeaves(c);
					});
				}
			})
			{
				Can = () => Intrigue.CanPay(1000)
			},
			new Life.LifePick("Vinegar, and pray", "It may slow. It won't stop", delegate
			{
				if (MBRandom.RandomFloat < 0.3f)
				{
					Intrigue.Popup(c.Name.ToString(), "It doesn't spread. Nobody can say why.");
				}
				else
				{
					Later.Run(delegate
					{
						GsCompanionLeaves(c);
					});
				}
			}),
			new Life.LifePick("Send " + Intrigue.Him(c) + " away from the company", "Mercy falls. " + Rewards.Cap(Intrigue.He(c)) + "'s gone", delegate
			{
				Life.I.TraitPts("Mercy", -15);
				Fire(c);
			})
		});
	}

	internal void GsCompanionLeaves(Hero c)
	{
		Intrigue.Popup(c.Name.ToString(), string.Concat("It's spreading. ", c.Name, " won't stay and risk the rest of you. One morning ", Intrigue.His(c), " horse is gone, with a note: don't follow."));
		Fire(c);
	}

	internal static void Fire(Hero c)
	{
		try
		{
			if (c.IsPlayerCompanion)
			{
				RemoveCompanionAction.ApplyByFire(Clan.PlayerClan, c);
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("fire: " + ex.Message);
		}
	}

	internal void MaesterGreyscale()
	{
		Settlement s = Settlement.CurrentSettlement;
		Hero lord = SeatLord(s);
		string i = MaesterName(s);
		Life.I.Choose(i, i + " takes one look at " + Where[Math.Min(4, Math.Max(1, _gs))] + " and draws back a step. \"Greyscale.\" He doesn't ask where you caught it. \"I'll do what can be done: vinegar, limes, mustard poultices and baths as hot as you can bear. It may slow it. In a grown man, I won't lie to you, it rarely does more.\"\n\nHe serves " + Lord(s) + ". He may feel bound to tell him who's under his roof.", new List<Life.LifePick>
		{
			new Life.LifePick("Take his treatment (200 gold)", "It will slow a great deal. He may still tell his lord", delegate
			{
				Intrigue.Gold(-200);
				_gsCare = "maester";
				_gsNext += 240.0;
				if (lord != null && lord != Hero.MainHero && MBRandom.RandomFloat < 0.3f)
				{
					Later.Run(delegate
					{
						GsToldLord(s, lord);
					});
				}
			})
			{
				Can = () => Intrigue.CanPay(200)
			},
			new Life.LifePick("Pay for his silence too (500 gold)", "Honor falls. The treatment, and he keeps quiet", delegate
			{
				Intrigue.Gold(-500);
				Life.I.TraitPts("Honor", -10);
				_gsCare = "maester";
				_gsNext += 240.0;
			})
			{
				Can = () => Intrigue.CanPay(500)
			},
			new Life.LifePick("Ask about the Citadel", string.Empty, delegate
			{
				Intrigue.Popup(i, "\"The archmaesters will tell you what I've told you.\" A pause. \"Though there are old books in Oldtown that no one is meant to read. If you're going to die anyway...\" He shrugs, and says no more.");
			}),
			new Life.LifePick("Thank him and go", string.Empty, delegate
			{
				if (lord != null && lord != Hero.MainHero && MBRandom.RandomFloat < 0.2f)
				{
					Later.Run(delegate
					{
						GsToldLord(s, lord);
					});
				}
			})
		});
	}

	internal void GsToldLord(Settlement s, Hero lord)
	{
		Life.Rel(lord, -10);
		World.Remember(string.Concat(MaesterName(s), " told ", lord.Name, " that ", Hero.MainHero.Name, " has greyscale."), new Hero[1] { lord });
		Intrigue.Popup(lord.Name.ToString(), string.Concat("A steward finds you within the hour: ", lord.Name, " thanks you for your visit, and asks that you not linger at ", s.Name, ". ", MaesterName(s), " told him. Of course he did. He serves the keep."));
	}

	internal void CitadelStudy()
	{
		Life.I.Choose("The Citadel", "A grey-haired archmaester agrees to give you a fortnight - for a price that would keep a knight for a year.", new List<Life.LifePick>
		{
			new Life.LifePick("Healing, with the Archmaester of the silver link (800 gold)", "A great deal of Medicine experience", delegate
			{
				Intrigue.Gold(-800);
				Life.I.Used("citadel_study");
				Hero.MainHero.AddSkillXp(DefaultSkills.Medicine, 1500f);
				Company.I.Officer("physician")?.AddSkillXp(DefaultSkills.Medicine, 800f);
			})
			{
				Can = () => Intrigue.CanPay(800)
			},
			new Life.LifePick("History, war and letters (800 gold)", "Tactics, Steward and Scholarship experience", delegate
			{
				Intrigue.Gold(-800);
				Life.I.Used("citadel_study");
				Hero.MainHero.AddSkillXp(DefaultSkills.Tactics, 600f);
				Hero.MainHero.AddSkillXp(DefaultSkills.Steward, 600f);
				try
				{
					SkillObject @object = MBObjectManager.Instance.GetObject<SkillObject>("Scholarship");
					if (@object != null)
					{
						Hero.MainHero.AddSkillXp(@object, 1200f);
					}
				}
				catch
				{
				}
			})
			{
				Can = () => Intrigue.CanPay(800)
			},
			new Life.LifePick("Not now", string.Empty, delegate
			{
			})
		});
	}

	internal void CitadelArchmaesters()
	{
		int pct = ((_gs <= 1) ? 90 : ((_gs == 2) ? 80 : ((_gs != 3) ? 45 : 65)));
		Life.I.Choose("The archmaesters", "The Archmaester of Medicine looks at the grey on " + Where[Math.Min(4, _gs)] + " for a long time. \"There's nothing to be done,\" he says. \"Go home. Set your affairs in order.\"\n\nBut on the way out, a novice with ink on his fingers catches your sleeve. There's a treatment - forbidden, painful, in an old book in the restricted stacks. He's willing to try, if you are.", new List<Life.LifePick>
		{
			new Life.LifePick("Let the novice try (1000 gold)", "About " + pct + "% chance it works. Agony either way. If it works, you're cured and immune (as in the show)", delegate
			{
				Intrigue.Gold(-1000);
				Hero.MainHero.HitPoints = Math.Max(1, Hero.MainHero.MaxHitPoints / 10);
				Life.I.Stress(25);
				if (MBRandom.RandomInt(100) < pct)
				{
					GsCured(immune: true);
					Intrigue.Popup("The Citadel", "Days of it: the knife, the salve, peeling away the grey a piece at a time, and the novice's voice telling you to stay still. Then one morning the skin underneath is pink and raw and yours. You walk out of the Citadel on your own feet.");
					World.I.Tell("was cured of greyscale at the Citadel", 1);
				}
				else
				{
					Intrigue.Popup("The Citadel", "Days of it. It doesn't take. The novice can't meet your eye.");
				}
			})
			{
				Can = () => Intrigue.CanPay(1000)
			},
			new Life.LifePick("Accept the archmaester's word", string.Empty, delegate
			{
				Life.I.Stress(10);
			})
		});
	}

	internal void GsWorld(Settlement s)
	{
		List<Action> list = new List<Action>();
		if (GreyCountry(s))
		{
			list.AddRange(new Action[3]
			{
				delegate
				{
					GwChild(s);
				},
				delegate
				{
					GwSurvivor(s);
				},
				delegate
				{
					GwBurning(s);
				}
			});
		}
		if (Port(s))
		{
			list.AddRange(new Action[2]
			{
				delegate
				{
					GwSailor(s);
				},
				delegate
				{
					GwSurvivor(s);
				}
			});
		}
		if (s != null && s.IsTown)
		{
			list.Add(delegate
			{
				GwSepta(s);
			});
		}
		if (s != null && s.Culture != null && (s.Culture.StringId == "freefolk" || s.Culture.Name.ToString().IndexOf("Free Folk", StringComparison.OrdinalIgnoreCase) >= 0))
		{
			list.Add(delegate
			{
				GwFreeFolk(s);
			});
		}
		if (list.Count > 0)
		{
			try
			{
				Intrigue.Any(list)();
			}
			catch (Exception ex)
			{
				Cfg.Log("gs world: " + ex);
			}
		}
	}

	internal void GwChild(Settlement s)
	{
		Hero c = Life.Companions().FirstOrDefault((Hero h) => Intrigue.I.InspKind(h) == "healer");
		Life.I.Choose("A grey cheek", string.Concat("In ", s.Name, ", a woman pulls her little girl behind her skirts when you pass - but not before you see the grey, cracked patch on the child's cheek. Greyscale. She's terrified someone will take the child away."), new List<Life.LifePick>
		{
			new Life.LifePick("Give her coin for a healer (50 gold)", "Mercy rises. No risk to you", delegate
			{
				Intrigue.Gold(-50);
				Life.I.TraitPts("Mercy", 10);
				Intrigue.Popup("A grey cheek", "Children often live through it. You hope this one does.");
			}),
			new Life.LifePick("Look at the child yourself", "Mercy rises. " + RiskNote(0.15f), delegate
			{
				Life.I.TraitPts("Mercy", 10);
				GreyscaleRisk(0.15f, "held a sick child's face to look at her cheek");
				Hero.MainHero.AddSkillXp(DefaultSkills.Medicine, 100f);
			}),
			(c == null) ? new Life.LifePick("Tell the headman", "Mercy falls. They'll put the child out", delegate
			{
				Life.I.TraitPts("Mercy", -15);
				Life.I.Stress(5);
			}) : new Life.LifePick(string.Concat("Ask ", c.Name, " to see to her"), "Mercy rises. A risk to " + Intrigue.N(c), delegate
			{
				Life.I.TraitPts("Mercy", 10);
				Life.I.Bond(c, 1);
				CompanionRisk(c, 0.15f);
			}),
			new Life.LifePick("Walk on", string.Empty, delegate
			{
			})
		});
	}

	internal void GwSailor(Settlement s)
	{
		Life.I.Choose("Grey hands", string.Concat("On the docks at ", s.Name, ", a sailor off a ship from Volantis is begging, his hands wrapped in rags. When the rags slip you see the fingers: grey as stone, and cracked. He says he caught it on the Rhoyne, in the Sorrows."), new List<Life.LifePick>
		{
			new Life.LifePick("Toss him coin from where you stand (20 gold)", "Mercy rises. No risk", delegate
			{
				Intrigue.Gold(-20);
				Life.I.TraitPts("Mercy", 5);
			}),
			new Life.LifePick("Help him up and bind his hands", "Mercy rises a lot. " + RiskNote(0.3f), delegate
			{
				Life.I.TraitPts("Mercy", 15);
				GreyscaleRisk(0.3f, "bound a grey-handed sailor's fingers on the docks at " + s.Name);
			}),
			new Life.LifePick("Tell the harbourmaster", "Mercy falls. They'll put him back on a ship", delegate
			{
				Life.I.TraitPts("Mercy", -10);
				Life.I.TraitPts("Calculating", 5);
			}),
			new Life.LifePick("Keep well away", string.Empty, delegate
			{
			})
		});
	}

	internal void GwSurvivor(Settlement s)
	{
		Life.I.Choose("Grey-scarred", "A young " + ((!(MBRandom.RandomFloat < 0.5f)) ? "woman" : "man") + " with half " + ((!(MBRandom.RandomFloat < 0.5f)) ? "an arm" : "a face") + " of old, grey, healed scars asks for work - any work. They had greyscale as a child and lived. Nobody will hire them.", new List<Life.LifePick>
		{
			new Life.LifePick("Take them on", "One more in your company. Survivors are immune to the grey plague - they can nurse the sick safely", delegate
			{
				Intrigue.AddMen(1);
				_gsScarred++;
				Life.I.TraitPts("Mercy", 5);
			}),
			new Life.LifePick("Give them coin (20 gold)", "Mercy rises", delegate
			{
				Intrigue.Gold(-20);
				Life.I.TraitPts("Mercy", 5);
			}),
			new Life.LifePick("Send them off", string.Empty, delegate
			{
			})
		});
	}

	internal void GwBurning(Settlement s)
	{
		Life.I.Choose("A house on fire", string.Concat("In ", s.Name, ", men are boarding up a cottage and piling straw against the door. There's greyscale in the house, they say - an old man, and they won't wait for it to spread."), new List<Life.LifePick>
		{
			new Life.LifePick("Stop them", "Valor and Mercy rise. The old man lives - for now", delegate
			{
				Life.I.TraitPts("Valor", 10);
				Life.I.TraitPts("Mercy", 15);
				World.I.Tell("stopped the burning of a greyscale house in " + s.Name, 1, null, s);
			}),
			new Life.LifePick("Get the old man out and away from the village", "Mercy rises a lot. " + RiskNote(0.25f), delegate
			{
				Life.I.TraitPts("Mercy", 20);
				GreyscaleRisk(0.25f, "carried an old man with greyscale out of a burning house");
			}),
			new Life.LifePick("It's their village", "Mercy falls", delegate
			{
				Life.I.TraitPts("Mercy", -10);
				Life.I.Stress(5);
			})
		});
	}

	internal void GwSepta(Settlement s)
	{
		Life.I.Choose("The septa", string.Concat("A septa at ", s.Name, " runs a house for children with greyscale, the way Septa Maegelle did once. She asks for help - coin, or hands."), new List<Life.LifePick>
		{
			new Life.LifePick("Give coin (150 gold)", "Generosity and Mercy rise", delegate
			{
				Intrigue.Gold(-150);
				Life.I.TraitPts("Generosity", 10);
				Life.I.TraitPts("Mercy", 5);
			})
			{
				Can = () => Intrigue.CanPay(150)
			},
			new Life.LifePick("Spend a day helping her", "Mercy rises a lot. " + RiskNote(0.12f), delegate
			{
				Life.I.TraitPts("Mercy", 20);
				Life.I.Stress(-5);
				GreyscaleRisk(0.12f, "spent a day tending greyscale children in the septa's house at " + s.Name);
				World.I.Tell("tended greyscale children at " + s.Name, 1, null, s);
			}),
			new Life.LifePick((_gsScarred <= 0) ? "Not today" : "Send one of your grey-scarred men to help her", (_gsScarred <= 0) ? string.Empty : "Mercy rises. They're immune", delegate
			{
				if (_gsScarred > 0)
				{
					Life.I.TraitPts("Mercy", 10);
				}
			})
		});
	}

	internal void GwFreeFolk(Settlement s)
	{
		Life.I.Choose("Unclean", "Among the free folk, a grey-scarred boy who lived through greyscale is being led out into the snow with an axe. They think survivors are unclean and kill them before they can spread it.", new List<Life.LifePick>
		{
			new Life.LifePick("Stop them and take the boy", "Valor and Mercy rise. The free folk here won't love you for it", delegate
			{
				Life.I.TraitPts("Valor", 10);
				Life.I.TraitPts("Mercy", 15);
				Intrigue.AddMen(1);
				_gsScarred++;
			}),
			new Life.LifePick("It's their way", "Mercy falls", delegate
			{
				Life.I.TraitPts("Mercy", -10);
				Life.I.Stress(10);
			})
		});
	}

	internal string GreyscaleNotes(string id)
	{
		if (!Cfg.S.Greyscale)
		{
			return null;
		}
		Hero mainHero = Hero.MainHero;
		if (_gs >= 4)
		{
			return string.Concat(mainHero.Name, " has greyscale - grey, cracked skin on ", Intrigue.His(mainHero), " face. People keep their distance.");
		}
		if (_gs >= 1 && _gsKnow.Contains(id))
		{
			return string.Concat("You know ", mainHero.Name, " has greyscale on ", Where[_gs].Replace("your", Intrigue.His(mainHero)), ", and that ", Intrigue.He(mainHero), " hides it.");
		}
		if (_gsImmune && MBRandom.RandomFloat < 0.3f)
		{
			return string.Concat(mainHero.Name, " survived greyscale.");
		}
		return null;
	}

	internal MobileParty HostParty()
	{
		if (RotEnlist.IsEnlisted)
		{
			Hero enlistedHero = RotEnlist.EnlistedHero;
			if (enlistedHero != null && enlistedHero.PartyBelongedTo != null)
			{
				return enlistedHero.PartyBelongedTo;
			}
		}
		return MobileParty.MainParty;
	}

	internal void FluxHourly()
	{
		if (MobileParty.MainParty.CurrentSettlement != null || _lastSettled == 0.0)
		{
			_lastSettled = Radiant.Now;
		}
	}

	internal void FluxDaily()
	{
		if (!Cfg.S.BloodyFlux)
		{
			return;
		}
		MobileParty mobileParty = HostParty();
		bool siege = mobileParty != null && (mobileParty.BesiegerCamp != null || mobileParty.SiegeEvent != null);
		double num = (Radiant.Now - _lastSettled) / 24.0;
		float num2 = Math.Min(0.8f, (float)Company.I.OfficerSkill("physician") / 400f + ((!Company.I.Has("healer")) ? 0f : 0.15f) + ((Company.I.Officer("cook") == null) ? 0f : 0.15f) + ((!Company.I.Has("cookfire")) ? 0f : 0.1f));
		if (_flux <= 0)
		{
			if (Radiant.Now - _fluxCool < 720.0)
			{
				return;
			}
			float num3 = (siege ? 0.025f : ((!(num > 15.0)) ? 0f : 0.008f));
			if (!(num3 <= 0f) && !(MBRandom.RandomFloat > num3 * (1f - num2)))
			{
				_flux = MBRandom.RandomInt(7, 15);
				_fluxCool = Radiant.Now;
				Cfg.Log("Bloody flux in the company");
				Later.Run(delegate
				{
					Intrigue.Popup("The bloody flux", ((!siege) ? "Weeks on the road without a roof or a clean well" : "Weeks in the siege lines, the latrines too close to the water") + ", and now the bloody flux is in the camp. Men are doubled over and running for the ditches, and some of them won't get up again.\n\n(A physician, a cook, a healer's tent and clean water will keep it down. It lasts a week or two.)");
				});
			}
			return;
		}
		_flux--;
		int totalRegulars = MobileParty.MainParty.MemberRoster.TotalRegulars;
		int num4 = (int)Math.Round(MBRandom.RandomFloat * (0.5f + (float)totalRegulars / 50f) * (1f - num2));
		if (num4 > 0)
		{
			Cfg.Say("The flux: " + Intrigue.KillMen(num4) + " of your men have died of it.");
		}
		if (RotEnlist.IsEnlisted && mobileParty != null && mobileParty != MobileParty.MainParty)
		{
			try
			{
				TroopRoster memberRoster = mobileParty.MemberRoster;
				List<TroopRosterElement> list = (from x in memberRoster.GetTroopRoster()
					where x.Character != null && !x.Character.IsHero && x.Number > 0
					select x).ToList();
				for (int i = 0; i < num4 + 1; i++)
				{
					if (list.Count <= 0)
					{
						break;
					}
					memberRoster.AddToCounts(Intrigue.Any(list).Character, -1);
				}
			}
			catch
			{
			}
		}
		Life.I.Stress(2);
		try
		{
			MobileParty.MainParty.RecentEventsMorale -= 2f;
		}
		catch
		{
		}
		if (_flux == 0)
		{
			Later.Run(delegate
			{
				Intrigue.Popup("The flux", "The flux has run its course. You bury the last of the dead and move on.");
			});
		}
		else if (MBRandom.RandomFloat < 0.4f && Life.I.Cool("fluxEv", 40.0))
		{
			Life.I.Used("fluxEv");
			Later.Run(FluxEvent);
		}
	}

	internal void FluxEvent()
	{
		List<Action> list = new List<Action>();
		list.Add(delegate
		{
			Life.I.Choose("The latrines", "Someone has dug the latrines upstream of where the men draw water.", new List<Life.LifePick>
			{
				new Life.LifePick("Have them filled and dug again downstream", "Shortens the flux. Engineering experience", delegate
				{
					_flux = Math.Max(1, _flux - 3);
					Hero.MainHero.AddSkillXp(DefaultSkills.Engineering, 150f);
					Ledger.Note("The flux will pass sooner", 1);
				}),
				new Life.LifePick("Flog whoever did it", "Mercy falls", delegate
				{
					Life.I.TraitPts("Mercy", -5);
					_flux = Math.Max(1, _flux - 1);
				})
			});
		});
		list.Add(delegate
		{
			Life.I.Choose("Water", "The physicians of the Free Cities say to boil every drop. It means firewood, and slow mornings.", new List<Life.LifePick>
			{
				new Life.LifePick("Boil every drop (50 gold for firewood)", "Shortens the flux", delegate
				{
					Intrigue.Gold(-50);
					_flux = Math.Max(1, _flux - 3);
				}),
				new Life.LifePick("No time", string.Empty, delegate
				{
				})
			});
		});
		list.Add(delegate
		{
			Life.I.Choose("Hiding it", "A man has been hiding the flux so he won't be put in the sick tents and lose his pay - and sharing a cookpot with twenty others.", new List<Life.LifePick>
			{
				new Life.LifePick("Put him in the sick tents, with his pay", "Mercy rises. Shortens the flux", delegate
				{
					Life.I.TraitPts("Mercy", 5);
					_flux = Math.Max(1, _flux - 1);
				}),
				new Life.LifePick("Turn him out of the company", "Mercy falls", delegate
				{
					Life.I.TraitPts("Mercy", -10);
					Intrigue.KillMen(1);
				}),
				new Life.LifePick("Make an example of him", "Mercy falls a lot", delegate
				{
					Life.I.TraitPts("Mercy", -20);
					Intrigue.KillMen(1);
				})
			});
		});
		list.Add(delegate
		{
			Life.I.Choose("A woods witch", "An old woman from a nearby village offers a remedy: blackberry leaves, oak bark and boiled milk.", new List<Life.LifePick>
			{
				new Life.LifePick("Pay her (30 gold)", "It may help", delegate
				{
					Intrigue.Gold(-30);
					if (MBRandom.RandomFloat < 0.5f)
					{
						_flux = Math.Max(1, _flux - 2);
					}
				}),
				new Life.LifePick("Send her off", string.Empty, delegate
				{
				})
			});
		});
		list.Add(delegate
		{
			Hero lord = ((!RotEnlist.IsEnlisted) ? null : RotEnlist.EnlistedHero);
			if (lord == null)
			{
				Life.I.Choose("The sick tents", "The sick tents are full. The healthy men are muttering about leaving them behind.", new List<Life.LifePick>
				{
					new Life.LifePick("Nobody is left behind", "Mercy rises. You move slower", delegate
					{
						Life.I.TraitPts("Mercy", 10);
					}),
					new Life.LifePick("Leave the worst of them in the next village with silver (100 gold)", string.Empty, delegate
					{
						Intrigue.Gold(-100);
						Intrigue.KillMen(MBRandom.RandomInt(1, 4));
					})
				});
			}
			else
			{
				Life.I.Choose("The lord's order", string.Concat(lord.Name, " has ordered the sick left behind - they slow the host."), new List<Life.LifePick>
				{
					new Life.LifePick("Speak up for them", "Mercy rises. " + Intrigue.N(lord) + " won't like it", delegate
					{
						Life.I.TraitPts("Mercy", 10);
						Life.Rel(lord, -5);
					}),
					new Life.LifePick("Obey", "Mercy falls", delegate
					{
						Life.I.TraitPts("Mercy", -5);
						Intrigue.KillMen(MBRandom.RandomInt(1, 3));
					})
				});
			}
		});
		list.Add(delegate
		{
			Life.I.Choose("Your own belly", "This morning it's you, doubled over behind a tree.", new List<Life.LifePick>
			{
				new Life.LifePick("Rest for two days", "You'll be weak", delegate
				{
					Hero.MainHero.HitPoints = Math.Max(1, Hero.MainHero.HitPoints / 2);
				}),
				new Life.LifePick("Ride on", "Valor rises. You'll be weaker", delegate
				{
					Life.I.TraitPts("Valor", 5);
					Hero.MainHero.HitPoints = Math.Max(1, Hero.MainHero.HitPoints / 3);
				})
			});
		});
		list.Add(delegate
		{
			Settlement s = (from x in Settlement.All
				where HasMaester(x) && MaesterBar(x) == null
				orderby x.GetPosition2D.DistanceSquared(MobileParty.MainParty.GetPosition2D)
				select x).FirstOrDefault();
			if (s == null || s.GetPosition2D.Distance(MobileParty.MainParty.GetPosition2D) > 40f)
			{
				Cfg.Say("The flux grinds on.");
			}
			else
			{
				Life.I.Choose("A maester", string.Concat("You could send a rider to ", s.Name, " - ", MaesterName(s), " might come, if ", Lord(s), " allows it."), new List<Life.LifePick>
				{
					new Life.LifePick("Send for him (200 gold)", "The flux will pass much sooner, and fewer will die", delegate
					{
						Intrigue.Gold(-200);
						_flux = Math.Max(1, _flux - 5);
						Intrigue.Popup(MaesterName(s), "He comes on a mule with two acolytes and goes through the sick tents without a word. By evening he's changed everything - the water, the latrines, the food. Men stop dying.");
					})
					{
						Can = () => Intrigue.CanPay(200)
					},
					new Life.LifePick("Manage on your own", string.Empty, delegate
					{
					})
				});
			}
		});
		list.Add(delegate
		{
			Life.I.Choose("Burials", "Every morning there are more to bury.", new List<Life.LifePick>
			{
				new Life.LifePick("Bury them properly, with words said", "Stress falls. Your men take heart", delegate
				{
					Life.I.Stress(-5);
				}),
				new Life.LifePick("Burn them - it's cleaner", "Calculating rises. Shortens the flux", delegate
				{
					Life.I.TraitPts("Calculating", 5);
					_flux = Math.Max(1, _flux - 1);
				})
			});
		});
		List<Action> l = list;
		try
		{
			Intrigue.Any(l)();
		}
		catch (Exception ex)
		{
			Cfg.Log("flux event: " + ex);
		}
	}

	internal static bool HasMaester(Settlement s)
	{
		return s != null && (s.IsTown || s.IsCastle);
	}

	internal static bool IsOldtown(Settlement s)
	{
		return s != null && s.Name != null && s.Name.ToString().IndexOf("Oldtown", StringComparison.OrdinalIgnoreCase) >= 0;
	}

	internal string[] MaesterRec(Settlement s)
	{
		if (!HasMaester(s))
		{
			return null;
		}
		string text = _maesters.FirstOrDefault((string x) => x.StartsWith(s.StringId + "|"));
		if (text != null)
		{
			return text.Split('|');
		}
		string nm = s.Name.ToString();
		string[] array = LoreMaesters.FirstOrDefault((string[] l) => nm.IndexOf(l[0], StringComparison.OrdinalIgnoreCase) >= 0);
		string[] array2;
		if (array != null)
		{
			array2 = new string[4]
			{
				s.StringId,
				array[1],
				array[2],
				array[3]
			};
		}
		else
		{
			HashSet<string> used = new HashSet<string>(_maesters.Select((string x) => x.Split('|')[1]));
			List<string> list = MaesterNames.Where((string n) => !used.Contains(n)).ToList();
			string text2 = ((list.Count <= 0) ? Intrigue.Any(MaesterNames) : Intrigue.Any(list));
			array2 = new string[4]
			{
				s.StringId,
				text2,
				MBRandom.RandomInt(32, 78).ToString(),
				"Maester"
			};
		}
		_maesters.Add(string.Join("|", array2));
		return array2;
	}

	internal string MaesterName(Settlement s)
	{
		string[] array = MaesterRec(s);
		return (array != null) ? (array[3] + " " + array[1]) : null;
	}

	internal string MaesterAge(Settlement s)
	{
		string[] array = MaesterRec(s);
		int result;
		return (array == null || !int.TryParse(array[2], out result)) ? string.Empty : ((result >= 75) ? "very old, his chain hanging heavy" : ((result >= 55) ? "grey, with a long chain of many metals" : ((result < 40) ? "young for his chain" : "a man in his middle years")));
	}

	internal static Hero SeatLord(Settlement s)
	{
		return (s == null || s.OwnerClan == null) ? null : s.OwnerClan.Leader;
	}

	internal static string Lord(Settlement s)
	{
		Hero hero = SeatLord(s);
		return (hero == null) ? "the lord here" : hero.Name.ToString();
	}

	internal string MaesterBar(Settlement s)
	{
		if (!HasMaester(s))
		{
			return "There's no maester here - maesters serve lords at their seats.";
		}
		try
		{
			if (s.MapFaction != null && Hero.MainHero.MapFaction != null && s.MapFaction != Hero.MainHero.MapFaction && FactionManager.IsAtWarAgainstFaction(s.MapFaction, Hero.MainHero.MapFaction))
			{
				return "You're at war with this keep's lord. His maester won't see you.";
			}
		}
		catch
		{
		}
		Hero hero = SeatLord(s);
		if (hero != null && hero != Hero.MainHero && hero.GetRelationWithPlayer() <= -30f)
		{
			return string.Concat(hero.Name, " has no love for you, and ", MaesterName(s), " serves him.");
		}
		return null;
	}

	internal string HealerHere()
	{
		Hero hero = Company.I.Officer("physician");
		if (hero != null)
		{
			return hero.Name.ToString();
		}
		Settlement currentSettlement = Settlement.CurrentSettlement;
		if (Cfg.S.Maesters && HasMaester(currentSettlement) && MaesterBar(currentSettlement) == null)
		{
			return MaesterName(currentSettlement) + " up at the keep";
		}
		return Intrigue.RoadHealer();
	}

	internal void AddMaesterMenus(CampaignGameStarter st)
	{
		try
		{
			string[] array = new string[3] { "town", "castle", "enlistment_wait" };
			foreach (string text in array)
			{
				st.AddGameMenuOption(text, "wk_maester_" + text, "{=!}Send for the maester", delegate(MenuCallbackArgs a)
				{
					Settlement currentSettlement2 = Settlement.CurrentSettlement;
					if (!Cfg.S.Maesters || !HasMaester(currentSettlement2))
					{
						return false;
					}
					a.optionLeaveType = GameMenuOption.LeaveType.Conversation;
					string text2 = MaesterBar(currentSettlement2);
					if (text2 != null)
					{
						a.IsEnabled = false;
						a.Tooltip = new TextObject("{=!}" + text2);
					}
					else
					{
						a.Tooltip = new TextObject("{=!}" + MaesterName(currentSettlement2) + " serves " + Lord(currentSettlement2) + " here.");
					}
					return true;
				}, delegate
				{
					Later.Run(delegate
					{
						Life.I.OpenMenu("wk_ui_maester");
					});
				});
			}
			st.AddGameMenu("wk_ui_maester", "{=!}{WK_MAESTER_TEXT}", delegate(MenuCallbackArgs a)
			{
				Life.Backdrop(a, "encounter_guards");
				Settlement currentSettlement = Settlement.CurrentSettlement;
				a.MenuTitle = new TextObject("{=!}" + ((currentSettlement == null) ? "The maester" : MaesterName(currentSettlement)));
				MBTextManager.SetTextVariable("WK_MAESTER_TEXT", MaesterText());
			});
			Life.Opt(st, "wk_ui_maester", "wk_m_wounds", "Have your wounds seen to", (MenuCallbackArgs a) => (Hero.MainHero.HitPoints >= Hero.MainHero.MaxHitPoints) ? "You aren't hurt." : (Intrigue.CanPay(Fee(150)) ? null : ("It costs " + Fee(150) + " gold - you have " + Hero.MainHero.Gold + ".")), delegate
			{
				Ledger.Run(MaesterWounds);
			}, GameMenuOption.LeaveType.Manage);
			Life.Opt(st, "wk_ui_maester", "wk_m_men", "Have your wounded men tended", (MenuCallbackArgs a) => (WoundedMen() == 0) ? "None of your men are wounded." : (Intrigue.CanPay(Fee(15)) ? null : "You can't pay him."), delegate
			{
				Ledger.Run(MaesterMen);
			}, GameMenuOption.LeaveType.Manage);
			Life.Opt(st, "wk_ui_maester", "wk_m_sick", "Ask about sickness in the realm", null, delegate
			{
				Ledger.Run(MaesterSickness);
			}, GameMenuOption.LeaveType.Conversation);
			Life.Opt(st, "wk_ui_maester", "wk_m_study", "Study with him", (MenuCallbackArgs a) => (!Life.I.Cool("study_" + ((Settlement.CurrentSettlement == null) ? string.Empty : Settlement.CurrentSettlement.StringId), 168.0)) ? "You've studied here this week already." : (Intrigue.CanPay(Fee(300)) ? null : ("It costs " + Fee(300) + " gold.")), MaesterStudy, GameMenuOption.LeaveType.Craft);
			Life.Opt(st, "wk_ui_maester", "wk_m_chron", "Have your deeds set down in the chronicle", (MenuCallbackArgs a) => Life.I.Cool("chron_" + ((Settlement.CurrentSettlement == null) ? string.Empty : Settlement.CurrentSettlement.StringId), 720.0) ? null : "He's written of you this season already.", delegate
			{
				Ledger.Run(MaesterChronicle);
			}, GameMenuOption.LeaveType.Default);
			Life.Opt(st, "wk_ui_maester", "wk_m_raven", "Send a raven", (MenuCallbackArgs a) => RavensMod ? "-" : ((Life.I.Friends().Any() || RavenLiege() != null) ? null : "There's no one you'd write to."), MaesterRaven, GameMenuOption.LeaveType.Default);
			Life.Opt(st, "wk_ui_maester", "wk_m_grey", "Show him the grey on your skin", (MenuCallbackArgs a) => (_gs > 0) ? null : "-", delegate
			{
				Ledger.Run(MaesterGreyscale);
			}, GameMenuOption.LeaveType.Conversation);
			Life.Opt(st, "wk_ui_maester", "wk_m_cit_study", "Study at the Citadel", (MenuCallbackArgs a) => (!IsOldtown(Settlement.CurrentSettlement)) ? "-" : ((!Life.I.Cool("citadel_study", 336.0)) ? "You've studied here recently." : (Intrigue.CanPay(800) ? null : "It costs 800 gold.")), CitadelStudy, GameMenuOption.LeaveType.Craft);
			Life.Opt(st, "wk_ui_maester", "wk_m_cit_arch", "Seek out the archmaesters about your greyscale", (MenuCallbackArgs a) => (!IsOldtown(Settlement.CurrentSettlement)) ? "-" : ((_gs > 0) ? null : "-"), CitadelArchmaesters, GameMenuOption.LeaveType.Conversation);
			Life.Opt(st, "wk_ui_maester", "wk_m_back", "Back", null, Life.I.LeaveMenu, GameMenuOption.LeaveType.Leave, leave: true);
		}
		catch (Exception ex)
		{
			Cfg.Log("maester menus: " + ex);
		}
	}

	internal int Fee(int baseFee)
	{
		Settlement currentSettlement = Settlement.CurrentSettlement;
		string[] array = MaesterRec(currentSettlement);
		return (array == null || !(array[3] == "Grand Maester")) ? baseFee : (baseFee * 2);
	}

	internal static int WoundedMen()
	{
		return (from x in MobileParty.MainParty.MemberRoster.GetTroopRoster()
			where x.Character != null && !x.Character.IsHero
			select x).Sum((TroopRosterElement x) => x.WoundedNumber);
	}

	internal Hero RavenLiege()
	{
		Hero hero = (Clan.PlayerClan?.Kingdom)?.Leader;
		if (hero == null && RotEnlist.IsEnlisted)
		{
			hero = RotEnlist.EnlistedHero;
		}
		return (hero == null || hero == Hero.MainHero) ? null : hero;
	}

	internal string MaesterText()
	{
		Settlement currentSettlement = Settlement.CurrentSettlement;
		if (currentSettlement == null)
		{
			return string.Empty;
		}
		Hero mainHero = Hero.MainHero;
		string[] array = MaesterRec(currentSettlement);
		string text = string.Concat(MaesterName(currentSettlement), ", ", MaesterAge(currentSettlement), ". He serves ", Lord(currentSettlement), " at ", currentSettlement.Name, ".");
		if (array != null && array[3] == "Grand Maester")
		{
			text = "Grand Maester " + array[1] + ", " + MaesterAge(currentSettlement) + ". He sits on the king's small council and serves the realm from the Red Keep.";
		}
		if (IsOldtown(currentSettlement))
		{
			text += "\n\nBeyond his rooms lie the halls of the Citadel itself - the archmaesters, the libraries, the novices running with their books.";
		}
		string text2 = "\n\nYour health: " + Life.Bar(mainHero.HitPoints * 100 / Math.Max(1, mainHero.MaxHitPoints)) + " " + mainHero.HitPoints + "/" + mainHero.MaxHitPoints + "\nWounded men in your company: " + WoundedMen();
		if (Cfg.S.Epidemics && PlagueOn(out var name, out var origin, out var _, out var _, out var _))
		{
			string text3 = text2;
			text2 = string.Concat(text3, "\nIn the realm: ", name, ", spreading from ", origin.Name, (!Sick(currentSettlement)) ? "." : ". It is here.");
		}
		if (_flux > 0)
		{
			text2 += "\nYour company has the bloody flux.";
		}
		return text + text2;
	}

	internal void MaesterWounds()
	{
		Hero mainHero = Hero.MainHero;
		int num = Fee(150);
		Intrigue.Gold(-num);
		mainHero.HitPoints = mainHero.MaxHitPoints;
		Settlement currentSettlement = Settlement.CurrentSettlement;
		Intrigue.Popup(MaesterName(currentSettlement), Intrigue.Any(new string[3] { "He cleans the wound with boiling wine, stitches it with silk thread, and packs it with a poultice that smells of the swamp. \"Keep it dry. Keep it clean. Don't be a fool.\"", "He has you strip to the waist and studies every cut with his lips pursed. \"Most knights are their own worst maesters,\" he says, and sets to work.", "Milk of the poppy, a needle, a long quiet hour. When you wake, you're bandaged neatly and he's writing in a ledger." }) + "\n\n(You're fully healed.)");
		Life.I.Refresh("wk_ui_maester");
	}

	internal void MaesterMen()
	{
		int num = Fee(15);
		int val = Math.Min(WoundedMen(), Math.Max(0, Hero.MainHero.Gold / num));
		val = Math.Min(val, 25);
		if (val <= 0)
		{
			return;
		}
		int num2 = val;
		TroopRoster memberRoster = MobileParty.MainParty.MemberRoster;
		foreach (TroopRosterElement item in (from x in memberRoster.GetTroopRoster()
			where x.Character != null && !x.Character.IsHero && x.WoundedNumber > 0
			select x).ToList())
		{
			if (num2 <= 0)
			{
				break;
			}
			int num3 = Math.Min(num2, item.WoundedNumber);
			memberRoster.AddToCounts(item.Character, 0, insertAtFront: false, -num3);
			num2 -= num3;
		}
		Intrigue.Gold(-val * num);
		Ledger.Note(val + " wounded men tended", 1);
		Intrigue.Popup(MaesterName(Settlement.CurrentSettlement), "He goes through your wounded with two acolytes and a basket of bandages, saying little.\n\n(" + val + " of your men are back on their feet" + ((WoundedMen() <= 0) ? string.Empty : "; he could see to no more today") + ".)");
		Life.I.Refresh("wk_ui_maester");
	}

	internal void MaesterSickness()
	{
		Settlement currentSettlement = Settlement.CurrentSettlement;
		string text;
		if (Cfg.S.Epidemics && PlagueOn(out var name, out var origin, out var _, out var _, out var peaked))
		{
			text = string.Concat("\"", Rewards.Cap(name), ". It came out of ", origin.Name, ", and the ravens bring worse news every week", (!peaked) ? string.Empty : " - though fewer of them now, the gods be good", ".\"");
			if (Sick(currentSettlement))
			{
				text += "\n\n\"It's here. Boil your water, burn your bedding, keep your men out of the alehouses and away from the poor quarter.\"";
				_plagueStance = currentSettlement.StringId + "|careful";
				Ledger.Note("Your men take his advice - less risk while you stay", 1);
			}
			if (PlagueName == "the grey plague")
			{
				text += "\n\n\"Anyone who had greyscale as a child and lived can't take it. The grey-scarred are the only ones who can nurse the dying safely.\"";
			}
		}
		else
		{
			text = "\"The ravens bring the usual: a fever in one village, a flux in some lord's host. Nothing that walks from town to town. Pray it stays so.\"";
		}
		if (_flux > 0)
		{
			text += "\n\n\"Your men have the flux? Clean water, and dig the latrines downstream of your camp. Most men who die of it die of their own filth.\"";
		}
		Hero.MainHero.AddSkillXp(DefaultSkills.Medicine, 50f);
		Intrigue.Popup(MaesterName(currentSettlement), text);
	}

	internal void MaesterStudy()
	{
		Settlement s = Settlement.CurrentSettlement;
		int fee = Fee(300);
		Life.I.Choose("Study with " + MaesterName(s), "He has a little time, and more books than he can read. What would you learn?", new List<Life.LifePick>
		{
			new Life.LifePick("Healing - the links of silver", "Medicine experience", delegate
			{
				Intrigue.Gold(-fee);
				Life.I.Used("study_" + s.StringId);
				Hero.MainHero.AddSkillXp(DefaultSkills.Medicine, 500f);
				Ledger.Note("Medicine experience", 1);
			})
			{
				Can = () => Intrigue.CanPay(fee)
			},
			new Life.LifePick("Ravens, ledgers and law - the links of iron and gold", "Steward and Trade experience", delegate
			{
				Intrigue.Gold(-fee);
				Life.I.Used("study_" + s.StringId);
				Hero.MainHero.AddSkillXp(DefaultSkills.Steward, 400f);
				Hero.MainHero.AddSkillXp(DefaultSkills.Trade, 200f);
				Ledger.Note("Steward and Trade experience", 1);
			})
			{
				Can = () => Intrigue.CanPay(fee)
			},
			new Life.LifePick("History and letters", "Scholarship experience (Banner Kings)", delegate
			{
				Intrigue.Gold(-fee);
				Life.I.Used("study_" + s.StringId);
				try
				{
					SkillObject @object = MBObjectManager.Instance.GetObject<SkillObject>("Scholarship");
					if (@object != null)
					{
						Hero.MainHero.AddSkillXp(@object, 600f);
					}
				}
				catch
				{
				}
				Ledger.Note("Scholarship experience", 1);
			})
			{
				Can = () => Intrigue.CanPay(fee)
			},
			new Life.LifePick("War - the old campaigns, maps and sieges", "Tactics and Engineering experience", delegate
			{
				Intrigue.Gold(-fee);
				Life.I.Used("study_" + s.StringId);
				Hero.MainHero.AddSkillXp(DefaultSkills.Tactics, 300f);
				Hero.MainHero.AddSkillXp(DefaultSkills.Engineering, 300f);
				Ledger.Note("Tactics and Engineering experience", 1);
			})
			{
				Can = () => Intrigue.CanPay(fee)
			},
			new Life.LifePick("Not today", string.Empty, delegate
			{
			})
		});
	}

	internal void MaesterChronicle()
	{
		Settlement currentSettlement = Settlement.CurrentSettlement;
		Life.I.Used("chron_" + currentSettlement.StringId);
		List<World.Tale> list = (from t in World.I.Tales()
			where t.Tone > 0 && string.IsNullOrEmpty(t.Teller)
			orderby t.Day descending
			select t).Take(3).ToList();
		if (list.Count == 0)
		{
			Intrigue.Popup(MaesterName(currentSettlement), "He dips his quill and waits. \"And what,\" he asks kindly, \"have you done?\"\n\n(Nothing of yours is worth a chronicle yet.)");
			return;
		}
		List<World.Tale> list2 = World.I.Tales();
		foreach (World.Tale d2 in list)
		{
			World.Tale tale = list2.FirstOrDefault((World.Tale x) => x.Id == d2.Id);
			if (tale != null)
			{
				tale.Reach += 40.0;
			}
		}
		World.I.SaveTales(list2);
		for (int i = 0; i < Intrigue.I._artifacts.Count; i++)
		{
			if (MBRandom.RandomFloat < 0.5f)
			{
				Intrigue.I.ArtAdd(i, "written of in the chronicle of " + currentSettlement.Name);
			}
		}
		Ledger.Note(string.Concat("Your deeds are set down in the chronicle of ", currentSettlement.Name, " - the stories travel further"), 1);
		Intrigue.Popup(MaesterName(currentSettlement), "He writes for an hour without looking up - " + string.Join("; ", list.Select((World.Tale d) => d.Text)) + ". Then he sands the page and closes the book. \"There. Now it happened.\"");
	}

	internal void MaesterRaven()
	{
		Settlement s = Settlement.CurrentSettlement;
		List<Life.LifePick> list = new List<Life.LifePick>();
		foreach (Hero item in Life.I.Friends().Take(5))
		{
			Hero ff = item;
			list.Add(new Life.LifePick("To " + item.Name, string.Concat("Closer to ", item.Name, " (20 gold)"), delegate
			{
				Intrigue.Gold(-20);
				Life.I.Bond(ff, 1);
				Life.Rel(ff, 2);
				World.Remember(string.Concat(Hero.MainHero.Name, " sent a raven from ", s.Name, " with news and good wishes."), new Hero[1] { ff });
			})
			{
				Can = () => Intrigue.CanPay(20)
			});
		}
		Hero lg = RavenLiege();
		if (lg != null)
		{
			list.Add(new Life.LifePick(string.Concat("To ", lg.Name, ", with news of your service"), "Relation +3 (20 gold)", delegate
			{
				Intrigue.Gold(-20);
				Life.Rel(lg, 3);
				World.Remember(string.Concat(Hero.MainHero.Name, " sent a raven from ", s.Name, " reporting dutifully."), new Hero[1] { lg });
			})
			{
				Can = () => Intrigue.CanPay(20)
			});
		}
		list.Add(new Life.LifePick("Never mind", string.Empty, delegate
		{
		}));
		Life.I.Choose("A raven", MaesterName(s) + " takes down a bird from the rookery and waits for your words.", list);
	}

	internal static string PickPlague()
	{
		CampaignTime.Seasons seasons = CampaignTime.Seasons.Spring;
		try
		{
			seasons = CampaignTime.Now.GetSeasonOfYear;
		}
		catch
		{
		}
		float randomFloat = MBRandom.RandomFloat;
		return seasons switch
		{
			CampaignTime.Seasons.Winter => (randomFloat < 0.45f) ? "the Winter Fever" : ((randomFloat < 0.8f) ? "the Shivers" : ((!(randomFloat < 0.92f)) ? "the grey plague" : "the Great Spring Sickness")), 
			CampaignTime.Seasons.Spring => (randomFloat < 0.55f) ? "the Great Spring Sickness" : ((!(randomFloat < 0.88f)) ? "the grey plague" : "the Shivers"), 
			_ => (randomFloat < 0.6f) ? "the Shivers" : ((!(randomFloat < 0.85f)) ? "the grey plague" : "the Great Spring Sickness"), 
		};
	}

	internal static Settlement PlagueOrigin(string nm)
	{
		List<Settlement> list = Settlement.All.Where((Settlement s) => s.IsTown).ToList();
		if (list.Count == 0)
		{
			return null;
		}
		List<Settlement> list2 = ((nm == "the Winter Fever") ? list.Where((Settlement s) => Regions.Of(s.Culture) == Region.North).ToList() : ((!(nm == "the grey plague")) ? list.Where(delegate(Settlement s)
		{
			try
			{
				return s.HasPort;
			}
			catch
			{
				return false;
			}
		}).ToList() : list.Where(delegate(Settlement s)
		{
			string text = s.Name.ToString();
			return text.IndexOf("Oldtown", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("Pentos", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("Volantis", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("Braavos", StringComparison.OrdinalIgnoreCase) >= 0;
		}).ToList()));
		if (nm == "the Great Spring Sickness")
		{
			list2 = list2.Where((Settlement s) => !Shut(s)).ToList();
		}
		List<Settlement> list3 = ((list2.Count <= 0) ? list : list2);
		return list3[MBRandom.RandomInt(list3.Count)];
	}

	internal static bool Shut(Settlement s)
	{
		if (s == null || s.Culture == null)
		{
			return false;
		}
		Region region = Regions.Of(s.Culture);
		string text = s.Culture.Name.ToString() + " " + s.Culture.StringId;
		return region == Region.Dorne || text.IndexOf("Vale", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("Arryn", StringComparison.OrdinalIgnoreCase) >= 0;
	}

	internal bool PlagueOn(out string name, out Settlement origin, out double start, out double reach, out bool peaked)
	{
		name = null;
		origin = null;
		start = 0.0;
		reach = 0.0;
		peaked = false;
		string[] array = _plague.Split('|');
		if (array.Length < 5)
		{
			return false;
		}
		name = array[0];
		origin = Settlement.Find(array[1]);
		double.TryParse(array[2], NumberStyles.Float, CultureInfo.InvariantCulture, out start);
		double.TryParse(array[3], NumberStyles.Float, CultureInfo.InvariantCulture, out reach);
		peaked = array[4] == "1";
		return origin != null;
	}

	internal bool Sick(Settlement s)
	{
		if (s == null || !PlagueOn(out var name, out var origin, out var _, out var reach, out var _))
		{
			return false;
		}
		Settlement settlement = ((!s.IsVillage || s.Village == null || s.Village.Bound == null) ? s : s.Village.Bound);
		if (name == "the Great Spring Sickness" && Shut(settlement))
		{
			return false;
		}
		return (double)settlement.GetPosition2D.Distance(origin.GetPosition2D) <= reach;
	}

	internal void PlagueDaily()
	{
		if (!Cfg.S.Epidemics)
		{
			return;
		}
		if (!PlagueOn(out var name, out var o, out var start, out var reach, out var peaked))
		{
			if (!(MBRandom.RandomFloat > Cfg.S.EpidemicChancePerDay))
			{
				string text = PickPlague();
				Settlement settlement = PlagueOrigin(text);
				if (settlement != null)
				{
					_plague = text + "|" + settlement.StringId + "|" + CampaignTime.Now.ToDays.ToString(CultureInfo.InvariantCulture) + "|0|0";
					_plagueSeen.Clear();
					Cfg.Log("Epidemic: " + text + " at " + settlement.Name);
					AII.Publish("Sickness in " + settlement.Name, string.Concat(char.ToUpper(text[0]), text.Substring(1), " has broken out in ", settlement.Name, ". The dead are carted out each morning."), new Hero[1] { Hero.MainHero }, settlement, Cfg.S.TaleNotableReach);
					Cfg.Say(string.Concat("Word comes: ", text, " has broken out in ", settlement.Name, ". Keep your company away, or go and help."));
				}
			}
			return;
		}
		double num = CampaignTime.Now.ToDays - start;
		if (!peaked && num >= (double)(Cfg.S.EpidemicDays / 2))
		{
			peaked = true;
		}
		reach = ((!peaked) ? (reach + (double)Cfg.S.EpidemicSpreadPerDay) : (reach - (double)Cfg.S.EpidemicSpreadPerDay));
		if (peaked && reach <= 0.0)
		{
			Cfg.Log("Epidemic over: " + name);
			Cfg.Say(char.ToUpper(name[0]) + name.Substring(1) + " has burned itself out.");
			_plague = string.Empty;
			return;
		}
		_plague = name + "|" + o.StringId + "|" + start.ToString(CultureInfo.InvariantCulture) + "|" + Math.Max(1.0, reach).ToString(CultureInfo.InvariantCulture) + "|" + ((!peaked) ? "0" : "1");
		foreach (Settlement item in Settlement.All.Where((Settlement x) => x.IsTown && x.Town != null && (double)x.GetPosition2D.Distance(o.GetPosition2D) <= reach))
		{
			try
			{
				item.Town.Prosperity = Math.Max(0f, item.Town.Prosperity - Cfg.S.EpidemicProsperityLoss);
			}
			catch
			{
			}
		}
		Settlement settlement2 = MobileParty.MainParty.CurrentSettlement ?? (from x in Settlement.All
			where x.IsTown
			orderby x.GetPosition2D.DistanceSquared(MobileParty.MainParty.GetPosition2D)
			select x).FirstOrDefault();
		if (settlement2 != null && Sick(settlement2) && (MobileParty.MainParty.CurrentSettlement != null || settlement2.GetPosition2D.Distance(MobileParty.MainParty.GetPosition2D) < 15f))
		{
			float num2 = Math.Min(0.8f, (float)Company.I.OfficerSkill("physician") / 400f + ((!Company.I.Has("healer")) ? 0f : 0.2f) + (float)Hero.MainHero.GetSkillValue(DefaultSkills.Medicine) / 600f);
			if (_plagueStance == settlement2.StringId + "|careful")
			{
				num2 = Math.Min(0.9f, num2 + 0.3f);
			}
			if (_plagueStance == settlement2.StringId + "|helping")
			{
				num2 = Math.Max(-0.5f, num2 - 0.5f);
			}
			int num3 = 0;
			TroopRoster memberRoster = MobileParty.MainParty.MemberRoster;
			foreach (TroopRosterElement item2 in (from x in memberRoster.GetTroopRoster()
				where x.Character != null && !x.Character.IsHero
				select x).ToList())
			{
				if (MBRandom.RandomFloat < 0.06f * (1f - num2))
				{
					memberRoster.AddToCounts(item2.Character, -1);
					num3++;
				}
			}
			if (num3 > 0)
			{
				Cfg.Say(string.Concat(num3, " of your men ", (num3 != 1) ? "have" : "has", " died of ", name, " in ", settlement2.Name, ". A physician, a healer's tent or leaving would help."));
			}
			if (!ImmuneToPlague && MBRandom.RandomFloat < 0.03f * (1f - num2) && Life.I.Cool("fever", 72.0))
			{
				Later.Run(delegate
				{
					Life.I.Fever(fromWound: false);
				});
			}
			if (_gsScarred > 0 && PlagueName == "the grey plague")
			{
				num2 = Math.Min(0.9f, num2 + 0.1f);
			}
			if (!_plagueSeen.Contains(settlement2.StringId) || !(MBRandom.RandomFloat < 0.35f) || !Life.I.Cool("plagueEv", 30.0))
			{
				return;
			}
			Life.I.Used("plagueEv");
			Settlement hs = settlement2;
			Later.Run(delegate
			{
				if (Mission.Current == null)
				{
					Intrigue.I.PlagueEvent(hs);
				}
			});
		}
		else
		{
			if (!(MBRandom.RandomFloat < 0.07f) || !Life.I.Cool("plagueNews", 144.0))
			{
				return;
			}
			Life.I.Used("plagueNews");
			Settlement oo = o;
			string nn = name;
			Later.Run(delegate
			{
				if (Mission.Current == null)
				{
					Intrigue.I.PlagueNews(oo, nn);
				}
			});
		}
	}

	internal void PlagueArrive()
	{
		Settlement s = Settlement.CurrentSettlement;
		if (s == null || !s.IsTown || !Sick(s) || _plagueSeen.Contains(s.StringId) || Mission.Current != null)
		{
			return;
		}
		_plagueSeen.Add(s.StringId);
		string name = PlagueName;
		bool enlisted = RotEnlist.IsEnlisted;
		Life.I.Choose("Sickness in " + s.Name, char.ToUpper(name[0]) + name.Substring(1) + " is here. " + Intrigue.Any(Intrigue.PlagueArrivals) + "\n\nWhile you stay, your men may sicken and die.", new List<Life.LifePick>
		{
			new Life.LifePick("Help the sick", "Mercy ++, a deed and a tale - but you may catch it, and your men are more at risk while you stay", delegate
			{
				_plagueStance = s.StringId + "|helping";
				Life.I.TraitPts("Mercy", 20);
				Ported.AddDeeds(1, string.Concat("nursed the sick of ", s.Name, " through ", name));
				World.I.Tell(string.Concat("nursed the sick of ", s.Name, " through ", name), 1, null, s);
				Hero.MainHero.AddSkillXp(DefaultSkills.Medicine, 300f);
				if (!ImmuneToPlague && MBRandom.RandomFloat < 0.35f)
				{
					Later.Run(delegate
					{
						Life.I.Fever(fromWound: false);
					});
				}
			}),
			new Life.LifePick("Give coin to the septs (300 gold)", "Generosity +", delegate
			{
				Hero.MainHero.ChangeHeroGold(-Math.Min(Hero.MainHero.Gold, 300));
				Life.I.TraitPts("Generosity", 15);
			})
			{
				Can = () => Hero.MainHero.Gold >= 300
			},
			new Life.LifePick("Keep away from the poor quarter", "Calculating +. Less risk to your men while you stay", delegate
			{
				_plagueStance = s.StringId + "|careful";
				Life.I.TraitPts("Calculating", 10);
			}),
			new Life.LifePick((!enlisted) ? "Leave at once" : "Keep to your lord's camp", (!enlisted) ? "You ride out now. Calculating +, Valor -" : "Calculating +. Much less risk to your men", delegate
			{
				Life.I.TraitPts("Calculating", 10);
				if (enlisted)
				{
					_plagueStance = s.StringId + "|careful";
					return;
				}
				Life.I.TraitPts("Valor", -5);
				try
				{
					if (PlayerEncounter.Current != null)
					{
						if (PlayerEncounter.InsideSettlement)
						{
							PlayerEncounter.LeaveSettlement();
						}
						PlayerEncounter.Finish();
					}
					if (MobileParty.MainParty.CurrentSettlement != null)
					{
						LeaveSettlementAction.ApplyForParty(MobileParty.MainParty);
					}
				}
				catch (Exception ex)
				{
					Cfg.Log("plague leave: " + ex.Message);
				}
			})
		});
	}

	internal string PlagueNotes(string id)
	{
		if (!Cfg.S.Epidemics || _plague.Length == 0)
		{
			return null;
		}
		Hero hero = Radiant.RH(id);
		Settlement settlement = ((hero == null) ? null : (hero.CurrentSettlement ?? hero.HomeSettlement));
		return (settlement == null || !Sick(settlement)) ? null : string.Concat(char.ToUpper(PlagueName[0]), PlagueName.Substring(1), " is in ", settlement.Name, "; people are dying of it.");
	}
}
