"""Compare the shipped schema with the Mac handoff. Reads private sources locally."""
import argparse
import csv
from collections import Counter, defaultdict
from hashlib import sha256
import json
from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools"))
from format_checks import TOKEN, expected_tokens, protected_source, key as row_key


def check(ok, label):
    if not ok:
        raise ValueError(label)


def read_csv(name):
    with (ROOT / name).open(encoding="utf-8-sig", newline="") as f:
        return list(csv.DictReader(f))


def digest(text):
    return sha256(text.encode()).hexdigest()


def verify(handoff, extra):
    inventory = handoff / "data/inventory"

    def load(name):
        return json.loads((inventory / (name + ".json")).read_bytes())

    runtime = json.loads((ROOT / "out/mac/zh-CN.json").read_bytes())
    edits = json.loads((ROOT / "data/layout.json").read_bytes())
    target = json.loads((ROOT / "out/mac/bundle/Target.json").read_bytes())
    expected = json.loads((handoff / "plugin/manifest.template.json").read_bytes())
    check(target["files"] == expected["guardHashes"] and target["build"] == runtime["macBuild"] ==
          str(expected["game"]["steamBuildId"]), "version drift")
    check(len(runtime["glyphs"]) == len(set(runtime["glyphs"])), "duplicate warm glyphs")
    check(set(map(ord, runtime["glyphs"])) <= set(load("font_coverage")["codepoints"]), "font source coverage")
    sources = {r["term"]: r["source"] for r in load("i2.terms") if r["term_type"] == 0}

    # The workbooks hold the assist-mode wording; the catalog tables hold the default text.
    def bilingual(shown):
        return runtime["clues"].get(shown, shown)
    ws = read_csv("data/i2.csv")
    check(sources.keys() == runtime["i2"].keys(), "wrong I2 keys")
    for row in ws:
        if row["term_type"] == "0":
            check(sources[row["term"]] == (row["en"] or row["term"]), row["idx"])
            check(bilingual(runtime["i2"][row["term"]]) == row["zh"], row["idx"])
    check([r["term"] for r in load("i2.missing_terms")] == ["A new way to chat privately"] and
          runtime["i2"]["Seclink/A new way to chat privately"], "missing alias")

    mac = {r["line_id"]: r for r in load("yarn.lines")}
    link = {r["windows_line_id"]: r for r in read_csv("macos/data/yarn-map.csv")}
    check(len(link) == len(mac) == 739 and set(mac).isdisjoint(link), "wrong Yarn keys")
    check({r["mac_line_id"] for r in link.values()} == set(mac), "Yarn coverage")
    for row in read_csv("data/yarn.csv"):
        pair = link[row["line_id"]]
        line = mac[pair["mac_line_id"]]
        check(line["project"].replace(" ", "") == pair["windows_project"] == row["project"], "Yarn project")
        check(line["source"] == row["en"] and line["kind"] == pair["kind"], "Yarn source/type")
        check(bilingual(runtime["yarn"][row["project"]][line["line_id"]]) == row["zh"], "wrong Yarn translation")

    for group in ("i2", "yarn", "video", "phone", "code", "ui", "hints", "dynamic",
                  "tmp_0", "tmp_450", "tmp_820", "extra"):
        for row in read_csv("data/" + group + ".csv"):
            if not row["zh"]:
                check(row.get("kind") in ("i2", "keep", "dynamic") or row.get("term_type") in ("9", "5"),
                      group + " untranslated")
                continue
            source = row.get("en") or row.get("text") or row.get("term")
            key = row_key(group, row)
            protected = protected_source(key, source)
            check(TOKEN.findall(row["zh"]) == expected_tokens(protected, edits.get(key, {}).get("remove", [])), key)

    # Compare unrounded source timings with the exported float text.
    special = json.loads(extra.read_bytes())
    check(len(special["phone"]) == 18 and len(special["notepad"]) == 5, "missing supplemental rows")
    check({digest(s) for s in special["notepad"]} == set(runtime["macNotepad"]), "TextEdit source mismatch")
    for kind, rows in (("phone", special["phone"]), ("video", load("video_subtitles.instances"))):
        count = 0
        for r in rows:
            pid = r["id"] if kind == "phone" else r["component_path_id"]
            values = runtime["subs"][f"{kind}/{r['scene']}/{pid}"][r["index"]]
            check(values["source"] == digest(r["en"] if kind == "phone" else r["english"]), kind + " source")
            for k in ("start", "end"):
                check(abs(values[k] - r[k if kind == "phone" else k + "_time"]) < 1e-5, kind + " timing")
            count += 1
        check(count == (18 if kind == "phone" else 232), kind + " count")

    by_source = defaultdict(list)
    for row in read_csv("out/coverage.csv"):
        by_source[row["en"]].append(row)
    result = Counter()
    for source in load("tmp.static"):
        if source["trivial_heuristic"]:
            continue
        s = source["source"]
        if s == "App" and source["examples"] == ["sharedassets4.assets::DuplicateFlyoutItem/Label"]:
            result["mac_prefab"] += 1
            continue
        matches = [r for r in by_source[s] if r["key"].split(":")[0] + "::" + r["path"] in source["examples"]]
        check(bool(matches), source["unit_id"])
        fallback = [r for r in matches if r["decision"] != "context"]
        check(len({(r["decision"], r["zh"]) for r in fallback}) <= 1, source["unit_id"])
        for row in matches:
            if row["decision"] == "context":
                rules = [rule["zh"] for rule in runtime["contexts"]
                         if rule["en"] == s and row["path"].endswith(rule["suffix"])]
                check(rules == [row["zh"]], source["unit_id"] + " " + row["path"])
            elif row["zh"] and row["zh"] != s:
                check(runtime["texts"][digest(s)]["zh"] == row["zh"], source["unit_id"])
        result["context" if len(fallback) != len(matches) else matches[0]["decision"]] += 1
    check(sum(result.values()) == 1304, "TMP coverage")
    print("PASS: 8 hashes, 352 I2 + alias, 739 Yarn, 232 video, 18 phone, 5 native messages")
    print("TMP classification", dict(result), "warm characters", len(runtime["glyphs"]))


if __name__ == "__main__":
    args = argparse.ArgumentParser()
    args.add_argument("handoff", type=Path)
    args.add_argument("surfaces", type=Path)
    a = args.parse_args()
    verify(a.handoff, a.surfaces)
