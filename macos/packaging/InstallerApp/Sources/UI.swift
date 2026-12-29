import AppKit

// The installer window: detect → install/update → done (Steam launch options) → status/uninstall.
final class InstallerWindow: NSObject, NSWindowDelegate {
    enum Page { case detect, working, done, removed }

    let window: NSWindow
    private let title = NSTextField(labelWithString: "")
    private let subtitle = NSTextField(wrappingLabelWithString: "")
    private let checks = NSStackView()
    private let message = NSTextField(wrappingLabelWithString: "")
    private let launchBox = NSBox()
    private let steps = NSTextField(wrappingLabelWithString: "")
    private let command = NSTextField(wrappingLabelWithString: "")
    private let primary = NSButton(title: "安装", target: nil, action: nil)
    private let choose = NSButton(title: "选择游戏…", target: nil, action: nil)
    private let refresh = NSButton(title: "重新检测", target: nil, action: nil)
    private let logs = NSButton(title: "打开日志", target: nil, action: nil)
    private let remove = NSButton(title: "卸载…", target: nil, action: nil)
    private let back = NSButton(title: "回滚…", target: nil, action: nil)
    private let copy = NSButton(title: "复制", target: nil, action: nil)
    private let steam = NSButton(title: "打开 Steam 游戏库", target: nil, action: nil)
    private let auto = NSButton(title: "自动写入（实验性）…", target: nil, action: nil)
    private let spinner = NSProgressIndicator()
    private(set) var root: URL?
    private(set) var state = GameStatus()
    var page = Page.detect
    private let version: String

    override init() {
        version = (try? Engine.manifest().patchVersion) ?? "?"
        window = NSWindow(contentRect: NSRect(x: 0, y: 0, width: 720, height: 600),
                          styleMask: [.titled, .closable, .miniaturizable], backing: .buffered, defer: false)
        super.init()
        window.title = "安装 Lily CN 中文补丁"
        window.delegate = self
        build()
        window.center()
    }

    private func label(_ s: String, size: CGFloat, bold: Bool = false, color: NSColor = .labelColor) -> NSTextField {
        let l = NSTextField(wrappingLabelWithString: s)
        l.font = bold ? .boldSystemFont(ofSize: size) : .systemFont(ofSize: size)
        l.textColor = color
        return l
    }

    private func build() {
        let content = NSView()
        window.contentView = content
        title.font = .boldSystemFont(ofSize: 22)
        subtitle.font = .systemFont(ofSize: 13)
        subtitle.textColor = .secondaryLabelColor
        checks.orientation = .vertical
        checks.alignment = .leading
        checks.spacing = 7
        message.font = .systemFont(ofSize: 13)
        message.isSelectable = true

        steps.font = .systemFont(ofSize: 13)
        steps.stringValue = "1. 打开 Steam › 库，右键 lily's world XD › 属性…\n2. 在“通用 › 启动选项”中粘贴下面这一整行（含引号和完整路径），关闭窗口。\n3. 从 Steam 启动游戏。已保存英语时，在开始页或主菜单切换到简体中文。游戏内按 fn+F7 切换语言，按住 fn+F8 临时查看另一语言，按 fn+F6 开关线索的英文对照。"
        command.isSelectable = true
        command.font = .monospacedSystemFont(ofSize: 12, weight: .medium)
        command.widthAnchor.constraint(equalToConstant: 640).isActive = true
        let cmdRow = NSStackView(views: [copy, steam, auto])
        cmdRow.spacing = 8
        let inner = NSStackView(views: [label("从 Steam 启动才会加载汉化", size: 14, bold: true), steps, command, cmdRow])
        inner.orientation = .vertical
        inner.alignment = .leading
        inner.spacing = 8
        inner.translatesAutoresizingMaskIntoConstraints = false
        launchBox.boxType = .custom
        launchBox.titlePosition = .noTitle
        launchBox.borderWidth = 0
        launchBox.cornerRadius = 10
        launchBox.fillColor = NSColor.labelColor.withAlphaComponent(0.06)
        let holder = NSView()
        holder.addSubview(inner)
        NSLayoutConstraint.activate([
            inner.leadingAnchor.constraint(equalTo: holder.leadingAnchor, constant: 14),
            inner.trailingAnchor.constraint(lessThanOrEqualTo: holder.trailingAnchor, constant: -14),
            inner.topAnchor.constraint(equalTo: holder.topAnchor, constant: 12),
            inner.bottomAnchor.constraint(equalTo: holder.bottomAnchor, constant: -12),
        ])
        launchBox.contentViewMargins = .zero
        launchBox.contentView = holder

        spinner.style = .spinning
        spinner.controlSize = .small
        spinner.isDisplayedWhenStopped = false
        primary.keyEquivalent = "\r"
        primary.bezelStyle = .rounded
        for (b, sel) in [(primary, #selector(primaryAction)), (choose, #selector(chooseGame)), (refresh, #selector(reload)),
                         (logs, #selector(openLog)), (remove, #selector(confirmUninstall)), (back, #selector(confirmRollback)),
                         (copy, #selector(copyCommand)), (steam, #selector(openSteam)), (auto, #selector(autoLaunch))] {
            b.target = self
            b.action = sel
        }
        let left = NSStackView(views: [choose, refresh, logs])
        left.spacing = 8
        let right = NSStackView(views: [spinner, back, remove, primary])
        right.spacing = 8
        let bar = NSStackView(views: [left, NSView(), right])
        bar.distribution = .fill

        let stack = NSStackView(views: [title, subtitle, checks, message, launchBox, bar])
        stack.orientation = .vertical
        stack.alignment = .leading
        stack.spacing = 12
        stack.setCustomSpacing(16, after: checks)
        stack.translatesAutoresizingMaskIntoConstraints = false
        content.addSubview(stack)
        NSLayoutConstraint.activate([
            content.widthAnchor.constraint(equalToConstant: 720),
            stack.leadingAnchor.constraint(equalTo: content.leadingAnchor, constant: 24),
            stack.trailingAnchor.constraint(equalTo: content.trailingAnchor, constant: -24),
            stack.topAnchor.constraint(equalTo: content.topAnchor, constant: 20),
            stack.bottomAnchor.constraint(equalTo: content.bottomAnchor, constant: -18),
            checks.widthAnchor.constraint(equalTo: stack.widthAnchor),
            launchBox.widthAnchor.constraint(equalTo: stack.widthAnchor),
            bar.widthAnchor.constraint(equalTo: stack.widthAnchor),
            message.widthAnchor.constraint(equalTo: stack.widthAnchor),
            subtitle.widthAnchor.constraint(equalTo: stack.widthAnchor),
            steps.widthAnchor.constraint(equalToConstant: 640),
        ])
    }

    // MARK: state
    func detect(_ picked: URL? = nil) {
        if let p = picked { root = Engine.normalize(p) }
        else if root == nil { root = Engine.candidates().first }
        state = Engine.status(root)
        render()
    }

    private func render() {
        let installed = state.record
        switch page {
        case .detect, .working:
            title.stringValue = installed == nil ? "安装 Lily CN \(version) 简体中文补丁" : "Lily CN \(version) · 状态"
        case .done: title.stringValue = "安装完成 · 还差一步"
        case .removed: title.stringValue = "已卸载 Lily CN"
        }
        subtitle.stringValue = "适用于 Steam 版 lily's world XD（Build \(Const.buildID)）。补丁文件放在游戏文件夹里，与 lily's world XD.app 同级；不会改动 .app 及其签名。"
        checks.arrangedSubviews.forEach { $0.removeFromSuperview() }
        for c in state.checks {
            let (sym, color): (String, NSColor) = {
                switch c.state {
                case .ok: return ("✓", .systemGreen)
                case .warn: return ("!", .systemOrange)
                case .fail: return ("✕", .systemRed)
                case .info: return ("·", .secondaryLabelColor)
                }
            }()
            let s = label(sym, size: 14, bold: true, color: color)
            s.widthAnchor.constraint(equalToConstant: 16).isActive = true
            let n = label(c.label, size: 13, bold: true)
            n.widthAnchor.constraint(equalToConstant: 72).isActive = true
            let d = label(c.detail, size: 13)
            d.widthAnchor.constraint(equalToConstant: 560).isActive = true
            let row = NSStackView(views: [s, n, d])
            row.alignment = .firstBaseline
            row.spacing = 6
            checks.addArrangedSubview(row)
        }
        let working = page == .working
        launchBox.isHidden = !(page == .done || (installed != nil && page == .detect))
        if working { spinner.startAnimation(nil) } else { spinner.stopAnimation(nil) }
        for b in [primary, choose, refresh, remove, back, auto] { b.isEnabled = !working }
        remove.isHidden = installed == nil
        back.isHidden = installed?.lastSnapshot == nil
        if state.journalPending {
            primary.title = "恢复到安装前"
            primary.isEnabled = !working
        } else if let r = installed {
            primary.title = r.patchVersion != version ? "更新到 \(version)" : (state.installedOK ? "检查状态" : "修复安装")
            primary.isEnabled = !working && (state.canInstall || (state.installedOK && r.patchVersion == version))
        } else {
            primary.title = "安装"
            primary.isEnabled = !working && state.canInstall
        }
        auto.isEnabled = !working && installed != nil
        command.stringValue = launchLine
        fit()
    }

    // The window grows or shrinks with its content, keeping its top edge in place.
    func fit() {
        guard let content = window.contentView else { return }
        content.layoutSubtreeIfNeeded()
        let h = max(360, content.fittingSize.height)
        var f = window.frameRect(forContentRect: NSRect(x: 0, y: 0, width: 720, height: h))
        f.origin = NSPoint(x: window.frame.minX, y: window.frame.maxY - f.height)
        window.setFrame(f, display: true)
    }

    var launchLine: String { root.map { Const.launchOption($0) } ?? "" }

    func show(_ text: String, error: Bool = false) {
        message.stringValue = text
        message.textColor = error ? .systemRed : .labelColor
        message.isHidden = text.isEmpty
        fit()
    }

    // MARK: actions
    @objc func primaryAction() {
        guard let root = root else { return }
        if state.journalPending {
            work(.detect) { try Engine.recover(root); return "已恢复到上次安装前的状态。" }
            return
        }
        if let r = state.record, r.patchVersion == version, state.installedOK {
            show("状态已刷新。")
            detect()
            return
        }
        if Engine.snapshotMode { performInstall(); return }
        let a = NSAlert()
        a.messageText = state.record == nil ? "安装 Lily CN \(version)？" : "更新 Lily CN 到 \(version)？"
        a.informativeText = installSummary()
        a.addButton(withTitle: "安装")
        a.addButton(withTitle: "取消")
        a.beginSheetModal(for: window) { r in if r == .alertFirstButtonReturn { self.performInstall() } }
    }

    func installSummary() -> String {
        "将向下列文件夹写入 BepInEx 6.0.0-be.793、Lily CN 插件和译文（约 30 个文件）：\n\(root?.path ?? "")\n\n已有的同名文件会先备份，可随时卸载或回滚。不会改动 lily's world XD.app、存档和其他插件。"
    }

    func performInstall() {
        guard let root = root else { return }
        work(.done) { try Engine.install(root) }
    }

    func work(_ next: Page, _ op: @escaping () throws -> String) {
        page = .working
        render()
        show("正在处理…")
        let finish: (Result<String, Error>) -> Void = { result in
            switch result {
            case .success(let text):
                self.page = next
                self.detect()
                self.show(text)
            case .failure(let e):
                self.page = .detect
                self.detect()
                self.show(e.localizedDescription, error: true)
            }
        }
        if Engine.snapshotMode {
            finish(Result { try op() })
            return
        }
        DispatchQueue.global(qos: .userInitiated).async {
            let result = Result { try op() }
            DispatchQueue.main.async { finish(result) }
        }
    }

    func uninstallAlert() -> NSAlert {
        let a = NSAlert()
        a.alertStyle = .critical
        a.messageText = "卸载 Lily CN？"
        a.informativeText = "将删除本安装器写入的 \(state.record?.files.count ?? 0) 个文件，并恢复安装前被替换的文件。游戏本体、存档、其他 BepInEx 插件和你自己的配置不会被删除。\n\n如果你在 Steam 里设置过启动选项，请同时删除包含 run_bepinex.sh 的启动选项，否则 Steam 会无法启动游戏。"
        a.addButton(withTitle: "卸载")
        a.addButton(withTitle: "取消")
        if #available(macOS 11.0, *) { a.buttons[0].hasDestructiveAction = true }
        return a
    }

    @objc func confirmUninstall() {
        guard let root = root else { return }
        let a = uninstallAlert()
        a.beginSheetModal(for: window) { r in
            guard r == .alertFirstButtonReturn else { return }
            self.work(.removed) { try Engine.uninstall(root) }
        }
    }

    @objc func confirmRollback() {
        guard let root = root else { return }
        let a = NSAlert()
        a.messageText = "回滚到上一次安装前的状态？"
        a.informativeText = "会删除最近一次安装新增的文件，并从备份恢复当时被替换的文件。"
        a.addButton(withTitle: "回滚")
        a.addButton(withTitle: "取消")
        a.beginSheetModal(for: window) { r in
            guard r == .alertFirstButtonReturn else { return }
            self.work(.detect) { try Engine.rollback(root) }
        }
    }

    @objc func chooseGame() {
        let p = NSOpenPanel()
        p.canChooseDirectories = true
        p.canChooseFiles = true
        p.allowsMultipleSelection = false
        p.treatsFilePackagesAsDirectories = false
        p.message = "选择 Steam 的 lily's world XD 文件夹，或其中的 lily's world XD.app"
        p.directoryURL = Engine.steamRoot.appendingPathComponent("steamapps/common")
        p.beginSheetModal(for: window) { r in
            guard r == .OK, let u = p.url else { return }
            self.page = .detect
            self.detect(u)
            self.show(Engine.isValidRoot(Engine.normalize(u)) ? "" : "所选位置不是 Steam 版 lily's world XD。", error: true)
        }
    }

    @objc func reload() { page = .detect; detect(); show("") }
    @objc func openLog() {
        if !Engine.isFile(Log.file) { Log.write("log opened") }
        NSWorkspace.shared.open(Log.file)
    }
    @objc func copyCommand() {
        NSPasteboard.general.clearContents()
        NSPasteboard.general.setString(launchLine, forType: .string)
        show("已复制启动选项。")
    }
    @objc func openSteam() {
        if let u = URL(string: "steam://nav/games/details/\(Const.appID)") { NSWorkspace.shared.open(u) }
    }
    @objc func autoLaunch() {
        guard let root = root, state.record != nil else { return }
        if Engine.steamRunning() {
            show("自动写入需要先完全退出 Steam（Steam › 退出 Steam）。也可以复制上面的启动选项手动粘贴。", error: true)
            return
        }
        let current = LaunchOptions.read().compactMap { $0.value }.filter { !$0.isEmpty && !Const.isOurs($0) }
        let a = NSAlert()
        a.messageText = "自动写入 Steam 启动选项（实验性）"
        a.informativeText = "将修改 Steam 用户配置 localconfig.vdf 中本游戏的 LaunchOptions，并先备份原文件。卸载时会恢复原值。" +
            (current.isEmpty ? "" : "\n\n当前已有启动选项：\(current.joined(separator: "；"))\n继续将替换它们。")
        a.addButton(withTitle: "写入")
        a.addButton(withTitle: "取消")
        a.beginSheetModal(for: window) { r in
            guard r == .alertFirstButtonReturn else { return }
            self.work(.done) { try Installer.setLaunch(root, replace: true) }
        }
    }
    func windowWillClose(_ notification: Notification) { NSApp.terminate(nil) }

    // MARK: snapshots (test mode only)
    func png(_ view: NSView, _ url: URL) {
        view.layoutSubtreeIfNeeded()
        guard let rep = view.bitmapImageRepForCachingDisplay(in: view.bounds) else { return }
        view.cacheDisplay(in: view.bounds, to: rep)
        // The content view does not paint the window background; composite it underneath so
        // text in either appearance stays visible.
        var bg = CGColor(gray: 0.5, alpha: 1)
        view.effectiveAppearance.performAsCurrentDrawingAppearance { bg = NSColor.windowBackgroundColor.cgColor }
        let w = rep.pixelsWide, h = rep.pixelsHigh
        guard let image = rep.cgImage,
              let ctx = CGContext(data: nil, width: w, height: h, bitsPerComponent: 8, bytesPerRow: 0,
                                  space: CGColorSpace(name: CGColorSpace.sRGB)!,
                                  bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue) else { return }
        ctx.setFillColor(bg)
        ctx.fill(CGRect(x: 0, y: 0, width: w, height: h))
        ctx.draw(image, in: CGRect(x: 0, y: 0, width: w, height: h))
        guard let flat = ctx.makeImage() else { return }
        try? NSBitmapImageRep(cgImage: flat).representation(using: .png, properties: [:])?.write(to: url)
    }
    func capture(_ name: String, _ dir: URL) {
        window.contentView?.layoutSubtreeIfNeeded()
        window.displayIfNeeded()
        png(window.contentView!, dir.appendingPathComponent(name + ".png"))
    }
    func capture(alert a: NSAlert, _ name: String, _ dir: URL) {
        a.layout()
        if let v = a.window.contentView { png(v, dir.appendingPathComponent(name + ".png")) }
    }
    func confirmInstallAlert() -> NSAlert {
        let a = NSAlert()
        a.messageText = "安装 Lily CN \(version)？"
        a.informativeText = installSummary()
        a.addButton(withTitle: "安装")
        a.addButton(withTitle: "取消")
        return a
    }
}

final class FlippedView: NSView { override var isFlipped: Bool { true } }

enum Installer {
    static func setLaunch(_ root: URL, replace: Bool, dryRun: Bool = false) throws -> String {
        guard var rec = Engine.readRecord(root) else { throw InstallerError("请先安装补丁，再自动设置启动选项。") }
        let value = Const.launchOption(root)
        let changes = try LaunchOptions.set(value, replaceExisting: replace, dryRun: dryRun)
        if dryRun { return "预演：将为 \(changes.count) 个 Steam 账户写入 \(value)" }
        if changes.isEmpty { return "启动选项已经正确，无需改动。" }
        for c in changes {
            if let i = rec.launchOptions.firstIndex(where: { $0.account == c.account }) {
                rec.launchOptions[i].written = c.written   // keep the true original from the first write
            } else {
                rec.launchOptions.append(c)
            }
        }
        try Engine.json(rec).write(to: root.appendingPathComponent(Const.record), options: .atomic)
        return "已为 \(changes.count) 个 Steam 账户写入启动选项（原文件已备份）。现在可以打开 Steam 启动游戏。"
    }
}

final class AppDelegate: NSObject, NSApplicationDelegate {
    var ui: InstallerWindow!
    let snapshotDir: URL?
    let snapshotTargets: [URL]
    init(snapshot: URL?, targets: [URL]) { snapshotDir = snapshot; snapshotTargets = targets }

    func applicationDidFinishLaunching(_ notification: Notification) {
        buildMenu()
        ui = InstallerWindow()
        if let dir = snapshotDir {
            runSnapshots(dir)
            NSApp.terminate(nil)
            return
        }
        ui.window.makeKeyAndOrderFront(nil)
        NSApp.activate(ignoringOtherApps: true)
        ui.detect()
    }
    func applicationShouldTerminateAfterLastWindowClosed(_ sender: NSApplication) -> Bool { true }

    func buildMenu() {
        let main = NSMenu()
        let appItem = NSMenuItem()
        main.addItem(appItem)
        let m = NSMenu()
        m.addItem(withTitle: "退出 Lily CN 安装器", action: #selector(NSApplication.terminate(_:)), keyEquivalent: "q")
        appItem.submenu = m
        let editItem = NSMenuItem()
        main.addItem(editItem)
        let e = NSMenu(title: "编辑")
        e.addItem(withTitle: "复制", action: #selector(NSText.copy(_:)), keyEquivalent: "c")
        e.addItem(withTitle: "全选", action: #selector(NSText.selectAll(_:)), keyEquivalent: "a")
        editItem.submenu = e
        NSApp.mainMenu = main
    }

    // Walk the real UI through its pages on fake targets and render each one to PNG.
    func runSnapshots(_ dir: URL) {
        try? FileManager.default.createDirectory(at: dir, withIntermediateDirectories: true)
        guard let target = snapshotTargets.first else { return }
        ui.window.makeKeyAndOrderFront(nil)
        ui.detect(target)
        ui.capture("01-detect", dir)
        ui.capture(alert: ui.confirmInstallAlert(), "02-confirm-install", dir)
        ui.performInstall()
        ui.capture("03-done-launch-options", dir)
        ui.reload()
        ui.capture("04-status", dir)
        ui.capture(alert: ui.uninstallAlert(), "05-confirm-uninstall", dir)
        ui.work(.removed) { try Engine.uninstall(target) }
        ui.capture("06-uninstalled", dir)
        ui.page = .detect
        if snapshotTargets.count > 1 {
            ui.detect(snapshotTargets[1])
            ui.show("")
            ui.capture("07-version-mismatch", dir)
        }
        ui.detect(URL(fileURLWithPath: "/tmp/lilycn-no-such-game"))
        ui.show("所选位置不是 Steam 版 lily's world XD。", error: true)
        ui.capture("08-not-found", dir)
    }
}
