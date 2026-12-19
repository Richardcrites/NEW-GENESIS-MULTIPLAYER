using System;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace WesterosKings;

internal static class W
{
	public static Hero Me => Hero.MainHero;

	public static MobileParty MyParty => MobileParty.MainParty;

	public static double Hours => CampaignTime.Now.ToHours;

	public static float HourOfDay => (float)(CampaignTime.Now.ToHours % 24.0);

	public static Hero H(string id)
	{
		return (!string.IsNullOrEmpty(id)) ? Hero.FindFirst((Hero h) => h.StringId == id) : null;
	}

	public static Clan C(string id)
	{
		return (!string.IsNullOrEmpty(id)) ? Clan.All.FirstOrDefault((Clan c) => c.StringId == id) : null;
	}

	public static Settlement S(string id)
	{
		return (!string.IsNullOrEmpty(id)) ? Settlement.Find(id) : null;
	}

	public static int Skill(SkillObject s)
	{
		try
		{
			return Hero.MainHero.GetSkillValue(s);
		}
		catch
		{
			return 0;
		}
	}

	public static SkillObject BestMeleeSkill(Hero h)
	{
		return new SkillObject[3]
		{
			DefaultSkills.OneHanded,
			DefaultSkills.TwoHanded,
			DefaultSkills.Polearm
		}.OrderByDescending((SkillObject s) => h.GetSkillValue(s)).First();
	}

	public static int BestMelee(Hero h)
	{
		return h.GetSkillValue(BestMeleeSkill(h));
	}

	public static int Trait(Hero h, TraitObject t)
	{
		try
		{
			return h.GetTraitLevel(t);
		}
		catch
		{
			return 0;
		}
	}

	public static string He(Hero h)
	{
		return (h == null || !h.IsFemale) ? "he" : "she";
	}

	public static string His(Hero h)
	{
		return (h == null || !h.IsFemale) ? "his" : "her";
	}

	public static string Him(Hero h)
	{
		return (h == null || !h.IsFemale) ? "him" : "her";
	}

	public static string Ser(Hero h)
	{
		return (h == null) ? "ser" : ((!h.IsFemale) ? "ser" : "my lady");
	}

	public static Vec2 Pos(MobileParty p)
	{
		return p.GetPosition2D;
	}

	public static float Dist(MobileParty a, MobileParty b)
	{
		return (a != null && b != null) ? a.GetPosition2D.Distance(b.GetPosition2D) : float.MaxValue;
	}

	public static float Dist(MobileParty a, Settlement s)
	{
		return (a != null && s != null) ? a.GetPosition2D.Distance(s.GetPosition2D) : float.MaxValue;
	}

	public static bool AtWar(IFaction a, IFaction b)
	{
		try
		{
			return a != null && b != null && a != b && FactionManager.IsAtWarAgainstFaction(a, b);
		}
		catch
		{
			return false;
		}
	}

	public static bool IsEssos(Settlement s)
	{
		return s != null && Regions.Of(s.Culture) == Region.Other;
	}

	public static Settlement NearestFortOrTown(Vec2 p)
	{
		return (from s in Settlement.All
			where s.IsTown || s.IsCastle
			orderby s.GetPosition2D.DistanceSquared(p)
			select s).FirstOrDefault();
	}

	public static bool InEssos(MobileParty p)
	{
		return IsEssos(p.CurrentSettlement ?? NearestFortOrTown(p.GetPosition2D));
	}

	public static Settlement Here()
	{
		MobileParty mainParty = MobileParty.MainParty;
		return (mainParty != null) ? (mainParty.CurrentSettlement ?? NearestFortOrTown(mainParty.GetPosition2D)) : null;
	}

	public static string NearName(MobileParty p)
	{
		Settlement settlement = p.CurrentSettlement ?? (from x in Settlement.All
			where x.IsTown || x.IsCastle || x.IsVillage
			orderby x.GetPosition2D.DistanceSquared(p.GetPosition2D)
			select x).FirstOrDefault();
		return (settlement == null) ? "the road" : settlement.Name.ToString();
	}

	public static bool Threatened(MobileParty p, float radius = 7f)
	{
		if (p == null)
		{
			return false;
		}
		Vec2 getPosition2D = p.GetPosition2D;
		float num = radius * radius;
		float num2 = Math.Max(1f, p.Party.EstimatedStrength);
		foreach (MobileParty item in MobileParty.All)
		{
			if (item != null && item != p && item.IsActive && item.CurrentSettlement == null && !(item.GetPosition2D.DistanceSquared(getPosition2D) > num) && AtWar(item.MapFaction, p.MapFaction))
			{
				float num3 = ((item.Army == null || item.Army.LeaderParty != item) ? item.Party.EstimatedStrength : item.Army.EstimatedStrength);
				if (num3 > num2 * 0.5f)
				{
					return true;
				}
			}
		}
		return false;
	}

	public static bool HasTourney(Settlement s)
	{
		try
		{
			return s != null && s.IsTown && Campaign.Current.TournamentManager.GetTournamentGame(s.Town) != null;
		}
		catch
		{
			return false;
		}
	}

	public static bool RealmAtWar(IFaction f)
	{
		try
		{
			return f != null && Kingdom.All.Any((Kingdom k) => k != f && !k.IsEliminated && FactionManager.IsAtWarAgainstFaction(f, k));
		}
		catch
		{
			return false;
		}
	}

	public static bool NameListed(Hero h, string list)
	{
		if (h == null)
		{
			return false;
		}
		string text = ((!(h.Name != null)) ? string.Empty : h.Name.ToString());
		string a = ((!(h.FirstName != null)) ? string.Empty : h.FirstName.ToString());
		if (text.StartsWith("Ser ", StringComparison.Ordinal))
		{
			text = text.Substring(4);
		}
		string[] array = (list ?? string.Empty).Split(',');
		foreach (string text2 in array)
		{
			string text3 = text2.Trim();
			if (text3.Length != 0)
			{
				if (string.Equals(text, text3, StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}
				if (text3.IndexOf(' ') < 0 && (string.Equals(a, text3, StringComparison.OrdinalIgnoreCase) || text.StartsWith(text3 + " ", StringComparison.OrdinalIgnoreCase)))
				{
					return true;
				}
				if (text3.IndexOf(' ') > 0 && text.IndexOf(text3, StringComparison.OrdinalIgnoreCase) >= 0)
				{
					return true;
				}
			}
		}
		return false;
	}
}
