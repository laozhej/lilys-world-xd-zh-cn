#!/bin/bash
# Open the installer from the mounted DMG in the logged-in session, confirm it stays up and
# detects the game, then quit it. Read-only: no button is pressed.
set -u
PKG="$(cd "$(dirname "$0")/.." && pwd)"
H="$(cd "$PKG/.." && pwd)"
VERSION="$(/usr/libexec/PlistBuddy -c 'Print :CFBundleShortVersionString' "$PKG/InstallerApp/Info.plist")"
DMG="$H/dist/LilyCN-$VERSION-macOS-unsigned.dmg"
M=/tmp/lilycn-launch
OUT="$H/reports/t9_real_game/launch.txt"
mkdir -p "$M" "$(dirname "$OUT")"
hdiutil attach -nobrowse -readonly -mountpoint "$M" "$DMG" >/dev/null 2>&1
APP="$M/安装 Lily CN 中文补丁.app"
log="$HOME/Library/Logs/LilyCN/installer.log"
before=$(wc -l < "$log" 2>/dev/null || echo 0)
open -n "$APP"
sleep 6
pid=$(pgrep -f "$M/.*/LilyCNInstaller" | head -1)
{
    echo "opened: $APP"
    if [ -n "$pid" ]; then echo "running: pid $pid after 6 s"; ps -o pid,etime,command -p "$pid" | tail -1 | cut -c1-160
    else echo "NOT running after 6 s"; fi
    echo "status as the window sees it:"
    "$APP/Contents/MacOS/LilyCNInstaller" --cli status
} > "$OUT" 2>&1
[ -n "$pid" ] && kill -TERM "$pid"
sleep 2
pgrep -f "$M/.*/LilyCNInstaller" >/dev/null && echo "still running" >> "$OUT" || echo "quit cleanly" >> "$OUT"
hdiutil detach "$M" >/dev/null 2>&1
cat "$OUT"
