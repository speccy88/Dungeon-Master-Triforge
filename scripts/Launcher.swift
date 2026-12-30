// Lanceur macOS de Dungeon Master. Le jeu reste exécuté par Triforge.
import AppKit
import Foundation

let args = CommandLine.arguments.dropFirst().filter { !$0.hasPrefix("-psn_") }
let terminal = !args.isEmpty
func fail(_ reason: String, code: Int32 = 1) -> Never {
    if terminal {
        FileHandle.standardError.write(Data((reason + "\n").utf8))
    } else {
        let app = NSApplication.shared
        app.setActivationPolicy(.accessory)
        app.activate(ignoringOtherApps: true)
        let alert = NSAlert()
        alert.messageText = "Dungeon Master could not start"
        alert.informativeText = reason
        alert.addButton(withTitle: "Close")
        alert.runModal()
    }
    exit(code)
}
if terminal && (args.count != 1 || !["--install", "--check", "--smoke"].contains(args.first!)) {
    fail("Use --check, --install or --smoke.", code: 2)
}
guard let scripts = Bundle.main.resourceURL?.appendingPathComponent("scripts") else {
    fail("The launcher is incomplete. Extract the full ZIP and try again.")
}
let interpreters = ["/opt/homebrew/bin/python3", "/usr/local/bin/python3", "/usr/bin/python3"]
guard let python = interpreters.first(where: { FileManager.default.isExecutableFile(atPath: $0) }) else {
    fail("Install Python 3 on this Mac and open the game again.")
}
let job = Process()
let log = Pipe()
job.executableURL = URL(fileURLWithPath: python)
job.arguments = ["-I", "-B", scripts.appendingPathComponent("profile.py").path] + args
if !terminal {
    job.standardOutput = FileHandle.nullDevice
    job.standardError = log
}
do {
    try job.run()
} catch {
    fail(error.localizedDescription)
}
if terminal {
    job.waitUntilExit()
    exit(job.terminationStatus)
}
// Rester réactif pendant la partie, notamment lors des changements d'application.
let app = NSApplication.shared
app.setActivationPolicy(.accessory)
DispatchQueue.global(qos: .utility).async {
    let bytes = log.fileHandleForReading.readDataToEndOfFile()
    job.waitUntilExit()
    let status = job.terminationStatus
    DispatchQueue.main.async {
        if status != 0 {
            let message = String(decoding: bytes.suffix(1300), as: UTF8.self)
                .trimmingCharacters(in: .whitespacesAndNewlines)
            fail(message.isEmpty ? "Triforge exited (\(status))." : message, code: status)
        }
        exit(0)
    }
}
app.run()
