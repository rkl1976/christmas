import AppKit
import QuartzCore

/// The snowman the children build in the Christmas theme (SnowmanBuild has the story; as `src/LayerSnowman.cs`).
/// This part lets the plow run it down and draws the snowman, the three children and their snowballs on the
/// primary screen.
///
/// The snowman's balls and what it wears are one sprite, redrawn only when something in it has moved. Each child
/// is an image layer like a nisse: its poses are drawn once and kept (`kidFrames`), and the layer is moved,
/// mirrored and lifted. The snowballs are pooled images.
extension ScreenOverlay {
    /// The children's clothes: jacket, trousers, knitted hat, its pompom, mittens, and a scarf (or none).
    static let kidClothes: [(jacket: CGColor, trousers: CGColor, hat: CGColor, pompom: CGColor, mittens: CGColor, scarf: CGColor?)] = [
        (C(205, 50, 45), C(45, 65, 120), C(240, 240, 245), C(205, 40, 45), C(45, 65, 120), C(245, 190, 45)),
        (C(45, 125, 195), C(55, 55, 65), C(245, 185, 40), C(255, 255, 255), C(245, 185, 40), nil),
        (C(90, 170, 100), C(75, 150, 90), C(225, 90, 150), C(255, 255, 255), C(225, 90, 150), nil)]

    /// True where the children build: the primary screen in a theme where they do, with the snowman switched on.
    var buildsSnowman: Bool { isPrimary && cfg.snowman && c.theme.childrenBuild }

    /// Where the children build and play, in this screen's points (only while they do).
    func playZone() -> (left: F, right: F)? {
        guard buildsSnowman, build.playing else { return nil }
        return ((build.siteX - SnowmanBuild.playHalfWidth) * S, (build.siteX + SnowmanBuild.playHalfWidth) * S)
    }

    private func buildGround(_ x: F) -> F {
        groundY - heapAt(max(0, min(W - 1, x))) + 2 * S
    }

    func updateBuild(_ dt: F) {
        let b = build
        let plowHere = plowActive
        for k in b.kids { k.waving = plowHere && abs(k.x * S - plowX) < 170 * S }
        b.update(dt, W / S)
        if b.justFinished { c.snowmanCelebrate(on: self) }
    }

    func hideBuild() {
        if !kidLayer.isHidden { kidLayer.isHidden = true }
        snowballPool.begin(); snowballPool.end()
    }

    // ------------------------------------------------------------------ the snowman
    func renderBuild() {
        let b = build
        let sx = b.siteX * S, gy = buildGround(sx)
        snowmanPos = CGPoint(x: screenBounds.minX + sx, y: screenBounds.minY + gy)

        // The sprite covers just the balls (wherever they have been rolled to) and what the snowman wears. It is
        // redrawn when one of them has moved half a point, turned or grown: a few times a second while a ball
        // is rolled, never while the snowman just stands there.
        var r = CGRect.null
        var key = "\(b.dressed)"
        for ball in b.balls where ball.present {
            let bx = ball.x * S, by = buildGround(bx) - ball.y * S, rr = ball.r
            r = r.union(CGRect(x: bx - (rr + 2) * S, y: by - (rr + 2) * S, width: (2 * rr + 4) * S, height: (2 * rr + 6) * S))
            key += " \(Int(bx * 2)) \(Int(by * 2)) \(Int(rr * S * 4)) \(Int(ball.roll * 12))"
        }
        if b.bottom.present {
            let bx = b.bottom.x * S, rr = b.bottom.r * S
            r = r.union(CGRect(x: bx - rr * 1.1, y: buildGround(bx) - 2 * S, width: rr * 2.2, height: 4 * S))
        }
        if b.dressed > 0 { r = r.union(CGRect(x: sx - 30 * S, y: gy - 72 * S, width: 60 * S, height: 74 * S)); key += " \(Int(gy * 2))" }
        if b.melt > 0 {
            r = CGRect(x:sx - 40*S, y:gy - 76*S, width:80*S, height:90*S)
            key += " melt-\(Int(b.melt * 600))"
        }
        if r.isNull { snowmanSprite.hide(); snowmanKey = "" } else {
            r = r.integral
            key += " \(Int(r.minX)) \(Int(r.minY)) \(Int(r.width)) \(Int(r.height))"
            snowmanSprite.place(r, redraw: key != snowmanKey || snowmanSprite.layer.isHidden)
            snowmanKey = key
        }

        renderKids(b)
        renderSnowballs(b)
    }

    /// The snowman sprite's drawing, in the screen's coordinates.
    func drawBuild(_ g: CGContext) {
        let b = build
        let sx = b.siteX * S, gy = buildGround(sx)
        if b.melt > 0 { drawThaw(g, b, sx, gy); return }
        if b.bottom.present {
            let bx = b.bottom.x * S, r = b.bottom.r * S
            g.fillEllipse(C(60, 80, 110, 50), bx - r * 1.1, buildGround(bx) - 2 * S, r * 2.2, 4 * S)
        }
        for ball in b.balls where ball.present { drawBuildBall(g, ball) }
        if b.dressed > 0 { drawSnowmanDress(g, b.dressed, sx, gy) }
    }

    private func drawThaw(_ g: CGContext, _ b: SnowmanBuild, _ x: F, _ y: F) {
        g.saveGState()
        defer { g.restoreGState() }
        g.translateBy(x: x, y: y)
        g.scaleBy(x: S, y: S)
        let elapsed = Double(b.melt) * 60
        var points = [(F,F)]()
        func ease(_ a: Double, _ b: Double, _ time: Double) -> Double {
            let u = min(1, max(0, (time-a)/(b-a)))
            return u*u*(3-2*u)
        }
        func pick(_ j: Double, _ a: Double, _ b: Double, _ c: Double) -> Double {
            j == 0 ? a : j == 1 ? b : c
        }
        func oval(_ color: CGColor, _ x: Double, _ y: Double, _ rx: Double, _ ry: Double) {
            if rx > 0 && ry > 0 { g.fillEllipse(color, x-rx, y-ry, 2*rx, 2*ry) }
        }

        // All coordinates are relative to the snow line. The three masses lose volume at different rates.
        let t: Double = elapsed
        let wash: Double = ease(51.0,60.0,t)
        let low: Double = 1.0 - ease(6.0,54.0,t)
        let mid: Double = 1.0 - ease(4.0,43.0,t)
        let head: Double = 1.0 - ease(2.0,31.0,t)
        let lean: Double = ease(7.0,21.0,t)
        let fall: Double = ease(19.0,20.2,t)
        let root: Double = -3.0 - 11.0 * low
        let chest: Double = root - 10.0 * low - 11.0 * mid
        let face: Double = chest - 9.0 * mid - 6.0 * head + 2.0 * lean
        let fx: Double = 4.0 * lean + 11.0 * fall
        let fy: Double = face + (-6.0 - face) * fall + 4.0 * wash
        let pool: Double = ease(0.0,40.0,t) * (1.0 - wash)
        let river: Double = 9.0 * wash * wash
        let edge: Double = -5.0 + river

        // Scalloped shoreline, darker contact edge, shallow glints.
        if pool > 0.001 {
            let width: Double = 32.0 * sqrt(pool)
            for indexj in 0..<3 {
                let j: Double = Double(indexj)
                let inset: Double = 1.0 - j * 0.09
                points.removeAll(keepingCapacity: true)
                for indexi in 0..<64 {
                    let i: Double = Double(indexi)
                    let a: Double = i * 0.09817477
                    let ripple: Double = 1.0 + 0.083 * sin(5.0 * a + t * 0.24) + 0.052 * sin(9.0 * a - t * 0.15) + 0.045 * cos(13.0 * a)
                    points.append((width * inset * ripple * cos(a) + wash * 5.0, edge + 4.0 * pool * inset * ripple * sin(a) - j * 0.35))
                }
                g.fillPoly([C(40, 88, 123, 160), C(105, 173, 207, 224), C(174, 220, 233, 208)][Int(j)], points)
            }
            for indexj in 0..<6 {
                let j: Double = Double(indexj)
                let gl: Double = sin(t * 1.6 + j * 2.0)
                oval(C(241, 253, 255, 202), width * (j * 0.29 - 0.8) + wash * 5.0, edge - 1.0 + pool * 1.7 * sin(j * 4.0 + t * 0.7), pool * (1.9 + gl), 0.34)
            }
            for indexj in 0..<3 {
                let j: Double = Double(indexj)
                let slip: Double = ease(47.0 + j * 2.0,56.0 + j * 1.8,t)
                let bead: Double = ease(16.0 + j * 4.0,35.0,t) * (1.0 - slip)
                oval(C(138, 197, 221, 228), (j * 15.0 - 16.0) + 3.0 * slip, -4.0 + 8.0 * slip, bead * 2.0, bead * 0.9)
            }
        }

        // The branches pivot, then drop separately under gravity.
        for indexj in 0..<2 {
            let j: Double = Double(indexj)
            let side: Double = 2.0 * j - 1.0
            let slip: Double = ease(14.0 + j * 6.0,26.0 + j * 6.0,t)
            let detach: Double = ease(28.0 + j * 4.0,29.0 + j * 4.0,t)
            let angle: Double = -0.57 + 1.24 * slip - 0.61 * detach
            let ax: Double = side * (8.0 + 3.0 * slip)
            let ay: Double = chest - 3.0 + (-3.0 - chest) * detach + 7.0 * ease(38.0 + j * 2.0,48.0 + j * 2.0,t)
            let tip: Double = min(-3.0 + 10.0 * detach,ay + 16.0 * sin(angle))
            g.line(C(103, 66, 45, 255), 1.65, ax, ay, ax + side * 14.0 * cos(angle), tip, round: true)
            g.line(C(143, 104, 74, 255), 0.65, ax, ay - 0.4, ax + side * 14.0 * cos(angle), tip - 0.4, round: true)
            g.line(C(103, 66, 45, 255), 1.25, ax + side * 9.0 * cos(angle), (ay + 2.0 * tip)/3.0, ax + side * 12.0 * cos(angle), (ay + 2.0 * tip)/3.0 - 5.0 + 4.0 * slip, round: true)
        }

        // Snow recedes along a rough contour. Highlights stay on the upper left.
        for indexj in 0..<3 {
            let j: Double = Double(indexj)
            let mass: Double = pick(j,low,mid,head)
            let rx: Double = pick(j,14.0,10.0,7.5) * sqrt(mass) + 3.0 * sin(mass * 3.14159)
            let ry: Double = pick(j,14.0,10.0,7.5) * mass
            let cx: Double = pick(j,-2.0 * (1.0 - low),-2.0 * lean,fx)
            let cy: Double = pick(j,root,chest,fy)
            if mass > 0.016 {
                for indexk in 0..<6 {
                    let k: Double = Double(indexk)
                    let h: Double = k * 0.111
                    points.removeAll(keepingCapacity: true)
                    for indexi in 0..<40 {
                        let i: Double = Double(indexi)
                        let a: Double = i * 0.15707963
                        let detail = sin(a * 5.0 + j * 3.0) + 0.6 * cos(a * 9.0 - j) + 0.5 * sin(a * 13.0 + t * 0.25)
                        let noise = 1.0 + (0.014 + 0.07 * (1.0 - mass)) * detail
                        points.append((cx + rx * ((1.0 - h) * noise * cos(a) - h * 0.46), cy + ry * ((1.0 - h) * noise * sin(a) - h * 0.68)))
                    }
                    g.fillPoly([C(131, 158, 194, 255), C(185, 205, 229, 255), C(213, 227, 243, 255), C(227, 237, 248, 255), C(240, 246, 252, 255), C(249, 252, 255, 255)][Int(k)], points)
                }
                for indexk in 0..<13 {
                    let k: Double = Double(indexk)
                    let px: Double = sin(k * 4.44 + j) * 0.7
                    let py: Double = cos(k * 8.39 + j) * 0.57
                    oval(C(120, 155, 181, 60), cx + px * rx, cy + py * ry, mass * (0.39 + 0.23 * sin(k)), mass * 0.42)
                }
            }
        }

        // Coal and carrot fall at different instants. The face never scales with the snow.
        for indexj in 0..<5 {
            let j: Double = Double(indexj)
            let release: Double = pick(min(2.0,j),14.0,15.2,22.0) + j * 0.9
            let drop: Double = ease(release,release + 0.85,t)
            let sx: Double = pick(min(2.0,j),fx + 1.4,fx + 5.4,1.4 - 2.0 * lean)
            let sy: Double = pick(min(2.0,j),fy - 2.0,fy - 2.0,chest - 4.6 + (j - 2.0) * 4.6)
            let dx: Double = (j - 2.0) * 6.0 + 3.0
            let yy: Double = sy + (-4.0 - sy) * drop * drop + 9.0 * ease(41.0 + j,47.0 + j,t)
            oval(C(39, 50, 61, 255), sx + (dx - sx) * drop, yy, 1.13, 1.06)
            oval(C(183, 198, 216, 176), sx + (dx - sx) * drop - 0.34, yy - 0.45, 0.32, 0.25)
        }
        if t < 14.0 {
            for indexj in 0..<4 {
                let j: Double = Double(indexj)
                oval(C(36, 50, 68, 255), fx + 0.5 + j * 1.7, fy + 3.45 + 0.72 * sin(j), 0.6, 0.6)
            }
        }
        let nose: Double = ease(12.0,13.2,t)
        let nx: Double = fx + 3.0 + (14.0 - fx) * nose
        let ny: Double = fy + 0.2 + (-4.2 - fy) * nose * nose + 10.0 * ease(39.0,46.0,t)
        let turn: Double = 1.5 * sin(nose * 3.14159) + 0.12
        points.removeAll(keepingCapacity: true)
        points.append((nx, ny - 1.3))
        points.append((nx + 9.0 * cos(turn), ny + 9.0 * sin(turn)))
        points.append((nx - 0.6, ny + 1.3))
        g.fillPoly(C(235, 118, 35, 255), points)
        g.line(C(255, 189, 88, 255), 0.6, nx, ny - 0.75, nx + 6.0 * cos(turn), ny + 6.0 * sin(turn) - 0.25, round: true)

        // The scarf slides down the torso and folds onto the snow.
        let scarf: Double = ease(17.0,35.0,t)
        let scarfY: Double = chest + 9.0 * mid * (-1.0) + (-6.0 - chest + 9.0 * mid) * scarf + 12.0 * ease(40.0,49.0,t)
        let scarfX: Double = -6.0 - 8.0 * scarf
        g.line(C(170, 33, 49, 255), 3.8, scarfX, scarfY, scarfX + 12.0, scarfY + sin(t * 0.32), round: true)
        g.line(C(223, 48, 60, 255), 3.6, scarfX + 2.0, scarfY, scarfX + 1.0 - 8.0 * scarf, scarfY + 10.0 * (1.0 - scarf), round: true)
        for indexj in 0..<2 {
            let j: Double = Double(indexj)
            g.line(C(252, 242, 222, 255), 0.9, scarfX - 6.0 * scarf, scarfY + (5.0 + j * 2.0) * (1.0 - scarf), scarfX + 3.0 - 9.0 * scarf, scarfY + (5.0 + j * 2.0) * (1.0 - scarf) - 3.0 * scarf, round: true)
        }

        // A rigid knitted cap tips off the melting crown, bounces and settles on the left.
        let hat: Double = ease(9.0,11.0,t)
        let bounce: Double = ease(11.0,12.0,t)
        let tilt: Double = -0.33 * ease(1.0,9.0,t) - 1.96 * hat + 0.2 * sin(bounce * 3.14159)
        let hx: Double = fx * (1.0 - hat) - 20.0 * hat
        let hy: Double = face - 7.0 * head + (-9.0 - face + 7.0 * head) * hat * hat - 3.0 * sin(bounce * 3.14159) + 17.0 * ease(38.0,51.0,t)
        let u: Double = cos(tilt)
        let v: Double = sin(tilt)
        points.removeAll(keepingCapacity: true)
        for indexi in 0..<21 {
            let i: Double = Double(indexi)
            let a: Double = i * 0.15707963
            points.append((hx + 7.0 * cos(a) * u + 7.0 * sin(a) * v, hy + 7.0 * cos(a) * v - 7.0 * sin(a) * u))
        }
        g.fillPoly(C(39, 135, 73, 255), points)
        for indexj in 0..<6 {
            let j: Double = Double(indexj)
            let rib: Double = (j - 2.5) * 2.0
            g.line(C(92, 177, 112, 184), 0.58, hx + rib * u, hy + rib * v, hx + rib * 0.6 * u + 5.0 * v, hy + rib * 0.6 * v - 5.0 * u, round: true)
        }
        g.line(C(23, 100, 60, 255), 2.8, hx - 6.5 * u, hy - 6.5 * v, hx + 6.5 * u, hy + 6.5 * v, round: true)
        oval(C(246, 250, 255, 255), hx + 7.6 * v, hy - 7.6 * u, 2.35, 2.35)

        // A bead grows at the shaded edge, then accelerates toward the pool.
        if t < 37.0 {
            let phase: Double = t * 0.7 - floor(t * 0.7)
            let dy: Double = chest + 3.0
            let slide: Double = ease(0.69,1.0,phase)
            let dx: Double = -10.0 * sqrt(mid) - 2.0 * lean
            oval(C(121, 191, 227, 221), dx, dy + (-4.0 - dy) * slide * slide, 0.3 + phase * 0.8, 0.4 + phase)
        }
    }

    private func drawBuildBall(_ g: CGContext, _ ball: SnowmanBuild.Ball) {
        let bx = ball.x * S, by = buildGround(bx) - ball.y * S, r = ball.r
        g.saveGState()
        g.translateBy(x: bx, y: by)
        g.scaleBy(x: S, y: S)
        let rc = CGRect(x: -r, y: -r, width: 2 * r, height: 2 * r)
        let p = CGPath(ellipseIn: rc, transform: nil)
        g.fillGradient(p, C(255, 255, 255), C(200, 216, 238), from: CGPoint(x: rc.minX + r * 0.4, y: rc.minY), to: CGPoint(x: rc.maxX - r * 0.4, y: rc.maxY))
        g.stroke(C(140, 165, 200, 70), 1, p)
        // two lumps in the snow turn with the ball, so it can be seen rolling
        let lump = C(150, 170, 200, 70)
        for i in 0..<2 {
            let a = ball.roll + F(i) * 2.6
            let lr = r * (i == 0 ? 0.55 : 0.35), d = max(0.8, r * 0.12)
            g.fillEllipse(lump, cos(a) * lr - d, sin(a) * lr - d, 2 * d, 2 * d)
        }
        g.restoreGState()
    }

    /// What the children put on the finished stack, in order. The snowman looks to the right.
    private func drawSnowmanDress(_ g: CGContext, _ n: Int, _ sx: F, _ gy: F) {
        g.saveGState()
        g.translateBy(x: sx, y: gy)
        g.scaleBy(x: S, y: S)
        let my = -SnowmanBuild.middleY, hy = -SnowmanBuild.headY
        let coal = C(35, 35, 40)
        if n >= 4 {
            let wood = C(110, 70, 35)
            g.line(wood, 1.6, -8, my - 3, -21, my - 12, round: true)
            g.line(wood, 1.6, -17, my - 9.5, -18, my - 15, round: true)
            g.line(wood, 1.6, 8, my - 3, 21, my - 10, round: true)
            g.line(wood, 1.6, 17, my - 7.5, 20, my - 13, round: true)
        }
        if n >= 1 {
            g.fillEllipse(coal, 0.3, hy - 3.2, 2.2, 2.2)
            g.fillEllipse(coal, 4.3, hy - 3.2, 2.2, 2.2)
        }
        if n >= 2 { g.fillPoly(C(240, 130, 30), [(3, hy - 0.8), (12, hy + 0.2), (3, hy + 1.2)]) }
        if n >= 3 { for i in 0..<3 { g.fillEllipse(coal, 0.2, my - 5.8 + F(i) * 4.6, 2.4, 2.4) } }
        if n >= 5 {
            for i in 0..<4 {
                let x = 0.5 + F(i) * 1.7, y = hy + 3.6 + 0.5 * (1 - abs(F(i) - 1.5) / 1.5)
                g.fillEllipse(coal, x - 0.6, y - 0.6, 1.2, 1.2)
            }
        }
        if n >= 6 {
            let ny = hy + SnowmanBuild.headR - 1.5
            let scarf = C(200, 30, 40)
            g.fillRect(scarf, -7.5, ny, 15, 3.4)
            g.fillPoly(scarf, [(-5, ny + 2), (-1.5, ny + 2), (-2.5, ny + 11), (-6.5, ny + 10.5)])
            g.line(C(255, 255, 255), 1, -5.5, ny + 6, -2, ny + 6)
            g.line(C(255, 255, 255), 1, -6, ny + 8.5, -2.3, ny + 8.5)
        }
        if n >= 7 {
            // a green knitted hat with a pompom
            let top = hy - SnowmanBuild.headR
            g.fillDome(C(40, 140, 70), 0, top + 0.8, 6.8)
            g.fillRect(C(25, 105, 50), -7.3, top - 0.2, 14.6, 2.8)
            g.fillEllipse(C(255, 255, 255), -2.4, top - 8.4, 4.8, 4.8)
        }
        g.restoreGState()
    }

    // ------------------------------------------------------------------ the children
    /// Frames per cycle of each pose: the legs when walking or pushing, the arm when waving or patting snow, the
    /// arms when jumping, and the throw (winding up, then four steps of the swing). The rest stand still.
    private static func kidFrameCount(_ pose: SnowmanBuild.Pose) -> Int {
        switch pose {
        case .walk, .push: return 16
        case .wave, .pat, .jump: return 8
        case .throwing: return 5
        case .stand, .lift, .sad: return 1
        }
    }

    private static func kidFrame(_ k: SnowmanBuild.Kid) -> Int {
        func cycle(_ phase: F, _ n: Int) -> Int { Int((phase / (2 * .pi)).truncatingRemainder(dividingBy: 1) * F(n)) % n }
        switch k.pose {
        case .walk, .push: return cycle(k.walkPhase, 16)
        case .wave: return cycle(k.t * 11, 8)
        case .pat: return cycle(k.t * 9, 8)
        case .jump: return cycle(k.t * 6, 8)
        case .throwing: return k.throwT < 0.3 ? 0 : min(4, 1 + Int((k.throwT - 0.3) / 0.15 * 4))
        case .stand, .lift, .sad: return 0
        }
    }

    // A child's picture: 48 × 64 units with the feet at (24, 58), which leaves room for the pompom, the lifted
    // arms and the lean into a ball.
    private static let kidBox = CGSize(width: 48, height: 64), kidFeet = CGPoint(x: 24, y: 58)

    private func renderKids(_ b: SnowmanBuild) {
        if kidLayers.isEmpty {
            for _ in b.kids {
                let l = CALayer()
                l.actions = ["position": NSNull(), "bounds": NSNull(), "contents": NSNull(), "transform": NSNull(), "hidden": NSNull()]
                kidLayer.addSublayer(l)
                kidLayers.append(l)
            }
        }
        if kidLayer.isHidden { kidLayer.isHidden = false }
        for (i, k) in b.kids.enumerated() {
            let ks = S * k.size
            let x = k.x * S, gy = buildGround(x) - k.lift * S
            let frame = Self.kidFrame(k)
            let key = k.look * 10_000 + k.pose.rawValue * 100 + frame
            let img = kidFrames[key] ?? renderKidFrame(k, frame, key)
            let l = kidLayers[i]
            if l.contents == nil || (l.contents as! CGImage) !== img { l.contents = img }
            l.bounds = CGRect(x: 0, y: 0, width: Self.kidBox.width * ks, height: Self.kidBox.height * ks)
            l.position = CGPoint(x: x, y: H - (gy - (Self.kidFeet.y - Self.kidBox.height / 2) * ks))
            l.setAffineTransform(CGAffineTransform(scaleX: k.dir < 0 ? -1 : 1, y: 1))
        }
    }

    private func renderKidFrame(_ k: SnowmanBuild.Kid, _ frame: Int, _ key: Int) -> CGImage {
        let ks = S * k.size
        let img = renderImage(width: Self.kidBox.width * ks, height: Self.kidBox.height * ks, scale: backingScale) { g in
            g.scaleBy(x: ks, y: ks)
            g.translateBy(x: Self.kidFeet.x, y: Self.kidFeet.y)
            drawKid(g, k.look, k.pose, frame)
        }!
        kidFrames[key] = img
        return img
    }

    /// One child in one pose, facing right with the feet at (0, 0); y up is negative. (The Windows version also
    /// draws a shadow under each child. It lies below the top of the snow pile, which is drawn over it, so it is
    /// never seen and is left out here.)
    private func drawKid(_ g: CGContext, _ look: Int, _ pose: SnowmanBuild.Pose, _ frame: Int) {
        let clothes = Self.kidClothes[look]
        let phase = F(frame) / F(Self.kidFrameCount(pose)) * 2 * .pi
        let walking = pose == .walk || pose == .push
        let legA: F = walking ? sin(phase) * 0.5 : 0
        let bob: F = pose == .walk ? -abs(sin(phase)) * 1.2 : 0
        let squat = pose == .pat
        if pose == .push { g.rotate(by: 12 * .pi / 180) }   // leaning into the ball

        let boot = C(50, 40, 35)
        func leg(_ hx: F, _ hy: F, _ a: F) {
            let fx = hx + sin(a) * 11, fy = hy + cos(a) * 11
            g.line(clothes.trousers, 5, hx, hy, fx, fy, round: true)
            g.fillEllipse(boot, fx - 3, fy - 2, 8, 4.5)
        }
        if squat {
            // knees forward, bottom down
            g.line(clothes.trousers, 5, -2, -8, 4, -9, round: true)
            g.line(clothes.trousers, 5, 4, -9, 3, -1.5, round: true)
            g.fillEllipse(boot, 1, -3, 8, 4.5)
            g.line(clothes.trousers, 5, 1, -8, -1, -1.5, round: true)
            g.fillEllipse(boot, -3, -3, 8, 4.5)
        } else {
            leg(-1.8, -14 + bob, legA)
            leg(1.8, -14 + bob, -legA)
        }

        g.translateBy(x: 0, y: squat ? 7 : bob)
        let back: F, front: F
        switch pose {
        case .wave: back = 0.15; front = 2.5 + sin(phase) * 0.45
        case .push: back = 1.45; front = 1.6
        case .lift: back = 2.55; front = 2.7
        case .pat: back = 1.1; front = 1.3 + sin(phase) * 0.3
        case .jump: back = 2.7 + sin(phase) * 0.2; front = 2.85 - sin(phase) * 0.2
        case .throwing: back = 0.6; front = -2.4 + F(frame) / 4 * 4.1   // wound up behind the head, then the swing
        case .sad: back = 0.05; front = 0.05
        case .walk: back = -legA * 0.9; front = legA * 0.9
        case .stand: back = 0.2; front = 0.1
        }

        func arm(_ sx: F, _ sy: F, _ a: F) {
            let hx = sx + sin(a) * 9, hy = sy + cos(a) * 9
            g.line(clothes.jacket, 4.2, sx, sy, hx, hy, round: true)
            g.fillEllipse(clothes.mittens, hx - 2.4, hy - 2.4, 4.8, 4.8)
        }
        arm(-1, -25, back)
        g.fillEllipse(clothes.jacket, -8.5, -31, 17, 18)
        g.line(C(0, 0, 0, 90), 0.8, 4.5, -29, 5, -15)

        g.fillEllipse(Self.skin, -5.5, -42, 11, 11)
        g.fillEllipse(C(240, 140, 140, 150), 1.2, -35.5, 3, 2.4)
        let eye = C(45, 40, 40)
        if pose == .sad { g.fillRect(eye, 2.2, -37, 2, 0.8) } else { g.fillEllipse(eye, 2.4, -37.6, 1.6, 1.6) }
        if let scarf = clothes.scarf {
            g.fillRect(scarf, -5, -32, 10, 3)
            g.fillPoly(scarf, [(-5, -31), (-2.5, -31), (-5.5, -23), (-8, -24)])
        }

        g.fillDome(clothes.hat, 0, -41.5, 6)
        g.fillRect(clothes.hat, -6.3, -42, 12.6, 3)
        g.line(C(0, 0, 0, 50), 0.7, -6.3, -40.5, 6.3, -40.5)
        g.fillEllipse(clothes.pompom, -2.2, -50, 4.4, 4.4)
        arm(1, -25, front)
    }

    // ------------------------------------------------------------------ snowballs
    private func renderSnowballs(_ b: SnowmanBuild) {
        snowballPool.begin()
        for s in b.snowballs {
            let x = s.x * S, y = buildGround(x) - s.y * S
            if s.life < 0 {
                let r = 1.9 * S
                snowballPool.add(images.snowball, x: x, y: y, w: 2 * r, h: 2 * r, opacity: 1)
            } else {
                // it bursts into a little puff
                let spread = (0.5 - s.life) * 18 * S, d = 1.1 * S
                for i in 0..<6 {
                    let a = F(i) * .pi / 3 + 0.4
                    snowballPool.add(images.chunk, x: x + cos(a) * spread, y: y - abs(sin(a)) * spread, w: 2 * d, h: 2 * d, opacity: 250.0 / 255)
                }
            }
        }
        snowballPool.end()
    }

    // ------------------------------------------------------------------ the walkers and the play zone
    /// A puff of sparkles where a nisse vanishes or reappears by magic.
    func magicPuff(_ n: Nisse) {
        let sc = S * n.size
        let gy = groundY - heapAt(max(0, min(W - 1, n.x))) + 2 * S
        for i in 0..<26 {
            let sp = Spark()
            sp.x = screenBounds.minX + n.x + (R() - 0.5) * 36 * sc
            sp.y = screenBounds.minY + gy - R() * 60 * sc
            sp.vx = (R() - 0.5) * 50 * S
            sp.vy = -(15 + R() * 45) * S
            sp.max = 0.8 + R() * 0.8; sp.life = sp.max
            sp.size = (1.5 + R() * 2.5) * S
            sp.gold = R() < 0.5
            sp.star = i % 4 == 0
            c.sparks.append(sp)
        }
    }
}

extension CGContext {
    /// The upper half of a disc: a knitted hat's dome (GDI+ FillPie from 180° over 180°).
    func fillDome(_ c: CGColor, _ cx: F, _ cy: F, _ r: F) {
        setFillColor(c)
        beginPath()
        move(to: CGPoint(x: cx - r, y: cy))
        addArc(center: CGPoint(x: cx, y: cy), radius: r, startAngle: .pi, endAngle: 2 * .pi, clockwise: false)
        closePath()
        fillPath()
    }
}
