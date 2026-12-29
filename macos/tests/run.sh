#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/../.."
root="$(pwd -P)"
qa="$root/t0"
app="$qa/lily's world XD.app"
testhome="$root/testhome"
[[ -n "${GAME:-}" && -n "${WRK:-}" && "$WRK" = "$root" && "$qa" != "$GAME" ]]
[[ ! -L "$qa" && ! -L "$app" && ! -L "$testhome" && -d "$testhome" && -d "$app" ]]
[[ "$1" =~ ^[a-zA-Z0-9_-]+$ ]]
mode="$1"
if pgrep -x "lily's world XD" >/dev/null; then echo "Game is already running"; exit 1; fi
check="$qa/checks"
dir="$qa/BepInEx/plugins/LilyCN"
mkdir -p "$dir" "$check"
if [[ -f "$check/$mode-completed.txt" ]]; then echo "Choose a fresh QA run name"; exit 1; fi
if [[ -f "$qa/BepInEx/plugins/LilyGate/Gate.dll" ]]; then
    mv "$qa/BepInEx/plugins/LilyGate/Gate.dll" "$root/evidence/Gate.dll"
fi
cp out/mac/LilyCN.dll out/mac/zh-CN.json faces/LilyCN-*.ttf faces/Font-Licenses.txt "$dir/"
cp out/mac/LilyProbe.dll "$qa/BepInEx/plugins/"
cp out/audit.json qa/pages2.txt qa/pages4.txt qa/clues2.txt qa/clues4.txt qa/feedback2.txt qa/feedback4.txt "$check/"
printf '%s\n' "$mode" > "$check/mode.txt"
saves="$testhome/Library/Application Support/com.SonderingEmily.lily-s-world-XD/Saves"
if [[ -d "$saves" ]]; then
    [[ ! -L "$saves" && "$(cd "$saves" && pwd -P)" = "$saves" ]]
    mv "$saves" "$saves-before-$mode-$(date +%s)"
fi
export HOME="$testhome" CFFIXED_USER_HOME="$testhome" LILY_QA_ROOT="$qa"
export SteamAppId=3195580 SteamGameId=3195580
cd "$qa"
codesign --verify --deep --strict "$app"
./run_bepinex.sh "$app/Contents/MacOS/lily's world XD" -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile "$check/$mode-player.log" > "$check/$mode-console.log" 2>&1
cp BepInEx/LogOutput.log "$check/$mode-bep.log"
codesign --verify --deep --strict "$app"
test -s "$check/$mode-completed.txt"
grep 'PROBE END' "$check/$mode-completed.txt"
test -s "$check/$mode-assert.log"
grep -E 'FAIL |\[Error|Exception:' "$check/$mode-assert.log" "$check/$mode-bep.log" && exit 1
grep -c '^PASS ' "$check/$mode-assert.log"
