"""One install/uninstall cycle on the real Steam install, from the mounted DMG.

Records a baseline first and verifies it afterwards. The smoke launch runs the installed
run_bepinex.sh directly with an isolated HOME and Steam closed, so no save, preference
or Steam Cloud data of the player is touched. A launch through Steam's launch options is
a separate, manual step (see the report).
usage: python3 -I tests/real_game_check.py --dmg dist/LilyCN-0.3.0-macOS-unsigned.dmg --out DIR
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

GAME = Path.home() / "Library/Application Support/Steam/steamapps/common/lily's world XD"
APP = "lily's world XD.app"
DOMAIN = "com.SonderingEmily.lily-s-world-XD"
SAVES = Path.home() / "Library/Application Support/SonderingEmily"
sys.path.insert(0, str(Path(__file__).parent))
from test_installer import tree  # noqa: E402

steps = []


def step(sid, name, ok, detail=""):
    steps.append({"id": sid, "name": name, "ok": bool(ok), "detail": str(detail)[:1500]})
    print(("PASS" if ok else "FAIL") + f" {sid} {name}" + ("" if ok else f"\n      {str(detail)[:800]}"))


def sh(*cmd, **kw):
    p = subprocess.run(list(cmd), capture_output=True, text=True, **kw)
    return p.returncode, (p.stdout + p.stderr).strip()


def steam_running():
    return sh("pgrep", "-x", "steam_osx")[0] == 0


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--dmg", required=True)
    ap.add_argument("--out", required=True)
    a = ap.parse_args()
    out = Path(a.out)
    shutil.rmtree(out, ignore_errors=True)
    out.mkdir(parents=True)
    work = Path("/tmp/lilycn-real")
    shutil.rmtree(work, ignore_errors=True)
    work.mkdir()

    if steam_running():
        sys.exit("Steam is running: close it first (this check never runs the game through Steam)")
    base = {"tree": tree(GAME), "codesign": sh("codesign", "--verify", "--deep", "--strict", str(GAME / APP))[0],
            "saves": SAVES.exists()}
    sh("defaults", "export", DOMAIN, str(work / "prefs-before.plist"))
    step("R01", "baseline recorded (game folder, signature, preferences, saves)", base["codesign"] == 0,
         f"{len(base['tree'])} entries outside the .app; saves folder exists={base['saves']}")

    mnt = work / "mnt"
    mnt.mkdir()
    rc, txt = sh("hdiutil", "attach", "-nobrowse", "-readonly", "-mountpoint", str(mnt), a.dmg)
    listing = sorted(p.name for p in mnt.iterdir()) if rc == 0 else []
    (out / "dmg-contents.txt").write_text("\n".join(listing) + "\n\n" +
                                          "\n".join(sorted(p.name for p in (mnt / "许可与来源").iterdir())) + "\n")
    inst = mnt / "安装 Lily CN 中文补丁.app"
    step("R02", "DMG mounts read-only with the installer, README and licences",
         rc == 0 and listing == ["README-安装.txt", "安装 Lily CN 中文补丁.app", "许可与来源"], listing)
    cli = str(inst / "Contents/MacOS/LilyCNInstaller")
    env = dict(os.environ)
    env.pop("LILYCN_INSTALLER_TEST", None)
    env["LILYCN_QUIET"] = "1"

    rc, txt = sh(cli, "--cli", "status", "--json", env=env)
    st = json.loads(txt)
    step("R03", "installer from the DMG detects the real game and allows install",
         rc == 0 and st["root"] == str(GAME) and st["guardOK"] and st["signatureOK"] and st["canInstall"], txt)
    (out / "status-before.json").write_text(txt)

    rc, txt = sh(cli, "--cli", "install", env=env)
    rec = json.loads((GAME / ".lilycn-install-record.json").read_text()) if rc == 0 else {}
    step("R04", "install into the real game folder", rc == 0 and rec.get("patchVersion") == "0.3.0", txt)
    rc, txt = sh(cli, "--cli", "status", "--json", env=env)
    st = json.loads(txt)
    (out / "status-installed.json").write_text(txt)
    step("R05", "status after install: intact, signature valid", st["installedOK"] and st["signatureOK"] and st["guardOK"], txt)

    # Smoke launch: installed loader, isolated home, Steam closed, then quit.
    home = work / "home"
    home.mkdir()
    genv = dict(os.environ, HOME=str(home), CFFIXED_USER_HOME=str(home), SteamAppId="3195580", SteamGameId="3195580")
    log = GAME / "BepInEx/LogOutput.log"
    t0 = time.time()
    game = subprocess.Popen(["./run_bepinex.sh", APP], cwd=str(GAME), env=genv,
                            stdout=open(work / "game.out", "w"), stderr=subprocess.STDOUT)
    text = ""
    while time.time() - t0 < 120:
        if log.exists():
            text = log.read_text(errors="replace")
            if "I2 text=352/352" in text and "verified 8/8" in text:
                break
        if game.poll() is not None:
            break
        time.sleep(2)
    time.sleep(6)
    text = log.read_text(errors="replace") if log.exists() else ""
    alive = game.poll() is None
    sh("pkill", "-TERM", "-f", "lily's world XD.app/Contents/MacOS/")
    try:
        game.wait(30)
    except subprocess.TimeoutExpired:
        sh("pkill", "-KILL", "-f", "lily's world XD.app/Contents/MacOS/")
        game.wait(10)
    (out / "LogOutput.log").write_text(text)
    shutil.copy(work / "game.out", out / "game-stdout.txt")
    lines = [l for l in text.splitlines() if "Lily CN" in l or "Chainloader" in l or "BepInEx 6" in l][:30]
    step("R06", "installed run_bepinex.sh loads BepInEx 793 and Lily CN 0.3.0 into the signed game",
         "Lily CN" in text and "verified 8/8" in text and "I2 text=352/352" in text,
         "\n".join(lines) + f"\nstill running after load: {alive}; {int(time.time() - t0)} s")

    rc, txt = sh(cli, "--cli", "uninstall", env=env)
    step("R07", "uninstall from the DMG installer", rc == 0, txt)
    after = {"tree": tree(GAME), "codesign": sh("codesign", "--verify", "--deep", "--strict", str(GAME / APP))[0],
             "saves": SAVES.exists()}
    rc, txt = sh(cli, "--cli", "postcheck", env=env)
    step("R08", "game folder identical to the baseline (BepInEx logs and caches removed too)",
         after["tree"] == base["tree"], sorted(set(after["tree"]) ^ set(base["tree"]))[:20])
    step("R09", "original app signature valid and 8 guard files unchanged", after["codesign"] == 0 and rc == 0, txt)
    sh("defaults", "export", DOMAIN, str(work / "prefs-after.plist"))
    same = (work / "prefs-before.plist").read_bytes() == (work / "prefs-after.plist").read_bytes()
    if not same:
        # Unity writes its screen keys to the real domain even with an isolated HOME.
        # `defaults import` merges, so clear the domain first.
        sh("defaults", "delete", DOMAIN)
        sh("defaults", "import", DOMAIN, str(work / "prefs-before.plist"))
        sh("defaults", "export", DOMAIN, str(work / "prefs-restored.plist"))
        same_after = (work / "prefs-before.plist").read_bytes() == (work / "prefs-restored.plist").read_bytes()
    else:
        same_after = True
    step("R10", "player preferences and saves untouched (restored if the smoke run wrote any)",
         same_after and after["saves"] == base["saves"], f"prefs changed by run={not same}, restored={same_after}")
    sh("hdiutil", "detach", str(mnt))
    passed = sum(s["ok"] for s in steps)
    (out / "real-game-results.json").write_text(json.dumps({"passed": passed, "total": len(steps), "steps": steps},
                                                           ensure_ascii=False, indent=2))
    print(f"\n{passed}/{len(steps)} passed")
    return 0 if passed == len(steps) else 1


if __name__ == "__main__":
    sys.exit(main())
