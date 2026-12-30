using System;
using System.Drawing.Drawing2D;

namespace JuleHygge
{
    partial class Layer
    {
        // RGB colours, premultiplied at draw time. A warm outer plume, a white-hot centre and cool inner stars.
        static readonly uint[] FireColours = { 0xffad52, 0xffda92, 0xfffbea, 0xff5545, 0x3676ff };

        unsafe void FireGlow(float x, float y, float radius, int light, uint colour, int first = 0, int end = int.MaxValue)
        {
            if (light <= 0) return;
            int left = Math.Max(first, (int)(x - radius)), right = Math.Min(Math.Min(end, W) - 1, (int)(x + radius));
            int top = Math.Max(0, (int)(y - radius)), bottom = Math.Min(H - 1, (int)(y + radius));
            float inv = 1 / (radius * radius);
            for (int j = top; j <= bottom; j++)
            {
                uint* row = (uint*)pixels + j * W;
                float dy = j + .5f - y, baseLight = 1 - dy * dy * inv;
                for (int i = left; i <= right; i++)
                {
                    float dx = i + .5f - x, brightness = baseLight - dx * dx * inv;
                    if (brightness <= 0) continue;
                    uint a = (uint)(light * brightness * brightness);
                    if (a == 0) continue;
                    uint d = row[i], rem = 255 - a;
                    uint rb = (colour & 0xff00ff) * a + (d & 0xff00ff) * rem;
                    uint ag = (0xff0000 | ((colour >> 8) & 255)) * a + ((d >> 8) & 0xff00ff) * rem;
                    row[i] = ((rb >> 8) & 0xff00ff) | (ag & 0xff00ff00);
                }
            }
        }

        // A precomputed, soft line profile gives the thin trails subpixel coverage.
        static readonly uint[][] Ink = BuildInk();
        static uint[][] BuildInk()
        {
            var ink = new uint[FireColours.Length][];
            for (int c = 0; c < ink.Length; c++) ink[c] = new uint[256];
            for (int c = 0; c < FireColours.Length; c++)
            for (uint a = 0; a < 256; a++)
            {
                uint rgb = FireColours[c];
                ink[c][a] = (a << 24) | ((((rgb & 0xff00ff) * a) >> 8) & 0xff00ff)
                    | ((((rgb & 0xff00) * a) >> 8) & 0xff00);
            }
            return ink;
        }

        static unsafe void Light(uint* pixel, uint src)
        {
            uint dst = *pixel;
            if (dst == 0) { *pixel = src; return; }
            uint rem = 256 - (src >> 24);
            uint rb = (((dst & 0xff00ff) * rem) >> 8) & 0xff00ff;
            uint ag = (((dst >> 8) & 0xff00ff) * rem) & 0xff00ff00;
            *pixel = src + (rb | ag);
        }

        // Saturated addition per channel, including alpha for the premultiplied overlay.
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        static unsafe void AddFire(uint* pixel, uint src)
        {
            uint dst = *pixel;
            if (dst == 0) { *pixel = src; return; }
            uint low = (dst & 0x7f7f7f7f) + (src & 0x7f7f7f7f);
            uint high = (dst ^ src) & 0x80808080;
            uint carry = ((dst & src) | (low & high)) & 0x80808080;
            *pixel = (low ^ high) | carry | (carry - (carry >> 7));
        }

        unsafe void Filament(float x, float y, float dx, float dy, int colour, int light, int first = 0, int end = int.MaxValue)
        {
            int steps = (int)Math.Max(Math.Abs(dx), Math.Abs(dy));
            if (steps < 1 || light < 2 || Math.Max(x, x + dx) < first - 2 || Math.Min(x, x + dx) > end + 2f) return;
            uint[] ink = Ink[colour];
            bool flat = Math.Abs(dx) >= Math.Abs(dy);
            int stride = flat ? W : 1;
            float sx = dx / steps, sy = dy / steps;
            for (int i = 0; i < steps; i++, x += sx, y += sy)
            {
                if (x < 1 || x >= W - 2 || y < 1 || y >= H - 2) continue;
                uint* q = (uint*)pixels + (int)y * W + (int)x;
                float f = flat ? y : x;
                int split = (int)((f - (int)f) * light);
                int column = (int)x;
                if (column > first && column < end - 1)
                {
                    AddFire(q, ink[light]);
                    AddFire(q + stride, ink[split]);
                    AddFire(q - stride, ink[light - split]);
                }
                else
                {
                    int offset = flat ? 0 : 1;
                    if (column >= first && column < end) AddFire(q, ink[light]);
                    if (column + offset >= first && column + offset < end) AddFire(q + stride, ink[split]);
                    if (column - offset >= first && column - offset < end) AddFire(q - stride, ink[light - split]);
                }
            }
        }

        static readonly float[] FlameWave = BuildFlameWave();
        static float[] BuildFlameWave()
        {
            var wave = new float[1024];
            for (int i = 0; i < wave.Length; i++)
                wave[i] = (float)Math.Sin(i * (2 * Math.PI / wave.Length));
            return wave;
        }

        static float FlameSin(float radians)
        {
            return FlameWave[(int)(radians * 162.97466f) & 1023];
        }

        void DrawFireworkTrails(float ox, float oy)
        {
            if (c.Plumes.Count == 0 && !c.Sparks.Exists(sp => sp.Comet)) return;
            g.Flush(FlushIntention.Sync);
            Mark(0, 0, W, H);
            PaintFirePixels(ox, oy);
        }

        void PaintFirePixels(float ox, float oy)
        {
            if (c.Plumes.Count > 0) DrawSmoke(ox, oy);
            // Each worker owns disjoint pixel columns. Join before GDI resumes.
            if (c.Sparks.Count >= 400 && Environment.ProcessorCount >= 4)
                System.Threading.Tasks.Parallel.For(0, 4, i => DrawStars(ox, oy, W * i / 4, W * (i + 1) / 4));
            else DrawStars(ox, oy, 0, W);
        }

        void DrawStars(float ox, float oy, int first, int end)
        {
            foreach (var sp in c.Sparks)
            {
                if (!sp.Comet) continue;
                float x = sp.X - ox, y = sp.Y - oy;
                float age = sp.Max - sp.Life;
                float size = sp.Size;
                float tail = sp.Gold ? 0 : Math.Min(age, (sp.Pearl ? .68f : 1.92f) * sp.Burn);
                float factor = (float)Math.Exp(sp.Drag * tail);
                float reach = tail == 0 ? 0 : (factor - 1) / sp.Drag;
                float dx = sp.VX * reach, dy = sp.VY * reach;
                float bend = sp.Gold ? 0 : sp.Gravity / sp.Drag * (reach - tail);
                float pad = 5 * size + 12 * S;
                float l = Math.Min(x, x - dx) - pad, r = Math.Max(x, x - dx) + pad;
                float t = Math.Min(y, y - dy) - pad, b = Math.Max(y, y - dy) + bend + pad;
                if (r < first || b < 0 || l >= end || t >= H) continue;
                float fade = Math.Min(1, sp.Life / (sp.Gold ? sp.Max : 1.45f));
                bool blue = sp.Colour == 4;
                if (sp.Pearl) fade = Math.Min(1, sp.Life / .35f);
                if (blue) fade *= Math.Min(1, .2f + age * .55f);
                uint colour = FireColours[sp.Colour];
                if (!sp.Gold)
                {
                    // Trace the path backwards in time under gravity and air drag.
                    const int steps = 9;
                    float dt = tail / steps, growth = (float)Math.Exp(dt * sp.Drag);
                    float lastX = x, lastY = y, terminal = sp.Gravity / sp.Drag;
                    float distance = 0, delta = (growth - 1) / sp.Drag;
                    float wind = (float)Math.Sin(sp.Drift + age * 1.5) * S * 4.3f;
                    float flutterRate = 1.2f + sp.Burn * 2;
                    float power = fade * (sp.Pearl ? 255 : 205 + sp.Burn * 50);
                    // A fixed pattern along the star's flight keeps hot grains attached to their
                    // emission times. Older material turns amber before going dark.
                    float frequency = 12 + sp.Drift * 2;
                    for (int j = 1; j <= steps; j++)
                    {
                        distance += delta;
                        delta *= growth;
                        float f = j / (float)steps;
                        float flutter = wind * f * (1 - f) * 4;
                        float curl = flutter * FlameSin(sp.Drift + j * flutterRate + age * 3);
                        flutter += curl * .42f;
                        float tx = x - sp.VX * distance + flutter;
                        float ty = y - (sp.VY - terminal) * distance - terminal * dt * j + .33f * curl;
                        int tint = sp.Colour;
                        if (!blue && sp.Colour != 3 && !sp.Pearl)
                        {
                            if (j == 1 || age < .24f) tint = 2;
                            else if (f > .78f) tint = 0;
                            else if (f > .46f) tint = 1;
                        }
                        float flicker = .88f + .12f * FlameSin((age - j * dt) * frequency + sp.Drift);
                        float energy = Math.Min(255, power * (1.32f - f * f) * flicker);
                        Filament(lastX, lastY, tx - lastX, ty - lastY, tint, (int)energy, first, end);
                        // Flecks of burning metal cool behind the star and break the perfect line.
                        if (j == 4 && sp.Burn > .76f)
                        {
                            float glint = (float)Math.Sin(age * 19 + sp.Drift * 11);
                            if (glint > 0)
                                FireGlow(tx + curl, ty + size * 2, size * 1.45f, (int)(210 * glint * fade), 0xffdfa0, first, end);
                        }
                        lastX = tx; lastY = ty;
                    }
                }
                else
                {
                    Filament(x, y, -sp.VX * .033f, -sp.VY * .033f, 0, (int)(175 * fade), first, end);
                }
                FireGlow(x, y, size * 2.85f, (int)(166 * fade), colour, first, end);
                FireGlow(x, y, size * 1.55f, (int)(245 * fade), colour, first, end);
                if (sp.Gold || sp.Colour < 3)
                    FireGlow(x, y, size * .72f, (int)(224 * fade), 0xfff9e9u, first, end);
            }
        }
    }
}
