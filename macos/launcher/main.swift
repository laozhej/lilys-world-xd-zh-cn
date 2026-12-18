import AppKit
import Foundation

final class FlippedView: NSView {
    override var isFlipped: Bool { true }
}

final class Launcher: NSObject, NSApplicationDelegate, NSWindowDelegate {
    private var window: NSWindow!
    private let body = FlippedView(frame: NSRect(x:0,y:0,width:548,height:422))
    private let status = NSTextField(wrappingLabelWithString:"")
    private let path = NSTextField(labelWithString:"")
    private let choose = NSButton(title:"选择游戏…",target:nil,action:nil)
    private let backup = NSButton(title:"启动前备份存档",target:nil,action:nil)
    private let plain = NSButton(title:"使用基础字体",target:nil,action:nil)
    private let play = NSButton(title:"启动游戏",target:nil,action:nil)
    private let folder = NSButton(title:"打开数据文件夹",target:nil,action:nil)
    private let check = NSButton(title:"重新检测",target:nil,action:nil)
    private let options = UserDefaults.standard
    private let processing = NSProgressIndicator()
    private var app: URL?
    private var busy=false
    private var ready=false

    private func place(_ view:NSView, _ x:Int,_ y:Int,_ w:Int,_ h:Int) {
        view.frame=NSRect(x:x,y:y,width:w,height:h)
        body.addSubview(view)
    }
    private func label(_ name:String,_ x:Int,_ y:Int,_ w:Int,_ size:CGFloat,_ weight:NSFont.Weight = .regular,muted:Bool=false) {
        let text=NSTextField(labelWithString:name)
        text.font=NSFont.systemFont(ofSize:size,weight:weight)
        text.textColor=muted ? .secondaryLabelColor : .labelColor
        place(text,x,y,w,Int(size*1.55)+4)
    }
    func applicationDidFinishLaunching(_ notification:Notification) {
        let main=NSMenu()
        let menu=NSMenu()
        menu.addItem(withTitle:"关于 Lily CN",action:#selector(NSApplication.orderFrontStandardAboutPanel(_:)),keyEquivalent:"")
        menu.addItem(.separator())
        menu.addItem(withTitle:"隐藏 Lily CN",action:#selector(NSApplication.hide(_:)),keyEquivalent:"h")
        menu.addItem(withTitle:"退出 Lily CN",action:#selector(NSApplication.terminate(_:)),keyEquivalent:"q")
        main.addItem(NSMenuItem())
        main.items[0].submenu=menu
        NSApp.mainMenu=main
        window=NSWindow(contentRect:body.frame,styleMask:[.titled,.closable,.miniaturizable],backing:.buffered,defer:false)
        window.title="Lily CN"
        window.titlebarAppearsTransparent=true
        window.titleVisibility = .hidden
        window.delegate=self
        window.contentView=body
        window.isReleasedWhenClosed=false
        window.center()
        let icon=NSImageView()
        icon.image=NSApplication.shared.applicationIconImage
        #if SNAPSHOT
        icon.image=NSImage(contentsOfFile:"LilyCN.iconset/icon_128x128.png")
        #endif
        icon.imageScaling = .scaleProportionallyUpOrDown
        place(icon,19,3,76,76)
        label(Engine.title,103,13,390,24,.bold)
        label("简体中文补丁   ·   macOS   ·   \(Engine.version)",104,49,397,13,.medium,muted:true)
        let divider=NSBox()
        divider.boxType = .separator
        place(divider,30,94,488,1)
        label("Steam 游戏位置",30,114,290,13,.semibold)
        for button in [play,check,choose,folder,plain,backup] { button.target=self }
        path.lineBreakMode = .byTruncatingMiddle
        path.font=NSFont.systemFont(ofSize:12)
        path.textColor = .secondaryLabelColor
        path.isSelectable=true
        place(path,30,140,370,21)
        choose.action = #selector(selectGame)
        place(choose,408,120,118,35)
        for option in [backup,plain] { option.setButtonType(.switch); option.action = #selector(storeOptions) }
        backup.state = options.bool(forKey:"backup") ? .on : .off
        plain.state = options.bool(forKey:"plain") ? .on : .off
        place(backup,30,181,225,24)
        place(plain,286,181,219,24)
        label("备份只保存在本机，可能包含照片。",48,208,230,11,.regular,muted:true)
        label("勾选后只使用游戏自带的中文字体。",304,208,225,11,.regular,muted:true)
        let divider2=NSBox()
        divider2.boxType = .separator
        place(divider2,30,248,488,1)
        processing.style = .spinning
        processing.controlSize = .small
        processing.isDisplayedWhenStopped=false
        place(processing,30,272,17,17)
        status.font = NSFont.systemFont(ofSize:13,weight:.medium)
        status.maximumNumberOfLines=3
        place(status,30,270,483,61)
        label("可在游戏主菜单左下角切换中英文。",30,323,488,12,.regular,muted:true)
        folder.action = #selector(openFolder)
        check.action = #selector(refresh)
        play.action = #selector(launch)
        play.keyEquivalent="\r"
        play.controlSize = .large
        play.bezelStyle = .rounded
        play.bezelColor = NSColor(srgbRed:0.42,green:0.25,blue:0.72,alpha:1)
        place(folder,24,359,140,36)
        place(check,176,359,102,36)
        place(play,356,353,171,46)
        #if SNAPSHOT
        showPreview()
        #else
        window.makeKeyAndOrderFront(nil)
        NSApp.activate(ignoringOtherApps:true)
        refresh()
        #endif
    }
    private func state(_ text:String, active:Bool=false, valid:Bool=false, error:Bool=false) {
        busy=active
        ready=valid
        status.stringValue=text
        status.textColor=error ? .systemRed : .labelColor
        status.frame=NSRect(x:active ? 55 : 30,y:270,width:active ? 462 : 488,height:55)
        if active { processing.startAnimation(nil) } else { processing.stopAnimation(nil) }
        for ctrl in [check,choose,backup,plain] { ctrl.isEnabled = !active }
        play.isEnabled=valid && !active
        play.title=active ? "请稍候" : "启动游戏"
    }
    @objc func storeOptions() {
        options.set(backup.state == .on,forKey:"backup")
        options.set(plain.state == .on,forKey:"plain")
    }
    @objc func openFolder() {
        do { try Engine.prepareFolder(); NSWorkspace.shared.open(Engine.home) }
        catch { state(error.localizedDescription,valid:ready,error:true) }
    }
    @objc func selectGame() {
        let panel=NSOpenPanel()
        panel.canChooseFiles=true
        panel.canChooseDirectories=true
        panel.allowsMultipleSelection=false
        panel.treatsFilePackagesAsDirectories=false
        panel.directoryURL=app?.deletingLastPathComponent() ?? Engine.steam.appendingPathComponent("steamapps/common")
        panel.prompt="使用此位置"
        panel.message="选择 lily's world XD.app 或它所在的文件夹"
        panel.beginSheetModal(for:window) { [weak self] result in
            if result == .OK, let file=panel.url { self?.inspect(Engine.application(file)) }
        }
    }
    @objc func refresh() { inspect(Engine.candidates().first) }
    func inspect(_ item: URL?) {
        app=item
        path.toolTip=item?.path
        path.stringValue=item.map { ($0.path as NSString).abbreviatingWithTildeInPath } ?? "尚未找到游戏"
        guard let file=item else {
            state("请在 Steam 安装游戏，或点“选择游戏…”指定位置。")
            return
        }
        state("正在核对游戏签名和版本…",active:true)
        DispatchQueue.global(qos:.userInitiated).async {
            do {
                try Engine.verify(file)
                DispatchQueue.main.async {
                    self.options.set(file.path,forKey:"gameBundle")
                    self.state("已验证 Steam 版 2.0，游戏文件完好。请保持 Steam 已登录。",valid:true)
                }
            } catch { DispatchQueue.main.async { self.state(error.localizedDescription,error:true) } }
        }
    }
    @objc func launch() {
        guard ready && !busy, let game=app else { return }
        do { try Engine.ensureSteam() }
        catch { state(error.localizedDescription,valid:true,error:true); return }
        let base=plain.state == .on, copy=backup.state == .on
        state(copy ? "正在核对版本并备份存档…" : "正在准备汉化组件…",active:true)
        DispatchQueue.global(qos:.userInitiated).async {
            do {
                try Engine.verify(game)
                if copy { _ = try Engine.backup() }
                try Engine.play(game,plain:base) {
                    self.state("游戏正在运行。退出游戏后，启动器会清理临时组件。",active:true)
                    self.play.title="运行中"
                    self.window.miniaturize(nil)
                }
                DispatchQueue.main.async {
                    self.state("游戏已退出。运行日志已保存到数据文件夹。",valid:true)
                    self.window.deminiaturize(nil)
                }
            } catch {
                DispatchQueue.main.async {
                    self.state(error.localizedDescription,valid:true,error:true)
                    self.window.deminiaturize(nil)
                }
            }
        }
    }
    func applicationShouldTerminateAfterLastWindowClosed(_ sender:NSApplication)->Bool { true }
    func windowShouldClose(_ sender:NSWindow)->Bool {
        if busy { sender.miniaturize(nil); return false }
        return true
    }
    func applicationShouldTerminate(_ sender:NSApplication)->NSApplication.TerminateReply {
        if busy { window.miniaturize(nil); return .terminateCancel }
        return .terminateNow
    }
    #if SNAPSHOT
    private func showPreview() {
        NSApp.appearance=NSAppearance(named:.aqua)
        window.appearance=NSApp.appearance
        body.appearance=NSApp.appearance
        body.wantsLayer=true
        body.layer?.backgroundColor=NSColor(white:0.962,alpha:1).cgColor
        path.stringValue="~/Library/Application Support/Steam/steamapps/common/lily's world XD/lily's world XD.app"
        state("已验证 Steam 版 2.0，游戏文件完好。请保持 Steam 已登录。",valid:true)
        body.layoutSubtreeIfNeeded()
        guard let rep=body.bitmapImageRepForCachingDisplay(in:body.bounds) else { exit(2) }
        body.cacheDisplay(in:body.bounds,to:rep)
        try! rep.representation(using:.png,properties:[:])!.write(to:URL(fileURLWithPath:"launcher.png"))
        exit(0)
    }
    #endif
}

let args=CommandLine.arguments
if args.contains("--check") || args.contains("--launch") {
    do {
        let game: URL
        if let i=args.firstIndex(of:"--game"),i+1<args.count {
            game=Engine.application(URL(fileURLWithPath:args[i+1]))
        } else if let found=Engine.candidates().first {
            game=found
        } else { throw LaunchFailure("没有找到 Steam 游戏。") }
        try Engine.verify(game)
        print("Game 2.0 verified (8 files + signature + catalog payload)")
        if args.contains("--launch") {
            try Engine.ensureSteam()
            if args.contains("--backup") { print("Save backup: \(try Engine.backup())") }
            try Engine.play(game,plain:args.contains("--plain"),onStart:{})
            print("Lily CN load confirmed")
        }
        exit(0)
    } catch {
        FileHandle.standardError.write(Data((error.localizedDescription+"\n").utf8))
        exit(1)
    }
}
let app=NSApplication.shared
let launcher=Launcher()
app.delegate=launcher
#if SNAPSHOT
app.setActivationPolicy(.prohibited)
#else
app.setActivationPolicy(.regular)
#endif
app.run()
