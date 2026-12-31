using static ValboisDungeon.Core.Grid;

namespace ValboisDungeon.Core;

// A concentric square-to-disc projection keeps the edges and corner cells of
// the entire board on the dial. Both axes point in the same direction as View.
public static class Compass
{
    public const int Radius = 63, Center = 74, Side = Center * 2 + 1;
    public static (int X, int Y) Project(int p)
    {
        double x = (X(p) + .5) / (N * .5) - 1, y = (Y(p) + .5) / (N * .5) - 1;
        bool horiz = Math.Abs(x) >= Math.Abs(y);
        double r = (horiz ? x : y) * Radius;
        double a = Math.PI / 4 * (horiz ? y / x : x / y);
        int u = Center + (int)Math.Round(r * Math.Cos(a));
        int v = Center + (int)Math.Round(r * Math.Sin(a));
        return horiz ? (u, v) : (v, u);
    }
    public static (int X, int Y) World(int u, int v)
    {
        int x = u - Center, y = v - Center;
        double r = Math.Sqrt(x * x + y * y) / Radius;
        if (r > 1)
            return (-1, -1);
        if (r == 0)
            return (Pixels / 2, Pixels / 2);
        bool horiz = Math.Abs(x) >= Math.Abs(y);
        double a = 4 / Math.PI * Math.Atan(horiz ? (double)y / x : (double)x / y);
        r *= Math.Sign(horiz ? x : y);
        static int Coord(double d) => Math.Clamp((int)((d + 1) * Pixels / 2), 0, Pixels - 1);
        return horiz ? (Coord(r), Coord(r * a)) : (Coord(r * a), Coord(r));
    }
    public static int Cell(int u, int v)
    {
        var (x, y) = World(u, v);
        return At(x >> 4, y >> 4);
    }
}
