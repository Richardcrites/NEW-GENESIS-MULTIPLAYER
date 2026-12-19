using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using AIInfluence.Modding;
using DeedMend;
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
using TaleWorlds.MountAndBlade;
using TaleWorlds.ObjectSystem;

namespace WesterosKings;

public class Rewards : Ported
{
	internal int _merit;

	internal List<string> _giftLog = new List<string>();

	internal string _huntPartyId = string.Empty;

	internal string _huntGiverId = string.Empty;

	internal string _huntVillageId = string.Empty;

	internal string _huntName = string.Empty;

	internal int _huntDeadlineDay = -1;

	internal int _huntReward;

	internal int _huntMen;

	internal int _lastErrandDay = -999;

	internal int _lastAskDay = -999;

	internal string _huntKnightId = string.Empty;

	internal List<string> _orders = new List<string>();

	internal static readonly ConcurrentQueue<Action> AiiQ = new ConcurrentQueue<Action>();

	internal static readonly string[] BandNames = new string[13]
	{
		"the Burned Men", "the Red Rain", "Hollow Hill outlaws", "the Kingswood's last brotherhood", "the Mummer's Knives", "the Broken Men of the Weeping Ford", "the Crows' Wake", "the Grey Riders", "the Hungry Ones", "the Knives of Cobblestone",
		"the Weeping Wolves", "the Salt Thieves", "the Dust Riders"
	};

	internal static readonly string[] DornishBands = new string[5] { "the Dust Riders", "the Sand Snakes' false namesakes", "raiders from the Prince's Pass", "the Red Mountain wolves", "the Thirsty Blades" };

	internal static readonly Regex Forbidden = new Regex("kingsguard|targaryen|valyrian|white ?walker|night ?king|\\bother|dragon ?glass|crown|dress|gown|robe|renly|loras|mace tyrell|margaery|sansa|cersei|jaime|tywin|robert|stannis|oberyn|ned stark|jon snow|bronn|sandor|gregor|melisandre|arya|daenerys|tyrion|brienne|baelish|ramsay|roose|\\bdawn\\b|\\bice\\b|longclaw|oathkeeper|widow|heartsbane|forlorn|blackfyre|dark ?sister|needle|red ?rain|nightfall|vigilance|orphan|lamentation|brightroar|\\btruth\\b|legendary|unique", RegexOptions.IgnoreCase);

	internal static readonly HashSet<string> NotASet = new HashSet<string> { "rhoynar", "fm", "civ", "civilian", "female", "noble", "qarth", "summer", "sarnor", "andal" };

	public override string Name => "rewards";

	public static Rewards I => WkBehavior.Get<Rewards>();

	internal MobileParty HuntParty => (!string.IsNullOrEmpty(_huntPartyId)) ? MobileParty.All.FirstOrDefault((MobileParty p) => p.StringId == _huntPartyId) : null;

	public override void Daily()
	{
		ErrandDaily();
	}

	public override void Tick(float dt)
	{
		RunAiiQueue();
	}

	public override void Register()
	{
		CampaignEvents.MapEventEnded.AddNonSerializedListener(this, delegate(MapEvent me)
		{
			if (Ported.NotHunt(me))
			{
				try
				{
					ErrandBattle(me);
				}
				catch (Exception ex)
				{
					Cfg.Log("errand battle: " + ex.Message);
				}
			}
		});
	}

	public override void Session(CampaignGameStarter st)
	{
		AddRewardMenus(st);
		Aii.OnReady.Add(RegisterRewardActions);
	}

	public override object SaveState()
	{
		RewardsState rewardsState = new RewardsState();
		rewardsState._merit = _merit;
		rewardsState._giftLog = _giftLog;
		rewardsState._huntPartyId = _huntPartyId;
		rewardsState._huntGiverId = _huntGiverId;
		rewardsState._huntVillageId = _huntVillageId;
		rewardsState._huntName = _huntName;
		rewardsState._huntDeadlineDay = _huntDeadlineDay;
		rewardsState._huntReward = _huntReward;
		rewardsState._huntMen = _huntMen;
		rewardsState._lastErrandDay = _lastErrandDay;
		rewardsState._huntKnightId = _huntKnightId;
		rewardsState._orders = _orders;
		return rewardsState;
	}

	public override void LoadState(string json)
	{
		if (!string.IsNullOrEmpty(json))
		{
			RewardsState rewardsState = WkSystem.FromJson<RewardsState>(json);
			_merit = rewardsState._merit;
			_giftLog = rewardsState._giftLog ?? new List<string>();
			_huntPartyId = rewardsState._huntPartyId ?? string.Empty;
			_huntGiverId = rewardsState._huntGiverId ?? string.Empty;
			_huntVillageId = rewardsState._huntVillageId ?? string.Empty;
			_huntName = rewardsState._huntName ?? string.Empty;
			_huntDeadlineDay = rewardsState._huntDeadlineDay;
			_huntReward = rewardsState._huntReward;
			_huntMen = rewardsState._huntMen;
			_lastErrandDay = rewardsState._lastErrandDay;
			_huntKnightId = rewardsState._huntKnightId ?? string.Empty;
			_orders = rewardsState._orders ?? new List<string>();
		}
	}

	public static void RunAiiQueue()
	{
		int num = 0;
		Action result;
		while (num++ < 5 && AiiQ.TryDequeue(out result))
		{
			try
			{
				result();
			}
			catch (Exception ex)
			{
				Cfg.Log("aii queue: " + ex.Message);
			}
		}
	}

	public void EarnMerit(int n, string why)
	{
		int merit = _merit;
		_merit = Math.Min(Cfg.S.MeritCap, _merit + n);
		if (_merit != merit)
		{
			Cfg.Log("Merit +" + (_merit - merit) + " (" + why + ") = " + _merit);
		}
	}

	internal void DeedPopup(int n, string why)
	{
		if (Cfg.S.DeedPopups && n >= Cfg.S.DeedPopupMinimum)
		{
			Later.Run(delegate
			{
				Pace.Inquiry(new InquiryData("A deed worthy of song", "Word of it will travel: " + why + ".\n\nDeeds: " + Ported._deeds + ((!Ported._isKnight) ? (" of the " + Cfg.S.DeedsToBeKnighted + " a knight would ask of you") : string.Empty) + ".", isAffirmativeOptionShown: true, isNegativeOptionShown: false, "Ride on", null, null, null, string.Empty), pause: true);
			});
		}
	}

	internal static List<ItemObject> AllItems()
	{
		try
		{
			return MBObjectManager.Instance.GetObjectTypeList<ItemObject>().ToList();
		}
		catch
		{
			return new List<ItemObject>();
		}
	}

	internal static ItemObject FindItem(string key)
	{
		if (string.IsNullOrWhiteSpace(key))
		{
			return null;
		}
		key = key.Trim();
		List<ItemObject> source = AllItems();
		return source.FirstOrDefault((ItemObject i) => i.StringId == key) ?? source.FirstOrDefault((ItemObject i) => i.Name != null && string.Equals(i.Name.ToString(), key, StringComparison.OrdinalIgnoreCase)) ?? source.FirstOrDefault((ItemObject i) => i.Name != null && i.Name.ToString().IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0);
	}

	internal static bool Owns(ItemObject it)
	{
		Hero mainHero = Hero.MainHero;
		try
		{
			if (MobileParty.MainParty.ItemRoster.GetItemNumber(it) > 0)
			{
				return true;
			}
			for (int i = 0; i < 12; i++)
			{
				if (!mainHero.BattleEquipment[i].IsEmpty && mainHero.BattleEquipment[i].Item == it)
				{
					return true;
				}
				if (!mainHero.CivilianEquipment[i].IsEmpty && mainHero.CivilianEquipment[i].Item == it)
				{
					return true;
				}
			}
		}
		catch
		{
		}
		return false;
	}

	internal static List<ItemObject> Wishlist()
	{
		List<ItemObject> list = new List<ItemObject>();
		string[] array = (Cfg.S.GearWishlist ?? string.Empty).Split(',');
		foreach (string key in array)
		{
			ItemObject itemObject = FindItem(key);
			if (itemObject != null && !list.Contains(itemObject))
			{
				list.Add(itemObject);
			}
		}
		return list;
	}

	internal static bool KindMatches(ItemObject it, string kind)
	{
		ItemObject.ItemTypeEnum itemType = it.ItemType;
		return kind switch
		{
			"horse" => itemType == ItemObject.ItemTypeEnum.Horse, 
			"shield" => itemType == ItemObject.ItemTypeEnum.Shield, 
			"weapon" => itemType == ItemObject.ItemTypeEnum.OneHandedWeapon || itemType == ItemObject.ItemTypeEnum.TwoHandedWeapon || itemType == ItemObject.ItemTypeEnum.Polearm, 
			_ => itemType == ItemObject.ItemTypeEnum.HeadArmor || itemType == ItemObject.ItemTypeEnum.BodyArmor || itemType == ItemObject.ItemTypeEnum.LegArmor || itemType == ItemObject.ItemTypeEnum.HandArmor || itemType == ItemObject.ItemTypeEnum.Cape || itemType == ItemObject.ItemTypeEnum.ChestArmor, 
		};
	}

	internal ItemObject PickGift(Hero giver, string kind, int budget)
	{
		kind = (kind ?? string.Empty).ToLowerInvariant();
		if (kind.Contains("horse") || kind.Contains("steed") || kind.Contains("destrier") || kind.Contains("mount"))
		{
			kind = "horse";
		}
		else if (kind.Contains("shield"))
		{
			kind = "shield";
		}
		else if (kind.Contains("sword") || kind.Contains("weapon") || kind.Contains("blade") || kind.Contains("lance") || kind.Contains("spear") || kind.Contains("axe") || kind.Contains("mace"))
		{
			kind = "weapon";
		}
		else
		{
			kind = "armor";
		}
		if (kind != "horse")
		{
			ItemObject itemObject = Wishlist().FirstOrDefault((ItemObject i) => KindMatches(i, kind) && !Owns(i) && i.Value <= budget);
			if (itemObject != null)
			{
				return itemObject;
			}
		}
		string cat = ((!(kind == "horse")) ? null : ((Ported._deeds >= Cfg.S.DeedsForNobleHorse) ? "noble_horse" : ((Ported._deeds < Cfg.S.DeedsForWarHorse) ? "horse" : "war_horse")));
		int maxTier = 2 + Ported._deeds / 8 + (Ported._isKnight ? 1 : 0);
		CultureObject culture = giver?.Culture;
		List<ItemObject> list = (from i in AllItems()
			where KindMatches(i, kind) && i.Value > 0 && i.Value <= budget && !Owns(i) && (cat == null || (i.ItemCategory != null && i.ItemCategory.StringId == cat)) && (kind == "horse" || (int)i.Tier <= maxTier) && (!(i.Name != null) || i.Name.ToString().IndexOf("chariot", StringComparison.OrdinalIgnoreCase) < 0)
			select i).ToList();
		List<ItemObject> list2 = list.Where((ItemObject i) => culture != null && i.Culture == culture).ToList();
		List<ItemObject> source = ((list2.Count <= 0) ? list : list2);
		return (from _ in source.OrderByDescending((ItemObject i) => i.Value).Take(3)
			orderby MBRandom.RandomFloat
			select _).FirstOrDefault();
	}

	public string GiftRefusal(Hero giver)
	{
		if (giver == null || !giver.IsAlive)
		{
			return "no giver";
		}
		if (_merit <= 0)
		{
			return "the squire has done nothing new to earn a gift";
		}
		if (giver.GetRelationWithPlayer() < (float)Cfg.S.GiftMinRelation)
		{
			return "not close enough";
		}
		if (giver.Gold < 500)
		{
			return "too poor";
		}
		int num = (int)CampaignTime.Now.ToDays;
		foreach (string item in _giftLog)
		{
			string[] array = item.Split('|');
			if (array.Length == 2 && array[0] == giver.StringId && int.TryParse(array[1], out var result) && num - result < Cfg.S.GiftCooldownDays)
			{
				return "gave a gift recently";
			}
		}
		return null;
	}

	public void GiveGift(Hero giver, string kind, string reason)
	{
		string text2 = GiftRefusal(giver);
		if (text2 != null)
		{
			Cfg.Log("Gift from " + ((giver == null) ? "?" : giver.Name.ToString()) + " refused: " + text2);
			return;
		}
		int num = (int)Math.Min((float)giver.Gold * 0.6f, Cfg.S.GiftMaxValue);
		ItemObject itemObject = PickGift(giver, kind, num);
		if (itemObject == null)
		{
			Cfg.Log("Gift: nothing suitable within " + num + " for " + kind);
			return;
		}
		int num2 = (int)((float)itemObject.Value * Cfg.S.GiftCostFactor);
		if (num2 > 0)
		{
			giver.ChangeHeroGold(-Math.Min(num2, giver.Gold));
		}
		MobileParty.MainParty.ItemRoster.AddToCounts(itemObject, 1);
		try
		{
			Intrigue.I.Artifact(itemObject, string.Concat(giver.FirstName, "'s gift (", itemObject.Name, ")"), string.Concat("given by ", giver.Name, (!string.IsNullOrWhiteSpace(reason)) ? (" - \"" + reason.Trim().Trim('"') + "\"") : string.Empty));
		}
		catch
		{
		}
		_merit--;
		_giftLog.Add(giver.StringId + "|" + (int)CampaignTime.Now.ToDays);
		ChangeRelationAction.ApplyPlayerRelation(giver, 2, affectRelatives: false, showQuickNotification: false);
		Cfg.Log(string.Concat("Gift: ", giver.Name, " gave ", itemObject.Name, " (", itemObject.StringId, ", ", itemObject.Value, ") - ", reason));
		string text = string.Concat(giver.Name, " gives you ", Article(itemObject.Name.ToString()), " ", itemObject.Name, ".", (!string.IsNullOrWhiteSpace(reason)) ? ("\n\n\"" + reason.Trim().Trim('"') + "\"") : string.Empty, "\n\n(It is in your inventory.)");
		Later.Run(delegate
		{
			Pace.Inquiry(new InquiryData("A gift from " + giver.Name, text, isAffirmativeOptionShown: true, isNegativeOptionShown: false, "Thank him", null, null, null, string.Empty), pause: true);
		});
		World.Remember(string.Concat(giver.Name, " gave ", Hero.MainHero.Name, " ", Article(itemObject.Name.ToString()), " ", itemObject.Name, (!string.IsNullOrWhiteSpace(reason)) ? (", for " + reason.Trim().TrimEnd('.') + ".") : "."), new Hero[1] { giver });
	}

	internal void KnightingGift(Hero k, CerKind kind)
	{
		EarnMerit(1, "knighted");
		_giftLog.RemoveAll((string g) => g.StartsWith(k.StringId + "|", StringComparison.Ordinal));
		if (k.GetRelationWithPlayer() < (float)Cfg.S.GiftMinRelation)
		{
			ChangeRelationAction.ApplyPlayerRelation(k, Cfg.S.GiftMinRelation - (int)k.GetRelationWithPlayer(), affectRelatives: false, showQuickNotification: false);
		}
		string kind2 = ((kind == CerKind.Roadside) ? "horse" : ((!Wishlist().Any((ItemObject i) => !Owns(i))) ? "weapon" : "armor"));
		GiveGift(k, kind2, (kind != CerKind.Roadside) ? "A new knight should not ride out in a squire's kit." : "A knight needs a horse under him. It's not much, but it's yours.");
	}

	internal static string Article(string n)
	{
		return (n.Length <= 0 || "AEIOUaeiou".IndexOf(n[0]) < 0) ? "a" : "an";
	}

	public string ErrandRefusal(bool asked = false)
	{
		if (!Cfg.S.OutlawErrands)
		{
			return "off";
		}
		if (!string.IsNullOrEmpty(_huntPartyId))
		{
			return "You are already hunting " + _huntName + ".";
		}
		if (!asked && (int)CampaignTime.Now.ToDays - _lastErrandDay < Cfg.S.OutlawErrandGapDays)
		{
			return "No word of outlaws just now.";
		}
		return null;
	}

	internal static Hero SquiresKnight()
	{
		if (!Cfg.S.SquireAsksFitSquires || Ported._isKnight || !Squire.I.St.IsSquire)
		{
			return null;
		}
		Hero mentor = Squire.I.Mentor;
		return (mentor == null || !mentor.IsAlive || mentor.IsPrisoner) ? null : mentor;
	}

	internal static bool MayAskYou(Hero h)
	{
		if (h == null)
		{
			return false;
		}
		if (Ported._isKnight || !Cfg.S.SquireAsksFitSquires || !Squire.I.St.IsSquire)
		{
			return true;
		}
		return Squire.I.IsMentor(h) || Squire.I.Mentor == null;
	}

	internal Village ErrandVillage()
	{
		MobileParty mainParty = MobileParty.MainParty;
		Vec2 getPosition2D = mainParty.GetPosition2D;
		Vec2 anchor = ((!RotEnlist.IsEnlisted || RotEnlist.EnlistedHero == null || RotEnlist.EnlistedHero.PartyBelongedTo == null) ? getPosition2D : RotEnlist.EnlistedHero.PartyBelongedTo.GetPosition2D);
		return (from _ in (from v in Village.All
				where v != null && v.Settlement != null && v.Bound != null && v.Bound.OwnerClan != null && v.Bound.OwnerClan.Leader != null && !FactionManager.IsAtWarAgainstFaction(v.Settlement.MapFaction, Clan.PlayerClan.MapFaction) && v.Settlement.GetPosition2D.Distance(anchor) > 6f
				orderby v.Settlement.GetPosition2D.DistanceSquared(anchor)
				select v).Take(6)
			orderby MBRandom.RandomFloat
			select _).FirstOrDefault();
	}

	public void OfferErrand(Hero askedBy, string how, bool asked = false)
	{
		if (ErrandRefusal(asked) != null)
		{
			return;
		}
		Village v = ErrandVillage();
		if (v == null)
		{
			Cfg.Log("Errand: no village found.");
			return;
		}
		_lastErrandDay = (int)CampaignTime.Now.ToDays;
		Hero giver = askedBy ?? v.Bound.OwnerClan.Leader;
		bool flag = v.Settlement.Culture != null && ("," + Cfg.S.DornishCultureIds + ",").IndexOf("," + v.Settlement.Culture.StringId + ",", StringComparison.OrdinalIgnoreCase) >= 0;
		string name = ((!flag) ? BandNames[MBRandom.RandomInt(BandNames.Length)] : DornishBands[MBRandom.RandomInt(DornishBands.Length)]);
		int men = Math.Max(12, Math.Min(80, (int)((float)(MobileParty.MainParty.MemberRoster.TotalManCount + ((RotEnlist.IsEnlisted && RotEnlist.EnlistedHero != null && RotEnlist.EnlistedHero.PartyBelongedTo != null) ? RotEnlist.EnlistedHero.PartyBelongedTo.MemberRoster.TotalManCount : 0)) * Cfg.S.OutlawBandSize)));
		int reward = Math.Max(300, men * 40);
		int days = Cfg.S.OutlawErrandDays;
		Hero knight = ((askedBy == null || !Squire.I.IsMentor(askedBy)) ? SquiresKnight() : null);
		string text3 = string.Concat(name, " have been preying on the smallfolk around ", v.Settlement.Name, " - burned stores, a holdfast put to the torch, travelers found in the ditches. Some ", men, " of them, by the reports.");
		if (knight != null)
		{
			string text2 = string.Concat(how.Replace("your company", string.Concat(knight.Name, "'s company")), "\n\n", text3, "\n\n", giver.Name, " asks ", knight.Name, " to hunt them down within ", days, " days, and offers ", reward, " gold for it. It is a knight's task - but a knight rides with his squire, and the squire takes his share.");
			Later.Run(delegate
			{
				Pace.Inquiry(new InquiryData("Outlaws near " + v.Settlement.Name, text2, isAffirmativeOptionShown: true, isNegativeOptionShown: true, string.Concat("Urge ", knight.Name, " to take it"), "Hold your tongue", delegate
				{
					if (StartErrand(giver, v, name, men, reward, days))
					{
						KnightTakesIt(knight, giver, v, name, days);
					}
				}, delegate
				{
					Aii.Note(knight, string.Concat(giver.Name, " asked you to ride down ", name, ", outlaws preying on the smallfolk around ", v.Settlement.Name, ". You have not answered yet."));
				}, string.Empty), pause: true);
			});
			return;
		}
		string text = string.Concat(how, "\n\n", text3, "\n\n", giver.Name, " asks you to hunt them down within ", days, " days, and offers ", reward, " gold for it.");
		Later.Run(delegate
		{
			Pace.Inquiry(new InquiryData("Outlaws near " + v.Settlement.Name, text, isAffirmativeOptionShown: true, isNegativeOptionShown: true, "Ride them down", "Not now", delegate
			{
				StartErrand(giver, v, name, men, reward, days);
			}, null, string.Empty), pause: true);
		});
	}

	private void KnightTakesIt(Hero k, Hero giver, Village v, string name, int days)
	{
		_huntKnightId = k.StringId;
		Cfg.Say(string.Concat(k.Name, " takes it up: the company rides for ", v.Settlement.Name, "."));
		try
		{
			if (Follow.I.IsFollowing(k))
			{
				KnightMind.I.SetPlan(k, "patrol", v.Settlement, 1.8f, string.Concat("riding down ", name, " near ", v.Settlement.Name, " at ", giver.Name, "'s asking"), promised: true, days, 6.0);
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("errand plan: " + ex.Message);
		}
		Aii.Note(k, string.Concat(giver.Name, " asked you to ride down ", name, ", outlaws preying on the smallfolk around ", v.Settlement.Name, ", and your squire ", Hero.MainHero.Name, " urged you to take it up. You have: your company rides there to hunt them, your squire with you."));
	}

	internal bool StartErrand(Hero giver, Village v, string name, int men, int reward, int days)
	{
		_huntKnightId = string.Empty;
		try
		{
			Clan clan = BanditClanFor(v.Settlement);
			if (clan == null)
			{
				Cfg.Log("Errand: no bandit clan.");
				return false;
			}
			CampaignVec2 gatePosition = v.Settlement.GatePosition;
			CampaignVec2 initialPosition = new CampaignVec2(gatePosition.ToVec2() + new Vec2(MBRandom.RandomFloat * 4f - 2f, MBRandom.RandomFloat * 4f - 2f), isOnLand: true);
			Hideout hideout = (from h in Hideout.All
				where h != null && h.Settlement != null
				orderby h.Settlement.GetPosition2D.DistanceSquared(v.Settlement.GetPosition2D)
				select h).FirstOrDefault();
			string stringId = "wk_outlaws_" + MBRandom.RandomInt(1000000);
			MobileParty mobileParty = ((hideout == null) ? BanditPartyComponent.CreateLooterParty(stringId, clan, v.Settlement, isBossParty: false, clan.DefaultPartyTemplate, initialPosition) : BanditPartyComponent.CreateBanditParty(stringId, clan, hideout, isBossParty: false, clan.DefaultPartyTemplate, initialPosition));
			if (mobileParty == null)
			{
				Cfg.Log("Errand: could not spawn the band.");
				return false;
			}
			List<CharacterObject> list = (from e in mobileParty.MemberRoster.GetTroopRoster()
				where e.Character != null && !e.Character.IsHero
				select e.Character).Distinct().ToList();
			if (list.Count == 0 && clan.BasicTroop != null)
			{
				list.Add(clan.BasicTroop);
			}
			int num = 0;
			while (mobileParty.MemberRoster.TotalManCount < men && list.Count > 0 && num++ < 200)
			{
				mobileParty.MemberRoster.AddToCounts(list[MBRandom.RandomInt(list.Count)], 1);
			}
			mobileParty.Party.SetCustomName(new TextObject("{=!}" + Cap(name)));
			mobileParty.SetMovePatrolAroundPoint(gatePosition, MobileParty.NavigationType.Default);
			try
			{
				mobileParty.Ai.SetDoNotMakeNewDecisions(doNotMakeNewDecisions: true);
			}
			catch
			{
			}
			if (!RotEnlist.IsEnlisted && SquiresKnight() == null)
			{
				try
				{
					mobileParty.IgnoreByOtherPartiesTill(CampaignTime.DaysFromNow(days));
				}
				catch
				{
				}
			}
			_huntPartyId = mobileParty.StringId;
			_huntGiverId = giver.StringId;
			_huntVillageId = v.Settlement.StringId;
			_huntName = name;
			_huntDeadlineDay = (int)CampaignTime.Now.ToDays + days;
			_huntReward = reward;
			_huntMen = mobileParty.MemberRoster.TotalManCount;
			Cfg.Log(string.Concat("Errand: ", name, " (", _huntMen, ") near ", v.Settlement.Name, " for ", giver.Name, ", ", reward, "g, ", days, "d"));
			Cfg.Say(string.Concat(Cap(name), " are near ", v.Settlement.Name, ". Hunt them down."));
			World.Remember(string.Concat(giver.Name, " asked ", Hero.MainHero.Name, " to hunt down ", name, " near ", v.Settlement.Name, "."), new Hero[1] { giver });
			return true;
		}
		catch (Exception ex)
		{
			Cfg.Log("errand start: " + ex);
			return false;
		}
	}

	internal static string Cap(string s)
	{
		return (!string.IsNullOrEmpty(s)) ? (char.ToUpperInvariant(s[0]) + s.Substring(1)) : s;
	}

	internal static Clan BanditClanFor(Settlement near)
	{
		try
		{
			List<Clan> list = Clan.BanditFactions.Where((Clan c) => c != null && !c.IsEliminated).ToList();
			if (list.Count == 0)
			{
				return null;
			}
			Hideout hideout = (from x in Hideout.All
				where x != null && x.Settlement != null && x.Settlement.Culture != null
				orderby x.Settlement.GetPosition2D.DistanceSquared(near.GetPosition2D)
				select x).FirstOrDefault();
			Clan clan = Company.OutlawClan(near ?? hideout?.Settlement);
			return clan ?? list.FirstOrDefault((Clan c) => c.StringId.Contains("looter")) ?? list[0];
		}
		catch
		{
			return null;
		}
	}

	internal void ErrandBattle(MapEvent me)
	{
		if (string.IsNullOrEmpty(_huntPartyId) || me == null || !me.HasWinner)
		{
			return;
		}
		bool flag = false;
		bool flag2 = false;
		BattleSideEnum[] array = new BattleSideEnum[2]
		{
			BattleSideEnum.Attacker,
			BattleSideEnum.Defender
		};
		foreach (BattleSideEnum battleSideEnum in array)
		{
			MapEventSide mapEventSide = me.GetMapEventSide(battleSideEnum);
			if (mapEventSide != null && mapEventSide.Parties.Any((MapEventParty p) => p != null && p.Party != null && p.Party.MobileParty != null && p.Party.MobileParty.StringId == _huntPartyId))
			{
				flag = true;
				MapEventSide mapEventSide2 = me.GetMapEventSide((battleSideEnum != BattleSideEnum.Attacker) ? BattleSideEnum.Attacker : BattleSideEnum.Defender);
				MobileParty ridden = ((!RotEnlist.IsEnlisted || RotEnlist.EnlistedHero == null) ? null : RotEnlist.EnlistedHero.PartyBelongedTo);
				flag2 = (me.IsPlayerMapEvent || (mapEventSide2 != null && mapEventSide2.Parties.Any((MapEventParty p) => p != null && p.Party != null && (p.Party == PartyBase.MainParty || (ridden != null && p.Party.MobileParty == ridden))))) && me.WinningSide != battleSideEnum;
			}
		}
		if (flag && flag2)
		{
			Later.Run(ErrandSuccess);
		}
	}

	internal void ErrandSuccess()
	{
		Hero giver = Ported.H(_huntGiverId);
		Settlement v = Settlement.Find(_huntVillageId);
		string name = _huntName;
		int reward = _huntReward;
		Hero knight = Ported.H(_huntKnightId);
		_huntKnightId = string.Empty;
		_huntPartyId = string.Empty;
		if (giver != null && giver.Gold > 0)
		{
			int num = Math.Min(reward, giver.Gold);
			giver.ChangeHeroGold(-num);
		}
		int share = ((knight == null) ? reward : (reward / 3));
		if (knight != null)
		{
			try
			{
				knight.ChangeHeroGold(reward - share);
			}
			catch
			{
			}
		}
		GiveGoldAction.ApplyBetweenCharacters(null, Hero.MainHero, share);
		if (giver != null)
		{
			ChangeRelationAction.ApplyPlayerRelation(giver, Cfg.S.OutlawRelationReward);
		}
		int n = Cfg.S.DeedsPerOutlawHunt + ((_huntMen >= 30) ? 1 : 0);
		Ported.AddDeeds(n, "hunted down " + name + ((v == null) ? string.Empty : (" near " + v.Name)));
		try
		{
			World.I.Tell("hunted down " + name + ((v == null) ? string.Empty : (" near " + v.Name)), 1, null, v);
		}
		catch
		{
		}
		EarnMerit(1, "outlaw errand");
		Cfg.Log("Errand done: " + name);
		Later.Run(delegate
		{
			Pace.Inquiry(new InquiryData("The smallfolk sleep easier", Cap(name) + " are no more. " + ((knight != null) ? ((giver == null) ? string.Concat(knight.Name, " gives you a squire's share: ", share, " gold.") : string.Concat(giver.Name, " sends ", reward, " gold and his thanks to ", knight.Name, ", who gives you a squire's share: ", share, ".")) : ((giver == null) ? (reward + " gold is yours.") : string.Concat(giver.Name, " sends ", reward, " gold, and his thanks."))) + ((v == null) ? string.Empty : string.Concat("\n\nIn ", v.Name, " they will remember who rode to their aid.")), isAffirmativeOptionShown: true, isNegativeOptionShown: false, "Good", null, null, null, string.Empty), pause: true);
		});
		World.Remember(string.Concat(Hero.MainHero.Name, " hunted down ", name, (v == null) ? string.Empty : (" near " + v.Name), (giver == null) ? string.Empty : string.Concat(" at ", giver.Name, "'s request"), "."), (giver == null) ? null : new Hero[1] { giver });
		if (Cfg.S.SyncToAIInfluence)
		{
			AII.LocalNews(v, string.Concat(Hero.MainHero.Name, " and their company rode down ", name, ", who had been preying on the smallfolk here."));
		}
	}

	internal void ErrandDaily()
	{
		int num = (int)CampaignTime.Now.ToDays;
		if (!string.IsNullOrEmpty(_huntPartyId))
		{
			MobileParty huntParty = HuntParty;
			if (huntParty == null || !huntParty.IsActive)
			{
				Cfg.Log("Errand: " + _huntName + " gone (not by you).");
				Cfg.Say(Cap(_huntName) + " have been dealt with by others.");
				_huntPartyId = string.Empty;
			}
			else if (num > _huntDeadlineDay)
			{
				Cfg.Say("You failed to hunt down " + _huntName + " in time.");
				Hero hero = Ported.H(_huntGiverId);
				if (hero != null)
				{
					ChangeRelationAction.ApplyPlayerRelation(hero, -3);
				}
				try
				{
					huntParty.Ai.SetDoNotMakeNewDecisions(doNotMakeNewDecisions: false);
				}
				catch
				{
				}
				_huntPartyId = string.Empty;
			}
		}
		else if (Cfg.S.OutlawErrands && Cfg.S.OutlawRiderEveryDays > 0 && num - _lastErrandDay >= Math.Max(Cfg.S.OutlawRiderEveryDays, Cfg.S.OutlawErrandGapDays) && MBRandom.RandomFloat < 0.3f && Mission.Current == null)
		{
			OfferErrand(null, "A rider finds your company on the road, his horse lathered.");
		}
	}

	internal void AddRewardMenus(CampaignGameStarter starter)
	{
		string[] array = new string[3] { "village", "town", "castle" };
		foreach (string text in array)
		{
			string text2 = text;
			starter.AddGameMenuOption(text2, "wk_ask_outlaws_" + text2, "{=!}Ask about outlaws troubling the land", delegate(MenuCallbackArgs a)
			{
				if (!Cfg.S.OutlawErrands)
				{
					return false;
				}
				a.optionLeaveType = GameMenuOption.LeaveType.Mission;
				string text3 = ErrandRefusal(asked: true) ?? (((int)CampaignTime.Now.ToDays - _lastAskDay >= 2) ? null : "You asked recently. Give it a day or two.");
				if (text3 != null)
				{
					a.IsEnabled = false;
					a.Tooltip = new TextObject("{=!}" + text3);
				}
				return true;
			}, delegate
			{
				_lastAskDay = (int)CampaignTime.Now.ToDays;
				Later.Run(delegate
				{
					OfferErrand(null, "The talk at the well is all of one thing.", asked: true);
				});
			});
		}
		starter.AddGameMenuOption("town", "wk_armorer", "{=!}Visit the armorer (commission arms)", delegate(MenuCallbackArgs a)
		{
			if (!Cfg.S.Armorer)
			{
				return false;
			}
			a.optionLeaveType = GameMenuOption.LeaveType.Trade;
			return true;
		}, delegate
		{
			Later.Run(ShowArmorer);
		});
		starter.AddGameMenuOption("town", "wk_armorer_collect", "{=!}{WK_COLLECT}", delegate(MenuCallbackArgs a)
		{
			Settlement here = Settlement.CurrentSettlement;
			List<string> list = _orders.Where((string o) => o.Split('|').Length == 4 && here != null && o.Split('|')[2] == here.StringId).ToList();
			if (list.Count == 0)
			{
				return false;
			}
			a.optionLeaveType = GameMenuOption.LeaveType.Trade;
			int num = list.Count((string o) => int.Parse(o.Split('|')[3]) <= (int)CampaignTime.Now.ToDays);
			MBTextManager.SetTextVariable("WK_COLLECT", (num <= 0) ? "Ask after your commission" : ("Collect your commission (" + num + " ready)"));
			return true;
		}, delegate
		{
			Later.Run(Collect);
		});
	}

	internal static bool Fair(ItemObject i)
	{
		if (i == null || i.Value <= 0)
		{
			return false;
		}
		if (i.Name != null && Forbidden.IsMatch(i.Name.ToString() + " " + i.StringId))
		{
			return false;
		}
		ArmorComponent armorComponent = i.ArmorComponent;
		if (i.ItemType == ItemObject.ItemTypeEnum.Shield)
		{
			return true;
		}
		if (armorComponent == null)
		{
			return false;
		}
		int num = Math.Max(Math.Max(armorComponent.HeadArmor, armorComponent.BodyArmor), Math.Max(armorComponent.ArmArmor, armorComponent.LegArmor));
		if ((i.ItemType == ItemObject.ItemTypeEnum.BodyArmor || i.ItemType == ItemObject.ItemTypeEnum.Cape) && i.Weight < 2f && num > 22)
		{
			return false;
		}
		return i.ItemType switch
		{
			ItemObject.ItemTypeEnum.BodyArmor => armorComponent.BodyArmor <= Cfg.S.ArmorerMaxBody, 
			ItemObject.ItemTypeEnum.HeadArmor => armorComponent.HeadArmor <= Cfg.S.ArmorerMaxHead, 
			ItemObject.ItemTypeEnum.HandArmor => armorComponent.ArmArmor <= 24, 
			ItemObject.ItemTypeEnum.LegArmor => armorComponent.LegArmor <= 25, 
			ItemObject.ItemTypeEnum.Cape => armorComponent.BodyArmor <= 18 && armorComponent.ArmArmor <= 12, 
			_ => false, 
		};
	}

	internal static bool WeaponType(ItemObject i)
	{
		ItemObject.ItemTypeEnum itemType = i.ItemType;
		return itemType == ItemObject.ItemTypeEnum.OneHandedWeapon || itemType == ItemObject.ItemTypeEnum.TwoHandedWeapon || itemType == ItemObject.ItemTypeEnum.Polearm || itemType == ItemObject.ItemTypeEnum.Bow || itemType == ItemObject.ItemTypeEnum.Crossbow;
	}

	internal static bool FairWeapon(ItemObject i)
	{
		if (i == null || i.Value <= 0 || !WeaponType(i) || i.WeaponComponent == null)
		{
			return false;
		}
		if (i.Name != null && Forbidden.IsMatch(i.Name.ToString() + " " + i.StringId))
		{
			return false;
		}
		if ((int)(i.Tier + 1) > Cfg.S.ArmorerMaxWeaponTier)
		{
			return false;
		}
		if (i.IsCivilian && i.ItemType != ItemObject.ItemTypeEnum.OneHandedWeapon)
		{
			return false;
		}
		return true;
	}

	internal static string WeaponGroup(ItemObject i)
	{
		return i.ItemType switch
		{
			ItemObject.ItemTypeEnum.OneHandedWeapon => "Swords, axes and maces", 
			ItemObject.ItemTypeEnum.TwoHandedWeapon => "Greatswords and great axes", 
			ItemObject.ItemTypeEnum.Polearm => "Lances and spears", 
			_ => "Bows and crossbows", 
		};
	}

	internal static string WeaponStats(ItemObject it)
	{
		WeaponComponentData primaryWeapon = it.PrimaryWeapon;
		if (primaryWeapon == null)
		{
			return string.Empty;
		}
		List<string> list = new List<string>();
		if (primaryWeapon.SwingDamage > 0)
		{
			list.Add("swing " + primaryWeapon.SwingDamage);
		}
		if (primaryWeapon.ThrustDamage > 0)
		{
			list.Add("thrust " + primaryWeapon.ThrustDamage);
		}
		if (primaryWeapon.SwingSpeed > 0 && primaryWeapon.SwingDamage > 0)
		{
			list.Add("speed " + primaryWeapon.SwingSpeed);
		}
		else if (primaryWeapon.ThrustSpeed > 0)
		{
			list.Add("speed " + primaryWeapon.ThrustSpeed);
		}
		if (primaryWeapon.WeaponLength > 0 && (it.ItemType == ItemObject.ItemTypeEnum.Polearm || it.ItemType == ItemObject.ItemTypeEnum.TwoHandedWeapon || it.ItemType == ItemObject.ItemTypeEnum.OneHandedWeapon))
		{
			list.Add("reach " + primaryWeapon.WeaponLength);
		}
		if ((it.ItemType == ItemObject.ItemTypeEnum.Bow || it.ItemType == ItemObject.ItemTypeEnum.Crossbow) && primaryWeapon.MissileSpeed > 0)
		{
			list.Add("draw " + primaryWeapon.MissileSpeed);
		}
		return (list.Count <= 0) ? string.Empty : (" [" + string.Join(", ", list) + "]");
	}

	internal static string Family(ItemObject i)
	{
		Match match = Regex.Match(i.StringId ?? string.Empty, "^[a-z]+");
		return (!match.Success) ? string.Empty : match.Value;
	}

	internal static bool ArmorType(ItemObject i)
	{
		ItemObject.ItemTypeEnum itemType = i.ItemType;
		return itemType == ItemObject.ItemTypeEnum.HeadArmor || itemType == ItemObject.ItemTypeEnum.BodyArmor || itemType == ItemObject.ItemTypeEnum.LegArmor || itemType == ItemObject.ItemTypeEnum.HandArmor || itemType == ItemObject.ItemTypeEnum.Cape || itemType == ItemObject.ItemTypeEnum.Shield;
	}

	internal static string Pretty(string fam)
	{
		return fam switch
		{
			"dayne" => "House Dayne (Starfall)", 
			"dorne" => "Dornish", 
			"martell" => "House Martell", 
			"yronwood" => "House Yronwood", 
			_ => char.ToUpperInvariant(fam[0]) + fam.Substring(1), 
		};
	}

	internal void ShowArmorer()
	{
		Settlement town = Settlement.CurrentSettlement;
		if (town == null)
		{
			return;
		}
		List<ItemObject> source = AllItems().Where(ArmorType).ToList();
		List<ItemObject> wish = (from i in Wishlist()
			where !Owns(i) && (ArmorType(i) || (Cfg.S.ArmorerWeapons && WeaponType(i)))
			select i).ToList();
		List<KeyValuePair<string, List<ItemObject>>> sets = new List<KeyValuePair<string, List<ItemObject>>>();
		if (wish.Count > 0)
		{
			sets.Add(new KeyValuePair<string, List<ItemObject>>("Your wishlist", wish));
		}
		List<ItemObject> source2 = source.Where((ItemObject i) => i.Culture == town.Culture && Fair(i) && !Owns(i)).ToList();
		foreach (IGrouping<string, ItemObject> item in (from g in source2.GroupBy(Family)
			where g.Key.Length > 2 && !NotASet.Contains(g.Key) && g.Count() >= 2
			orderby g.Key == "dayne" descending
			select g).ThenByDescending(Enumerable.Count))
		{
			sets.Add(new KeyValuePair<string, List<ItemObject>>(Pretty(item.Key), (from i in item
				orderby (int)i.ItemType, i.Value
				select i).ToList()));
		}
		List<ItemObject> list = (from i in source2
			where !sets.Skip((wish.Count > 0) ? 1 : 0).Any((KeyValuePair<string, List<ItemObject>> sx) => sx.Value.Contains(i))
			orderby (int)i.ItemType, i.Value descending
			select i).Take(10).ToList();
		if (list.Count > 0)
		{
			sets.Add(new KeyValuePair<string, List<ItemObject>>("The armorer's own work", list));
		}
		if (Cfg.S.ArmorerWeapons)
		{
			List<ItemObject> source3 = (from i in AllItems()
				where FairWeapon(i) && !Owns(i)
				select i).ToList();
			List<ItemObject> list2 = source3.Where((ItemObject i) => i.Culture == town.Culture).ToList();
			foreach (IGrouping<string, ItemObject> item2 in from g in ((list2.Count < 4) ? source3.Where((ItemObject i) => i.Culture == town.Culture || i.Culture == null || (i.Culture.StringId ?? string.Empty).Contains("neutral")).ToList() : list2).GroupBy(WeaponGroup)
				orderby (!(g.Key == "Swords, axes and maces")) ? ((g.Key == "Lances and spears") ? 1 : ((!(g.Key == "Greatswords and great axes")) ? 3 : 2)) : 0
				select g)
			{
				sets.Add(new KeyValuePair<string, List<ItemObject>>("Weaponsmith: " + item2.Key, (from i in item2
					orderby (int)i.Tier descending, i.Value descending
					select i).Take(12).ToList()));
			}
		}
		if (sets.Count == 0)
		{
			Pace.Inquiry(new InquiryData("The armorer", "\"Nothing I could make you that you haven't already got.\"", isAffirmativeOptionShown: true, isNegativeOptionShown: false, "Leave", null, null, null, string.Empty), pause: true);
			return;
		}
		List<InquiryElement> inquiryElements = sets.Select((KeyValuePair<string, List<ItemObject>> kv, int i) => new InquiryElement(i, kv.Key + " (" + kv.Value.Count + " pieces)", null, isEnabled: true, string.Join("\n", from x in kv.Value.Take(8)
			select x.Name.ToString()) + ((kv.Value.Count <= 8) ? string.Empty : "\n..."))).ToList();
		Pace.Multi(new MultiSelectionInquiryData("The armorer of " + town.Name, "The forge is hot and the master looks you over. \"Whose colors will you wear?\"" + ((wish.Count != 0) ? string.Empty : "\n\n(Tip: put the pieces you want in Gear wishlist, and he'll offer them first.)"), inquiryElements, isExitShown: true, 1, 1, "Look at these", "Leave", delegate(List<InquiryElement> sel)
		{
			if (sel != null && sel.Count != 0)
			{
				KeyValuePair<string, List<ItemObject>> kv2 = sets[(int)sel[0].Identifier];
				Later.Run(delegate
				{
					ShowPieces(kv2.Key, kv2.Value);
				});
			}
		}, null, string.Empty), pause: true);
	}

	internal void ShowPieces(string setName, List<ItemObject> pieces)
	{
		Settlement currentSettlement = Settlement.CurrentSettlement;
		if (currentSettlement == null)
		{
			return;
		}
		List<InquiryElement> list = new List<InquiryElement>();
		List<Tuple<ItemObject, bool>> picks = new List<Tuple<ItemObject, bool>>();
		int num = 0;
		foreach (ItemObject item in pieces.Take(12))
		{
			ArmorComponent armorComponent = item.ArmorComponent;
			string text = ((armorComponent != null) ? (" [" + string.Join(" ", new string[4]
			{
				(armorComponent.HeadArmor <= 0) ? null : ("head " + armorComponent.HeadArmor),
				(armorComponent.BodyArmor <= 0) ? null : ("body " + armorComponent.BodyArmor),
				(armorComponent.ArmArmor <= 0) ? null : ("arms " + armorComponent.ArmArmor),
				(armorComponent.LegArmor <= 0) ? null : ("legs " + armorComponent.LegArmor)
			}.Where((string x) => x != null)) + "]") : string.Empty);
			if (armorComponent == null)
			{
				text = WeaponStats(item);
			}
			bool[] array = new bool[2] { false, true };
			foreach (bool flag in array)
			{
				int num2 = Price(item, flag);
				int num3 = Days(item, flag);
				picks.Add(Tuple.Create(item, flag));
				list.Add(new InquiryElement(num++, string.Concat((!flag) ? string.Empty : "Masterwork ", item.Name, " - ", num2, " gold, ", num3, " days"), null, Hero.MainHero.Gold >= num2, string.Concat(item.Name, text, ", weight ", item.Weight.ToString("0.#"), "\n", (!flag) ? "Good, honest work." : "Made by the master himself, with his best steel and care.", "\nPay now; collect it here when it's ready.")));
			}
		}
		Pace.Multi(new MultiSelectionInquiryData(setName, "\"Which piece?\"", list, isExitShown: true, 1, 1, "Commission it", "Back", delegate(List<InquiryElement> sel)
		{
			if (sel != null && sel.Count != 0)
			{
				Tuple<ItemObject, bool> p = picks[(int)sel[0].Identifier];
				Later.Run(delegate
				{
					Commission(p.Item1, p.Item2);
				});
			}
		}, delegate
		{
			Later.Run(ShowArmorer);
		}, string.Empty), pause: true);
	}

	internal static ItemModifier Masterwork(ItemObject it)
	{
		try
		{
			return (from m in ((it.ItemComponent == null) ? null : it.ItemComponent.ItemModifierGroup)?.ItemModifiers
				where m != null && m.PriceMultiplier > 1f
				orderby m.PriceMultiplier descending
				select m).FirstOrDefault();
		}
		catch
		{
			return null;
		}
	}

	internal static int Price(ItemObject it, bool master)
	{
		float num = Cfg.S.ArmorerPriceFactor * (1f - ((World.Me == null) ? 0f : Company.I.ArmorerDiscount));
		if (master)
		{
			num *= Masterwork(it)?.PriceMultiplier ?? 1.6f;
		}
		return Math.Max(50, (int)((float)it.Value * num));
	}

	internal static int Days(ItemObject it, bool master)
	{
		return Math.Max(2, 2 + (int)it.Tier * 2 + (master ? 4 : 0));
	}

	internal void Commission(ItemObject it, bool master)
	{
		Settlement currentSettlement = Settlement.CurrentSettlement;
		if (currentSettlement != null)
		{
			int num = Price(it, master);
			if (Hero.MainHero.Gold < num)
			{
				Cfg.Say("You can't afford that.");
				return;
			}
			GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, num);
			ItemModifier itemModifier = ((!master) ? null : Masterwork(it));
			int num2 = (int)CampaignTime.Now.ToDays + Days(it, master);
			_orders.Add(it.StringId + "|" + ((itemModifier == null) ? string.Empty : itemModifier.StringId) + "|" + currentSettlement.StringId + "|" + num2);
			Cfg.Log(string.Concat("Commissioned ", (!master) ? string.Empty : "masterwork ", it.StringId, " at ", currentSettlement.Name, " for ", num, ", ready day ", num2));
			Pace.Inquiry(new InquiryData("The armorer of " + currentSettlement.Name, string.Concat("\"", (!master) ? string.Empty : "I'll make it myself. ", "Come back in ", Days(it, master), " days.\"\n\nYour ", (!master) ? string.Empty : "masterwork ", it.Name, " will be waiting here."), isAffirmativeOptionShown: true, isNegativeOptionShown: false, "Good", null, null, null, string.Empty), pause: true);
		}
	}

	internal void Collect()
	{
		Settlement currentSettlement = Settlement.CurrentSettlement;
		if (currentSettlement == null)
		{
			return;
		}
		int num = (int)CampaignTime.Now.ToDays;
		List<string> list = new List<string>();
		int num2 = 0;
		foreach (string item in _orders.ToList())
		{
			string[] array = item.Split('|');
			if (array.Length != 4 || array[2] != currentSettlement.StringId)
			{
				continue;
			}
			if (int.Parse(array[3]) > num)
			{
				num2 = Math.Max(num2, int.Parse(array[3]) - num);
				continue;
			}
			ItemObject @object = MBObjectManager.Instance.GetObject<ItemObject>(array[0]);
			if (@object == null)
			{
				_orders.Remove(item);
				continue;
			}
			ItemModifier itemModifier = ((!string.IsNullOrEmpty(array[1])) ? MBObjectManager.Instance.GetObject<ItemModifier>(array[1]) : null);
			MobileParty.MainParty.ItemRoster.AddToCounts(new EquipmentElement(@object, itemModifier), 1);
			list.Add(((itemModifier == null) ? string.Empty : string.Concat(itemModifier.Name, " ")) + @object.Name);
			if (itemModifier != null)
			{
				try
				{
					Intrigue.I.Artifact(@object, string.Concat(itemModifier.Name, " ", @object.Name, " of ", currentSettlement.Name), "made to measure by the armorer of " + currentSettlement.Name);
				}
				catch
				{
				}
			}
			_orders.Remove(item);
		}
		string text = ((list.Count <= 0) ? ("\"Not yet. " + num2 + " more days.\"") : ("The master sets it before you: " + string.Join(", ", list) + ".\n\n(In your inventory.)" + ((num2 <= 0) ? string.Empty : ("\n\nThe rest needs " + num2 + " more days."))));
		Pace.Inquiry(new InquiryData("The armorer of " + currentSettlement.Name, text, isAffirmativeOptionShown: true, isNegativeOptionShown: false, "Good", null, null, null, string.Empty), pause: true);
		if (list.Count > 0)
		{
			Cfg.Log("Collected: " + string.Join(", ", list));
		}
	}

	public static void RegisterRewardActions()
	{
		try
		{
			if (AppDomain.CurrentDomain.GetAssemblies().Any((Assembly a) => a.GetName().Name == "AIInfluence.Modding"))
			{
				RegImpl();
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("reward actions: " + ex.Message);
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void RegImpl()
	{
		Mender.Register("WesterosKings", new ModAction
		{
			Name = "give_squire_gift",
			Usage = "give_squire_gift:kind=<horse|armor|weapon|shield>;reason=<why you give it>",
			Description = "Give the player a gift of a horse, armor, a weapon or a shield, as a lord or knight rewarding real service or a great deed. Rare: only when truly earned. You pay for it.",
			IsAvailable = delegate(PromptTurn t)
			{
				try
				{
					World me4 = World.Me;
					Hero hero4 = ((t == null || t.Speaker == null || !t.Speaker.IsHero) ? null : Hero.FindFirst((Hero x) => x.StringId == t.Speaker.Id));
					return me4 != null && hero4 != null && (hero4.IsLord || Ported.KnightPublic(hero4)) && I.GiftRefusal(hero4) == null;
				}
				catch
				{
					return false;
				}
			},
			Execute = delegate(ModActionCall c)
			{
				string id2 = ((c.Line == null) ? null : c.Line.SpeakerId);
				string kind = Aii.Arg(c.Raw, c.Get, "kind") ?? Aii.Body(c.Raw);
				string reason = Aii.Arg(c.Raw, c.Get, "reason");
				AiiQ.Enqueue(delegate
				{
					World me3 = World.Me;
					Hero hero3 = Hero.FindFirst((Hero x) => x.StringId == id2);
					if (me3 != null && hero3 != null)
					{
						I.GiveGift(hero3, kind, reason);
					}
				});
			}
		});
		Mender.Register("WesterosKings", new ModAction
		{
			Name = "ask_squire_to_hunt_outlaws",
			Usage = "ask_squire_to_hunt_outlaws",
			Description = "Ask the player to hunt down a band of outlaws troubling your lands or the smallfolk nearby. A real band will appear near a village.",
			IsAvailable = delegate(PromptTurn t)
			{
				try
				{
					World me2 = World.Me;
					Hero hero2 = ((t == null || t.Speaker == null || !t.Speaker.IsHero) ? null : Hero.FindFirst((Hero x) => x.StringId == t.Speaker.Id));
					return me2 != null && hero2 != null && hero2.IsLord && MayAskYou(hero2) && I.ErrandRefusal() == null;
				}
				catch
				{
					return false;
				}
			},
			Execute = delegate(ModActionCall c)
			{
				string id = ((c.Line == null) ? null : c.Line.SpeakerId);
				AiiQ.Enqueue(delegate
				{
					World me = World.Me;
					Hero hero = Hero.FindFirst((Hero x) => x.StringId == id);
					if (me != null)
					{
						I.OfferErrand(hero, (hero == null) ? string.Empty : string.Concat(hero.Name, " lowers his voice."));
					}
				});
			}
		});
		Cfg.Log("AI Influence: give_squire_gift and ask_squire_to_hunt_outlaws offered.");
	}
}
