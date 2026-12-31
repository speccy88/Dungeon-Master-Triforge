using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;
using static ValboisDungeon.Art.Pixel;

namespace ValboisDungeon.Art;

public sealed partial class Scene
{
    static readonly uint Violet = RGB(0xe871ff);

    void PhantomGlow(Unit u, int x, int y, int top, bool stacked)
    {
        int left = mine.PhantomLeft(u);
        if (u.Act == Act.Emerge)
        {
            img.Glow(x, y - 9, 25, 67, 17, 108);
            return;
        }
        // A fading trail arcs through the actual direction of the hit.
        int phase = 24 - (u.Swing * 6 - tick);
        if (phase is >= 0 and < 24)
        {
            double heading = (u.Face - 1) * Math.PI / 2;
            int length = u.Combo == 0 ? 26 : 17;
            for (int k = 0; k < 19; k++)
            {
                double angle = heading + (phase - 9 - k * .38) * .127;
                int r = length - k / 6;
                int a = x + (int)Math.Round(r * Math.Cos(angle));
                int b = y - 10 + (int)Math.Round(.78 * r * Math.Sin(angle));
                img.Blend(a, b, Violet, 241 - 12 * k);
                img.Blend(a, b - 1, Light, 226 - 11 * k);
            }
        }
        for (int i = 0; i < 3; i++)
        {
            int age = (tick + 17 * i) % 51;
            int a = x + (int)(13 * Math.Cos(tick * .055 + i * 2.09));
            int b = y - 2 - age / 3;
            img.Blend(a, b, Violet, 250 - age * 4);
        }
        // Separate lifetime from health. The ring remains teal like the colony.
        uint color = left < 5 * Hz ? Gold : Violet;
        if (stacked)
        {
            int height = Math.Max(1, 13 * left / Mine.PhantomDuration);
            img.Rect(x - 19, y - 23, 3, 15, Ink);
            img.Rect(x - 18, y - 9 - height, 1, height, color);
        }
        else
        {
            int width = Math.Max(1, 16 * left / Mine.PhantomDuration);
            img.Rect(x - 9, top - 6, 18, 3, Ink);
            img.Rect(x - 8, top - 5, width, 1, color);
        }
    }

    void PowerTarget(int cursor, int lane)
    {
        if (lane == Mine.PhantomPower)
        {
            if (!Valid(cursor))
                return;
            bool valid = mine.S.Pending?.Target == cursor || mine.CheckPower(lane, cursor).Ok;
            uint tint = valid ? Violet : Blood;
            int x = SX(cursor), y = SY(cursor);
            img.Rect(x - 7, y - 7, 15, 15, tint, 78);
            img.Frame(x - 8, y - 8, 16, 16, tint);
            if (valid)
            {
                var pic = recipes.Frame("Phantom", 0);
                img.Paste(pic, x - pic.W / 2, y + 7 - pic.H, alpha: 168);
            }
            return;
        }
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
        uint c = e.Variant == Mine.PhantomPower ? Violet : Channels[e.Variant];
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
