// Encode the offscreen test frames using the macOS SDK, without Homebrew.
import AVFoundation
import ImageIO

let dir = URL(fileURLWithPath: CommandLine.arguments[1], isDirectory: true)
let output = URL(fileURLWithPath: CommandLine.arguments[2])
let writer = try AVAssetWriter(outputURL: output, fileType: .mp4)
let input = AVAssetWriterInput(mediaType: .video, outputSettings: [
    AVVideoCodecKey: AVVideoCodecType.h264,
    AVVideoWidthKey: 1920, AVVideoHeightKey: 1080,
    AVVideoCompressionPropertiesKey: [AVVideoAverageBitRateKey: 15_000_000]
])
let adapter = AVAssetWriterInputPixelBufferAdaptor(assetWriterInput: input, sourcePixelBufferAttributes: [
    kCVPixelBufferPixelFormatTypeKey as String: kCVPixelFormatType_32BGRA,
    kCVPixelBufferWidthKey as String: 1920, kCVPixelBufferHeightKey as String: 1080,
    kCVPixelBufferCGImageCompatibilityKey as String: true,
    kCVPixelBufferCGBitmapContextCompatibilityKey as String: true
])
writer.add(input)
guard writer.startWriting() else { fatalError(String(describing: writer.error)) }
writer.startSession(atSourceTime: .zero)
let space = CGColorSpaceCreateDeviceRGB()
let flags = CGBitmapInfo.byteOrder32Little.rawValue | CGImageAlphaInfo.premultipliedFirst.rawValue
for i in 0..<330 {
    autoreleasepool {
        let path = dir.appendingPathComponent(String(format: "%04d.png", i))
        let src = CGImageSourceCreateWithURL(path as CFURL, nil)!
        let image = CGImageSourceCreateImageAtIndex(src, 0, nil)!
        while !input.isReadyForMoreMediaData {
            guard writer.status == .writing else { fatalError(String(describing: writer.error)) }
            Thread.sleep(forTimeInterval: 0.005)
        }
        var pixel: CVPixelBuffer?
        let status = CVPixelBufferPoolCreatePixelBuffer(nil, adapter.pixelBufferPool!, &pixel)
        guard status == kCVReturnSuccess, let buf = pixel else { fatalError("Missing video buffer") }
        CVPixelBufferLockBaseAddress(buf, [])
        let ctx = CGContext(data: CVPixelBufferGetBaseAddress(buf), width: 1920, height: 1080,
                            bitsPerComponent: 8, bytesPerRow: CVPixelBufferGetBytesPerRow(buf),
                            space: space, bitmapInfo: flags)!
        ctx.draw(image, in: CGRect(x: 0, y: 0, width: 1920, height: 1080))
        CVPixelBufferUnlockBaseAddress(buf, [])
        guard adapter.append(buf, withPresentationTime: CMTime(value: Int64(i), timescale: 30))
            else { fatalError(String(describing: writer.error)) }
    }
}
writer.endSession(atSourceTime: CMTime(value: 11, timescale: 1))
input.markAsFinished()
let finished = DispatchSemaphore(value: 0)
writer.finishWriting { finished.signal() }
guard finished.wait(timeout: .now() + 60) == .success, writer.status == .completed
    else { fatalError(String(describing: writer.error)) }
