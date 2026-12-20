"""Steam launch-option test on the real install (needs the player's consent: the game uses Steam Cloud).

1. baseline with Steam closed   2. install from the DMG, write the launch option with the installer
3. start Steam, launch the game through Steam, confirm Lily CN loaded, quit game and Steam
4. uninstall (restores the launch option)   5. launch through Steam again: original game, no loader
Saves the game or Steam Cloud create are reported, never deleted. Preferences are restored.
usage: python3 -I tests/steam_launch_check.py --dmg ../dist/LilyCN-0.3.0-macOS-unsigned.dmg --out DIR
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

HOME = Path.home()
STEAM = HOME / "Library/Application Support/Steam"
GAME = STEAM / "steamapps/common/lily's world XD"
APP = "lily's world XD.app"
DOMAIN = "com.SonderingEmily.lily-s-world-XD"
SAVES = HOME / "Library/Application Support/SonderingEmily"
GAMEPROC = "lily's world XD.app/Contents/MacOS/"
sys.path.insert(0, str(Path(__file__).parent))
from test_installer import tree  # noqa: E402

steps = []
out = None


def step(sid, name, ok, detail=""):
    steps.append({"id": sid, "name": name, "ok": bool(ok), "detail": str(detail)[:2000]})
    print(("PASS" if ok else "FAIL") + f" {sid} {name}" + ("" if ok else f"\n      {str(detail)[:600]}"), flush=True)
    (out / "steam-launch-results.json").write_text(json.dumps({"steps": steps}, ensure_ascii=False, indent=2))


def sh(*cmd, **kw):
    p = subprocess.run(list(cmd), capture_output=True, text=True, **kw)
    return p.returncode, (p.stdout + p.stderr).strip()


def pids(pattern, exact=False):
    rc, txt = sh("pgrep", "-x" if exact else "-f", pattern)
    return [int(x) for x in txt.split()] if rc == 0 else []


def wait(cond, seconds, every=2):
    t0 = time.time()
    while time.time() - t0 < seconds:
        v = cond()
        if v:
            return v
        time.sleep(every)
    return None


def accounts():
    return sorted(p.name for p in (STEAM / "userdata").iterdir() if p.name.isdigit() and p.name != "0")


CLI = None
ENV = None


def launch_values():
    rc, txt = sh(CLI, "--cli", "status", "--json", env=ENV)
    return json.loads(txt)["launchOptions"] if rc == 0 else {"error": txt}

def vdf_quote(s):
    return s.replace("\\", "\\\\").replace('"', '\\"')


def swap_launch(accts, old, new):
    """Replace one exact LaunchOptions value in each account's localconfig.vdf (Steam must be closed)."""
    for x in accts:
        f = STEAM / "userdata" / x / "config/localconfig.vdf"
        text = f.read_text(errors="surrogateescape")
        a_ = '"LaunchOptions"\t\t"' + vdf_quote(old[x]) + '"'
        b_ = '"LaunchOptions"\t\t"' + vdf_quote(new) + '"'
        if text.count(a_) != 1:
            raise RuntimeError(f"expected one LaunchOptions line with {old[x]!r} for {x}")
        f.write_text(text.replace(a_, b_), errors="surrogateescape")


def cloud_files():
    out_ = {}
    for acct in accounts():
        f = STEAM / "userdata" / acct / "3195580/remotecache.vdf"
        if f.exists():
            out_[acct] = f.read_text(errors="replace")
    return out_


def saves_listing():
    if not SAVES.exists():
        return None
    return sorted(str(p.relative_to(SAVES)) + f" {p.stat().st_size}" for p in SAVES.rglob("*") if p.is_file())


def steam_log_tail(name, since_size):
    f = STEAM / "logs" / name
    if not f.exists():
        return ""
    data = f.read_bytes()[since_size:]
    return data.decode(errors="replace")


def log_sizes():
    d = STEAM / "logs"
    return {p.name: p.stat().st_size for p in d.glob("*.txt")} if d.exists() else {}


def start_steam():
    sh("open", "-g", "-a", "Steam")
    return wait(lambda: pids("steam_osx", exact=True), 90)


def quit_steam():
    if not pids("steam_osx", exact=True):
        return True
    sh("open", "-g", "steam://exit")
    if wait(lambda: not pids("steam_osx", exact=True), 60):
        return True
    for p in pids("steam_osx", exact=True):
        sh("kill", "-TERM", str(p))
    return bool(wait(lambda: not pids("steam_osx", exact=True), 60))


def run_through_steam(label, expect_loader):
    """Ask Steam to launch the game; return (pid, seconds, details)."""
    before = log_sizes()
    t0 = time.time()
    sh("open", "-g", f"steam://rungameid/3195580")

    def blocked():
        # Steam waits for a click when the account is playing on another device. Never answer it:
        # continuing would disconnect the player's other session.
        tail = steam_log_tail("console_log.txt", before.get("console_log.txt", 0))
        for line in tail.splitlines():
            if "waiting for user response to KickingOtherSession" in line:
                return line.strip()
        return None

    pid = wait(lambda: pids(GAMEPROC) or (blocked() and [-1]), 75)
    if not pid:
        sh("open", "-g", f"steam://rungameid/3195580")   # Steam may still have been signing in
        pid = wait(lambda: pids(GAMEPROC) or (blocked() and [-1]), 120)
    detail = {"started": bool(pid) and pid != [-1], "seconds_to_start": round(time.time() - t0)}
    if blocked():
        detail["blocked"] = "Steam account is in a game on another device: " + blocked()
    if not pid or pid == [-1]:
        return None, detail
    pid = pid[0]
    rc, env = sh("ps", "-Eww", "-o", "command=", "-p", str(pid))
    detail["doorstop_in_env"] = "DOORSTOP_ENABLED=1" in env and "libdoorstop.dylib" in env
    rc, ps = sh("ps", "-o", "pid=,ppid=,etime=,command=", "-p", str(pid))
    detail["process"] = ps[:300]
    log = GAME / "BepInEx/LogOutput.log"
    if expect_loader:
        wait(lambda: log.exists() and "I2 text=352/352" in log.read_text(errors="replace"), 120)
    time.sleep(20)   # let it settle on the start screen
    detail["alive_after_settle"] = bool(pids(GAMEPROC))
    steam_lines = []
    for name in ("console_log.txt", "console-macos.txt", "content_log.txt"):
        tail = steam_log_tail(name, before.get(name, 0))
        steam_lines += [l for l in tail.splitlines() if "3195580" in l or "run_bepinex" in l][:20]
    detail["steam_log"] = steam_lines[:30]
    (out / f"steam-log-{label}.txt").write_text("\n".join(steam_lines) + "\n")
    for p in pids(GAMEPROC):
        sh("kill", "-TERM", str(p))
    if not wait(lambda: not pids(GAMEPROC), 40):
        for p in pids(GAMEPROC):
            sh("kill", "-KILL", str(p))
    time.sleep(8)   # Steam notices the exit and syncs
    return pid, detail


def main():
    global out
    ap = argparse.ArgumentParser()
    ap.add_argument("--dmg", required=True)
    ap.add_argument("--out", required=True)
    ap.add_argument("--launch-option", help="experiment: replace the installer's value with this one for the Steam run")
    ap.add_argument("--skip-original", action="store_true", help="skip the unpatched launch after uninstall")
    a = ap.parse_args()
    out = Path(a.out)
    shutil.rmtree(out, ignore_errors=True)
    out.mkdir(parents=True)
    work = Path("/tmp/lilycn-steam")
    shutil.rmtree(work, ignore_errors=True)
    work.mkdir()

    if pids("steam_osx", exact=True) or pids(GAMEPROC):
        sys.exit("close Steam and the game first")
    global CLI, ENV
    mnt = work / "mnt"
    mnt.mkdir()
    sh("hdiutil", "attach", "-nobrowse", "-readonly", "-mountpoint", str(mnt), a.dmg)
    CLI = str(mnt / "安装 Lily CN 中文补丁.app/Contents/MacOS/LilyCNInstaller")
    ENV = {k: v for k, v in os.environ.items() if k != "LILYCN_INSTALLER_TEST"}
    ENV["LILYCN_QUIET"] = "1"
    cli, env = CLI, ENV
    accts = accounts()
    base = {"tree": tree(GAME), "sig": sh("codesign", "--verify", "--deep", "--strict", str(GAME / APP))[0],
            "saves": saves_listing(), "cloud": cloud_files(), "launch": launch_values()}
    sh("defaults", "export", DOMAIN, str(work / "prefs-before.plist"))
    for x in accts:
        shutil.copy(STEAM / "userdata" / x / "config/localconfig.vdf", work / f"localconfig-{x}-before.vdf")
    step("S01", "baseline with Steam closed", base["sig"] == 0,
         f"accounts={len(accts)} launch options={base['launch']} saves={base['saves']}")

    rc, txt = sh(cli, "--cli", "install", env=env)
    step("S02", "install from the DMG into the real game folder", rc == 0, txt)
    rc, txt = sh(cli, "--cli", "set-launch-options", env=env)
    vals = launch_values()
    written = dict(vals)
    step("S03", "installer writes the run_bepinex.sh launch option into Steam (Steam closed, backup kept)",
         rc == 0 and all("run_bepinex.sh" in v and "%command%" in v for v in vals.values()), f"{txt} | {vals}")
    if a.launch_option:
        swap_launch(accts, written, a.launch_option)
        step("S03b", "experiment: launch option replaced for this run", all(v == a.launch_option for v in launch_values().values()),
             str(launch_values()))

    blocked_msg = None
    try:
        ok = start_steam()
        step("S04", "Steam starts", bool(ok), f"steam_osx pids {ok}")
        time.sleep(25)
        pid, d = run_through_steam("patched", expect_loader=True)
        blocked_msg = d.get("blocked")
        log = GAME / "BepInEx/LogOutput.log"
        text = log.read_text(errors="replace") if log.exists() else ""
        (out / "LogOutput-steam.log").write_text(text)
        key = [l for l in text.splitlines() if any(s in l for s in ("Preloader] BepInEx", "Loading [Lily CN", "verified 8/8",
                                                                      "I2 text=", "language=", "missing="))]
        step("S05", "Steam launches the game through the launch option (doorstop in the game's environment)",
             bool(pid) and d.get("doorstop_in_env"), json.dumps(d, ensure_ascii=False))
        step("S06", "Lily CN 0.3.0 loads in the Steam-launched game and the start scene is Chinese",
             "Loading [Lily CN 0.3.0]" in text and "verified 8/8" in text and "I2 text=352/352" in text and
             "language=Chinese (Simplified)" in text and d.get("alive_after_settle"), "\n".join(key[:12]))
        step("S07", "Steam quits", quit_steam())
    except Exception as e:  # keep going to the uninstall so the machine is restored
        step("S0x", "unexpected error during the Steam run", False, repr(e))
        quit_steam()

    if a.launch_option:
        try:
            for x in accts:
                swap_launch([x], {x: a.launch_option}, written[x])   # give the installer back its own value to restore
            step("S07b", "experiment value swapped back before uninstall", True)
        except Exception as e:
            step("S07b", "experiment value swapped back before uninstall", False, repr(e))
    rc, txt = sh(cli, "--cli", "uninstall", env=env)
    vals = launch_values()
    step("S08", "uninstall removes the patch and restores the original launch option",
         rc == 0 and vals == base["launch"], f"{txt} | {vals}")
    after_tree = tree(GAME)
    rc2, txt2 = sh(cli, "--cli", "postcheck", env=env)
    step("S09", "game folder identical to the baseline; signature valid; 8 guard files unchanged",
         after_tree == base["tree"] and rc2 == 0, f"{sorted(set(after_tree) ^ set(base['tree']))[:20]} {txt2}")
    # English check: the original game through Steam, without the loader.
    try:
        if a.skip_original:
            step("S10", "original-game launch skipped on request", True, "--skip-original")
        elif blocked_msg:
            step("S10", "original-game launch skipped: Steam is waiting to disconnect another device's session", False,
                 blocked_msg)
        else:
            start_steam()
            time.sleep(25)
            pid, d = run_through_steam("original", expect_loader=False)
            step("S10", "after uninstall Steam starts the original game without the loader",
                 bool(pid) and not d.get("doorstop_in_env") and d.get("alive_after_settle") and
                 not (GAME / "BepInEx").exists() and tree(GAME) == base["tree"], json.dumps(d, ensure_ascii=False))
    finally:
        step("S11", "Steam quits again (back to the closed baseline)", quit_steam())
        sh("hdiutil", "detach", str(mnt))

    sh("defaults", "export", DOMAIN, str(work / "prefs-after.plist"))
    changed = (work / "prefs-before.plist").read_bytes() != (work / "prefs-after.plist").read_bytes()
    after_prefs = sh("defaults", "read", DOMAIN)[1]
    (out / "prefs-written-by-game.txt").write_text(after_prefs + "\n")
    if changed:
        sh("defaults", "delete", DOMAIN)
        sh("defaults", "import", DOMAIN, str(work / "prefs-before.plist"))
    sh("defaults", "export", DOMAIN, str(work / "prefs-final.plist"))
    step("S12", "game preferences restored to the baseline (Unity screen keys written by the runs)",
         (work / "prefs-before.plist").read_bytes() == (work / "prefs-final.plist").read_bytes(), f"changed by runs={changed}")

    saves = saves_listing()
    cloud = cloud_files()
    (out / "saves-after.txt").write_text(json.dumps(saves, ensure_ascii=False, indent=1) + "\n")
    for acct, text in cloud.items():
        (out / f"remotecache-after-{acct}.vdf").write_text(text)
        (out / f"remotecache-before-{acct}.vdf").write_text(base["cloud"].get(acct, ""))
    step("S13", "report: saves and Steam Cloud state after the runs (kept, not deleted)", True,
         f"saves before={base['saves']} after={saves}; remotecache changed={cloud != base['cloud']}")
    passed = sum(s["ok"] for s in steps)
    print(f"\n{passed}/{len(steps)} passed", flush=True)
    return 0 if passed == len(steps) else 1


if __name__ == "__main__":
    sys.exit(main())
