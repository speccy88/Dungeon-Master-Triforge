using static ValboisDungeon.Art.Pixel;

namespace ValboisDungeon.Art;

// Native, integer-pixel cels. The helmet, weapon arm, shield, cuirass and
// greaves each have their own pivot. No base-game sprites or portrait samples.
public static class PhantomArt
{
    public const int Width = 41, Height = 34, Frames = 8;
    static readonly uint Ink = RGB(0x180f24), Plum = RGB(0x342049), Shade = RGB(0x523176),
        Plate = RGB(0x7948a3), Iris = RGB(0xa674d3), Lilac = RGB(0xdebafa),
        Ivory = RGB(0xfff5df), Brass = RGB(0xb04b23), Gold = RGB(0xffa633),
        Sun = RGB(0xffe487), Rose = RGB(0xab104e), Fire = RGB(0xff399d), Glow = RGB(0xffc6ed),
        Azure = RGB(0x4997c9), Ice = RGB(0x87efe9);

    static uint Dye(char c) => c switch
    {
        '#' => Ink, 'd' => Plum, 's' => Shade, 'v' => Plate, 'p' => Iris, 'l' => Lilac, 'w' => Ivory,
        'b' => Brass, 'g' => Gold, 'y' => Sun, 'r' => Rose, 'f' => Fire, '*' => Glow,
        'a' => Azure, 'i' => Ice,
        _ => throw new InvalidDataException("Unknown Phantom Knight swatch " + c)
    };

    static void Stamp(Pixel p, int x, int y, int dx, params string[] rows)
    {
        for (int j = 0; j < rows.Length; ++j)
            for (int i = 0; i < rows[j].Length; ++i)
                if (rows[j][i] != '.')
                    p.Dot(x + i * dx, y + j, Dye(rows[j][i]));
    }

    // Down, up and left. The renderer flips the left-facing set for right.
    public static Pixel[] Poses() => Enumerable.Range(0, Frames * 3)
        .Select(i => Figure(i / Frames, i % Frames)).ToArray();

    public static int Frame(int face, int tick, bool walking, int swingLeft)
    {
        int row = face switch { 2 => 0, 0 => 1, _ => 2 };
        int pose = swingLeft > 0 ? 4 + Math.Clamp((24 - swingLeft) / 6, 0, 3)
            : walking ? (tick / 6 % 4) switch { 0 => 2, 2 => 3, _ => 0 }
            : tick / 42 % 2;
        return row * Frames + pose;
    }

    static void Horn(Pixel p, int x, int y, int side)
    {
        Stamp(p, x - side * 7, y, side,
            ".....#...",
            "....#l#..",
            "...#pv#..",
            "..#pvs#..",
            "..#vsd#..",
            ".#pvsd#..",
            "#pvsd#...",
            "#lvsdd#..",
            ".#pvsdd#.",
            "..#vvsdd#",
            "...#vssd#",
            "....##dd#",
            "......##.");
        if (side == 1)
        {
            p.Dot(x - 4, y + 2, Lilac);
            p.Dot(x - 6, y + 5, Gold);
            p.Dot(x - 7, y + 6, Sun);
            p.Dot(x - 7, y + 7, Gold);
        }
    }

    static void Helm(Pixel p, int x, int y, int row, bool flare)
    {
        if (row == 2)
        {
            Horn(p, x - 5, y, 1);
            Stamp(p, x - 8, y + 4, 1,
                ".....######....",
                "...##llppvv##..",
                "..#lpvvvssvvp#.",
                ".#lwwlvvsddsv#.",
                ".#wvvwvvvssvs#.",
                "#lwlwlpvsvssd#.",
                "#yyyyggb#sssd#.",
                "##rffr##gddds#.",
                ".#*fr###gsvsd#.",
                ".###gbbgpvssd#.",
                ".#dplvvvsddd#..",
                "#dvplvvsdd##...",
                "#dspssd##......",
                ".#######.......");
            Horn(p, x + 4, y, -1);
            if (flare)
                p.Rect(x - 6, y + 11, 2, 1, Ivory);
            return;
        }
        Horn(p, x - 5, y, 1);
        Horn(p, x + 5, y, -1);
        if (row == 1)
        {
            Stamp(p, x - 7, y + 4, 1,
                "....#######....",
                "..##llppvvv##..",
                ".#llppvvvssvs#.",
                ".#ppvvvvssssv#.",
                "#lpvvvvsssdssv#",
                "#pvvvvssssddsv#",
                "#vvvvssssddssv#",
                "#vsssdd#ddsssd#",
                ".#dd##sss##dd#.",
                ".###svvpvvv###.",
                ".#lpvsssssddv#.",
                "#pvsdd###dddsv#",
                "#sd###...###ds#",
                ".##.........##.");
            return;
        }
        Stamp(p, x - 7, y + 4, 1,
            ".....#####.....",
            "...##lpppv##...",
            "..#lpvvvsssv#..",
            ".#plwwpvplwlv#.",
            ".#lwpvwvwlspv#.",
            ".#pwlwpvplwlvs#",
            ".#ygggggggggb#.",
            ".#g#########g#.",
            ".#g#**f#f**#b#.",
            ".#g#rf###fr#b#.",
            ".#pgggb#bgggv#.",
            ".#lpvsd#dvpvs#.",
            "#plvvsd#dvsrvv#",
            "#pvsdd###drssv#",
            ".####.....####.");
        if (flare)
        {
            p.Rect(x - 4, y + 12, 3, 1, Fire);
            p.Rect(x + 2, y + 12, 3, 1, Fire);
            p.Dot(x - 3, y + 12, Ivory);
            p.Dot(x + 3, y + 12, Ivory);
        }
    }

    static void Leg(Pixel p, int x, int y, int dir)
    {
        Stamp(p, x - 2 * dir, y, dir,
            "#####...",
            "#slpvs#.",
            "#svvvs#.",
            ".#ddbs#.",
            ".#vpsd#.",
            ".#svvpv#",
            "#ddsssv#",
            ".######.");
    }

    static void Shield(Pixel p, int x, int y)
    {
        Stamp(p, x - 5, y, 1,
            "....###....",
            "..##gyg##..",
            "##yyvvvgg##",
            "#yvvddspvb#",
            "#gdpwwwpdb#",
            "#gdwpdvldb#",
            "#gdwlwlvsb#",
            ".#bspvvdb#.",
            ".#gddvdsb#.",
            "..#gdfdb#..",
            "...#ggb#...",
            "....#b#....",
            ".....#.....");
    }

    static void Sword(Pixel p, int x, int y, int tipX, int tipY, bool striking)
    {
        int dx = tipX - x, dy = tipY - y, n = Math.Max(Math.Abs(dx), Math.Abs(dy));
        int u = Math.Abs(dy) >= Math.Abs(dx) ? 1 : 0, v = 1 - u;
        // The inside edge has two square notches below the bright point.
        for (int i = 0; i <= n; ++i)
        {
            int a = x + (int)Math.Round(dx * i / (double)n);
            int b = y + (int)Math.Round(dy * i / (double)n);
            int half = i < 2 ? 1 : i == 2 ? 3 : i >= n - 2 ? n - i : 2;
            for (int j = -half; j <= half; ++j)
            {
                uint c = Math.Abs(j) == half ? Ink : j == -1 ? Ivory : j == 0 ? (striking ? Glow : Sun) :
                    (i == n - 4 || i == n - 5) ? Plum : striking ? Fire : Gold;
                p.Dot(a + j * u, b + j * v, i == 2 && Math.Abs(j) < 3 ? Gold : c);
            }
        }
        Stamp(p, x - 2, y - 1, 1, ".###.", "#lpv#", "#ssd#", ".###.");
    }

    static Pixel Figure(int row, int pose)
    {
        var p = new Pixel(Width, Height);
        bool side = row == 2, back = row == 1, swing = pose is 5 or 6;
        int x = 20 + (side && swing ? -2 : side && pose == 4 ? 1 : 0);
        int y = pose is 1 or 2 or 3 or 6 ? 1 : 0;
        int stride = pose == 2 ? 1 : pose == 3 ? -1 : 0;
        int spread = side ? 3 + Math.Abs(stride) * 2 : swing ? 5 : 4;
        Leg(p, x - spread, 26 - Math.Max(stride, 0) * 2, -1);
        Leg(p, x + spread, 26 + Math.Min(stride, 0) * 2, side ? -1 : 1);
        Stamp(p, x - 7, 15 + y, 1,
            ".#############.",
            "#pvvvsvvvsssvv#",
            "#lpplllplllpvs#",
            "#vlwvpwvwpswvs#",
            "#svlwwpspwwlvs#",
            ".#ssdspvvsdds#.",
            ".##vvssddsvv##.",
            ".#dddggyggddd#.",
            ".#pssdgbgsssv#.",
            "#pvvvsvvvsddss#",
            "#vsssdvvvddssd#",
            "#ddsd#ssd#ddds#",
            ".####.###.####.");
        if (back)
        {
            Stamp(p, x - 6, 16 + y, 1,
                "#dssssssddds#",
                "#vddbbbbddds#",
                "#vsdbgysddds#",
                "#vvsdbbddssv#",
                ".#svvddvvss#.",
                "..#ssvvssd#..",
                "...#######...");
        }
        foreach (int d in new[] { -1, 1 })
        {
            int ax = x + d * (side ? 6 : 8), ay = 15 + y - (d == -1 && pose == 4 ? 2 : 0);
            Stamp(p, ax - d * 3, ay, d,
                ".#######.",
                "#llppvvv#",
                "#plllvlv#",
                "#vlsllvs#",
                ".#vppvs#.",
                "..#dss#..",
                "..#pvs#..",
                "..#ssd#..",
                "...###...");
        }
        int sx = x - 9, sy = 22 + y;
        (int hx, int hy, int tipX, int tipY) = pose switch
        {
            4 => (sx, 16, sx - 5, 1),
            5 => (sx, 20, 1, 12),
            6 when side => (sx, 21, 0, 23),
            6 when back => (sx + 1, 18, 3, 4),
            6 => (sx + 1, 22, x - 1, 33),
            7 => (sx, 23, 2, 29),
            _ => (sx, sy, 5 + stride, 8 + y)
        };
        // Reach to the moving hilt even at the top and bottom of the arc.
        p.Line(x - 7, 19 + y, hx, hy, Ink);
        p.Line(x - 7, 18 + y, hx, hy - 1, Shade);
        if (back || side && pose != 4)
            Sword(p, hx, hy, tipX, tipY, swing);
        Helm(p, x - (side ? 2 : 0), y, row, swing);
        if (!back && (!side || pose == 4))
            Sword(p, hx, hy, tipX, tipY, swing);
        if (back)
            Stamp(p, x + 9, 18 + y, 1, ".##", "#pg#", "#sg#", "#sg#", "#sb#", "#db#", ".#b#", ".##");
        else
            Shield(p, x + (side ? 1 : 8), 18 + y + stride - (pose == 4 ? 2 : 0));
        return p;
    }
}
