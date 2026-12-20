#!/bin/bash
# Put the signed installer, README and licences into a compressed read-only DMG.
# Output: $DIST/LilyCN-<version>-macOS[-unsigned].dmg and $DIST/SHA256SUMS.txt
set -euo pipefail
PKG="$(cd "$(dirname "$0")/.." && pwd)"
DIST="${DIST:-$PKG/../dist}"
NAME="安装 Lily CN 中文补丁"
APP="$PKG/build/$NAME.app"
VERSION="$(/usr/libexec/PlistBuddy -c 'Print :CFBundleShortVersionString' "$PKG/InstallerApp/Info.plist")"
test -d "$APP" || { echo "run build_app.sh first"; exit 1; }
command -v hdiutil >/dev/null || { echo "missing hdiutil"; exit 1; }
codesign --verify --deep --strict "$APP"
SUFFIX="${DMG_SUFFIX:--unsigned}"
if [ -n "${DEVELOPER_ID:-}" ]; then SUFFIX="${DMG_SUFFIX:-}"; fi
DMG="$DIST/LilyCN-$VERSION-macOS$SUFFIX.dmg"

ROOT="$PKG/build/dmgroot"
rm -rf "$ROOT"
mkdir -p "$ROOT/许可与来源" "$DIST"
ditto "$APP" "$ROOT/$NAME.app"
cp "$PKG/resources/README-安装.txt" "$ROOT/README-安装.txt"
cp "$PKG/build/licenses/"*.txt "$ROOT/许可与来源/"
cp "$PKG/resources/Sources.txt" "$ROOT/许可与来源/Sources.txt"
rm -f "$DMG"
hdiutil create -quiet -volname "Lily CN $VERSION" -srcfolder "$ROOT" -fs HFS+ -format UDZO -imagekey zlib-level=9 -ov "$DMG"
if [ -n "${DEVELOPER_ID:-}" ]; then codesign --force --timestamp --sign "$DEVELOPER_ID" "$DMG"; fi
hdiutil verify -quiet "$DMG"
(cd "$DIST" && shasum -a 256 "$(basename "$DMG")" > SHA256SUMS.txt && cat SHA256SUMS.txt)
echo "$DMG"
