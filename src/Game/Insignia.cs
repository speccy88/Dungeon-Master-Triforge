using static ValboisDungeon.Art.Pixel;
namespace ValboisDungeon.Art;

// The wordmark and backdrop share an integer pixel grid. The transparent
// medallion is drawn separately at display resolution, including on the banner.
public static class Insignia
{
    static readonly uint Black = RGB(0x090918), Slate = RGB(0x32324a), Iron = RGB(0x635670),
        Clay = RGB(0x85402a), Bronze = RGB(0xc87932), Gold = RGB(0xffc44b), Light = RGB(0xffedac),
        Sea = RGB(0x207486), Glow = RGB(0x40ead4), Ice = RGB(0xd3fff0);

    static void Gem(Pixel p, int x, int y, int r, uint high, uint low)
    {
        for (int k = -r; k <= r; k++)
        {
            int w = Math.Min(r * 2 / 3, r - Math.Abs(k));
            p.Rect(x - w - 1, y + k, 2 * w + 3, 1, Black);
            p.Rect(x - w, y + k, 2 * w + 1, 1, k < 0 ? high : low);
            p.Line(x - w, y + k, x, y + k, k < 0 ? Light : high);
            p.Dot(x + w, y + k, low);
        }
        p.Rect(x - 1, y - 1, 2, 2, Ice);
    }
    static void Flare(Pixel p, int x, int y, int s, uint c)
    {
        p.Line(x - s, y, x + s, y, c);
        p.Line(x, y - s - 1, x, y + s + 1, c);
        p.Dot(x, y, Ice);
    }
    static void Brick(Pixel p, int x, int y, int w, int h, uint c)
    {
        p.Rect(x, y, w, h, Black);
        p.Rect(x + 1, y + 1, w - 2, h - 2, c);
        p.Rect(x + 1, y + 1, w - 2, 1, Tint(c, 378));
        p.Rect(x + 1, y + 2, 1, h - 3, Tint(c, 301));
        p.Rect(x + 1, y + h - 2, w - 2, 1, Tint(c, 162));
        p.Dot(x + 2, y + 2, Tint(c, 424));
        if (w > 9)
            p.Line(x + w - 6, y + h - 2, x + w - 4, y + h - 4, Tint(c, 190));
    }
    static void Vault(Pixel p, int cx, int ground, int r)
    {
        for (int y = 0; y < p.H; y++)
            for (int x = 0; x < p.W; x++)
            {
                int d = Math.Abs(x - cx), n = Noise(x / 5, y / 4);
                int edge = Math.Clamp(116 - d * 106 / r, 0, 106);
                int h = Math.Clamp((ground - y) * 124 / ground, 0, 124);
                uint color = Mix(Black, RGB(0x254867), edge);
                color = Mix(color, Black, h + (n < 48 ? 32 : 4));
                if (((x + y / 5) / 11) % 6 == 0)
                    color = Add(color, 1, 2, 3);
                p.Dot(x, y, color);
            }
        for (int k = 0; k < 2; k++)
            for (int x = 0; x < p.W; x += 5)
            {
                int v = Noise(x, 522 + k), h = (int)((.07 + .33 * Math.Abs(x - cx) / r) * p.H);
                int end = Math.Max(1, h * (v + 60) / 300);
                uint stone = k == 0 ? RGB(0x171a2f) : RGB(0x101226);
                if (k > 0)
                    end = end * 2 / 3;
                p.Rect(x, 0, 5, end, stone);
                if (v > 101)
                {
                    p.Rect(x + 1, end, 3, 2 + v % 7, stone);
                    p.Rect(x + 2, end + 2, 1, 2 + v % 11, stone);
                }
                int ht = Math.Max(0, ground - 2 - v % (p.H / 7) - h / 3);
                p.Rect(x, ht, 5, p.H - ht, stone);
            }
        for (int k = 0; k < p.W / 2; k++)
        {
            int x = Noise(k, 5) * p.W / 256, y = Noise(k, 44) * p.H / 256;
            if (Noise(y, 1) > 122)
                p.Blend(x, y, k % 4 == 0 ? Gold : Glow, 40 + Noise(k, y) % 108);
        }
        for (int side = -1; side <= 1; side += 2)
        {
            int x = cx + side * r;
            for (int j = ground - 9; j > -10; j -= 10)
            {
                int n = Noise(x, j);
                Brick(p, x - 10, j, 20, 10, Mix(Slate, Iron, n / 4));
                p.Rect(x - side * 7, j + 1, 1, 7, Iron, 120);
                if (j % 3 == 0)
                    Brick(p, x - 12, j - 2, 24, 5, RGB(0x493955));
            }
            for (int j = 0; j < 3; j++)
                Brick(p, x - 11 - j * 2, ground - 12 + j * 4, 22 + j * 4, 6, Mix(Slate, Iron, 55 + j * 20));
            int lampY = ground - p.H / 3, lampX = x - side * 2;
            for (int j = 0; j < lampY - 11; j += 5)
            {
                p.Frame(lampX - 1, j, 3, 6, Iron);
                p.Dot(lampX - 1, j, Gold);
            }
            p.Line(lampX - 6, lampY - 5, lampX, lampY - 14, Bronze);
            p.Line(lampX + 6, lampY - 5, lampX, lampY - 14, Bronze);
            p.Oval(lampX, lampY - 4, 6, 4, Clay);
            p.Oval(lampX, lampY - 5, 4, 4, Gold);
            p.Rect(lampX - 3, lampY - 10, 5, 7, Light);
            p.Rect(lampX - 1, lampY - 14, 2, 10, Gold);
            Brick(p, lampX - 7, lampY - 3, 14, 5, Clay);
            p.Rect(lampX - 6, lampY - 2, 12, 1, Gold);
            p.Glow(lampX, lampY - 6, 30, 91, 32, 1);
            p.Glow(lampX, lampY - 6, 11, 103, 51, 4);
            for (int j = 0; j < 5; j++)
                p.Dot(lampX + Noise(j, x) % 11 - 5, lampY - 9 - Noise(x, j) % 17, Gold);
            for (int j = 0; j < 8; j++)
            {
                int bx = cx + side * (r + 18 + Noise(j, 2) % 39);
                Brick(p, bx, ground - 3 - j * 4, 9 + j % 4, 6, RGB(0x281f37));
            }
        }
        for (int k = 0; k < 4; k++)
        {
            int y = ground + 2 + k * 5;
            int extra = k * 7;
            p.Rect(cx - r - extra, y, p.W, 4, RGB(0x111122));
            p.Rect(cx - r - extra, y, 2 * (r + extra), 1, RGB(0x3a2c44));
            for (int j = 0; j < 7; j++)
                p.Rect(cx - 34 + Noise(j, k) % 69, y + 1, 2 + j, 1, Sea, 72);
        }
    }
    static readonly Dictionary<char, string[]> Type = new()
    {
        ['D'] = ["1111100", "0110110", "0110011", "0110011", "0110011", "0110011", "0110011", "0110011", "0110110", "1111100"],
        ['U'] = ["1110111", "0110010", "0110010", "0110010", "0110010", "0110010", "0110010", "0110010", "0110110", "0011100"],
        ['N'] = ["1100111", "1110010", "1110010", "1011010", "1011010", "1001110", "1001110", "1000110", "1000110", "1100010"],
        ['G'] = ["0011110", "0110011", "1100001", "1100000", "1100000", "1100111", "1100011", "1100011", "0110011", "0011110"],
        ['E'] = ["1111111", "0110001", "0110000", "0110010", "0111110", "0110010", "0110000", "0110000", "0110001", "1111111"],
        ['O'] = ["0011100", "0110110", "1100011", "1100011", "1100011", "1100011", "1100011", "1100011", "0110110", "0011100"],
        ['M'] = ["1100011", "1100011", "1110111", "1110111", "1011101", "1011101", "1001001", "1000001", "1000001", "1100011"],
        ['A'] = ["0001000", "0011100", "0011100", "0010110", "0100110", "0100110", "0111110", "1000011", "1000011", "1100011"],
        ['S'] = ["0111110", "1100011", "1100001", "1110000", "0111000", "0011110", "0000111", "1000011", "1100011", "0111110"],
        ['T'] = ["1111111", "1011001", "1011001", "0011000", "0011000", "0011000", "0011000", "0011000", "0011000", "0111100"],
        ['R'] = ["1111110", "0110011", "0110011", "0110011", "0111110", "0111100", "0110110", "0110110", "0110011", "1110011"]
    };
    static void Sign(Pixel p, string text, int x, int y, int scale)
    {
        int start = x - (text.Length * 8 - 1) * scale / 2;
        for (int pass = 0; pass <= 2; pass++)
            for (int k = 0; k < text.Length; k++)
            {
                if (text[k] == ' ')
                    continue;
                string[] letter = Type[text[k]];
                for (int i = 0; i < 7; i++)
                    for (int j = 0; j < 10; j++)
                    {
                        if (letter[j][i] != '1')
                            continue;
                        int u = start + (k * 8 + i) * scale, v = y + j * scale;
                        if (pass == 0)
                            p.Rect(u - 1, v - 1, scale + 2, scale + 5, Black);
                        if (pass == 1)
                            p.Rect(u, v + 2, scale, scale + 1, RGB(0x823722));
                        if (pass == 2)
                        {
                            uint top = j < 3 ? Light : j < 5 ? Gold : j < 7 ? RGB(0xeb8f38) : RGB(0xffc759);
                            p.Rect(u, v, scale, scale, top);
                            if (j == 0 || letter[j - 1][i] == '0')
                                p.Rect(u, v, scale, 1, RGB(0xfff4d1));
                            if (j == 9 || letter[j + 1][i] == '0')
                                p.Rect(u, v + scale - 1, scale, 1, Bronze);
                        }
                    }
            }
    }
    static void Mark(Pixel p, int x, int y, int w)
    {
        p.Rect(x - w, y, 2 * w + 1, 1, Clay);
        p.Rect(x - w * 2 / 3, y, 4 * w / 3, 1, Bronze);
        p.Rect(x - w / 3, y, 2 * w / 3, 1, Gold);
        Gem(p, x, y, 4, Glow, Sea);
        for (int i = -1; i <= 1; i += 2)
        {
            p.Dot(x + i * (w + 1), y, Light);
            p.Dot(x + i * (w + 3), y, Bronze);
        }
    }
    public static Pixel Banner()
    {
        Pixel p = new(336, 96);
        Vault(p, 168, 90, 146);
        p.Glow(81, 48, 47, 2, 30, 45);
        Sign(p, "DUNGEON", 208, 21, 2);
        Sign(p, "MASTER", 208, 51, 2);
        Mark(p, 208, 82, 60);
        for (int i = -1; i <= 1; i += 2)
            Flare(p, 208 + i * 65, 46, 3, Gold);
        return p;
    }
    public static Pixel Title()
    {
        Pixel p = new(320, 180);
        Vault(p, 160, 156, 130);
        p.Glow(160, 48, 47, 2, 30, 45);
        Sign(p, "DUNGEON MASTER", 160, 94, 2);
        Flare(p, 63, 95, 3, Light);
        Flare(p, 235, 113, 2, Gold);
        Mark(p, 160, 127, 83);
        return p;
    }
}
