"""Build the installer payload (Runtime.zip + manifest.json) from the pinned BepInEx archive
and the cross-compiled Lily CN inputs. Deterministic: fixed timestamps, sorted entries.

usage: make_payload.py --loader BepInEx-793.zip --inputs DIR --version 0.3.0 --out DIR [--game GAME_ROOT]
"""
import argparse
import hashlib
import json
import re
import sys
import zipfile
from pathlib import Path

LOADER_SHA = "fc30e035972c71e0db569098c6a34a6fe61da146a887f94fbfaf4eb6c106150f"
PLUGIN = "BepInEx/plugins/LilyCN/"
INPUTS = ["LilyCN.dll", "zh-CN.json", "Font-Licenses.txt", "LilyCN-Pixel.ttf", "LilyCN-Ink.ttf", "LilyCN-Pop.ttf"]
GUARD = {"Managed/Assembly-CSharp.dll", "resources.assets", "sharedassets2.assets", *(f"level{i}" for i in range(1, 6))}


def sha(data):
    return hashlib.sha256(data).hexdigest()


def need(ok, why):
    if not ok:
        sys.exit("make_payload: " + why)


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--loader", type=Path, required=True)
    p.add_argument("--inputs", type=Path, required=True)
    p.add_argument("--version", required=True)
    p.add_argument("--out", type=Path, required=True)
    p.add_argument("--game", type=Path, help="optional real game root: re-measure the guard hashes")
    a = p.parse_args()

    raw = a.loader.read_bytes()
    need(sha(raw) == LOADER_SHA, "BepInEx archive is not the pinned 6.0.0-be.793 macOS build")
    sums = {}
    for line in (a.inputs / "inputs.sha256").read_text("utf-8").splitlines():
        if line.strip():
            h, name = line.split(None, 1)
            sums[name.strip().lstrip("*")] = h.lower()
    for name in INPUTS + ["Mac.cs"]:
        need(sums.get(name) == sha((a.inputs / name).read_bytes()), f"input {name} does not match inputs.sha256")

    with zipfile.ZipFile(a.loader) as z:
        payload = {n: z.read(n) for n in z.namelist() if not n.endswith("/")}
    need(len(payload) == 23, "unexpected BepInEx core file count")
    for name in INPUTS:
        payload[PLUGIN + name] = (a.inputs / name).read_bytes()
    dll = payload[PLUGIN + "LilyCN.dll"]
    v = a.version.encode()
    need(b"local.lilysworld.cn\x07Lily CN" + bytes([len(v)]) + v + b"\0\0" in dll, "plugin version is not " + a.version)
    need(b"BepInEx.Unity.Mono" in dll and b"LilyProbe" not in dll, "not the Mac release plugin")
    catalog = json.loads(payload[PLUGIN + "zh-CN.json"])
    need(catalog.get("macBuild") == "27263652" and len(catalog["i2"]) == 352, "wrong Mac catalog")
    need(sum(map(len, catalog["yarn"].values())) == 739 and sum(map(len, catalog["subs"].values())) == 402
         and len(catalog["macNotepad"]) == 5, "incomplete Mac catalog")

    guard = dict(re.findall(r'\{ "([A-Za-z0-9./-]+)", "([a-f0-9]{64})" \}', (a.inputs / "Mac.cs").read_text("utf-8")))
    need(set(guard) == GUARD, "guard hashes missing from Mac.cs")
    if a.game:
        data = a.game / "lily's world XD.app/Contents/Resources/Data"
        for rel, want in guard.items():
            need(sha((data / rel).read_bytes()) == want, f"installed game differs from plugin guard: {rel}")

    a.out.mkdir(parents=True, exist_ok=True)
    runtime = a.out / "Runtime.zip"
    with zipfile.ZipFile(runtime, "w") as z:
        for name, data in sorted(payload.items()):
            info = zipfile.ZipInfo(name, date_time=(2026, 12, 17, 0, 0, 0))
            info.create_system = 3
            mode = 0o100755 if name in ("run_bepinex.sh", "libdoorstop.dylib") else 0o100644
            info.external_attr = mode << 16
            z.writestr(info, data, compress_type=zipfile.ZIP_DEFLATED, compresslevel=9)
    manifest = {
        "schema": 1,
        "product": "Lily CN",
        "patchVersion": a.version,
        "dataSchema": catalog.get("schema", 1),
        "game": {"appId": "3195580", "buildid": "27263652", "bundleId": "com.SonderingEmily.lily-s-world-XD"},
        "guardHashes": dict(sorted(guard.items())),
        "payload": sha(runtime.read_bytes()),
        "dataFiles": {n: sha(d) for n, d in sorted(payload.items())},
        "executable": ["libdoorstop.dylib", "run_bepinex.sh"],
        "generatedAt": "2026-12-20T00:00:00Z",
        "sourceInventory": f"BepInEx-Unity.Mono-macos-x64-6.0.0-be.793+dbc82f0 ({LOADER_SHA}); "
                           f"Lily CN {a.version} Mac plugin {sums['LilyCN.dll']}; catalog {sums['zh-CN.json']}",
    }
    (a.out / "manifest.json").write_text(json.dumps(manifest, indent=2, ensure_ascii=False) + "\n", "utf-8")
    print(f"payload: {len(payload)} files, Runtime.zip {runtime.stat().st_size} bytes sha256 {manifest['payload']}")


if __name__ == "__main__":
    main()
