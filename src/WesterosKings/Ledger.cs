using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Library;

namespace WesterosKings;

internal static class Ledger
{
	private static int _depth;

	private static int _gold;

	private static int _men;

	private static readonly List<KeyValuePair<string, int>> _rows = new List<KeyValuePair<string, int>>();

	private static readonly List<Tuple<string, int>> _notes = new List<Tuple<string, int>>();

	private static readonly Color Good = Color.FromUint(4287612794u);

	private static readonly Color Bad = Color.FromUint(4292440158u);

	private static readonly Color Plain = Color.FromUint(4293118346u);

	private static readonly string[] Traits = new string[5] { "Valor", "Honor", "Mercy", "Generosity", "Calculating" };

	internal static bool On => _depth > 0;

	internal static void Add(string key, int n)
	{
		if (On && n != 0)
		{
			int num = _rows.FindIndex((KeyValuePair<string, int> r) => r.Key == key);
			if (num >= 0)
			{
				_rows[num] = new KeyValuePair<string, int>(key, _rows[num].Value + n);
			}
			else
			{
				_rows.Add(new KeyValuePair<string, int>(key, n));
			}
		}
	}

	internal static void Note(string text, int tone)
	{
		if (On)
		{
			_notes.Add(Tuple.Create(text, tone));
		}
	}

	internal static void Run(Action a)
	{
		if (a == null)
		{
			return;
		}
		if (_depth == 0)
		{
			_rows.Clear();
			_notes.Clear();
			_gold = Hero.MainHero.Gold;
			_men = ((MobileParty.MainParty != null) ? MobileParty.MainParty.MemberRoster.TotalManCount : 0);
		}
		_depth++;
		try
		{
			a();
		}
		catch (Exception ex)
		{
			Cfg.Log("choice: " + ex);
		}
		finally
		{
			_depth--;
			if (_depth == 0)
			{
				Flush();
			}
		}
	}

	private static void Show(string s, int tone)
	{
		try
		{
			InformationManager.DisplayMessage(new InformationMessage(s, (tone > 0) ? Good : ((tone >= 0) ? Plain : Bad)));
		}
		catch
		{
		}
	}

	private static void Flush()
	{
		int num = Hero.MainHero.Gold - _gold;
		if (num != 0)
		{
			Show(((num <= 0) ? string.Empty : "+") + num + " gold", Math.Sign(num));
		}
		int num2 = ((MobileParty.MainParty != null) ? MobileParty.MainParty.MemberRoster.TotalManCount : 0) - _men;
		if (num2 != 0)
		{
			Show((num2 <= 0) ? (-num2 + ((num2 != -1) ? " men" : " man") + " lost") : (num2 + ((num2 != 1) ? " men join" : " man joins") + " your company"), Math.Sign(num2));
		}
		foreach (KeyValuePair<string, int> row in _rows)
		{
			Show(Word(row.Key, row.Value), Tone(row.Key, row.Value));
		}
		foreach (Tuple<string, int> note in _notes)
		{
			Show(note.Item1, note.Item2);
		}
		_rows.Clear();
		_notes.Clear();
	}

	private static string Word(string k, int n)
	{
		if (Traits.Contains(k))
		{
			return "Your " + k.ToLowerInvariant() + ((n > 0) ? ((n >= 20) ? " grows a great deal" : ((n < 10) ? " grows a little" : " grows")) : ((n <= -20) ? " falls a great deal" : ((n > -10) ? " falls a little" : " falls")));
		}
		if (k.StartsWith("rel:"))
		{
			return "Relation with " + k.Substring(4) + " " + ((n <= 0) ? string.Empty : "+") + n;
		}
		if (k.StartsWith("bond:"))
		{
			return ((n <= 0) ? "Further from " : "Closer to ") + k.Substring(5);
		}
		if (k.StartsWith("scheme:"))
		{
			return "Your scheme against " + k.Substring(7) + ": " + ((n <= 0) ? string.Empty : "+") + n + "%";
		}
		if (k == "stress")
		{
			return "Stress " + ((n <= 0) ? string.Empty : "+") + n;
		}
		return k + " " + ((n <= 0) ? string.Empty : "+") + n;
	}

	private static int Tone(string k, int n)
	{
		if (Traits.Contains(k))
		{
			return 0;
		}
		if (k == "stress")
		{
			return -Math.Sign(n);
		}
		return Math.Sign(n);
	}
}
