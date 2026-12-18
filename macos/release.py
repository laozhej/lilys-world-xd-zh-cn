"""Package an already signed Lily CN.app. No signing or edits to the game."""
import argparse
from hashlib import sha256
import json
import plistlib
import stat
from pathlib import Path
import zipfile

ROOT = Path(__file__).resolve().parents[1]
INFO = plistlib.loads((ROOT / "macos/launcher/Info.plist").read_bytes())
VERSION = INFO["CFBundleShortVersionString"]
NAME = f"LilyCN-{VERSION}-macOS"
APP = NAME + "/Lily CN.app/"
RES = APP + "Contents/Resources/"
EXE = APP + "Contents/MacOS/LilyCN"


def check(test, name):
    if not test:
        raise ValueError(name)


def audit(path):
    from io import BytesIO
    with zipfile.ZipFile(path) as z:
        check(z.testzip() is None, "CRC")
        names = z.namelist()
        allowed = {EXE, APP + "Contents/Info.plist", APP + "Contents/_CodeSignature/CodeResources",
                   RES + "LilyCN.icns", RES + "Runtime.zip", RES + "Target.json",
                   NAME + "/使用说明.txt", NAME + "/Sources.txt"}
        allowed.update(RES + "Licenses/" + p.name for p in (ROOT / "macos/licenses").glob("*.txt"))
        allowed.add(RES + "Licenses/Font-Licenses.txt")
        check(len(names) == len(allowed) and set(names) == allowed, "unexpected bundle files")
        check((z.getinfo(EXE).external_attr >> 16) & 0o111, "launcher executable bit")
        check(z.read(EXE)[:4] == bytes.fromhex("cafebabe"), "universal Mach-O")
        info = plistlib.loads(z.read(APP + "Contents/Info.plist"))
        check(info["CFBundleIdentifier"] == "local.lilysworld.cn.launcher", "wrong app ID")
        check(info["CFBundleShortVersionString"] == VERSION and
              info["CFBundleVersion"] == INFO["CFBundleVersion"], "stale launcher")
        manifest = json.loads(z.read(RES + "Target.json"))
        raw = z.read(RES + "Runtime.zip")
        check(sha256(raw).hexdigest() == manifest["payload"], "runtime digest")
        check(manifest["build"] == "27263652" and len(manifest["files"]) == 8, "target game")
        with zipfile.ZipFile(BytesIO(raw)) as data:
            check(data.testzip() is None, "runtime CRC")
            check(len(data.namelist()) == 29, "runtime file count")
            for name in data.namelist():
                check(not name.startswith("/") and ".." not in name.split("/"), name)
                check(sha256(data.read(name)).hexdigest() == manifest["entries"][name], name)
                check(not any(part in name for part in [".app/", "Assembly-CSharp", "Player.log",
                      "LilyProbe", "Gate.dll", ".es3", "steam_appid", "evidence/", "qa/"]), name)
            prefix = "BepInEx/plugins/LilyCN/"
            check(set(k for k in data.namelist() if k.startswith("BepInEx/plugins/")) ==
                  {prefix + f for f in ["LilyCN.dll", "zh-CN.json", "Font-Licenses.txt",
                   "LilyCN-Pixel.ttf", "LilyCN-Ink.ttf", "LilyCN-Pop.ttf"]}, "plugin list")
            dll = data.read(prefix + "LilyCN.dll")
            # BepInPlugin serializes its ID, display name and version in sequence.
            version = VERSION.encode("ascii")
            marker = b"local.lilysworld.cn\x07Lily CN" + bytes([len(version)]) + version + b"\0\0"
            check(marker in dll and b"BepInEx.Unity.Mono" in dll, "wrong Mac plugin version")
            catalog = json.loads(data.read(prefix + "zh-CN.json"))
            check(catalog["macBuild"] == manifest["build"] and len(catalog["i2"]) == 352, "catalog version")
            check(sum(map(len, catalog["yarn"].values())) == 739, "Yarn length")
            check(sum(map(len, catalog["subs"].values())) == 402, "subtitle count")
            check(len(catalog["macNotepad"]) == 5, "native message count")
    return sha256(path.read_bytes()).hexdigest()


def pack(app, destination):
    check(app.name == "Lily CN.app" and app.is_dir() and not app.is_symlink(), "not a launcher")
    files = {}
    for item in app.rglob("*"):
        check(not item.is_symlink(), item)
        if item.is_file() and item.name != ".DS_Store":
            files[APP + item.relative_to(app).as_posix()] = item
    files[NAME + "/使用说明.txt"] = ROOT / "macos/README-安装.txt"
    files[NAME + "/Sources.txt"] = ROOT / "macos/Sources.txt"
    destination.mkdir(parents=True, exist_ok=True)
    release = destination / (NAME + ".zip")
    staging = release.with_suffix(".partial")
    with zipfile.ZipFile(staging, "w") as z:
        for name, file in sorted(files.items()):
            info = zipfile.ZipInfo(name, date_time=(2026,12,17,0,0,0))
            info.create_system = 3
            info.external_attr = (stat.S_IFREG | (0o755 if name == EXE else 0o644)) << 16
            compression = zipfile.ZIP_STORED if name.endswith("Runtime.zip") else zipfile.ZIP_DEFLATED
            z.writestr(info, file.read_bytes(), compress_type=compression)
    digest = audit(staging)
    staging.replace(release)
    sums = digest + "  " + release.name + "\n"
    (destination / (NAME + ".sha256")).write_text(sums, encoding="utf-8", newline="\n")
    print(sums, end="")


if __name__ == "__main__":
    p = argparse.ArgumentParser()
    p.add_argument("--app", type=Path)
    p.add_argument("--output", type=Path, default=ROOT / "release/macos")
    args = p.parse_args()
    app = args.app or Path((ROOT / "out/mac/app-path.txt").read_text(encoding="utf-8").strip())
    pack(app, args.output)
