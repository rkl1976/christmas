using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace JuleHygge
{
    sealed class ChristmasMarket : Form
    {
        const int SceneWidth = 1280, SceneHeight = 720;
        const int WheelX = 918, WheelY = 223;
        const float CabinOrbitRadius = 265;
        const int StandAxleY = 16;

        readonly Stopwatch clock = new Stopwatch();
        readonly Timer timer = new Timer { Interval = 83 };
        readonly Bitmap landscape = new Bitmap(SceneWidth, SceneHeight, PixelFormat.Format32bppPArgb);
        readonly Bitmap frame = new Bitmap(SceneWidth, SceneHeight, PixelFormat.Format32bppPArgb);
        Bitmap rim;
        Bitmap cabin;
        Bitmap stand;
        Bitmap lanterns;
        readonly CarouselHorse horse;
        Bitmap drum;
        readonly CarouselSurface carousel;

        [StructLayout(LayoutKind.Sequential)]
        struct BitmapHeader
        {
            public int Size, Width, Height;
            public short Planes, BitCount;
            public int Compression, SizeImage, XPelsPerMeter, YPelsPerMeter, ColorsUsed, ColorsImportant;
        }

        [DllImport("gdi32.dll")]
        static extern int StretchDIBits(IntPtr dc, int x, int y, int width, int height,
            int sourceX, int sourceY, int sourceWidth, int sourceHeight, IntPtr bits,
            ref BitmapHeader header, uint usage, uint operation);
        internal ChristmasMarket()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            DoubleBuffered = true;
            SetStyle(ControlStyles.Opaque, true);
            timer.Tick += delegate { Invalidate(); };
            try
            {
                using (var square = LoadPhoto("square.png", SceneWidth, SceneHeight))
                using (var g = Graphics.FromImage(landscape))
                    g.DrawImageUnscaled(square, 0, 0);
                carousel = new CarouselSurface(landscape);
                drum = landscape.Clone(new Rectangle(316, 420, 38, 72), landscape.PixelFormat);
                // Keep the source artwork for the moving trim, but remove the original
                // stationary poles, horses and outer lights from the background itself.
                using (var facades = LoadPhoto("facades.png", SceneWidth, SceneHeight))
                using (var g = Graphics.FromImage(landscape))
                using (var backdrop = new GraphicsPath())
                {
                    backdrop.AddPolygon(new Point[] {
                        new Point(413, 316), new Point(556, 316), new Point(556, 538),
                        new Point(380, 540), new Point(290, 543), new Point(274, 535),
                        new Point(265, 530), new Point(270, 512), new Point(254, 500),
                        new Point(262, 486), new Point(247, 480), new Point(255, 462),
                        new Point(256, 444), new Point(297, 445), new Point(297, 438),
                        new Point(356, 438), new Point(414, 434), new Point(466, 428),
                        new Point(466, 385)
                    });
                    g.SetClip(backdrop);
                    g.DrawImageUnscaled(facades, 0, 0);
                }
                stand = LoadPhoto("stand.png", 530, 356);
                lanterns = LoadPhoto("lanterns.png", 432, 288);
                rim = LoadPhoto("rim.png", 684, 684);
                using (var paint = LoadPhoto("horse.png", 180, 120))
                    horse = new CarouselHorse(paint);
                cabin = LoadPhoto("cabin.png", 82, 78);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        static Bitmap LoadPhoto(string name, int width, int height)
        {
            using (Stream stream = typeof(ChristmasMarket).Assembly.GetManifestResourceStream("market." + name))
            {
                if (stream == null) throw new InvalidOperationException("Missing Christmas market image: " + name);
                using (var photo = Image.FromStream(stream))
                {
                    var resized = new Bitmap(width, height, PixelFormat.Format32bppPArgb);
                    using (var g = Graphics.FromImage(resized))
                    {
                        g.CompositingMode = CompositingMode.SourceCopy;
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(photo, new Rectangle(0, 0, width, height), 0, 0, photo.Width, photo.Height, GraphicsUnit.Pixel);
                    }
                    return resized;
                }
            }
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        internal void ShowMarket()
        {
            Show();
            clock.Start();
            timer.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Dispose();
                if (drum != null) drum.Dispose();
                if (horse != null) horse.Dispose();
                if (cabin != null) cabin.Dispose();
                if (rim != null) rim.Dispose();
                if (lanterns != null) lanterns.Dispose();
                if (stand != null) stand.Dispose();
                frame.Dispose();
                landscape.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (ClientSize.Width == 0 || ClientSize.Height == 0) return;
            double time = clock.Elapsed.TotalSeconds;
            using (var g = Graphics.FromImage(frame))
            {
                g.CompositingMode = CompositingMode.SourceCopy;
                g.DrawImageUnscaled(landscape, 0, 0);
                g.CompositingMode = CompositingMode.SourceOver;

                DrawWheel(g, time * 0.064);
                DrawCarousel(g, time);
            }

            carousel.Rotate(frame, time);
            var header = new BitmapHeader
            {
                Size = Marshal.SizeOf(typeof(BitmapHeader)),
                Width = SceneWidth,
                Height = -SceneHeight,
                Planes = 1,
                BitCount = 32
            };
            var pixels = frame.LockBits(new Rectangle(0, 0, SceneWidth, SceneHeight),
                ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            try
            {
                IntPtr dc = e.Graphics.GetHdc();
                try
                {
                    float scale = Math.Max(ClientSize.Width / (float)SceneWidth, ClientSize.Height / (float)SceneHeight);
                    int width = (int)Math.Ceiling(SceneWidth * scale);
                    int height = (int)Math.Ceiling(SceneHeight * scale);
                    StretchDIBits(dc, (ClientSize.Width - width) / 2, (ClientSize.Height - height) / 2, width, height,
                        0, 0, SceneWidth, SceneHeight, pixels.Scan0, ref header, 0, 0x00CC0020);
                }
                finally { e.Graphics.ReleaseHdc(dc); }
            }
            finally { frame.UnlockBits(pixels); }
        }

        // Keep the moving mounts behind the fixed trees, railing and market stalls.
        static readonly Point[] CarouselOpening = {
            new Point(256, 444), new Point(297, 445), new Point(297, 438),
            new Point(356, 438), new Point(414, 434), new Point(466, 428),
            new Point(466, 402), new Point(526, 402), new Point(526, 536),
            new Point(380, 540), new Point(290, 543), new Point(274, 535),
            new Point(265, 530), new Point(270, 512), new Point(254, 500),
            new Point(262, 486), new Point(247, 480), new Point(255, 462)
        };

        void DrawCarousel(Graphics g, double seconds)
        {
            var state = g.Save();
            using (var opening = new GraphicsPath())
            {
                opening.AddPolygon(CarouselOpening);
                g.SetClip(opening);
            }
            g.SmoothingMode = SmoothingMode.AntiAlias;
            double angle = seconds * CarouselSurface.Speed;
            DrawHorses(g, angle, false);

            carousel.DrawDrum(g, drum, angle);
            DrawHorses(g, angle, true);

            g.Restore(state);
        }

        void DrawHorses(Graphics g, double angle, bool front)
        {
            const int count = 10;
            using (var pole = new Pen(Color.FromArgb(152, 86, 23), 3))
            using (var shine = new Pen(Color.FromArgb(255, 219, 127), 1))
            {
                // Draw the mounts farthest from the camera first.
                for (int index = 0; index < count / 2; index++)
                {
                    double step = 2 * Math.PI / count;
                    int rank = front ? index : count / 2 - 1 - index;
                    int slot = rank % 2 == 0 ? rank / 2 : count / 2 - 1 - rank / 2;
                    if (angle % step > step / 2) slot = count / 2 - 1 - slot;
                    double phase = angle % step + slot * step;
                    if (!front) phase += Math.PI;
                    float depth = (float)Math.Sin(phase);
                    float x = 315 + 184 * (float)Math.Cos(phase);
                    float y = 494 + 12 * depth + 4 * (float)Math.Sin(6 * phase);
                    if (x + 51 < 245) continue;
                    g.DrawLine(pole, x, 400, x, 544);
                    g.DrawLine(shine, x - 0.5f, 400, x - 0.5f, 544);

                    horse.Draw(g, x, y, phase);
                }
            }
        }

        void DrawWheel(Graphics g, double angle)
        {
            // Keep each upright cabin inside the rim throughout the revolution.
            // Their orbit leaves room for the corners, not just the cabin centers.
            const int cabinCount = 18;
            using (var bracket = new Pen(Color.FromArgb(58, 52, 48), 3f))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                for (int i = 0; i < cabinCount; i++)
                {
                    double position = angle + i * (2 * Math.PI / cabinCount);
                    float dx = (float)Math.Cos(position);
                    float dy = (float)Math.Sin(position);
                    float x = WheelX + CabinOrbitRadius * dx;
                    float hookY = WheelY + CabinOrbitRadius * dy - 31;
                    g.DrawLine(bracket, WheelX + 316 * dx, WheelY + 316 * dy, x, hookY);
                    g.DrawImage(cabin, x - cabin.Width / 2f, hookY - 4, cabin.Width, cabin.Height);
                }
            }
            // The front spokes pass over the cabins and their hangers.
            var state = g.Save();
            g.TranslateTransform(WheelX, WheelY);
            g.RotateTransform((float)(angle * 180 / Math.PI));
            g.InterpolationMode = InterpolationMode.Bilinear;
            // The photographed hub sits slightly above and left of the center of the image.
            g.DrawImage(rim, new Rectangle(-338, -334, rim.Width, rim.Height));
            g.Restore(state);

            // The fixed support and boarding platform stand in front of the wheel assembly.
            g.DrawImageUnscaled(stand, WheelX - stand.Width / 2, WheelY - StandAxleY);
            // Restore the original market roofline in front of the ride.
            using (var roof = new GraphicsPath())
            {
                roof.AddPolygon(new Point[] {
                    new Point(500, 449), new Point(603, 437), new Point(619, 445),
                    new Point(650, 435), new Point(682, 409), new Point(720, 414),
                    new Point(802, 419), new Point(868, 472), new Point(882, 503),
                    new Point(890, 606), new Point(500, 606)
                });
                g.SetClip(roof);
                g.DrawImageUnscaled(landscape, 0, 0);
                g.ResetClip();
            }
            g.DrawImageUnscaled(lanterns, 826, 343);
        }
    }
}
