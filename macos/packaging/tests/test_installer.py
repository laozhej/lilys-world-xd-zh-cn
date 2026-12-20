"""Scripted tests for the Lily CN installer, run on macOS against fake targets.

Fake games are APFS clones (cp -c) of the real Steam install, so signatures and guard
hashes are real and nothing is copied byte for byte. The real install is only read.
usage: python3 -I tests/test_installer.py [--app PATH] [--work /tmp/lilycn-t9] [--json results.json]
"""
import argparse
import hashlib
import json
import os
import shutil
import subprocess
import sys
import time
from pathlib import Path

PKG = Path(__file__).resolve().parents[1]
REAL = Path.home() / "Library/Application Support/Steam/steamapps/common/lily's world XD"
APPNAME = "lily's world XD.app"
results = []


def sha(p):
    return hashlib.sha256(Path(p).read_bytes()).hexdigest()


def tree(root):
    """Every file outside the .app with its hash and mode (the .app is checked by codesign)."""
    out = {}
    root = Path(root)
    for dirpath, dirs, files in os.walk(root):
        rel = Path(dirpath).relative_to(root)
        if rel.parts and rel.parts[0] == APPNAME:
            dirs[:] = []
            continue
        if not rel.parts:
            dirs[:] = [d for d in dirs if d != APPNAME]
        for f in files:
            p = Path(dirpath) / f
            out[str((rel / f).as_posix())] = (sha(p), oct(p.stat().st_mode & 0o777))
        for d in dirs:
            out[str((rel / d).as_posix()) + "/"] = ("dir", "")
    return out


class Env:
    def __init__(self, app, work):
        self.bin = Path(app) / "Contents/MacOS/LilyCNInstaller"
        self.work = Path(work)
        self.steam = self.work / "steam"
        self.support = self.work / "support"
        self.logs = self.work / "logs"
        self.manifest = json.loads((Path(app) / "Contents/Resources/payload/manifest.json").read_text())

    def run(self, *args, env=None, test=True, check=None):
        e = dict(os.environ)
        e.pop("LILYCN_INSTALLER_TEST", None)
        if test:
            e.update(LILYCN_INSTALLER_TEST="1", LILYCN_TEST_LOGDIR=str(self.logs), LILYCN_QUIET="1")
        e.update(env or {})
        cmd = [str(self.bin), "--cli", *args]
        if test and "--support" not in args:
            cmd += ["--support", str(self.support)]
        if "--steam-root" not in args:
            cmd += ["--steam-root", str(self.steam)]
        p = subprocess.run(cmd, env=e, capture_output=True, text=True, timeout=600)
        return p.returncode, (p.stdout + p.stderr).strip()

    def game(self, name, library=None, mutate=None):
        lib = Path(library) if library else self.work / ("lib-" + name)
        root = lib / "steamapps/common/lily's world XD"
        root.mkdir(parents=True, exist_ok=True)
        subprocess.run(["cp", "-cR", str(REAL / APPNAME), str(root) + "/"], check=True)
        acf = lib / "steamapps/appmanifest_3195580.acf"
        acf.write_text('"AppState"\n{\n\t"appid"\t\t"3195580"\n\t"installdir"\t\t"lily\'s world XD"\n\t"buildid"\t\t"27263652"\n}\n')
        if mutate:
            mutate(root)
        return root


def record(tid, name, ok, detail=""):
    results.append({"id": tid, "name": name, "ok": bool(ok), "detail": detail[:600]})
    print(("PASS" if ok else "FAIL") + f" {tid} {name}" + ("" if ok else f"\n      {detail[:600]}"))


def fake_steam(env, extra_lib, opts=None):
    s = env.steam
    (s / "steamapps").mkdir(parents=True, exist_ok=True)
    opts = opts or {"10001": None, "10002": "-windowed"}
    (s / "steamapps/libraryfolders.vdf").write_text(
        '"libraryfolders"\n{\n\t"0"\n\t{\n\t\t"path"\t\t"%s"\n\t}\n\t"1"\n\t{\n\t\t"path"\t\t"%s"\n\t\t"apps"\n\t\t{\n\t\t\t"3195580"\t\t"1"\n\t\t}\n\t}\n}\n'
        % (s, extra_lib))
    for uid, opt in sorted(opts.items()):
        cfg = s / "userdata" / uid / "config"
        cfg.mkdir(parents=True, exist_ok=True)
        app = '\t\t\t\t\t"3195580"\n\t\t\t\t\t{\n\t\t\t\t\t\t"LastPlayed"\t\t"0"\n' + \
              ('' if opt is None else f'\t\t\t\t\t\t"LaunchOptions"\t\t"{opt}"\n') + '\t\t\t\t\t}\n'
        (cfg / "localconfig.vdf").write_text(
            '"UserLocalConfigStore"\n{\n\t"Software"\n\t{\n\t\t"Valve"\n\t\t{\n\t\t\t"Steam"\n\t\t\t{\n\t\t\t\t"apps"\n\t\t\t\t{\n'
            '\t\t\t\t\t"440"\n\t\t\t\t\t{\n\t\t\t\t\t\t"LaunchOptions"\t\t"-novid"\n\t\t\t\t\t}\n' + app +
            '\t\t\t\t}\n\t\t\t}\n\t\t}\n\t}\n\t"friends"\n\t{\n\t\t"name"\t\t"x"\n\t}\n}\n')


def launch_values(env):
    out = {}
    for uid in ("10001", "10002"):
        text = (env.steam / "userdata" / uid / "config/localconfig.vdf").read_text()
        out[uid] = text
    return out


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--app", default=str(PKG / "build/安装 Lily CN 中文补丁.app"))
    ap.add_argument("--work", default="/tmp/lilycn-t9")
    ap.add_argument("--json", default=str(PKG / "build/test-results.json"))
    ap.add_argument("--snapshots", help="also render the UI pages into this folder")
    a = ap.parse_args()
    if not (REAL / APPNAME).is_dir():
        sys.exit("real game not installed; these tests clone it")
    shutil.rmtree(a.work, ignore_errors=True)
    env = Env(a.app, a.work)
    env.work.mkdir(parents=True)
    m = env.manifest
    files = m["dataFiles"]
    real_before = {"tree": tree(REAL), "sig": subprocess.run(["codesign", "--verify", "--deep", "--strict", str(REAL / APPNAME)]).returncode}

    rc, out = env.run("verify-payload")
    record("T01", "payload manifest and Runtime.zip verify", rc == 0 and f"{len(files)} files" in out, out)

    # Detection: game only in a second library listed in libraryfolders.vdf.
    lib2 = env.work / "lib2"
    fake_steam(env, lib2)
    g = env.game("multi", library=lib2)
    rc, out = env.run("status", "--json")
    st = json.loads(out) if rc == 0 else {}
    record("T02", "finds the game in a second Steam library via libraryfolders.vdf",
           rc == 0 and st.get("root") == str(g) and st.get("guardOK") and st.get("signatureOK") and st.get("canInstall"), out)
    record("T03", "reads both fake Steam accounts' launch options",
           st.get("launchOptions") == {"10001": "", "10002": "-windowed"}, json.dumps(st.get("launchOptions")))

    # Hash guard
    def corrupt(root):
        f = root / APPNAME / "Contents/Resources/Data/level5"
        data = f.read_bytes()
        f.unlink()
        f.write_bytes(data[:-1] + bytes([data[-1] ^ 1]))
    bad = env.game("mismatch", mutate=corrupt)
    before = tree(bad)
    rc, out = env.run("install", "--target", str(bad))
    record("T04", "hash mismatch blocks install and writes nothing",
           rc == 1 and "版本不匹配" in out and "level5" in out and tree(bad) == before, out)
    rc, out = env.run("install", "--target", str(bad), "--allow-hash-mismatch-for-test", test=False)
    record("T05", "test-only override is refused outside test mode", rc == 2 and "refused" in out, out)

    # Wrong / missing structure
    empty = env.work / "empty"
    empty.mkdir()
    rc, out = env.run("install", "--target", str(empty))
    record("T06", "folder without the game app is rejected with a clear message", rc == 1 and "没有 lily's world XD.app" in out, out)
    def rebrand(root):
        plist = root / APPNAME / "Contents/Info.plist"
        plist.write_bytes(plist.read_bytes().replace(b"com.SonderingEmily.lily-s-world-XD", b"com.example.other-game-XD"))
    other = env.game("other", mutate=rebrand)
    rc, out = env.run("install", "--target", str(other))
    record("T07", "another app with the same name is rejected", rc == 1 and "不是 Steam 版" in out, out)

    # Fresh install on a clean clone
    g1 = env.game("fresh")
    pre = tree(g1)
    rc, out = env.run("install", "--target", str(g1), "--dry-run")
    record("T08", "dry run lists the files and changes nothing", rc == 0 and "将写入" in out and tree(g1) == pre, out)
    rc, out = env.run("install", "--target", str(g1))
    ok = rc == 0 and all(sha(g1 / k) == v for k, v in files.items())
    record("T09", f"install writes all {len(files)} payload files with matching SHA-256", ok, out)
    record("T10", "run_bepinex.sh and libdoorstop.dylib are executable",
           os.access(g1 / "run_bepinex.sh", os.X_OK) and os.access(g1 / "libdoorstop.dylib", os.X_OK))
    rc2, out2 = env.run("postcheck", "--target", str(g1))
    record("T11", "game .app signature and 8 guard files unchanged after install", rc2 == 0, out2)
    leftovers = [p.name for p in g1.iterdir() if p.name.startswith(".lilycn-staging") or p.name == ".lilycn-install-journal.json"]
    rec = json.loads((g1 / ".lilycn-install-record.json").read_text())
    record("T12", "install record written, no journal or staging left",
           not leftovers and rec["patchVersion"] == m["patchVersion"] and rec["bepinexCreated"] and set(rec["files"]) == set(files),
           str(leftovers))
    only_new = set(tree(g1)) - set(pre)
    expected = set(files) | {".lilycn-install-record.json"} | {d + "/" for d in rec["createdDirs"]}
    record("T13", "nothing outside the payload and record was created", only_new == expected, str(sorted(only_new ^ expected))[:500])
    mtimes = {k: (g1 / k).stat().st_mtime_ns for k in files}
    rc, out = env.run("install", "--target", str(g1))
    record("T14", "second install is a verified no-op", rc == 0 and "无需改动" in out and
           mtimes == {k: (g1 / k).stat().st_mtime_ns for k in files}, out)
    rc, out = env.run("status", "--target", str(g1), "--json")
    st = json.loads(out)
    record("T15", "status reports the installed version as intact", st["installed"] == m["patchVersion"] and st["installedOK"], out[:300])

    # Uninstall after BepInEx generated its own files
    (g1 / "BepInEx/LogOutput.log").write_text("[Info   :   BepInEx] fake\n")
    (g1 / "BepInEx/config").mkdir(exist_ok=True)
    (g1 / "BepInEx/config/BepInEx.cfg").write_text("[Logging]\n")
    (g1 / "BepInEx/cache").mkdir(exist_ok=True)
    (g1 / "BepInEx/cache/chainloader_typeloader.dat").write_bytes(b"x")
    rc, out = env.run("uninstall", "--target", str(g1))
    record("T16", "uninstall returns a fresh install to the exact pre-install tree", rc == 0 and tree(g1) == pre, out)
    rc2, out2 = env.run("postcheck", "--target", str(g1))
    record("T17", "signature and guard files still valid after uninstall", rc2 == 0, out2)
    rc, out = env.run("uninstall", "--target", str(g1))
    record("T18", "repeated uninstall is safe", rc == 0 and "无需卸载" in out and tree(g1) == pre, out)

    # Unrelated files and a foreign file with a payload name
    g2 = env.game("shared")
    (g2 / "BepInEx/config").mkdir(parents=True)
    (g2 / "BepInEx/config/OtherMod.cfg").write_text("keep me\n")
    (g2 / "BepInEx/plugins/OtherMod").mkdir(parents=True)
    (g2 / "BepInEx/plugins/OtherMod/OtherMod.dll").write_bytes(b"MZ other")
    (g2 / "changelog.txt").write_text("someone else's changelog\n")
    pre2 = tree(g2)
    rc, out = env.run("install", "--target", str(g2))
    rec2 = json.loads((g2 / ".lilycn-install-record.json").read_text()) if rc == 0 else {}
    record("T19", "existing BepInEx config and other plugins are kept; replaced file is backed up",
           rc == 0 and (g2 / "BepInEx/config/OtherMod.cfg").read_text() == "keep me\n" and
           (g2 / "BepInEx/plugins/OtherMod/OtherMod.dll").exists() and rec2.get("preexisting") == ["changelog.txt"] and
           not rec2.get("bepinexCreated") and Path(rec2.get("preexistingBackup", "/none"), "files/changelog.txt").read_text() == "someone else's changelog\n", out)
    (g2 / "BepInEx/LogOutput.log").write_text("log written by BepInEx\n")
    rc, out = env.run("uninstall", "--target", str(g2))
    after = tree(g2)
    after.pop("BepInEx/LogOutput.log", None)
    record("T20", "uninstall restores the foreign file and leaves other mods untouched",
           rc == 0 and after == pre2 and (g2 / "BepInEx/LogOutput.log").exists(), out)

    # Interrupted installs
    g3 = env.game("fail")
    pre3 = tree(g3)
    rc, out = env.run("install", "--target", str(g3), env={"LILYCN_TEST_FAIL_AFTER": "10"})
    record("T21", "a write failure mid-install rolls back to the pre-install tree",
           rc == 1 and "已恢复到安装前状态" in out and tree(g3) == pre3, out)
    rc, out = env.run("install", "--target", str(g3), env={"LILYCN_TEST_CRASH_AFTER": "7"})
    st = json.loads(env.run("status", "--target", str(g3), "--json")[1])
    rc_blocked, out_blocked = env.run("install", "--target", str(g3))
    record("T22", "a crash leaves a journal; status flags it and install is blocked",
           rc == 9 and st["journalPending"] and not st["canInstall"] and rc_blocked == 1 and "未完成" in out_blocked, out_blocked)
    rc, out = env.run("recover", "--target", str(g3))
    record("T23", "recover restores the pre-install tree after a crash", rc == 0 and tree(g3) == pre3, out)
    log = (env.logs / "installer.log").read_text()
    record("T24", "installer log records the failure, the crash and the recovery",
           "install failed" in log and "simulated crash" in log and "recover: restored" in log)

    # Upgrade from an older payload, then roll back twice
    old = env.work / "payload-old"
    shutil.copytree(Path(a.app) / "Contents/Resources/payload", old)
    om = json.loads((old / "manifest.json").read_text())
    om["patchVersion"] = "0.2.9-test"
    (old / "manifest.json").write_text(json.dumps(om))
    g4 = env.game("upgrade")
    pre4 = tree(g4)
    rc, out = env.run("install", "--target", str(g4), env={"LILYCN_TEST_PAYLOAD": str(old)})
    (g4 / "BepInEx/plugins/LilyCN/zh-CN.json").write_text("{}")   # damaged after install
    st = json.loads(env.run("status", "--target", str(g4), "--json")[1])
    rc, out = env.run("install", "--target", str(g4))
    rec4 = json.loads((g4 / ".lilycn-install-record.json").read_text())
    record("T25", "update from 0.2.9-test repairs files and keeps a snapshot",
           rc == 0 and not st["installedOK"] and rec4["patchVersion"] == m["patchVersion"] and
           rec4["lastSnapshot"]["previousRecord"]["patchVersion"] == "0.2.9-test" and
           sha(g4 / "BepInEx/plugins/LilyCN/zh-CN.json") == files["BepInEx/plugins/LilyCN/zh-CN.json"], out)
    rc, out = env.run("rollback", "--target", str(g4))
    rec4b = json.loads((g4 / ".lilycn-install-record.json").read_text())
    record("T26", "rollback returns to the previous install (including its damaged file)",
           rc == 0 and rec4b["patchVersion"] == "0.2.9-test" and (g4 / "BepInEx/plugins/LilyCN/zh-CN.json").read_text() == "{}", out)
    rc, out = env.run("rollback", "--target", str(g4))
    record("T27", "second rollback returns to the pre-install tree", rc == 0 and tree(g4) == pre4, out)

    # Steam launch options on fake userdata
    g5 = env.game("launch")
    env.run("install", "--target", str(g5))
    vdf_before = launch_values(env)
    rc, out = env.run("set-launch-options", "--target", str(g5), "--replace-existing", env={"LILYCN_TEST_STEAM_RUNNING": "1"})
    record("T28", "launch options are never written while Steam runs", rc == 1 and "Steam 正在运行" in out and launch_values(env) == vdf_before, out)
    rc, out = env.run("set-launch-options", "--target", str(g5), env={"LILYCN_TEST_STEAM_RUNNING": "0"})
    record("T29", "an existing non-empty launch option needs explicit replacement", rc == 1 and "-windowed" in out and launch_values(env) == vdf_before, out)
    rc, out = env.run("set-launch-options", "--target", str(g5), "--replace-existing", "--dry-run", env={"LILYCN_TEST_STEAM_RUNNING": "0"})
    record("T30", "dry run of the launch-option write changes nothing", rc == 0 and launch_values(env) == vdf_before, out)
    rc, out = env.run("set-launch-options", "--target", str(g5), "--replace-existing", env={"LILYCN_TEST_STEAM_RUNNING": "0"})
    st = json.loads(env.run("status", "--target", str(g5), "--json")[1])
    vals = launch_values(env)
    other_ok = all(v.count('"-novid"') == 1 and '"friends"' in v for v in vals.values())
    full = f'"{g5}/run_bepinex.sh" %command%'
    record("T31", "both accounts get the full, quoted run_bepinex.sh path; other apps' settings untouched",
           rc == 0 and st["launchOptions"] == {"10001": full, "10002": full} and other_ok, out)
    backups = list((env.support / "steam-backups").rglob("*-localconfig.vdf"))
    record("T32", "original localconfig.vdf files were backed up", len(backups) == 2 and
           sorted(b.read_text() for b in backups) == sorted(vdf_before.values()))
    rc, out = env.run("uninstall", "--target", str(g5), env={"LILYCN_TEST_STEAM_RUNNING": "0"})
    record("T33", "uninstall restores both accounts' original launch options byte for byte",
           rc == 0 and launch_values(env) == vdf_before, out)

    # An older relative value (as in the first T9 instructions) is ours: replaced without asking.
    rel = "./run_bepinex.sh %command%"
    fake_steam(env, lib2, {"10001": rel, "10002": rel})
    g8 = env.game("migrate")
    env.run("install", "--target", str(g8))
    rc, out = env.run("set-launch-options", "--target", str(g8), env={"LILYCN_TEST_STEAM_RUNNING": "0"})
    st = json.loads(env.run("status", "--target", str(g8), "--json")[1])
    full8 = f'"{g8}/run_bepinex.sh" %command%'
    ok1 = rc == 0 and st["launchOptions"] == {"10001": full8, "10002": full8}
    rc2, out2 = env.run("uninstall", "--target", str(g8), env={"LILYCN_TEST_STEAM_RUNNING": "0"})
    st2 = json.loads(env.run("status", "--target", str(g8), "--json")[1])
    record("T38", "a relative ./run_bepinex.sh value is migrated to the full path without asking, and restored on uninstall",
           ok1 and rc2 == 0 and st2["launchOptions"] == {"10001": rel, "10002": rel}, out + " | " + out2)
    fake_steam(env, lib2)

    # Lily CN files that this installer did not write
    g6 = env.game("foreign")
    (g6 / "BepInEx/plugins/LilyCN").mkdir(parents=True)
    (g6 / "BepInEx/plugins/LilyCN/LilyCN.dll").write_bytes(b"MZ manual copy")
    pre6 = tree(g6)
    rc, out = env.run("install", "--target", str(g6))
    rc2, out2 = env.run("uninstall", "--target", str(g6))
    record("T34", "a manually copied LilyCN folder is neither overwritten nor deleted",
           rc == 1 and rc2 == 1 and tree(g6) == pre6, out + " | " + out2)

    # Game running
    g7 = env.game("running")
    exe = g7 / APPNAME / "Contents/MacOS/lily's world XD"
    dummy = subprocess.Popen(["/bin/bash", "-c", f'exec -a "{exe}" /bin/sleep 30'])
    time.sleep(0.5)
    try:
        rc, out = env.run("install", "--target", str(g7))
    finally:
        dummy.kill()
    record("T35", "install refuses while the game is running", rc == 1 and "正在运行" in out, out)

    if a.snapshots:
        # Drive the real window through its pages on two fresh clones and render each page.
        shots = Path(a.snapshots)
        shutil.rmtree(shots, ignore_errors=True)
        ok_game = env.game("ui")
        bad_game = env.game("ui-mismatch", mutate=corrupt)
        e = dict(os.environ, LILYCN_INSTALLER_TEST="1", LILYCN_TEST_LOGDIR=str(env.logs))
        p = subprocess.run([str(env.bin), "--snapshot", str(shots), "--target", str(ok_game), "--target", str(bad_game),
                            "--steam-root", str(env.steam), "--support", str(env.support)], env=e,
                           capture_output=True, text=True, timeout=600)
        names = sorted(x.name for x in shots.glob("*.png"))
        record("T37", "UI pages render: detect, confirm, done, status, uninstall confirm, removed, mismatch, not found",
               p.returncode == 0 and len(names) == 8 and not (ok_game / ".lilycn-install-record.json").exists(),
               p.stdout + p.stderr + str(names))

    real_after = {"tree": tree(REAL), "sig": subprocess.run(["codesign", "--verify", "--deep", "--strict", str(REAL / APPNAME)]).returncode}
    record("T36", "the real Steam install was not modified by the test run", real_before == real_after)

    passed = sum(r["ok"] for r in results)
    print(f"\n{passed}/{len(results)} passed")
    Path(a.json).write_text(json.dumps({"passed": passed, "total": len(results), "results": results,
                                        "manifest": {"patchVersion": m["patchVersion"], "payload": m["payload"]}},
                                       ensure_ascii=False, indent=2))
    shutil.rmtree(a.work, ignore_errors=True)
    return 0 if passed == len(results) else 1


if __name__ == "__main__":
    sys.exit(main())
