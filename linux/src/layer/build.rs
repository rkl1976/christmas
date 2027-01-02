//! The snowman the children build in the Christmas theme (`snowman_build.rs` has the story), on the primary
//! screen: the balls, what the snowman wears, the three children and their snowballs, and the chunks of snow when
//! the plow runs it down. Ported from `src/LayerSnowman.cs`.
//!
//! Windows draws these before the snow pile, which then covers their feet. Here the pile is a cached image drawn
//! first (`ground.rs`), so they are drawn after it and cut off along the pile's top instead, which looks the
//! same. (The shadows Windows draws under the bottom ball and the children lie below that line and are never
//! seen, so they are left out.) Everything is drawn again each frame and registered with `mark()`, as the elves
//! are.

use std::f64::consts::PI;

use cairo::{Context, LineCap};

use super::draw::*;
use super::{heap_at, snowman, Layer, SceneState, HEAP_STEP};
use crate::snowman_build::{Ball, Kid, Pose, HEAD_R, HEAD_Y, MIDDLE_Y, PLAY_HALF_WIDTH};

/// A child's clothes: jacket, trousers, knitted hat, its pompom, mittens, and a scarf (or none).
struct Clothes {
    jacket: Argb,
    trousers: Argb,
    hat: Argb,
    pompom: Argb,
    mittens: Argb,
    scarf: Option<Argb>,
}

static KID_CLOTHES: [Clothes; 3] = [
    Clothes {
        jacket: rgb(205, 50, 45),
        trousers: rgb(45, 65, 120),
        hat: rgb(240, 240, 245),
        pompom: rgb(205, 40, 45),
        mittens: rgb(45, 65, 120),
        scarf: Some(rgb(245, 190, 45)),
    },
    Clothes {
        jacket: rgb(45, 125, 195),
        trousers: rgb(55, 55, 65),
        hat: rgb(245, 185, 40),
        pompom: WHITE,
        mittens: rgb(245, 185, 40),
        scarf: None,
    },
    Clothes {
        jacket: rgb(90, 170, 100),
        trousers: rgb(75, 150, 90),
        hat: rgb(225, 90, 150),
        pompom: WHITE,
        mittens: rgb(225, 90, 150),
        scarf: None,
    },
];

impl Layer {
    /// Where the children build and play, in this screen's pixels (only on the primary screen, while they do).
    pub(super) fn play_zone(&self, st: &SceneState) -> Option<(f32, f32)> {
        let b = st.build.filter(|b| self.primary && b.playing())?;
        Some(((b.site_x - PLAY_HALF_WIDTH) * self.s, (b.site_x + PLAY_HALF_WIDTH) * self.s))
    }

    fn build_ground(&self, x: f32) -> f32 {
        self.ground_y - heap_at(&self.heap, x.clamp(0.0, self.w as f32 - 1.0)) + 2.0 * self.s
    }

    pub(super) fn draw_build(&mut self, st: &SceneState) {
        let Some(b) = st.build.filter(|_| self.primary) else { return };
        let s = self.s;
        let sx = b.site_x * s;
        let gy = self.build_ground(sx);
        self.snowman_pos = Some((self.rect.x as f32 + sx, self.rect.y as f32 + gy));

        // what is drawn this frame, as boxes: registered with mark(), and their span is what the clip covers
        let mut boxes: Vec<(f32, f32, f32, f32)> = Vec::new();
        for ball in b.balls.iter().filter(|ball| ball.present) {
            let bx = ball.x * s;
            let by = self.build_ground(bx) - ball.y * s;
            let r = ball.r;
            boxes.push((bx - (r + 2.0) * s, by - (r + 2.0) * s, (2.0 * r + 4.0) * s, (2.0 * r + 6.0) * s));
        }
        if b.melt() > 0.0 {
            boxes.push((sx - 40.0*s, gy - 76.0*s, 80.0*s, 90.0*s));
        } else if b.dressed > 0 {
            boxes.push((sx - 30.0 * s, gy - 74.0 * s, 60.0 * s, 78.0 * s));
        }
        for k in &b.kids {
            let ks = s * k.size;
            let x = k.x * s;
            let ground = self.build_ground(x);
            let top = ground - k.lift * s - 60.0 * ks;
            boxes.push((x - 24.0 * ks, top, 48.0 * ks, ground + 6.0 * ks - top));
        }
        for sb in &b.snowballs {
            let x = sb.x * s;
            let y = self.build_ground(x) - sb.y * s;
            let reach = 14.0 * s;
            boxes.push((x - reach, y - reach, 2.0 * reach, 2.0 * reach));
        }
        if boxes.is_empty() {
            return;
        }
        let (mut x0, mut x1) = (f32::MAX, f32::MIN);
        for &(x, y, w, h) in &boxes {
            self.mark(x, y, w, h);
            x0 = x0.min(x);
            x1 = x1.max(x + w);
        }
        let (x0, x1) = (x0.max(0.0) - 4.0, x1.min(self.w as f32) + 4.0);

        let cr = &self.canvas.cr;
        cr.save().ok();
        // Everything stands in the snow: cut off along the pile's top (just above it, so its outline stays), and
        // at the ground line when there is no pile.
        let keep = 0.75 * s;
        let i0 = (x0.max(0.0) / HEAP_STEP as f32) as usize;
        let i1 = ((x1.max(0.0) / HEAP_STEP as f32) as usize + 1).min(self.heap.len() - 1);
        cr.new_path();
        cr.move_to(x0 as f64, -10.0);
        cr.line_to(x1 as f64, -10.0);
        cr.line_to(x1 as f64, (self.ground_y - self.heap[i1] - keep) as f64);
        for i in (i0.min(i1)..=i1).rev() {
            cr.line_to((i * HEAP_STEP) as f64, (self.ground_y - self.heap[i] - keep) as f64);
        }
        cr.line_to(x0 as f64, (self.ground_y - self.heap[i0.min(i1)] - keep) as f64);
        cr.close_path();
        cr.clip();

        if b.melt() > 0.0 {
            draw_thaw(cr, b, sx as f64, gy as f64, s as f64);
        } else {
            for ball in b.balls.iter().filter(|ball| ball.present) {
                let bx = ball.x * s;
                build_ball(cr, ball, bx as f64, (self.build_ground(bx) - ball.y * s) as f64, s as f64);
            }
            if b.dressed > 0 {
                snowman_dress(cr, b.dressed, sx as f64, gy as f64, s as f64);
            }
        }
        for k in &b.kids {
            let x = k.x * s;
            kid(cr, k, x as f64, (self.build_ground(x) - k.lift * s) as f64, (s * k.size) as f64);
        }
        for sb in &b.snowballs {
            let x = sb.x * s;
            let (x, y, s) = (x as f64, (self.build_ground(x) - sb.y * s) as f64, s as f64);
            if sb.life < 0.0 {
                let r = 1.9 * s;
                fill_ellipse(cr, (250, 250, 252, 255), x - r, y - r, 2.0 * r, 2.0 * r);
                draw_ellipse(cr, (110, 150, 175, 205), 0.8, x - r, y - r, 2.0 * r, 2.0 * r);
            } else {
                // it bursts into a little puff
                let (spread, d) = ((0.5 - sb.life as f64) * 18.0 * s, 1.1 * s);
                for i in 0..6 {
                    let a = i as f64 * PI / 3.0 + 0.4;
                    fill_ellipse(
                        cr,
                        (250, 250, 252, 255),
                        x + a.cos() * spread - d,
                        y - a.sin().abs() * spread - d,
                        2.0 * d,
                        2.0 * d,
                    );
                }
            }
        }
        cr.restore().ok();
    }
}

/// One of the snowman's balls where it is now, with two lumps in the snow that turn with it, so it can be seen
/// rolling.
fn draw_thaw(cr: &Context, b: &crate::snowman_build::SnowmanBuild, x: f64, y: f64, s: f64) {
    let saved = cr.matrix();
    cr.translate(x, y);
    cr.scale(s, s);
    let elapsed = b.melt() as f64 * 60.0;
    let mut points = Vec::with_capacity(64);
    let ease = |a:f64,b:f64,time:f64| {
        let u = ((time-a)/(b-a)).clamp(0.0,1.0);
        u*u*(3.0-2.0*u)
    };
    let pick = |j:f64,a:f64,b:f64,c:f64| if j == 0.0 { a } else if j == 1.0 { b } else { c };
    let oval = |color:Argb,x:f64,y:f64,rx:f64,ry:f64| {
        if rx > 0.0 && ry > 0.0 { fill_ellipse(cr,color,x-rx,y-ry,2.0*rx,2.0*ry); }
    };

    // All coordinates are relative to the snow line. The three masses lose volume at different rates.
    let t: f64 = elapsed;
    let wash: f64 = ease(51.0,60.0,t);
    let low: f64 = 1.0 - ease(6.0,54.0,t);
    let mid: f64 = 1.0 - ease(4.0,43.0,t);
    let head: f64 = 1.0 - ease(2.0,31.0,t);
    let lean: f64 = ease(7.0,21.0,t);
    let fall: f64 = ease(19.0,20.2,t);
    let root: f64 = -3.0 - 11.0 * low;
    let chest: f64 = root - 10.0 * low - 11.0 * mid;
    let face: f64 = chest - 9.0 * mid - 6.0 * head + 2.0 * lean;
    let fx: f64 = 4.0 * lean + 11.0 * fall;
    let fy: f64 = face + (-6.0 - face) * fall + 4.0 * wash;
    let pool: f64 = ease(0.0,40.0,t) * (1.0 - wash);
    let river: f64 = 9.0 * wash * wash;
    let edge: f64 = -5.0 + river;

    // Scalloped shoreline, darker contact edge, shallow glints.
    if pool > 0.001 {
        let width: f64 = 32.0 * f64::sqrt(pool);
        for index_j in 0..3 {
            let j: f64 = index_j as f64;
            let inset: f64 = 1.0 - j * 0.09;
            points.clear();
            for index_i in 0..64 {
                let i: f64 = index_i as f64;
                let a: f64 = i * 0.09817477;
                let ripple: f64 = 1.0 + 0.083 * f64::sin(5.0 * a + t * 0.24) + 0.052 * f64::sin(9.0 * a - t * 0.15) + 0.045 * f64::cos(13.0 * a);
                points.push((width * inset * ripple * f64::cos(a) + wash * 5.0, edge + 4.0 * pool * inset * ripple * f64::sin(a) - j * 0.35));
            }
            fill_polygon(cr, [(160, 40, 88, 123), (224, 105, 173, 207), (208, 174, 220, 233)][j as usize], &points);
        }
        for index_j in 0..6 {
            let j: f64 = index_j as f64;
            let gl: f64 = f64::sin(t * 1.6 + j * 2.0);
            oval((202, 241, 253, 255), width * (j * 0.29 - 0.8) + wash * 5.0, edge - 1.0 + pool * 1.7 * f64::sin(j * 4.0 + t * 0.7), pool * (1.9 + gl), 0.34);
        }
        for index_j in 0..3 {
            let j: f64 = index_j as f64;
            let slip: f64 = ease(47.0 + j * 2.0,56.0 + j * 1.8,t);
            let bead: f64 = ease(16.0 + j * 4.0,35.0,t) * (1.0 - slip);
            oval((228, 138, 197, 221), (j * 15.0 - 16.0) + 3.0 * slip, -4.0 + 8.0 * slip, bead * 2.0, bead * 0.9);
        }
    }

    // The branches pivot, then drop separately under gravity.
    for index_j in 0..2 {
        let j: f64 = index_j as f64;
        let side: f64 = 2.0 * j - 1.0;
        let slip: f64 = ease(14.0 + j * 6.0,26.0 + j * 6.0,t);
        let detach: f64 = ease(28.0 + j * 4.0,29.0 + j * 4.0,t);
        let angle: f64 = -0.57 + 1.24 * slip - 0.61 * detach;
        let ax: f64 = side * (8.0 + 3.0 * slip);
        let ay: f64 = chest - 3.0 + (-3.0 - chest) * detach + 7.0 * ease(38.0 + j * 2.0,48.0 + j * 2.0,t);
        let tip: f64 = f64::min(-3.0 + 10.0 * detach,ay + 16.0 * f64::sin(angle));
        line(cr, (255, 103, 66, 45), 1.65, LineCap::Round, ax, ay, ax + side * 14.0 * f64::cos(angle), tip);
        line(cr, (255, 143, 104, 74), 0.65, LineCap::Round, ax, ay - 0.4, ax + side * 14.0 * f64::cos(angle), tip - 0.4);
        line(cr, (255, 103, 66, 45), 1.25, LineCap::Round, ax + side * 9.0 * f64::cos(angle), (ay + 2.0 * tip)/3.0, ax + side * 12.0 * f64::cos(angle), (ay + 2.0 * tip)/3.0 - 5.0 + 4.0 * slip);
    }

    // Snow recedes along a rough contour. Highlights stay on the upper left.
    for index_j in 0..3 {
        let j: f64 = index_j as f64;
        let mass: f64 = pick(j,low,mid,head);
        let rx: f64 = pick(j,14.0,10.0,7.5) * f64::sqrt(mass) + 3.0 * f64::sin(mass * 3.14159);
        let ry: f64 = pick(j,14.0,10.0,7.5) * mass;
        let cx: f64 = pick(j,-2.0 * (1.0 - low),-2.0 * lean,fx);
        let cy: f64 = pick(j,root,chest,fy);
        if mass > 0.016 {
            for index_k in 0..6 {
                let k: f64 = index_k as f64;
                let h: f64 = k * 0.111;
                points.clear();
                for index_i in 0..40 {
                    let i: f64 = index_i as f64;
                    let a: f64 = i * 0.15707963;
                    let noise: f64 = 1.0 + (0.014 + 0.07 * (1.0 - mass)) * (f64::sin(a * 5.0 + j * 3.0) + 0.6 * f64::cos(a * 9.0 - j) + 0.5 * f64::sin(a * 13.0 + t * 0.25));
                    points.push((cx + rx * ((1.0 - h) * noise * f64::cos(a) - h * 0.46), cy + ry * ((1.0 - h) * noise * f64::sin(a) - h * 0.68)));
                }
                fill_polygon(cr, [(255, 131, 158, 194), (255, 185, 205, 229), (255, 213, 227, 243), (255, 227, 237, 248), (255, 240, 246, 252), (255, 249, 252, 255)][k as usize], &points);
            }
            for index_k in 0..13 {
                let k: f64 = index_k as f64;
                let px: f64 = f64::sin(k * 4.44 + j) * 0.7;
                let py: f64 = f64::cos(k * 8.39 + j) * 0.57;
                oval((60, 120, 155, 181), cx + px * rx, cy + py * ry, mass * (0.39 + 0.23 * f64::sin(k)), mass * 0.42);
            }
        }
    }

    // Coal and carrot fall at different instants. The face never scales with the snow.
    for index_j in 0..5 {
        let j: f64 = index_j as f64;
        let release: f64 = pick(f64::min(2.0,j),14.0,15.2,22.0) + j * 0.9;
        let drop: f64 = ease(release,release + 0.85,t);
        let sx: f64 = pick(f64::min(2.0,j),fx + 1.4,fx + 5.4,1.4 - 2.0 * lean);
        let sy: f64 = pick(f64::min(2.0,j),fy - 2.0,fy - 2.0,chest - 4.6 + (j - 2.0) * 4.6);
        let dx: f64 = (j - 2.0) * 6.0 + 3.0;
        let yy: f64 = sy + (-4.0 - sy) * drop * drop + 9.0 * ease(41.0 + j,47.0 + j,t);
        oval((255, 39, 50, 61), sx + (dx - sx) * drop, yy, 1.13, 1.06);
        oval((176, 183, 198, 216), sx + (dx - sx) * drop - 0.34, yy - 0.45, 0.32, 0.25);
    }
    if t < 14.0 {
        for index_j in 0..4 {
            let j: f64 = index_j as f64;
            oval((255, 36, 50, 68), fx + 0.5 + j * 1.7, fy + 3.45 + 0.72 * f64::sin(j), 0.6, 0.6);
        }
    }
    let nose: f64 = ease(12.0,13.2,t);
    let nx: f64 = fx + 3.0 + (14.0 - fx) * nose;
    let ny: f64 = fy + 0.2 + (-4.2 - fy) * nose * nose + 10.0 * ease(39.0,46.0,t);
    let turn: f64 = 1.5 * f64::sin(nose * 3.14159) + 0.12;
    points.clear();
    points.push((nx, ny - 1.3));
    points.push((nx + 9.0 * f64::cos(turn), ny + 9.0 * f64::sin(turn)));
    points.push((nx - 0.6, ny + 1.3));
    fill_polygon(cr, (255, 235, 118, 35), &points);
    line(cr, (255, 255, 189, 88), 0.6, LineCap::Round, nx, ny - 0.75, nx + 6.0 * f64::cos(turn), ny + 6.0 * f64::sin(turn) - 0.25);

    // The scarf slides down the torso and folds onto the snow.
    let scarf: f64 = ease(17.0,35.0,t);
    let scarfY: f64 = chest + 9.0 * mid * (-1.0) + (-6.0 - chest + 9.0 * mid) * scarf + 12.0 * ease(40.0,49.0,t);
    let scarfX: f64 = -6.0 - 8.0 * scarf;
    line(cr, (255, 170, 33, 49), 3.8, LineCap::Round, scarfX, scarfY, scarfX + 12.0, scarfY + f64::sin(t * 0.32));
    line(cr, (255, 223, 48, 60), 3.6, LineCap::Round, scarfX + 2.0, scarfY, scarfX + 1.0 - 8.0 * scarf, scarfY + 10.0 * (1.0 - scarf));
    for index_j in 0..2 {
        let j: f64 = index_j as f64;
        line(cr, (255, 252, 242, 222), 0.9, LineCap::Round, scarfX - 6.0 * scarf, scarfY+ (5.0 + j * 2.0) * (1.0 - scarf), scarfX + 3.0 - 9.0 * scarf, scarfY + (5.0 + j * 2.0) * (1.0 - scarf) - 3.0 * scarf);
    }

    // A rigid knitted cap tips off the melting crown, bounces and settles on the left.
    let hat: f64 = ease(9.0,11.0,t);
    let bounce: f64 = ease(11.0,12.0,t);
    let tilt: f64 = -0.33 * ease(1.0,9.0,t) - 1.96 * hat + 0.2 * f64::sin(bounce * 3.14159);
    let hx: f64 = fx * (1.0 - hat) - 20.0 * hat;
    let hy: f64 = face - 7.0 * head + (-9.0 - face + 7.0 * head) * hat * hat - 3.0 * f64::sin(bounce * 3.14159) + 17.0 * ease(38.0,51.0,t);
    let u: f64 = f64::cos(tilt);
    let v: f64 = f64::sin(tilt);
    points.clear();
    for index_i in 0..21 {
        let i: f64 = index_i as f64;
        let a: f64 = i * 0.15707963;
        points.push((hx + 7.0 * f64::cos(a) * u + 7.0 * f64::sin(a) * v, hy + 7.0 * f64::cos(a) * v - 7.0 * f64::sin(a) * u));
    }
    fill_polygon(cr, (255, 39, 135, 73), &points);
    for index_j in 0..6 {
        let j: f64 = index_j as f64;
        let rib: f64 = (j - 2.5) * 2.0;
        line(cr, (184, 92, 177, 112), 0.58, LineCap::Round, hx + rib * u, hy + rib * v, hx + rib * 0.6 * u + 5.0 * v, hy + rib * 0.6 * v - 5.0 * u);
    }
    line(cr, (255, 23, 100, 60), 2.8, LineCap::Round, hx - 6.5 * u, hy - 6.5 * v, hx + 6.5 * u, hy + 6.5 * v);
    oval((255, 246, 250, 255), hx + 7.6 * v, hy - 7.6 * u, 2.35, 2.35);

    // A bead grows at the shaded edge, then accelerates toward the pool.
    if t < 37.0 {
        let phase: f64 = t * 0.7 - f64::floor(t * 0.7);
        let dy: f64 = chest + 3.0;
        let slide: f64 = ease(0.69,1.0,phase);
        let dx: f64 = -10.0 * f64::sqrt(mid) - 2.0 * lean;
        oval((221, 121, 191, 227), dx, dy + (-4.0 - dy) * slide * slide, 0.3 + phase * 0.8, 0.4 + phase);
    }
    cr.set_matrix(saved);
}

fn build_ball(cr: &Context, ball: &Ball, bx: f64, by: f64, s: f64) {
    let saved = cr.matrix();
    cr.translate(bx, by);
    cr.scale(s, s);
    let r = ball.r as f64;
    snowman::ball(cr, 0.0, 0.0, r);
    for i in 0..2 {
        let a = ball.roll as f64 + i as f64 * 2.6;
        let lr = r * if i == 0 { 0.55 } else { 0.35 };
        let d = (r * 0.12).max(0.8);
        fill_ellipse(cr, (70, 150, 170, 200), a.cos() * lr - d, a.sin() * lr - d, 2.0 * d, 2.0 * d);
    }
    cr.set_matrix(saved);
}

/// The upper half of a disc: a knitted hat's dome (GDI+ `FillPie` from 180° over 180°).
fn dome(cr: &Context, c: Argb, cx: f64, cy: f64, r: f64) {
    cr.new_path();
    cr.arc(cx, cy, r, PI, 2.0 * PI);
    cr.close_path();
    set(cr, c);
    let _ = cr.fill();
}

/// What the children put on the finished stack, in order. The snowman looks to the right.
fn snowman_dress(cr: &Context, n: i32, sx: f64, gy: f64, s: f64) {
    let saved = cr.matrix();
    cr.translate(sx, gy);
    cr.scale(s, s);
    let (my, hy) = (-(MIDDLE_Y as f64), -(HEAD_Y as f64));
    let coal = rgb(35, 35, 40);
    if n >= 4 {
        let wood = rgb(110, 70, 35);
        line(cr, wood, 1.6, LineCap::Round, -8.0, my - 3.0, -21.0, my - 12.0);
        line(cr, wood, 1.6, LineCap::Round, -17.0, my - 9.5, -18.0, my - 15.0);
        line(cr, wood, 1.6, LineCap::Round, 8.0, my - 3.0, 21.0, my - 10.0);
        line(cr, wood, 1.6, LineCap::Round, 17.0, my - 7.5, 20.0, my - 13.0);
    }
    if n >= 1 {
        fill_ellipse(cr, coal, 0.3, hy - 3.2, 2.2, 2.2);
        fill_ellipse(cr, coal, 4.3, hy - 3.2, 2.2, 2.2);
    }
    if n >= 2 {
        fill_polygon(cr, rgb(240, 130, 30), &[(3.0, hy - 0.8), (12.0, hy + 0.2), (3.0, hy + 1.2)]);
    }
    if n >= 3 {
        for i in 0..3 {
            fill_ellipse(cr, coal, 0.2, my - 5.8 + i as f64 * 4.6, 2.4, 2.4);
        }
    }
    if n >= 5 {
        for i in 0..4 {
            let x = 0.5 + i as f64 * 1.7;
            let y = hy + 3.6 + 0.5 * (1.0 - (i as f64 - 1.5).abs() / 1.5);
            fill_ellipse(cr, coal, x - 0.6, y - 0.6, 1.2, 1.2);
        }
    }
    if n >= 6 {
        let ny = hy + HEAD_R as f64 - 1.5;
        let scarf = rgb(200, 30, 40);
        fill_rect(cr, scarf, -7.5, ny, 15.0, 3.4);
        fill_polygon(cr, scarf, &[(-5.0, ny + 2.0), (-1.5, ny + 2.0), (-2.5, ny + 11.0), (-6.5, ny + 10.5)]);
        line(cr, WHITE, 1.0, LineCap::Butt, -5.5, ny + 6.0, -2.0, ny + 6.0);
        line(cr, WHITE, 1.0, LineCap::Butt, -6.0, ny + 8.5, -2.3, ny + 8.5);
    }
    if n >= 7 {
        // a green knitted hat with a pompom
        let top = hy - HEAD_R as f64;
        dome(cr, rgb(40, 140, 70), 0.0, top + 0.8, 6.8);
        fill_rect(cr, rgb(25, 105, 50), -7.3, top - 0.2, 14.6, 2.8);
        fill_ellipse(cr, WHITE, -2.4, top - 8.4, 4.8, 4.8);
    }
    cr.set_matrix(saved);
}

/// One child with its feet at (x, gy), `ks` pixels to the unit. Drawn facing right; y up is negative.
fn kid(cr: &Context, k: &Kid, x: f64, gy: f64, ks: f64) {
    let c = &KID_CLOTHES[k.look % KID_CLOTHES.len()];
    let saved = cr.matrix();
    cr.translate(x, gy);
    cr.scale(if k.dir < 0.0 { -ks } else { ks }, ks);

    let pose = k.pose;
    let (phase, t, throw_t) = (k.walk_phase as f64, k.t as f64, k.throw_t as f64);
    let walking = pose == Pose::Walk || pose == Pose::Push;
    let leg_a = if walking { phase.sin() * 0.5 } else { 0.0 };
    let bob = if pose == Pose::Walk { -phase.sin().abs() * 1.2 } else { 0.0 };
    let squat = pose == Pose::Pat;
    if pose == Pose::Push {
        cr.rotate(12f64.to_radians()); // leaning into the ball
    }

    let boot = rgb(50, 40, 35);
    let leg = |hx: f64, hy: f64, a: f64| {
        let (fx, fy) = (hx + a.sin() * 11.0, hy + a.cos() * 11.0);
        line(cr, c.trousers, 5.0, LineCap::Round, hx, hy, fx, fy);
        fill_ellipse(cr, boot, fx - 3.0, fy - 2.0, 8.0, 4.5);
    };
    if squat {
        // knees forward, bottom down
        line(cr, c.trousers, 5.0, LineCap::Round, -2.0, -8.0, 4.0, -9.0);
        line(cr, c.trousers, 5.0, LineCap::Round, 4.0, -9.0, 3.0, -1.5);
        fill_ellipse(cr, boot, 1.0, -3.0, 8.0, 4.5);
        line(cr, c.trousers, 5.0, LineCap::Round, 1.0, -8.0, -1.0, -1.5);
        fill_ellipse(cr, boot, -3.0, -3.0, 8.0, 4.5);
    } else {
        leg(-1.8, -14.0 + bob, leg_a);
        leg(1.8, -14.0 + bob, -leg_a);
    }

    cr.translate(0.0, if squat { 7.0 } else { bob });
    let (back, front) = match pose {
        Pose::Wave => (0.15, 2.5 + (t * 11.0).sin() * 0.45),
        Pose::Push => (1.45, 1.6),
        Pose::Lift => (2.55, 2.7),
        Pose::Pat => (1.1, 1.3 + (t * 9.0).sin() * 0.3),
        Pose::Jump => (2.7 + (t * 6.0).sin() * 0.2, 2.85 - (t * 6.0).sin() * 0.2),
        // wound up behind the head, then the swing
        Pose::Throw => (0.6, if throw_t < 0.3 { -2.4 } else { -2.4 + ((throw_t - 0.3) / 0.15).min(1.0) * 4.1 }),
        Pose::Sad => (0.05, 0.05),
        Pose::Walk => (-leg_a * 0.9, leg_a * 0.9),
        Pose::Stand => (0.2, 0.1),
    };
    let arm = |sx: f64, sy: f64, a: f64| {
        let (hx, hy) = (sx + a.sin() * 9.0, sy + a.cos() * 9.0);
        line(cr, c.jacket, 4.2, LineCap::Round, sx, sy, hx, hy);
        fill_ellipse(cr, c.mittens, hx - 2.4, hy - 2.4, 4.8, 4.8);
    };

    arm(-1.0, -25.0, back);
    fill_ellipse(cr, c.jacket, -8.5, -31.0, 17.0, 18.0);
    line(cr, (90, 0, 0, 0), 0.8, LineCap::Butt, 4.5, -29.0, 5.0, -15.0);

    fill_ellipse(cr, SKIN, -5.5, -42.0, 11.0, 11.0);
    fill_ellipse(cr, (150, 240, 140, 140), 1.2, -35.5, 3.0, 2.4);
    let eye = rgb(45, 40, 40);
    if pose == Pose::Sad {
        fill_rect(cr, eye, 2.2, -37.0, 2.0, 0.8);
    } else {
        fill_ellipse(cr, eye, 2.4, -37.6, 1.6, 1.6);
    }
    if let Some(scarf) = c.scarf {
        fill_rect(cr, scarf, -5.0, -32.0, 10.0, 3.0);
        fill_polygon(cr, scarf, &[(-5.0, -31.0), (-2.5, -31.0), (-5.5, -23.0), (-8.0, -24.0)]);
    }

    dome(cr, c.hat, 0.0, -41.5, 6.0);
    fill_rect(cr, c.hat, -6.3, -42.0, 12.6, 3.0);
    line(cr, (50, 0, 0, 0), 0.7, LineCap::Butt, -6.3, -40.5, 6.3, -40.5);
    fill_ellipse(cr, c.pompom, -2.2, -50.0, 4.4, 4.4);
    arm(1.0, -25.0, front);
    cr.set_matrix(saved);
}
