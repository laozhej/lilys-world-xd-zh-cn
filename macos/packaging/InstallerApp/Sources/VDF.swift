import Foundation

// Minimal Valve KeyValues (text VDF) reader that keeps byte offsets, so a single value
// can be replaced, inserted or removed without rewriting the rest of the file.
final class VDFNode {
    let key: String
    var value: String?
    var valueRange: Range<Int>?      // bytes of the quoted value, quotes included
    var lineStart = 0                // first byte of the key's line
    var lineEnd = 0                  // byte after the newline that ends the value's line
    var open: Int?                   // byte index of "{"
    var close: Int?                  // byte index of "}"
    var children: [VDFNode] = []
    init(_ key: String) { self.key = key }

    func node(_ path: [String]) -> VDFNode? {
        var cur: VDFNode? = self
        for p in path { cur = cur?.children.first { $0.key.caseInsensitiveCompare(p) == .orderedSame } }
        return cur
    }
    func value(of path: [String]) -> String? { node(path)?.value }
    func children(of path: [String]) -> [(String, VDFNode)] {
        (node(path)?.children ?? []).map { ($0.key, $0) }
    }
}

enum VDF {
    struct ParseError: Error {}
    enum Tok { case str(String, Range<Int>), open(Int), close(Int) }

    static func tokens(_ b: [UInt8]) throws -> [Tok] {
        var out = [Tok](), i = 0
        while i < b.count {
            let c = b[i]
            if c == 0x20 || c == 0x09 || c == 0x0A || c == 0x0D { i += 1; continue }
            if c == 0x2F && i + 1 < b.count && b[i + 1] == 0x2F {
                while i < b.count && b[i] != 0x0A { i += 1 }
                continue
            }
            if c == 0x7B { out.append(.open(i)); i += 1; continue }
            if c == 0x7D { out.append(.close(i)); i += 1; continue }
            if c == 0x22 {
                let start = i
                var bytes = [UInt8]()
                i += 1
                while i < b.count && b[i] != 0x22 {
                    if b[i] == 0x5C && i + 1 < b.count {
                        let n = b[i + 1]
                        switch n {
                        case 0x6E: bytes.append(0x0A)
                        case 0x74: bytes.append(0x09)
                        case 0x5C, 0x22: bytes.append(n)
                        default: bytes.append(0x5C); bytes.append(n)
                        }
                        i += 2
                    } else { bytes.append(b[i]); i += 1 }
                }
                guard i < b.count else { throw ParseError() }
                i += 1
                out.append(.str(String(decoding: bytes, as: UTF8.self), start..<i))
                continue
            }
            // unquoted token (conditional tags like [$WIN32] are skipped)
            let start = i
            while i < b.count, ![0x20, 0x09, 0x0A, 0x0D, 0x7B, 0x7D, 0x22].contains(b[i]) { i += 1 }
            let word = String(decoding: b[start..<i], as: UTF8.self)
            if !(word.hasPrefix("[") && word.hasSuffix("]")) { out.append(.str(word, start..<i)) }
        }
        return out
    }

    static func lineStart(_ b: [UInt8], _ i: Int) -> Int {
        var j = i
        while j > 0 && b[j - 1] != 0x0A { j -= 1 }
        return j
    }
    static func lineEnd(_ b: [UInt8], _ i: Int) -> Int {
        var j = i
        while j < b.count && b[j] != 0x0A { j += 1 }
        return min(j + 1, b.count)
    }

    static func parse(_ text: String) throws -> VDFNode { try parse(bytes: Array(text.utf8)) }

    static func parse(bytes b: [UInt8]) throws -> VDFNode {
        let t = try tokens(b)
        var i = 0
        let root = VDFNode("")
        func block(_ parent: VDFNode, top: Bool) throws {
            while i < t.count {
                switch t[i] {
                case .close(let at):
                    if top { throw ParseError() }
                    parent.close = at
                    i += 1
                    return
                case .open: throw ParseError()
                case .str(let k, let kr):
                    i += 1
                    guard i < t.count else { throw ParseError() }
                    let node = VDFNode(k)
                    node.lineStart = lineStart(b, kr.lowerBound)
                    switch t[i] {
                    case .str(let v, let vr):
                        node.value = v
                        node.valueRange = vr
                        node.lineEnd = lineEnd(b, vr.upperBound)
                        i += 1
                    case .open(let at):
                        node.open = at
                        i += 1
                        try block(node, top: false)
                        node.lineEnd = lineEnd(b, node.close ?? at)
                    case .close: throw ParseError()
                    }
                    parent.children.append(node)
                }
            }
            if !top { throw ParseError() }
        }
        try block(root, top: true)
        return root
    }

    static func quote(_ s: String) -> String {
        "\"" + s.replacingOccurrences(of: "\\", with: "\\\\").replacingOccurrences(of: "\"", with: "\\\"") + "\""
    }
    static func indent(_ b: [UInt8], at i: Int) -> String {
        let s = lineStart(b, i)
        var j = s
        while j < b.count && (b[j] == 0x09 || b[j] == 0x20) { j += 1 }
        return String(decoding: b[s..<j], as: UTF8.self)
    }

    /// Set (or with nil remove) `key` inside the block at `path`, creating missing trailing blocks
    /// under the deepest existing one. Returns new file bytes.
    static func set(_ b: [UInt8], path: [String], key: String, value: String?) throws -> [UInt8] {
        let root = try parse(bytes: b)
        var depth = path.count
        var host: VDFNode?
        while depth > 0 {
            if let n = root.node(Array(path.prefix(depth))), n.open != nil { host = n; break }
            depth -= 1
        }
        guard let parent = host, depth >= path.count - 1, let close = parent.close else {
            throw InstallerError("Steam 配置结构与预期不同，未做改动。请在 Steam 里手动设置启动选项。")
        }
        var out = b
        if depth == path.count {
            if let existing = parent.children.first(where: { $0.key.caseInsensitiveCompare(key) == .orderedSame }) {
                guard let vr = existing.valueRange else { throw InstallerError("Steam 配置里 \(key) 不是文本值，未做改动。") }
                if let v = value {
                    out.replaceSubrange(vr, with: Array(quote(v).utf8))
                } else {
                    out.removeSubrange(existing.lineStart..<existing.lineEnd)
                }
                return out
            }
            guard let v = value else { return out }
            let ind = indent(b, at: close) + "\t"
            let line = ind + quote(key) + "\t\t" + quote(v) + "\n"
            out.insert(contentsOf: Array(line.utf8), at: lineStart(b, close))
            return out
        }
        // The app block is missing: create it inside `parent`.
        guard let v = value else { return out }
        let ind = indent(b, at: close) + "\t"
        let block = ind + quote(path[path.count - 1]) + "\n" + ind + "{\n" + ind + "\t" + quote(key) + "\t\t" + quote(v) + "\n" + ind + "}\n"
        out.insert(contentsOf: Array(block.utf8), at: lineStart(b, close))
        return out
    }
}

enum LaunchOptions {
    static let path = ["UserLocalConfigStore", "Software", "Valve", "Steam", "apps", Const.appID]

    static func files() -> [(String, URL)] {
        let base = Engine.steamRoot.appendingPathComponent("userdata")
        let ids = ((try? FileManager.default.contentsOfDirectory(atPath: base.path)) ?? [])
            .filter { !$0.isEmpty && $0.allSatisfy(\.isNumber) && $0 != "0" }.sorted()
        return ids.map { ($0, base.appendingPathComponent("\($0)/config/localconfig.vdf")) }
            .filter { Engine.isFile($0.1) }
    }

    static func read() -> [(account: String, value: String?)] {
        files().map { id, url in
            let tree = (try? Data(contentsOf: url)).flatMap { try? VDF.parse(bytes: Array($0)) }
            return (id, tree?.value(of: path + ["LaunchOptions"]))
        }
    }

    /// Write `value` (the full-path run_bepinex.sh line) for every account (or one). Steam must be
    /// closed: it rewrites localconfig.vdf when it exits. An older value written by this installer
    /// (for example the relative ./run_bepinex.sh form) is replaced without asking.
    static func set(_ value: String, account: String? = nil, replaceExisting: Bool, dryRun: Bool = false) throws -> [LaunchChange] {
        if Engine.steamRunning() { throw InstallerError("Steam 正在运行。请先完全退出 Steam（Steam › 退出 Steam），再自动设置启动选项。") }
        let targets = files().filter { account == nil || $0.0 == account }
        guard !targets.isEmpty else { throw InstallerError("未找到 Steam 用户配置（userdata/*/config/localconfig.vdf）。请登录 Steam 后手动设置。") }
        var changes = [LaunchChange]()
        let dir = Engine.support.appendingPathComponent("steam-backups/\(Engine.stamp(Date()))-\(UUID().uuidString.prefix(6))")
        var plans = [(String, URL, [UInt8], [UInt8], String?)]()
        for (id, url) in targets {
            let bytes = Array(try Data(contentsOf: url))
            let tree = try VDF.parse(bytes: bytes)
            let current = tree.value(of: path + ["LaunchOptions"])
            if current == value { continue }
            if let c = current, !c.trimmingCharacters(in: .whitespaces).isEmpty, !Const.isOurs(c), !replaceExisting {
                throw InstallerError("Steam 账户 \(id) 已有启动选项“\(c)”。确认替换后才会改动。")
            }
            let new = try VDF.set(bytes, path: path, key: "LaunchOptions", value: value)
            let check = try VDF.parse(bytes: new)
            guard check.value(of: path + ["LaunchOptions"]) == value else {
                throw InstallerError("写入预演失败，未做改动。")
            }
            plans.append((id, url, bytes, new, current))
        }
        if dryRun || plans.isEmpty {
            return plans.map { LaunchChange(account: $0.0, file: $0.1.path, original: $0.4, written: value, backup: "") }
        }
        try FileManager.default.createDirectory(at: dir, withIntermediateDirectories: true)
        for (id, url, old, new, current) in plans {
            let backup = dir.appendingPathComponent("\(id)-localconfig.vdf")
            try Data(old).write(to: backup)
            try Data(new).write(to: url, options: .atomic)
            changes.append(LaunchChange(account: id, file: url.path, original: current, written: value, backup: backup.path))
            Log.write("launch options: account \(id) set, backup \(backup.path)")
        }
        return changes
    }

    static func restore(_ changes: [LaunchChange]) throws -> String {
        if Engine.steamRunning() {
            throw InstallerError("Steam 正在运行，未恢复启动选项。请在 Steam › 属性 › 通用 › 启动选项 中删除包含 run_bepinex.sh 的那一行。")
        }
        var notes = [String]()
        for c in changes {
            let url = URL(fileURLWithPath: c.file)
            guard let data = try? Data(contentsOf: url) else { continue }
            let bytes = Array(data)
            let tree = try VDF.parse(bytes: bytes)
            guard tree.value(of: path + ["LaunchOptions"]) == c.written else {
                notes.append("Steam 账户 \(c.account) 的启动选项已被改动，保留现状。")
                continue
            }
            let new = try VDF.set(bytes, path: path, key: "LaunchOptions", value: c.original)
            try Data(new).write(to: url, options: .atomic)
            Log.write("launch options: account \(c.account) restored")
            notes.append("已恢复 Steam 账户 \(c.account) 的启动选项。")
        }
        return notes.joined(separator: "\n")
    }
}
