# Bannerlord mods (Realm of Thrones)

Source for my Mount & Blade II: Bannerlord mods, built for **Bannerlord 1.5.7** with
**Realm of Thrones**.

| Mod | Folder | Version | Depends on |
| --- | --- | --- | --- |
| Westeros Kings | `src/WesterosKings` | 2.10.3 | Banner Kings, MCM, Harmony; optional AI Influence, Artem's Hunts, Hedge Knights, MasterStrikes |
| Book Time | `src/BookTime` | 2.1.0 | MCM, Harmony |
| Westeros Tourneys | `src/WesterosTourneys` | 1.0.1 | MCM; optional AI Influence |
| Westeros Trades | `src/WesterosTrades` | 1.0.2 | MCM; optional AI Influence |

`modules/<Mod>/` is each mod's module folder minus the DLL: `SubModule.xml`, Westeros Kings'
`ModuleData` (item modifiers, and Banner Kings lifestyles under `ModuleData/BKData`, the only
place Banner Kings looks), and Westeros Trades' `traders.txt` and README. `settings/` holds my
settings files, kept out of the package. `docs/AIInfluence` is the AI Influence submod API
reference.

`DeedMend` (the fixer for badly formed AI Influence actions) is the same code in Westeros Kings
and Westeros Trades; each project keeps its own copy.

> The C# here was recovered by decompiling the released DLLs, so it has no original comments
> and some names and constructs read like generated code.

## Installing

`scripts/package.sh` builds every mod and writes `dist/WesterosMods-<date>.zip`, holding
`Modules/<Mod>/...` for all four. Unzip it into the Bannerlord folder. Settings files are not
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
