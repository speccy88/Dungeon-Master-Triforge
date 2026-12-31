using ValboisDungeon.Core;
using ValboisDungeon.Art;
using static ValboisDungeon.Core.Grid;
using static ValboisDungeon.Art.Pixel;
using static ValboisDungeon.Core.Compass;
using Room = ValboisDungeon.Core.Room;

namespace ValboisDungeon;

public sealed partial class ValboisDungeonMod
{
    readonly uint[] mini = new uint[Size];
    readonly Pixel dial = new(Side, Side);
    readonly Pixel bezel = CreateBezel();
    static readonly (int x, int y)[] chart = Enumerable.Range(0, Side * Side)
        .Select(k => World(k % Side, k / Side)).ToArray();

    void Chart()
    {
        for (int p = 0; p < Size; p++)
        {
            var t = mine.C[p];
            uint c = t.Land switch
            {
                Ground.Soil => RGB(0x4c3329),
                Ground.Lava => RGB(0xf05a23),
                Ground.Water => RGB(0x28689a),
                Ground.Floor when t.Bridge => RGB(0xf9e5b5),
                Ground.Stone => RGB(0x201920),
                Ground.Well => RGB(0x65fede),
                Ground.Ore => RGB(t.Vein < 0 ? 0xd38f3d : 0xffcb4f),
                _ => t.Device == Device.Wall ? RGB(0x16141e) : t.Room != Room.None ?
                    RGB(t.Room switch
                    {
                        Room.Dorm => 0xcf4862,
                        Room.Coop => 0xec9956,
                        Room.Archive => 0xa96cd9,
                        Room.Forge => 0xf06540,
                        _ => 0xe8c468
                    }) :
                    t.Owned ? RGB(0x538881) : RGB(0x99836a)
            };
            mini[p] = t.Job != null ? RGB(0x6be5cc) : c;
        }
        foreach (var unit in S.People)
            if (mine.Spotted(unit))
                mini[unit.Pos] = unit.Role == Role.Phantom ? RGB(0xff68ed) : unit.Human ? RGB(0xff333f) : unit.Worker ? RGB(0xe6eeed) : RGB(0x40eaea);
    }

    static Pixel CreateBezel()
    {
        var rim = new Pixel(Side, Side);
        Metalwork.Rim(rim, Center, Center, 74, 11, RGB(0x654333));
        for (int i = 0; i < 12; i++)
        {
            double a = i * Math.PI / 6;
            int x = Center + (int)Math.Round(Math.Cos(a) * 68), y = Center + (int)Math.Round(Math.Sin(a) * 68);
            if (i % 3 == 0)
                Metalwork.Diamond(rim, x, y, 3, RGB(i == 9 ? 0xf84935 : 0xffce68));
            else
                Metalwork.Stud(rim, x, y, true);
        }
        return rim;
    }

    void PaintDial(Brush g, float left, float top)
    {
        Chart();
        Array.Copy(bezel.Bits, dial.Bits, dial.Bits.Length);
        int x0 = Math.Max(0, view.X0), x1 = Math.Min(Pixels, view.X0 + view.WorldWidth);
        int y0 = Math.Max(0, view.Y0), y1 = Math.Min(Pixels, view.Y0 + view.WorldHeight);
        bool InView(int k) => chart[k].x >= x0 && chart[k].x < x1 && chart[k].y >= y0 && chart[k].y < y1;
        for (int i = 0; i < chart.Length; i++)
        {
            var (x, y) = chart[i];
            if (x < 0)
                continue;
            uint col = mini[At(x >> 4, y >> 4)];
            int n = Noise(i % Side, i / Side) / 12 - 10;
            if (InView(i))
            {
                if (!InView(i - 1) || !InView(i + 1) || !InView(i - Side) || !InView(i + Side))
                    col = RGB(0xfff0c6);
                else
                    n += 9;
            }
            else
                col = Tint(col, 199);
            dial.Bits[i] = Add(col, n, n, n);
        }
        for (int i = 0; i < 3; i++)
        {
            var (x, y) = Project(S.Gates[i]);
            bool hostile = S.Lanes.Contains(i) || S.WaveOn && S.Fronts.Contains(i);
            var c = lanes[i];
            Metalwork.Diamond(dial, x, y, hostile ? 5 : 3, hostile ? RGB(0xff383f) : Pack(c.R, c.G, c.B));
        }
        foreach (int p in S.Rally)
            if (Valid(p))
            {
                var (x, y) = Project(p);
                Metalwork.Diamond(dial, x, y, 3, RGB(0xffdf5a));
            }
        foreach (var enemy in S.People)
            if (enemy.Human && mine.Spotted(enemy))
            {
                var (x, y) = Project(enemy.Pos);
                dial.Oval(x, y, 3, 3, RGB(0x690a18));
                dial.Oval(x, y, 2, 2, RGB(0xff243e));
                dial.Dot(x - 1, y - 1, RGB(0xffce87));
            }

        var where = g.R(left, top, Side, Side);
        g.Raster(dial, where);
        g.Block(left, top, Side, Side);
        int Point() => Compass.Cell((lastX - where.X) * Side / where.Width, (lastY - where.Y) * Side / where.Height);
        if (g.Hit(left, top, Side, Side, () => Focus(Point())) && Valid(Point()))
            hint = Tr("Carte", "Map") + $"   ·   {TileName(Point())}    /    " + Tr("Cliquer pour centrer", "Click to center");
        void Corner(int dx, int dy, string key, string info, Action action)
        {
            float x = left + dx, y = top + dy;
            bool hot = g.Hit(x, y, 29, 29, action);
            if (hot)
                hint = info;
            g.Metal(hot ? Plate.Hover : Plate.Button, x, y, 29, 29);
            if (key is "+" or "-")
                g.Text(key, x + 15, y + 1, 22, 22, hot ? Gold : Cream, true);
            else
                g.Icon(key, x + 14, y + 14, 24);
        }
        Corner(0, 0, "Maps", Tr("Carte du monde  [9]", "World map  [9]"), () => Toggle(Panel.Realms));
        Corner(120, 0, "Well", Tr("Recentrer sur le puits", "Center on the well  [Home]"), () => Focus(Centre));
        Corner(0, 120, "-", Tr("Zoom arrière", "Zoom out"), () => Zoom(-1));
        Corner(120, 120, "+", Tr("Zoom avant", "Zoom in"), () => Zoom(1));
    }
}
