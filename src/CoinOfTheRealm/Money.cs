using System;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Coin;

// Turns "2310<coin>" and "500 denars" into book money. Values are in copper pennies:
// 8 pennies a star, 7 stars a stag, 7 stags a moon, 30 moons (210 stags) a dragon.
public static class Money
{
	private sealed class Denom
	{
		public long Pennies;
		public string One;
		public string Many;
		public string Sprite;
	}

	private static readonly Denom Dragon = new Denom { Pennies = 11760, One = "dragon", Many = "dragons", Sprite = Sprites.Dragon };
	private static readonly Denom Moon = new Denom { Pennies = 392, One = "moon", Many = "moons", Sprite = Sprites.Moon };
	private static readonly Denom Stag = new Denom { Pennies = 56, One = "stag", Many = "stags", Sprite = Sprites.Stag };
	private static readonly Denom Star = new Denom { Pennies = 8, One = "star", Many = "stars", Sprite = Sprites.Star };

	// A sum with the game's coin picture or the word denar(s) after it. The picture's own
	// attributes (extend="8" and so on) are kept for the new pictures.
	private static readonly Regex Sum = new Regex(
		"(?<![\\w.,])(?<sign>[-+\u2212])?(?<num>\\d{1,3}(?:,\\d{3})+|\\d+)(?<sp>[ \u00a0]*)" +
		"(?:(?<img><img\\s+src=\"General\\\\Icons\\\\Coin(?:@2x)?\"(?<attr>[^>]*)>)|(?<word>[Dd]enars?)\\b)",
		RegexOptions.Compiled | RegexOptions.CultureInvariant);

	private static readonly Regex Bare = new Regex("\\b([Dd])enars?\\b", RegexOptions.Compiled | RegexOptions.CultureInvariant);

	public static string Convert(string s)
	{
		if (string.IsNullOrEmpty(s) || s.Length < 4)
		{
			return s;
		}
		bool img = s.IndexOf("Icons\\Coin", StringComparison.Ordinal) >= 0;
		bool word = s.IndexOf("enar", StringComparison.OrdinalIgnoreCase) >= 0;
		if (!img && !word)
		{
			return s;
		}
		try
		{
			string r = Sum.Replace(s, One);
			if (word && Cfg.S.RenameDenars)
			{
				r = Bare.Replace(r, (Match m) => (m.Groups[1].Value == "D") ? "Coin" : "coin");
			}
			return r;
		}
		catch (Exception ex)
		{
			if (!_warned)
			{
				_warned = true;
				Cfg.Log("convert: " + ex.Message);
			}
			return s;
		}
	}

	private static bool _warned;

	private static string One(Match m)
	{
		if (!long.TryParse(m.Groups["num"].Value.Replace(",", ""), NumberStyles.None, CultureInfo.InvariantCulture, out long coins))
		{
			return m.Value;
		}
		bool fromImg = m.Groups["img"].Success;
		string sign = m.Groups["sign"].Value;
		string sp = m.Groups["sp"].Value;
		string attr = m.Groups["attr"].Value;
		if (string.IsNullOrWhiteSpace(attr))
		{
			attr = " extend=\"8\"";
		}
		Denom unit = Cfg.S.CoinIsStar ? Star : Stag;
		if (coins < Cfg.S.BreakdownFrom)
		{
			if (fromImg)
			{
				return m.Value;
			}
			return sign + coins.ToString(CultureInfo.InvariantCulture) + " " + ((coins == 1) ? unit.One : unit.Many);
		}
		long pennies = coins * unit.Pennies;
		Denom[] order = Cfg.S.ShowMoons ? new Denom[4] { Dragon, Moon, Stag, Star } : new Denom[3] { Dragon, Stag, Star };
		StringBuilder sb = new StringBuilder(sign);
		bool icons = fromImg && Cfg.S.UseIcons;
		int parts = 0;
		foreach (Denom d in order)
		{
			if (d.Pennies < unit.Pennies)
			{
				break;
			}
			long n = pennies / d.Pennies;
			pennies -= n * d.Pennies;
			if (n == 0)
			{
				continue;
			}
			string ns = n.ToString(CultureInfo.InvariantCulture);
			if (icons && (d == unit || Sprites.Has(d.Sprite)))
			{
				if (parts > 0)
				{
					sb.Append(' ');
				}
				// The base unit keeps the game's own coin picture (swapped for a stag or star), so
				// the result never matches again if the text is run through twice.
				string src = (d == unit) ? m.Groups["img"].Value : ("<img src=\"" + d.Sprite + "\"" + attr + ">");
				sb.Append(ns).Append(sp).Append(src);
			}
			else
			{
				if (parts > 0)
				{
					sb.Append(icons ? " " : ", ");
				}
				sb.Append(ns).Append(' ').Append((n == 1) ? d.One : d.Many);
			}
			parts++;
		}
		return sb.ToString();
	}
}
