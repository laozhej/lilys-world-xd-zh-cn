#!/bin/bash
# Optional: Developer ID signing + notarization. Never prints or asks for credentials.
#   DEVELOPER_ID="Developer ID Application: Name (TEAMID)"  identity already in the login keychain
#   NOTARY_PROFILE=name   created once with `xcrun notarytool store-credentials name`
# Without both, this script reports SKIPPED and leaves the ad-hoc build untouched.
set -euo pipefail
PKG="$(cd "$(dirname "$0")/.." && pwd)"
DIST="${DIST:-$PKG/../dist}"
VERSION="$(/usr/libexec/PlistBuddy -c 'Print :CFBundleShortVersionString' "$PKG/InstallerApp/Info.plist")"
ids="$(security find-identity -v -p codesigning 2>/dev/null | grep 'Developer ID Application' || true)"
if [ -z "${DEVELOPER_ID:-}" ] || [ -z "$ids" ] || [ -z "${NOTARY_PROFILE:-}" ]; then
    echo "SKIPPED: Developer ID Application identity or notary profile not available."
    echo "identities found: $(security find-identity -v -p codesigning 2>/dev/null | tail -1)"
    exit 0
fi
case "$ids" in *"$DEVELOPER_ID"*) ;; *) echo "DEVELOPER_ID not found in keychain"; exit 1;; esac
export DEVELOPER_ID
"$PKG/scripts/build_app.sh"
DMG_SUFFIX="" "$PKG/scripts/build_dmg.sh"
DMG="$DIST/LilyCN-$VERSION-macOS.dmg"
xcrun notarytool submit "$DMG" --keychain-profile "$NOTARY_PROFILE" --wait
xcrun stapler staple "$DMG"
xcrun stapler validate "$DMG"
spctl --assess --type open --context context:primary-signature -v "$DMG"
(cd "$DIST" && shasum -a 256 "$(basename "$DMG")" > SHA256SUMS.txt && cat SHA256SUMS.txt)
