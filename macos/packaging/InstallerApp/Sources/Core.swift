import AppKit
import CryptoKit
import Foundation

// Lily CN installer core: locate the Steam game, guard its version, install the
// verified BepInEx + Lily CN runtime next to the signed .app, uninstall or roll back
// only what this installer recorded. Shared by the window (UI.swift) and --cli.

struct InstallerError: LocalizedError {
    let message: String
    init(_ message: String) { self.message = message }
    var errorDescription: String? { message }
}

enum Const {
    static let appID = "3195580"
    static let buildID = "27263652"
    static let title = "lily's world XD"
    static let gameBundleID = "com.SonderingEmily.lily-s-world-XD"
    // Steam on macOS does not resolve "./run_bepinex.sh" against the game folder (spawn fails with
    // OS Error 260), so the launch option names the script by its full, quoted path.
    static func launchOption(_ root: URL) -> String { "\"\(root.path)/run_bepinex.sh\" %command%" }
    static let relativeLaunchOption = "./run_bepinex.sh %command%"
    static func isOurs(_ value: String?) -> Bool {
        guard let v = value else { return false }
        return v == relativeLaunchOption || (v.hasSuffix("/run_bepinex.sh\" %command%") && v.hasPrefix("\""))
    }
    static let record = ".lilycn-install-record.json"
    static let journal = ".lilycn-install-journal.json"
    static let pluginDir = "BepInEx/plugins/LilyCN"
    // Created by BepInEx or the game at run time. Removed on uninstall only when this
    // installer created the BepInEx folder itself.
    static let generated = ["BepInEx/LogOutput.log", "BepInEx/LogOutput.log.1", "BepInEx/config/BepInEx.cfg",
                            "BepInEx/cache"]
}

struct Manifest: Codable {
    struct Game: Codable { let appId: String; let buildid: String; let bundleId: String }
    let schema: Int
    let product: String
    let patchVersion: String
    let dataSchema: Int
    let game: Game
    let guardHashes: [String: String]
    let payload: String
    let dataFiles: [String: String]
    let executable: [String]
    let generatedAt: String
    let sourceInventory: String
}

struct Snapshot: Codable {
    var backupDir: String
    var existed: [String]          // files that existed before and were copied to backupDir
    var created: [String]          // files that did not exist before
    var createdDirs: [String]
    var previousRecord: Record?
}

final class Box<T: Codable>: Codable {
    let value: T
    init(_ value: T) { self.value = value }
    init(from decoder: Decoder) throws { value = try T(from: decoder) }
    func encode(to encoder: Encoder) throws { try value.encode(to: encoder) }
}

struct LaunchChange: Codable {
    var account: String
    var file: String
    var original: String?          // nil = the key did not exist
    var written: String
    var backup: String
}

struct Record: Codable {
    var schema = 1
    var product = "Lily CN"
    var patchVersion: String
    var installerVersion: String
    var installedAt: String
    var game: String
    var files: [String: String]                 // owned files and their installed SHA-256
    var createdDirs: [String]                   // created by the first install
    var bepinexCreated: Bool
    var preexisting: [String]                   // foreign files replaced at the first install
    var preexistingBackup: String?
    var lastSnapshot: Box<Snapshot>?            // state before the latest install (rollback)
    var launchOptions: [LaunchChange] = []
}

struct Journal: Codable {
    var startedAt: String
    var patchVersion: String
    var snapshot: Snapshot
}

struct Check {
    enum State { case ok, warn, fail, info }
    let state: State
    let label: String
    let detail: String
}

struct GameStatus {
    var root: URL?
    var app: URL?
    var checks: [Check] = []
    var guardOK = false
    var signatureOK = false
    var buildOK = false
    var running = false
    var record: Record?
    var journalPending = false
    var installedOK = false
    var foreignPatch = false
    var launchAccounts: [(account: String, value: String?)] = []
    var lastRunVerified = false
    var canInstall: Bool { root != nil && guardOK && signatureOK && !running && !journalPending && !foreignPatch }
}

enum Log {
    static var echo = false
    static let dir: URL = {
        if Engine.test, let d = ProcessInfo.processInfo.environment["LILYCN_TEST_LOGDIR"] { return URL(fileURLWithPath: d) }
        return FileManager.default.homeDirectoryForCurrentUser.appendingPathComponent("Library/Logs/LilyCN")
    }()
    static let file = dir.appendingPathComponent("installer.log")
    static var sink: ((String) -> Void)?
    static func write(_ text: String) {
        let line = "[\(Engine.stamp(Date(), human: true))] \(text)\n"
        try? FileManager.default.createDirectory(at: dir, withIntermediateDirectories: true)
        if let h = try? FileHandle(forWritingTo: file) {
            h.seekToEndOfFile(); h.write(Data(line.utf8)); try? h.close()
        } else {
            try? Data(line.utf8).write(to: file)
        }
        if echo { FileHandle.standardError.write(Data(line.utf8)) }
        sink?(text)
    }
}

enum Engine {
    static let fm = FileManager.default
    static let installerVersion = Bundle.main.object(forInfoDictionaryKey: "CFBundleShortVersionString") as? String ?? "dev"
    static var resources: URL = Bundle.main.resourceURL ?? URL(fileURLWithPath: ".")
    static var payloadDir: URL {
        if test, let custom = ProcessInfo.processInfo.environment["LILYCN_TEST_PAYLOAD"] {
            return URL(fileURLWithPath: custom)
        }
        return resources.appendingPathComponent("payload")
    }
    static var steamRoot = fm.homeDirectoryForCurrentUser.appendingPathComponent("Library/Application Support/Steam")
    static var support = fm.homeDirectoryForCurrentUser.appendingPathComponent("Library/Application Support/LilyCN/Installer")
    static let test = ProcessInfo.processInfo.environment["LILYCN_INSTALLER_TEST"] == "1"
    static var allowMismatchForTest = false
    static var ignoreRunningForTest = false

    // MARK: helpers
    static func stamp(_ d: Date, human: Bool = false) -> String {
        let f = DateFormatter()
        f.locale = Locale(identifier: "en_US_POSIX")
        f.dateFormat = human ? "yyyy-MM-dd HH:mm:ss" : "yyyyMMdd-HHmmss"
        return f.string(from: d)
    }
    static func sha(_ file: URL) throws -> String {
        let h = try FileHandle(forReadingFrom: file)
        defer { try? h.close() }
        var hash = SHA256()
        while let data = try h.read(upToCount: 1 << 20), !data.isEmpty { hash.update(data: data) }
        return hash.finalize().map { String(format: "%02x", $0) }.joined()
    }
    static func run(_ tool: String, _ args: [String]) -> (Int32, String) {
        let p = Process()
        p.executableURL = URL(fileURLWithPath: tool)
        p.arguments = args
        let pipe = Pipe()
        p.standardOutput = pipe
        p.standardError = pipe
        do { try p.run() } catch { return (-1, "\(error)") }
        let data = pipe.fileHandleForReading.readDataToEndOfFile()
        p.waitUntilExit()
        return (p.terminationStatus, String(decoding: data, as: UTF8.self))
    }
    static func isFile(_ u: URL) -> Bool {
        var d: ObjCBool = false
        return fm.fileExists(atPath: u.path, isDirectory: &d) && !d.boolValue
    }
    static func isDir(_ u: URL) -> Bool {
        var d: ObjCBool = false
        return fm.fileExists(atPath: u.path, isDirectory: &d) && d.boolValue
    }
    static func exists(_ u: URL) -> Bool {
        (try? u.checkResourceIsReachable()) == true || (try? fm.attributesOfItem(atPath: u.path)) != nil
    }
    static func json<T: Encodable>(_ v: T) throws -> Data {
        let e = JSONEncoder()
        e.outputFormatting = [.prettyPrinted, .sortedKeys, .withoutEscapingSlashes]
        return try e.encode(v)
    }
    static func safeRel(_ rel: String) -> Bool {
        !rel.isEmpty && !rel.hasPrefix("/") && !rel.split(separator: "/").contains("..") &&
            !rel.hasPrefix(Const.title + ".app") && !rel.hasPrefix(Const.title + "_Data")
    }

    // MARK: manifest
    static func manifest() throws -> Manifest {
        let url = payloadDir.appendingPathComponent("manifest.json")
        guard let data = try? Data(contentsOf: url),
              let m = try? JSONDecoder().decode(Manifest.self, from: data) else {
            throw InstallerError("安装器内的补丁文件缺失或损坏，请重新下载 DMG。")
        }
        guard m.game.appId == Const.appID, m.guardHashes.count == 8,
              (try? sha(payloadDir.appendingPathComponent("Runtime.zip"))) == m.payload,
              m.dataFiles.keys.allSatisfy(safeRel) else {
            throw InstallerError("安装器内的补丁文件校验失败，请重新下载 DMG。")
        }
        return m
    }

    // MARK: locating the game
    static func gameApp(_ root: URL) -> URL { root.appendingPathComponent(Const.title + ".app") }
    static func normalize(_ picked: URL) -> URL {
        let u = picked.standardizedFileURL.resolvingSymlinksInPath()
        return u.pathExtension.lowercased() == "app" ? u.deletingLastPathComponent() : u
    }
    static func libraries() -> [URL] {
        var libs = [steamRoot]
        let index = steamRoot.appendingPathComponent("steamapps/libraryfolders.vdf")
        if let text = try? String(contentsOf: index, encoding: .utf8), let tree = try? VDF.parse(text) {
            for (_, lib) in tree.children(of: ["libraryfolders"]) {
                if let path = lib.value(of: ["path"]), path.hasPrefix("/") {
                    let u = URL(fileURLWithPath: path)
                    if !libs.contains(u) { libs.append(u) }
                }
            }
        }
        return libs
    }
    static func candidates() -> [URL] {
        var out = [URL]()
        if let saved = UserDefaults.standard.string(forKey: "gameRoot"), !test {
            out.append(URL(fileURLWithPath: saved))
        }
        for lib in libraries() {
            let apps = lib.appendingPathComponent("steamapps")
            var dir = Const.title
            if let text = try? String(contentsOf: apps.appendingPathComponent("appmanifest_\(Const.appID).acf"), encoding: .utf8),
               let tree = try? VDF.parse(text), let d = tree.value(of: ["AppState", "installdir"]),
               !d.isEmpty, !d.contains("/") { dir = d }
            let root = apps.appendingPathComponent("common").appendingPathComponent(dir)
            if !out.contains(root) { out.append(root) }
        }
        return out.filter { isValidRoot($0) }
    }
    static func isValidRoot(_ root: URL) -> Bool {
        let app = gameApp(root)
        return Bundle(url: app)?.bundleIdentifier == Const.gameBundleID &&
            fm.isExecutableFile(atPath: app.appendingPathComponent("Contents/MacOS/" + Const.title).path)
    }
    static func validate(_ root: URL) throws {
        guard isDir(root) else { throw InstallerError("找不到所选文件夹。") }
        let app = gameApp(root)
        guard isDir(app) else {
            throw InstallerError("所选文件夹里没有 lily's world XD.app。请选择 Steam 的游戏文件夹或其中的 .app。")
        }
        guard Bundle(url: app)?.bundleIdentifier == Const.gameBundleID else {
            throw InstallerError("所选 .app 不是 Steam 版 lily's world XD。")
        }
        guard fm.isExecutableFile(atPath: app.appendingPathComponent("Contents/MacOS/" + Const.title).path) else {
            throw InstallerError("游戏程序缺失。请在 Steam 中验证游戏文件完整性。")
        }
    }
    static func buildID(for root: URL) -> String? {
        let apps = root.deletingLastPathComponent().deletingLastPathComponent()
        guard let text = try? String(contentsOf: apps.appendingPathComponent("appmanifest_\(Const.appID).acf"), encoding: .utf8),
              let tree = try? VDF.parse(text) else { return nil }
        return tree.value(of: ["AppState", "buildid"])
    }
    static func gameRunning() -> Bool {
        if ignoreRunningForTest { return false }
        if !NSRunningApplication.runningApplications(withBundleIdentifier: Const.gameBundleID).isEmpty { return true }
        return run("/usr/bin/pgrep", ["-f", "lily's world XD.app/Contents/MacOS/"]).0 == 0
    }
    static func steamRunning() -> Bool {
        if test, ProcessInfo.processInfo.environment["LILYCN_TEST_STEAM_RUNNING"] == "1" { return true }
        if test, ProcessInfo.processInfo.environment["LILYCN_TEST_STEAM_RUNNING"] == "0" { return false }
        if !NSRunningApplication.runningApplications(withBundleIdentifier: "com.valvesoftware.steam").isEmpty { return true }
        return run("/usr/bin/pgrep", ["-x", "steam_osx"]).0 == 0
    }
    static func signature(_ app: URL) -> (Bool, String) {
        let r = run("/usr/bin/codesign", ["--verify", "--deep", "--strict", app.path])
        return (r.0 == 0, r.1.trimmingCharacters(in: .whitespacesAndNewlines))
    }
    static func guardCheck(_ root: URL, _ m: Manifest) -> [String] {
        let data = gameApp(root).appendingPathComponent("Contents/Resources/Data")
        var bad = [String]()
        for (rel, want) in m.guardHashes.sorted(by: { $0.key < $1.key }) {
            if (try? sha(data.appendingPathComponent(rel))) != want { bad.append(rel) }
        }
        return bad
    }
    static func readRecord(_ root: URL) -> Record? {
        guard let data = try? Data(contentsOf: root.appendingPathComponent(Const.record)) else { return nil }
        return try? JSONDecoder().decode(Record.self, from: data)
    }

    // MARK: status
    static func status(_ root: URL?) -> GameStatus {
        var s = GameStatus()
        let m = try? manifest()
        if m == nil { s.checks.append(Check(state: .fail, label: "安装器", detail: "补丁文件缺失或损坏")) }
        guard let root = root else {
            s.checks.append(Check(state: .fail, label: "游戏位置", detail: "未找到 Steam 版 lily's world XD，请点“选择游戏…”"))
            return s
        }
        do { try validate(root) } catch {
            s.checks.append(Check(state: .fail, label: "游戏位置", detail: error.localizedDescription))
            return s
        }
        s.root = root
        s.app = gameApp(root)
        s.checks.append(Check(state: .ok, label: "游戏位置", detail: root.path))
        if let b = buildID(for: root) {
            s.buildOK = b == Const.buildID
            s.checks.append(Check(state: s.buildOK ? .ok : .warn, label: "Steam 版本",
                                  detail: s.buildOK ? "Build \(b)" : "Build \(b)（补丁适配 \(Const.buildID)）"))
        } else {
            s.checks.append(Check(state: .info, label: "Steam 版本", detail: "未找到 appmanifest，按文件校验判断"))
        }
        if let m = m {
            let bad = guardCheck(root, m)
            s.guardOK = bad.isEmpty || (allowMismatchForTest && test)
            s.checks.append(Check(state: bad.isEmpty ? .ok : .fail, label: "游戏文件",
                                  detail: bad.isEmpty ? "8/8 个关键文件与 Build \(Const.buildID) 一致"
                                      : "\(bad.count) 个文件不符（\(bad.joined(separator: ", "))）。游戏版本不匹配，请等待补丁适配。"))
        }
        let sig = signature(s.app!)
        s.signatureOK = sig.0
        s.checks.append(Check(state: sig.0 ? .ok : .fail, label: "应用签名",
                              detail: sig.0 ? "原版签名完好（codesign --verify --deep --strict）"
                                  : "签名校验失败。请在 Steam 中验证游戏文件完整性。"))
        s.running = gameRunning()
        if s.running { s.checks.append(Check(state: .fail, label: "游戏进程", detail: "游戏正在运行，请先退出游戏")) }
        s.journalPending = isFile(root.appendingPathComponent(Const.journal))
        if s.journalPending {
            s.checks.append(Check(state: .fail, label: "上次操作", detail: "上次安装未完成，请点“恢复”回到安装前状态"))
        }
        s.record = readRecord(root)
        if let r = s.record {
            var broken = [String]()
            for (rel, want) in r.files where (try? sha(root.appendingPathComponent(rel))) != want { broken.append(rel) }
            s.installedOK = broken.isEmpty
            let same = m.map { $0.patchVersion == r.patchVersion } ?? false
            s.checks.append(Check(state: broken.isEmpty ? (same ? .ok : .warn) : .fail, label: "已安装",
                                  detail: "Lily CN \(r.patchVersion)，\(r.files.count) 个文件" +
                                      (broken.isEmpty ? "，校验通过" : "，\(broken.count) 个文件缺失或被改动，可重新安装修复") +
                                      (same || !broken.isEmpty ? "" : "，可更新到 \(m?.patchVersion ?? "")")))
        } else if isDir(root.appendingPathComponent(Const.pluginDir)) {
            s.foreignPatch = true
            s.checks.append(Check(state: .fail, label: "已安装",
                                  detail: "发现不是本安装器写入的 Lily CN 文件夹（BepInEx/plugins/LilyCN）。为避免误删，请先手动移走它。"))
        } else {
            let other = isDir(root.appendingPathComponent("BepInEx"))
            s.checks.append(Check(state: .info, label: "已安装",
                                  detail: other ? "未安装 Lily CN（已有其他 BepInEx 文件，安装时会保留）" : "未安装"))
        }
        let logFile = root.appendingPathComponent("BepInEx/LogOutput.log")
        if s.record != nil, let text = try? String(contentsOf: logFile, encoding: .utf8) {
            s.lastRunVerified = text.contains("verified 8/8") && text.contains("Lily CN")
            if s.lastRunVerified {
                s.checks.append(Check(state: .ok, label: "加载记录", detail: "最近一次从 Steam 启动时，汉化已加载"))
            }
        }
        s.launchAccounts = LaunchOptions.read()
        if s.launchAccounts.isEmpty {
            s.checks.append(Check(state: .info, label: "启动选项", detail: "未找到 Steam 用户配置"))
        } else {
            let want = Const.launchOption(root)
            for a in s.launchAccounts {
                let detail: String
                let state: Check.State
                if a.value == want {
                    (state, detail) = (.ok, "已设置")
                } else if a.value == Const.relativeLaunchOption {
                    (state, detail) = (.warn, "当前为 \(Const.relativeLaunchOption)，Mac 版 Steam 找不到这个相对路径，需要改成带完整路径的启动选项")
                } else if let v = a.value, !v.isEmpty {
                    (state, detail) = (.warn, "当前为“\(v)”，需要改成下方带完整路径的启动选项")
                } else {
                    (state, detail) = (.warn, "未设置")
                }
                s.checks.append(Check(state: state, label: "启动选项", detail: "Steam 账户 \(a.account)：" + detail))
            }
        }
        return s
    }

    // MARK: install
    static func ensureInstallable(_ root: URL, _ m: Manifest) throws {
        try validate(root)
        if gameRunning() { throw InstallerError("游戏正在运行，请先退出游戏再安装。") }
        if isFile(root.appendingPathComponent(Const.journal)) {
            throw InstallerError("上次安装未完成，请先恢复到安装前状态。")
        }
        let bad = guardCheck(root, m)
        if !bad.isEmpty && !(allowMismatchForTest && test) {
            throw InstallerError("游戏版本不匹配（\(bad.joined(separator: ", "))），请等待补丁适配。未做任何改动。")
        }
        if !signature(gameApp(root)).0 {
            throw InstallerError("游戏签名校验失败，请先在 Steam 中验证游戏文件完整性。未做任何改动。")
        }
        if readRecord(root) == nil && isDir(root.appendingPathComponent(Const.pluginDir)) {
            throw InstallerError("发现不是本安装器写入的 BepInEx/plugins/LilyCN，未做改动。请先手动移走它。")
        }
    }

    @discardableResult
    static func install(_ root: URL, dryRun: Bool = false) throws -> String {
        let m = try manifest()
        try ensureInstallable(root, m)
        let old = readRecord(root)
        // Already installed and intact: nothing to do.
        if let r = old, r.patchVersion == m.patchVersion, r.files == m.dataFiles,
           r.files.allSatisfy({ (try? sha(root.appendingPathComponent($0.key))) == $0.value }) {
            Log.write("install: \(m.patchVersion) already installed and verified at \(root.path)")
            return "Lily CN \(m.patchVersion) 已安装，文件校验通过，无需改动。"
        }
        let rels = m.dataFiles.keys.sorted()
        var existed = [String](), created = [String](), dirs = [String]()
        for rel in rels {
            if exists(root.appendingPathComponent(rel)) { existed.append(rel) } else { created.append(rel) }
            var parent = (rel as NSString).deletingLastPathComponent
            while !parent.isEmpty {
                if !exists(root.appendingPathComponent(parent)) && !dirs.contains(parent) { dirs.append(parent) }
                parent = (parent as NSString).deletingLastPathComponent
            }
        }
        dirs.sort { $0.count < $1.count }
        if dryRun {
            return "将写入 \(rels.count) 个文件（新建 \(created.count)，替换 \(existed.count)），新建 \(dirs.count) 个文件夹：\n" +
                rels.map { "  " + $0 + (existed.contains($0) ? "（替换，先备份）" : "") }.joined(separator: "\n")
        }
        Log.write("install: \(m.patchVersion) -> \(root.path) (\(rels.count) files, replace \(existed.count))")
        let backup = support.appendingPathComponent("backups/\(stamp(Date()))-\(UUID().uuidString.prefix(6))")
        let staging = root.appendingPathComponent(".lilycn-staging-\(UUID().uuidString)")
        try fm.createDirectory(at: staging, withIntermediateDirectories: false)
        defer { try? fm.removeItem(at: staging) }
        let unzip = run("/usr/bin/ditto", ["-x", "-k", payloadDir.appendingPathComponent("Runtime.zip").path, staging.path])
        guard unzip.0 == 0 else { throw InstallerError("无法解压补丁文件：\(unzip.1)") }
        for rel in rels where (try? sha(staging.appendingPathComponent(rel))) != m.dataFiles[rel] {
            throw InstallerError("补丁文件 \(rel) 校验失败，未做改动。")
        }
        for rel in existed {
            let dst = backup.appendingPathComponent("files/" + rel)
            try fm.createDirectory(at: dst.deletingLastPathComponent(), withIntermediateDirectories: true)
            try fm.copyItem(at: root.appendingPathComponent(rel), to: dst)
        }
        let snap = Snapshot(backupDir: backup.path, existed: existed, created: created, createdDirs: dirs,
                            previousRecord: old)
        let journal = Journal(startedAt: stamp(Date(), human: true), patchVersion: m.patchVersion, snapshot: snap)
        try json(journal).write(to: root.appendingPathComponent(Const.journal), options: .atomic)
        let failAfter = test ? Int(ProcessInfo.processInfo.environment["LILYCN_TEST_FAIL_AFTER"] ?? "") : nil
        let crashAfter = test ? Int(ProcessInfo.processInfo.environment["LILYCN_TEST_CRASH_AFTER"] ?? "") : nil
        do {
            for d in dirs { try fm.createDirectory(at: root.appendingPathComponent(d), withIntermediateDirectories: true) }
            for (i, rel) in rels.enumerated() {
                if let n = failAfter, i == n { throw InstallerError("测试：模拟第 \(n + 1) 个文件写入失败") }
                if let n = crashAfter, i == n { Log.write("test: simulated crash"); exit(9) }
                let dst = root.appendingPathComponent(rel)
                if exists(dst) { try fm.removeItem(at: dst) }
                try fm.moveItem(at: staging.appendingPathComponent(rel), to: dst)
                let mode = m.executable.contains(rel) ? 0o755 : 0o644
                try fm.setAttributes([.posixPermissions: mode], ofItemAtPath: dst.path)
            }
            for rel in rels where (try? sha(root.appendingPathComponent(rel))) != m.dataFiles[rel] {
                throw InstallerError("写入后校验失败：\(rel)")
            }
            let first = old == nil
            let rec = Record(patchVersion: m.patchVersion, installerVersion: installerVersion,
                             installedAt: stamp(Date(), human: true), game: root.path, files: m.dataFiles,
                             createdDirs: first ? dirs : (old!.createdDirs + dirs),
                             bepinexCreated: first ? dirs.contains("BepInEx") : old!.bepinexCreated,
                             preexisting: first ? existed : old!.preexisting + existed.filter { old!.files[$0] == nil },
                             preexistingBackup: first ? (existed.isEmpty ? nil : backup.path) : old!.preexistingBackup,
                             lastSnapshot: Box(snap), launchOptions: old?.launchOptions ?? [])
            if !first, existed.contains(where: { old!.files[$0] == nil }) {
                // Foreign files replaced by an upgrade live in this snapshot's backup.
                Log.write("install: upgrade replaced foreign files, kept in \(backup.path)")
            }
            try json(rec).write(to: root.appendingPathComponent(Const.record), options: .atomic)
            try fm.removeItem(at: root.appendingPathComponent(Const.journal))
        } catch {
            Log.write("install failed: \(error.localizedDescription); restoring")
            try? recover(root)
            throw InstallerError("安装失败，已恢复到安装前状态。原因：\(error.localizedDescription)")
        }
        Log.write("install: done \(m.patchVersion), backup \(existed.isEmpty ? "none" : backup.path)")
        if !test { UserDefaults.standard.set(root.path, forKey: "gameRoot") }
        return "已安装 Lily CN \(m.patchVersion)：\(rels.count) 个文件" + (existed.isEmpty ? "。" : "，原有 \(existed.count) 个文件已备份到 \(backup.path)。")
    }

    // Undo an interrupted install from its journal.
    static func recover(_ root: URL) throws {
        for name in (try? fm.contentsOfDirectory(atPath: root.path)) ?? [] where name.hasPrefix(".lilycn-staging-") {
            try? fm.removeItem(at: root.appendingPathComponent(name))
        }
        let url = root.appendingPathComponent(Const.journal)
        guard let data = try? Data(contentsOf: url), let j = try? JSONDecoder().decode(Journal.self, from: data) else {
            return
        }
        try restore(root, j.snapshot)
        try? fm.removeItem(at: url)
        Log.write("recover: restored state before \(j.patchVersion) (\(j.startedAt))")
    }

    static func restore(_ root: URL, _ s: Snapshot) throws {
        for rel in s.created where safeRel(rel) {
            let u = root.appendingPathComponent(rel)
            if exists(u) { try fm.removeItem(at: u) }
        }
        for rel in s.existed where safeRel(rel) {
            let src = URL(fileURLWithPath: s.backupDir).appendingPathComponent("files/" + rel)
            let dst = root.appendingPathComponent(rel)
            guard isFile(src) else { throw InstallerError("备份文件缺失：\(src.path)") }
            if exists(dst) { try fm.removeItem(at: dst) }
            try fm.createDirectory(at: dst.deletingLastPathComponent(), withIntermediateDirectories: true)
            try fm.copyItem(at: src, to: dst)
        }
        removeEmpty(root, s.createdDirs)
    }

    static func removeEmpty(_ root: URL, _ dirs: [String]) {
        for d in dirs.sorted(by: { $0.count > $1.count }) where safeRel(d) {
            let u = root.appendingPathComponent(d)
            let left = ((try? fm.contentsOfDirectory(atPath: u.path)) ?? ["?"]).filter { $0 != ".DS_Store" }
            if left.isEmpty { try? fm.removeItem(at: u) }
        }
    }

    // MARK: uninstall / rollback
    static func uninstall(_ root: URL, dryRun: Bool = false) throws -> String {
        try validate(root)
        if gameRunning() { throw InstallerError("游戏正在运行，请先退出游戏再卸载。") }
        try recover(root)
        guard let r = readRecord(root) else {
            if isDir(root.appendingPathComponent(Const.pluginDir)) {
                throw InstallerError("这些 Lily CN 文件不是本安装器写入的，未做改动。")
            }
            return "未安装 Lily CN，无需卸载。"
        }
        let owned = r.files.keys.sorted().filter(safeRel)
        let gen = r.bepinexCreated ? Const.generated.filter { exists(root.appendingPathComponent($0)) } : []
        if dryRun {
            return "将删除 \(owned.count) 个补丁文件" + (gen.isEmpty ? "" : "和 \(gen.count) 项运行时生成的 BepInEx 文件") +
                (r.preexisting.isEmpty ? "" : "，恢复安装前的 \(r.preexisting.count) 个文件") + "。"
        }
        Log.write("uninstall: \(r.patchVersion) from \(root.path)")
        let keep = support.appendingPathComponent("uninstalled/\(stamp(Date()))-\(UUID().uuidString.prefix(6))")
        for rel in owned {
            let u = root.appendingPathComponent(rel)
            guard exists(u) else { continue }
            if (try? sha(u)) != r.files[rel] {
                // Changed after install: keep a copy instead of silently deleting it.
                let dst = keep.appendingPathComponent(rel)
                try fm.createDirectory(at: dst.deletingLastPathComponent(), withIntermediateDirectories: true)
                try fm.copyItem(at: u, to: dst)
                Log.write("uninstall: \(rel) was modified, copy kept in \(keep.path)")
            }
            try fm.removeItem(at: u)
        }
        for g in gen { try? fm.removeItem(at: root.appendingPathComponent(g)) }
        if let b = r.preexistingBackup {
            for rel in r.preexisting where safeRel(rel) {
                let src = URL(fileURLWithPath: b).appendingPathComponent("files/" + rel)
                let dst = root.appendingPathComponent(rel)
                if isFile(src) && !exists(dst) {
                    try fm.createDirectory(at: dst.deletingLastPathComponent(), withIntermediateDirectories: true)
                    try fm.copyItem(at: src, to: dst)
                }
            }
        }
        var extra = ["BepInEx/config", "BepInEx/patchers", "BepInEx/plugins", "BepInEx/core"]
        if !r.bepinexCreated { extra = [] }
        removeEmpty(root, r.createdDirs + extra + (r.bepinexCreated ? ["BepInEx"] : []))
        var note = ""
        if !r.launchOptions.isEmpty {
            do { note = try LaunchOptions.restore(r.launchOptions) } catch { note = error.localizedDescription }
        }
        try fm.removeItem(at: root.appendingPathComponent(Const.record))
        Log.write("uninstall: done")
        return "已卸载 Lily CN \(r.patchVersion)，删除 \(owned.count) 个文件。" + (note.isEmpty ? "" : "\n" + note)
    }

    static func rollback(_ root: URL) throws -> String {
        try validate(root)
        if gameRunning() { throw InstallerError("游戏正在运行，请先退出游戏。") }
        try recover(root)
        guard let r = readRecord(root), let snap = r.lastSnapshot?.value else {
            throw InstallerError("没有可回滚的安装记录。")
        }
        Log.write("rollback: \(r.patchVersion) -> \(snap.previousRecord?.patchVersion ?? "before install")")
        // Files the latest install added become "created"; anything older comes back from the backup.
        try restore(root, snap)
        if let prev = snap.previousRecord {
            try json(prev).write(to: root.appendingPathComponent(Const.record), options: .atomic)
            return "已回滚到 Lily CN \(prev.patchVersion)。"
        }
        if r.bepinexCreated { for g in Const.generated { try? fm.removeItem(at: root.appendingPathComponent(g)) } }
        removeEmpty(root, r.createdDirs + (r.bepinexCreated ? ["BepInEx/config", "BepInEx/patchers", "BepInEx/plugins", "BepInEx/core", "BepInEx"] : []))
        var note = ""
        if !r.launchOptions.isEmpty { note = (try? LaunchOptions.restore(r.launchOptions)) ?? "" }
        try fm.removeItem(at: root.appendingPathComponent(Const.record))
        return "已回滚到安装前状态。" + (note.isEmpty ? "" : "\n" + note)
    }

    // MARK: after-check used by tests and the status page
    static func postCheck(_ root: URL) -> (Bool, String) {
        guard let m = try? manifest() else { return (false, "manifest") }
        let bad = guardCheck(root, m)
        let sig = signature(gameApp(root))
        return (bad.isEmpty && sig.0, "guard \(8 - bad.count)/8, codesign \(sig.0 ? "valid" : "INVALID")")
    }
}
