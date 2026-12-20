using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using TaleWorlds.Core;

namespace Coin;

// prices.txt. A rule's value is a multiple of the game's price ("0.5") or a book price for one
// unit ("2 stags", "1 dragon", "3 moons", "4 stars"), before the town's supply and demand.
//   category:<id> = v    goods in that trade category
//   name:<word> = v      goods with <word> in the name; name:<word>@<category> within one category
//   gear:<word> = v      armour, weapons or horses with <word> in the name (replaces the curve)
//   item:<id> = v        one item, goods or gear
//   food = v             any food no other rule names
//   goods = v            any other trade good or beast no rule names
public static class Rules
{
	public struct Rule
	{
		public bool Absolute;

		public float V;

		public string From;
	}

	private sealed class Word
	{
		public string Text;
		public string InCategory;
		public Rule R;
	}

	private static readonly Dictionary<string, Rule> Cat = new Dictionary<string, Rule>(StringComparer.OrdinalIgnoreCase);

	private static readonly Dictionary<string, Rule> Item = new Dictionary<string, Rule>(StringComparer.OrdinalIgnoreCase);

	private static readonly List<Word> Name = new List<Word>();

	private static readonly List<Word> Gear = new List<Word>();

	private static Rule? _food;

	private static Rule? _goods;

	private static readonly Regex Val = new Regex("^([0-9]*\\.?[0-9]+)\\s*([a-z]*)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

	public static void Load()
	{
		Cat.Clear();
		Item.Clear();
		Name.Clear();
		Gear.Clear();
		_food = null;
		_goods = null;
		string path = Path.Combine(Cfg.ModDir, "prices.txt");
		if (!File.Exists(path))
		{
			Cfg.Log("prices.txt not found - goods keep the game's prices.");
			return;
		}
		int n = 0;
		foreach (string raw in File.ReadAllLines(path))
		{
			string line = raw;
			int hash = line.IndexOf('#');
			if (hash >= 0)
			{
				line = line.Substring(0, hash);
			}
			int eq = line.IndexOf('=');
			if (eq < 0)
			{
				continue;
			}
			string left = line.Substring(0, eq).Trim();
			if (!TryValue(line.Substring(eq + 1).Trim(), out Rule r))
			{
				Cfg.Log("prices.txt: can't read '" + raw.Trim() + "'");
				continue;
			}
			r.From = left;
			int colon = left.IndexOf(':');
			string kind = ((colon < 0) ? left : left.Substring(0, colon)).Trim().ToLowerInvariant();
			string key = ((colon < 0) ? "" : left.Substring(colon + 1)).Trim();
			switch (kind)
			{
			case "food":
				_food = r;
				break;
			case "goods":
				_goods = r;
				break;
			case "category":
				Cat[key] = r;
				break;
			case "item":
				Item[key] = r;
				break;
			case "name":
			case "gear":
			{
				int at = key.IndexOf('@');
				Word w = new Word
				{
					Text = ((at >= 0) ? key.Substring(0, at).Trim() : key),
					InCategory = ((at >= 0) ? key.Substring(at + 1).Trim() : null),
					R = r
				};
				((kind == "gear") ? Gear : Name).Add(w);
				break;
			}
			default:
				Cfg.Log("prices.txt: unknown '" + left + "'");
				continue;
			}
			n++;
		}
		Cfg.Log("prices.txt: " + n + " rules.");
	}

	private static bool TryValue(string s, out Rule r)
	{
		r = default(Rule);
		Match m = Val.Match(s);
		if (!m.Success || !float.TryParse(m.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) || v <= 0f)
		{
			return false;
		}
		string u = m.Groups[2].Value.ToLowerInvariant().TrimEnd('s');
		float stags;
		switch (u)
		{
		case "":
		case "x":
			r.V = v;
			return true;
		case "stag":
			stags = v;
			break;
		case "dragon":
			stags = v * 210f;
			break;
		case "moon":
			stags = v * 7f;
			break;
		case "star":
			stags = v / 7f;
			break;
		case "penn":
		case "penny":
		case "pennie":
			stags = v / 56f;
			break;
		default:
			return false;
		}
		r.Absolute = true;
		r.V = stags;
		return true;
	}

	public static bool HasCategory(string id)
	{
		return id != null && Cat.ContainsKey(id);
	}

	// "pie" in "Meat Pie" or "Pies", not in "Pierced": a word start, then an end, s or es.
	private static bool HasWord(string name, string word)
	{
		int i = 0;
		while ((i = name.IndexOf(word, i, StringComparison.OrdinalIgnoreCase)) >= 0)
		{
			int e = i + word.Length;
			bool start = i == 0 || !char.IsLetter(name[i - 1]);
			if (e < name.Length && (name[e] == 's' || name[e] == 'S'))
			{
				e++;
			}
			else if (e + 1 < name.Length && (name[e] == 'e' || name[e] == 'E') && (name[e + 1] == 's' || name[e + 1] == 'S'))
			{
				e += 2;
			}
			if (start && (e >= name.Length || !char.IsLetter(name[e])))
			{
				return true;
			}
			i++;
		}
		return false;
	}

	// The rule for an item, most particular first.
	public static Rule? For(ItemObject it, bool gear)
	{
		if (it.StringId != null && Item.TryGetValue(it.StringId, out Rule a))
		{
			return a;
		}
		string name = null;
		try
		{
			name = it.Name?.ToString();
		}
		catch
		{
		}
		string cat = it.ItemCategory?.StringId;
		if (!string.IsNullOrEmpty(name))
		{
			foreach (Word w in gear ? Gear : Name)
			{
				if (HasWord(name, w.Text) && (w.InCategory == null || string.Equals(w.InCategory, cat, StringComparison.OrdinalIgnoreCase)))
				{
					return w.R;
				}
			}
		}
		if (gear)
		{
			return null;
		}
		if (cat != null && Cat.TryGetValue(cat, out Rule c))
		{
			return c;
		}
		if (it.IsFood && _food.HasValue)
		{
			return _food;
		}
		return _goods;
	}
}
