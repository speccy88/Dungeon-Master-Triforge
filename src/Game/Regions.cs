using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;
using static ValboisDungeon.Art.Pixel;

namespace ValboisDungeon.Art;

public sealed partial class Scene
{
    // Preserve the texture and edges of the original dungeon tiles. Each ramp
    // has its own hue at the same reference brightness so doors, seams and
    // furniture keep a consistent contrast in every region.
    uint[] earthRamp, stoneRamp, floorRamp;
    readonly List<int> water = [], motes = [];
    uint current, foam, gleam;
    Realm region;
    bool shadow;

    static uint[] Ramp(int mid)
    {
        var t = RGB(mid);
        var low = Mix(Ink, t, 8);
        var high = Mix(t, RGB(0xffedbc), 140);
        return Enumerable.Range(0, 256).Select(i => i <= 60
            ? Mix(low, t, Math.Max(0, (i - 14) * 256 / 46))
            : Mix(t, high, Math.Min(256, (i - 60) * 2))).ToArray();
    }

    void SelectRegion(Realm r)
    {
        region = r;
        shadow = r.Dark();
        if (!r.OnRoute())
        {
            earthRamp = stoneRamp = floorRamp = null;
            return;
        }
        // Soil, bedrock, flagstones, reflected light and water.
        var (soil, stone, floor, light, stream) = r switch
        {
            Realm.Woods => (0x465c36, 0x24444a, 0x436458, 0xe6ff71, 0),
            Realm.Skull => (0x594063, 0x292f50, 0x553e55, 0xa0ffdd, 0),
            Realm.Kakariko => (0x875237, 0x4b3940, 0x715543, 0xffcc62, 0),
            Realm.Outcasts => (0x6e4142, 0x363148, 0x644759, 0xf89282, 0),
            Realm.Desert => (0xa86f40, 0x704548, 0x916b52, 0xffdb8f, 0),
            Realm.Mire => (0x655b38, 0x32384a, 0x596251, 0xcbf264, 0x405f42),
            Realm.Swamp => (0x4c5833, 0x2e4652, 0x466c5e, 0xffdb66, 0x187570),
            Realm.Floodgate => (0x37545b, 0x293755, 0x485d76, 0x70f0de, 0x215689),
            Realm.Lake => (0x4a6875, 0x34375d, 0x457182, 0xa7ffff, 0x12569a),
            Realm.Ice => (0x6597ae, 0x404682, 0x73aacc, 0xf3ffff, 0x1881b9),
            Realm.Eastern => (0x88553a, 0x2e5453, 0x796347, 0xffdf68, 0),
            Realm.Darkness => (0x5d365d, 0x23294a, 0x464076, 0xf98cff, 0),
            Realm.Falls => (0x3e6860, 0x274463, 0x5b8287, 0xc6ffed, 0x00788b),
            Realm.Omen => (0x415053, 0x28254c, 0x465d65, 0x8effce, 0x194658),
            Realm.Mountain => (0x6d3b37, 0x2c2c44, 0x69463a, 0xff8d37, 0),
            Realm.Turtle => (0x693746, 0x332c48, 0x654353, 0xff6642, 0),
            Realm.Castle => (0x5a5762, 0x283967, 0x61627b, 0xffe699, 0x284477),
            Realm.Pyramid => (0x995333, 0x522847, 0x856347, 0xffae44, 0),
            _ => throw new ArgumentOutOfRangeException(nameof(r))
        };
        earthRamp = Ramp(soil);
        stoneRamp = Ramp(stone);
        floorRamp = Ramp(floor);
        current = RGB(stream);
        gleam = RGB(light);
        foam = Mix(current, r == Realm.Mire ? gleam : RGB(0xbef6ff), 190);
    }

    void WaterTile(int p, int x, int y)
    {
        water.Add(p);
        int n = Noise(X(p), Y(p));
        for (int j = 0; j < 16; j++)
        {
            int v = y + j, shift = Noise(v / 3, 0) & 15;
            for (int i = 0; i < 16; i++)
            {
                int u = x + i;
                int depth = Noise((u + shift) / 9, v / 3) / 5 + Noise(u / 8, v / 9) / 8;
                ground.Dot(u, v, Tint(current, 158 + depth));
            }
        }
        for (int d = 0; d < 4; d++)
        {
            int q = Next(p, d);
            if (Valid(q) && mine.C[q].Land == Ground.Water)
                continue;
            for (int i = 0; i < 16; i++)
            {
                int ripple = Noise(p + d * 33, i / 4) % 3;
                int bank = d == 0 ? 4 + ripple : 1 + ripple;
                for (int j = 0; j <= bank; j++)
                {
                    int u = x + (d == 1 ? 15 - j : d == 3 ? j : i);
                    int v = y + (d == 2 ? 15 - j : d == 0 ? j : i);
                    uint ink = j == 0 ? Ink : j == bank ? Tint(foam, 162 + ripple * 40) : Tint(current, 126);
                    ground.Dot(u, v, ink);
                }
            }
        }
        if (n % 4 == 0 && region is Realm.Mire or Realm.Swamp or Realm.Omen)
        {
            ground.Oval(x + 7, y + 10, 5, 3, Ink, 108);
            ground.Oval(x + 7, y + 9, 4, 2, RGB(0x4c9856));
            ground.Rect(x + 5, y + 7, 4, 1, RGB(0x99ca6b));
            ground.Line(x + 8, y + 9, x + 12, y + 8, current);
            if (n % 12 == 0)
            {
                ground.Oval(x + 7, y + 7, 2, 1, RGB(0xdf71b4));
                ground.Dot(x + 7, y + 6, Light);
            }
        }
    }

    void Atmosphere()
    {
        foreach (int p in water)
        {
            int x = SX(p), y = SY(p), n = Noise(p, 3);
            if (x < -14 || y < -14 || x > img.W + 14 || y > img.H + 14)
                continue;
            int t = (tick + n) % 109;
            if (t < 60)
            {
                int u = x - 3 + t / 10, v = y + n % 7 - 3;
                int w = 1 + Math.Min(60 - t, t) / 8;
                img.Rect(u - w, v, w + 2, 1, foam, 65 + w * 33);
                img.Blend(u + 3, v + 2, foam, 130);
            }
            if ((n & 3) == 1 && t > 74)
            {
                int v = y + (t - 74) / 2 - 8;
                if (region is Realm.Falls or Realm.Floodgate)
                    img.Rect(x + n % 8 - 4, v, 1, 4, foam, 154);
                else if (t < 90)
                    img.Blend(x - 3, y + 3, gleam, 233);
            }
        }
        foreach (int p in motes)
        {
            int x = SX(p), y = SY(p);
            if (x < -18 || y < -22 || x > img.W + 18 || y > img.H + 28)
                continue;
            int seed = Noise(p, 82);
            int t = (tick + 2 * seed) % 238;
            if (t > 142)
                continue;
            x += (int)(4 * Math.Sin(t * .046 + seed)) + seed % 9 - 4;
            y += region == Realm.Ice ? t / 6 - 11 : 9 - t / 6;
            int strength = Math.Min(70, Math.Min(t, 142 - t));
            img.Glow(x, y, 6, Red(gleam) * strength / 252, Green(gleam) * strength / 252, Blue(gleam) * strength / 252);
            img.Blend(x, y, gleam, strength * 3);
        }
    }
}
