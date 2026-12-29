"""Generate the Mac catalog without changing the Windows runtime data."""
import argparse
import csv
from hashlib import sha256
import json
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[1]
MAC = ROOT / "macos"
COUNTS = {"SeclinkChat": 199, "SteamChatProject": 8, "PhoneChatProgram": 460, "AlexSeclink": 72}


def read_csv(path):
    with path.open(encoding="utf-8-sig", newline="") as f:
        return list(csv.DictReader(f))


def digest(value):
    return sha256(value.encode("utf-8")).hexdigest()


def require(value, reason):
    if not value:
        raise ValueError(reason)


def remap(win, rows, links, clues):
    # A few identical answers have different translations in different branches.
    # Index by project and the compiled ID. Never fall back to row order.
    lookup = {(r["project"], r["line_id"]): r for r in rows}
    require(len(lookup) == len(rows) == len(links) == 739, "missing or duplicate Windows rows")
    require({k: len(v) for k, v in win.items()} == COUNTS, "wrong Windows catalog")
    require(sum(x["kind"] == "option" for x in links) == 130, "option mapping")
    source_ids = {key for _, key in lookup}
    used = set()
    result = {p: {} for p in COUNTS}
    for link in links:
        project, old, new = (link[k] for k in ("windows_project", "windows_line_id", "mac_line_id"))
        require(new not in used and new not in source_ids and re.fullmatch("line:[0-9a-f]+", new), new)
        used.add(new)
        row = lookup.pop((project, old))
        require(link["source_sha256"] == digest(row["en"]), "Yarn source drift " + old)
        # The workbook holds the bilingual wording; clue lines are Chinese only by default.
        shown = win[project][old]
        require(row["zh"].strip() and clues.get(shown, shown) == row["zh"], "stale translation " + old)
        result[project][new] = shown
    require(not lookup and {k: len(v) for k, v in result.items()} == COUNTS, "unmapped Yarn lines")
    return result


def build(source, destination):
    raw = source.read_bytes()
    meta = json.loads((ROOT / "out/coverage.json").read_bytes())
    require(sha256(raw).hexdigest() == meta["json_sha256"], "Rebuild out/zh-CN.json with tools/catalog.py")
    data = json.loads(raw)
    require(data["schema"] == 1 and len(data["i2"]) == 352, "invalid I2 table")
    require(sum(map(len, data["subs"].values())) == 402, "subtitle table mismatch")
    data["yarn"] = remap(data["yarn"], read_csv(ROOT / "data/yarn.csv"), read_csv(MAC / "data/yarn-map.csv"), data["clues"])
    data["macBuild"] = "27263652"
    data["macNotepad"] = json.loads((MAC / "data/notepad.json").read_bytes())
    require(len(data["macNotepad"]) == 5 and all(re.fullmatch("[a-f0-9]{64}", k) and v.strip()
            for k, v in data["macNotepad"].items()), "TextEdit table mismatch")
    data["glyphs"] = "".join(dict.fromkeys(data["glyphs"] + "应用"))
    require(destination.resolve() != source.resolve(), "refusing to overwrite the Windows catalog")
    destination.parent.mkdir(parents=True, exist_ok=True)
    output = json.dumps(data, ensure_ascii=False, separators=(",", ":")).encode("utf-8")
    destination.write_bytes(output)
    print(f"Mac {data['macBuild']} I2=352 Yarn=739 options=130 subtitles=402 native=5 "
          f"TMP={len(data['keys'])} glyphs={len(data['glyphs'])} sha256={sha256(output).hexdigest()}")


if __name__ == "__main__":
    p = argparse.ArgumentParser()
    p.add_argument("--source", type=Path, default=ROOT / "out/zh-CN.json")
    p.add_argument("--out", type=Path, default=ROOT / "out/mac/zh-CN.json")
    args = p.parse_args()
    build(args.source, args.out)
