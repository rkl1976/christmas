import AppKit
import CoreImage
import Metal

/// One image per screen instead of three animated layers per burning star.
/// The same image is used by the desktop, the camera and the offline preview.
final class FireworkCanvas {
    private static let bloom: CIContext = {
        let options: [CIContextOption: Any] = [.cacheIntermediates: false, .workingColorSpace: NSNull()]
        if let device = MTLCreateSystemDefaultDevice() {
            return CIContext(mtlDevice: device, options: options)
        }
        return CIContext(options: options)
    }()
    private var surface: CGContext?
    private let colours = [C(254, 156, 59), C(255, 213, 132), C(255, 250, 229), C(255, 70, 46), C(62, 126, 255)]

    func image(_ stars: [Spark], bounds: CGRect, scale: F) -> CGImage? {
        guard stars.contains(where: { $0.comet }) else { surface = nil; return nil }
        let k = min(scale, 2560 / bounds.width, 1600 / bounds.height)
        let w = Int(ceil(bounds.width * k)), h = Int(ceil(bounds.height * k))
        if surface?.width != w || surface?.height != h {
            surface = CGContext(data: nil, width: w, height: h, bitsPerComponent: 8, bytesPerRow: 0,
                                space: CGColorSpace(name: CGColorSpace.sRGB)!,
                                bitmapInfo: CGImageAlphaInfo.premultipliedFirst.rawValue | CGBitmapInfo.byteOrder32Little.rawValue)
        }
        guard let g = surface else { return nil }
        g.clear(CGRect(x: 0, y: 0, width: w, height: h))
        g.saveGState()
        g.translateBy(x: 0, y: F(h))
        g.scaleBy(x: k, y: -k)
        g.setBlendMode(.plusLighter)
        g.setLineCap(.round)
        g.setLineJoin(.round)
        for sp in stars where sp.comet {
            let x = sp.x - bounds.minX, y = sp.y - bounds.minY
            let age = sp.max - sp.life
            let tail = min(1.92 * sp.burn, age)
            let terminal = sp.gravity / sp.drag
            let reach = expm1(sp.drag * tail) / sp.drag
            let endX = x - sp.vx * reach
            if max(x, endX) < -16 || min(x, endX) > bounds.width + 16 { continue }
            let pearl = sp.drag > 1.5
            let blue = sp.colour == 4
            var fade = min(1, sp.life / (pearl ? 0.35 : 1.45))
            if blue { fade *= min(1, 0.2 + age * 0.55) }
            let phase = sp.max * 37 + sp.size * 11
            let wind = 3.8 * sp.shellScale * sin(phase + age * 1.5)
            let dt = tail / 12
            var delta = expm1(sp.drag * dt) / sp.drag
            let growth = 1 + delta * sp.drag
            var distance: F = 0
            var last = CGPoint(x: x, y: y)
            // Sample backwards along the exact drag solution. Older particles cool
            // and drift, but the live end remains attached to the star.
            for band in 0..<4 {
                g.beginPath()
                g.move(to: last)
                for j in 1...3 {
                    let i = F(band * 3 + j), f = i / 12
                    distance += delta
                    delta *= growth
                    let drift = wind * f * (1 - f) * (4 + sin(phase + i))
                    last.x = x - sp.vx * distance + drift
                    last.y = y - (sp.vy - terminal) * distance - terminal * dt * i
                    g.addLine(to: last)
                }
                let tint = sp.colour >= 3 || pearl ? sp.colour : (band == 0 ? 2 : band == 3 ? 0 : 1)
                let intensity = 0.86 + 0.14 * sin(phase + (age - F(band) * dt * 3) * 17)
                g.setAlpha(fade * intensity * (1 - F(band) * 0.25))
                g.setStrokeColor(colours[tint])
                g.setLineWidth(max(0.55 / k, sp.size * (0.95 - F(band) * 0.17)))
                g.strokePath()
            }
            let r = sp.size * (0.85 + 0.23 * sin(phase + age * 22))
            g.setFillColor(colours[sp.colour])
            g.setAlpha(fade * 0.22)
            g.fillEllipse(in: CGRect(x: x - 3*r, y: y - 3*r, width: 6*r, height: 6*r))
            g.setFillColor(colours[2])
            g.setAlpha(fade)
            g.fillEllipse(in: CGRect(x: x - r, y: y - r, width: 2*r, height: 2*r))
        }
        g.restoreGState()
        guard let sharp = g.makeImage() else { return nil }
        let source = CIImage(cgImage: sharp)
        let result = source.applyingFilter("CIBloom", parameters: [kCIInputRadiusKey: 7 * k, kCIInputIntensityKey: 1.25])
        return Self.bloom.createCGImage(result, from: source.extent) ?? sharp
    }
}
