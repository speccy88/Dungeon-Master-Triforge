using ValboisDungeon.Core;
using static ValboisDungeon.Art.Pixel;
namespace ValboisDungeon.Art;

// Draw at the mine's native pixel size. Each unit has front/back versions of
// the same four poses. The engine mirrors them for the opposite direction.
public static class RoyalArt
{
    static readonly uint Ink = RGB(0x1c1029), Dark = RGB(0x483546), White = RGB(0xfff5d5),
        Ice = RGB(0xceefff), Steel = RGB(0x8299c4), Shadow = RGB(0x495582), Gilt = RGB(0xffc34d),
        Honey = RGB(0xcc7429), Wine = RGB(0x922542), Red = RGB(0xff3e49), Blue = RGB(0x3452a7),
        Sky = RGB(0x4bc4fe), Leather = RGB(0x7e432f), Face = RGB(0xffc289), Teal = RGB(0x25896f);

    public static Pixel[] Poses(Role role) => Enumerable.Range(0, 8).Select(i =>
        Figure(role, i % 4, i >= 4)).ToArray();

    static void Crest(Pixel p, int x, int y)
    {
        p.Dot(x, y - 2, White);
        p.Rect(x - 1, y - 1, 3, 1, Gilt);
        p.Dot(x - 1, y, White);
        p.Dot(x + 1, y, White);
        p.Rect(x - 2, y + 1, 2, 1, Gilt);
        p.Rect(x + 1, y + 1, 2, 1, Gilt);
    }

    public static void LinkShield(Pixel p, int x, int y, bool parry)
    {
        for (int i = -5; i <= 5; i++)
        {
            int w = i < -3 ? 4 + i + 3 : i > 1 ? 5 - i : 4;
            p.Rect(x - w - 1, y + i, w * 2 + 3, 1, Ink);
            p.Rect(x - w, y + i, w * 2 + 1, 1, parry ? White : i < 2 ? Ice : Steel);
            if (w > 0 && i != -5)
                p.Rect(x - w + 1, y + i, 2 * w - 1, 1, parry ? Teal : Blue);
        }
        Crest(p, x, y - 1);
        p.Line(x - 2, y + 1, x, y + 3, Red);
        p.Line(x + 2, y + 1, x, y + 3, Red);
    }

    static Pixel Figure(Role role, int pose, bool back)
    {
        var p = new Pixel(27, 30);
        bool princess = role == Role.Zelda, spear = role == Role.Sapper;
        int x = 13, y = 11 + (pose == 1 ? 1 : 0);
        uint plate = princess ? Leather : spear ? Teal : Shadow;
        uint edge = princess || spear ? Gilt : Ice;
        if (princess)
        {
            // Silk skirt parts as the front foot moves.
            for (int j = 0; j < 12; j++)
            {
                int w = 3 + j / 2;
                int u = x + (pose == 1 ? j / 5 : -j / 7);
                p.Rect(u - w, y + 6 + j, w * 2 + 1, 1, Ink);
                p.Rect(u - w + 1, y + 6 + j, w * 2 - 1, 1, j == 11 ? Steel : Ice);
                p.Dot(u - w + 2, y + 6 + j, White);
            }
        }
        foreach (int sign in new[] { -1, 1 })
        {
            int u = x + sign * (pose == 2 ? 4 : 3), v = 28 - (pose == 1 && sign > 0 ? 2 : 0);
            p.Rect(u - 2, y + 7, 5, v - y - 5, Ink);
            p.Rect(u - 1, y + 7, 3, v - y - 7, princess || spear ? White : Steel);
            p.Rect(u - 1, v - 4, 3, 5, princess || spear ? Leather : Shadow);
            p.Rect(u - 1, v - 5, 3, 1, princess ? Gilt : spear ? Teal : Ice);
            p.Dot(u - 1, v - 3, edge);
        }
        p.Rect(x - 5, y, 11, 11, Ink);
        p.Rect(x - 4, y + 1, 9, 9, plate);
        p.Rect(x - 4, y + 2, 9, 4, princess ? Honey : spear ? Ice : Steel);
        p.Rect(x - 4, y + 7, 9, 1, Dark);
        p.Rect(x - 1, y + 7, 3, 1, Gilt);
        if (!back)
        {
            p.Line(x - 3, y + 3, x, y + 5, spear ? Wine : edge);
            p.Line(x + 3, y + 3, x, y + 5, spear ? Wine : edge);
            p.Dot(x, y + 3, princess ? Sky : Ink);
        }
        foreach (int k in new[] { -1, 1 })
        {
            int u = x + k * 5;
            p.Oval(u, y + 2, 2, 2, Ink);
            p.Oval(u, y + 2, 2, 1, princess ? Honey : plate);
            p.Rect(u - 1, y + 1, 3, 1, edge);
            p.Rect(u - 1, y + 4, 3, 3, Ink);
            p.Rect(u, y + 4, 2, 2, princess ? White : Steel);
        }

        if (princess)
        {
            p.Oval(x, y - 4, 6, 6, Ink);
            p.Oval(x, y - 4, 5, 5, Honey);
            for (int k = -1; k <= 1; k += 2)
            {
                p.Line(x + k * 3, y - 4, x + k * 8, y - 6, Ink);
                p.Line(x + k * 3, y - 3, x + k * 7, y - 5, Face);
                p.Rect(x + 5 * k - 1, y - 4, 3, 8, Leather);
                p.Rect(x + 5 * k - 1, y - 4, 2, 7, Gilt);
                p.Dot(x + 5 * k, y + 4, Ice);
            }
            if (back)
            {
                p.Oval(x, y + 3, 4, 6, Honey);
                for (int k = -3; k <= 3; k += 2)
                    p.Line(x + k, y - 6, x + k - pose % 2, y + 6 - k % 3, Gilt);
                p.Rect(x - 3, y - 3, 7, 1, White);
            }
            else
            {
                p.Oval(x, y - 3, 4, 4, Face);
                p.Rect(x - 3, y, 7, 1, Leather);
                p.Rect(x - 2, y, 5, 1, Face);
                for (int k = -1; k <= 1; k += 2)
                {
                    p.Rect(x + k * 2 - 1, y - 4, 2, 2, White);
                    p.Rect(x + k * 2, y - 4, 1, 2, Blue);
                    p.Dot(x + k * 2, y - 2, Sky);
                    p.Rect(x + k * 2 - 1, y - 5, 3, 1, Dark);
                    p.Line(x + k * 4, y - 7, x + k, y - 6, Gilt);
                }
                p.Dot(x, y - 1, Wine);
            }
            p.Rect(x - 4, y - 8, 9, 1, Gilt);
            for (int k = -3; k <= 3; k += 2)
                p.Dot(x + k, y - 9, White);
            p.Rect(x - 1, y - 9, 3, 3, Gilt);
            p.Rect(x, y - 10, 1, 4, Red);
            p.Dot(x, y - 9, White);
        }
        else
        {
            uint metal = spear ? Gilt : Steel;
            p.Oval(x, y - 4, 6, 6, Ink);
            p.Oval(x, y - 4, 5, 5, metal);
            p.Oval(x - 1, y - 6, 3, 2, edge);
            p.Rect(x - 5, y - 4, 11, 6, Ink);
            p.Rect(x - 4, y - 4, 9, 5, metal);
            p.Rect(x - 4, y - 2, 9, 2, spear ? Honey : Shadow);
            if (!back)
            {
                p.Rect(x - 5, y - 5, 11, 2, Ink);
                p.Rect(x - 3, y - 6, 7, 1, White);
                p.Rect(x, y - 4, 1, 5, edge);
                p.Dot(x - 3, y - 2, Dark);
                p.Dot(x + 3, y - 2, Dark);
            }
            if (!spear)
            {
                p.Rect(x, 0, 6, 3, Ink);
                p.Rect(x + 1, 0, 4, 3, Blue);
                p.Rect(x + 2, 0, 3, 1, Sky);
                p.Line(x + 2, 2, x + 7, 6, Blue);
                p.Line(x + 1, 2, x + 6, 6, Shadow);
            }
            else
                p.Line(x - 1, y - 9, x, y - 6, White);
        }
        int hx = x - 6, hy = y + (pose == 3 ? 0 : 6);
        if (spear)
        {
            int sx = pose == 2 ? 1 : hx - 2;
            p.Line(hx, hy + 9, sx, 4, Ink);
            p.Line(hx - 1, hy + 9, sx - 1, 4, Leather);
            p.Line(sx, 1, sx, 6, Ice);
            p.Dot(sx + 1, 4, Steel);
            p.Dot(sx - 1, 4, Ice);
            p.Rect(sx - 1, 6, 3, 1, Gilt);
        }
        else
        {
            int ax = pose switch { 2 => 0, 3 => 7, _ => 2 };
            int ay = pose switch { 2 => hy - 3, 3 => 0, _ => y - 6 };
            p.Line(hx - 1, hy, ax - 1, ay, Ink);
            p.Line(hx + 1, hy, ax + 1, ay, princess ? Sky : Steel);
            p.Line(hx, hy, ax, ay, pose == 3 ? Gilt : Ice);
            p.Rect(hx - 3, hy - 2, 6, 2, princess ? Blue : Honey);
            p.Dot(hx, hy - 2, princess ? Sky : Gilt);
        }
        p.Rect(hx - 1, hy, 3, 2, princess ? Ice : Dark);
        if (!princess)
        {
            int u = x + 6, v = y + 5;
            for (int i = -4; i < 9; i++)
            {
                int w = spear ? 4 : Math.Min(5, Math.Min(i + 7, 8 - i));
                p.Rect(u - w - 1, v + i, 2 * w + 3, 1, Ink);
                p.Rect(u - w, v + i, 2 * w + 1, 1, Gilt);
                if (i is > -4 and < 8 && w > 0)
                    p.Rect(u - w + 1, v + i, 2 * w - 1, 1, spear ? White : Shadow);
            }
            Crest(p, u, v);
            p.Line(u - 2, v + 2, u, v + 5, spear ? Honey : Gilt);
            p.Line(u + 2, v + 2, u, v + 5, spear ? Honey : Gilt);
        }
        return p;
    }
}
