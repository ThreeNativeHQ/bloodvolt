// swift mac.swift <process> <x> <y> <height>: presses the left button of the mouse at this point of the content of the window.
import CoreGraphics
import Foundation

let words = CommandLine.arguments
let list = CGWindowListCopyWindowInfo([.optionOnScreenOnly], kCGNullWindowID) as! [[String: Any]]
guard let window = list.first(where: { "\($0[kCGWindowOwnerPID as String]!)" == words[1] && $0[kCGWindowLayer as String] as? Int == 0 }),
      let frame = CGRect(dictionaryRepresentation: window[kCGWindowBounds as String] as! CFDictionary) else { fatalError("no window") }
// The title bar is above the content.
let at = CGPoint(x: frame.minX + Double(words[2])!, y: frame.maxY - Double(words[4])! + Double(words[3])!)
print("window \(frame), press at \(at)")
for kind in [CGEventType.mouseMoved, .leftMouseDown, .leftMouseUp] {
    CGEvent(mouseEventSource: nil, mouseType: kind, mouseCursorPosition: at, mouseButton: .left)!.post(tap: .cghidEventTap)
    usleep(200_000)
}
