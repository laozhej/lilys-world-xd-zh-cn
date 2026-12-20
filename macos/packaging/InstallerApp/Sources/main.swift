import AppKit

extension Engine {
    static var snapshotMode = false
}

let argv = CommandLine.arguments
if let i = argv.firstIndex(of: "--cli") {
    exit(CLI.main(Array(argv[(i + 1)...])))
}

var snapshot: URL?
var targets = [URL]()
if Engine.test, let i = argv.firstIndex(of: "--snapshot"), i + 1 < argv.count {
    snapshot = URL(fileURLWithPath: argv[i + 1])
    Engine.snapshotMode = true
    Engine.ignoreRunningForTest = true
    var j = 1
    while j < argv.count {
        if argv[j] == "--target", j + 1 < argv.count { targets.append(URL(fileURLWithPath: argv[j + 1])); j += 1 }
        if argv[j] == "--steam-root", j + 1 < argv.count { Engine.steamRoot = URL(fileURLWithPath: argv[j + 1]); j += 1 }
        if argv[j] == "--support", j + 1 < argv.count { Engine.support = URL(fileURLWithPath: argv[j + 1]); j += 1 }
        j += 1
    }
}

let app = NSApplication.shared
let delegate = AppDelegate(snapshot: snapshot, targets: targets)
app.delegate = delegate
app.setActivationPolicy(.regular)
app.run()
