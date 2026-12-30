using static ValboisDungeon.Art.Pixel;
namespace ValboisDungeon.Art;

// Frontispice et écusson originaux. Ce fichier est partagé par le jeu et le générateur
// des deux illustrations du paquet. Il n'utilise aucune image du profil du joueur.
public static class Insignia
{
    static readonly uint Black = RGB(0x090918), Navy = RGB(0x131128), Slate = RGB(0x32324a), Iron = RGB(0x635670),
        Red = RGB(0xed3e49), Clay = RGB(0x85402a), Bronze = RGB(0xc87932), Gold = RGB(0xffc44b), Light = RGB(0xffedac),
        Sea = RGB(0x207486), Shadow = RGB(0x122c43), Glow = RGB(0x40ead4), Ice = RGB(0xd3fff0);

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
    static void Crest(Pixel p, int x, int y)
    {
        p.Glow(x, y, 47, 2, 30, 45);
        for (int i = 35; i > 28; i--)
            p.Oval(x, y, i, i, (i == 35 || i == 30) ? Bronze : i == 34 ? Gold : i == 29 ? Light : Black);
        p.Oval(x, y, 28, 28, Shadow);
        for (int k = 0; k < 32; k++)
        {
            double a = k * Math.Tau / 32;
            int sx = (int)Math.Round(Math.Cos(a) * 32), sy = (int)Math.Round(Math.Sin(a) * 32);
            p.Dot(x + sx, y + sy, k % 2 == 0 ? Gold : Iron);
            if (k % 4 == 0)
                p.Oval(x + sx, y + sy, 1, 1, Light);
            int n = Noise(k, 22);
            p.Line(x, y, x + sx * 7 / 8, y + sy * 7 / 8, k % 3 == 0 ? RGB(0x25626a) : RGB(0x20344b));
        }
        // Couronne en cuivre martelé et rubis enchâssé.
        for (int k = -18; k <= 18; k++)
        {
            int u = Math.Abs(k);
            int top = u <= 8 ? -28 + u * 2 : u <= 13 ? -12 - (u - 8) * 2 : -22 + 2 * (u - 13);
            int bottom = -7 - u / 7;
            p.Rect(x + k, y + top - 1, 1, bottom - top + 3, Black);
            p.Rect(x + k, y + top, 1, bottom - top, k < 0 ? Bronze : Clay);
            p.Rect(x + k, y + top, 1, Math.Min(3, bottom - top), k < 0 ? Light : Gold);
            if ((u + 1) % 5 == 0)
                p.Rect(x + k, y + top, 1, bottom - top, Gold);
            if (u % 7 != 0)
                p.Rect(x + k, y + bottom - 2, 1, 1, Light);
        }
        for (int i = -1; i <= 1; i++)
            Gem(p, x + i * 13, y - (i == 0 ? 25 : 21), i == 0 ? 6 : 3, Red, RGB(0x992543));
        p.Rect(x - 17, y - 11, 35, 5, Black);
        p.Rect(x - 16, y - 10, 33, 3, Bronze);
        p.Rect(x - 16, y - 10, 33, 1, Light);
        p.Rect(x - 14, y - 8, 29, 1, Gold);
        Gem(p, x, y - 11, 4, Glow, Sea);
        // Maçonnerie arrondie du puits.
        p.Oval(x, y + 13, 28, 14, Black);
        p.Oval(x, y + 13, 26, 12, Iron);
        for (int j = 0; j < 3; j++)
            for (int i = -25; i <= 25; i++)
            {
                int b = (int)Math.Round(Math.Sqrt(1 - i * i / 676d) * 10);
                int shift = (i + 30 + 5 * (j % 2)) % 10;
                uint c = shift == 0 ? Black : shift == 1 ? Iron : Mix(Iron, Slate, 90 + j * 40);
                p.Rect(x + i, y + b + 1 + 4 * j, 1, 4, c);
                p.Dot(x + i, y + b + 1 + 4 * j, Black);
            }
        p.Oval(x, y + 2, 27, 12, Black);
        p.Oval(x, y + 2, 26, 11, RGB(0xce9f6b));
        for (int j = 0; j < 16; j++)
        {
            double a = j * Math.Tau / 16;
            p.Line(x, y + 2, x + (int)(26 * Math.Cos(a)), y + 2 + (int)(11 * Math.Sin(a)), Navy);
        }
        p.Oval(x, y + 2, 22, 9, Slate);
        p.Oval(x, y + 2, 21, 8, Glow);
        p.Oval(x, y + 3, 20, 7, Sea);
        p.Oval(x, y + 4, 18, 6, Shadow);
        p.Oval(x, y + 4, 16, 5, Black);
        for (int k = 0; k < 22; k++)
        {
            int px = Noise(k, x) % 27 - 13, py = Noise(k, y) % 7;
            p.Dot(x + px, y + py, k % 4 == 0 ? Glow : Sea);
        }
        p.Glow(x, y + 3, 21, 0, 42, 46);
        for (int j = -2; j <= 2; j++)
            Gem(p, x + j * 10, y + 17 - 2 * j * j, j == 0 ? 7 : 3, Glow, Sea);
        for (int side = -1; side <= 1; side += 2)
        {
            Gem(p, x + side * 33, y, 5, Gold, Clay);
            Flare(p, x + side * 25, y - 15, 2, Gold);
        }
        Flare(p, x - 13, y + 2, 2, Ice);
    }
    // Capitales de l'enseigne, sept colonnes par lettre.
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
    public static Pixel Icon()
    {
        Pixel p = new(96, 96);
        Vault(p, 48, 90, 58);
        for (int k = 0; k < 4; k++)
            p.Frame(k, k, 96 - 2 * k, 96 - 2 * k, k == 0 ? Black : k == 1 ? Bronze : k == 2 ? Clay : Black);
        Crest(p, 48, 48);
        return p;
    }
    public static Pixel Banner()
    {
        Pixel p = new(336, 96);
        Vault(p, 168, 90, 146);
        Crest(p, 81, 48);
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
        Crest(p, 160, 48);
        Sign(p, "DUNGEON MASTER", 160, 94, 2);
        Flare(p, 63, 95, 3, Light);
        Flare(p, 235, 113, 2, Gold);
        Mark(p, 160, 127, 83);
        return p;
    }
}
