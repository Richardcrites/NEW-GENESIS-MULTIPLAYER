using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Party.PartyComponents;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace WesterosKings;

public class World : Ported
{
	internal class Tale
	{
		public string Id;

		public string Origin;

		public string Title;

		public string Text;

		public string Teller;

		public int Tone;

		public double Day;

		public double Reach;

		public double Cap = 250.0;

		public bool Newsed;
	}

	internal List<string> _roadLog = new List<string>();

	internal CampaignTime _lastRoadSync = CampaignTime.Zero;

	internal List<string> _tales = new List<string>();

	internal string _nemesisId = string.Empty;

	internal double _nemesisNext;

	internal double _lastTale;

	internal bool _reckoning;

	internal List<string> _schemes = new List<string>();

	internal static readonly string[] Legend = new string[10] { "white hart", "snow bear", "made a knight", "knighted", "cured of greyscale", "own hand", "hero of", "Sword of the Morning", "Kingsguard", "Dawn" };

	internal static readonly string[] Notable = new string[13]
	{
		"won the tourney", "won a battle against", "killed a bear", "great boar", "faced down", "shamed a fleeing lord", "slew", "killed", "rid ", "exposed",
		"beaten in battle", "own finger", "hrakkar"
	};

	internal string _deathBout = string.Empty;

	public override string Name => "world";

	public static World I => WkBehavior.Get<World>();

	internal static World Me => (Campaign.Current == null) ? null : I;

	internal Hero Nemesis
	{
		get
		{
			Hero hero = Radiant.RH(_nemesisId);
			return (hero == null || !hero.IsAlive) ? null : hero;
		}
	}

	public override void Daily()
	{
		WorldDaily();
	}

	public override void Register()
	{
		CampaignEvents.MapEventEnded.AddNonSerializedListener(this, delegate(MapEvent me)
		{
			try
			{
				BattleTale(me);
			}
			catch (Exception ex)
			{
				Cfg.Log("battle tale: " + ex.Message);
			}
		});
		CampaignEvents.TournamentFinished.AddNonSerializedListener(this, delegate(CharacterObject winner, MBReadOnlyList<CharacterObject> parts, Town town, ItemObject prize)
		{
			if (winner == CharacterObject.PlayerCharacter)
			{
				try
				{
					Tell("won the tourney at " + ((town == null) ? "a town" : town.Name.ToString()), 1, null, town?.Settlement);
				}
				catch
				{
				}
			}
		});
		CampaignEvents.SettlementEntered.AddNonSerializedListener(this, delegate(MobileParty p, Settlement s, Hero h)
		{
			if (p == MobileParty.MainParty)
			{
				Later.Run(WkBehavior.RefreshNotes);
			}
		});
	}

	private void BattleTale(MapEvent me)
	{
		if (me == null || !me.IsPlayerMapEvent || !me.HasWinner || !Ported.NotHunt(me))
		{
			return;
		}
		Settlement settlement = HereOrNearest();
		if (me.WinningSide != me.PlayerSide)
		{
			Tell("was beaten in battle" + ((settlement == null) ? string.Empty : (" near " + settlement.Name)), -1);
			return;
		}
		MapEventSide mapEventSide = me.GetMapEventSide((me.PlayerSide != BattleSideEnum.Attacker) ? BattleSideEnum.Attacker : BattleSideEnum.Defender);
		if (mapEventSide != null)
		{
			int num = mapEventSide.Parties.Where((MapEventParty p) => p != null && p.Party != null).Sum((MapEventParty p) => p.Party.MemberRoster.TotalManCount);
			Hero hero = mapEventSide.Parties.Select((MapEventParty p) => (p == null || p.Party == null) ? null : p.Party.LeaderHero).FirstOrDefault((Hero x) => x != null);
			if ((hero != null && hero.IsLord) || num >= Cfg.S.TaleBattleMin)
			{
				Tell("won a battle against " + ((hero == null) ? (num + " men") : hero.Name.ToString()) + ((settlement == null) ? string.Empty : (" near " + settlement.Name)), 1);
			}
		}
	}

	public override string Notes(Hero h)
	{
		string text = ((!Story.I.St.Set) ? null : Story.I.PublicLine());
		string text2 = ((Company.I == null) ? null : string.Join(" ", Company.I.CompanyStory(Hero.MainHero.Name.ToString())));
		return Ported.Join(WorldNotes(h.StringId), (!Cfg.S.RoadMemoriesToAIInfluence) ? null : RoadKnowledge(h.StringId), (h == Follow.I.Knight || h == Squire.I.Mentor) ? null : text, text2);
	}

	public override IEnumerable<Hero> Subjects()
	{
		return Nearby.Heroes().Concat(from x in RoadHeroIds().Select(W.H)
			where x?.IsAlive ?? false
			select x);
	}

	public override object SaveState()
	{
		WorldState worldState = new WorldState();
		worldState._tales = _tales;
		worldState._nemesisId = _nemesisId;
		worldState._nemesisNext = _nemesisNext;
		worldState._lastTale = _lastTale;
		worldState._reckoning = _reckoning;
		worldState._schemes = _schemes;
		worldState._roadLog = _roadLog;
		return worldState;
	}

	public override void LoadState(string json)
	{
		if (!string.IsNullOrEmpty(json))
		{
			WorldState worldState = WkSystem.FromJson<WorldState>(json);
			_tales = worldState._tales ?? new List<string>();
			_nemesisId = worldState._nemesisId ?? string.Empty;
			_nemesisNext = worldState._nemesisNext;
			_lastTale = worldState._lastTale;
			_reckoning = worldState._reckoning;
			_schemes = worldState._schemes ?? new List<string>();
			_roadLog = worldState._roadLog ?? new List<string>();
		}
	}

	internal static List<Hero> WithYou()
	{
		List<Hero> list = new List<Hero>();
		try
		{
			if (RotEnlist.IsEnlisted && RotEnlist.EnlistedHero != null)
			{
				list.Add(RotEnlist.EnlistedHero);
			}
			MobileParty mainParty = MobileParty.MainParty;
			if (mainParty != null)
			{
				foreach (TroopRosterElement item in mainParty.MemberRoster.GetTroopRoster())
				{
					if (item.Character != null && item.Character.IsHero && item.Character.HeroObject != Hero.MainHero && item.Character.HeroObject != null && item.Character.HeroObject.IsAlive)
					{
						list.Add(item.Character.HeroObject);
					}
				}
			}
		}
		catch
		{
		}
		return list.Distinct().ToList();
	}

	public static void Remember(string text, IEnumerable<Hero> who = null)
	{
		World me = Me;
		if (me == null || !Cfg.S.RoadMemoriesToAIInfluence || string.IsNullOrEmpty(text))
		{
			return;
		}
		List<string> list = (from h in who ?? WithYou()
			where h != null && h != Hero.MainHero
			select h.StringId).Distinct().ToList();
		if (list.Count == 0)
		{
			return;
		}
		string text2;
		try
		{
			text2 = CampaignTime.Now.ToString();
		}
		catch
		{
			text2 = string.Empty;
		}
		I._roadLog.Add(string.Join(",", list) + "|" + text2 + "|" + text.Replace("|", "/"));
		while (I._roadLog.Count > Cfg.S.RoadMemoriesKept)
		{
			I._roadLog.RemoveAt(0);
		}
		Cfg.Log("Road memory (" + list.Count + "): " + text);
		if (!(I._lastRoadSync.ElapsedHoursUntilNow >= 1f) && !(I._lastRoadSync == CampaignTime.Zero))
		{
			return;
		}
		I._lastRoadSync = CampaignTime.Now;
		try
		{
			Ported.SyncAIInfluence();
		}
		catch (Exception ex)
		{
			Cfg.Log("road memory sync: " + ex.Message);
		}
	}

	internal IEnumerable<string> RoadHeroIds()
	{
		foreach (string e in _roadLog)
		{
			int i = e.IndexOf('|');
			if (i > 0)
			{
				string[] array = e.Substring(0, i).Split(',');
				for (int j = 0; j < array.Length; j++)
				{
					yield return array[j];
				}
			}
		}
	}

	internal string RoadKnowledge(string heroId)
	{
		List<string[]> list = (from e in _roadLog
			select e.Split(new char[1] { '|' }, 3) into p
			where p.Length == 3 && p[0].Split(',').Contains(heroId)
			select p).ToList();
		if (list.Count == 0)
		{
			return null;
		}
		list = list.Skip(Math.Max(0, list.Count - Cfg.S.RoadMemoriesPerPerson)).ToList();
		string text = Hero.MainHero.Name.ToString();
		return "Recent days on the road that you shared with " + text + " (you remember them and may bring them up naturally, most recent last):\n" + string.Join("\n", list.Select((string[] p) => "- " + ((p[1].Length <= 0) ? string.Empty : (p[1] + ": ")) + p[2]));
	}

	internal string RoadPublicLine()
	{
		if (_roadLog.Count == 0)
		{
			return null;
		}
		string[] array = _roadLog[_roadLog.Count - 1].Split(new char[1] { '|' }, 3);
		return (array.Length != 3) ? null : ("Lately: " + array[2]);
	}

	internal static string Esc(string s)
	{
		return (s ?? string.Empty).Replace("|", "/");
	}

	internal List<Tale> Tales()
	{
		List<Tale> list = new List<Tale>();
		foreach (string tale in _tales)
		{
			string[] array = tale.Split(new char[1] { '|' }, 9);
			if (array.Length >= 9)
			{
				int.TryParse(array[1], out var result);
				double.TryParse(array[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var result2);
				double.TryParse(array[4], NumberStyles.Float, CultureInfo.InvariantCulture, out var result3);
				string[] array2 = array[7].Split(':');
				double result4;
				if (array2.Length > 1)
				{
					double.TryParse(array2[1], NumberStyles.Float, CultureInfo.InvariantCulture, out result4);
				}
				else
				{
					result4 = FameOf(array[8]);
					result3 = Math.Min(result3, result4);
				}
				list.Add(new Tale
				{
					Id = array[0],
					Tone = result,
					Origin = array[2],
					Day = result2,
					Reach = result3,
					Title = array[5],
					Teller = array[6],
					Newsed = (array2[0] == "1"),
					Cap = result4,
					Text = array[8]
				});
			}
		}
		return list;
	}

	internal void SaveTales(List<Tale> l)
	{
		_tales = (from t in l.OrderByDescending((Tale t) => t.Day).Take(Cfg.S.TalesKept)
			select t.Id + "|" + t.Tone + "|" + t.Origin + "|" + t.Day.ToString(CultureInfo.InvariantCulture) + "|" + t.Reach.ToString(CultureInfo.InvariantCulture) + "|" + Esc(t.Title) + "|" + Esc(t.Teller) + "|" + ((!t.Newsed) ? "0" : "1") + ":" + ((int)t.Cap).ToString(CultureInfo.InvariantCulture) + "|" + Esc(t.Text)).ToList();
	}

	internal static Settlement Here()
	{
		return HereOrNearest();
	}

	internal static Settlement HereOrNearest()
	{
		Settlement settlement = Settlement.CurrentSettlement ?? ((MobileParty.MainParty == null) ? null : MobileParty.MainParty.CurrentSettlement);
		if (settlement != null)
		{
			return (!settlement.IsVillage || settlement.Village == null || settlement.Village.Bound == null) ? settlement : settlement.Village.Bound;
		}
		Vec2 pos = MobileParty.MainParty.GetPosition2D;
		return (from x in Settlement.All
			where x.IsTown || x.IsCastle
			orderby x.GetPosition2D.DistanceSquared(pos)
			select x).FirstOrDefault();
	}

	internal static double FameOf(string what)
	{
		string w = what ?? string.Empty;
		Func<string, bool> predicate = (string k) => w.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0;
		return Legend.Any(predicate) ? Cfg.S.TaleLegendReach : ((!Notable.Any(predicate)) ? Cfg.S.TaleLocalReach : Cfg.S.TaleNotableReach);
	}

	internal static double TaleDist(Settlement from, Settlement to)
	{
		if (from == null || to == null)
		{
			return double.MaxValue;
		}
		if (from == to)
		{
			return 0.0;
		}
		double num = from.GetPosition2D.Distance(to.GetPosition2D);
		Region region = Regions.Of(from.Culture);
		Region region2 = Regions.Of(to.Culture);
		if (region == Region.Other != (region2 == Region.Other))
		{
			return num * (double)Cfg.S.TaleSeaBarrier;
		}
		if (region == Region.North != (region2 == Region.North))
		{
			return num * (double)Cfg.S.TaleNeckBarrier;
		}
		if (from.Culture != to.Culture)
		{
			return num * (double)Cfg.S.TaleCultureBarrier;
		}
		return num;
	}

	internal static bool Heard(Hero h, Tale t, Settlement where)
	{
		Settlement settlement = Settlement.Find(t.Origin);
		if (settlement == null || where == null)
		{
			return false;
		}
		double num = TaleDist(settlement, where);
		if (num > t.Reach)
		{
			return false;
		}
		if (settlement == where)
		{
			return true;
		}
		double num2 = 1.0 - 0.75 * (num / Math.Max(1.0, t.Reach));
		if (!h.IsLord)
		{
			num2 *= 0.75;
		}
		int num3 = Math.Abs((h.StringId + t.Id).GetHashCode()) % 100;
		return (double)num3 < num2 * 100.0;
	}

	internal void Tell(string what, int tone, string teller = null, Settlement at = null, double cap = 0.0)
	{
		if (!Cfg.S.WorldReacts || string.IsNullOrWhiteSpace(what) || (teller == null && Radiant.Now - _lastTale < 6.0))
		{
			return;
		}
		if (teller == null)
		{
			_lastTale = Radiant.Now;
		}
		at = at ?? HereOrNearest();
		if (at == null)
		{
			return;
		}
		List<Tale> list = Tales();
		what = what.Trim();
		if (what.StartsWith("they "))
		{
			what = what.Substring(5);
		}
		Tale tale = new Tale();
		tale.Id = "t" + MBRandom.RandomInt(1000000);
		tale.Tone = Math.Sign(tone);
		tale.Origin = at.StringId;
		tale.Day = CampaignTime.Now.ToDays;
		tale.Reach = 0.0;
		tale.Text = what.TrimEnd('.');
		tale.Teller = teller ?? string.Empty;
		tale.Cap = Math.Min(Cfg.S.TaleMaxReach, (!(cap > 0.0)) ? FameOf(what) : cap);
		Tale tale2 = tale;
		tale2.Title = SongTitle(tale2);
		list.Add(tale2);
		SaveTales(list);
		Cfg.Log(string.Concat("Tale (", (tale2.Tone > 0) ? "+" : ((tale2.Tone >= 0) ? "~" : "-"), ") at ", at.Name, ": ", tale2.Title, " - ", tale2.Text, (tale2.Teller.Length <= 0) ? string.Empty : (" [told by " + tale2.Teller + "]")));
		if (tale2.Tone < 0)
		{
			NemesisRises();
		}
		if (tale2.Tone <= 0 || teller != null)
		{
			return;
		}
		try
		{
			Intrigue.I.ArtifactsWitness(tale2.Text);
		}
		catch
		{
		}
	}

	internal string SongTitle(Tale t)
	{
		Hero mainHero = Hero.MainHero;
		string text = mainHero.FirstName.ToString();
		string text2 = t.Text.ToLowerInvariant();
		Settlement settlement = Settlement.Find(t.Origin);
		string text3 = ((settlement == null) ? "the Road" : settlement.Name.ToString());
		if (t.Tone < 0)
		{
			string[] array = new string[5]
			{
				"The Knight Who Ran",
				text + " and the Empty Cup",
				"The Bold " + text + " (Who Wasn't)",
				"A Fool at " + text3,
				text + " Goes Home Bloody"
			};
			if (text2.Contains("bout") || text2.Contains("beat"))
			{
				return text + " in the Dirt";
			}
			if (text2.Contains("drink"))
			{
				return text + " and the Empty Cup";
			}
			return array[MBRandom.RandomInt(array.Length)];
		}
		if (text2.Contains("tourn") || text2.Contains("lists"))
		{
			return "The Champion of " + text3;
		}
		if (text2.Contains("outlaw") || text2.Contains("bandit") || text2.Contains("broken men"))
		{
			return text + " and the Broken Men";
		}
		if (text2.Contains("thief"))
		{
			return "The Thief of " + text3;
		}
		if (text2.Contains("fire"))
		{
			return "The Night " + text3 + " Burned";
		}
		if (text2.Contains("birth") || text2.Contains("child"))
		{
			return "The Roadside Child";
		}
		if (text2.Contains("bout") || text2.Contains("challenge"))
		{
			return "The Challenge at " + text3;
		}
		if (text2.Contains("knight"))
		{
			return "How " + text + " Won His Spurs";
		}
		string[] array2 = new string[4]
		{
			"The Ballad of " + text,
			text + " of " + text3,
			"A Song for " + text,
			"The " + text3 + " Road"
		};
		return array2[MBRandom.RandomInt(array2.Length)];
	}

	internal void WorldDaily()
	{
		if (!Cfg.S.WorldReacts)
		{
			return;
		}
		List<Tale> list = Tales();
		bool flag = false;
		foreach (Tale item in list)
		{
			double num = Math.Min(Cfg.S.TaleMaxReach, item.Cap);
			if (item.Reach >= num)
			{
				continue;
			}
			double num2 = CampaignTime.Now.ToDays - item.Day;
			if (num2 > (double)Cfg.S.TaleLifeDays)
			{
				continue;
			}
			double reach = item.Reach;
			item.Reach = Math.Min(num, item.Reach + (double)(Cfg.S.TaleSpreadPerDay * (1f + Company.I.TaleSpeedBonus)));
			flag = true;
			if (item.Tone > 0 && reach < 120.0 && item.Reach >= 120.0)
			{
				try
				{
					GainRenownAction.Apply(Hero.MainHero, 2f, doNotNotify: true);
				}
				catch
				{
				}
			}
			Settlement settlement = Settlement.Find(item.Origin);
			if (item.Newsed || !(item.Reach >= num * 0.8) || settlement == null)
			{
				continue;
			}
			item.Newsed = true;
			AII.Regional(settlement, item.Reach, (item.Tone < 0) ? string.Concat("They're singing \"", item.Title, "\" in the taverns hereabouts - about ", Hero.MainHero.Name, ", who ", item.Text, ".") : string.Concat("\"", item.Title, "\" is being sung hereabouts: ", Hero.MainHero.Name, " ", item.Text, "."));
			if (item.Tone > 0 && num >= (double)Cfg.S.TaleLegendReach)
			{
				try
				{
					GainRenownAction.Apply(Hero.MainHero, 4f, doNotNotify: true);
				}
				catch
				{
				}
			}
		}
		if (flag)
		{
			SaveTales(list);
		}
		try
		{
			NemesisDaily();
		}
		catch (Exception ex)
		{
			Cfg.Log("nemesis: " + ex);
		}
	}

	internal IEnumerable<Tale> TalesAt(Settlement s)
	{
		if (s == null)
		{
			return Enumerable.Empty<Tale>();
		}
		Vec2 getPosition2D = s.GetPosition2D;
		return Tales().Where(delegate(Tale t)
		{
			Settlement settlement = Settlement.Find(t.Origin);
			return settlement != null && TaleDist(settlement, s) <= t.Reach;
		});
	}

	internal static string Grown(Tale t)
	{
		double num = CampaignTime.Now.ToDays - t.Day;
		if (num < 4.0)
		{
			return string.Empty;
		}
		if (t.Tone > 0)
		{
			return (!(num > 15.0)) ? " (it's grown in the telling)" : " (by now the story has the odds at a hundred to one)";
		}
		if (t.Tone < 0)
		{
			return (!(num > 15.0)) ? " (it's got worse with every telling)" : " (by now they say it was worse than that)";
		}
		return string.Empty;
	}

	internal string WorldNotes(string id)
	{
		if (!Cfg.S.WorldReacts)
		{
			return null;
		}
		Hero h = Radiant.RH(id);
		Hero mainHero = Hero.MainHero;
		if (h == null || h == mainHero)
		{
			return null;
		}
		Settlement where = h.CurrentSettlement ?? ((h.PartyBelongedTo == null) ? null : h.PartyBelongedTo.CurrentSettlement) ?? h.HomeSettlement;
		List<Tale> list = (from t in TalesAt(@where)
			where Heard(h, t, @where)
			orderby t.Reach descending
			select t).Take(3).ToList();
		List<string> list2 = new List<string>();
		foreach (Tale item in list)
		{
			list2.Add(string.Concat((item.Tone <= 0) ? ((item.Tone >= 0) ? "People say that " : ("There's a mocking song going round, \"" + item.Title + "\": that ")) : ("Folk hereabouts sing \"" + item.Title + "\": that "), mainHero.Name, " ", item.Text, Grown(item), ".", (item.Teller.Length <= 0 || !(item.Teller != h.Name.ToString())) ? string.Empty : (" (It's " + item.Teller + " who tells it.)")));
		}
		Hero nemesis = Nemesis;
		if (nemesis != null && h != nemesis && _schemes.Any((string x) => x.StartsWith(id + "|")))
		{
			list2.Add(string.Concat(nemesis.Name, " has been talking to you about ", mainHero.Name, ": ", _schemes.Last((string x) => x.StartsWith(id + "|")).Split(new char[1] { '|' }, 2)[1], "."));
		}
		if (nemesis != null && h == nemesis && _schemes.Count > 0)
		{
			list2.Add(string.Concat("You've been working against ", mainHero.Name, " - spreading stories, turning lords against them. You mean to see them brought low."));
		}
		return (list2.Count <= 0) ? null : string.Join(" ", list2);
	}

	internal void SongEvent()
	{
		Settlement s = Settlement.CurrentSettlement;
		if (s == null || !s.IsTown)
		{
			return;
		}
		Tale t = (from _ in TalesAt(s)
			orderby MBRandom.RandomFloat
			select _).FirstOrDefault();
		if (t == null)
		{
			return;
		}
		Life.I.Used("song_" + s.StringId);
		Hero singer = (from a in People.I.Acquaintances()
			where a.Item2 == "singer" && a.Item1.CurrentSettlement == s
			select a.Item1).FirstOrDefault();
		if (singer == null && Cfg.S.PeopleOfTheRoad)
		{
			singer = People.I.MakePerson(People.Arches.First((Arche a) => a.Key == "singer"), s, "they heard him sing \"" + t.Title + "\" about them in a tavern in " + s.Name);
		}
		Hero me = Hero.MainHero;
		string text = "In the tavern a singer strikes up \"" + t.Title + "\" - about you: that you " + t.Text + Grown(t) + ".";
		List<Life.LifePick> list2;
		if (t.Tone >= 0)
		{
			List<Life.LifePick> list = new List<Life.LifePick>();
			list.Add(new Life.LifePick("Raise your cup and say nothing", "Honor +, renown", delegate
			{
				Life.I.TraitPts("Honor", 5);
				try
				{
					GainRenownAction.Apply(me, 1f);
				}
				catch
				{
				}
				if (singer != null)
				{
					Life.I.Bond(singer, 1);
				}
			}));
			list.Add(new Life.LifePick("Tell him how it really happened", "Honor ++ - the song changes", delegate
			{
				Life.I.TraitPts("Honor", 15);
				if (singer != null)
				{
					Life.I.Bond(singer, 2);
					Life.Rel(singer, 3);
				}
			}));
			list.Add(new Life.LifePick("Pay him to sing it louder (25 gold)", "Calculating -, the tale spreads faster", delegate
			{
				me.ChangeHeroGold(-25);
				Life.I.TraitPts("Calculating", -5);
				List<Tale> list4 = Tales();
				Tale tale2 = list4.FirstOrDefault((Tale y) => y.Id == t.Id);
				if (tale2 != null)
				{
					tale2.Reach += 60.0;
					SaveTales(list4);
				}
				if (singer != null)
				{
					Life.I.Bond(singer, 1);
				}
			}));
			list2 = list;
		}
		else
		{
			List<Life.LifePick> list = new List<Life.LifePick>();
			list.Add(new Life.LifePick("Laugh along", "Stress -, Calculating +, the sting goes out of it", delegate
			{
				Life.I.Stress(-5);
				Life.I.TraitPts("Calculating", 10);
				if (singer != null)
				{
					Life.I.Bond(singer, 1);
				}
			}));
			list.Add(new Life.LifePick("Make him stop", "Valor +, Mercy -", delegate
			{
				Life.I.TraitPts("Valor", 10);
				Life.I.TraitPts("Mercy", -10);
				if (singer != null)
				{
					Life.I.Bond(singer, -2);
					Life.Rel(singer, -5);
				}
			}));
			list.Add(new Life.LifePick("Pay him to sing something else (30 gold)", "Generosity +", delegate
			{
				me.ChangeHeroGold(-30);
				Life.I.TraitPts("Generosity", 5);
				List<Tale> list3 = Tales();
				Tale tale = list3.FirstOrDefault((Tale y) => y.Id == t.Id);
				if (tale != null)
				{
					tale.Reach = Math.Max(0.0, tale.Reach - 80.0);
					SaveTales(list3);
				}
			}));
			list.Add(new Life.LifePick("Walk out", "Stress +", delegate
			{
				Life.I.Stress(8);
			}));
			list2 = list;
		}
		List<Life.LifePick> picks = list2;
		if (singer != null)
		{
			Life.I.StageOrChoose("song", singer, "tavern", string.Concat("You are singing \"", t.Title, "\" in the tavern - a ", (t.Tone < 0) ? "mocking song about " : "song in praise of ", me.Name, ", who ", t.Text, ". Then you realise they're in the room. Play it as yourself."), "A song", text, picks);
		}
		else
		{
			Life.I.Choose("A song", text, picks);
		}
	}

	internal void NemesisDaily()
	{
		if (!Cfg.S.NemesisArc)
		{
			return;
		}
		Hero i = Nemesis;
		if (i == null)
		{
			_nemesisId = string.Empty;
			Hero c = (from h in Life.I.Rivals()
				where h.GetRelationWithPlayer() <= -20f && !h.IsChild
				orderby h.GetRelationWithPlayer()
				select h).FirstOrDefault();
			if (c != null)
			{
				_nemesisId = c.StringId;
				_nemesisNext = Radiant.Now + (double)(24 * MBRandom.RandomInt(3, 7));
				_reckoning = false;
				_schemes.Clear();
				Cfg.Log("Nemesis: " + c.Name);
				Later.Run(delegate
				{
					Pace.Inquiry(new InquiryData("A nemesis", string.Concat("There's no more pretending: ", c.Name, " hates you, and you him. He'll work against you now in every way he can."), isAffirmativeOptionShown: true, isNegativeOptionShown: false, "So be it", null, null, null, string.Empty), pause: true);
				});
				Remember(string.Concat(c.Name, " has become ", Hero.MainHero.Name, "'s nemesis."), new Hero[1] { c });
			}
		}
		else
		{
			if (i.IsPrisoner || Radiant.Now < _nemesisNext)
			{
				return;
			}
			_nemesisNext = Radiant.Now + (double)(24 * MBRandom.RandomInt(Cfg.S.NemesisEveryDaysMin, Cfg.S.NemesisEveryDaysMax + 1));
			if (!_reckoning && i.GetRelationWithPlayer() <= (float)Cfg.S.NemesisReckoningAt)
			{
				_reckoning = true;
				Later.Run(delegate
				{
					Reckoning(i);
				});
				return;
			}
			List<Action> list = new List<Action>();
			list.Add(delegate
			{
				NemesisSlander(i);
			});
			list.Add(delegate
			{
				NemesisTurnsLord(i);
			});
			List<Action> list2 = list;
			if (Cfg.S.NemesisAmbush && Settlement.CurrentSettlement == null && !RotEnlist.IsEnlisted)
			{
				list2.Add(delegate
				{
					NemesisBlades(i);
				});
			}
			if (Drills.Available && Settlement.CurrentSettlement == null && Drills.CanStart() == null)
			{
				list2.Add(delegate
				{
					NemesisChallenge(i);
				});
			}
			list2[MBRandom.RandomInt(list2.Count)]();
		}
	}

	internal void NemesisRises()
	{
		Hero nemesis = Nemesis;
		if (nemesis == null)
		{
			return;
		}
		try
		{
			if (nemesis.Clan != null)
			{
				GainRenownAction.Apply(nemesis, 3f, doNotNotify: true);
			}
			else
			{
				nemesis.ChangeHeroGold(200);
			}
		}
		catch
		{
		}
		Life.Rel(nemesis, -3);
	}

	internal void NemesisSlander(Hero n)
	{
		Tale tale = (from t in Tales()
			where t.Tone > 0
			orderby t.Day descending
			select t).FirstOrDefault();
		string text = ((tale == null) ? "is a coward and a liar, and no true knight" : string.Concat("only ", tale.Text, " because others did the work and ", Hero.MainHero.FirstName, " took the credit"));
		Tell(text, -1, n.Name.ToString(), n.CurrentSettlement ?? ((n.PartyBelongedTo == null) ? null : n.PartyBelongedTo.CurrentSettlement) ?? n.HomeSettlement);
		_schemes.Add(string.Concat(n.StringId, "|spreading the story that ", Hero.MainHero.Name, " ", text));
		Cfg.Say(string.Concat("Word reaches you: ", n.Name, " is telling a story about you in the taverns."));
	}

	internal void NemesisTurnsLord(Hero n)
	{
		Hero hero = (from h in Hero.AllAliveHeroes
			where h.IsLord && h != n && h != Hero.MainHero && h.GetRelationWithPlayer() >= 0f && h.Clan != Clan.PlayerClan && (n.MapFaction == null || h.MapFaction == n.MapFaction || h.CurrentSettlement == n.CurrentSettlement)
			select h into _
			orderby MBRandom.RandomFloat
			select _).FirstOrDefault();
		if (hero == null)
		{
			NemesisSlander(n);
			return;
		}
		string[] array = new string[4] { "is not to be trusted with a lord's secrets", "has designs on your lands", "mocks you behind your back at every feast", "takes coin from your enemies" };
		string text = array[MBRandom.RandomInt(array.Length)];
		Life.Rel(hero, -Cfg.S.NemesisPoison);
		_schemes.Add(string.Concat(hero.StringId, "|", n.Name, " told you that ", Hero.MainHero.Name, " ", text));
		while (_schemes.Count > 20)
		{
			_schemes.RemoveAt(0);
		}
		Cfg.Log(string.Concat("Nemesis ", n.Name, " poisons ", hero.Name, " against you: ", text));
		Cfg.Say(string.Concat("You hear ", n.Name, " has had ", hero.Name, "'s ear."));
	}

	internal void NemesisBlades(Hero n)
	{
		try
		{
			Settlement settlement = HereOrNearest();
			Clan clan = Clan.BanditFactions.FirstOrDefault((Clan c) => c.StringId.Contains("looter")) ?? Clan.BanditFactions.FirstOrDefault();
			if (settlement == null || clan == null)
			{
				return;
			}
			Vec2 pos = MobileParty.MainParty.GetPosition2D + new Vec2(MBRandom.RandomFloat * 6f - 3f, MBRandom.RandomFloat * 6f - 3f);
			Hideout hideout = (from h in Hideout.All
				where h != null && h.Settlement != null
				orderby h.Settlement.GetPosition2D.DistanceSquared(pos)
				select h).FirstOrDefault();
			string stringId = "wk_blades_" + MBRandom.RandomInt(1000000);
			MobileParty band = ((hideout == null) ? BanditPartyComponent.CreateLooterParty(stringId, clan, settlement, isBossParty: false, clan.DefaultPartyTemplate, new CampaignVec2(pos, isOnLand: true)) : BanditPartyComponent.CreateBanditParty(stringId, clan, hideout, isBossParty: false, clan.DefaultPartyTemplate, new CampaignVec2(pos, isOnLand: true)));
			if (band != null)
			{
				int num = Math.Max(10, (int)((float)MobileParty.MainParty.MemberRoster.TotalManCount * Cfg.S.NemesisBladesSize));
				CharacterObject basicTroop = clan.BasicTroop;
				int num2 = 0;
				while (band.MemberRoster.TotalManCount < num && basicTroop != null && num2++ < 300)
				{
					band.MemberRoster.AddToCounts(basicTroop, 1);
				}
				band.Party.SetCustomName(new TextObject(string.Concat("{=!}", n.Name, "'s Hired Blades")));
				band.SetMoveEngageParty(MobileParty.MainParty, MobileParty.NavigationType.Default);
				try
				{
					band.Ai.SetDoNotMakeNewDecisions(doNotMakeNewDecisions: true);
				}
				catch
				{
				}
				_schemes.Add(n.StringId + "|hiring blades to hunt " + Hero.MainHero.Name);
				Cfg.Log(string.Concat("Nemesis ", n.Name, " sends ", band.MemberRoster.TotalManCount, " hired blades."));
				Later.Run(delegate
				{
					Pace.Inquiry(new InquiryData("Riders on your trail", string.Concat("Your scouts have seen riders shadowing the column - ", band.MemberRoster.TotalManCount, " of them. A man you paid for news swears they're ", n.Name, "'s hired blades."), isAffirmativeOptionShown: true, isNegativeOptionShown: false, "Ready the men", null, null, null, string.Empty), pause: true);
				});
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("nemesis blades: " + ex.Message);
		}
	}

	internal void NemesisChallenge(Hero n)
	{
		Later.Run(delegate
		{
			Pace.Inquiry(new InquiryData("Your nemesis", string.Concat(n.Name, " rides up before your column and calls you out in front of everyone."), isAffirmativeOptionShown: true, isNegativeOptionShown: true, "Face him", "Refuse", delegate
			{
				Life.I.OfferBoutWith(n, string.Concat("You hate ", Hero.MainHero.Name, " and you've ridden out to humiliate them in front of their own men. Call them out; fight to the yield. Say what you think of them."));
			}, delegate
			{
				Tell(string.Concat("refused to face ", n.Name, " when he called them out"), -1);
				Life.I.Stress(8);
				Life.I.TraitPts("Valor", -10);
			}, string.Empty), pause: true);
		});
	}

	internal void Reckoning(Hero n)
	{
		List<Life.LifePick> list = new List<Life.LifePick>();
		if (Drills.Available)
		{
			list.Add(new Life.LifePick("Face him - to the death", "Valor ++, one of you won't ride away", delegate
			{
				Life.I.TraitPts("Valor", 20);
				_deathBout = n.StringId;
				Life.I.OfferBoutWith(n, string.Concat("This is the end between you and ", Hero.MainHero.Name, ". You've come to kill them, or die. Say what it all comes down to."));
			}));
		}
		list.Add(new Life.LifePick("Offer him peace", "Charm check, Mercy +", delegate
		{
			Life.I.TraitPts("Mercy", 15);
			if (Hero.MainHero.GetSkillValue(DefaultSkills.Charm) + MBRandom.RandomInt(100) > 110 + n.GetTraitLevel(DefaultTraits.Calculating) * 10)
			{
				EndNemesis(n, string.Concat("made peace with ", n.Name, ", after everything"), 1);
				Life.Rel(n, 40);
				Life.I._bonds[n.StringId] = 0;
			}
			else
			{
				Cfg.Say(string.Concat(n.Name, " spits at your feet."));
				Life.I.Stress(10);
				_reckoning = false;
			}
		}));
		list.Add(new Life.LifePick("Walk away", "It isn't over", delegate
		{
			Life.I.Stress(10);
			_reckoning = false;
		}));
		Life.I.Choose("The reckoning", string.Concat("It has come to this. ", n.Name, " and you can't both go on."), list);
	}

	internal void NemesisBoutOver(Hero c, bool won)
	{
		if (Nemesis == null || c != Nemesis)
		{
			return;
		}
		if (!won)
		{
			Tell(string.Concat("was beaten by their nemesis ", c.Name, " in front of their own men"), -1);
			if (_deathBout == c.StringId)
			{
				_deathBout = string.Empty;
				Cfg.Say(string.Concat(c.Name, " stands over you, then laughs, and walks away. \"Not worth killing.\""));
				Life.I.TraitPts("Valor", -5);
				Life.I.Stress(15);
				_reckoning = false;
			}
			return;
		}
		Tell(string.Concat("beat their nemesis ", c.Name, " in a fight before witnesses"), 1);
		if (_deathBout != c.StringId)
		{
			Life.Rel(c, -5);
			return;
		}
		_deathBout = string.Empty;
		Life.I.Choose("Your nemesis at your feet", string.Concat(c.Name, " is down in the dirt, your blade at his throat."), new List<Life.LifePick>
		{
			new Life.LifePick("Finish it", "Mercy --, Valor +", delegate
			{
				Life.I.TraitPts("Mercy", -25);
				Life.I.TraitPts("Valor", 10);
				try
				{
					KillCharacterAction.ApplyByMurder(c, Hero.MainHero);
				}
				catch (Exception ex)
				{
					Cfg.Log("nemesis kill: " + ex.Message);
				}
				EndNemesis(c, string.Concat("killed their nemesis ", c.Name, " at the end of a long feud"), 1);
			}),
			new Life.LifePick("Spare him", "Mercy ++, Honor +", delegate
			{
				Life.I.TraitPts("Mercy", 25);
				Life.I.TraitPts("Honor", 10);
				Life.Rel(c, 30);
				Life.I._bonds[c.StringId] = -2;
				EndNemesis(c, string.Concat("had their nemesis ", c.Name, " at swordpoint, and spared him"), 1);
			})
		});
	}

	internal void EndNemesis(Hero n, string tale, int tone)
	{
		Tell(tale, tone);
		_nemesisId = string.Empty;
		_reckoning = false;
		_schemes.Clear();
		Remember(string.Concat(Hero.MainHero.Name, " ", tale, "."), new Hero[1] { n });
		Life.I.Stress(-25);
	}
}
