using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace WesterosKings;

public class Story : WkSystem
{
	public StoryState St = new StoryState();

	public override string Name => "story";

	public static Story I => WkBehavior.Get<Story>();

	public Origin Orig => (Origin)St.Origin;

	public Clan House => W.C(St.HouseId);

	public Region Region
	{
		get
		{
			Clan house = House;
			return Regions.Of((house == null) ? Hero.MainHero.Culture : house.Culture);
		}
	}

	public bool Knightly => Regions.Knightly(Region);

	public override object SaveState()
	{
		return St;
	}

	public override void LoadState(string json)
	{
		St = WkSystem.FromJson<StoryState>(json);
	}

	public override void Register()
	{
		CampaignEvents.OnCharacterCreationIsOverEvent.AddNonSerializedListener(this, delegate
		{
			try
			{
				if (CharacterCreationHook.PendingSquireStart)
				{
					Hero.MainHero.SetBirthDay(CampaignTime.YearsFromNow(-Cfg.S.SquireStartAge));
					Squire.I.St.IsSquire = true;
					Squire.I.St.SquireSince = W.Hours;
				}
				if (!St.Set)
				{
					if (CCPick.Done)
					{
						FromCreation();
					}
					else
					{
						St.AskPending = true;
					}
					CharacterCreationHook.PendingSquireStart = false;
				}
			}
			catch (Exception ex)
			{
				Cfg.Log("character creation over: " + ex);
			}
		});
	}

	public override void Session(CampaignGameStarter st)
	{
		if (!St.Set && Hero.MainHero != null)
		{
			St.AskPending = true;
		}
		Cfg.Log("Story: " + ((!St.Set) ? "not told yet" : string.Concat(Orig, " of ", St.HouseName, ", road ", Region)));
	}

	public override void Daily()
	{
	}

	public override void Hourly()
	{
		if (St.AskPending)
		{
			St.AskPending = false;
			if (!St.Set)
			{
				AskOrigin();
			}
		}
	}

	private void FromCreation()
	{
		St.Origin = ((CCPick.Origin != 0) ? CCPick.Origin : 5);
		Clan clan = W.C(CCPick.LiegeId);
		St.HouseId = ((clan == null) ? string.Empty : clan.StringId);
		St.HouseName = ((clan == null) ? string.Empty : clan.Name.ToString());
		St.Childhood = CCPick.Childhood;
		St.Education = CCPick.Education;
		St.Youth = CCPick.Youth;
		St.Deed = CCPick.Deed;
		St.Set = true;
		St.AskPending = false;
		if (CCPick.Deed == "made a small fortune")
		{
			try
			{
				GiveGoldAction.ApplyBetweenCharacters(null, Hero.MainHero, 1000, disableNotification: true);
			}
			catch
			{
			}
		}
		Cfg.Log(string.Concat("Story from character creation: ", Orig, " / ", (St.HouseName.Length <= 0) ? "no lord" : ("House " + St.HouseName), " / ", St.Childhood, " / ", St.Education, " / ", St.Youth, " / ", St.Deed, " / start: ", CCPick.Start));
		if (BkStarts.Active)
		{
			Starts.I.ExpectFromBk();
		}
		else
		{
			Starts.I.Queue(CCPick.Start);
		}
		if (Orig != Origin.Bastard || clan == null)
		{
			return;
		}
		if (St.SecretParent.Length == 0)
		{
			Hero hero = InferParent(clan, mother: false);
			if (hero != null)
			{
				St.SecretParent = hero.Name.ToString();
				St.SecretParentId = hero.StringId;
			}
		}
		AskSecret(clan, delegate
		{
		});
	}

	private void AskOrigin()
	{
		Ui.Choose("story_origin", 3, "Your Story", "Who were you before your story began?\n\n(Your house's culture decides your road: knights in Westeros and Dorne, sworn swords in the North, reavers on the Iron Islands.)", new Pick[4]
		{
			new Pick("Highborn", delegate
			{
				Origin_(Origin.Highborn);
			}, "The trueborn child of a noble house. Knights expect to take boys like you as pages and squires."),
			new Pick("Bastard", delegate
			{
				Origin_(Origin.Bastard);
			}, "Born on the wrong side of the blanket. Proud knights may refuse you - and someone may know whose child you really are."),
			new Pick("Cadet branch", delegate
			{
				Origin_(Origin.Cadet);
			}, "A lesser line of a great house: the name, without the castle."),
			new Pick("Orphan of the smallfolk", delegate
			{
				Origin_(Origin.Orphan);
			}, "No name, no house, no coin. No lord will take you as squire - but a hedge knight might.")
		}, 720.0);
	}

	private void Origin_(Origin o)
	{
		St.Origin = (int)o;
		Cfg.Log("origin: " + o);
		if (o == Origin.Orphan)
		{
			Finish(null);
		}
		else
		{
			AskHouse();
		}
	}

	private void AskHouse()
	{
		List<Clan> houses = (from c in Clan.All
			where c != null && !c.IsEliminated && c != Clan.PlayerClan && !c.IsMinorFaction && c.Kingdom != null && c.Leader != null
			orderby c.Name.ToString()
			select c).ToList();
		string what = ((Orig == Origin.Bastard) ? "Whose house's blood is in you?" : ((Orig != Origin.Cadet) ? "Which house were you born to?" : "Which great house do you descend from?"));
		Scheduler.Now_(delegate
		{
			MBInformationManager.ShowMultiSelectionInquiry(new MultiSelectionInquiryData("Your House", what, houses.Select((Clan c) => new InquiryElement(c, c.Name.ToString(), null, isEnabled: true, ((c.Kingdom == null) ? string.Empty : string.Concat(c.Kingdom.Name, " - ")) + "led by " + c.Leader.Name)).ToList(), isExitShown: false, 1, 1, "Choose", null, delegate(List<InquiryElement> sel)
			{
				try
				{
					Clan h = (Clan)sel[0].Identifier;
					St.HouseId = h.StringId;
					St.HouseName = h.Name.ToString();
					if (Orig == Origin.Bastard)
					{
						Later.Run(delegate
						{
							AskSecret(h);
						});
					}
					else
					{
						Later.Run(delegate
						{
							Finish(h);
						});
					}
				}
				catch (Exception ex)
				{
					Cfg.Log("house: " + ex);
				}
			}, null, string.Empty, isSeachAvailable: true), pauseGameActiveState: true, prioritize: true);
		});
	}

	public void TellStory()
	{
		if (!St.Set)
		{
			AskOrigin();
		}
	}

	public void NameTrueParent()
	{
		if (St.Set && Orig == Origin.Bastard && House != null)
		{
			AskSecret(House, null, now: true);
		}
	}

	private void AskSecret(Clan house, Action then = null, bool now = false)
	{
		Action show = delegate
		{
			InformationManager.ShowTextInquiry(new TextInquiryData("Your true parent", string.Concat("Who is your true father or mother? Leave it as it is to let the story decide from House ", house.Name, ", or type a name (someone long dead, like Arthur Dayne, will do).\n\nIt stays a secret - only the few who could know it, and are still alive, will."), isAffirmativeOptionShown: true, now, "Done", (!now) ? null : "Keep it as it is", delegate(string txt)
			{
				string t = (txt ?? string.Empty).Trim();
				if (t.Length == 0 || t.StartsWith("(", StringComparison.Ordinal))
				{
					if (St.SecretParent.Length == 0)
					{
						Hero hero = InferParent(house, mother: false);
						if (hero != null)
						{
							St.SecretParent = hero.Name.ToString();
							St.SecretParentId = hero.StringId;
						}
					}
				}
				else
				{
					St.SecretParent = t;
					Hero hero2 = Hero.FindFirst((Hero h) => h.Name != null && string.Equals(h.Name.ToString(), t, StringComparison.OrdinalIgnoreCase));
					St.SecretParentId = ((hero2 == null) ? string.Empty : hero2.StringId);
				}
				Later.Run(delegate
				{
					if (then != null)
					{
						then();
					}
					else if (!St.Set)
					{
						Finish(house);
					}
					else
					{
						Cfg.Say("Your true parent: " + St.SecretParent + " - a secret.");
						WkBehavior.RefreshNotes();
					}
				});
			}, null, shouldInputBeObfuscated: false, null, string.Empty, "(let the story decide)"), pauseGameActiveState: true, prioritize: true);
		};
		if (now)
		{
			Scheduler.Now_(show);
		}
		else
		{
			Scheduler.Offer("true_parent", 90, show, 720.0);
		}
	}

	private static Hero InferParent(Clan house, bool mother)
	{
		float myAge = Hero.MainHero.Age;
		List<Hero> list = (from h in Hero.AllAliveHeroes.Concat(Hero.DeadOrDisabledHeroes)
			where h != null && h != Hero.MainHero && h.Clan == house && h.IsFemale == mother && h.Age - myAge >= 18f && h.Age - myAge <= 55f
			select h).ToList();
		if (list.Count == 0)
		{
			return null;
		}
		if (house.Leader != null && list.Contains(house.Leader))
		{
			return house.Leader;
		}
		return list.OrderBy((Hero h) => Math.Abs(h.Age - myAge - 30f)).First();
	}

	private void Finish(Clan house)
	{
		Hero mainHero = Hero.MainHero;
		List<string> list = new List<string>();
		try
		{
			switch (Orig)
			{
			case Origin.Highborn:
				list.Add(string.Concat("You are a trueborn child of a knightly house sworn to House ", house.Name, ". Your own house's name and banner are yours."));
				break;
			case Origin.Cadet:
				list.Add(string.Concat("You come of a cadet line of House ", house.Name, ": the blood and the arms, without the castle."));
				break;
			case Origin.Bastard:
			{
				string text = Regions.BastardName(house.Culture);
				list.Add(string.Concat("You are a bastard - ", mainHero.FirstName, " ", text, " - with the blood of House ", house.Name, "."));
				list.Add((!string.IsNullOrEmpty(St.SecretParent)) ? ("Your true parent: " + St.SecretParent + ". This is a secret.") : "Who your true parent is, no one has told you.");
				break;
			}
			case Origin.Orphan:
				list.Add("You have no house and no name but the one you were given. Lords will not take you as a squire; a hedge knight might.");
				break;
			}
			St.Set = true;
			Region region = Region;
			list.Add(string.Empty);
			list.Add(region switch
			{
				Region.North => "Your road: a Northman. There are no knights in the North - earn deeds and swear your sword to a Northern lord.", 
				Region.Ironborn => "Your road: Ironborn. Pay the iron price until you can captain your own ship.", 
				Region.Other => "Your road: your people make no knights. The knightly road is open to you only through a knight of Westeros or Dorne.", 
				_ => (Orig != Origin.Orphan) ? "Your road: find a knight who will take you as squire, serve and ride with him, and be knighted." : "Your road: find a hedge knight who will take you on, serve him, and earn your spurs.", 
			});
			list.Add("\n" + char.ToUpper(Journal.Hint[0]) + Journal.Hint.Substring(1) + " shows how far along you are.");
			Cfg.Log(string.Concat("Story set: ", Orig, " / ", St.HouseName, " / ", region, (St.SecretParent.Length <= 0) ? string.Empty : " / secret parent set"));
			Ui.TellNow("Your Story", string.Join("\n", list), "Begin");
			WkBehavior.RefreshNotes();
		}
		catch (Exception ex)
		{
			Cfg.Log("finish story: " + ex);
		}
	}

	private static void Rename(string name, Clan bannerFrom)
	{
		try
		{
			Clan playerClan = Clan.PlayerClan;
			if (playerClan != null && !string.IsNullOrEmpty(name))
			{
				playerClan.ChangeClanName(new TextObject("{=!}" + name), new TextObject("{=!}" + name));
				if (bannerFrom != null && bannerFrom.Banner != null)
				{
					playerClan.Banner = new Banner(bannerFrom.Banner);
				}
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("rename clan: " + ex.Message);
		}
	}

	public string PublicLine()
	{
		string text = Hero.MainHero.Name.ToString();
		string text2 = ((St.HouseName.Length <= 0) ? null : ("House " + St.HouseName));
		string text3 = null;
		switch (Orig)
		{
		case Origin.Highborn:
			text3 = text + " is the trueborn child of a knightly house" + ((text2 == null) ? string.Empty : (" sworn to " + text2)) + ".";
			break;
		case Origin.Cadet:
			text3 = text + " comes of a cadet branch" + ((text2 == null) ? string.Empty : (" of " + text2)) + " - noble blood, no castle.";
			break;
		case Origin.Bastard:
			text3 = text + " is a bastard" + ((text2 == null) ? string.Empty : (" with the blood of " + text2)) + "; who sired them is not publicly known.";
			break;
		case Origin.HedgeBorn:
			text3 = text + " is a hedge knight's child, raised on the road" + ((text2 == null) ? string.Empty : (" in the lands of " + text2)) + ".";
			break;
		case Origin.Smallfolk:
			text3 = text + " was born smallfolk" + ((text2 == null) ? string.Empty : (" under " + text2)) + ".";
			break;
		case Origin.Merchant:
			text3 = text + " comes of a merchant family" + ((text2 == null) ? string.Empty : (" in the lands of " + text2)) + ".";
			break;
		case Origin.Orphan:
			text3 = text + " was born an orphan, with no house and no name.";
			break;
		}
		List<string> list = new string[3] { St.Childhood, St.Education, St.Youth }.Where((string x) => !string.IsNullOrEmpty(x)).ToList();
		if (list.Count > 0)
		{
			text3 = text3 + " Growing up: " + string.Join("; ", list) + ".";
		}
		if (!string.IsNullOrEmpty(St.Deed))
		{
			text3 = text3 + " Men say they once " + St.Deed + ".";
		}
		return text3;
	}

	public List<Hero> SecretKeepers()
	{
		List<Hero> list = new List<Hero>();
		if (string.IsNullOrEmpty(St.SecretParent))
		{
			return list;
		}
		Hero hero = W.H(St.SecretParentId);
		if (hero != null && hero.IsAlive)
		{
			list.Add(hero);
		}
		string[] array = (Cfg.S.KnownSecretKeepers ?? string.Empty).Split(';');
		foreach (string text in array)
		{
			int num = text.IndexOf(':');
			if (num <= 0 || !string.Equals(text.Substring(0, num).Trim(), St.SecretParent, StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}
			string[] array2 = text.Substring(num + 1).Split(',');
			foreach (string text2 in array2)
			{
				Hero hero2 = W.H(text2.Trim());
				if (hero2 != null && hero2.IsAlive && !list.Contains(hero2))
				{
					list.Add(hero2);
				}
			}
		}
		Clan house = House;
		if (house != null && house.Leader != null && house.Leader.IsAlive && house.Leader != Hero.MainHero && !list.Contains(house.Leader) && (hero == null || hero.Clan == house))
		{
			list.Add(house.Leader);
		}
		return list;
	}

	public override IEnumerable<Hero> Subjects()
	{
		return (!St.Set) ? new List<Hero>() : SecretKeepers();
	}

	public override string Notes(Hero h)
	{
		if (!St.Set || string.IsNullOrEmpty(St.SecretParent) || !SecretKeepers().Contains(h))
		{
			return null;
		}
		TextObject name = Hero.MainHero.Name;
		return string.Concat("You know a secret very few alive know: ", name, " - publicly a bastard of House ", St.HouseName, " - is truly the child of ", St.SecretParent, ". You guard it closely and never reveal it casually; you would hint at it only if ", name, " earned your deepest trust, or if keeping it would cost lives.");
	}
}
