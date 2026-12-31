using static ValboisDungeon.Art.Pixel;

namespace ValboisDungeon.Art;

public sealed partial class Scene
{
    // L'ouverture est un ellipse vue de trois quarts. La lèvre du fond et celle de devant
    // encadrent deux passes de dessin, pour les arrivées et les retours des habitants.
    void Well(int x, int y, bool front)
    {
        if (!front)
        {
            img.Oval(x + 1, y + 7, 25, 16, Ink, 152);
            img.Oval(x, y + 5, 24, 16, Ink);
            img.Oval(x, y + 4, 23, 15, RGB(0x403e54));
            DrawRing(x, y + 3, 23, 15, RGB(0xaca192), RGB(0x575068), 14);
            img.Oval(x, y + 2, 21, 14, Ink);
            img.Oval(x, y - 2, 21, 14, RGB(0x263040));
            img.Oval(x, y - 4, 21, 14, Ink);
            DrawRing(x, y - 5, 21, 14, RGB(0xdfd2ac), RGB(0x877f88), 16);
            img.Oval(x, y - 5, 17, 11, RGB(0x273245));
            img.Oval(x, y - 5, 16, 10, RGB(0x1fb3b3));
            img.Oval(x, y - 4, 15, 9, RGB(0x113f56));
            img.Oval(x, y - 2, 14, 7, RGB(0x0f2439));
            img.Oval(x, y, 12, 5, RGB(0x080e1e));
            for (int i = 0; i < 22; i++)
            {
                double t = tick * .06 + i * .83;
                int r = 4 + (tick + i * 3) % 26 / 3;
                int u = x + (int)(Math.Cos(t) * r), v = y - 1 + (int)(Math.Sin(t) * r * .5);
                img.Dot(u, v, i % 6 == 1 ? Mint : Teal);
            }
            for (int i = 0; i < 16; i++)
            {
                double a = tick * .043 + i * .021;
                int u = x + (int)Math.Round(15 * Math.Cos(a)), v = y - 5 + (int)Math.Round(9 * Math.Sin(a));
                img.Dot(u, v, i < 10 ? Mint : Light);
            }
            img.Glow(x, y - 5, 22, -3, 34, 36);
            return;
        }
        for (int j = -1; j <= 16; j++)
            for (int i = -21; i <= 21; i++)
            {
                double z = Math.Sqrt(Math.Max(0, 1 - i * i / 441d));
                int top = (int)Math.Round(14 * z) - 5;
                if (j < top || j > top + 6)
                    continue;
                uint c = (i + 23) % 7 == 0 ? RGB(0x242036) : j == top ? RGB(0xd7bd90) : j == top + 1 ? RGB(0x827277) : j == top + 6 ? Ink : RGB(0x514e61);
                img.Dot(x + i, y + j, c);
            }
        for (int i = -18; i <= 18; i++)
        {
            int h = (int)Math.Round(13 * Math.Sqrt(1 - i * i / 400d));
            img.Dot(x + i, y + h - 2, Ink);
            img.Dot(x + i, y + h - 1, Teal);
            if (i % 3 != 0)
                img.Dot(x + i, y + h, Mint);
        }
        for (int i = -2; i <= 2; i++)
        {
            int u = x + i * 9, v = y + 11 - i * i * 2;
            img.Oval(u, v, 3, 4, Ink);
            img.Oval(u, v, 2, 3, Amber);
            img.Oval(u, v - 1, 2, 2, Gold);
            img.Oval(u, v - 1, 1, 1, Teal);
            img.Dot(u, v - 2, Mint);
        }
        Diamond(x, y + 12, 4, RGB(0x57f9dd));
        img.Glow(x, y + 11, 13, 0, 26, 32);
        if (mine.S.Well < mine.MaxWell * 2 / 3)
        {
            img.Line(x - 14, y + 5, x - 11, y + 9, Ink);
            img.Line(x - 11, y + 9, x - 14, y + 13, Ink);
            if (mine.S.Well < mine.MaxWell / 3)
                img.Line(x + 7, y + 7, x + 11, y + 15, Blood);
        }
    }
    void DrawRing(int x, int y, int w, int h, uint a, uint b, int stones)
    {
        for (int j = -h; j <= h; j++)
            for (int i = -w; i <= w; i++)
            {
                double r = i * i / (double)(w * w) + j * j / (double)(h * h);
                if (r > 1.03 || r < .50)
                    continue;
                double theta = Math.Atan2(j / (double)h, i / (double)w) * stones / Math.Tau;
                double f = theta - Math.Floor(theta);
                uint c = Mix(a, b, 74 + j * 4 + (int)Math.Abs(theta) % 3 * 26);
                if (f < .09)
                    c = Ink;
                else if (f < .20 || r > .92)
                    c = Tint(c, 314);
                if (r < .65)
                    c = Tint(c, 166);
                img.Dot(x + i, y + j, c);
            }
    }
    void Lamp(int x, int y, int seed, bool pillar)
    {
        if (pillar)
        {
            img.Rect(x - 5, y - 6, 11, 13, Ink);
            img.Rect(x - 4, y - 5, 9, 10, RGB(0x615264));
            img.Rect(x - 3, y - 5, 2, 10, RGB(0xaf9491));
            img.Rect(x - 6, y + 3, 13, 3, Ink);
            img.Rect(x - 5, y + 3, 11, 1, RGB(0xd9b48c));
        }
        var pic = recipes["Lamp"];
        if (pic != null)
            img.Paste(pic, x - 8, y - 17);
        else
            img.Rect(x - 5, y - 9, 10, 8, Amber);
        int u = tick / 2 + seed;
        int f = Noise(u, seed) % 4;
        img.Oval(x, y - 12, 4, 5, RGB(0xe7431e));
        img.Oval(x, y - 13, 3, 6, RGB(0xff8721));
        img.Oval(x + f - 2, y - 17, 1, 3 + f, Gold);
        img.Oval(x, y - 12, 2, 4, RGB(0xffe54b));
        img.Oval(x, y - 11, 1, 2, RGB(0xffffd4));
        img.Glow(x, y - 12, 31 + f, 46, 17, -1);
        img.Glow(x, y - 12, 12, 62, 30, 4);
        img.Dot(x - 3 + Noise(seed, u / 8) % 8, y - 16 - u % 11, Gold);
    }
    void Diamond(int x, int y, int size, uint c)
    {
        for (int i = -size; i <= size; i++)
        {
            int w = size - Math.Abs(i);
            img.Rect(x - w - 1, y + i, w * 2 + 3, 1, Ink);
            img.Rect(x - w, y + i, 2 * w + 1, 1, i > 0 ? Tint(c, 160) : c);
            if (i < 0)
                img.Dot(x - w, y + i, Light);
        }
    }
}
