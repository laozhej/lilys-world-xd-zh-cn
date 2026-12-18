#!/bin/bash
# Build only against the signed macOS Unity player and the pinned Mono loader.
set -euo pipefail
root="$(cd "$(dirname "$0")/.." && pwd -P)"
cd "$root"
default_game="$HOME/Library/Application Support/Steam/steamapps/common/lily's world XD"
game="${GAME:-$default_game}"
managed="$game/lily's world XD.app/Contents/Resources/Data/Managed"
core="${BEPINEX_ROOT:-$game}/BepInEx/core"
out="$root/out/mac"
mkdir -p "$out"
sdk="$(dotnet --version)"
sdk_dir="$(dotnet --list-sdks | awk -v v="$sdk" '$1==v {sub(/^[^[]*\[/,"");sub(/\]$/,"");print;exit}')"
csc="$sdk_dir/$sdk/Roslyn/bincore/csc.dll"
[[ -f "$csc" ]] || { echo "Roslyn not found for .NET $sdk" >&2; exit 1; }
test "$(shasum -a 256 "$managed/Assembly-CSharp.dll" | cut -d ' ' -f 1)" = "a0d6049c5e456435df8ae3cfe2ccc9a924868675cbefa4ba41e61690a841b957" || { echo "Unsupported macOS player" >&2; exit 1; }
flags=(-noconfig -nostdlib+ -target:library -langversion:latest -nologo -optimize+ -deterministic+ -utf8output -codepage:65001 -warn:4 -define:LILY_MAC "-pathmap:$root=/src")
for f in "$core"/{BepInEx.Core,BepInEx.Unity.Mono,0Harmony}.dll \
         "$managed"/{mscorlib,netstandard,System,System.Core,Assembly-CSharp,UnityEngine,Unity.TextMeshPro,YarnSpinner,YarnSpinner.Unity,UnityEngine.UI,Newtonsoft.Json,Unity.InputSystem}.dll \
         "$managed"/UnityEngine.*Module.dll; do
    [[ -f "$f" ]] || { echo "Missing $(basename "$f")" >&2; exit 1; }
    flags+=("-r:$f")
done
dotnet "$csc" "${flags[@]}" "-out:$out/LilyCN.dll" src/*.cs macos/src/*.cs
shasum -a 256 "$out/LilyCN.dll"
if [[ "${1:-}" == --test ]]; then
    dotnet "$csc" "${flags[@]}" "-r:$out/LilyCN.dll" "-out:$out/LilyProbe.dll" qa/*.cs macos/tests/MacProbe.cs
    shasum -a 256 "$out/LilyProbe.dll"
fi
