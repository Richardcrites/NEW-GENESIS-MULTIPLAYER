using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using TaleWorlds.Core;

namespace Coin;

// prices.txt: category:<id> = x, name:<word> = x, item:<id> = x.
public static class Rules
{
	private static readonly Dictionary<string, float> Cat = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

	private static readonly Dictionary<string, float> Item = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

	private sealed class Word
	{
		public string Text;
		public string InCategory;
		public float F;
	}

	private static readonly List<Word> Name = new List<Word>();

	private static readonly List<Word> Gear = new List<Word>();

	public static void Load()
	{
		Cat.Clear();
		Item.Clear();
		Name.Clear();
		Gear.Clear();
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
			int colon = line.IndexOf(':');
			if (eq < 0 || colon < 0 || colon > eq)
			{
				continue;
			}
			string kind = line.Substring(0, colon).Trim().ToLowerInvariant();
			string key = line.Substring(colon + 1, eq - colon - 1).Trim();
			if (key.Length == 0 || !float.TryParse(line.Substring(eq + 1).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float f) || f <= 0f)
			{
				Cfg.Log("prices.txt: can't read '" + raw.Trim() + "'");
				continue;
			}
			switch (kind)
			{
			case "category":
				Cat[key] = f;
				break;
			case "item":
				Item[key] = f;
				break;
			case "name":
			case "gear":
			{
				int at = key.IndexOf('@');
				Word w = new Word
				{
					Text = ((at >= 0) ? key.Substring(0, at).Trim() : key),
					InCategory = ((at >= 0) ? key.Substring(at + 1).Trim() : null),
					F = f
				};
				((kind == "gear") ? Gear : Name).Add(w);
				break;
			}
			default:
				Cfg.Log("prices.txt: unknown '" + kind + "'");
				continue;
			}
			n++;
		}
		Cfg.Log("prices.txt: " + n + " rules.");
	}

	public static bool HasCategory(string id)
	{
		return id != null && Cat.ContainsKey(id);
	}

	// The factor for an item: item rule, then name rule (gear: rules for gear), then its category.
	public static float? Factor(ItemObject it, bool gear)
	{
		if (it.StringId != null && Item.TryGetValue(it.StringId, out float a))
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
				if (name.IndexOf(w.Text, StringComparison.OrdinalIgnoreCase) >= 0 && (w.InCategory == null || string.Equals(w.InCategory, cat, StringComparison.OrdinalIgnoreCase)))
				{
					return w.F;
				}
			}
		}
		if (!gear && cat != null && Cat.TryGetValue(cat, out float c))
		{
			return c;
		}
		return null;
	}
}
