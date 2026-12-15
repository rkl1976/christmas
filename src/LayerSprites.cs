using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace JuleHygge
{
    partial class Layer
    {
        static readonly float[] NisseHeights = { 1f, 0.88f, 0.74f, 1.24f };
        static readonly float[] NisseWidths = { 48f, 44f, 55f, 41f };
        static readonly float[] NisseSpeeds = { 29f, 42f, 34f, 20f };
        static readonly int[] NisseGripFrames = { 3, 2, 3, 3 };
        static readonly float[] NisseGripY = { -24f, -21f, -23f, -25f };

        static PointF NisseGiftAnchor(int personality)
        {
            return new PointF(NisseWidths[personality] * 0.24f + 2, NisseGripY[personality] + 4);
        }

        static class ChristmasSprites
        {
            public static readonly Bitmap Sleigh = Load("santa");
            public static readonly Bitmap Reindeer = Load("reindeer-gallop");
            public static readonly Bitmap Children = Load("children");
            public static readonly Bitmap Walk = Load("children-walk");
            public static readonly Bitmap SmallWalk = Load("child-green-walk");
            public static readonly Bitmap Nisse = Load("nisse");
            public static readonly Bitmap GreenNisse = Load("nisse-green");
            public static readonly Bitmap OtherNisser = Load("nisse-ochre-and-navy");
            public static readonly Bitmap Plow = Load("plow");
            public static readonly Bitmap Fleet = Load("plow-fleet");
            public static readonly Bitmap Gifts = Load("gifts");
            public static readonly Bitmap Parachute = Load("parachute");
            public static readonly Bitmap Bulb = Load("bulb");

            static Bitmap Load(string name)
            {
                using (Stream stream = typeof(Layer).Assembly.GetManifestResourceStream("sprites." + name + ".png"))
                {
                    if (stream == null) return null;
                    using (var source = new Bitmap(stream))
                        return source.Clone(new Rectangle(0, 0, source.Width, source.Height), PixelFormat.Format32bppPArgb);
                }
            }
        }

        static bool DrawPhotoBulb(Graphics target, float x, float y, Color colour, float brightness, float scale)
        {
            Bitmap bulb = ChristmasSprites.Bulb;
            if (bulb == null) return false;
            using (var ellipse = new GraphicsPath())
            {
                ellipse.AddEllipse(x - 12 * scale, y + scale, 24 * scale, 25 * scale);
                using (var halo = new PathGradientBrush(ellipse))
                {
                    halo.CenterColor = Color.FromArgb((int)(135 * brightness), colour);
                    halo.SurroundColors = new[] { Color.FromArgb(0, colour) };
                    target.FillPath(halo, ellipse);
                }
            }
            float exposure = 0.42f + 0.58f * brightness;
            var tint = new ColorMatrix();
            tint.Matrix00 = exposure * (0.50f + 0.50f * colour.R / 255);
            tint.Matrix11 = exposure * (0.50f + 0.50f * colour.G / 255);
            tint.Matrix22 = exposure * (0.64f + 0.36f * colour.B / 255);
            int height = Math.Max(1, (int)Math.Round(20 * scale));
            int width = Math.Max(1, (int)Math.Round(height * bulb.Width / (float)bulb.Height));
            using (var attributes = new ImageAttributes())
            {
                attributes.SetColorMatrix(tint);
                target.DrawImage(bulb, new Rectangle((int)Math.Round(x - width / 2f), (int)Math.Round(y), width, height),
                    0, 0, bulb.Width, bulb.Height, GraphicsUnit.Pixel, attributes);
            }
            return true;
        }

        void SpriteCell(Bitmap sheet, int columns, int rows, int column, int row, RectangleF destination)
        {
            int left = column * sheet.Width / columns, top = row * sheet.Height / rows;
            int right = (column + 1) * sheet.Width / columns, bottom = (row + 1) * sheet.Height / rows;
            g.DrawImage(sheet, destination, new RectangleF(left, top, right - left, bottom - top), GraphicsUnit.Pixel);
        }

        static int WalkFrame(float phase)
        {
            return (int)(Math.Abs(phase) * 8 / (2 * Math.PI)) % 8;
        }

        bool DrawSantaSprites(float phase)
        {
            Bitmap sleigh = ChristmasSprites.Sleigh, deer = ChristmasSprites.Reindeer;
            if (sleigh == null || deer == null) return false;
            float gallop = phase * 12;
            int stride = (int)gallop;
            using (var rein = new Pen(Color.FromArgb(118, 80, 52), 1.4f))
                for (int i = 0; i < 4; i++)
                {
                    float x = 25 + i * 57, y = -79 + (float)Math.Sin((gallop + i * 2) * Math.PI / 4) * 3;
                    int frame = (stride + i * 2) % 8;
                    g.DrawLine(rein, -14, -43, x + 47, y + 34);
                    SpriteCell(deer, 4, 2, frame % 4, frame / 4, new RectangleF(x, y, 81, 81));
                }
            int crop = sleigh.Width * 980 / 2172;
            g.DrawImage(sleigh, new RectangleF(-101, -73, 128, 94),
                new RectangleF(0, 0, crop, sleigh.Height), GraphicsUnit.Pixel);
            return true;
        }

        bool DrawKidSprite(SnowmanBuild.Kid kid, float x, float y, float scale)
        {
            Bitmap sheet;
            int columns = 4, rows, column, row;
            int phase = WalkFrame(kid.WalkPhase);
            if (kid.Pose == SnowmanBuild.Walk || kid.Pose == SnowmanBuild.Stand)
            {
                if (kid.Pose == SnowmanBuild.Stand) phase = 2;
                bool small = kid.Look == 2;
                sheet = small ? ChristmasSprites.SmallWalk : ChristmasSprites.Walk;
                rows = small ? 2 : 4;
                row = (small ? 0 : kid.Look * 2) + phase / 4;
                column = phase % 4;
            }
            else
            {
                sheet = ChristmasSprites.Children;
                rows = 3;
                row = kid.Look;
                column = kid.Pose == SnowmanBuild.Push || kid.Pose == SnowmanBuild.Pat || kid.Pose == SnowmanBuild.Sad ? 2 : 3;
            }
            if (sheet == null) return false;
            var state = g.Save();
            g.TranslateTransform(x, y);
            g.ScaleTransform(kid.Dir * scale, scale);
            if (kid.Pose == SnowmanBuild.Throw && kid.ThrowT >= 0)
                g.RotateTransform((float)Math.Sin(kid.ThrowT * 8) * 10);
            var bounds = new RectangleF(-17, -38, 34, 38);
            Bitmap walk = kid.Look == 2 ? ChristmasSprites.SmallWalk : ChristmasSprites.Walk;
            if (kid.Pose == SnowmanBuild.Push && walk != null)
            {
                var boots = g.Save();
                g.SetClip(new RectangleF(-17, -10, 34, 10), CombineMode.Intersect);
                SpriteCell(walk, 4, kid.Look == 2 ? 2 : 4, phase % 4,
                    (kid.Look == 2 ? 0 : kid.Look * 2) + phase / 4, bounds);
                g.Restore(boots);
                g.SetClip(new RectangleF(-17, -38, 34, 28), CombineMode.Intersect);
            }
            SpriteCell(sheet, columns, rows, column, row, bounds);
            g.Restore(state);
            return true;
        }

        bool DrawNisseSprite(Nisse n)
        {
            int personality = n.Personality;
            Bitmap sheet = personality == 0 ? ChristmasSprites.Nisse :
                personality == 1 ? ChristmasSprites.GreenNisse : ChristmasSprites.OtherNisser;
            if (sheet == null) { sheet = ChristmasSprites.Nisse; personality = 0; }
            if (sheet == null) return false;
            int frame = n.State == 0 ? WalkFrame(n.WalkPhase) : 0;
            int row = frame / 4 + (personality == 3 ? 2 : 0);
            float width = NisseWidths[personality];
            var pose = g.Save();
            if (n.State == 2) g.RotateTransform((float)Math.Sin(n.T * 7) * (personality == 3 ? 4 : 7));
            if (n.Fetch != null && n.GiftPickup > 0)
            {
                float bend = (float)Math.Sin(n.GiftPickup * Math.PI);
                g.ScaleTransform(1, 1 - 0.18f * bend);
                g.RotateTransform(20 * bend);
            }
            int rows = personality >= 2 ? 4 : 2;
            var bounds = new RectangleF(-width / 2, -53, width, 54);
            int gift = n.CarriesGift && n.State != 2 ? Array.IndexOf(Gifts, n.Gift) : -1;
            if (gift >= 0)
            {
                var boots = g.Save();
                g.SetClip(new RectangleF(-width / 2, -19, width, 20), CombineMode.Intersect);
                SpriteCell(sheet, 4, rows, frame % 4, row, bounds);
                g.Restore(boots);

                float lift = n.State == 0 ? (float)Math.Sin(n.WalkPhase * 2) * 0.7f : 0;
                var anchor = NisseGiftAnchor(personality);
                var hold = g.Save();
                g.TranslateTransform(0, lift);
                if (!DrawGiftSprite(g, gift, anchor.X, anchor.Y, 0.9f))
                    DrawWrappedGift(g, gift, anchor.X, anchor.Y, 0.9f);
                g.SetClip(new RectangleF(-width / 2, -54, width, 35 - lift), CombineMode.Intersect);
                SpriteCell(sheet, 4, rows, NisseGripFrames[personality], personality == 3 ? 2 : 0, bounds);
                g.Restore(hold);
            }
            else SpriteCell(sheet, 4, rows, frame % 4, row, bounds);
            g.Restore(pose);
            return true;
        }

        static bool DrawGiftSprite(Graphics target, int gift, float center, float bottom, float scale)
        {
            Bitmap sheet = ChristmasSprites.Gifts;
            if (sheet == null) return false;
            float w = sheet.Width / 2, h = sheet.Height / 2;
            target.DrawImage(sheet, new RectangleF(center - 7.5f * scale, bottom - 15 * scale, 15 * scale, 15 * scale),
                new RectangleF(gift % 2 * w, gift / 2 * h, w, h), GraphicsUnit.Pixel);
            return true;
        }

        // Atlas coordinates are in source pixels. The cutting edge stays at
        // +72 on every model, including when the layer transform reflects it.
        sealed class PlowPhoto
        {
            public readonly int Top, Ground, BeaconX, BeaconY, StackX, StackY, SaltX, SaltY;
            public readonly float Scale, Left;
            public readonly int[] Wheels;

            public PlowPhoto(int top, int ground, float scale, int blade, int beaconX, int beaconY,
                int stackX, int stackY, int saltX, int saltY, params int[] wheels)
            {
                Top = top; Ground = ground; Scale = scale; Left = 72 - blade * scale;
                BeaconX = beaconX; BeaconY = beaconY;
                StackX = stackX; StackY = stackY; SaltX = saltX; SaltY = saltY;
                Wheels = wheels;
            }
        }

        // Each wheel has a hub centre and a rolling radius. The tractor's
        // larger rear wheels make fewer revolutions over the same distance.
        static readonly PlowPhoto[] Fleet = {
            null,
            new PlowPhoto(0, 483, 0.245f, 990, 651,113, 518,143, 58,434,
                202,422,61, 345,422,61, 648,423,60),
            new PlowPhoto(512, 1014, 0.18f, 977, 492,568, 550,598, 65,958,
                302,881,132, 651,922,92),
            new PlowPhoto(1024, 1472, 0.255f, 993, 605,1102, 510,1094, 50,1421,
                176,1404,68, 318,1404,68, 728,1405,67)
        };

        PlowPhoto CurrentPhoto
        {
            get { return c.Christmas && c.Plow.Model != 0 && ChristmasSprites.Fleet != null ? Fleet[c.Plow.Model] : null; }
        }

        void DrawFleetPlow(PlowPhoto photo)
        {
            Bitmap sheet = ChristmasSprites.Fleet;
            float k = photo.Scale;
            var body = new RectangleF(photo.Left, -photo.Ground*k, sheet.Width*k, sheet.Height*k);
            g.DrawImage(sheet, new RectangleF(body.X, body.Y + photo.Top*k, body.Width, 512*k),
                new RectangleF(0, photo.Top, sheet.Width, 512), GraphicsUnit.Pixel);
            // Lettering must stay readable when the vehicle heads left.
            if (c.Plow.Model != 2)
            {
                bool volvo = c.Plow.Model == 1;
                var state = g.Save();
                g.TranslateTransform(body.X + (volvo ? 733 : 775)*k, body.Y + (volvo ? 301 : 1253)*k);
                g.ScaleTransform(plowDir*k, k);
                float half = volvo ? 27 : 31;
                using (var badge = new SolidBrush(Color.FromArgb(36, 36, 39)))
                using (var font = new Font(FontFamily.GenericSansSerif, volvo ? 13 : 10, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    var plate = new RectangleF(-half, -8, 2*half, 16);
                    g.FillRectangle(badge, plate);
                    format.FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.NoClip;
                    g.DrawString(volvo ? "VOLVO" : "KENWORTH", font, Brushes.White, plate, format);
                }
                g.Restore(state);
            }
            for (int i = 0; i < photo.Wheels.Length; i += 3)
            {
                float radius = photo.Wheels[i+2];
                DrawPlowWheel(sheet, body, photo.Wheels[i]/(float)sheet.Width,
                    photo.Wheels[i+1]/(float)sheet.Height, 0.83f*radius/sheet.Width, 10/(radius*k));
            }
            DrawPlowBeacon(body.X + photo.BeaconX*k, body.Y + photo.BeaconY*k);
        }

        bool DrawPlowSprite(float load)
        {
            PlowPhoto photo = CurrentPhoto;
            if (photo != null)
            {
                DrawFleetPlow(photo);
                DrawSnowBank(load);
                DrawSnowAtBlade(load);
                return true;
            }
            Bitmap sprite = ChristmasSprites.Plow;
            if (sprite == null) return false;
            float bounce = (float)Math.Sin(c.Plow.Wheel * 2) * 0.9f;
            const float width = 176;
            float height = width * sprite.Height / sprite.Width;
            var body = new RectangleF(-100, -height * 0.936f + bounce, width, height);
            g.DrawImage(sprite, body);
            DrawSaltSpreader(body);
            DrawPlowWheel(sprite, body, 0.196f, 0.784f);
            DrawPlowWheel(sprite, body, 0.574f, 0.793f);
            DrawPlowBeacon(body.X + body.Width * 0.535f, body.Y + body.Height * 0.097f);
            DrawSnowBank(load);
            DrawSnowAtBlade(load);
            return true;
        }

        void DrawSaltSpreader(RectangleF body)
        {
            float x = body.Left + 6, y = body.Bottom - 14;
            using (var bracket = new Pen(Color.FromArgb(78, 80, 84), 2f))
                g.DrawLine(bracket, x + 7, y - 9, x, y);
            using (var motor = new SolidBrush(Color.FromArgb(58, 60, 63)))
                g.FillRectangle(motor, x - 3, y - 8, 6, 8);
            using (var disc = new SolidBrush(Color.FromArgb(130, 136, 140)))
                g.FillEllipse(disc, x - 8, y - 1, 16, 3);
            float spin = (float)Math.Cos(plowWheel * 11) * 5;
            using (var sheen = new Pen(Color.FromArgb(195, 199, 205), 1f))
                g.DrawLine(sheen, x, y, x + spin, y + 0.5f);
        }

        void DrawPlowBeacon(float x, float y)
        {
            double turn = c.Time * 13;
            float sweep = (float)Math.Sin(turn), facing = (float)Math.Max(0, Math.Cos(turn));
            using (var halo = new GraphicsPath())
            {
                halo.AddEllipse(x - 15, y - 11, 30, 22);
                using (var glow = new PathGradientBrush(halo))
                {
                    glow.CenterColor = Color.FromArgb(25 + (int)(140 * facing), 255, 175, 35);
                    glow.SurroundColors = new[] { Color.FromArgb(0, 255, 175, 35) };
                    g.FillPath(glow, halo);
                }
            }
            using (var core = new SolidBrush(Color.FromArgb(95 + (int)(155 * facing), 255, 231, 141)))
                g.FillEllipse(core, x + sweep * 1.5f - 2, y - 2.5f, 4, 5);
        }

        void DrawSnowBank(float load)
        {
            if (load <= 2) return;
            float bank = Math.Min(33, load * 1.15f);
            float toe = 92 + bank * 0.85f;
            using (var path = new GraphicsPath())
            {
                path.AddBezier(65, 1, 67, -bank, 78, -bank, toe, 1);
                path.CloseFigure();
                using (var snow = new LinearGradientBrush(new RectangleF(65, -bank, toe - 65, bank + 2),
                    Color.FromArgb(252, 254, 255), Color.FromArgb(185, 210, 232), LinearGradientMode.Vertical))
                    g.FillPath(snow, path);
                using (var shadow = new Pen(Color.FromArgb(158, 191, 212, 230), 1.2f))
                    g.DrawBezier(shadow, 67, -1, 69, -bank * 0.7f, 82, -bank * 0.5f, toe - 4, -1);
            }
        }

        void DrawSnowAtBlade(float load)
        {
            if (load <= 5) return;
            float bank = Math.Min(24, load * 0.72f);
            using (var edge = new Pen(Color.FromArgb((int)Math.Min(190, load * 7), 228, 243, 254), 1.8f))
            {
                edge.StartCap = edge.EndCap = LineCap.Round;
                g.DrawBezier(edge, 61, -bank * 0.75f, 64, -bank * 0.63f, 68, -2, 77, 0);
            }
            // Flecks approach the blade at ground level, then travel up the curved face.
            for (int i = 0; i < 9; i++)
            {
                float progress = (float)((c.Time * 2.2 + i / 9.0) % 1);
                float x = 97 - 36 * progress;
                float y = -1 - bank * progress * progress;
                float size = 1.4f + (i % 3) * 0.6f;
                int alpha = (int)(240 * Math.Min(1, Math.Min(progress, 1 - progress) * 10));
                using (var snow = new SolidBrush(Color.FromArgb(alpha, 252, 254, 255)))
                {
                    g.FillEllipse(snow, x, y, size, size);
                }
            }
        }

        void DrawPlowWheel(Bitmap sprite, RectangleF body, float horizontal, float vertical,
            float hub = 0.04f, float speed = 1)
        {
            float radius = body.Width * hub;
            var wheel = g.Save();
            g.TranslateTransform(body.X + body.Width * horizontal, body.Y + body.Height * vertical);
            g.RotateTransform(c.Plow.Wheel * speed * 180f / (float)Math.PI);
            var square = new RectangleF(-radius, -radius, 2 * radius, 2 * radius);
            using (var circle = new GraphicsPath())
            {
                circle.AddEllipse(square);
                g.SetClip(circle, CombineMode.Intersect);
                float sourceRadius = sprite.Width * hub;
                var source = new RectangleF(sprite.Width * horizontal - sourceRadius,
                    sprite.Height * vertical - sourceRadius, 2 * sourceRadius, 2 * sourceRadius);
                g.DrawImage(sprite, square, source, GraphicsUnit.Pixel);
            }
            g.Restore(wheel);
        }
    }
}
