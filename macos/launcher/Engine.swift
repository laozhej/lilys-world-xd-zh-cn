import AppKit
import CryptoKit
import Foundation

struct LaunchFailure: LocalizedError {
    let text: String
    init(_ text: String) { self.text = text }
    var errorDescription: String? { text }
}

enum Engine {
    static let title = "lily's world XD"
    static let gameID = "com.SonderingEmily.lily-s-world-XD"
    static let version = Bundle.main.object(forInfoDictionaryKey: "CFBundleShortVersionString") as? String ?? "0.2.1"
    static let fm = FileManager.default
    static let support = fm.homeDirectoryForCurrentUser.appendingPathComponent("Library/Application Support")
    static let home = support.appendingPathComponent("LilyCN")
    static let log = home.appendingPathComponent("LilyCN.log")
    static let steam = support.appendingPathComponent("Steam")
    static let manifest = Bundle.main.bundleURL.appendingPathComponent("Contents/Resources/Target.json")
    static let payload = Bundle.main.bundleURL.appendingPathComponent("Contents/Resources/Runtime.zip")
    static let exe = "Contents/MacOS/" + title

    static func application(_ location: URL) -> URL {
        let item = location.standardizedFileURL.resolvingSymlinksInPath()
        if item.pathExtension.lowercased() == "app" { return item }
        return item.appendingPathComponent(title + ".app")
    }
    static func candidates() -> [URL] {
        var apps = [URL]()
        if let selected = UserDefaults.standard.string(forKey: "gameBundle") {
            apps.append(application(URL(fileURLWithPath: selected)))
        }
        var libraries = [steam]
        let index = steam.appendingPathComponent("steamapps/libraryfolders.vdf")
        if let raw = try? String(contentsOf: index, encoding: .utf8) {
            for line in raw.components(separatedBy: .newlines) {
                let cols = line.components(separatedBy: "\"")
                if cols.count >= 5 && cols[1] == "path" && cols[3].hasPrefix("/") {
                    libraries.append(URL(fileURLWithPath: cols[3]))
                }
            }
        }
        for base in libraries {
            let steamapps = base.appendingPathComponent("steamapps")
            var dir = title
            if let text = try? String(contentsOf: steamapps.appendingPathComponent("appmanifest_3195580.acf"), encoding: .utf8) {
                for line in text.components(separatedBy: .newlines) {
                    let parts = line.components(separatedBy: "\"")
                    if parts.count >= 5 && parts[1] == "installdir" && !parts[3].contains("/") && !parts[3].isEmpty {
                        dir = parts[3]
                    }
                }
            }
            let app = application(steamapps.appendingPathComponent("common").appendingPathComponent(dir))
            if !apps.contains(app) { apps.append(app) }
        }
        return apps.filter { fm.isExecutableFile(atPath: $0.appendingPathComponent(exe).path) }
    }
    static func sha(_ file: URL) throws -> String {
        let handle = try FileHandle(forReadingFrom: file)
        defer { try? handle.close() }
        var hash = SHA256()
        while let bytes = try handle.read(upToCount: 1024*1024), !bytes.isEmpty {
            hash.update(data: bytes)
        }
        return hash.finalize().map { String(format:"%02x",$0) }.joined()
    }
    struct Target: Decodable {
        let payload: String
        let files: [String:String]
    }
    static func verify(_ app: URL) throws {
        guard Bundle(url: app)?.bundleIdentifier == gameID,
              fm.isExecutableFile(atPath: app.appendingPathComponent(exe).path) else {
            throw LaunchFailure("请选择 Steam 里的 lily's world XD.app 或它所在的文件夹。")
        }
        guard let expected = try? JSONDecoder().decode(Target.self, from: Data(contentsOf: manifest)),
              expected.files.count == 8, (try? sha(payload)) == expected.payload else {
            throw LaunchFailure("启动器文件不完整，请重新解压原始安装包。")
        }
        let data = app.appendingPathComponent("Contents/Resources/Data")
        for (file, saved) in expected.files.sorted(by: { $0.key < $1.key }) {
            guard (try? sha(data.appendingPathComponent(file))) == saved else {
                throw LaunchFailure("游戏文件 \(file) 与 Steam 版本 27263652 不符。请检查所选目录和游戏版本。")
            }
        }
        let signature = Process()
        signature.executableURL = URL(fileURLWithPath: "/usr/bin/codesign")
        signature.arguments = ["--verify", "--deep", "--strict", app.path]
        try signature.run()
        signature.waitUntilExit()
        if signature.terminationStatus != 0 {
            throw LaunchFailure("游戏签名校验失败。请在 Steam 中验证游戏文件完整性。")
        }
    }
    static func prepareFolder() throws {
        try fm.createDirectory(at: home, withIntermediateDirectories: true, attributes: [.posixPermissions: 0o700])
    }
    static func backup() throws -> Bool {
        let saves = support.appendingPathComponent(gameID).appendingPathComponent("Saves")
        var isDir: ObjCBool = false
        if !fm.fileExists(atPath: saves.path, isDirectory: &isDir) { return false }
        guard isDir.boolValue && (try? saves.resourceValues(forKeys:[.isSymbolicLinkKey]).isSymbolicLink) == false else {
            throw LaunchFailure("存档目录是链接或路径无效，未开始备份。")
        }
        let fmt = DateFormatter()
        fmt.locale = Locale(identifier: "en_US_POSIX")
        fmt.dateFormat = "yyyyMMdd-HHmmss"
        let parent = home.appendingPathComponent("Backups")
        try fm.createDirectory(at: parent, withIntermediateDirectories:true)
        let name = fmt.string(from: Date()) + "-" + String(UUID().uuidString.prefix(6))
        let staging = parent.appendingPathComponent("." + name)
        let output = staging.appendingPathComponent("Saves")
        try fm.createDirectory(at: staging, withIntermediateDirectories:false)
        do {
            try fm.copyItem(at: saves, to: output)
            guard fm.contentsEqual(atPath: saves.path, andPath: output.path) else {
                throw LaunchFailure("备份与原存档不一致，请退出游戏后重试。")
            }
            try fm.moveItem(at: staging, to: parent.appendingPathComponent(name))
            return true
        } catch {
            try? fm.removeItem(at: staging)
            throw error
        }
    }
    static func ensureSteam() throws {
        if !NSRunningApplication.runningApplications(withBundleIdentifier: gameID).isEmpty {
            throw LaunchFailure("游戏已在运行。请先退出，再从这里启动。")
        }
        if NSRunningApplication.runningApplications(withBundleIdentifier: "com.valvesoftware.steam").isEmpty &&
           !NSWorkspace.shared.runningApplications.contains(where: { $0.executableURL?.lastPathComponent == "steam_osx" }) {
            throw LaunchFailure("请先打开 Steam，登录拥有游戏的账号，再点击启动。")
        }
    }
    static func stage(plain: Bool) throws -> URL {
        try prepareFolder()
        let run = home.appendingPathComponent("Run-" + UUID().uuidString, isDirectory:true)
        try fm.createDirectory(at: run, withIntermediateDirectories:false, attributes:[.posixPermissions:0o700])
        do {
            let unzip = Process()
            unzip.executableURL = URL(fileURLWithPath:"/usr/bin/ditto")
            unzip.arguments = ["-x","-k",payload.path,run.path]
            try unzip.run()
            unzip.waitUntilExit()
            let plugin = run.appendingPathComponent("BepInEx/plugins/LilyCN")
            guard unzip.terminationStatus == 0, fm.fileExists(atPath:plugin.appendingPathComponent("LilyCN.dll").path) else {
                throw LaunchFailure("无法解压汉化组件，请检查磁盘空间。")
            }
            if plain { try Data().write(to:plugin.appendingPathComponent("plain-fonts.txt")) }
            return run
        } catch {
            try? fm.removeItem(at:run)
            throw error
        }
    }
    // Called on a worker queue. Only our own fresh runtime directory is disposable.
    static func play(_ app: URL, plain: Bool, onStart: @escaping () -> Void) throws {
        let run = try stage(plain:plain)
        defer { try? fm.removeItem(at:run) }
        let game = Process()
        game.currentDirectoryURL = run
        game.executableURL = URL(fileURLWithPath:"/bin/bash")
        game.arguments = ["./run_bepinex.sh",app.appendingPathComponent(exe).path]
        var env = ProcessInfo.processInfo.environment
        env["SteamAppId"]="3195580"
        env["SteamGameId"]="3195580"
        game.environment = env
        let sessionLog = run.appendingPathComponent("session.log")
        try Data().write(to:sessionLog)
        let stream = try FileHandle(forWritingTo:sessionLog)
        defer { try? stream.close() }
        game.standardOutput = stream
        game.standardError = stream
        try game.run()
        DispatchQueue.main.async { onStart() }
        game.waitUntilExit()
        try stream.synchronize()
        let bep = run.appendingPathComponent("BepInEx/LogOutput.log")
        let report = try Data(contentsOf:fm.fileExists(atPath:bep.path) ? bep : sessionLog)
        try report.write(to:log,options:.atomic)
        guard game.terminationStatus == 0 else {
            throw LaunchFailure("游戏意外退出。请打开数据文件夹，查看 LilyCN.log。")
        }
        let text = String(decoding:report,as:UTF8.self)
        guard text.contains("I2 text=352/352"),text.contains("verified 8/8") else {
            throw LaunchFailure("未确认汉化加载完成。请检查 LilyCN.log 中的版本和加载信息。")
        }
    }
}
