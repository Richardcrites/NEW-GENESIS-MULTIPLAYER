#!/usr/bin/env bash
# Build every mod and assemble an installable package:
#   dist/Modules/<Mod>/...      ready to copy into the Bannerlord folder
#   dist/WesterosMods-<date>.zip  the same, zipped
# Settings files (settings/) are left out on purpose, so installing over an existing
# install keeps your settings; each mod writes its defaults when its file is missing.
set -euo pipefail
cd "$(dirname "$0")/.."

MODS=(WesterosKings BookTime WesterosTourneys WesterosTrades CoinOfTheRealm)

dotnet build BannerlordMods.sln -c Release -nologo -v quiet

rm -rf dist
for m in "${MODS[@]}"; do
  out="dist/Modules/$m"
  mkdir -p "$out/bin/Win64_Shipping_Client"
  cp -r "modules/$m/." "$out/"
  cp "src/$m/bin/Release/$m.dll" "$out/bin/Win64_Shipping_Client/"
  # SubModule.xml must name the version the DLL reports.
  ver=$(sed -n 's/.*<Version>\(.*\)<\/Version>.*/\1/p' "src/$m/$m.csproj")
  grep -q "<Version value=\"v$ver\"" "$out/SubModule.xml" || { echo "SubModule.xml for $m is not v$ver" >&2; exit 1; }
done

zip_name="WesterosMods-$(date +%Y-%m-%d).zip"
(cd dist && zip -qr "$zip_name" Modules)
echo "Packaged dist/$zip_name"
(cd dist && find Modules -type f | sort)
