import Foundation

// Same engine as the window, scriptable for tests:
//   "安装 Lily CN 中文补丁.app/Contents/MacOS/LilyCNInstaller" --cli status|install|uninstall|rollback|recover|
//       set-launch-options|clear-launch-options|verify-payload [--target DIR] [--steam-root DIR]
//       [--dry-run] [--json] [--replace-existing]
// Test-only (also need LILYCN_INSTALLER_TEST=1): --allow-hash-mismatch-for-test --ignore-running-for-test
//       --support DIR
enum CLI {
    static func usage() -> Int32 {
        print("usage: LilyCNInstaller --cli <status|install|uninstall|rollback|recover|set-launch-options|clear-launch-options|verify-payload> [--target DIR] [--steam-root DIR] [--dry-run] [--json] [--replace-existing]")
        return 2
    }

    static func main(_ argv: [String]) -> Int32 {
        Log.echo = ProcessInfo.processInfo.environment["LILYCN_QUIET"] != "1"
        guard let cmd = argv.first else { return usage() }
        var target: URL?
        var dry = false, asJSON = false, replace = false
        var i = 1
        while i < argv.count {
            let a = argv[i]
            func next() -> String? { i += 1; return i < argv.count ? argv[i] : nil }
            switch a {
            case "--target": if let v = next() { target = Engine.normalize(URL(fileURLWithPath: v)) } else { return usage() }
            case "--steam-root": if let v = next() { Engine.steamRoot = URL(fileURLWithPath: v) } else { return usage() }
            case "--support":
                guard Engine.test, let v = next() else { print("--support is test-only"); return 2 }
                Engine.support = URL(fileURLWithPath: v)
            case "--dry-run": dry = true
            case "--json": asJSON = true
            case "--replace-existing": replace = true
            case "--allow-hash-mismatch-for-test":
                guard Engine.test else { print("refused: test-only flag (needs LILYCN_INSTALLER_TEST=1)"); return 2 }
                Engine.allowMismatchForTest = true
            case "--ignore-running-for-test":
                guard Engine.test else { print("refused: test-only flag (needs LILYCN_INSTALLER_TEST=1)"); return 2 }
                Engine.ignoreRunningForTest = true
            default: print("unknown option \(a)"); return usage()
            }
            i += 1
        }
        if cmd == "verify-payload" {
            do {
                let m = try Engine.manifest()
                print("payload ok: Lily CN \(m.patchVersion), \(m.dataFiles.count) files, Runtime.zip \(m.payload)")
                return 0
            } catch { print("ERROR: \(error.localizedDescription)"); return 1 }
        }
        let root = target ?? Engine.candidates().first
        if cmd == "status" {
            let s = Engine.status(root)
            if asJSON {
                let obj: [String: Any] = [
                    "root": s.root?.path ?? NSNull(), "guardOK": s.guardOK, "signatureOK": s.signatureOK,
                    "buildOK": s.buildOK, "running": s.running, "journalPending": s.journalPending,
                    "installed": s.record?.patchVersion ?? NSNull(), "installedOK": s.installedOK,
                    "foreignPatch": s.foreignPatch, "canInstall": s.canInstall, "lastRunVerified": s.lastRunVerified,
                    "launchOptions": Dictionary(uniqueKeysWithValues: s.launchAccounts.map { ($0.account, $0.value ?? "") }),
                    "checks": s.checks.map { ["state": "\($0.state)", "label": $0.label, "detail": $0.detail] },
                ]
                let data = try! JSONSerialization.data(withJSONObject: obj, options: [.prettyPrinted, .sortedKeys])
                print(String(decoding: data, as: UTF8.self))
            } else {
                for c in s.checks { print("[\(c.state)] \(c.label): \(c.detail)") }
            }
            return s.root == nil ? 1 : 0
        }
        guard let r = root else { print("ERROR: 未找到游戏，请用 --target 指定"); return 1 }
        do {
            let out: String
            switch cmd {
            case "install": out = try Engine.install(r, dryRun: dry)
            case "uninstall": out = try Engine.uninstall(r, dryRun: dry)
            case "rollback": out = try Engine.rollback(r)
            case "recover": try Engine.recover(r); out = "recovered"
            case "set-launch-options": out = try Installer.setLaunch(r, replace: replace, dryRun: dry)
            case "clear-launch-options":
                guard var rec = Engine.readRecord(r), !rec.launchOptions.isEmpty else { out = "没有由安装器写入的启动选项。"; break }
                out = try LaunchOptions.restore(rec.launchOptions)
                rec.launchOptions = []
                try Engine.json(rec).write(to: r.appendingPathComponent(Const.record), options: .atomic)
            case "postcheck":
                let p = Engine.postCheck(r)
                print(p.1)
                return p.0 ? 0 : 1
            default: return usage()
            }
            print(out)
            return 0
        } catch {
            print("ERROR: \(error.localizedDescription)")
            return 1
        }
    }
}
