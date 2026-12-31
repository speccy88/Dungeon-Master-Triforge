using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;
using static ValboisDungeon.Art.Pixel;

namespace ValboisDungeon.Art;

public sealed partial class Scene
{
    void DressRegion()
    {
        if (earthRamp == null)
            return;
        for (int p = 0; p < Size; p++)
        {
            var land = mine.C[p].Land;
            if (land is not (Ground.Soil or Ground.Stone))
                continue;
            bool face = Open(Next(p, 2)), edge = face || Open(Next(p, 0)) || Open(Next(p, 1)) || Open(Next(p, 3));
            int n = Noise(p, 193), x = X(p) * 16 + 8, y = Y(p) * 16 + 6;
            if (edge && n % 6 == 0 && region is not (Realm.Kakariko or Realm.Castle))
                motes.Add(p);
            if (!edge && n > 102)
                continue;
            switch (region)
            {
                case Realm.Woods:
                case Realm.Skull:
                    if (face && n % 3 != 1)
                        Roots(x, y, n);
                    if (n % 3 != 0 || face)
                        Foliage(x, y - (face ? 4 : 0), n, dense: true);
                    if (face && shadow && n % 4 == 0)
                        DeathMask(x, y);
                    break;
                case Realm.Kakariko:
                case Realm.Outcasts:
                    if (face && n % 3 == 1)
                        Shutters(x, y, n);
                    else if (edge && n % 5 == 0)
                        Foliage(x, y, n);
                    break;
                case Realm.Desert:
                case Realm.Pyramid:
                    if (face && (n % 3 == 0 || land == Ground.Stone))
                        SunDisk(x, y);
                    else if (land == Ground.Soil)
                        Dunes(x, y, n);
                    break;
                case Realm.Mire:
                case Realm.Swamp:
                case Realm.Floodgate:
                    if (edge && n % 3 != 0)
                        Reeds(x, y, n);
                    if (face && region == Realm.Floodgate && n % 4 == 1)
                        SunDisk(x, y);
                    break;
                case Realm.Lake:
                case Realm.Ice:
                case Realm.Falls:
                case Realm.Omen:
                    if (region == Realm.Ice && (face || n % 4 == 0))
                        Ice(x, y, n);
                    else if (edge && n % 3 == 0)
                        Reeds(x, y, n);
                    else if (edge && n % 5 == 0)
                        Foliage(x, y, n);
                    break;
                case Realm.Eastern:
                case Realm.Darkness:
                    if (face && (land == Ground.Stone || n % 3 == 0))
                        SunDisk(x, y);
                    else if (edge && n % 4 == 0)
                        Pillar(x, y);
                    break;
                case Realm.Mountain:
                case Realm.Turtle:
                    if (n % 6 == 0)
                        Fissure(x, y, n);
                    else if (face && shadow && n % 7 == 0)
                        DeathMask(x, y);
                    break;
                case Realm.Castle:
                    if (face && (n % 3 == 0 || land == Ground.Stone))
                        Banner(x, y);
                    else if (edge && n % 5 == 0)
                        Pillar(x, y);
                    break;
            }
        }
    }

    void Roots(int x, int y, int n)
    {
        for (int i = 0; i < 3; i++)
        {
            int a = x - 6 + 5 * i + n % 2, len = 3 + Noise(n, i) % 7;
            ground.Rect(a, y - 1, 3, len, Ink, 180);
            ground.Line(a, y - 2, a + 1, y + 2, RGB(0x976543));
            ground.Line(a + 1, y + 2, a + 1, y + len - 1, RGB(0x69432c));
            ground.Dot(a, y + len, shadow ? RGB(0x7ba7b2) : RGB(0x739d46));
        }
    }

    void Foliage(int x, int y, int seed, bool dense = false)
    {
        bool cold = region is Realm.Lake or Realm.Falls;
        uint dark = RGB(shadow ? 0x211a38 : 0x112b2b), shade = RGB(shadow ? 0x3e2b5b : cold ? 0x155258 : 0x255436);
        uint mid = RGB(shadow ? 0x614381 : cold ? 0x29967e : 0x51853d), bright = RGB(shadow ? 0xbe83a8 : cold ? 0x60d4ad : 0x94bd4e);
        int count = dense ? 8 : 4;
        ground.Oval(x, y + 2, dense ? 8 : 5, dense ? 5 : 3, dark, 160);
        for (int i = 0; i < count; i++)
        {
            int n = Noise(seed, i);
            int a = x - 5 + n % 11, b = y + 4 - i * 7 / count + n / 35 % 3;
            ground.Oval(a, b + 1, 3, 2, dark);
            ground.Oval(a, b, 3, 2, shade);
            ground.Rect(a - 2, b - 2, 3, 2, mid);
            ground.Rect(a + 2, b - 1, 2, 1, mid);
            if (i > 2 && n % 3 != 0)
                ground.Rect(a - 1, b - 2, 2, 1, bright);
        }
        if (seed % 4 == 1)
        {
            ground.Dot(x - 4, y + 3, RGB(0xff7372));
            ground.Dot(x - 2, y + 2, Gold);
        }
    }

    void DeathMask(int x, int y)
    {
        ground.Oval(x, y, 5, 4, Ink);
        ground.Oval(x, y, 4, 3, RGB(0xb4b59f));
        ground.Rect(x - 2, y + 1, 5, 4, RGB(0x817c77));
        ground.Rect(x - 2, y - 3, 5, 1, Bone);
        for (int d = -1; d <= 1; d += 2)
        {
            ground.Rect(x + 2 * d - 1, y - 1, 3, 2, Ink);
            ground.Dot(x + 2 * d, y, RGB(0x80e1bd));
            ground.Rect(x + d, y + 3, 1, 2, Ink);
        }
        ground.Dot(x, y + 1, Ink);
    }

    void Shutters(int x, int y, int n)
    {
        ground.Rect(x - 7, y - 4, 15, 12, Ink);
        ground.Rect(x - 6, y - 4, 13, 10, RGB(0x6c382b));
        ground.Rect(x - 7, y - 5, 15, 2, RGB(0xd08a4f));
        ground.Rect(x - 6, y + 5, 13, 1, RGB(0xad6945));
        bool lit = n % 2 == 0;
        for (int j = -4; j <= 4; j += 4)
        {
            ground.Rect(x + j - 1, y - 2, 3, 6, Ink);
            ground.Rect(x + j - 1, y - 2, 2, 5, lit ? gleam : RGB(0x462228));
            ground.Rect(x + j - 1, y + 1, 2, 2, lit ? RGB(0xe86233) : RGB(0x733726));
        }
        if (lit)
            ground.Glow(x, y, 17, 51, 23, 2);
        if (shadow)
        {
            ground.Line(x - 6, y + 4, x + 5, y - 3, Ink);
            ground.Line(x - 6, y + 3, x + 5, y - 4, RGB(0xad7151));
        }
    }

    void Dunes(int x, int y, int n)
    {
        for (int i = 0; i < 3; i++)
        {
            int b = y - 2 + 3 * i, a = x - 4 + Noise(i, n) % 5;
            ground.Rect(a - 2, b + 1, 5, 1, Ink, 86);
            ground.Rect(a, b, 5, 1, gleam, 94);
            ground.Blend(a + 5, b - 1, gleam, 122);
        }
    }

    void SunDisk(int x, int y)
    {
        ground.Rect(x - 7, y - 4, 15, 12, Ink);
        ground.Rect(x - 6, y - 4, 13, 11, RGB(0x613944));
        ground.Frame(x - 5, y - 3, 11, 9, shadow ? RGB(0x966597) : RGB(0xbd834c));
        ground.Oval(x, y + 1, 4, 4, Ink);
        ground.Oval(x, y + 1, 3, 3, gleam);
        ground.Oval(x, y + 1, 2, 2, shadow ? RGB(0x692c54) : RGB(0x984924));
        ground.Rect(x, y - 1, 1, 5, gleam);
        ground.Rect(x - 7, y - 5, 15, 1, gleam, 204);
    }
    void Pillar(int x, int y)
    {
        ground.Rect(x - 4, y - 4, 9, 12, Ink);
        ground.Rect(x - 3, y - 4, 7, 11, stoneRamp[92]);
        ground.Rect(x - 2, y - 4, 2, 10, stoneRamp[140]);
        ground.Rect(x + 1, y - 3, 1, 9, stoneRamp[48]);
        for (int j = -5; j < 8; j += 11)
        {
            ground.Rect(x - 6, y + j, 13, 3, Ink);
            ground.Rect(x - 5, y + j, 11, 2, stoneRamp[128]);
            ground.Rect(x - 5, y + j, 10, 1, gleam, 192);
        }
    }

    void Reeds(int x, int y, int seed)
    {
        ground.Oval(x, y + 5, 6, 2, Ink, 148);
        for (int k = 0; k < 6; k++)
        {
            int n = Noise(k, seed), a = x - 5 + 2 * k, b = y + 1 - n % 6;
            int bend = a + n / 31 % 3 - 1;
            ground.Line(a, y + 5, bend, b, RGB(k % 2 == 0 ? 0x97b752 : 0x3d713e));
            if (k % 3 == 1)
            {
                ground.Rect(bend, b - 2, 2, 4, RGB(0x793f30));
                ground.Rect(bend, b - 2, 1, 3, RGB(0xe3974c));
            }
        }
    }
    void Ice(int x, int y, int seed)
    {
        ground.Oval(x, y + 5, 7, 2, RGB(0x1c3661), 202);
        for (int k = 0; k < 3; k++)
        {
            int a = x + (k - 1) * 4, b = y - 1 - Noise(seed, k) % 5;
            for (int v = b; v <= y + 4; v++)
            {
                int w = Math.Min(2, (v - b) / 2);
                ground.Rect(a - w, v, 2 * w + 1, 1, RGB(0x4479a8));
                ground.Rect(a - w, v, w + 1, 1, RGB(0x9ee6f4));
                ground.Dot(a - w, v, RGB(0xe5ffff));
            }
        }
    }
    void Fissure(int x, int y, int seed)
    {
        int a = x - 1 + seed % 4;
        for (int i = -5; i <= 7; i++)
        {
            a = Math.Clamp(a + (Noise(i, seed) % 3 - 1), x - 5, x + 5);
            ground.Rect(a - 1, y + i, 3, 1, RGB(0x7e201a));
            ground.Dot(a, y + i, i % 5 == 1 ? RGB(0xffc457) : gleam);
        }
        ground.Glow(x, y, 13, 46, 9, 2);
    }

    void Banner(int x, int y)
    {
        ground.Rect(x - 7, y - 5, 15, 3, Ink);
        ground.Rect(x - 6, y - 5, 13, 1, Gold);
        for (int i = -4; i <= 4; i++)
        {
            int len = 12 - Math.Abs(i);
            ground.Rect(x + i, y - 4, 1, len, RGB(i < -1 ? 0xb73145 : 0x8b1e3a));
            ground.Dot(x + i, y + len - 4, Gold);
        }
        foreach (var (a, b) in new[] { (0, -2), (-2, 1), (2, 1) })
        {
            ground.Dot(x + a, y + b, Light);
            ground.Rect(x + a - 1, y + b + 1, 3, 1, Gold);
        }
    }
}
