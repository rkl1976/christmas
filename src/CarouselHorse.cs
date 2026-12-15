using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;

namespace JuleHygge
{
    // A rigid carving in local coordinates: nose towards -X, Y down, Z across.
    // Sweep round sections along each carved detail, then resolve visibility
    // per pixel. Both sides are rendered to preserve the staggered legs.
    sealed class CarouselHorse : IDisposable
    {
        const int W = 96, H = 64, Steps = 360;
        const int Ivory = 0xefd2ae, Gold = 0xffbb42, Leather = 0x692611;
        const int Mane = 0x291913, Black = 0x190f0c, Red = 0x741d14;
        readonly Bitmap[] views = new Bitmap[Steps];

        struct Section
        {
            public double X, Y, Z, R;
            public int Paint;
        }

        static void Carve(List<Section> model, int paint, params double[] path)
        {
            for (int i = 0; i < path.Length; i += 4)
            {
                int j = Math.Max(0, i - 4);
                double dx = path[i] - path[j], dy = path[i+1] - path[j+1], dz = path[i+2] - path[j+2];
                int n = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(dx*dx + dy*dy + dz*dz) * 1.6));
                for (int k = 1; k <= n; k++)
                {
                    double t = (double)k / n;
                    model.Add(new Section { X = path[j] + dx*t, Y = path[j+1] + dy*t,
                        Z = path[j+2] + dz*t, R = path[j+3] + (path[i+3] - path[j+3])*t, Paint = paint });
                }
            }
        }

        static List<Section> Model()
        {
            var m = new List<Section>();
            Carve(m, Ivory, -17,2,0,9, -5,2,0,9, 10,1,0,8.5, 16,2,0,9);
            Carve(m, Ivory, -19,-2,0,8, -20,-11,0,6.8, -24,-18,0,5.6);
            Carve(m, Ivory, -26,-18,0,5, -34,-12,0,3.8);
            Carve(m, 0xb77b5c, -35,-11,0,3);
            Carve(m, Mane, -27,-23,0,2, -20,-23,0,4, -15,-20,0,4.7,
                -12,-14,0,4.8, -10,-11,0,4, -5,-11,0,1);
            Carve(m, Mane, 21,0,0,3, 27,-3,0,4, 32,0,0,4.5, 36,7,0,4, 40,13,0,3, 44,12,0,1);
            Carve(m, Red, -6,-3,0,5, 8,-3,0,5);
            Carve(m, Leather, -8,-9,0,2.6, -3,-7,0,2.4, 8,-7,0,2.4, 14,-10,0,2);
            for (int s = -1; s <= 1; s += 2)
            {
                Carve(m, Ivory, -26,-22,s*2,2, -29,-28,s*3,0.5);
                Carve(m, Black, -29,-19,s*4.5,1.15);
                Carve(m, Black, -37,-11,s*1.9,0.86);
                Carve(m, Leather, -35,-15,s*3,1, -31,-10,s*3,1);
                Carve(m, Gold, -35,-15,s*3.6,0.5, -31,-10,s*3.6,0.55);
                Carve(m, Leather, -33,-12,s*3,0.75, -24,-16,s*5,0.9, -26,-22,s*4,1);
                Carve(m, Gold, -24,-16,s*5.7,1.3);
                Carve(m, Leather, -21,-5,s*6,1.3, -18,1,s*8,1.4, -9,-4,s*6,1);
                Carve(m, Gold, -18,1,s*9,1.5);
                Carve(m, Red, -6,-3,s*6,3, -4,0,s*7,3, 9,0,s*7,3, 12,-4,s*6,2.5);
                Carve(m, Gold, -7,-6,s*6,1, -6,3,s*8,0.9, 8,4,s*8,0.9, 13,-5,s*6,1);
                Carve(m, Leather, -6,-4,s*9,1.5, -9,8,s*7,1);
                Carve(m, Gold, -6,-2,s*10,1.2);
                for (int i = 0; i < 3; i++)
                {
                    int color = i == 1 ? 0xb46a1f : Mane;
                    Carve(m, color, -23,-24,s*3,1, -18,-21+i*2,s*5,1.5, -14,-21+i*3,s*5,1.5,
                        -10,-17+i*3,s*4,1.3, -6,-18+i*3,s*2,0.5);
                    Carve(m, color, 22,-1,s*2,1.3, 28,-5+i*2,s*4,1.5, 34,0+i*3,s*4,1.6,
                        39,8+i*3,s*3,1.4, 43,7+i*3,s*1,0.5);
                }
                // Bent forelegs and extended hind legs, with gilt hoof bands.
                Carve(m, Ivory, -16,4,s*4,4, -23,6+s,s*5,3.8, -32+s*2,2+s*2,s*5,2.9,
                    -34+s*2,3+s*2,s*5,2.5, -38+s*2,10+s*2,s*5,1.9);
                Carve(m, Gold, -38+s*2,10+s*2,s*5,2.45);
                Carve(m, Black, -39+s*2,12+s*2,s*5,2, -38+s*2,15+s*2,s*5,2.6);
                Carve(m, Ivory, 14,3,s*4,4.6, 12,9,s*5,3.6, 27-s*2,12+s,s*5,2.4, 34-s*3,21+s,s*5,1.7);
                Carve(m, Gold, 34-s*3,21+s,s*5,2.45);
                Carve(m, Black, 35-s*3,23+s,s*5,2, 37-s*3,25+s,s*5,2.5);
            }
            return m;
        }

        readonly int[] paint = new int[180*120];

        internal CarouselHorse(Bitmap source)
        {
            for (int y = 0; y < source.Height; y++)
                for (int x = 0; x < source.Width; x++)
                    paint[y*180+x] = source.GetPixel(x,y).ToArgb();
        }

        // Project the original gilding onto both flanks in model space.
        // Leave the muzzle, chest and narrow edges to the carved materials.
        void ApplyPaint(double sin, double cos)
        {
            for (int y = 4; y < 84; y++)
                for (int x = 0; x < 2*W; x++)
                {
                    int p = y*2*W+x;
                    if (depth[p] == 0) continue;
                    double dx = x+0.5-W, dz = depth[p]-100;
                    int u = (int)(90 + dx*sin - dz*cos);
                    if (u < 0 || u >= 180) continue;
                    int texel = paint[(y-4)*180+u];
                    double flank = Math.Abs(dx*cos + dz*sin);
                    int weight = (int)((uint)texel >> 24);
                    weight = (int)(weight * Math.Min(0.84, flank*0.095) * Math.Min(1, (84-y)*0.125));
                    int c = pixels[p];
                    int rb = (((texel & 0xff00ff)*weight + (c & 0xff00ff)*(256-weight)) >> 8) & 0xff00ff;
                    int green = (((texel & 0xff00)*weight + (c & 0xff00)*(256-weight)) >> 8) & 0xff00;
                    pixels[p] = rb | green;
                }
        }

        readonly List<Section> model = Model();
        readonly double[] depth = new double[W*H*4];
        readonly int[] pixels = new int[W*H*4];

        // Supersample at twice the display resolution. Light from above and in front.
        unsafe Bitmap Render(int index)
        {
            double angle = index * 2 * Math.PI / Steps;
            double sin = Math.Sin(angle), cos = Math.Cos(angle);
            Array.Clear(depth, 0, depth.Length);
            Array.Clear(pixels, 0, pixels.Length);
            foreach (Section part in model)
            {
                double cx = W + 2*(part.X*sin + part.Z*cos);
                double cy = H + 2*part.Y;
                double cz = 100 + 2*(part.Z*sin - part.X*cos);
                double radius = 2*part.R;
                for (int y = (int)(cy-radius); y < cy+radius; y++)
                {
                    double dy = y + 0.5 - cy;
                    double rr = radius*radius - dy*dy;
                    for (int x = (int)(cx-radius); x < cx+radius; x++)
                    {
                        double dx = x + 0.5 - cx;
                        if (dx*dx >= rr) continue;
                        double dz = Math.Sqrt(rr - dx*dx);
                        int p = y*W*2+x;
                        if (cz+dz <= depth[p]) continue;
                        depth[p] = cz+dz;
                        double light = 0.42 + 0.65*Math.Max(0, (0.72*dz - 0.69*dy)/radius);
                        double spec = Math.Max(0, (0.93*dz - 0.367*dy)/radius);
                        spec *= spec;
                        spec *= spec;
                        spec *= spec;
                        int gloss = (int)(spec*spec*(part.Paint == Gold ? 120 : 37));
                        int r = Math.Min(255, gloss + (int)((part.Paint >> 16)*light));
                        int g = Math.Min(255, gloss + (int)(((part.Paint >> 8)&255)*light));
                        int b = Math.Min(255, gloss + (int)((part.Paint&255)*light));
                        pixels[p] = (r << 16) | (g << 8) | b;
                    }
                }
            }
            ApplyPaint(sin, cos);
            var image = new Bitmap(W,H,PixelFormat.Format32bppPArgb);
            var bits = image.LockBits(new Rectangle(0,0,W,H),ImageLockMode.WriteOnly,image.PixelFormat);
            try
            {
                for (int y = 0; y < H; y++)
                {
                    int* row = (int*)((byte*)bits.Scan0 + y*bits.Stride);
                    for (int x = 0; x < W; x++)
                    {
                        int a=0, r=0, g=0, b=0;
                        for (int k = 0; k < 4; k++)
                        {
                            int c = pixels[(2*y+k/2)*2*W + 2*x + k%2];
                            if (c == 0) continue;
                            a += 255;
                            r += c >> 16;
                            g += (c >> 8)&255;
                            b += c&255;
                        }
                        row[x] = ((a/4)<<24) | ((r/4)<<16) | ((g/4)<<8) | (b/4);
                    }
                }
            }
            finally { image.UnlockBits(bits); }
            return image;
        }

        internal void Draw(Graphics g, float x, float y, double phase)
        {
            int index = (int)Math.Round(phase * Steps / (2 * Math.PI)) % Steps;
            if (views[index] == null) views[index] = Render(index);
            float scale = (float)(0.91 + 0.14*Math.Sin(phase));
            float width = W * scale;
            g.DrawImage(views[index], x-width/2, y-H*scale/2, width, H*scale);
        }

        public void Dispose()
        {
            foreach (Bitmap view in views) if (view != null) view.Dispose();
        }
    }
}
