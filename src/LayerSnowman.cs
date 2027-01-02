using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace JuleHygge
{
    // The snowman the children build in the Christmas theme (SnowmanBuild has the story). This part lets the
    // plow run it down and draws the snowman, the three children and their snowballs on the primary screen.
    partial class Layer
    {
        // The children's clothes: jacket, trousers, knitted hat, its pompom, mittens, and a scarf (or empty).
        static readonly Color[][] KidClothes = {
            new[] { Color.FromArgb(205, 50, 45), Color.FromArgb(45, 65, 120), Color.FromArgb(240, 240, 245), Color.FromArgb(205, 40, 45), Color.FromArgb(45, 65, 120), Color.FromArgb(245, 190, 45) },
            new[] { Color.FromArgb(45, 125, 195), Color.FromArgb(55, 55, 65), Color.FromArgb(245, 185, 40), Color.White, Color.FromArgb(245, 185, 40), Color.Empty },
            new[] { Color.FromArgb(90, 170, 100), Color.FromArgb(75, 150, 90), Color.FromArgb(225, 90, 150), Color.White, Color.FromArgb(225, 90, 150), Color.Empty } };

        // Where the children build and play, in this screen's pixels (only on the primary screen, while they do).
        bool PlayZone(out float left, out float right)
        {
            var b = c.Build;
            left = (b.SiteX - SnowmanBuild.PlayHalfWidth) * S;
            right = (b.SiteX + SnowmanBuild.PlayHalfWidth) * S;
            return IsPrimary && cfg.Snowman && c.Christmas && b.Playing;
        }

        float BuildGround(float x)
        {
            return groundY - HeapAt(Math.Max(0, Math.Min(W - 1, x))) + 2 * S;
        }


        void UpdateBuild(float dt)
        {
            var b = c.Build;
            bool plowHere = plowActive;
            foreach (var k in b.Kids) k.Waving = plowHere && Math.Abs(k.X * S - plowX) < 170 * S;
            b.Update(dt, W / S);
            if (b.JustFinished) c.SnowmanCelebrate();
        }

        void DrawBuild()
        {
            var b = c.Build;
            float sx = b.SiteX * S, gy = BuildGround(sx);
            SnowmanPos = new PointF(ScreenBounds.X + sx, ScreenBounds.Y + gy);

            if (b.Melt > 0) DrawThaw(b, sx, gy);
            else
            {
                if (b.Bottom.Present)
                    using (var shadow = new SolidBrush(Color.FromArgb(50, 60, 80, 110)))
                    {
                        float bx = b.Bottom.X * S, r = b.Bottom.R * S;
                        g.FillEllipse(shadow, bx - r * 1.1f, BuildGround(bx) - 2 * S, r * 2.2f, 4 * S);
                    }
                foreach (var ball in b.Balls) if (ball.Present) DrawBuildBall(ball);
                if (b.Dressed > 0) DrawSnowmanDress(b.Dressed, sx, gy);
            }
            foreach (var k in b.Kids) DrawKid(k);
            DrawSnowballs(b);
        }

        static double ThawEase(double start, double end, double time)
        {
            double u = Math.Min(1, Math.Max(0, (time - start) / (end - start)));
            return u*u*(3 - 2*u);
        }

        static double ThawPick(double index, double a, double b, double c)
        {
            return index == 0 ? a : index == 1 ? b : c;
        }

        static void ThawOval(Graphics g, Color color, double x, double y, double rx, double ry)
        {
            if (rx <= 0 || ry <= 0) return;
            using (var paint = new SolidBrush(color))
                g.FillEllipse(paint, (float)(x-rx), (float)(y-ry), (float)(rx*2), (float)(ry*2));
        }

        static void ThawLine(Graphics g, Color color, double width, double x1, double y1, double x2, double y2)
        {
            using (var pen = new Pen(color, (float)width))
            {
                pen.StartCap = pen.EndCap = LineCap.Round;
                g.DrawLine(pen, (float)x1, (float)y1, (float)x2, (float)y2);
            }
        }

        Bitmap thawFrame;
        int thawIndex = -1;
        void DrawThaw(SnowmanBuild b, float x, float y)
        {
            int frame = (int)(b.Melt * 900);
            if (thawFrame == null || thawIndex != frame)
            {
                if (thawFrame == null) thawFrame = new Bitmap(240, 270, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                using (var sprite = Graphics.FromImage(thawFrame))
                {
                    sprite.Clear(Color.Transparent);
                    sprite.SmoothingMode = SmoothingMode.AntiAlias;
                    sprite.TranslateTransform(120, 228);
                    sprite.ScaleTransform(3, 3);
                    PaintThaw(sprite, frame / 15.0);
                }
                thawIndex = frame;
            }
            Mark(x - 40*S, y - 76*S, 80*S, 90*S);
            g.DrawImage(thawFrame, x - 40*S, y - 76*S, 80*S, 90*S);
        }

        static void PaintThaw(Graphics g, double elapsed)
        {
            var points = new System.Collections.Generic.List<PointF>(64);

            // All coordinates are relative to the snow line. The three masses lose volume at different rates.
            double t = elapsed;
            double wash = ThawEase(51.0,60.0,t);
            double low = 1.0 - ThawEase(6.0,54.0,t);
            double mid = 1.0 - ThawEase(4.0,43.0,t);
            double head = 1.0 - ThawEase(2.0,31.0,t);
            double lean = ThawEase(7.0,21.0,t);
            double fall = ThawEase(19.0,20.2,t);
            double root = -3.0 - 11.0 * low;
            double chest = root - 10.0 * low - 11.0 * mid;
            double face = chest - 9.0 * mid - 6.0 * head + 2.0 * lean;
            double fx = 4.0 * lean + 11.0 * fall;
            double fy = face + (-6.0 - face) * fall + 4.0 * wash;
            double pool = ThawEase(0.0,40.0,t) * (1.0 - wash);
            double river = 9.0 * wash * wash;
            double edge = -5.0 + river;

            // Scalloped shoreline, darker contact edge, shallow glints.
            if (pool > 0.001) {
                double width = 32.0 * Math.Sqrt(pool);
                for (double j = 0; j < 3; j++) {
                    double inset = 1.0 - j * 0.09;
                    points.Clear();
                    for (double i = 0; i < 64; i++) {
                        double a = i * 0.09817477;
                        double ripple = 1.0 + 0.083 * Math.Sin(5.0 * a + t * 0.24) + 0.052 * Math.Sin(9.0 * a - t * 0.15) + 0.045 * Math.Cos(13.0 * a);
                        points.Add(new PointF((float)(width * inset * ripple * Math.Cos(a) + wash * 5.0), (float)(edge + 4.0 * pool * inset * ripple * Math.Sin(a) - j * 0.35)));
                    }
                    using (var paint = new SolidBrush(new[] { Color.FromArgb(160, 40, 88, 123), Color.FromArgb(224, 105, 173, 207), Color.FromArgb(208, 174, 220, 233) }[(int)j])) g.FillPolygon(paint, points.ToArray());
                }
                for (double j = 0; j < 6; j++) {
                    double gl = Math.Sin(t * 1.6 + j * 2.0);
                    ThawOval(g, Color.FromArgb(202, 241, 253, 255), width * (j * 0.29 - 0.8) + wash * 5.0, edge - 1.0 + pool * 1.7 * Math.Sin(j * 4.0 + t * 0.7), pool * (1.9 + gl), 0.34);
                }
                for (double j = 0; j < 3; j++) {
                    double slip = ThawEase(47.0 + j * 2.0,56.0 + j * 1.8,t);
                    double bead = ThawEase(16.0 + j * 4.0,35.0,t) * (1.0 - slip);
                    ThawOval(g, Color.FromArgb(228, 138, 197, 221), (j * 15.0 - 16.0) + 3.0 * slip, -4.0 + 8.0 * slip, bead * 2.0, bead * 0.9);
                }
            }

            // The branches pivot, then drop separately under gravity.
            for (double j = 0; j < 2; j++) {
                double side = 2.0 * j - 1.0;
                double slip = ThawEase(14.0 + j * 6.0,26.0 + j * 6.0,t);
                double detach = ThawEase(28.0 + j * 4.0,29.0 + j * 4.0,t);
                double angle = -0.57 + 1.24 * slip - 0.61 * detach;
                double ax = side * (8.0 + 3.0 * slip);
                double ay = chest - 3.0 + (-3.0 - chest) * detach + 7.0 * ThawEase(38.0 + j * 2.0,48.0 + j * 2.0,t);
                double tip = Math.Min(-3.0 + 10.0 * detach,ay + 16.0 * Math.Sin(angle));
                ThawLine(g, Color.FromArgb(255, 103, 66, 45), 1.65, ax, ay, ax + side * 14.0 * Math.Cos(angle), tip);
                ThawLine(g, Color.FromArgb(255, 143, 104, 74), 0.65, ax, ay - 0.4, ax + side * 14.0 * Math.Cos(angle), tip - 0.4);
                ThawLine(g, Color.FromArgb(255, 103, 66, 45), 1.25, ax + side * 9.0 * Math.Cos(angle), (ay + 2.0 * tip)/3.0, ax + side * 12.0 * Math.Cos(angle), (ay + 2.0 * tip)/3.0 - 5.0 + 4.0 * slip);
            }

            // Snow recedes along a rough contour. Highlights stay on the upper left.
            for (double j = 0; j < 3; j++) {
                double mass = ThawPick(j,low,mid,head);
                double rx = ThawPick(j,14.0,10.0,7.5) * Math.Sqrt(mass) + 3.0 * Math.Sin(mass * 3.14159);
                double ry = ThawPick(j,14.0,10.0,7.5) * mass;
                double cx = ThawPick(j,-2.0 * (1.0 - low),-2.0 * lean,fx);
                double cy = ThawPick(j,root,chest,fy);
                if (mass > 0.016) {
                    for (double k = 0; k < 6; k++) {
                        double h = k * 0.111;
                        points.Clear();
                        for (double i = 0; i < 40; i++) {
                            double a = i * 0.15707963;
                            double noise = 1.0 + (0.014 + 0.07 * (1.0 - mass)) * (Math.Sin(a * 5.0 + j * 3.0) + 0.6 * Math.Cos(a * 9.0 - j) + 0.5 * Math.Sin(a * 13.0 + t * 0.25));
                            points.Add(new PointF((float)(cx + rx * ((1.0 - h) * noise * Math.Cos(a) - h * 0.46)), (float)(cy + ry * ((1.0 - h) * noise * Math.Sin(a) - h * 0.68))));
                        }
                        using (var paint = new SolidBrush(new[] { Color.FromArgb(255, 131, 158, 194), Color.FromArgb(255, 185, 205, 229), Color.FromArgb(255, 213, 227, 243), Color.FromArgb(255, 227, 237, 248), Color.FromArgb(255, 240, 246, 252), Color.FromArgb(255, 249, 252, 255) }[(int)k])) g.FillPolygon(paint, points.ToArray());
                    }
                    for (double k = 0; k < 13; k++) {
                        double px = Math.Sin(k * 4.44 + j) * 0.7;
                        double py = Math.Cos(k * 8.39 + j) * 0.57;
                        ThawOval(g, Color.FromArgb(60, 120, 155, 181), cx + px * rx, cy + py * ry, mass * (0.39 + 0.23 * Math.Sin(k)), mass * 0.42);
                    }
                }
            }

            // Coal and carrot fall at different instants. The face never scales with the snow.
            for (double j = 0; j < 5; j++) {
                double release = ThawPick(Math.Min(2.0,j),14.0,15.2,22.0) + j * 0.9;
                double drop = ThawEase(release,release + 0.85,t);
                double sx = ThawPick(Math.Min(2.0,j),fx + 1.4,fx + 5.4,1.4 - 2.0 * lean);
                double sy = ThawPick(Math.Min(2.0,j),fy - 2.0,fy - 2.0,chest - 4.6 + (j - 2.0) * 4.6);
                double dx = (j - 2.0) * 6.0 + 3.0;
                double yy = sy + (-4.0 - sy) * drop * drop + 9.0 * ThawEase(41.0 + j,47.0 + j,t);
                ThawOval(g, Color.FromArgb(255, 39, 50, 61), sx + (dx - sx) * drop, yy, 1.13, 1.06);
                ThawOval(g, Color.FromArgb(176, 183, 198, 216), sx + (dx - sx) * drop - 0.34, yy - 0.45, 0.32, 0.25);
            }
            if (t < 14.0) {
                for (double j = 0; j < 4; j++) {
                    ThawOval(g, Color.FromArgb(255, 36, 50, 68), fx + 0.5 + j * 1.7, fy + 3.45 + 0.72 * Math.Sin(j), 0.6, 0.6);
                }
            }
            double nose = ThawEase(12.0,13.2,t);
            double nx = fx + 3.0 + (14.0 - fx) * nose;
            double ny = fy + 0.2 + (-4.2 - fy) * nose * nose + 10.0 * ThawEase(39.0,46.0,t);
            double turn = 1.5 * Math.Sin(nose * 3.14159) + 0.12;
            points.Clear();
            points.Add(new PointF((float)(nx), (float)(ny - 1.3)));
            points.Add(new PointF((float)(nx + 9.0 * Math.Cos(turn)), (float)(ny + 9.0 * Math.Sin(turn))));
            points.Add(new PointF((float)(nx - 0.6), (float)(ny + 1.3)));
            using (var paint = new SolidBrush(Color.FromArgb(255, 235, 118, 35))) g.FillPolygon(paint, points.ToArray());
            ThawLine(g, Color.FromArgb(255, 255, 189, 88), 0.6, nx, ny - 0.75, nx + 6.0 * Math.Cos(turn), ny + 6.0 * Math.Sin(turn) - 0.25);

            // The scarf slides down the torso and folds onto the snow.
            double scarf = ThawEase(17.0,35.0,t);
            double scarfY = chest + 9.0 * mid * (-1.0) + (-6.0 - chest + 9.0 * mid) * scarf + 12.0 * ThawEase(40.0,49.0,t);
            double scarfX = -6.0 - 8.0 * scarf;
            ThawLine(g, Color.FromArgb(255, 170, 33, 49), 3.8, scarfX, scarfY, scarfX + 12.0, scarfY + Math.Sin(t * 0.32));
            ThawLine(g, Color.FromArgb(255, 223, 48, 60), 3.6, scarfX + 2.0, scarfY, scarfX + 1.0 - 8.0 * scarf, scarfY + 10.0 * (1.0 - scarf));
            for (double j = 0; j < 2; j++) {
                ThawLine(g, Color.FromArgb(255, 252, 242, 222), 0.9, scarfX - 6.0 * scarf, scarfY+ (5.0 + j * 2.0) * (1.0 - scarf), scarfX + 3.0 - 9.0 * scarf, scarfY + (5.0 + j * 2.0) * (1.0 - scarf) - 3.0 * scarf);
            }

            // A rigid knitted cap tips off the melting crown, bounces and settles on the left.
            double hat = ThawEase(9.0,11.0,t);
            double bounce = ThawEase(11.0,12.0,t);
            double tilt = -0.33 * ThawEase(1.0,9.0,t) - 1.96 * hat + 0.2 * Math.Sin(bounce * 3.14159);
            double hx = fx * (1.0 - hat) - 20.0 * hat;
            double hy = face - 7.0 * head + (-9.0 - face + 7.0 * head) * hat * hat - 3.0 * Math.Sin(bounce * 3.14159) + 17.0 * ThawEase(38.0,51.0,t);
            double u = Math.Cos(tilt);
            double v = Math.Sin(tilt);
            points.Clear();
            for (double i = 0; i < 21; i++) {
                double a = i * 0.15707963;
                points.Add(new PointF((float)(hx + 7.0 * Math.Cos(a) * u + 7.0 * Math.Sin(a) * v), (float)(hy + 7.0 * Math.Cos(a) * v - 7.0 * Math.Sin(a) * u)));
            }
            using (var paint = new SolidBrush(Color.FromArgb(255, 39, 135, 73))) g.FillPolygon(paint, points.ToArray());
            for (double j = 0; j < 6; j++) {
                double rib = (j - 2.5) * 2.0;
                ThawLine(g, Color.FromArgb(184, 92, 177, 112), 0.58, hx + rib * u, hy + rib * v, hx + rib * 0.6 * u + 5.0 * v, hy + rib * 0.6 * v - 5.0 * u);
            }
            ThawLine(g, Color.FromArgb(255, 23, 100, 60), 2.8, hx - 6.5 * u, hy - 6.5 * v, hx + 6.5 * u, hy + 6.5 * v);
            ThawOval(g, Color.FromArgb(255, 246, 250, 255), hx + 7.6 * v, hy - 7.6 * u, 2.35, 2.35);

            // A bead grows at the shaded edge, then accelerates toward the pool.
            if (t < 37.0) {
                double phase = t * 0.7 - Math.Floor(t * 0.7);
                double dy = chest + 3.0;
                double slide = ThawEase(0.69,1.0,phase);
                double dx = -10.0 * Math.Sqrt(mid) - 2.0 * lean;
                ThawOval(g, Color.FromArgb(221, 121, 191, 227), dx, dy + (-4.0 - dy) * slide * slide, 0.3 + phase * 0.8, 0.4 + phase);
            }
        }

        void DrawBuildBall(SnowmanBuild.Ball ball)
        {
            float bx = ball.X * S, by = BuildGround(bx) - ball.Y * S, r = ball.R;
            Mark(bx - (r + 2) * S, by - (r + 2) * S, (2 * r + 4) * S, (2 * r + 6) * S);
            var st = g.Save();
            g.TranslateTransform(bx, by);
            g.ScaleTransform(S, S);
            Ball(0, 0, r);
            // two lumps in the snow turn with the ball, so it can be seen rolling
            using (var lump = new SolidBrush(Color.FromArgb(70, 150, 170, 200)))
                for (int i = 0; i < 2; i++)
                {
                    double a = ball.Roll + i * 2.6;
                    float lr = r * (i == 0 ? 0.55f : 0.35f), d = Math.Max(0.8f, r * 0.12f);
                    g.FillEllipse(lump, (float)Math.Cos(a) * lr - d, (float)Math.Sin(a) * lr - d, 2 * d, 2 * d);
                }
            g.Restore(st);
        }

        // What the children put on the finished stack, in order. The snowman looks to the right.
        void DrawSnowmanDress(int n, float sx, float gy)
        {
            Mark(sx - 30 * S, gy - 72 * S, 60 * S, 74 * S);
            var st = g.Save();
            g.TranslateTransform(sx, gy);
            g.ScaleTransform(S, S);
            float my = -SnowmanBuild.MiddleY, hy = -SnowmanBuild.HeadY;
            using (var coal = new SolidBrush(Color.FromArgb(35, 35, 40)))
            {
                if (n >= 4)
                    using (var wood = new Pen(Color.FromArgb(110, 70, 35), 1.6f))
                    {
                        wood.StartCap = wood.EndCap = LineCap.Round;
                        g.DrawLine(wood, -8, my - 3, -21, my - 12);
                        g.DrawLine(wood, -17, my - 9.5f, -18, my - 15);
                        g.DrawLine(wood, 8, my - 3, 21, my - 10);
                        g.DrawLine(wood, 17, my - 7.5f, 20, my - 13);
                    }
                if (n >= 1)
                {
                    g.FillEllipse(coal, 0.3f, hy - 3.2f, 2.2f, 2.2f);
                    g.FillEllipse(coal, 4.3f, hy - 3.2f, 2.2f, 2.2f);
                }
                if (n >= 2)
                    using (var carrot = new SolidBrush(Color.FromArgb(240, 130, 30)))
                        g.FillPolygon(carrot, new[] { new PointF(3, hy - 0.8f), new PointF(12, hy + 0.2f), new PointF(3, hy + 1.2f) });
                if (n >= 3)
                    for (int i = 0; i < 3; i++) g.FillEllipse(coal, 0.2f, my - 5.8f + i * 4.6f, 2.4f, 2.4f);
                if (n >= 5)
                    for (int i = 0; i < 4; i++)
                    {
                        float x = 0.5f + i * 1.7f, y = hy + 3.6f + 0.5f * (1 - Math.Abs(i - 1.5f) / 1.5f);
                        g.FillEllipse(coal, x - 0.6f, y - 0.6f, 1.2f, 1.2f);
                    }
            }
            if (n >= 6)
            {
                float ny = hy + SnowmanBuild.HeadR - 1.5f;
                using (var scarf = new SolidBrush(Color.FromArgb(200, 30, 40)))
                {
                    g.FillRectangle(scarf, -7.5f, ny, 15, 3.4f);
                    g.FillPolygon(scarf, new[] { new PointF(-5, ny + 2), new PointF(-1.5f, ny + 2), new PointF(-2.5f, ny + 11), new PointF(-6.5f, ny + 10.5f) });
                }
                using (var stripe = new Pen(Color.White, 1f))
                {
                    g.DrawLine(stripe, -5.5f, ny + 6, -2f, ny + 6);
                    g.DrawLine(stripe, -6f, ny + 8.5f, -2.3f, ny + 8.5f);
                }
            }
            if (n >= 7)
            {
                // a green knitted hat with a pompom
                float top = hy - SnowmanBuild.HeadR;
                using (var knit = new SolidBrush(Color.FromArgb(40, 140, 70)))
                using (var brim = new SolidBrush(Color.FromArgb(25, 105, 50)))
                using (var pom = new SolidBrush(Color.White))
                {
                    g.FillPie(knit, -6.8f, top - 6, 13.6f, 13.6f, 180, 180);
                    g.FillRectangle(brim, -7.3f, top - 0.2f, 14.6f, 2.8f);
                    g.FillEllipse(pom, -2.4f, top - 8.4f, 4.8f, 4.8f);
                }
            }
            g.Restore(st);
        }

        void DrawKid(SnowmanBuild.Kid k)
        {
            float ks = S * k.Size;
            float x = k.X * S, ground = BuildGround(x), gy = ground - k.Lift * S;
            Mark(x - 36 * ks, gy - 64 * ks, 72 * ks, ground - gy + 72 * ks);
            if (DrawKidSprite(k, x, gy, ks * 1.35f)) return;
            var clothes = KidClothes[k.Look];
            Color jacket = clothes[0], trousers = clothes[1], hat = clothes[2], pompom = clothes[3], mittens = clothes[4], scarf = clothes[5];

            using (var shadow = new SolidBrush(Color.FromArgb(45, 60, 80, 110)))
                g.FillEllipse(shadow, x - 8 * ks, ground - 1.5f * ks, 16 * ks, 3 * ks);

            var st = g.Save();
            g.TranslateTransform(x, gy);
            g.ScaleTransform(k.Dir * ks, ks);

            int pose = k.Pose;
            bool walking = pose == SnowmanBuild.Walk || pose == SnowmanBuild.Push;
            float legA = walking ? (float)Math.Sin(k.WalkPhase) * 0.5f : 0f;
            float bob = pose == SnowmanBuild.Walk ? -Math.Abs((float)Math.Sin(k.WalkPhase)) * 1.2f : 0f;
            bool squat = pose == SnowmanBuild.Pat;
            if (pose == SnowmanBuild.Push) g.RotateTransform(12);   // leaning into the ball

            using (var legs = new Pen(trousers, 5f))
            using (var boot = new SolidBrush(Color.FromArgb(50, 40, 35)))
            {
                legs.StartCap = legs.EndCap = LineCap.Round;
                if (squat)
                {
                    // knees forward, bottom down
                    g.DrawLine(legs, -2, -8, 4, -9);
                    g.DrawLine(legs, 4, -9, 3, -1.5f);
                    g.FillEllipse(boot, 1, -3, 8, 4.5f);
                    g.DrawLine(legs, 1, -8, -1, -1.5f);
                    g.FillEllipse(boot, -3, -3, 8, 4.5f);
                }
                else
                {
                    KidLeg(legs, boot, -1.8f, -14 + bob, legA);
                    KidLeg(legs, boot, 1.8f, -14 + bob, -legA);
                }
            }

            g.TranslateTransform(0, squat ? 7 : bob);
            float back, front;
            switch (pose)
            {
                case SnowmanBuild.Wave: back = 0.15f; front = 2.5f + (float)Math.Sin(k.T * 11) * 0.45f; break;
                case SnowmanBuild.Push: back = 1.45f; front = 1.6f; break;
                case SnowmanBuild.Lift: back = 2.55f; front = 2.7f; break;
                case SnowmanBuild.Pat: back = 1.1f; front = 1.3f + (float)Math.Sin(k.T * 9) * 0.3f; break;
                case SnowmanBuild.Jump: back = 2.7f + (float)Math.Sin(k.T * 6) * 0.2f; front = 2.85f - (float)Math.Sin(k.T * 6) * 0.2f; break;
                case SnowmanBuild.Throw:
                    back = 0.6f;
                    front = k.ThrowT < 0.3f ? -2.4f : -2.4f + Math.Min(1, (k.ThrowT - 0.3f) / 0.15f) * 4.1f;
                    break;
                case SnowmanBuild.Sad: back = 0.05f; front = 0.05f; break;
                case SnowmanBuild.Walk: back = -legA * 0.9f; front = legA * 0.9f; break;
                default: back = 0.2f; front = 0.1f; break;
            }

            using (var coat = new SolidBrush(jacket))
            using (var arm = new Pen(jacket, 4.2f))
            using (var mitten = new SolidBrush(mittens))
            {
                arm.StartCap = arm.EndCap = LineCap.Round;
                KidArm(arm, mitten, -1, -25, back);
                g.FillEllipse(coat, -8.5f, -31, 17, 18);
                using (var zip = new Pen(Color.FromArgb(90, 0, 0, 0), 0.8f)) g.DrawLine(zip, 4.5f, -29, 5, -15);

                using (var skin = new SolidBrush(Skin)) g.FillEllipse(skin, -5.5f, -42, 11, 11);
                using (var cheek = new SolidBrush(Color.FromArgb(150, 240, 140, 140))) g.FillEllipse(cheek, 1.2f, -35.5f, 3, 2.4f);
                using (var eye = new SolidBrush(Color.FromArgb(45, 40, 40)))
                {
                    if (pose == SnowmanBuild.Sad) g.FillRectangle(eye, 2.2f, -37, 2, 0.8f);
                    else g.FillEllipse(eye, 2.4f, -37.6f, 1.6f, 1.6f);
                }
                if (scarf != Color.Empty)
                    using (var sc = new SolidBrush(scarf))
                    {
                        g.FillRectangle(sc, -5, -32, 10, 3);
                        g.FillPolygon(sc, new[] { new PointF(-5, -31), new PointF(-2.5f, -31), new PointF(-5.5f, -23), new PointF(-8, -24) });
                    }

                using (var cap = new SolidBrush(hat))
                using (var pom = new SolidBrush(pompom))
                {
                    g.FillPie(cap, -6, -47.5f, 12, 12, 180, 180);
                    g.FillRectangle(cap, -6.3f, -42, 12.6f, 3);
                    using (var rib = new Pen(Color.FromArgb(50, 0, 0, 0), 0.7f)) g.DrawLine(rib, -6.3f, -40.5f, 6.3f, -40.5f);
                    g.FillEllipse(pom, -2.2f, -50, 4.4f, 4.4f);
                }
                KidArm(arm, mitten, 1, -25, front);
            }
            g.Restore(st);
        }

        void KidLeg(Pen legs, Brush boot, float hx, float hy, float a)
        {
            float fx = hx + (float)Math.Sin(a) * 11, fy = hy + (float)Math.Cos(a) * 11;
            g.DrawLine(legs, hx, hy, fx, fy);
            g.FillEllipse(boot, fx - 3, fy - 2, 8, 4.5f);
        }

        void KidArm(Pen arm, Brush mitten, float sx, float sy, float a)
        {
            float hx = sx + (float)Math.Sin(a) * 9, hy = sy + (float)Math.Cos(a) * 9;
            g.DrawLine(arm, sx, sy, hx, hy);
            g.FillEllipse(mitten, hx - 2.4f, hy - 2.4f, 4.8f, 4.8f);
        }

        void DrawSnowballs(SnowmanBuild b)
        {
            if (b.Snowballs.Count == 0) return;
            using (var snow = new SolidBrush(Color.FromArgb(250, 250, 252, 255)))
            using (var edge = new Pen(Color.FromArgb(110, 150, 175, 205), 0.8f))
                foreach (var s in b.Snowballs)
                {
                    float x = s.X * S, y = BuildGround(x) - s.Y * S;
                    if (s.Life < 0)
                    {
                        float r = 1.9f * S;
                        Mark(x - r - 2, y - r - 2, 2 * r + 4, 2 * r + 4);
                        g.FillEllipse(snow, x - r, y - r, 2 * r, 2 * r);
                        g.DrawEllipse(edge, x - r, y - r, 2 * r, 2 * r);
                    }
                    else
                    {
                        // it bursts into a little puff
                        float spread = (0.5f - s.Life) * 18 * S, d = 1.1f * S;
                        Mark(x - spread - 2 * d, y - spread - 2 * d, 2 * spread + 4 * d, 2 * spread + 4 * d);
                        for (int i = 0; i < 6; i++)
                        {
                            double a = i * Math.PI / 3 + 0.4;
                            g.FillEllipse(snow, x + (float)Math.Cos(a) * spread - d, y - Math.Abs((float)Math.Sin(a)) * spread - d, 2 * d, 2 * d);
                        }
                    }
                }
        }
    }
}
