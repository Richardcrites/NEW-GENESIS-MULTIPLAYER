using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapEvents;

namespace WesterosKings;

public abstract class Ported : WkSystem
{
	internal static int _deeds
	{
		get
		{
			return Squire.I.St.Deeds;
		}
		set
		{
			Squire.I.St.Deeds = value;
		}
	}

	internal static bool _isKnight => Squire.I.St.IsKnight;

	internal static bool _fieldValor
	{
		get
		{
			return Squire.I.St.FieldValor;
		}
		set
		{
			Squire.I.St.FieldValor = value;
		}
	}

	internal static string _knightedBy => Squire.I.St.KnightedBy;

	internal static int _tourneyWins
	{
		get
		{
			return Squire.I.St.TourneyWins;
		}
		set
		{
			Squire.I.St.TourneyWins = value;
		}
	}

	internal static string _houseName => Story.I.St.HouseName;

	internal static Origin Orig => Story.I.Orig;

	internal static Hero H(string id)
	{
		return W.H(id);
	}

	internal static Clan C(string id)
	{
		return W.C(id);
	}

	internal static void AddDeeds(int n, string why)
	{
		Squire.I.AddDeeds(n, why);
	}

	internal static void SyncAIInfluence()
	{
		WkBehavior.RefreshNotes();
	}

	internal static bool KnightPublic(Hero h)
	{
		return Squire.IsKnight(h);
	}

	internal static bool IsHedge(Hero h)
	{
		return Squire.IsHedgeKnight(h);
	}

	internal static bool IsMentor(Hero h)
	{
		return Squire.I.IsMentor(h);
	}

	protected static string Join(params string[] parts)
	{
		List<string> list = parts.Where((string x) => !string.IsNullOrWhiteSpace(x)).ToList();
		return (list.Count != 0) ? string.Join(" ", list) : null;
	}

	public override IEnumerable<Hero> Subjects()
	{
		return Nearby.Heroes();
	}

	protected static bool NotHunt(MapEvent me)
	{
		return !Hunts.IsHunt(me);
	}
}
