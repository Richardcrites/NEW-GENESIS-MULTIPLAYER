using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Localization;

namespace BookTime;

// Bridge to Convivium: Living Feasts, by reflection only (Convivium is optional).
// - The lord you ride with joins a Convivium feast's guest list, so Convivium itself
//   takes him there and seats him.
// - You are let into the hall as his squire, the contribution covered by him.
public static class Convivium
{
	private static bool _looked;

	private static Type _behavior;

	private static PropertyInfo _instance;

	private static FieldInfo _active;

	private static MethodInfo _getActive;

	public static bool Present
	{
		get
		{
			Look();
			return _behavior != null && _active != null;
		}
	}

	private static void Look()
	{
		if (_looked)
		{
			return;
		}
		_looked = true;
		try
		{
			_behavior = AccessTools.TypeByName("ConviviumFeasts.FeastCampaignBehavior");
			if (_behavior != null)
			{
				_instance = AccessTools.Property(_behavior, "Instance");
				_active = AccessTools.Field(_behavior, "_activeFeasts");
				_getActive = AccessTools.Method(_behavior, "GetActiveFeast", new Type[1] { typeof(Settlement) });
			}
			Cfg.Log("Convivium " + ((_behavior != null && _active != null) ? "found: the lord you ride with can be a feast guest." : "not found."));
		}
		catch (Exception ex)
		{
			Cfg.Log("convivium look: " + ex.Message);
		}
	}

	public static void PatchInvite(Harmony h)
	{
		try
		{
			Look();
			MethodInfo methodInfo = ((_behavior == null) ? null : AccessTools.Method(_behavior, "IsPlayerInvited"));
			if (methodInfo != null)
			{
				h.Patch(methodInfo, null, new HarmonyMethod(typeof(Convivium), "InvitedPost"));
				Cfg.Log("Convivium: squires may attend with their lord.");
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("convivium patch: " + ex.Message);
		}
	}

	private static object Instance()
	{
		return (_instance == null) ? null : _instance.GetValue(null);
	}

	private static string S(object rec, string field)
	{
		return (rec == null) ? null : (AccessTools.Field(rec.GetType(), field)?.GetValue(rec) as string);
	}

	private static double D(object rec, string field)
	{
		object obj = ((rec == null) ? null : AccessTools.Field(rec.GetType(), field)?.GetValue(rec));
		return (obj is double num) ? num : 0.0;
	}

	private static ICollection<string> Set(object rec, string field)
	{
		return (rec == null) ? null : (AccessTools.Field(rec.GetType(), field)?.GetValue(rec) as ICollection<string>);
	}

	private static List<object> Feasts()
	{
		List<object> list = new List<object>();
		try
		{
			object obj = Instance();
			if (obj != null && _active != null && _active.GetValue(obj) is IEnumerable enumerable)
			{
				foreach (object item in enumerable)
				{
					if (item != null)
					{
						list.Add(item);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("convivium feasts: " + ex.Message);
		}
		return list;
	}

	private static object FeastAt(Settlement s)
	{
		try
		{
			object obj = Instance();
			if (obj != null && _getActive != null)
			{
				return _getActive.Invoke(obj, new object[1] { s });
			}
		}
		catch
		{
		}
		return Feasts().FirstOrDefault((object r) => S(r, "SettlementId") == s.StringId);
	}

	private static bool IsGuest(object rec, Hero h)
	{
		if (rec == null || h == null)
		{
			return false;
		}
		if (S(rec, "HostHeroId") == h.StringId)
		{
			return true;
		}
		ICollection<string> collection = Set(rec, "GuestHeroIds");
		ICollection<string> collection2 = Set(rec, "ReleasedHeroIds");
		return collection != null && collection.Contains(h.StringId) && (collection2 == null || !collection2.Contains(h.StringId));
	}

	private static Hero Lord()
	{
		MobileParty mobileParty = NightCamp.HostParty();
		return (mobileParty == null || mobileParty == MobileParty.MainParty) ? null : mobileParty.LeaderHero;
	}

	public static bool AddGuest(Settlement s, Hero h)
	{
		try
		{
			if (!Present || s == null || h == null)
			{
				return false;
			}
			object obj = FeastAt(s);
			if (obj == null)
			{
				return false;
			}
			if (IsGuest(obj, h))
			{
				return true;
			}
			ICollection<string> collection = Set(obj, "GuestHeroIds");
			if (collection == null)
			{
				return false;
			}
			collection.Add(h.StringId);
			Set(obj, "ReleasedHeroIds")?.Remove(h.StringId);
			Cfg.Log(string.Concat("Convivium: ", h.Name, " added to the guests of the feast at ", s.Name, "."));
			return true;
		}
		catch (Exception ex)
		{
			Cfg.Log("convivium add guest: " + ex.Message);
			return false;
		}
	}

	// Daily: if a Convivium feast is on within reach, the lord you ride with joins it.
	public static void Daily()
	{
		try
		{
			if (!Present || !Cfg.S.HostToFeasts)
			{
				return;
			}
			MobileParty p = NightCamp.HostParty();
			Hero lord = ((p == null || p == MobileParty.MainParty) ? null : p.LeaderHero);
			if (lord == null || !p.IsActive || p.Army != null || p.MapEvent != null || p.SiegeEvent != null || p.BesiegedSettlement != null || Occasions.Riding(p.StringId))
			{
				return;
			}
			List<object> list = Feasts();
			if (list.Any((object r) => IsGuest(r, lord)))
			{
				return;
			}
			double toHours = CampaignTime.Now.ToHours;
			object best = null;
			Settlement bestS = null;
			Hero bestHost = null;
			float bestDays = float.MaxValue;
			foreach (object item in list)
			{
				Settlement settlement = Settlement.Find(S(item, "SettlementId") ?? string.Empty);
				Hero hero = Hero.FindFirst((Hero x) => x.StringId == S(item, "HostHeroId"));
				if (settlement == null || hero == null || !hero.IsAlive || settlement.IsUnderSiege)
				{
					continue;
				}
				IFaction mapFaction = hero.MapFaction;
				if ((mapFaction != null && lord.MapFaction != null && mapFaction != lord.MapFaction && lord.MapFaction.IsAtWarWith(mapFaction)) || (lord.MapFaction != mapFaction && hero.GetRelation(lord) < 5) || !Occasions.Within(settlement, hero))
				{
					continue;
				}
				float num = ((p.CurrentSettlement == settlement) ? 0f : Occasions.RideDays(p.GetPosition2D, settlement, p.SpeedExplained.ResultNumber, you: false));
				if (!((double)num * 24.0 > D(item, "EndHour") - toHours - 24.0) && num < bestDays)
				{
					best = item;
					bestS = settlement;
					bestHost = hero;
					bestDays = num;
				}
			}
			if (best != null && AddGuest(bestS, lord))
			{
				Cfg.Log(string.Concat("Convivium: ", lord.Name, " rides for ", bestHost.Name, "'s feast at ", bestS.Name, " (", bestDays.ToString("0.0"), " days)."));
				if (Cfg.S.Announce)
				{
					Cfg.Say(string.Concat(lord.Name, " is bidden to ", bestHost.Name, "'s feast at ", bestS.Name, ", and sets out - you ride with him."));
				}
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("convivium daily: " + ex.Message);
		}
	}

	private static void InvitedPost(object __instance, object feast, ref bool __result, ref TextObject reason)
	{
		try
		{
			if (__result || !Cfg.S.HostToFeasts)
			{
				return;
			}
			Hero hero = Lord();
			if (hero == null || !IsGuest(feast, hero))
			{
				return;
			}
			Settlement currentSettlement = Settlement.CurrentSettlement;
			if (currentSettlement == null || S(feast, "SettlementId") != currentSettlement.StringId || hero.CurrentSettlement != currentSettlement)
			{
				return;
			}
			__result = true;
			reason = new TextObject(string.Empty);
			ICollection<string> collection = Set(feast, "PaidAttendeeIds");
			if (collection != null && !collection.Contains(Hero.MainHero.StringId))
			{
				collection.Add(Hero.MainHero.StringId);
				Cfg.Log(string.Concat("Convivium: you attend the feast at ", currentSettlement.Name, " as ", hero.Name, "'s squire."));
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("convivium invite: " + ex.Message);
		}
	}
}
