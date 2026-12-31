using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;
using static ValboisDungeon.Art.Pixel;

namespace ValboisDungeon.Art;

public sealed partial class Scene
{
    // A continuous pattern across the seams. Cache the stone crust on first use.
    // The simulation's random stream is never sampled by the renderer.
    readonly List<int> molten = [], spans = [];
    readonly Dictionary<int, Pixel> crust = [];
    bool Lava(int q) => Valid(q) && mine.C[q].Land == Ground.Lava;
    void LavaTile(int p, int x, int y)
    {
        molten.Add(p);
        if (!crust.TryGetValue(p, out var tile))
        {
            crust[p] = tile = new(16, 16);
            for (int j = 0; j < 16; j++)
                for (int i = 0; i < 16; i++)
                {
                    int u = x + i, v = y + j;
                    int a = u + (int)(Math.Sin(v * .17 + Math.Sin(u * .14)) * 2.3);
                    int b = v * 2 + (int)(Math.Sin(u * .16 + Math.Cos(v * .23)) * 3.8);
                    int best = 500, next = 500, seed = 0;
                    for (int by = b / 11 - 1; by <= b / 11 + 1; by++)
                        for (int ax = a / 11 - 1; ax <= a / 11 + 1; ax++)
                        {
                            int r = Noise(ax, by);
                            int dx = (ax * 11 + 2 + r % 7) - a, dy = (by * 11 + 2 + (r / 8) % 7) - b;
                            int distance = dx * dx + dy * dy;
                            if (distance < best)
                            {
                                next = best;
                                best = distance;
                                seed = r;
                            }
                            else if (distance < next)
                                next = distance;
                        }
                    int band = next - best + (Noise(u / 2, v / 2) & 7);
                    int color = band switch
                    {
                        < 8 => 0xffbe4c, < 18 => 0xfa6824, < 35 => 0xe6401a, < 58 => 0xab2824,
                        _ when seed < 90 => 0x591b2a, _ when seed < 170 => 0x821f23, _ => 0xc4331c
                    };
                    tile.Dot(i, j, RGB(color));
                }
        }
        ground.Paste(tile, x, y);
        for (int d = 0; d < 4; d++)
        {
            int q = Next(p, d);
            if (Lava(q))
                continue;
            for (int i = 0; i < 16; i++)
            {
                int n = Noise(p + d * 17, i / 3) % 3;
                int lip = d == 0 ? 4 + n : 1 + n;
                for (int j = 0; j < lip; j++)
                {
                    int u = x + (d == 1 ? 15 - j : d == 3 ? j : i);
                    int v = y + (d == 2 ? 15 - j : d == 0 ? j : i);
                    ground.Dot(u, v, j == lip - 1 ? RGB(0xfc7123) : j == 0 ? Ink : RGB(0x591d26));
                }
            }
        }
    }
    void Embers()
    {
        foreach (int p in molten)
        {
            int x = SX(p), y = SY(p);
            if (x < -20 || y < -20 || x >= img.W + 20 || y >= img.H + 30)
                continue;
            int n = Noise(p, 71), phase = (tick + n) % 156;
            if (n % 3 != 0)
                img.Glow(x, y, 17, 12 + Math.Abs(78 - phase) / 4, 4, 1);
            int px = x - 5 + Noise(p, 23) % 11, py = y - 3 + Noise(p, 41) % 7;
            if (phase < 36)
            {
                int r = phase / 10;
                img.Oval(px, py, r + 1, 1, RGB(0xff8026), 204);
                img.Blend(px - r, py, Light, 192);
                img.Blend(px, py - 1, Gold, 210);
            }
            else if (phase < 76)
            {
                int h = (phase - 36) / 3;
                int u = px + (int)(2.6 * Math.Sin(n + h * .4));
                img.Blend(u, py - h, Gold, 245 - h * 14);
                img.Blend(u, py - h + 1, Blood, 120);
            }
        }
    }
    void BridgeTile(int p)
    {
        int x = X(p) * 16, y = Y(p) * 16;
        bool timber = mine.S.Realm.Water();
        bool vertical = !Open(Next(p, 1)) && !Open(Next(p, 3));
        ground.Rect(x, y, 16, 16, Ink);
        void Paint(int u, int v, int w, int h, uint c)
        {
            if (vertical)
                ground.Rect(x + v, y + u, h, w, c);
            else
                ground.Rect(x + u, y + v, w, h, c);
        }
        for (int j = 0; j < 4; j++)
        {
            int k = j * 4;
            Paint(k, 0, 3, 16, timber ? RGB(j % 2 == 0 ? 0x98633e : 0x825438) : RGB(j % 2 == 0 ? 0x685768 : 0x776b7f));
            Paint(k, 1, 1, 13, timber ? RGB(0xdeac62) : RGB(0xb09e99));
            Paint(k + 2, 2, 1, 13, timber ? RGB(0x553736) : RGB(0x504458));
            Paint(k + 1, 3 + Noise(j, p) % 10, 1, 1, RGB(0x302434));
        }
        for (int d = 0; d < 4; d++)
        {
            if (Open(Next(p, d)))
                continue;
            void Rail(int u, int v, int w, int h, uint c)
            {
                if (d == 0 || d == 2)
                    ground.Rect(x + u, y + (d == 2 ? 16 - v - h : v), w, h, c);
                else
                    ground.Rect(x + (d == 1 ? 16 - v - h : v), y + u, h, w, c);
            }
            Rail(0, 0, 16, 3, Ink);
            Rail(0, 1, 16, 1, RGB(0xcc7435));
            foreach (int u in new[] { 1, 12 })
            {
                Rail(u, 0, 3, 4, Amber);
                Rail(u + 1, 1, 1, 1, Light);
            }
        }
    }
}
