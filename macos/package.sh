#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
out="$PWD/out/mac"
bundle="$out/bundle"
test -f "$bundle/Runtime.zip" && test -f "$bundle/Target.json" || { echo "Run assemble.py first"; exit 1; }
work="$(mktemp -d "$out/package.XXXXXX")"
app="$work/Lily CN.app"
res="$app/Contents/Resources"
bin="$app/Contents/MacOS/LilyCN"
mkdir -p "$res/Licenses" "$app/Contents/MacOS" "$work/LilyCN.iconset"
cp macos/launcher/Info.plist "$app/Contents/"
cp macos/licenses/*.txt faces/Font-Licenses.txt "$res/Licenses/"
cp "$bundle"/{Runtime.zip,Target.json} "$res/"
swiftc -swift-version 5 macos/artwork/Icon.swift -o "$work/make-icon"
"$work/make-icon" "$work/LilyCN.iconset"
iconutil -c icns "$work/LilyCN.iconset" -o "$res/LilyCN.icns"
for cpu in arm64 x86_64; do
    xcrun swiftc -swift-version 5 -O -target "$cpu-apple-macos12.0" macos/launcher/*.swift -o "$work/launcher-$cpu"
done
lipo -create "$work/launcher-arm64" "$work/launcher-x86_64" -output "$bin"
codesign --force --sign - --timestamp=none "$app"
codesign --verify --deep --strict "$app"
lipo -archs "$bin"
printf '%s\n' "$app" > "$out/app-path.txt"
if [[ "$*" == --preview ]]; then
    xcrun swiftc -swift-version 5 -D SNAPSHOT macos/launcher/*.swift -o "$work/preview"
    (cd "$work" && ./preview)
fi
echo "$app"
