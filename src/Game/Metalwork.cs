using static ValboisDungeon.Art.Pixel;

namespace ValboisDungeon.Art;

// Original pixel art for the keeper's console. All lighting comes from the
// upper left. The brushed iron, brass trim and rivets use the same light.
public enum Plate
{
    Rail, Stone, Inset, Button, Hover, Selected, Warning, Heart, Coin, Standard
}

public static class Metalwork
{
    static readonly uint Black = RGB(0x09090d), Brass = RGB(0xa76a37), Gold = RGB(0xefba65),
        Light = RGB(0xffefb4), Iron = RGB(0x525967), Steel = RGB(0xb3b4af);

    public static Pixel Paint(Plate style, int w, int h)
    {
        var p = new Pixel(w, h);
        if (style is Plate.Heart or Plate.Coin)
            return Medallion(style == Plate.Heart);
        if (style == Plate.Standard)
            return Standard();
        if (style is Plate.Rail or Plate.Stone)
        {
            bool wood = style == Plate.Rail;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    double t = (double)y / h;
                    int grain = Noise(x, y) - 128;
                    if (wood)
                    {
                        int rib = (int)(Math.Sin(x * .037) * 1.2 + Math.Sin(.009 * x) * 2);
                        int v = (int)(34 * Math.Cos((t - .25) * Math.PI) + 25 * Math.Exp(-Math.Pow(11 * (t - .16), 2)));
                        v += (Noise(x / 24, y + rib) - 128) / 10 + (Noise(x / 4, y) - 128) / 11 + grain / 14;
                        p.Dot(x, y, Pack(59 + v, 33 + v * 3 / 4, 25 + v / 2));
                    }
                    else
                    {
                        int rough = (Noise(x / 7, y / 3) - 128) / 23 + (Noise(x / 3, y / 2) - 128) / 12;
                        int v = 43 + rough + grain / 11 - (int)(t * 18) - Math.Max(0, 10 - y) * 2;
                        if ((x + y / 8) % 92 == 0)
                            v -= 7;
                        p.Dot(x, y, Pack(v, v + 1, v + 5));
                    }
                }
            Band(p, 0, w);
            Band(p, h - 5, w);
            return p;
        }

        bool inset = style == Plate.Inset, on = style == Plate.Selected, danger = style == Plate.Warning;
        uint trim = on ? RGB(0xe7b761) : style == Plate.Hover ? RGB(0xe0cf95) : danger ? RGB(0xc04a31) : Iron;
        uint baseColor = style switch
        {
            Plate.Selected => RGB(0x105359),
            Plate.Warning => RGB(0x6a2122),
            Plate.Hover => RGB(0x394455),
            Plate.Inset => RGB(0x121216),
            _ => RGB(0x1c202a)
        };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int top = Math.Min(x, y), bottom = Math.Min(w - x - 1, h - y - 1);
                int edge = Math.Min(top, bottom);
                int d = (Noise(x, y) - 128) / 17;
                bool lit = top < bottom;
                uint c;
                if (edge == 0)
                    c = Black;
                else if (edge <= 2)
                {
                    int shine = (int)(30 * Math.Cos((x + y * .7) * .1));
                    int b = lit != inset ? (edge == 1 ? 57 : 18) + shine : -28;
                    c = Add(trim, b, b, b);
                }
                else if (edge == 3)
                    c = inset ? Black : Tint(trim, 102);
                else if (edge == 4 && !inset)
                    c = Black;
                else
                {
                    double dx = (2d * x - w) / w, dy = (2d * y - h) / h;
                    int v = (int)(5 - 8 * dx * dx - 10 * dy * dy) - Math.Max(0, 9 - edge) * 3;
                    if (!inset && y < 8)
                        v += 13;
                    c = Add(baseColor, v, v, v);
                    if (on && edge == 5)
                        c = RGB(0x80ecd7);
                }
                p.Dot(x, y, Add(c, d, d, d));
            }
        if (!inset && w >= 55 && h >= 55)
        {
            foreach (int x in new[] { 6, w - 7 })
                foreach (int y in new[] { 6, h - 7 })
                    Stud(p, x, y, on);
            if (on)
            {
                p.Glow(w / 2, h - 13, Math.Min(w, h) / 2, 0, 46, 45);
                Diamond(p, w / 2, 4, 4, Gold);
            }
        }
        return p;
    }

    static void Band(Pixel p, int y, int width)
    {
        for (int x = 0; x < width; x++)
        {
            int n = (int)(Math.Sin(x * .066) * 14 + Math.Cos(x * .019) * 21) + Noise(x, y) / 11;
            p.Dot(x, y, Black);
            p.Dot(x, y + 1, Add(Gold, n, n, n));
            p.Dot(x, y + 2, Add(Brass, n, n, n));
            p.Dot(x, y + 3, RGB(0x4b2c22));
            p.Dot(x, y + 4, Black);
        }
    }
    public static void Stud(Pixel p, int x, int y, bool brass)
    {
        p.Oval(x, y, 2, 2, Black);
        p.Oval(x, y, 1, 1, brass ? Brass : Iron);
        p.Dot(x, y - 1, brass ? Light : Steel);
        p.Dot(x - 1, y, brass ? Gold : Steel);
    }
    public static void Diamond(Pixel p, int x, int y, int r, uint c)
    {
        for (int j = -r; j <= r; j++)
        {
            int dx = r - Math.Abs(j);
            p.Rect(x - dx - 1, y + j, dx * 2 + 3, 1, Black);
            p.Rect(x - dx, y + j, dx * 2 + 1, 1, j < 0 ? c : Tint(c, 170));
            p.Dot(x - dx, y + j, Mix(c, Light, 112));
        }
        p.Dot(x, y - 1, Light);
    }

    // The inner and outer chamfers are lit in opposite directions.
    public static void Rim(Pixel pic, int cx, int cy, int radius, int depth, uint enamel)
    {
        for (int y = -radius; y <= radius; y++)
            for (int x = -radius; x <= radius; x++)
            {
                double dist = Math.Sqrt(x * x + y * y);
                if (dist > radius || dist < radius - depth)
                    continue;
                double normal = -(x * .56 + y * .82) / dist;
                int shine = (int)(normal * 60 + 54 * Math.Pow(Math.Cos(Math.Atan2(y, x) * 3 + .53), 12));
                int ring = radius - (int)Math.Ceiling(dist);
                uint c = ring switch
                {
                    0 => Black,
                    1 => Add(Steel, shine, shine, shine),
                    2 => Add(Iron, shine, shine, shine),
                    3 => Black,
                    _ when ring == depth - 1 => Black,
                    _ when ring == depth - 2 => Add(Brass, -shine, -shine, -shine),
                    _ when ring == 4 => Add(Gold, shine / 2, shine / 2, shine / 2),
                    _ => Add(enamel, shine / 3, shine / 3, shine / 3)
                };
                int n = (Noise(x, y) - 128) / 12;
                pic.Dot(cx + x, cy + y, Add(c, n, n, n));
            }
    }
    static Pixel Medallion(bool heart)
    {
        var p = new Pixel(55, 55);
        p.Oval(27, 27, 26, 26, Black);
        p.Glow(27, 27, 21, heart ? 3 : 59, heart ? 67 : 32, heart ? 55 : 4);
        Rim(p, 27, 27, 27, 9, heart ? RGB(0x15997f) : RGB(0xb57631));
        for (int i = 0; i < 8; i++)
        {
            double a = i * Math.PI / 4;
            Stud(p, 27 + (int)Math.Round(22 * Math.Cos(a)), 27 + (int)Math.Round(22 * Math.Sin(a)), true);
        }
        if (heart)
        {
            for (int y = -10; y <= 12; y++)
                for (int x = -13; x <= 13; x++)
                {
                    int a = Math.Abs(x);
                    if (y < 0 ? (a - 6) * (a - 6) + (y + 4) * (y + 4) > 42 : a + y > 12)
                        continue;
                    int k = 10 + y;
                    uint c = y + a >= 11 ? RGB(0x81314a) : y > 3 || x > 9 ? RGB(0xc22141) :
                        y > -4 ? RGB(0xf64251) : RGB(0xff7d79);
                    p.Dot(27 + x, 18 + k, c);
                }
            p.Rect(19, 20, 4, 2, Light);
            p.Rect(17, 22, 3, 3, Light);
            p.Rect(31, 20, 4, 2, RGB(0xffc1aa));
        }
        else
        {
            for (int y = -14; y <= 14; y++)
            {
                int r = Math.Min(9, (14 - Math.Abs(y)) * 3 / 2);
                p.Rect(27 - r, 27 + y, r * 2 + 1, 1, y < 0 ? Light : Brass);
                if (r < 2)
                    continue;
                p.Rect(28 - r, 27 + y, r * 2 - 1, 1, y < -8 ? Light : y > 7 ? RGB(0xb25919) : Gold);
                p.Rect(27 - r / 2, 27 + y, r, 1, y < -6 ? Gold : RGB(0xffdb4c));
                p.Dot(28 - r, 27 + y, Light);
                p.Dot(26 + r, 27 + y, Brass);
            }
            p.Rect(23, 19, 2, 13, Light);
        }
        return p;
    }

    // A cut crimson standard with a horned iron visor over the well.
    static Pixel Standard()
    {
        var p = new Pixel(80, 84);
        for (int x = 12; x <= 68; x++)
        {
            int n = Math.Abs(x - 40);
            int fold = (int)(Math.Cos(n * .38) * 24);
            for (int y = 3; y <= 80 - n / 2; y++)
            {
                bool braid = n >= 25 || y >= 77 - n / 2 || y < 7;
                int v = fold - y / 4 + Noise(x, y) / 12;
                p.Dot(x, y, braid ? Add(Brass, v, v, v) : Pack(132 + v, 25 + v / 3, 36 + v / 4));
            }
        }
        p.Rect(4, 4, 73, 5, Black);
        p.Rect(4, 4, 73, 3, Brass);
        p.Rect(4, 4, 73, 1, Light);
        foreach (int side in new[] { -1, 1 })
        {
            Diamond(p, 40 + side * 36, 5, 4, Gold);
        }
        p.Oval(40, 42, 28, 29, Black);
        Diamond(p, 40, 73, 2, Gold);
        return p;
    }
}
