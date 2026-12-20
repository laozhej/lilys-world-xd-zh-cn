#!/bin/bash
# Build build/payload/{Runtime.zip,manifest.json} from the pinned BepInEx archive and the
# Lily CN inputs (cross-compiled plugin, Mac catalog, fonts). No game files are copied.
set -euo pipefail
PKG="$(cd "$(dirname "$0")/.." && pwd)"
VERSION="$(/usr/libexec/PlistBuddy -c 'Print :CFBundleShortVersionString' "$PKG/InstallerApp/Info.plist")"
LOADER_SHA=fc30e035972c71e0db569098c6a34a6fe61da146a887f94fbfaf4eb6c106150f
LOADER_URL='https://builds.bepinex.dev/projects/bepinex_be/793/BepInEx-Unity.Mono-macos-x64-6.0.0-be.793%2Bdbc82f0.zip'
LOADER="${BEPINEX_ZIP:-$PKG/cache/bepinex/bepinex-be793.zip}"
DEFAULT_GAME="$HOME/Library/Application Support/Steam/steamapps/common/lily's world XD"
GAME="${GAME:-$DEFAULT_GAME}"

for tool in python3 shasum curl; do command -v "$tool" >/dev/null || { echo "missing $tool"; exit 1; }; done
if [ ! -f "$LOADER" ] && [ -z "${BEPINEX_ZIP:-}" ] && [ -x "$PKG/../tools/fetch_bepinex.sh" ]; then
    # The handoff package's pinned fetcher (verifies the same SHA-256).
    "$PKG/../tools/fetch_bepinex.sh" "$PKG/cache/bepinex" >/dev/null
fi
if [ ! -f "$LOADER" ]; then
    mkdir -p "$(dirname "$LOADER")"
    echo "downloading pinned BepInEx 793"
    curl -fsSL "$LOADER_URL" -o "$LOADER.partial"
    mv "$LOADER.partial" "$LOADER"
fi
echo "$LOADER_SHA  $LOADER" | shasum -a 256 -c - >/dev/null || { echo "BepInEx archive SHA-256 mismatch"; exit 1; }
(cd "$PKG/inputs" && shasum -a 256 -c inputs.sha256 >/dev/null) || { echo "inputs do not match inputs.sha256"; exit 1; }

rm -rf "$PKG/build/payload"
args=(--loader "$LOADER" --inputs "$PKG/inputs" --version "$VERSION" --out "$PKG/build/payload")
if [ -d "$GAME/lily's world XD.app" ]; then args+=(--game "$GAME"); fi
python3 -I "$PKG/scripts/make_payload.py" "${args[@]}"
mkdir -p "$PKG/build/licenses"
python3 -I - "$LOADER" "$PKG/build/licenses" <<'PY'
import sys, zipfile, pathlib
# BepInEx ships its LICENSE and changelog inside the archive; keep the full upstream notices.
out = pathlib.Path(sys.argv[2])
with zipfile.ZipFile(sys.argv[1]) as z:
    (out / "BepInEx-changelog.txt").write_bytes(z.read("changelog.txt"))
PY
cp "$PKG"/resources/licenses/*.txt "$PKG/build/licenses/"
echo "payload ready: $PKG/build/payload (Lily CN $VERSION)"
