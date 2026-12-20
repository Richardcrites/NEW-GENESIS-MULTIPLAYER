namespace Coin;

public class Settings
{
	public int SettingsVersion = 1;

	// What one of the game's coins is worth. false: a silver stag (210 to the dragon). true: a copper star (1470 to the dragon).
	public bool CoinIsStar = false;

	// Sums of at least this many coins are told in dragons (and moons) as well.
	public int BreakdownFrom = 210;

	// Count silver moons (7 stags, 30 to the dragon) between dragons and stags.
	public bool ShowMoons = false;

	// Show the coin pictures in text; off, the coins are named in words.
	public bool UseIcons = true;

	// Replace the game's coin picture with a stag (or star).
	public bool SwapCoinIcon = true;

	// "denars" with no sum before it reads "coin".
	public bool RenameDenars = true;

	// Book prices for armour, weapons and horses: above From, value = From * (value / From) ^ Curve.
	public bool BookPrices = true;

	// Goods, food and drink priced by prices.txt.
	public bool BookGoods = true;

	// Book pay: each is a multiple of the game's figure.
	public bool BookPay = true;

	public float WageFactor = 0.4f;

	public float RecruitFactor = 0.4f;

	public float UpgradeFactor = 0.4f;

	public float IncomeFactor = 0.4f;

	public int ArmourFrom = 100;

	public float ArmourCurve = 0.4f;

	public int WeaponFrom = 100;

	public float WeaponCurve = 0.45f;

	public int HorseFrom = 1000;

	public float HorseCurve = 0.7f;
}
