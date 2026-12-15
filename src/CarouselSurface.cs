using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;

namespace JuleHygge
{
    // A rotating cone and cylindrical fascia share the same vertical axis as the mounts.
    sealed class CarouselSurface
    {
        internal const double Speed = Math.PI / 12;
        const int Center = 315;
        const int Samples = 2048;

        struct Pixel
        {
            public int X, Y, Row, Azimuth, Opacity;
        }

        readonly List<Pixel> pixels = new List<Pixel>();
        readonly List<int[]> strips = new List<int[]>();

        internal CarouselSurface(Bitmap market)
        {
            for (int y = 256; y <= 267; y++)
            {
                int row = MakeStrip(market, y, 291, 339, 3);
                for (int x = 286; x <= 345; x++)
                    Project(x, y, row, 32, 256);
            }

            // Preserve the silhouette against the sky, including the snow on the left stall.
            for (int y = 268; y <= 358; y++)
            {
                double radius = 20 + (y - 268) * 1.57;
                int span = (int)(radius * 0.39);
                int row = MakeStrip(market, Math.Min(y, 330), Center - span, Center + span, 5);
                for (int x = Center - (int)radius; x <= Center + (int)radius; x++)
                {
                    if (BehindStall(x, y)) continue;
                    int opacity = (int)Math.Min(256, (radius - Math.Abs(x - Center)) * 55);
                    Project(x, y, row, radius, opacity);
                }
            }

            // Project complete vertical columns. The outermost columns turn away from
            // the viewer continuously instead of stopping at a rectangular crop.
            int first = strips.Count;
            for (int y = 330; y <= 419; y++)
                MakeStrip(market, y, 316, 429, 6);
            const int radiusAtRim = 221;
            for (int x = 207; x < Center + radiusAtRim; x++)
            {
                double side = (x - Center) / (double)radiusAtRim;
                double depth = Math.Sqrt(1 - side * side);
                double top = 330 + 25 * (1 - depth);
                double bottom = 419 - 13 * (1 - depth);
                for (int y = (int)Math.Ceiling(top); y < bottom; y++)
                {
                    if (BehindStall(x, y)) continue;
                    double v = (y - top) / (bottom - top);
                    int row = first + (int)(v * 90);
                    int opacity = (int)(256 * Math.Min(1, Math.Min(v * 18, (1 - v) * 15)));
                    // The scalloped trim crosses the roof cloth, never the sky.
                    if (y < 356 && x > 434)
                        opacity = Math.Min(opacity, Math.Max(0, y - 332 - (x - 434) / 5) * 36);
                    Project(x, y, row, radiusAtRim, opacity);
                }
            }

            // The underside narrows continuously to the rim above the outer poles.
            for (int y = 400; y <= 437; y++)
            {
                int row = MakeStrip(market, y, 352, 411, 10);
                for (int x = 292; x < Center + radiusAtRim; x++)
                {
                    double side = (x - Center) / (double)radiusAtRim;
                    double depth = Math.Sqrt(1 - side * side);
                    int screenY = (int)Math.Round(405 + (y - 405) * depth);
                    if (screenY < 406 + 12 * depth) continue;
                    Project(x, screenY, row, radiusAtRim, 256);
                }
            }

            // Only the red deck between the fixed railing bars rotates.
            for (int y = 557; y <= 585; y++)
            {
                int row = MakeStrip(market, y, 401, 409, 12);
                for (int x = 374; x <= 487; x++)
                {
                    Color color = market.GetPixel(x, y);
                    if (color.R > 60 && color.R > color.G * 1.7)
                        Project(x, y, row, 215, 256);
                }
            }
        }

        static bool BehindStall(int x, int y)
        {
            // Trace the foreground snow, roof and overhanging eave in the source photograph.
            if (y < 330) return false;
            if (y < 354) return x < 198 + (y - 330) * 1.7;
            if (y < 378) return x < 239 + (y - 354) * 1.9;
            if (y < 386) return x < 284 - (y - 378) * 3;
            if (y < 396) return x < 260 + (y - 386) * 2.8;
            return x < 288;
        }

        void Project(int x, int y, int row, double radius, int opacity)
        {
            double azimuth = Math.Asin((x - Center) / radius);
            pixels.Add(new Pixel { X = x, Y = y, Row = row, Opacity = opacity,
                Azimuth = (int)(Samples * 256 * (1 + azimuth / (2 * Math.PI))) });
        }

        int MakeStrip(Bitmap source, int y, int left, int right, int repeats)
        {
            var strip = new int[Samples + 1];
            for (int i = 0; i < Samples; i++)
            {
                double phase = (double)i * repeats / Samples;
                double offset = Math.Abs(2 * (phase - Math.Floor(phase)) - 1);
                double sample = left + (right - left) * offset;
                int x = (int)sample;
                strip[i] = Interpolate(source.GetPixel(x, y).ToArgb(),
                    source.GetPixel(x + 1, y).ToArgb(), (int)((sample - x) * 256));
            }
            strip[Samples] = strip[0];
            strips.Add(strip);
            return strips.Count - 1;
        }

        static int Interpolate(int a, int b, int weight)
        {
            int redBlue = (((a & 0xff00ff) * (256 - weight) + (b & 0xff00ff) * weight) >> 8) & 0xff00ff;
            int green = (((a & 0xff00) * (256 - weight) + (b & 0xff00) * weight) >> 8) & 0xff00;
            return unchecked((int)0xff000000) | redBlue | green;
        }

        internal unsafe void Rotate(Bitmap frame, double seconds)
        {
            int advance = (int)((seconds * Speed / (2 * Math.PI) % 1) * Samples * 256);
            var data = frame.LockBits(new Rectangle(0, 0, frame.Width, frame.Height),
                ImageLockMode.ReadWrite, PixelFormat.Format32bppPArgb);
            try
            {
                foreach (Pixel point in pixels)
                {
                    int phase = point.Azimuth + advance;
                    int index = (phase >> 8) & (Samples - 1);
                    int[] strip = strips[point.Row];
                    int color = Interpolate(strip[index], strip[index + 1], phase & 255);
                    int* row = (int*)((byte*)data.Scan0 + point.Y * data.Stride);
                    row[point.X] = point.Opacity == 256 ? color : Interpolate(row[point.X], color, point.Opacity);
                }
            }
            finally { frame.UnlockBits(data); }
        }

        internal void DrawDrum(Graphics graphics, Bitmap source, double angle)
        {
            for (int x = -44; x <= 44; x++)
            {
                double phase = (Math.Asin(x / 45.0) + angle) * 4 / Math.PI;
                float sample = 36 * (float)(phase - Math.Floor(phase));
                graphics.DrawImage(source, new RectangleF(Center + x, 429, 1, 113),
                    new RectangleF(sample, 0, 1, 72), GraphicsUnit.Pixel);
            }
            using (var shade = new SolidBrush(Color.FromArgb(85, 40, 13, 4)))
                graphics.FillRectangle(shade, 271, 429, 89, 113);
        }
    }
}
