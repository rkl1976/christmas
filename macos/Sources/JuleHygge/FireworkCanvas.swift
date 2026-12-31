import AppKit
import CoreImage
import Metal

struct FireCloud {
    let x, y, scale: F
    let born: Double
    let phase: F = R() * 2 * F.pi
}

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

    // Cache the light falloff once, including a tight white centre.
    private static let halo: CGImage = {
        let space = CGColorSpaceCreateDeviceRGB()
        let ctx = CGContext(data: nil, width: 128, height: 128, bitsPerComponent: 8, bytesPerRow: 0,
                            space: space, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
        let stops = [C(255,255,247), C(255,240,191,215), C(255,188,89,80), C(255,155,60,0)]
        let gradient = CGGradient(colorsSpace: space, colors: stops as CFArray, locations: [0, 0.12, 0.32, 1])!
        let mid = CGPoint(x: 64, y: 64)
        ctx.drawRadialGradient(gradient, startCenter: mid, startRadius: 0, endCenter: mid, endRadius: 64, options: [])
        return ctx.makeImage()!
    }()

    private var gpu: FireworkGPU?
    private var unavailable = false
    private var context: CGContext?
    private var points = [CGPoint]()

    private func glow(_ x: F, _ y: F, _ radius: F, _ alpha: F) {
        let p = CGPoint(x: x, y: y)
        if let gpu { gpu.add(p, p, radius, 2, alpha, halo: true) }
        else if let g = context {
            g.setAlpha(alpha)
            g.draw(Self.halo, in: CGRect(x: x-radius, y: y-radius, width: 2*radius, height: 2*radius))
        }
    }

    private func dot(_ x: F, _ y: F, _ radius: F, _ tint: Int, _ alpha: F) {
        let p = CGPoint(x: x, y: y)
        if let gpu { gpu.add(p, p, radius, tint, alpha) }
        else if let g = context {
            g.setAlpha(alpha)
            g.setFillColor(colours[tint])
            g.fillEllipse(in: CGRect(x: x-radius, y: y-radius, width: 2*radius, height: 2*radius))
        }
    }

    private func stroke(_ width: F, _ tint: Int, _ alpha: F) {
        if let gpu {
            for i in 1..<points.count { gpu.add(points[i-1], points[i], width/2, tint, alpha) }
        } else if let g = context {
            g.setAlpha(alpha)
            g.setStrokeColor(colours[tint])
            g.setLineWidth(width)
            g.addLines(between: points)
            g.strokePath()
        }
        points.removeAll(keepingCapacity: true)
    }

    func render(_ parent: CALayer, live: Bool, stars: [Spark], rockets: [Rocket], clouds: [FireCloud],
                time: Double, bounds: CGRect, scale: F) {
        guard !clouds.isEmpty || rockets.contains(where: { $0.grand }) ||
              stars.contains(where: { $0.comet || $0.exhaust }) else {
            parent.isHidden = true
            parent.contents = nil
            gpu?.layer.removeFromSuperlayer()
            gpu = nil
            surface = nil
            return
        }
        parent.isHidden = false
        if live && !unavailable {
            if gpu == nil { gpu = FireworkGPU() }
            if let gpu {
                draw(stars, rockets, clouds, time, bounds, scale)
                if gpu.present(parent, scale) { parent.contents = nil; return }
            }
            unavailable = true
        }
        gpu?.layer.removeFromSuperlayer()
        gpu = nil
        parent.contents = image(stars, rockets: rockets, clouds: clouds, time: time, bounds: bounds, scale: scale)
    }

    private func drawClouds(_ clouds: [FireCloud], _ time: Double, _ bounds: CGRect) {
        for p in clouds {
            let age = F(time - p.born)
            let x = p.x - bounds.minX, y = p.y - bounds.minY
            let size = (64 + age * 67) * p.scale
            guard bounds.insetBy(dx: -size * 2, dy: -size * 2).contains(CGPoint(x: p.x, y: p.y)) else { continue }
            var light: F = 0
            for other in clouds where time - other.born < 0.85 {
                let d = hypot(p.x - other.x, p.y - other.y) / (320 * p.scale)
                light += exp(-4.2 * F(time - other.born)) / (1 + d * d)
            }
            // Keep the eddies attached to the rising cloud. Later shells briefly relight them.
            let opacity = (1 - age / 4.4) * (0.046 + 0.16 * min(1, light))
            for i in 0..<13 {
                let angle = p.phase + F(i) * 2.4 + age * 0.11
                let offset = size * (0.18 + F(i % 5) * 0.14)
                let cx = x + cos(angle) * offset + age * 23 * p.scale
                let cy = y + sin(angle) * offset * 0.7 - age * 19 * p.scale
                glow(cx, cy, size * (0.53 + 0.19 * cos(angle * 3)), opacity)
            }
            if age < 0.72 {
                glow(x, y, (98 + 190 * age) * p.scale, exp(-5.4 * age))
                glow(x, y, 34 * p.scale, exp(-7 * age))
            }
        }
    }

    private func image(_ stars: [Spark], rockets: [Rocket], clouds: [FireCloud], time: Double,
               bounds: CGRect, scale: F) -> CGImage? {
        guard !clouds.isEmpty || rockets.contains(where: { $0.grand }) ||
              stars.contains(where: { $0.comet || $0.exhaust }) else { surface = nil; return nil }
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
        context = g
        draw(stars, rockets, clouds, time, bounds, k)
        context = nil
        g.restoreGState()
        guard let sharp = g.makeImage() else { return nil }
        let source = CIImage(cgImage: sharp)
        let result = source.applyingFilter("CIBloom", parameters: [kCIInputRadiusKey: 8 * k, kCIInputIntensityKey: 1.55])
        return Self.bloom.createCGImage(result, from: source.extent) ?? sharp
    }

    private func draw(_ stars: [Spark], _ rockets: [Rocket], _ clouds: [FireCloud],
                      _ time: Double, _ bounds: CGRect, _ k: F) {
        drawClouds(clouds, time, bounds)
        for sp in stars where sp.exhaust {
            let x = sp.x - bounds.minX, y = sp.y - bounds.minY
            if x < -20 || x > bounds.width + 20 { continue }
            let remaining = sp.life / sp.max
            let energy = remaining * (0.76 + 0.24 * sin(43 * sp.life + 19 * sp.size))
            glow(x, y, 3.8 * sp.size, energy)
            dot(x, y, sp.size * (0.29 + 0.39 * remaining), remaining > 0.75 ? 2 : 0, energy)
        }
        for r in rockets where r.grand && r.elapsed > 0 {
            let x = r.x - bounds.minX, y = r.y - bounds.minY
            let length = min(r.elapsed, 0.095) * r.ascentRate
            let dx = r.vx * length, dy = r.vy * length
            for i in 0..<5 {
                let f = F(i) / 5
                points.append(CGPoint(x: x - dx * f, y: y - dy * f))
                points.append(CGPoint(x: x - dx * (f + 0.2), y: y - dy * (f + 0.2)))
                stroke((3.1 - 2.2 * f) * r.scale, i == 0 ? 2 : 1, 1 - f)
            }
            glow(x, y, 24 * r.scale, 0.88)
            glow(x, y, 9 * r.scale, 1)
        }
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
                points.append(last)
                for j in 1...3 {
                    let i = F(band * 3 + j), f = i / 12
                    distance += delta
                    delta *= growth
                    let drift = wind * f * (1 - f) * (4 + sin(phase + i))
                    last.x = x - sp.vx * distance + drift
                    last.y = y - (sp.vy - terminal) * distance - terminal * dt * i
                    points.append(last)
                }
                let tint = sp.colour >= 3 || pearl ? sp.colour : (band == 0 ? 2 : band == 3 ? 0 : 1)
                let intensity = 0.91 + 0.09 * sin(phase + (age - F(band) * dt * 3) * 17)
                stroke(max(0.67 / k, sp.size * (1.19 - F(band) * 0.21)), tint,
                       fade * intensity * (1 - F(band) * 0.205))
                if band == 1 && !blue && !pearl {
                    let flash = sin(phase * 7 + age * 23)
                    if flash > 0.42 {
                        glow(last.x, last.y, 6 * sp.size, fade * flash)
                    }
                }
            }
            let r = sp.size * (0.85 + 0.23 * sin(phase + age * 22))
            dot(x, y, 3*r, sp.colour, fade * 0.22)
            dot(x, y, r, 2, fade)
        }
    }
}
