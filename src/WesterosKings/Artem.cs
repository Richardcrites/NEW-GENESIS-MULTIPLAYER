using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace WesterosKings;

internal static class Artem
{
	private static Type _t;

	private static bool _looked;

	private const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

	private static readonly Dictionary<string, string> Method = new Dictionary<string, string>
	{
		{ "boar", "CreateAnimalPartyBoar" },
		{ "deer", "CreateAnimalPartyDeer" },
		{ "bear", "CreateAnimalPartyBear" },
		{ "wolf", "CreateAnimalPartyWolf" },
		{ "snowbear", "CreateAnimalPartyPolarBear" },
		{ "lion", "CreateAnimalPartyLion" },
		{ "hyena", "CreateAnimalPartyHyena" }
	};

	private static Type T
	{
		get
		{
			if (!_looked)
			{
				_looked = true;
				try
				{
					_t = AccessTools.TypeByName("ArtemsHunts.HuntsBehavior");
				}
				catch
				{
				}
			}
			return _t;
		}
	}

	private static object Inst
	{
		get
		{
			try
			{
				return (!(T == null) && Campaign.Current != null) ? typeof(Campaign).GetMethod("GetCampaignBehavior").MakeGenericMethod(T).Invoke(Campaign.Current, null) : null;
			}
			catch
			{
				return null;
			}
		}
	}

	internal static bool Available => Cfg.S.Hunts && Inst != null;

	private static bool Aggro(string b)
	{
		int result;
		switch (b)
		{
		default:
			result = ((b == "hyena") ? 1 : 0);
			break;
		case "wolf":
		case "snowbear":
		case "lion":
			result = 1;
			break;
		}
		return (byte)result != 0;
	}

	internal static MobileParty Spawn(string beast, Settlement home, Vec2 near)
	{
		try
		{
			object inst = Inst;
			if (inst == null || home == null || !Method.ContainsKey(beast))
			{
				return null;
			}
			Clan clan = T.GetMethod((!Aggro(beast)) ? "GetAnimalClan" : "GetAnimalClanAggro", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(inst, null) as Clan;
			if (clan == null)
			{
				return null;
			}
			HashSet<MobileParty> before = new HashSet<MobileParty>(MobileParty.All.Where((MobileParty p) => p.ActualClan == clan));
			Vec2 pos = near + new Vec2(MBRandom.RandomFloat * 6f - 3f, MBRandom.RandomFloat * 6f - 3f);
			MethodInfo method = T.GetMethod(Method[beast], BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (method == null)
			{
				Cfg.Log("Artem: no " + Method[beast] + " in this version");
				return null;
			}
			method.Invoke(inst, new object[4]
			{
				home,
				clan,
				TroopRoster.CreateDummyTroopRoster(),
				new CampaignVec2(pos, isOnLand: true)
			});
			MobileParty mobileParty = MobileParty.All.FirstOrDefault((MobileParty p) => p.ActualClan == clan && !before.Contains(p));
			Cfg.Log(string.Concat("Hunt: spawned ", beast, " near ", home.Name, (mobileParty == null) ? " (party not found)" : string.Empty));
			return mobileParty;
		}
		catch (Exception ex)
		{
			Cfg.Log("Artem spawn: " + ex.Message);
			return null;
		}
	}

	internal static bool IsBeasts(PartyBase p)
	{
		try
		{
			Clan clan = ((p == null || p.MobileParty == null) ? null : p.MobileParty.ActualClan);
			return clan != null && clan.StringId != null && clan.StringId.StartsWith("wildanimals");
		}
		catch
		{
			return false;
		}
	}

	internal static string BeastOf(TroopRoster r)
	{
		if (r == null)
		{
			return null;
		}
		foreach (TroopRosterElement item in r.GetTroopRoster())
		{
			switch ((item.Character == null) ? string.Empty : item.Character.StringId)
			{
			case "hog_rider":
				return "boar";
			case "deer_rider":
				return "deer";
			case "wolf_rider":
				return "wolf";
			case "polar_bear_rider":
				return "snowbear";
			case "bear_rider":
			case "black_bear_rider":
				return "bear";
			case "lion_rider":
				return "lion";
			case "hyena_rider":
				return "hyena";
			}
		}
		return null;
	}
}
