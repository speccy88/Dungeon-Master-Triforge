using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;
using static ValboisDungeon.Art.Pixel;
namespace ValboisDungeon.Art;

public sealed partial class Scene
{
    // Ornements recomposés avec les sols, seulement lors d'un changement de topologie.
    void Masonry()
    {
        for (int p = 0; p < Size; p++)
        {
            var t = mine.C[p];
            int x = X(p) * 16, y = Y(p) * 16, n = Noise(X(p), Y(p));
            if (t.Land == Ground.Stone)
            {
                if (n < 75 && !Open(Next(p, 2)))
                {
                    ground.Line(x + 5, y + 4, x + 3, y + 8, RGB(0x706580));
                    ground.Line(x + 6, y + 4, x + 5, y + 10, RGB(0x352f4d));
                    ground.Blend(x + 8, y + 11, Light, 67);
                }
                continue;
            }
            if (t.Land != Ground.Floor || t.Room != Room.None || t.Device != Device.None)
                continue;
            bool openH = Open(Next(p, 1)) && Open(Next(p, 3));
            bool openV = Open(Next(p, 0)) && Open(Next(p, 2));
            if (!t.Owned)
            {
                bool across = openH && !Open(Next(p, 0)) && !Open(Next(p, 2));
                bool along = openV && !Open(Next(p, 1)) && !Open(Next(p, 3));
                if (across || along)
                    Track(x, y, along, n);
                continue;
            }
            if (n % 5 == 0)
            {
                // Petites incrustations sur le dallage revendiqué.
                ground.Line(x + 6, y + 8, x + 8, y + 6, RGB(0x373544));
                ground.Line(x + 8, y + 6, x + 10, y + 8, RGB(0x373544));
                ground.Line(x + 6, y + 8, x + 8, y + 10, RGB(0x766876));
                ground.Line(x + 8, y + 10, x + 10, y + 8, RGB(0x766876));
                ground.Dot(x + 8, y + 8, RGB(0x9c846a));
            }
            else if (n % 7 == 0)
            {
                ground.Line(x + 13, y + 2, x + 9, y + 6, RGB(0x393843));
                ground.Line(x + 10, y + 6, x + 12, y + 8, RGB(0x393843));
                ground.Dot(x + 9, y + 7, RGB(0x81726f));
            }
            if (p >= N && Distance(p, Centre) > 6 && !Open(Next(p, 0)) && openH && n % 3 == 0 &&
                mine.C[p - N].Land == Ground.Soil)
                Brace(x + 8, y);
        }
        Courtyard();
    }
    // Les vieux rails s'arrêtent quand le passage est revendiqué.
    void Track(int x, int y, bool vertical, int seed)
    {
        void Stroke(int i, int j, int w, int h, uint c, int alpha = 256)
        {
            if (vertical)
                ground.Rect(x + j, y + i, h, w, c, alpha);
            else
                ground.Rect(x + i, y + j, w, h, c, alpha);
        }
        for (int i = 2; i < 16; i += 8)
        {
            Stroke(i, 2, 4, 13, Ink, 128);
            Stroke(i, 2, 3, 12, RGB(0x68402e));
            Stroke(i, 2, 1, 11, RGB(0x986041));
            Stroke(i, seed % 9 + 3, 2, 1, Ink, 105);
        }
        for (int j = 4; j < 13; j += 7)
        {
            Stroke(0, j, 16, 2, Ink, 184);
            Stroke(0, j, 16, 1, RGB(0x82716a));
            Stroke(2, j, 1, 1, RGB(0xd1a678));
            Stroke(10, j, 1, 1, RGB(0xd1a678));
        }
    }
    void Brace(int x, int y)
    {
        ground.Oval(x, y + 2, 5, 2, Ink, 128);
        ground.Rect(x - 3, y - 13, 7, 16, Ink);
        ground.Rect(x - 2, y - 12, 5, 14, RGB(0x753e2b));
        ground.Rect(x - 2, y - 11, 1, 13, RGB(0xb47847));
        ground.Rect(x, y - 10, 1, 9, RGB(0x4f2a25));
        ground.Rect(x - 7, y - 14, 15, 5, Ink);
        ground.Rect(x - 6, y - 13, 13, 3, RGB(0x87412c));
        ground.Rect(x - 6, y - 13, 13, 1, RGB(0xe49751));
        for (int i = -10; i < 3; i += 10)
        {
            ground.Rect(x - 3, y + i - 1, 7, 3, Ink);
            ground.Rect(x - 3, y + i, 7, 1, RGB(0x756573));
            ground.Dot(x - 1, y + i, RGB(0xbaa69f));
        }
    }
    void Courtyard()
    {
        const int cx = Mid * 16 + 8, cy = cx + 3;
        // Dalle de la margelle. Les bases des salles voisines ont priorité sur la rosace.
        for (int j = -30; j <= 30; j++)
            for (int i = -36; i <= 36; i++)
            {
                int x = cx + i, y = cy + j;
                var cell = mine.C[At(x / 16, y / 16)];
                if (cell.Room != Room.None || cell.Device != Device.None)
                    continue;
                double r = Math.Sqrt(i * i + j * j * 1.46);
                if (r > 35.3)
                    continue;
                double a = (Math.Atan2(j * 1.21, i) / Math.Tau + .5) * 20;
                double segment = a - Math.Floor(a);
                uint baseColor = ground.Get(x, y);
                uint stone = Mix(baseColor, RGB(0x384851), 122);
                if (r < 22)
                    stone = Tint(stone, 138);
                else if (r < 24)
                    stone = RGB(0x212031);
                else if (r < 25)
                    stone = RGB(0x857367);
                else if (r < 30)
                {
                    stone = Tint(stone, 220 + Noise((int)a, 2) % 66);
                    if (segment < .095)
                        stone = RGB(0x252331);
                    else if (segment < .19)
                        stone = RGB(0x6c6c6e);
                    if (r > 29)
                        stone = Tint(stone, 318);
                }
                else if (r < 31.3)
                    stone = RGB(0x242331);
                else if (r < 32.2)
                    stone = RGB(0x997453);
                else if (r < 33.1)
                    stone = RGB(0x3e2d32);
                else
                    stone = Tint(baseColor, 207);
                ground.Dot(x, y, stone);
            }
        for (int k = 0; k < 8; k++)
        {
            double a = k * Math.PI / 4;
            int x = cx + (int)Math.Round(Math.Cos(a) * 31), y = cy + (int)Math.Round(Math.Sin(a) * 25);
            var c = mine.C[At(x / 16, y / 16)];
            if (c.Room != Room.None || c.Device != Device.None)
                continue;
            ground.Oval(x, y, 2, 2, RGB(0x181620));
            ground.Rect(x - 1, y - 1, 3, 3, RGB(0x927148));
            ground.Dot(x, y, RGB(0x7dd8be));
            ground.Dot(x, y - 1, RGB(0xffdd9b));
        }
        ground.Glow(cx, cy, 53, -5, 10, 12);
    }
}
