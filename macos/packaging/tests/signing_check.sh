#!/bin/bash
# Record the installer's signing state and what Gatekeeper does with a downloaded (quarantined) copy.
# Writes reports/t9_signing/{signing.txt,gatekeeper.txt}. Never changes system trust settings.
set -u
PKG="$(cd "$(dirname "$0")/.." && pwd)"
H="$(cd "$PKG/.." && pwd)"
E="$H/reports/t9_signing"
mkdir -p "$E"
cd "$PKG"
APP="build/安装 Lily CN 中文补丁.app"
VERSION="$(/usr/libexec/PlistBuddy -c 'Print :CFBundleShortVersionString' InstallerApp/Info.plist)"
DMG="$H/dist/LilyCN-$VERSION-macOS-unsigned.dmg"
{
    echo "## codesign -dv --verbose=2"; codesign -dv --verbose=2 "$APP" 2>&1; echo
    echo "## codesign --verify --deep --strict"; codesign --verify --deep --strict --verbose=2 "$APP" 2>&1; echo
    echo "## lipo -info"; lipo -info "$APP/Contents/MacOS/LilyCNInstaller"; echo
    echo "## hdiutil verify"; hdiutil verify "$DMG" 2>&1 | tail -2; echo
    echo "## hdiutil imageinfo"; hdiutil imageinfo "$DMG" | grep -E "^Format:|Checksum Type" ; echo
    echo "## security find-identity -v -p codesigning"; security find-identity -v -p codesigning 2>&1; echo
    echo "## scripts/sign_notarize.sh"; ./scripts/sign_notarize.sh 2>&1
} > "$E/signing.txt" 2>&1

Q=/tmp/lilycn-q.dmg
M=/tmp/lilycn-qm
cp "$DMG" "$Q"
xattr -w com.apple.quarantine "0081;$(printf %x "$(date +%s)");Safari;" "$Q"
mkdir -p "$M"
hdiutil attach -nobrowse -readonly -mountpoint "$M" "$Q" >/dev/null
QAPP="$M/安装 Lily CN 中文补丁.app"
{
    echo "## simulated download: quarantine attribute on the DMG"; xattr -p com.apple.quarantine "$Q"; echo
    echo "## spctl --assess --type open --context context:primary-signature (DMG)"
    spctl --assess --type open --context context:primary-signature -v "$Q" 2>&1; echo "exit=$?"; echo
    echo "## quarantine attribute inherited by the app inside the mounted DMG"; xattr -p com.apple.quarantine "$QAPP" 2>&1; echo
    echo "## spctl --assess --type execute (app)"; spctl --assess --type execute -vv "$QAPP" 2>&1; echo "exit=$?"; echo
    echo "## syspolicy_check distribution (app)"; syspolicy_check distribution "$QAPP" 2>&1 | head -40
} > "$E/gatekeeper.txt" 2>&1
hdiutil detach "$M" >/dev/null
rm -f "$Q"
cat "$E/signing.txt"
echo "====="
cat "$E/gatekeeper.txt"
