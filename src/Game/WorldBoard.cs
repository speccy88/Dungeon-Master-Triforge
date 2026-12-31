using Triforge.Api;
using ValboisDungeon.Core;
using static ValboisDungeon.Art.Pixel;
namespace ValboisDungeon.Art;

// Both boards use the player's map tile data. A location, its banner and its
// mouse target all share the same world coordinates when the mirror turns.
public sealed class WorldBoard
{
    public const int W = 736, H = 554;
    static readonly (int U, int V)[] locations =
    [
        (34, 34), (44, 130), (28, 214), (119, 235), (203, 222),
        (231, 109), (226, 63), (196, 25), (128, 118)
    ];
    static readonly (int U, int V)[][] roads =
    [
        [(48, 60),(52, 91),(38, 107)],
        [(48, 159),(62, 174),(50, 195)],
        [(52, 218),(82, 208),(102, 228)],
        [(146, 217),(160, 187),(180, 190)],
        [(217, 186),(235, 165),(224, 141)],
        [(216, 91),(224, 79)],
        [(208, 52),(204, 37)],
        [(159, 38),(122, 46),(106, 72),(127, 85)]
    ];
    static readonly uint Brass = RGB(0xd3a45d), Cream = RGB(0xffedba), Ink = RGB(0x110e18);
    readonly Pixel baseMap;
    readonly bool dark;
    public readonly Pixel Image = new(W, H);
    public readonly (int x, int y)[] Pins;
    static (int x, int y) ChartPoint(double u, double v) =>
        (W / 2 + (int)Math.Round((u - 128) * (2.46 + v * .00145)), 12 + (int)Math.Round(v * 2.03));

    public WorldBoard(bool dark)
    {
        this.dark = dark;
        Pins = locations.Select(uv => ChartPoint(uv.U, uv.V)).ToArray();
        baseMap = Table(ReadMap(dark));
    }

    static Pixel ReadMap(bool dark)
    {
        var data = Game.Data.Assets;
        var graphics = data.Get("kOverworldMapGfx");
        var cells = data.Get(dark ? "kDarkOverworldTilemap" : "kLightOverworldTilemap");
        var colors = data.Get("kOverworldMapPaletteData");
        var result = new Pixel(256, 256);
        // Light World has four 32x32 quadrants with a border. Dark World
        // stores only the playable square. Both use indexed 8x8 tiles.
        var palette = new uint[128];
        for (int i = 0; i < palette.Length; i++)
        {
            int j = (dark ? 256 : 0) + i * 2;
            int color = colors[j] | (colors[j + 1] << 8);
            int Channel(int n) => ((color >> n) & 31) * 255 / 31;
            palette[i] = Pack(Channel(0), Channel(5), Channel(10));
        }
        for (int ty = 0; ty < 32; ty++)
            for (int tx = 0; tx < 32; tx++)
            {
                int a = tx + 16, b = ty + 16;
                int address = dark ? ty * 32 + tx : ((b / 32) * 2 + (a / 32)) * 1024 + (b % 32) * 32 + a % 32;
                int tile = cells[address] * 64;
                for (int row = 0; row < 8; row++)
                    for (int col = 0; col < 8; col++)
                        result.Dot(tx * 8 + col, ty * 8 + row, palette[graphics[tile + 8 * row + col] & 127]);
            }
        return result;
    }

    Pixel Table(Pixel map)
    {
        var p = Metalwork.Paint(Plate.Stone, W, H);
        // Bevel the edge of the raised chart against the dark table.
        for (int j = 13; j >= 0; j--)
        {
            var (l, y) = ChartPoint(0, 255);
            p.Rect(l - 3, y + j, W - 2 * l + 6, 3, j switch
            {
                13 or 12 => Ink,
                10 or 1 => Brass,
                11 => Cream,
                7 or 8 => RGB(0x805232),
                _ => RGB(0x392331)
            });
        }
        for (int y = 11; y <= 531; y++)
        {
            int v = Math.Clamp((int)((y - 11) / 2.03), 0, 255);
            double scale = 2.46 + v * .00145;
            var (l, _) = ChartPoint(0, v);
            p.Rect(l - 4, y, W - 2 * l + 8, 1, Ink);
            p.Dot(l - 3, y, Brass);
            p.Dot(l - 2, y, Cream);
            p.Dot(W - l + 1, y, Brass);
            for (int x = l; x < W - l; x++)
            {
                int u = Math.Clamp(128 + (int)Math.Floor((x - W / 2) / scale), 0, 255);
                uint c = map.Get(u, v);
                // A little contour shadow, shallow enough to keep one-tile
                // mountain passes and paths legible.
                int n = Noise(x, y) / 17 - 7;
                int shade = 250 + n - (int)(Math.Pow((x - W / 2) / 365.0, 4) * 52 + Math.Pow((y - 268) / 267.0, 4) * 50);
                uint prev = map.Get(Math.Max(0, u - 1), Math.Max(0, v - 1));
                int edge = Math.Clamp((Green(c) - Green(prev)) / 4, -18, 18);
                uint paint = dark ? Mix(c, RGB(0x3b1c42), 32) : Mix(c, RGB(0x915129), 24);
                p.Dot(x, y, Tint(paint, shade + edge));
            }
        }
        p.Frame(0, 0, W, H, Ink);
        p.Frame(2, 2, W - 4, H - 4, RGB(0x76523a));
        p.Frame(3, 3, W - 6, H - 6, RGB(0x342128));
        for (int side = 0; side < 2; side++)
        {
            for (int k = 0; k < 4; k++)
                Metalwork.Stud(p, side == 0 ? 11 : W - 12, 17 + k * 166, true);
            for (int j = 0; j < 32; j++)
            {
                int xx = side == 0 ? 8 + j : W - 9 - j;
                p.Line(xx, 8, xx, 43 - j, Ink);
                p.Dot(xx, 44 - j, Brass);
                p.Dot(xx, 8, Cream);
                if (j < 20)
                    p.Dot(xx, 29 - j, Brass);
            }
            Metalwork.Diamond(p, side == 0 ? 16 : W - 17, 15, 5, dark ? RGB(0xeb66fc) : RGB(0x78ebba));
        }
        return p;
    }

    void Road(int n, int time, bool lit)
    {
        var a = Pins[n];
        int count = 0;
        void To((int x, int y) b)
        {
            int dx = b.x - a.x, dy = b.y - a.y;
            int steps = Math.Max(1, (int)Math.Round(Math.Sqrt(dx * dx + dy * dy) / 11));
            for (int i = 0; i < steps; i++)
            {
                int x = a.x + dx * i / steps, y = a.y + dy * i / steps;
                Image.Oval(x, y + 1, 3, 3, Ink, 182);
                Image.Oval(x, y, 2, 2, lit ? (dark ? RGB(0xe8a0fc) : RGB(0xffc75d)) : RGB(0xb9a47a));
                Image.Dot(x - 1, y - 1, Cream);
                if (lit && (count - time / 5) % 12 == 0)
                {
                    Image.Glow(x, y, 10, 90, 62, 18);
                    Image.Oval(x, y, 2, 2, Cream);
                }
                count++;
            }
            a = b;
        }
        foreach (var (u, v) in roads[n])
            To(ChartPoint(u, v));
        To(Pins[n + 1]);
    }

    public void Mark(int t, int selected, int hover, int cleared, int[] ranks)
    {
        Array.Copy(baseMap.Bits, Image.Bits, Image.Bits.Length);
        for (int i = 0; i < Pins.Length - 1; i++)
            Road(i, t, i < cleared);
        for (int i = 0; i < Pins.Length; i++)
        {
            var (x, y) = Pins[i];
            bool open = dark ? i < cleared : i <= cleared;
            bool won = ranks[i] > 0, active = i == selected, hot = hover == i;
            uint color = won ? RGB(0x59ecc4) : open ? dark ? RGB(0xfca3fd) : RGB(0xffcf6c) : RGB(0x9d938e);
            if (active || hot)
            {
                int r = active ? 28 + (int)(Math.Sin(t * .08) * 2) : 24;
                for (int j = 0; j < 36; j++)
                {
                    double a = Math.PI * j / 18 + t * .021;
                    int qx = x + (int)(Math.Sin(a) * r), qy = y + (int)(Math.Cos(a) * r);
                    Image.Oval(qx, qy, 1, 1, Ink);
                    Image.Dot(qx, qy, Cream);
                    if (j % 9 == 0)
                        Metalwork.Diamond(Image, qx, qy, 4, color);
                }
            }
            Image.Oval(x + 3, y + 6, 21, 14, Ink, 125);
            Image.Oval(x, y, 18, 18, Ink);
            Image.Oval(x, y, 16, 16, won ? RGB(0x03483f) : open ? dark ? RGB(0x542550) : RGB(0x911f30) : RGB(0x262330));
            Metalwork.Rim(Image, x, y, 19, 6, Ink);
            if (!open)
            {
                Image.Oval(x + 14, y + 11, 7, 8, Ink);
                Image.Oval(x + 14, y + 9, 4, 5, Brass);
                Image.Oval(x + 14, y + 10, 2, 4, Ink);
                Image.Rect(x + 9, y + 10, 11, 8, Brass);
                Image.Rect(x + 13, y + 12, 2, 4, Ink);
            }
            if (won)
                for (int k = 0; k < 3; k++)
                    Metalwork.Diamond(Image, x + (k - 1) * 10, y + 17, k < ranks[i] ? 4 : 2, k < ranks[i] ? Cream : Ink);
            if (!open || !active && !won)
                continue;
            // A waving pennant is planted on each conquest.
            int mast = x - 12, top = y - 51;
            Image.Rect(mast - 1, top, 5, 39, Ink);
            Image.Rect(mast, top, 2, 37, Brass);
            Image.Rect(mast, top, 1, 37, Cream);
            Metalwork.Diamond(Image, mast + 1, top - 1, 4, Cream);
            for (int u = 0; u < 34; u++)
            {
                int h = top + 4 + (int)(Math.Sin(u * .18 + t * .12) * (1 + u / 14.0));
                int len = 22 - (u > 22 ? (u - 22) * 2 : 0);
                uint cloth = won ? RGB(0x109479) : dark ? RGB(0xb831b0) : RGB(0xde2332);
                int xx = mast + 3 + u;
                Image.Rect(xx, h - 1, 1, len + 2, Ink);
                Image.Rect(xx, h, 1, len, Tint(cloth, 213 + (int)(Math.Sin(u * .22 + t * .12) * 58)));
                Image.Dot(xx, h, Cream);
                Image.Dot(xx, h + len - 1, Brass);
                int tri = Math.Abs(u - 13);
                if (tri <= 6)
                    Image.Rect(xx, h + 5 + tri, 1, 13 - tri, Cream);
                if (tri <= 3)
                    Image.Rect(xx, h + 11, 1, 7 - tri * 2, cloth);
            }
        }
    }
}
