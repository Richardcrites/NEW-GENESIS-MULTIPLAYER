# Bannerlord mods (Realm of Thrones)

Source for my Mount & Blade II: Bannerlord mods, built for **Bannerlord 1.5.7** with
**Realm of Thrones**.

| Mod | Folder | Version | Depends on |
| --- | --- | --- | --- |
| Westeros Kings | `src/WesterosKings` | 2.10.14 | Banner Kings, MCM, Harmony; optional AI Influence, Artem's Hunts, Hedge Knights, MasterStrikes |
| Book Time | `src/BookTime` | 2.1.3 | MCM, Harmony |
| Westeros Tourneys | `src/WesterosTourneys` | 1.0.1 | MCM; optional AI Influence |
| Westeros Trades | `src/WesterosTrades` | 1.0.4 | MCM; optional AI Influence |
| Coin of the Realm | `src/CoinOfTheRealm` | 1.4.0 | Harmony; optional MCM |

`modules/<Mod>/` is each mod's module folder minus the DLL: `SubModule.xml`, Westeros Kings'
`ModuleData` (item modifiers, and Banner Kings lifestyles under `ModuleData/BKData`, the only
place Banner Kings looks), and Westeros Trades' `traders.txt` and README. `ModuleData/lore_characters.txt` gives AI Influence the personalities of canon lords and ladies
(see below). `settings/` holds my
settings files, kept out of the package. `docs/AIInfluence` is the AI Influence submod API
reference.

`DeedMend` (the fixer for badly formed AI Influence actions) is the same code in Westeros Kings
and Westeros Trades; each project keeps its own copy.

> The C# here was recovered by decompiling the released DLLs, so it has no original comments
> and some names and constructs read like generated code.

## Lore characters (AI Influence)

Westeros Kings writes each canon character's AI Influence character description from
`modules/WesterosKings/ModuleData/lore_characters.txt` when a save loads. A description written
in AI Influence's Content Editor (or by another mod) is never overwritten. Every lord and lady
also gets a note on their standing, rebuilt daily: house, title, holdings, liege, wars,
captivity and close family. Both can be switched off in MCM under "8b. AI Influence".

To add or change a character, edit the file: a line `== Name / Other name ==`, then the text.

## Coin of the Realm

Book money in place of denars. One of the game's coins is a silver stag (or, in MCM, a copper
star); sums are told in gold dragons and stags, optionally with silver moons
(8 pennies = 1 star, 7 stars = 1 stag, 7 stags = 1 moon, 30 moons = 210 stags = 1 dragon).
It rewrites game text: a sum followed by the coin picture or the word denars. The coin pictures
are `modules/CoinOfTheRealm/GUI/Coins/*.png`, made by `assets/CoinOfTheRealm/tools/make_coins.py`
(see `CREDITS.txt`). Numbers shown on their own, such as the gold on the map bar, stay a count of
stags.

Book prices: the game's item values are left alone (towns reckon supply and demand in them);
the price is changed where every sale is priced, a postfix on the trade price model's
`GetPrice`. Gear: the books put a palfrey at 750 stags and a plain, complete suit of steel at
about 800 (Ashford, *The Hedge Knight*), where the game asks ten to a hundred times that for
armour, so above a threshold the price is bent down, `from * (value / from) ^ curve` (defaults:
armour 100 / 0.4, weapons 100 / 0.45, horses 1000 / 0.7). Goods, food and drink:
`modules/CoinOfTheRealm/prices.txt`, mostly book prices per game unit ("1.5 stags" for bread:
one unit of food feeds twenty men a day), matched by whole word in the name, trade category or
item id, with defaults for any other food and goods; Valyrian steel keeps the game's price. The
town's supply and demand still apply on top. The log lists gear samples and every good with its
category, prices and the rule it got.

Book pay: troop wages, hiring, upgrades and clan income are each multiplied by a setting
(default 0.4), patched on whichever models the game is actually using (ROT may replace them) and
shown as a "Coin of the Realm (book pay)" line in the game's tooltips. Wages and income move
together so armies keep their size. Ransoms are unchanged.
The log lists the cheapest, middle and five dearest items of each kind of gear before and
after, every goods category with an example, and the categories no rule covers.

## Installing

`scripts/package.sh` builds every mod and writes `dist/WesterosMods-<date>.zip`, holding
`Modules/<Mod>/...` for all five. Unzip it into the Bannerlord folder. Settings files are not
in the package, so an install over existing folders keeps your settings; a fresh install
writes defaults. When you bump a mod's `<Version>` in its `.csproj`, bump `SubModule.xml` too:
the script refuses to package a mismatch.

## Building

Needs the .NET SDK (8 or newer). The game's reference assemblies, Harmony and MCM come from
NuGet. Two DLLs from other mods are not committed; copy them into `refs/` first:

- `BannerKings.dll`, from `Modules\BannerKings\bin\Win64_Shipping_Client`
- `AIInfluence.Modding.dll`, from the AI Influence module's `bin\Win64_Shipping_Client`
  (needed by Westeros Kings, Tourneys and Trades)

Then:

```
dotnet build BannerlordMods.sln -c Release
```

To copy the built DLLs straight into the game, pass your Bannerlord folder:

```
dotnet build BannerlordMods.sln -c Release -p:GameFolder="C:\Program Files (x86)\Steam\steamapps\common\Mount & Blade II Bannerlord"
```

That writes to `Modules\<ModName>\bin\Win64_Shipping_Client`. To build for another game patch,
add `-p:GameVersion=<version>` with a `Bannerlord.ReferenceAssemblies` version from NuGet.
