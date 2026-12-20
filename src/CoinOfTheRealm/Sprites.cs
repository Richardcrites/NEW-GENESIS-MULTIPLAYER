using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.GauntletUI;
using TaleWorlds.Library;
using TaleWorlds.TwoDimension;

namespace Coin;

// The coin pictures. Loaded from Modules/CoinOfTheRealm/GUI/Coins at start-up and added to
// the game's sprite list, so rich text can show <img src="CoinOfTheRealm\Dragon">; the
// game's own coin picture is swapped for a stag (or star) everywhere it is drawn.
public static class Sprites
{
	public const string Dragon = "CoinOfTheRealm\\Dragon";
	public const string Moon = "CoinOfTheRealm\\Moon";
	public const string Stag = "CoinOfTheRealm\\Stag";
	public const string Star = "CoinOfTheRealm\\Star";

	private static readonly string[] GameCoins = new string[2] { "General\\Icons\\Coin@2x", "General\\Icons\\Coin" };

	private sealed class CoinSprite : Sprite
	{
		private readonly TaleWorlds.TwoDimension.Texture _t;

		public CoinSprite(string name, int w, int h, TaleWorlds.TwoDimension.Texture t)
			: base(name, w, h, SpriteNinePatchParameters.Empty)
		{
			_t = t;
		}

		public override TaleWorlds.TwoDimension.Texture Texture => _t;

		public override Vec2 GetMinUvs()
		{
			return new Vec2(0f, 0f);
		}

		public override Vec2 GetMaxUvs()
		{
			return new Vec2(1f, 1f);
		}
	}

	private static readonly Dictionary<string, TaleWorlds.TwoDimension.Texture> _tex = new Dictionary<string, TaleWorlds.TwoDimension.Texture>();

	private static readonly List<TaleWorlds.Engine.Texture> _keep = new List<TaleWorlds.Engine.Texture>();

	private static readonly HashSet<string> _have = new HashSet<string>();

	private static bool _listed;

	public static bool Has(string name)
	{
		return _have.Contains(name);
	}

	public static void Apply()
	{
		try
		{
			SpriteData data = UIResourceManager.SpriteData;
			if (data?.Sprites == null)
			{
				Cfg.Log("sprites: the game's sprite list isn't ready.");
				return;
			}
			if (!_listed)
			{
				_listed = true;
				Cfg.Log("game coin sprites: " + string.Join(", ", data.Sprites.Keys.Where((string k) => k.IndexOf("coin", StringComparison.OrdinalIgnoreCase) >= 0).Take(40)));
			}
			Sprite model = GameCoins.Select((string n) => Get(data, n)).FirstOrDefault((Sprite x) => x != null && !(x is CoinSprite));
			int w = model?.Width ?? 64;
			int h = model?.Height ?? 64;
			Add(data, Dragon, "gold_dragon", w, h);
			Add(data, Moon, "silver_moon", w, h);
			Add(data, Stag, "silver_stag", w, h);
			Add(data, Star, "copper_star", w, h);
			if (Cfg.S.SwapCoinIcon)
			{
				Swap(data, Cfg.S.CoinIsStar ? "copper_star" : "silver_stag");
			}
		}
		catch (Exception ex)
		{
			Cfg.Log("sprites: " + ex);
		}
	}

	private static Sprite Get(SpriteData data, string name)
	{
		return data.Sprites.TryGetValue(name, out Sprite s) ? s : null;
	}

	private static TaleWorlds.TwoDimension.Texture Load(string file)
	{
		if (_tex.TryGetValue(file, out TaleWorlds.TwoDimension.Texture t))
		{
			return t;
		}
		string dir = Path.Combine(Cfg.ModDir, "GUI", "Coins");
		string path = Path.Combine(dir, file + ".png");
		if (!File.Exists(path))
		{
			Cfg.Log("sprites: missing " + path);
			return null;
		}
		TaleWorlds.Engine.Texture e = null;
		try
		{
			e = TaleWorlds.Engine.Texture.LoadTextureFromPath(file + ".png", dir + Path.DirectorySeparatorChar);
		}
		catch (Exception ex)
		{
			Cfg.Log("sprites: load " + file + ": " + ex.Message);
		}
		if (e == null)
		{
			try
			{
				e = TaleWorlds.Engine.Texture.CreateFromMemory(File.ReadAllBytes(path));
			}
			catch (Exception ex2)
			{
				Cfg.Log("sprites: from memory " + file + ": " + ex2.Message);
			}
		}
		if (e == null)
		{
			Cfg.Log("sprites: could not load " + file);
			return null;
		}
		_keep.Add(e);
		t = new TaleWorlds.TwoDimension.Texture(new EngineTexture(e));
		_tex[file] = t;
		return t;
	}

	private static void Add(SpriteData data, string name, string file, int w, int h)
	{
		if (Get(data, name) is CoinSprite)
		{
			_have.Add(name);
			return;
		}
		TaleWorlds.TwoDimension.Texture t = Load(file);
		if (t != null)
		{
			data.Sprites[name] = new CoinSprite(name, w, h, t);
			_have.Add(name);
		}
	}

	// Put our sprite in the list under the game's coin names, then point every brush that
	// already holds the old one at ours.
	private static void Swap(SpriteData data, string file)
	{
		TaleWorlds.TwoDimension.Texture t = Load(file);
		if (t == null)
		{
			return;
		}
		Dictionary<Sprite, Sprite> map = new Dictionary<Sprite, Sprite>();
		foreach (string n in GameCoins)
		{
			Sprite old = Get(data, n);
			if (old == null || old is CoinSprite)
			{
				continue;
			}
			CoinSprite neu = new CoinSprite(n, old.Width, old.Height, t);
			data.Sprites[n] = neu;
			map[old] = neu;
		}
		if (map.Count == 0)
		{
			return;
		}
		int layers = 0;
		BrushFactory bf = UIResourceManager.BrushFactory;
		if (bf != null)
		{
			foreach (Brush b in bf.Brushes)
			{
				foreach (BrushLayer l in b.Layers)
				{
					if (l.Sprite != null && map.TryGetValue(l.Sprite, out Sprite s1))
					{
						l.Sprite = s1;
						layers++;
					}
				}
				foreach (TaleWorlds.GauntletUI.Style st in b.Styles)
				{
					foreach (StyleLayer sl in st.GetLayers())
					{
						if (sl.Sprite != null && map.TryGetValue(sl.Sprite, out Sprite s2))
						{
							sl.Sprite = s2;
							layers++;
						}
					}
				}
			}
		}
		Cfg.Log("coin picture swapped for " + file + " (" + map.Count + " sprites, " + layers + " brush layers).");
	}
}
