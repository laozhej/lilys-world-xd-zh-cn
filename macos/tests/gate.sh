#!/bin/bash
set -euo pipefail
cd "$QA"
[[ "$QA" == "$WRK/t0" && "$QA" != "$GAME" && -d "$QA/lily's world XD.app" ]]
APP_TEST="$QA/lily's world XD.app"
M="$APP_TEST/Contents/Resources/Data/Managed"
C="$QA/BepInEx/core"
mkdir -p BepInEx/plugins/LilyGate "$WRK/testhome/Library/Preferences" "$WRK/testhome/Library/Application Support"
refs=()
for f in "$C"/{BepInEx.Core,BepInEx.Unity.Mono,0Harmony}.dll "$M"/{mscorlib,netstandard,System,System.Core,UnityEngine}.dll "$M"/UnityEngine.*Module.dll; do refs+=("-r:$f"); done
dotnet "$DOTNET_ROOT/sdk/$(dotnet --version)/Roslyn/bincore/csc.dll" -nologo -noconfig -nostdlib+ -target:library -optimize+ -out:BepInEx/plugins/LilyGate/Gate.dll "${refs[@]}" "$WRK/macos/tests/Gate.cs"
codesign --verify --deep --strict "$APP_TEST"
export LILY_TEST_OUTPUT="$BASE"
export CFFIXED_USER_HOME="$WRK/testhome" HOME="$WRK/testhome"
export SteamAppId=3195580 SteamGameId=3195580
printf '%s\n' 3195580 > "$QA/steam_appid.txt"
chmod u+x ./run_bepinex.sh
echo "Starting signed clone $(arch)"
./run_bepinex.sh "$APP_TEST/Contents/MacOS/lily's world XD" -screen-fullscreen 0 -screen-width 1152 -screen-height 720 -logFile "$BASE/gate-player.log"
echo "Gate returned"
codesign --verify --deep --strict "$APP_TEST"
echo "Signature verified"
