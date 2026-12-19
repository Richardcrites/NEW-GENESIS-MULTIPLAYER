using System;
using System.Collections.Generic;
using System.Linq;

namespace Tourneys;

public class Bracket
{
	public List<Entrant> All = new List<Entrant>();

	public List<Entrant> Round = new List<Entrant>();

	public int RoundNo = 1;

	private readonly Random _r;

	public string RoundName => Round.Count switch
	{
		2 => "the final", 
		4 => "the last four", 
		8 => "the last eight", 
		_ => "the first round", 
	};

	public bool Done => Round.Count <= 1;

	public Entrant Champion => (!Done || Round.Count != 1) ? null : Round[0];

	public Bracket(IEnumerable<Entrant> entrants, int seed)
	{
		_r = new Random(seed);
		All = entrants.ToList();
		Round = All.OrderBy((Entrant x) => _r.Next()).ToList();
	}

	public Entrant OpponentOf(Entrant me)
	{
		int num = Round.IndexOf(me);
		if (num < 0)
		{
			return null;
		}
		int num2 = ((num % 2 != 0) ? (num - 1) : (num + 1));
		return (num2 < 0 || num2 >= Round.Count) ? null : Round[num2];
	}

	public Entrant Sim(Entrant a, Entrant b)
	{
		double num = a.Skill + _r.Next(0, 120);
		double num2 = b.Skill + _r.Next(0, 120);
		return (!(num >= num2)) ? b : a;
	}

	public List<Tuple<Entrant, Entrant, Entrant>> Settle(Dictionary<Entrant, Entrant> played)
	{
		List<Tuple<Entrant, Entrant, Entrant>> list = new List<Tuple<Entrant, Entrant, Entrant>>();
		List<Entrant> list2 = new List<Entrant>();
		for (int i = 0; i < Round.Count; i += 2)
		{
			Entrant entrant = Round[i];
			Entrant entrant2 = ((i + 1 >= Round.Count) ? null : Round[i + 1]);
			Entrant entrant3 = ((entrant2 == null) ? entrant : ((played != null && played.ContainsKey(entrant)) ? played[entrant] : ((played == null || !played.ContainsKey(entrant2)) ? Sim(entrant, entrant2) : played[entrant2])));
			if (entrant2 != null)
			{
				Entrant entrant4 = ((entrant3 != entrant) ? entrant : entrant2);
				entrant4.Out = true;
				entrant3.Wins++;
				list.Add(Tuple.Create(entrant, entrant2, entrant3));
			}
			list2.Add(entrant3);
		}
		Round = list2;
		RoundNo++;
		return list;
	}

	public static int Winner(int scoreA, int scoreB, bool aFell, bool bFell)
	{
		if (aFell && !bFell)
		{
			return 1;
		}
		if (bFell && !aFell)
		{
			return 0;
		}
		if (scoreA != scoreB)
		{
			return (scoreA <= scoreB) ? 1 : 0;
		}
		return -1;
	}
}
