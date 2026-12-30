using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;
using static ValboisDungeon.Art.Pixel;

namespace ValboisDungeon.Art;

public sealed partial class Scene
{
    void PowerTarget(int cursor, int lane)
    {
        uint color = Channels[lane];
        if (!mine.Linked[cursor] || mine.C[cursor].Solid)
            return;
        for (int j = -Mine.Radius; j <= Mine.Radius; j++)
            for (int i = -Mine.Radius; i <= Mine.Radius; i++)
            {
                int p = At(X(cursor) + i, Y(cursor) + j);
                if (!mine.InCircle(cursor, p))
                    continue;
                int x = SX(p), y = SY(p);
                img.Rect(x - 7, y - 7, 15, 15, color, 42);
                for (int k = -6; k < 8; k += 4)
                {
                    if (!mine.InCircle(cursor, Next(p, 0)))
                        img.Rect(x + k, y - 8, 2, 1, color);
                    if (!mine.InCircle(cursor, Next(p, 1)))
                        img.Rect(x + 7, y + k, 1, 2, color);
                    if (!mine.InCircle(cursor, Next(p, 2)))
                        img.Rect(x + k, y + 7, 2, 1, color);
                    if (!mine.InCircle(cursor, Next(p, 3)))
                        img.Rect(x - 8, y + k, 1, 2, color);
                }
                if (mine.AtCell[p] is { } a && mine.Affected(lane, cursor, a))
                {
                    img.Oval(x, y - 18, 4, 4, Ink);
                    img.Line(x - 2, y - 18, x + 2, y - 18, color);
                    if (lane == 2)
                        img.Line(x, y - 20, x, y - 16, color);
                }
            }
    }
    void PowerBurst(Pulse e, int x, int y, float t)
    {
        uint c = Channels[e.Variant];
        if (e.Kind == Fx.Ripple)
        {
            int r = (int)(4 + 34 * (1 - (1 - t) * (1 - t)));
            img.Glow(x, y, r, (int)(Red(c) * .32 * (1 - t)), (int)(Green(c) * .32 * (1 - t)), (int)(Blue(c) * .32 * (1 - t)));
            for (int k = 0; k < 30; k++)
            {
                double a = k * Math.PI / 15 + t * .8;
                int u = x + (int)(r * Math.Cos(a)), v = y + (int)(r * Math.Sin(a));
                img.Blend(u, v, c, (int)(250 * (1 - t)));
                img.Blend(u, v - 1, Light, (int)(150 * (1 - t)));
            }
            return;
        }
        for (int i = 0; i < 4; i++)
        {
            int u = x + (int)(Math.Cos(i * 1.57 + t * 3) * 7);
            int v = y + (int)(Math.Sin(i * 1.57 + t * 3) * 5) - (int)(t * 24);
            int alpha = (int)(252 * (1 - t * t));
            img.Rect(u - 1, v, 3, 1, c, alpha);
            img.Rect(u, v - 1, 1, 3, c, alpha);
            img.Blend(u, v, Light, alpha);
        }
    }
}
