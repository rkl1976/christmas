using System;

namespace JuleHygge
{
    partial class Layer
    {
        // Tileable value noise. Build only on the first launch, outside the app's weather RNG.
        static class SmokeField
        {
            public static readonly byte[] Density = Build();

            static byte[] Build()
            {
                var rng = new Random(1983);
                var result = new byte[256 * 256];
                var values = new float[result.Length];
                for (int period = 64; period >= 2; period /= 2)
                {
                    int n = 256 / period;
                    var grid = new float[n * n];
                    for (int i = 0; i < grid.Length; i++)
                        grid[i] = (float)((rng.NextDouble() - .5) * 29 * Math.Sqrt(period));
                    for (int y = 0; y < 256; y++)
                    {
                        int a = y / period * n, b = (a + n) % grid.Length;
                        float fy = (y % period) / (float)period;
                        fy = fy * fy * (3 - 2 * fy);
                        for (int x = 0; x < 256; x++)
                        {
                            int l = x / period, r = (l + 1) % n;
                            float fx = (x % period) / (float)period;
                            fx = fx * fx * (3 - 2 * fx);
                            values[y * 256 + x] += (1 - fy) * (grid[a + l] * (1 - fx) + grid[a + r] * fx)
                                + fy * (grid[b + l] * (1 - fx) + grid[b + r] * fx);
                        }
                    }
                }
                for (int i = 0; i < result.Length; i++)
                    result[i] = (byte)Math.Max(0, Math.Min(255, 115 + values[i]));
                return result;
            }
        }

        // Each shell lights earlier smoke as well as its own. The light dies before the smoke.
        uint[] haze;
        unsafe void DrawSmoke(float ox, float oy)
        {
            byte[] noise = SmokeField.Density;
            // Smoke has no pixel-sized details. Resolve overlapping plumes once on a coarse grid.
            int columns = (W + 7) / 8, rows = (H + 7) / 8;
            if (haze == null || haze.Length != columns * rows) haze = new uint[columns * rows];
            else Array.Clear(haze, 0, haze.Length);
            fixed (uint* field = haze)
            {
                foreach (var cloud in c.Plumes)
                {
                    float age = (float)(c.Time - cloud.Born);
                    float s = cloud.Scale, phase = cloud.Phase;
                    float x = cloud.X - ox + s * age * (19 + 6 * (float)Math.Sin(phase));
                    float y = cloud.Y - oy - s * age * (cloud.Ground ? 34 : 15);
                    float width = s * (cloud.Ground ? 55 + 53 * age : 100 + 87 * age);
                    float height = width * (cloud.Ground ? .58f : .79f);
                    if (x + width < 0 || y + height < 0 || x - width >= W || y - height >= H) continue;
                    float illumination = 0;
                    foreach (var light in c.Plumes)
                    {
                        float elapsed = (float)(c.Time - light.Born);
                        if (elapsed > .9f) continue;
                        float dx = light.X - ox - x, dy = light.Y - oy - y;
                        float intensity = (float)Math.Exp(-5 * elapsed);
                        illumination += intensity / (1 + (dx * dx + dy * dy) / (140000 * s * s));
                    }
                    illumination = Math.Min(1, illumination);
                    float opacity = (1 - age / 5) * ((cloud.Ground ? .39f : .145f) + .43f * illumination);
                    uint red = (uint)(170 + 85 * illumination), green = (uint)(174 + 58 * illumination);
                    uint blue = (uint)(187 + 4 * illumination);
                    uint rb = (red << 16) | blue;
                    int x0 = Math.Max(0, (int)(x - width) / 8), x1 = Math.Min(columns, (int)(x + width) / 8);
                    int y0 = Math.Max(0, (int)(y - height) / 8), y1 = Math.Min(rows, (int)(y + height) / 8);
                    float invX = 1 / width, invY = 1 / height;
                    float offset = phase * 41 + age * 3;
                    for (int j = y0; j < y1; j++)
                    {
                        uint* row = field + j * columns;
                        float fy = (8 * j + 4 - y) * invY, falloff = 1 - fy * fy;
                        int v = ((int)(512 + fy * 89 + offset) & 255) << 8;
                        int curl = noise[v + ((int)offset & 255)] / 22;
                        for (int i = x0; i < x1; i++)
                        {
                            float fx = (8 * i + 4 - x) * invX, density = falloff - fx * fx;
                            if (density <= 0) continue;
                            int u = (int)(512 + fx * 110 + offset + curl) & 255;
                            uint a = (uint)(noise[v + u] * density * density * opacity);
                            if (a < 2) continue;
                            Light(row + i, (a << 24) | ((rb * a >> 8) & 0xff00ff) | ((green * a) & 0xff00));
                        }
                    }
                    if (age < .72f)
                    {
                        float flash = (float)Math.Exp(-7 * age);
                        FireGlow(x, y, (75 + age * 220) * s, (int)(142 * flash), 0xffda92);
                        FireGlow(x, y, (24 + age * 45) * s, (int)(245 * flash), 0xfff9ed);
                    }
                }
                // Scatter light around moving stars in the same field as the smoke.
                // Nearby trails share a halo while retaining sharp full-resolution cores.
                foreach (var star in c.Sparks)
                {
                    if (!star.Comet || star.Gold) continue;
                    float x = (star.X - ox) * .125f, y = (star.Y - oy) * .125f;
                    float radius = 2 + star.Size * 1.55f;
                    float intensity = (star.Pearl ? 56 : 33) * Math.Min(1, star.Life / (star.Pearl ? .4f : 1.4f));
                    float inv = 1 / (radius * radius);
                    uint[] tint = Ink[star.Colour == 2 && !star.Pearl ? 1 : star.Colour];
                    int left = Math.Max(0, (int)(x - radius)), right = Math.Min(columns, (int)(x + radius + 1));
                    int bottom = Math.Min(rows, (int)(y + radius + 1));
                    for (int j = Math.Max(0, (int)(y - radius)); j < bottom; j++)
                    {
                        float dy = j + .5f - y, baseLight = 1 - dy * dy * inv;
                        uint* row = field + j * columns;
                        for (int i = left; i < right; i++)
                        {
                            float dx = i + .5f - x, v = baseLight - dx * dx * inv;
                            if (v > 0) AddFire(row + i, tint[(int)(intensity * v * v)]);
                        }
                    }
                }
                for (int j = 0; j < rows; j++)
                for (int i = 0; i < columns; i++)
                {
                    uint value = field[j * columns + i];
                    if (value == 0) continue;
                    ulong pair = value | ((ulong)value << 32);
                    int right = Math.Min(W, 8 * i + 8);
                    int bottom = Math.Min(H, 8 * j + 8);
                    for (int y = j * 8; y < bottom; y++)
                    {
                        uint* line = (uint*)pixels + y * W;
                        int start = i * 8;
                        // Most of the sky is transparent before smoke is laid down.
                        ulong* block = (ulong*)(line + start);
                        if (right - start == 8 && ((W & 1) == 0) &&
                            (block[0] | block[1] | block[2] | block[3]) == 0)
                            block[0] = block[1] = block[2] = block[3] = pair;
                        else for (int x = start; x < right; x++) AddFire(line + x, value);
                    }
                }
            }
        }
    }
}
