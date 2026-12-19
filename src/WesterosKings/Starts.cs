using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;

namespace WesterosKings;

public class Starts : WkSystem
{
	public class Def
	{
		public string Id;

		public string Title;

		public string Blurb;

		public string Kit;

		public bool Young;

		public int Where;

		public Def(string id, string kit, int where, bool young, string title, string blurb)
		{
			Id = id;
			Kit = kit;
			Where = where;
			Young = young;
			Title = title;
			Blurb = blurb;
		}
	}

	public StartsState St = new StartsState();

	private const int MaxTries = 3;

	public static readonly List<Def> Page = new List<Def>
	{
		new Def("squire", "squire", 1, young: true, "Squire on the road", "Squire to a knight sworn to your house's lord - already riding in his company."),
		new Def("squire", "squire", 2, young: false, "A sworn sword", "A sworn sword in your lord's company - riding where he rides, fighting when he fights."),
		new Def("ward", "hedge", 3, young: true, "A hedge knight's ward", "A hedge knight took you on. He rides with you, and he'll make a knight of you if you both live."),
		new Def("seat", "seat", 3, young: false, "At your lord's seat", "In your lord's hall, with a little coin, a horse and your own way to make."),
		new Def("seat", "seat", 4, young: false, "In your city", "In your own city, among its palaces, slaves and sellswords."),
		new Def("sellsword", "sellsword", 7, young: false, "Across the Narrow Sea", "A sellsword in the Free Cities, with a handful of men and a purse of coin."),
		new Def("road", "road", 7, young: false, "On the road, alone", "Wherever the road begins. No knight, no lord - only you.")
	};

	public override string Name => "starts";

	public static Starts I => WkBehavior.Get<Starts>();

	private bool First => St.Tries == 0;

	public override object SaveState()
	{
		return St;
	}

	public override void LoadState(string json)
	{
		St = WkSystem.FromJson<StartsState>(json);
	}

	public static string KitFor(string id)
	{
		switch (id)
		{
		case "squire":
			return "squire";
		case "ward":
		case "hedge":
			return "hedge";
		case "seat":
		case "landed":
			return "seat";
		case "sellsword":
		case "sellsword_bk":
			return "sellsword";
		default:
			return "road";
		}
	}

	public void Queue(string id)
	{
		if (string.IsNullOrEmpty(id))
		{
			id = "road";
		}
		if (id == "hedge")
		{
			id = "ward";
		}
		St.Pending = id;
		St.Tries = 0;
		St.Expect = false;
		St.QueuedAt = W.Hours;
		St.Done = string.Empty;
		CCPick.Start = id;
		try
		{
			StartingKit.Apply(StartingKit.Build(KitFor(id), Hero.MainHero.Culture, Story.I.St.Origin));
		}
		catch (Exception ex)
		{
			Cfg.Log("kit: " + ex.Message);
		}
		Cfg.Log("Start chosen: " + id + " (carried out on the map).");
	}

	public void ExpectFromBk()
	{
		St.Expect = true;
		St.QueuedAt = W.Hours;
	}

	public override void Hourly()
	{
		if (St.Pending.Length > 0 && St.Tries == 0)
		{
			Resolve();
		}
	}

	public override void Daily()
	{
		if (St.Pending.Length > 0 && St.Tries > 0)
		{
			Resolve();
		}
		if (St.Expect && St.Pending.Length == 0 && St.Done.Length == 0 && W.Hours - St.QueuedAt >= 24.0)
		{
			Queue("road");
		}
	}

	private void Resolve()
	{
		string pending = St.Pending;
		if (Hero.MainHero == null || Hero.MainHero.IsPrisoner)
		{
			return;
		}
		if ((pending == "squire" || pending == "ward") && (Squire.I.Mentor != null || Follow.I.Riding))
		{
			Hero hero = Squire.I.Mentor ?? Follow.I.Knight;
			St.Pending = string.Empty;
			St.Done = pending;
			Cfg.Log("Start " + pending + ": you already serve " + ((hero == null) ? "a knight" : hero.Name.ToString()) + " - nothing more to do.");
			return;
		}
		string text;
		try
		{
			text = Run(pending);
		}
		catch (Exception ex)
		{
			Cfg.Log("start " + pending + ": " + ex);
			text = "Your story begins where you stand.";
		}
		if (text == null)
		{
			if (++St.Tries <= 3)
			{
				Cfg.Log("Start " + pending + ": waiting (" + St.Tries + "/" + 3 + ").");
				return;
			}
			text = Fallback(pending);
		}
		St.Pending = string.Empty;
		St.Done = pending;
		if (text.Length != 0)
		{
			Cfg.Log("Beginning: " + pending + " - " + text);
			string text2 = Story.I.PublicLine();
			Ui.Tell("story_begins", 3, (!First) ? "Your road" : "Your story begins", ((text2 == null || !First) ? string.Empty : (text2 + "\n\n")) + text + "\n\n" + char.ToUpper(Journal.Hint[0]) + Journal.Hint.Substring(1) + " shows how far along you are.", "Begin");
		}
	}

	private string Run(string id)
	{
		switch (id)
		{
		case "squire":
			return Squire_();
		case "ward":
			return Ward();
		case "seat":
		{
			Settlement settlement4 = Home();
			Place(settlement4);
			return (settlement4 == null) ? "Your story begins." : string.Concat("Your story begins at ", settlement4.Name, ".");
		}
		case "landed":
		{
			Settlement settlement2 = Clan.PlayerClan.Settlements.FirstOrDefault((Settlement x) => x.IsCastle || x.IsTown) ?? Clan.PlayerClan.Settlements.FirstOrDefault() ?? Home();
			Place(settlement2);
			return "Your story begins at " + ((settlement2 == null) ? "your holding" : settlement2.Name.ToString()) + " - a name, a little land, and a debt that came with them.";
		}
		case "sellsword":
			return Sellsword(purse: true);
		case "sellsword_bk":
			return Sellsword(purse: false);
		case "outlaw":
		{
			Settlement settlement3 = Wild();
			Place(settlement3);
			return "Your story begins in the wild country" + ((settlement3 == null) ? string.Empty : (" near " + settlement3.Name)) + ", with broken men at your back and no friend in any town.";
		}
		case "merchant":
		{
			Settlement settlement = Home();
			Place(settlement, onRoad: true);
			return "Your story begins on the road" + ((settlement == null) ? string.Empty : (" outside " + settlement.Name)) + ", with what the outlaws left you.";
		}
		case "mariner":
			return "Your story begins with a ship of your own and a crew that answers to you.";
		default:
			return "Your story begins on the road, alone.";
		}
	}

	private string Fallback(string id)
	{
		Settlement settlement = Home();
		if (First)
		{
			Place(settlement);
		}
		if (id == "squire")
		{
			return "No knight of your lord's was in the field to take you. Your story begins near " + ((settlement == null) ? "home" : settlement.Name.ToString()) + " - find one to serve.";
		}
		return "Your story begins near " + ((settlement == null) ? "home" : settlement.Name.ToString()) + ".";
	}

	private string Squire_()
	{
		bool knightly = Story.I.Knightly;
		Hero hero = FindLeader(knightly);
		if (hero == null)
		{
			return null;
		}
		if (!First)
		{
			Offer(hero, knightly);
			return string.Empty;
		}
		return TakeSquire(hero, knightly);
	}

	private void Offer(Hero k, bool knightly)
	{
		string text = W.NearName(k.PartyBelongedTo);
		Ui.Choose("start_offer", 3, "A knight in the field", Who(k) + ((!knightly) ? " would take a sworn sword" : " has room for a squire") + ", and his company is near " + text + ".\n\nRide to join him - or find your own knight?", new List<Pick>
		{
			new Pick("Ride to join " + k.Name, delegate
			{
				if (Squire.I.Mentor != null || Follow.I.Riding)
				{
					Cfg.Say("You already serve a knight.");
				}
				else
				{
					string text2 = TakeSquire(k, knightly);
					Cfg.Log("Start squire (accepted late): " + text2);
					Cfg.Say(text2);
				}
			}),
			new Pick("Find my own knight", delegate
			{
				Cfg.Log("Start squire: you'll find your own knight.");
			})
		}, 72.0);
		Cfg.Log(string.Concat("Start squire: offered ", k.Name, " (late - your choice)."));
	}

	private string TakeSquire(Hero k, bool knightly)
	{
		if (knightly)
		{
			Squire i = Squire.I;
			i.St.IsSquire = true;
			if (i.St.SquireSince < 0.0)
			{
				i.St.SquireSince = W.Hours;
			}
			i.TakeOn(k);
		}
		if (First)
		{
			PlaceBy(k.PartyBelongedTo);
		}
		Follow.I.Start(k);
		string text = W.NearName(k.PartyBelongedTo);
		string[] array = KnightMind.TemperText(k).Split(new string[1] { ", " }, StringSplitOptions.RemoveEmptyEntries);
		string text2 = ((array.Length != 0) ? (" He " + ((array.Length != 1) ? (string.Join(", ", array, 0, array.Length - 1) + " and " + array[array.Length - 1]) : array[0]) + ".") : string.Empty);
		return ((!knightly) ? "You are a sworn sword in the company of " : "You are squire to ") + Who(k) + ". You ride " + ((!First) ? "to join him near " : "with him near ") + text + "." + text2;
	}

	private static Hero FindLeader(bool knights)
	{
		Clan liege = Story.I.House;
		Settlement home = Home();
		Region region = Story.I.Region;
		Func<Hero, int> tier = (Hero h) => (liege == null || h.Clan != liege) ? ((liege != null && h.MapFaction == liege.MapFaction) ? 1 : ((Regions.Of(h.Culture) != region) ? 9 : 2)) : 0;
		return Hero.AllAliveHeroes.Where(delegate(Hero h)
		{
			int result;
			if (Leads(h))
			{
				bool num;
				if (knights)
				{
					num = Squire.IsKnight(h);
				}
				else
				{
					if (!h.IsLord || !(h.Age >= 18f))
					{
						goto IL_005f;
					}
					num = !Squire.NotAKnight(h);
				}
				if (num)
				{
					result = ((tier(h) < 9) ? 1 : 0);
					goto IL_0060;
				}
			}
			goto IL_005f;
			IL_005f:
			result = 0;
			goto IL_0060;
			IL_0060:
			return (byte)result != 0;
		}).OrderBy(tier).ThenBy((Hero h) => (home == null) ? 0f : W.Dist(h.PartyBelongedTo, home))
			.FirstOrDefault();
	}

	private static bool Leads(Hero h)
	{
		MobileParty partyBelongedTo = h.PartyBelongedTo;
		return h != Hero.MainHero && h.IsAlive && !h.IsPrisoner && !h.IsChild && partyBelongedTo != null && partyBelongedTo.LeaderHero == h && partyBelongedTo.IsActive && partyBelongedTo.MapEvent == null && partyBelongedTo.SiegeEvent == null && h.Clan != null && h.Clan != Clan.PlayerClan && (h.MapFaction == null || h.MapFaction.Leader != h) && !W.InEssos(partyBelongedTo);
	}

	private static string Who(Hero k)
	{
		string text = k.Name.ToString();
		string text2 = House(k);
		return (text2.Length <= 0 || k.Clan == null || text.IndexOf(k.Clan.Name.ToString(), StringComparison.OrdinalIgnoreCase) < 0) ? (text + text2) : text;
	}

	private static string House(Hero k)
	{
		return (k.Clan == null || k.Clan.StringId.StartsWith("hedge_knights", StringComparison.Ordinal)) ? string.Empty : (" of House " + k.Clan.Name);
	}

	private string Ward()
	{
		Settlement home = Home();
		Squire i = Squire.I;
		i.St.IsSquire = true;
		if (i.St.SquireSince < 0.0)
		{
			i.St.SquireSince = W.Hours;
		}
		Hero hero = (from h in Hero.AllAliveHeroes
			where h.Clan != null && h.Clan.StringId.StartsWith("hedge_knights", StringComparison.Ordinal) && Leads(h) && !Squire.NotAKnight(h)
			orderby (home == null) ? 0f : W.Dist(h.PartyBelongedTo, home)
			select h).FirstOrDefault();
		if (hero != null && (home == null || W.Dist(hero.PartyBelongedTo, home) < 150f))
		{
			i.TakeOn(hero);
			if (First)
			{
				PlaceBy(hero.PartyBelongedTo);
			}
			Follow.I.Start(hero);
			return Who(hero) + ", a hedge knight with his own few men, took you on. You ride in his company near " + W.NearName(hero.PartyBelongedTo) + " - from tourney to tourney, and wherever a sword is wanted.";
		}
		Hero hero2 = (from h in Hero.AllAliveHeroes
			where h.IsWanderer && Squire.IsHedgeKnight(h) && h.CompanionOf == null && h.Clan == null && h.CurrentSettlement != null && !W.IsEssos(h.CurrentSettlement)
			orderby (home == null) ? 0f : h.CurrentSettlement.GetPosition2D.Distance(home.GetPosition2D)
			select h).FirstOrDefault();
		if (hero2 == null || (home != null && hero2.CurrentSettlement.GetPosition2D.Distance(home.GetPosition2D) > 150f))
		{
			hero2 = MakeHedgeKnight(home) ?? hero2;
		}
		if (hero2 == null)
		{
			return null;
		}
		Settlement currentSettlement = hero2.CurrentSettlement;
		if (First)
		{
			Place(currentSettlement);
		}
		try
		{
			AddCompanionAction.Apply(Clan.PlayerClan, hero2);
			AddHeroToPartyAction.Apply(hero2, MobileParty.MainParty, showNotification: false);
		}
		catch (Exception ex)
		{
			Cfg.Log("ward: " + ex.Message);
		}
		i.TakeOn(hero2);
		return string.Concat(hero2.Name, ", a hedge knight with a battered shield and no lord, took you on", (currentSettlement == null) ? string.Empty : (" at " + currentSettlement.Name), ". He rides with you now - and he'll make a knight of you, if you both live.");
	}

	private static Hero MakeHedgeKnight(Settlement near)
	{
		try
		{
			Arche arche = People.Arches.FirstOrDefault((Arche a) => a.Key == "knight");
			People i = People.I;
			if (arche == null || i == null)
			{
				return null;
			}
			Hero hero = i.MakePerson(arche, near, "your start");
			if (hero != null)
			{
				Cfg.Log(string.Concat("Ward: made a hedge knight, ", hero.Name, "."));
			}
			return hero;
		}
		catch (Exception ex)
		{
			Cfg.Log("ward knight: " + ex.Message);
			return null;
		}
	}

	private string Sellsword(bool purse)
	{
		string[] source = new string[9] { "Pentos", "Braavos", "Tyrosh", "Lys", "Myr", "Volantis", "Norvos", "Qohor", "Lorath" };
		Settlement settlement = source.Select((string n) => Settlement.All.FirstOrDefault((Settlement s) => s.IsTown && s.Name.ToString() == n)).FirstOrDefault((Settlement s) => s != null) ?? (from s in Settlement.All
			where s.IsTown && W.IsEssos(s)
			orderby s.Name.ToString()
			select s).FirstOrDefault();
		if (settlement == null)
		{
			return "There was no ship across the Narrow Sea. Your story begins where you stand.";
		}
		if (First)
		{
			Place(settlement);
		}
		if (!purse)
		{
			return string.Concat("You begin in ", settlement.Name, ", across the Narrow Sea, with your company at your back and no contract yet.");
		}
		try
		{
			GiveGoldAction.ApplyBetweenCharacters(null, Hero.MainHero, 1500, disableNotification: true);
			CharacterObject characterObject = ((settlement.Culture == null) ? null : settlement.Culture.BasicTroop);
			if (characterObject != null)
			{
				MobileParty.MainParty.MemberRoster.AddToCounts(characterObject, 8);
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("sellsword start: " + ex.Message);
		}
		return string.Concat("You begin in ", settlement.Name, " with a purse of coin and a handful of hard men who'll follow you for it.");
	}

	private static Settlement SeatOf(Clan c)
	{
		return (c != null) ? ((from s in c.Settlements
			where s.IsTown || s.IsCastle
			orderby s.IsTown descending
			select s).FirstOrDefault() ?? c.HomeSettlement) : null;
	}

	public static Settlement Home()
	{
		return SeatOf(Story.I.House) ?? Hero.MainHero.HomeSettlement ?? W.Here();
	}

	private static Settlement Wild()
	{
		Settlement home = Home();
		if (home == null)
		{
			return null;
		}
		return (from s in Settlement.All
			where s.IsVillage && Regions.Of(s.Culture) == Regions.Of(home.Culture) && s.GetPosition2D.Distance(home.GetPosition2D) < 120f
			orderby Settlement.All.Where((Settlement t) => t.IsTown).Min((Settlement t) => t.GetPosition2D.Distance(s.GetPosition2D)) descending
			select s).FirstOrDefault() ?? home;
	}

	private void Place(Settlement s, bool onRoad = false)
	{
		if (s == null || !First)
		{
			return;
		}
		try
		{
			MobileParty mainParty = MobileParty.MainParty;
			mainParty.Position = s.GatePosition;
			if (onRoad)
			{
				Settlement settlement = (from x in Settlement.All
					where x.IsVillage && x != s
					orderby x.GetPosition2D.Distance(s.GetPosition2D)
					select x).FirstOrDefault();
				if (settlement != null)
				{
					mainParty.Position = settlement.GatePosition;
				}
			}
			mainParty.SetMoveModeHold();
		}
		catch (Exception ex)
		{
			Cfg.Log("start place: " + ex.Message);
		}
	}

	private void PlaceBy(MobileParty party)
	{
		if (party == null || !First)
		{
			return;
		}
		try
		{
			MobileParty.MainParty.Position = party.Position;
			MobileParty.MainParty.SetMoveModeHold();
		}
		catch (Exception ex)
		{
			Cfg.Log("start place: " + ex.Message);
		}
	}
}
