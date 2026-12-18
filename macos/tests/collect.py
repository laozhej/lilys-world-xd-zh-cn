"""Summarize selected finished QA runs. Never export game text, saves or personal log lines."""
from collections import Counter
import hashlib
import json
from pathlib import Path
import plistlib
import re

ROOT = Path(__file__).resolve().parents[2]
Q = ROOT / "t0/checks"
EVIDENCE = ROOT / "evidence"
VERSION = plistlib.loads((ROOT / "macos/launcher/Info.plist").read_bytes())["CFBundleShortVersionString"]
checks = [
    "pocMacA", "qaMacB2", "qaMacB4", "qaMacB3", "qaMacB5", "qaMacB-en2", "qaMacB-en4",
    "storeEnglish", "pocMacBRestart", "facesMacB", "facesenglishMacB", "layoutpagesMacB2",
    "layoutpagesMacB4", "layoutShipMac2", "layoutShipMac4", "focusMac2", "focusMac4", "qaPortable2",
]


def require(condition, name):
    if not condition:
        raise ValueError(name)


def text(path):
    return path.read_text(encoding="utf-8-sig", errors="replace")


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def collect():
    results = {}
    glyphs = len(json.loads((ROOT / "out/mac/zh-CN.json").read_bytes())["glyphs"])
    plugin_line = f"Loading [Lily CN {VERSION}]"
    for key in checks:
        base = Q if key != "qaPortable2" else ROOT / "scenePortable/checks"
        asserted = base / (key + "-assert.log")
        finished = text(base / (key + "-completed.txt")).strip()
        player = base / (key + "-player.log")
        log = text(player)
        lines = text(asserted).splitlines()
        passed = [s for s in lines if s.startswith("PASS ")]
        failed = [s.split()[1] for s in lines if s.startswith("FAIL ")]
        require("PROBE END" in log and finished == "PROBE END", "incomplete " + key)
        require("native-arm64 Mach-O cputype=0x0100000c" in log and "PASS private-home" in log, key)
        require(plugin_line in log and "verified 8/8" in log and "I2 text=352/352" in log and
                f"warm={glyphs} missing=0" in log, key)
        errors = sum(1 for row in log.splitlines()
                     if re.search(r"^\[Error\s*:|^\w*(?:\.\w+)*Exception:", row))
        results[key] = {
            "passed": len(passed),
            "failed": failed,
            "errors": errors,
            "screenshots": len(list(base.glob(key + "-*.png"))),
            "tests": dict(Counter(s.split()[1] for s in passed)),
            "assertions_sha256": digest(asserted),
            "player_log_sha256": digest(player),
        }
        require(passed and not failed and not errors, (key, len(passed), failed, errors))
    require("startup=English (United States) saved=English (United States)" in
            text(Q / "pocMacBRestart-player.log"), "language persistence")
    require("SteamAPI_Init() succeeded." in text(ROOT / "scenePortable/checks/qaPortable2-player.log"),
            "Steam API external load")
    for key, total in [("qaMacB2", 739), ("qaMacB-en2", 739), ("qaMacB4", 199), ("qaMacB-en4", 199)]:
        log = text(Q / (key + "-assert.log"))
        require(f"checked={total} wrong=0" in log and f"parsed={total} total={total}" in log, key)
    audit = {}
    for key, scene in [("qaMacB2", "1"), ("qaMacB2", "2"), ("qaMacB4", "4"),
                       ("qaMacB5", "5"), ("qaMacB2", "prefab")]:
        rows = text(Q / f"{key}-{scene}-audit.tsv").splitlines()
        counts = Counter(r.split("\t")[1] for r in rows)
        require(not (counts["miss"] or counts["unresolved"]), scene)
        audit[scene] = dict(counts)
    require(sum(sum(c.values()) for c in audit.values()) == 4652, "TMP object count")
    for mode in ("normal", "plain"):
        captured = text(EVIDENCE / ("final-" + mode + "-bep.log"))
        require(plugin_line in captured and "scene=1 language=Chinese" in captured, mode)
        require("Private QA" not in captured and "Lily Mac gate" not in captured, "test plugin in runtime")
        require(("plain Noto mode" in captured) == (mode == "plain"), "font mode")
        require("launcherStatus=0" in text(EVIDENCE / f"final-{mode}.log"), "exit code")
    require("Save backup: true" in text(EVIDENCE / "final-plain.log"), "save backup")
    require(text(EVIDENCE / "guard-before.txt") == text(EVIDENCE / "guard-after.txt"), "game hashes changed")
    require("check=0" in text(EVIDENCE / "final-check.txt"), "signed launcher")
    release = ROOT / "release/macos" / f"LilyCN-{VERSION}-macOS.zip"
    require(digest(release) in text(EVIDENCE / "final-check.txt"), "ZIP changed since verification")
    return {
        "version": VERSION,
        "glyphs": glyphs,
        "target": "macOS 27.3 arm64, Steam 27263652, Unity 2022.3.62f2",
        "plugin_sha256": digest(ROOT / "out/mac/LilyCN.dll"),
        "catalog_sha256": digest(ROOT / "out/mac/zh-CN.json"),
        "release_sha256": digest(release),
        "runs": len(results),
        "passed": sum(r["passed"] for r in results.values()),
        "screenshots": sum(r["screenshots"] for r in results.values()),
        "tmp": audit,
        "results": results,
    }


if __name__ == "__main__":
    summary = collect()
    dest = ROOT / "macos/evidence" / VERSION
    dest.mkdir(parents=True, exist_ok=True)
    (dest / "results.json").write_text(json.dumps(summary, indent=2) + "\n", encoding="utf-8")
    print({k: v for k, v in summary.items() if k not in ("results", "tmp")})
