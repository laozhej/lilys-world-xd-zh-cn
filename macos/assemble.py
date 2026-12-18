"""Assemble the offline payload and verified fingerprints, without the player or QA tools."""
from pathlib import Path
from hashlib import sha256
import argparse
import json
import re
import zipfile

ROOT = Path(__file__).resolve().parents[1]
LOADER_SHA = "fc30e035972c71e0db569098c6a34a6fe61da146a887f94fbfaf4eb6c106150f"


def checked(condition, message):
    if not condition:
        raise ValueError(message)


def file_hash(path):
    return sha256(path.read_bytes()).hexdigest()


def assemble(archive, output):
    checked(file_hash(archive) == LOADER_SHA, "Expected the official BepInEx 6 BE 793 Mono macOS archive")
    output.mkdir(parents=True, exist_ok=True)
    mac = ROOT / "macos"
    plugin = ROOT / "out/mac"
    catalog = json.loads((plugin / "zh-CN.json").read_bytes())
    checked(catalog.get("macBuild") == "27263652" and len(catalog.get("macNotepad", {})) == 5, "wrong catalog")
    files = dict(re.findall(r'\{ "([A-Za-z0-9./-]+)", "([a-f0-9]{64})" \}', (mac / "src/Mac.cs").read_text("utf-8")))
    checked(set(files) == {"Managed/Assembly-CSharp.dll", "resources.assets", "sharedassets2.assets",
                           *(f"level{i}" for i in range(1, 6))}, "missing game files")
    with zipfile.ZipFile(archive) as z:
        payload = {n: z.read(n) for n in z.namelist() if not n.endswith("/")}
    checked(len(payload) == 23, "unexpected core files")
    directory = "BepInEx/plugins/LilyCN/"
    for file in [plugin / "LilyCN.dll", plugin / "zh-CN.json", ROOT / "faces/Font-Licenses.txt",
                 *(ROOT / f"faces/LilyCN-{kind}.ttf" for kind in ("Pixel", "Ink", "Pop"))]:
        payload[directory + file.name] = file.read_bytes()
    checked(b"LilyProbe" not in payload[directory+"LilyCN.dll"] and
            b"BepInEx.Unity.Mono" in payload[directory+"LilyCN.dll"], "expected Mac plugin")
    archive = output / "Runtime.zip"
    with zipfile.ZipFile(archive, "w") as z:
        for name, data in sorted(payload.items()):
            info = zipfile.ZipInfo(name, date_time=(2026, 12, 17, 0, 0, 0))
            info.create_system = 3
            mode = 0o100755 if name in ("run_bepinex.sh", "libdoorstop.dylib") else 0o100644
            info.external_attr = mode << 16
            z.writestr(info, data, compress_type=zipfile.ZIP_DEFLATED, compresslevel=9)
    report = {"files": files, "payload": file_hash(archive), "build": "27263652",
              "entries": {name: sha256(data).hexdigest() for name, data in sorted(payload.items())}}
    (output / "Target.json").write_text(json.dumps(report, indent=2)+"\n", encoding="utf-8", newline="\n")
    print(len(payload), "runtime files", archive.stat().st_size, report["payload"])


if __name__ == "__main__":
    p = argparse.ArgumentParser()
    p.add_argument("--loader", type=Path, required=True)
    p.add_argument("--output", type=Path, default=ROOT / "out/mac/bundle")
    args = p.parse_args()
    assemble(args.loader, args.output)
