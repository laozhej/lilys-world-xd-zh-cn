#!/bin/bash
# Compile the installer for arm64 and x86_64, assemble the .app and sign it.
# Signing: DEVELOPER_ID="Developer ID Application: Name (TEAMID)" uses that identity with
# hardened runtime and a secure timestamp; otherwise an ad-hoc signature (not for public
# distribution, Gatekeeper will warn).
set -euo pipefail
PKG="$(cd "$(dirname "$0")/.." && pwd)"
NAME="安装 Lily CN 中文补丁"
APP="$PKG/build/$NAME.app"
VERSION="$(/usr/libexec/PlistBuddy -c 'Print :CFBundleShortVersionString' "$PKG/InstallerApp/Info.plist")"
test -f "$PKG/build/payload/manifest.json" || { echo "run build_payload.sh first"; exit 1; }
for tool in xcrun swiftc lipo codesign iconutil; do command -v "$tool" >/dev/null || { echo "missing $tool"; exit 1; }; done
xcode-select -p >/dev/null
swift --version 2>&1 | head -1

rm -rf "$APP" "$PKG/build/obj"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources/payload" "$APP/Contents/Resources/Licenses" "$PKG/build/obj/icon.iconset"
cp "$PKG/InstallerApp/Info.plist" "$APP/Contents/Info.plist"
cp "$PKG/build/payload/Runtime.zip" "$PKG/build/payload/manifest.json" "$APP/Contents/Resources/payload/"
cp "$PKG/build/licenses/"*.txt "$APP/Contents/Resources/Licenses/"
swiftc -swift-version 5 "$PKG/resources/Icon.swift" -o "$PKG/build/obj/make-icon"
"$PKG/build/obj/make-icon" "$PKG/build/obj/icon.iconset"
iconutil -c icns "$PKG/build/obj/icon.iconset" -o "$APP/Contents/Resources/LilyCN.icns"
for cpu in arm64 x86_64; do
    xcrun swiftc -swift-version 5 -O -target "$cpu-apple-macos12.0" "$PKG"/InstallerApp/Sources/*.swift \
        -o "$PKG/build/obj/LilyCNInstaller-$cpu"
done
lipo -create "$PKG/build/obj/LilyCNInstaller-arm64" "$PKG/build/obj/LilyCNInstaller-x86_64" \
    -output "$APP/Contents/MacOS/LilyCNInstaller"
if [ -n "${DEVELOPER_ID:-}" ]; then
    codesign --force --options runtime --timestamp --sign "$DEVELOPER_ID" "$APP"
else
    codesign --force --options runtime --timestamp=none --sign - "$APP"
fi
codesign --verify --deep --strict "$APP"
echo "archs: $(lipo -archs "$APP/Contents/MacOS/LilyCNInstaller")"
"$APP/Contents/MacOS/LilyCNInstaller" --cli verify-payload
echo "$APP"
