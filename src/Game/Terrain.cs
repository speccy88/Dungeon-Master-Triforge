using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;
using static ValboisDungeon.Art.Pixel;

namespace ValboisDungeon.Art;

public sealed partial class Scene(Recipes recipes)
{
    static readonly uint Ink = RGB(0x130f1c), Gold = RGB(0xffc64f), Light = RGB(0xffedb2), Mint = RGB(0x78ffe2),
        Amber = RGB(0xae602c), Teal = RGB(0x179994), Blood = RGB(0xff4656), Bone = RGB(0xe4d8c4);
    static readonly uint[] Channels = [RGB(0xfd9865), RGB(0x64d4ff), RGB(0xe69cfa)];
    static readonly uint[] Borders = [Ink, RGB(0xffc961), RGB(0xe57276), RGB(0xe5c06e), RGB(0xf39250), RGB(0xe35d35), RGB(0xcd87fa)];
    readonly Pixel ground = new(Pixels, Pixels);
    // Bare tiles are independent of units, furniture and work. Keep the
    // expensive textured layers when an order only affects a few neighbours.
    readonly uint[] bare = new uint[Pixels * Pixels];
    readonly int[] signature = new int[Size];
    void CopyTile(int p, int x, int y, bool restore)
    {
        uint[] read = restore ? bare : ground.Bits, write = restore ? ground.Bits : bare;
        for (int row = 0; row < 16; row++)
        {
            int a = (y + row) * Pixels + x, b = p * 256 + row * 16;
            Array.Copy(read, restore ? b : a, write, restore ? a : b, 16);
        }
    }
    readonly Pixel[] floors = Enum.GetNames<Room>().Select(k => recipes[k]).ToArray();
    readonly List<int> props = [], veins = [], lights = [];
    Mine mine;
    int revision = -1, tick;
    Pixel img;
    bool Open(int p) => Valid(p) && mine.C[p].Land is Ground.Floor or Ground.Well;
    public void Prepare(Mine world)
    {
        if (mine == world && revision == world.Revision)
            return;
        if (mine != world)
        {
            Array.Fill(signature, -1);
            SelectRegion(world.S.Realm);
        }
        mine = world;
        revision = world.Revision;
        props.Clear();
        veins.Clear();
        lights.Clear();
        molten.Clear();
        water.Clear();
        motes.Clear();
        spans.Clear();
        for (int p = 0; p < Size; p++)
        {
            int x = X(p) * 16, y = Y(p) * 16, n = Noise(X(p), Y(p));
            var c = mine.C[p];
            if (c.Land == Ground.Water)
            {
                WaterTile(p, x, y);
                continue;
            }
            if (c.Land == Ground.Lava)
            {
                LavaTile(p, x, y);
                continue;
            }
            if (c.Bridge)
                spans.Add(p);
            bool open = Open(p);
            bool up = Open(Next(p, 0)), right = Open(Next(p, 1)), down = Open(Next(p, 2)), left = Open(Next(p, 3));
            bool cliff = !open && (down || left || right || up);
            int shade = 0;
            if (!open && !cliff && c.Land != Ground.Ore)
            {
                int depth = 4;
                for (int j = -2; j < 3; j++)
                    for (int i = -2; i < 3; i++)
                        if (Open(At(X(p) + i, Y(p) + j)))
                            depth = Math.Min(depth, Math.Max(Math.Abs(j), Math.Abs(i)));
                shade = depth switch
                {
                    1 => 33,
                    2 => 72,
                    _ => 127
                };
            }
            bool nw = Open(At(X(p) - 1, Y(p) - 1)), ne = Open(At(X(p) + 1, Y(p) - 1));
            int stamp = (int)c.Land | ((int)c.Room << 3) | (shade << 6) | (c.Owned ? 8192 : 0)
                | (up ? 16384 : 0) | (right ? 32768 : 0) | (down ? 65536 : 0)
                | (left ? 131072 : 0) | (nw ? 262144 : 0) | (ne ? 524288 : 0);
            if (signature[p] == stamp)
                CopyTile(p, x, y, true);
            else
            {
                var ramp = c.Land switch
                {
                    Ground.Soil or Ground.Ore => earthRamp,
                    Ground.Stone => stoneRamp,
                    Ground.Floor when c.Room == Room.None => floorRamp,
                    _ => null
                };
                var pic = (!open ? recipes[c.Land == Ground.Stone ? "Stone" : "Earth"] : c.Room != Room.None ? floors[(int)c.Room] :
                    recipes[!c.Owned && c.Land != Ground.Well ? "Passage" : Y(p) <= Mid - 3 && Math.Abs(X(p) - Mid) <= 2 ? "Terrace" : "Claimed"]);
                int strength = open ? 218 + n % 29 : cliff ? 242 + n % 24 : 235 + n % 21;
                for (int j = 0; j < 16; j++)
                    for (int i = 0; i < 16; i++)
                    {
                        int gx = x + i, gy = y + j;
                        uint src = pic.Get(open ? gx % 32 : (n % 2 == 0 ? gx % 32 : 31 - gx % 32), gy % 32);
                        int grain = (Noise(gx, gy) & 7) - 3;
                        var color = Tint(src, strength);
                        if (!open)
                        {
                            color = Add(color, 5, 1, 7);
                            if (!down && c.Land != Ground.Stone)
                                color = Mix(color, RGB(0x311d2a), 39);
                            color = Mix(color, Ink, shade);
                            if (down)
                            {
                                // Un front en relief, ses saillies et son pied sont calculés d'après les quatre voisins.
                                int lip = 4 + (Noise(gx / 5, gy / 16) & 1);
                                if (j == lip - 1)
                                    color = Add(color, 67, 44, 21);
                                if (j == lip)
                                    color = RGB(0x342028);
                                if (j > lip)
                                    color = Tint(color, Math.Max(62, 249 - 14 * (j - lip)));
                                if (j == 15)
                                    color = Ink;
                                if (j > lip && gx % 7 == 0)
                                    color = Tint(color, 135);
                            }
                            if (up && j < 2 || left && i < 2 || right && i >= 14)
                                color = Mix(color, Ink, 182);
                            if (left && i == 2 || right && i == 13 || up && j == 2)
                                color = Add(color, 48, 30, 19);
                            if ((!left || !up) && i + j < 3 && nw)
                                color = Ink;
                            if ((!right || !up) && 15 - i + j < 3 && ne)
                                color = Ink;
                        }
                        else
                        {
                            int shadow = (!up ? Math.Max(0, 7 - j) * 18 : 0) + (!left ? Math.Max(0, 4 - i) * 15 : 0) + (!right ? Math.Max(0, i - 12) * 13 : 0) + (!down && j > 13 ? 30 : 0);
                            if (!up && j < 2)
                                shadow = 165;
                            color = Mix(color, RGB(0x191521), Math.Min(205, shadow));
                        }
                        if (ramp != null)
                            color = Mix(color, ramp[(Red(color) + 2 * Green(color) + Blue(color)) >> 2], open ? 142 : 200);
                        ground.Dot(gx, gy, Add(color, grain, grain, grain));
                    }
                CopyTile(p, x, y, false);
                signature[p] = stamp;
            }
            if (!open)
            {
                if (c.Land == Ground.Ore)
                {
                    Ore(x, y, n, c.Vein);
                    veins.Add(p);
                }
                else if (c.Land == Ground.Stone && cliff)
                {
                    ground.Line(x + 4, y + 9, x + 7, y + 5, RGB(0x86779b));
                    ground.Line(x + 8, y + 5, x + 10, y + 9, RGB(0x463e66));
                }
                continue;
            }
            if (c.Room != Room.None)
            {
                uint col = Borders[(int)c.Room];
                for (int d = 0; d < 4; d++)
                {
                    int q = Next(p, d);
                    if (Valid(q) && mine.C[q].Room == c.Room)
                        continue;
                    int sx = d == 1 ? x + 15 : x, sy = d == 2 ? y + 15 : y;
                    int w = d % 2 == 0 ? 16 : 1, h = d % 2 == 0 ? 1 : 16;
                    ground.Rect(sx, sy, w, h, Ink);
                    ground.Rect(sx + (d == 3 ? 1 : d == 1 ? -1 : 0), sy + (d == 0 ? 1 : d == 2 ? -1 : 0), w, h, col, 190);
                    if (c.Room == Room.Coop)
                    {
                        if (d == 0 || d == 2)
                        {
                            ground.Rect(x, sy - 2, 16, 2, RGB(0x582d25));
                            ground.Rect(x, sy - 3, 16, 1, RGB(0xe4ab64));
                            ground.Rect(x + 3, sy - 5, 2, 6, RGB(0x77492d));
                            ground.Rect(x + 3, sy - 5, 2, 1, Light);
                        }
                    }
                }
                if (c.Room == Room.Dorm)
                    ground.Rect(x + 3, y + 3, 10, 10, RGB(0x903849), 102);
                if (c.Room == Room.Coop)
                {
                    for (int j = 4; j < 16; j += 5)
                        ground.Rect(x + 1, y + j, 14, 1, Ink, 70);
                    for (int i = 0; i < 3; i++)
                        ground.Dot(x + 3 + Noise(i, p) % 10, y + 3 + Noise(p, i) % 10, Gold);
                }
                if (c.Room == Room.Treasury || mine.Group[p].Stations.Contains(p))
                    props.Add(p);
            }
            if (c.Device != Device.None)
                props.Add(p);
            if (p >= N && !c.Bridge && !up && left && right && (n < 75 || p == NearWell(-4, -4) || p == NearWell(6, -1)) && c.Room == Room.None && c.Device == Device.None && Distance(p, Centre) > 5 &&
               mine.C[p - N].Land != Ground.Ore)
                lights.Add(p);
            if (!c.Owned && c.Land == Ground.Floor && n < 128)
            {
                ground.Rect(x + 5, y + 9, 3, 2, Ink, 135);
                ground.Rect(x + 5, y + 9, 2, 1, RGB(0xb58062));
                ground.Dot(x + 10, y + 5, RGB(0xc38c6b));
            }
        }
        Masonry();
        DressRegion();
        Stairway();
        foreach (int p in spans)
            BridgeTile(p);
        for (int i = 0; i < 3; i++)
        {
            int p = mine.S.Gates[i], x = X(p) * 16, y = Y(p) * 16;
            ground.Rect(x, y, 16, 16, Ink);
            ground.Frame(x, y, 16, 16, Channels[i]);
            for (int k = 0; k <= i; k++)
                ground.Rect(x + 7 - i * 2 + 4 * k, y + 4, 2, 8, Channels[i]);
        }
    }
    void Stairway()
    {
        int x = Mid * 16, y = (Mid - 3) * 16;
        for (int i = -2; i <= 2; i++)
        {
            if (mine.C[NearWell(i, -3)].Room != Room.None || mine.C[NearWell(i, -3)].Device != Device.None)
                continue;
            if (i == 0)
                continue;
            ground.Rect(x + i * 16, y + 7, 16, 10, Ink, 136);
            for (int k = 0; k < 2; k++)
            {
                int u = x + i * 16 + 8 * k;
                ground.Rect(u, y + 4, 8, 8, RGB(0x292538));
                ground.Rect(u, y + 5, 7, 5, RGB(0x72647d));
                ground.Rect(u, y + 5, 7, 1, RGB(0xc1b0ad));
                ground.Rect(u, y + 9, 7, 2, RGB(0x42384b));
            }
        }
        if (mine.C[NearWell(0, -3)].Room != Room.None || mine.C[NearWell(0, -3)].Device != Device.None)
            return;
        var steps = recipes["Steps"];
        if (steps != null && mine.C[NearWell(0, -3)].Room == Room.None)
        {
            int w = 32;
            var top = steps.Crop((steps.W - w) / 2, 0, w, Math.Min(steps.H, 21));
            ground.Paste(top, x - 8, y - 2);
        }
        else
            for (int n = 0; n < 5; n++)
            {
                ground.Rect(x - 4, y + 3 * n, 24, 3, RGB(0x2d273e));
                ground.Rect(x - 4, y + 3 * n, 24, 1, RGB(0x9f9db7));
            }
        foreach (int i in new[] { -1, 1 })
            ground.Oval(x + 8 + i * 24, y + 13, 7, 3, Ink, 108);
    }
    void Ore(int x, int y, int seed, int vein)
    {
        ground.Oval(x + 8, y + 8, 7, 6, RGB(0x3e1f20), 132);
        int n = vein < 0 ? 3 : 6;
        for (int i = 0; i < n; i++)
        {
            int px = x + 3 + Noise(i, seed) % 10, py = y + 2 + Noise(seed, i) % 10;
            ground.Line(x + 7, y + 8, px, py, Ink);
            ground.Line(x + 8, y + 8, px + 1, py, Amber);
            ground.Oval(px, py, 2, 2, RGB(0x613221));
            ground.Rect(px - 1, py - 1, 3, 3, Amber);
            ground.Rect(px - 1, py - 1, 3, 2, Gold);
            ground.Rect(px - 1, py - 1, 1, 2, Light);
            ground.Dot(px + 1, py - 2, Light);
        }
        if (vein >= 0)
        {
            int left = x + 7 - vein * 2;
            ground.Rect(left - 1, y + 11, 4 * vein + 5, 5, Ink);
            for (int i = 0; i <= vein; i++)
                ground.Line(left + 4 * i, y + 14, left + 2 + i * 4, y + 12, Channels[vein]);
        }
    }
}
