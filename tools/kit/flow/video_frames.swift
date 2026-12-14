// M48: decode a Google Flow clip into PNG frames with AVFoundation (no ffmpeg on the Mac).
// Run: swift tools/kit/flow/video_frames.swift <clip.mp4> <out_dir> [fps=12]
// Writes <out_dir>/f000.png, f001.png ... taken at exact times 0, 1/fps, 2/fps ... up to the clip's end.
import AVFoundation
import CoreGraphics
import Foundation
import ImageIO
import UniformTypeIdentifiers

let args = CommandLine.arguments
guard args.count >= 3 else {
    FileHandle.standardError.write("usage: video_frames.swift <clip> <out_dir> [fps]\n".data(using: .utf8)!)
    exit(2)
}
let clip = URL(fileURLWithPath: args[1])
let outDir = URL(fileURLWithPath: args[2], isDirectory: true)
let fps = args.count > 3 ? Double(args[3]) ?? 12 : 12
try FileManager.default.createDirectory(at: outDir, withIntermediateDirectories: true)

let asset = AVURLAsset(url: clip)
let gen = AVAssetImageGenerator(asset: asset)
gen.appliesPreferredTrackTransform = true
gen.requestedTimeToleranceBefore = .zero
gen.requestedTimeToleranceAfter = .zero

let sem = DispatchSemaphore(value: 0)
var duration = 0.0
Task {
    duration = (try? await asset.load(.duration).seconds) ?? 0
    sem.signal()
}
sem.wait()

var i = 0
var t = 0.0
while t < duration - 1e-3 {
    let time = CMTime(seconds: t, preferredTimescale: 600)
    let image = try gen.copyCGImage(at: time, actualTime: nil)
    let url = outDir.appendingPathComponent(String(format: "f%03d.png", i))
    let dest = CGImageDestinationCreateWithURL(url as CFURL, UTType.png.identifier as CFString, 1, nil)!
    CGImageDestinationAddImage(dest, image, nil)
    CGImageDestinationFinalize(dest)
    i += 1
    t = Double(i) / fps
}
print("\(i) frames, \(String(format: "%.2f", duration)) s")
