import AppKit

let outputPath = CommandLine.arguments.dropFirst().first ?? "AppIcon.png"
let size = NSSize(width: 1024, height: 1024)

let image = NSImage(size: size)
image.lockFocus()

let rect = NSRect(origin: .zero, size: size)
let rounded = NSBezierPath(roundedRect: rect, xRadius: 224, yRadius: 224)

NSColor(calibratedRed: 0.95, green: 0.49, blue: 0.12, alpha: 1).setFill()
rounded.fill()

let ringRect = rect.insetBy(dx: 120, dy: 120)
let ring = NSBezierPath(ovalIn: ringRect)
NSColor(calibratedWhite: 1, alpha: 0.12).setFill()
ring.fill()

let text = "£"
let paragraph = NSMutableParagraphStyle()
paragraph.alignment = .center

let attributes: [NSAttributedString.Key: Any] = [
    .font: NSFont.systemFont(ofSize: 560, weight: .bold),
    .foregroundColor: NSColor.white,
    .paragraphStyle: paragraph
]

let attributed = NSAttributedString(string: text, attributes: attributes)
let textRect = NSRect(x: 0, y: 180, width: size.width, height: 640)
attributed.draw(in: textRect)

image.unlockFocus()

guard
    let tiffData = image.tiffRepresentation,
    let bitmap = NSBitmapImageRep(data: tiffData),
    let pngData = bitmap.representation(using: .png, properties: [:])
else {
    fputs("Failed to generate icon PNG.\n", stderr)
    exit(1)
}

do {
    try pngData.write(to: URL(fileURLWithPath: outputPath))
} catch {
    fputs("Failed to write icon PNG: \(error)\n", stderr)
    exit(1)
}
