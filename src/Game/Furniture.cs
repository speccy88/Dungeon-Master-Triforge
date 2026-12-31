using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;
using static ValboisDungeon.Art.Pixel;

namespace ValboisDungeon.Art;

public sealed partial class Scene
{
    void Prop(int p, int x, int y, bool planning)
    {
        var t = mine.C[p];
        var s = mine.S;
        int alpha = planning ? 144 : 256;
        void Put(string key, int dx = 0, int dy = 0)
        {
            if (recipes[key] is { } obj)
                img.Paste(obj, x - obj.W / 2 + dx, y - obj.H + dy, false, alpha);
        }
        var u = s.People.Find(a => a.Pos == p);
        img.Oval(x, y - 2, 7, 3, Ink, 96);
        switch (t.Room)
        {
            case Room.Treasury:
                int i = mine.Stations[(int)t.Room].IndexOf(p);
                if (i < 0)
                    break;
                int stored = Math.Clamp(s.Gold - mine.R.Trésor * i, 0, mine.R.Trésor);
                if (i % 2 == 0)
                {
                    Put(stored > 0 ? "Open" : "Chest");
                    if (stored > 0)
                    {
                        img.Rect(x - 7, y - 10, 14, 11, Ink, alpha);
                        img.Rect(x - 6, y - 9, 12, 9, RGB(0x773425), alpha);
                        img.Rect(x - 6, y - 9, 12, 5, RGB(0x302334), alpha);
                        for (int h = 0; h < stored; h += 25)
                        {
                            if (planning)
                                break;
                            int j = h / 25;
                            Gem(j == 0 ? 20 : j == 1 ? 5 : 1, x + (j == 0 ? -4 : j == 1 ? 4 : 0), y - 6 - (j > 1 ? 3 : 0));
                        }
                        img.Rect(x - 7, y - 6, 14, 6, RGB(0x6d2921), alpha);
                        img.Rect(x - 7, y - 6, 14, 1, Gold, alpha);
                        for (int k = -5; k <= 5; k += 10)
                            img.Rect(x + k - 1, y - 6, 2, 6, RGB(0xcc8f3c), alpha);
                        img.Rect(x - 2, y - 5, 4, 4, Gold, alpha);
                        img.Rect(x - 1, y - 4, 2, 2, Ink, alpha);
                    }
                }
                else
                {
                    Put("Plinth");
                    if (!planning)
                    {
                        for (int h = 0; h < stored; h += 35)
                        {
                            int k = h / 35;
                            img.Oval(x + 4 * (k - 1), y - 4, 2, 1, Ink);
                            Gem(k == 0 ? 20 : k == 1 ? 5 : 1, x + 4 * (k - 1), y - 5 - (k == 1 ? 2 : 0));
                        }
                    }
                }
                break;
            case Room.Dorm:
                if (!mine.OccupiedBeds.Contains(p))
                {
                    img.Rect(x - 3, y - 6, 6, 1, Gold, 115);
                    return;
                }
                bool large = s.People.Any(a => a.Role == Role.Giant && (a.Bed == p || a.Bed2 == p));
                uint cloth = large ? RGB(0x334b6d) : RGB(0x872e4c);
                img.Rect(x - 6, y - 15, 12, 16, Ink, alpha);
                img.Rect(x - 6, y - 13, 12, 13, RGB(0x64301e), alpha);
                img.Rect(x - 5, y - 13, 10, 12, RGB(0xd49845), alpha);
                for (int k = -6; k <= 6; k += 12)
                {
                    img.Rect(x + k - 1, y - 16, 3, 18, Ink, alpha);
                    img.Rect(x + k, y - 15, 1, 16, RGB(0xb16537), alpha);
                    img.Rect(x + k - 1, y - 15, 2, 2, Gold, alpha);
                    img.Dot(x + k - 1, y - 15, Light);
                    img.Rect(x + k - 1, y - 2, 2, 2, Amber, alpha);
                }
                img.Oval(x, y - 11, 4, 2, Bone, alpha);
                img.Rect(x - 3, y - 12, 5, 1, Light, alpha);
                img.Dot(x + 3, y - 10, RGB(0xbc8757));
                img.Rect(x - 5, y - 9, 11, 8, cloth, alpha);
                img.Rect(x - 5, y - 9, 11, 1, Light, alpha);
                img.Rect(x - 5, y - 8, 11, 1, large ? Teal : RGB(0xf18470), alpha);
                img.Rect(x + 4, y - 7, 2, 6, Ink, 72);
                img.Rect(x - 5, y - 7, 1, 6, large ? Mint : RGB(0xe4535b), 130);
                for (int k = -3; k <= 4; k += 2)
                    img.Dot(x + k, y - 3, RGB(0xda985f));
                img.Rect(x - 6, y, 13, 1, RGB(0x8a5439), alpha);
                break;
            case Room.Coop:
                img.Oval(x, y - 5, 7, 4, RGB(0x633622));
                img.Oval(x, y - 6, 6, 3, Gold);
                for (int k = 0; k < 6; k++)
                {
                    int px = x - 6 + 2 * k;
                    img.Line(px, y - 4 + (k % 2), px + 2, y - 5 + (k % 2), k % 2 == 0 ? Light : Amber);
                }
                img.Oval(x, y - 6, 5, 2, RGB(0x814028));
                for (int j = -1; j <= 1; j++)
                    img.Oval(x + j * 3, y - 6 + j % 2, 1, 2, Bone);
                break;
            case Room.Yard:
                int sway = u?.Swing > s.Time ? 2 : 0;
                img.Rect(x - 2, y - 15, 4, 14, Ink);
                img.Rect(x - 1, y - 13, 2, 12, Amber);
                img.Rect(x - 7, y - 10, 14, 2, RGB(0xbd754d));
                img.Rect(x - 5, y - 2, 10, 2, Amber);
                img.Rect(x - 5, y - 9, 5, 5, Ink);
                img.Rect(x - 4, y - 8, 4, 4, RGB(0x64899d));
                img.Rect(x - 3, y - 8, 1, 5, Light);
                img.Rect(x - 4, y - 7, 3, 1, Light);
                for (int r = 6; r >= 0; r -= 2)
                    img.Oval(x + sway, y - 14, r, r, r switch
                    {
                        6 => Ink,
                        4 => Blood,
                        2 => Light,
                        _ => Blood
                    }, alpha);
                break;
            case Room.Forge:
                Put("Hearth", 0, -4);
                img.Rect(x - 7, y - 6, 14, 5, Ink);
                img.Rect(x - 6, y - 7, 12, 3, RGB(0x78879c));
                img.Rect(x - 5, y - 7, 10, 1, Bone);
                img.Rect(x - 3, y - 4, 6, 3, RGB(0x484460));
                img.Oval(x + 1, y - 12, 4, 2, RGB(0xff6628));
                img.Rect(x - 1, y - 13, 4, 2, Gold);
                img.Oval(x - 4, y - 11, 3, 3, Ink);
                img.Oval(x - 4, y - 11, 2, 2, RGB(0x879099));
                img.Line(x - 4, y - 13, x - 4, y - 9, Light);
                img.Line(x - 6, y - 11, x - 2, y - 11, Light);
                img.Dot(x - 4, y - 11, Ink);
                img.Rect(x - 5, y - 3, 9, 2, RGB(0x775142));
                img.Glow(x, y - 13, 15 + tick / 8 % 3, 52, 12, -2);
                break;
            case Room.Archive:
                img.Rect(x - 7, y - 17, 14, 11, Ink);
                for (int b = 0; b < 6; b++)
                    img.Rect(x - 6 + b * 2, y - 15 + (b % 2), 1, 7, b % 3 == 0 ? Mint : b % 3 == 1 ? Gold : Blood, alpha);
                img.Rect(x - 7, y - 8, 14, 2, RGB(0x90553b));
                img.Rect(x - 7, y - 16, 14, 1, RGB(0xae6743));
                Put("Desk", 0, 4);
                int f = u?.Act == Act.Study ? tick / 8 % 3 : 0;
                img.Rect(x - 5, y - 7, 10, 5, Bone);
                img.Rect(x - 1 + f, y - 7, 1, 5, Amber);
                img.Rect(x + 5, y - 10, 2, 5, RGB(0xcf8047));
                img.Dot(x + 5, y - 10, Light);
                img.Rect(x - 4, y - 6, 2, 1, Amber);
                img.Rect(x + 2, y - 4, 2, 1, Amber);
                img.Glow(x + 5, y - 10, 10, 34, 14, 2);
                if (mine.Detection)
                    Diamond(x, y - 20 + tick / 20 % 2, 2, Mint);
                break;
        }
        if (t.Device == Device.None)
            return;
        var d = mine.R.Dispositifs[t.Device];
        bool ready = s.Time >= t.ReadyAt;
        switch (t.Device)
        {
            case Device.Wall:
            case Device.Door:
                bool door = t.Device == Device.Door;
                img.Rect(x - 8, y - 20, 16, 22, Ink, alpha);
                for (int j = 0; j < 4; j++)
                    for (int k = -1; k <= 2; k++)
                    {
                        int l = k * 8 + j % 2 * 4;
                        img.Rect(x - 8 + Math.Max(l, 0), y - 19 + j * 5, Math.Min(16, l + 7) - Math.Max(l, 0), 4,
                            j == 0 ? RGB(0xc0adb2) : RGB(0x63566e), alpha);
                    }
                if (door)
                {
                    img.Rect(x - 6, y - 16, 12, 16, Ink);
                    for (int k = -4; k <= 4; k += 4)
                        img.Rect(x + k - 1, y - 14, 3, t.Locked ? 14 : 8, Amber);
                    img.Rect(x - 6, y - 13, 12, 2, Gold);
                    img.Rect(x - 5, y - 8, 10, 2, t.Locked ? Blood : Mint);
                }
                if (t.Braced)
                {
                    for (int k = -5; k <= 5; k += 10)
                    {
                        img.Rect(x + k - 1, y - 19, 3, 20, Ink);
                        img.Rect(x + k, y - 18, 1, 18, RGB(0x9d7952));
                        for (int j = -16; j < 0; j += 6)
                            img.Dot(x + k, y + j, Light);
                    }
                }
                if (t.Cracks > 0)
                    Crack(x, y - 9, t.Cracks);
                break;
            case Device.Turret:
                Put("Idol");
                Arrow(x, y - 9, t.Facing, ready ? Light : Blood);
                break;
            case Device.Spikes:
                Put("Spike");
                for (int k = -4; k <= 4; k += 4)
                    img.Line(x + k, y - 3, x + k + 1, y - (ready ? 6 : 12), Bone);
                break;
            case Device.Seal:
                Diamond(x, y - 7, 6, Teal);
                Diamond(x, y - 7, 4, RGB(0x33285f));
                Diamond(x, y - 7, 2, Mint);
                break;
        }
        if (d.Charges > 0)
        {
            img.Rect(x - 7, y - 1, 14, 3, Ink);
            img.Rect(x - 6, y, Math.Max(1, t.Ammo * 12 / mine.Charges(t.Device)), 1, ready ? Mint : Gold);
            if (t.Ammo == 0)
            {
                img.Line(x - 4, y - 9, x + 3, y - 2, Blood);
                img.Line(x + 3, y - 9, x - 4, y - 2, Blood);
            }
        }
    }
    void Effect(Pulse e)
    {
        int x = SX(e.Pos), y = SY(e.Pos), tx = SX(e.Target), ty = SY(e.Target);
        int age = tick - e.Born * 6;
        float t = Math.Clamp(age / (6f * e.Life), 0, 1);
        if (e.Kind is Fx.Rune or Fx.Ripple)
        {
            PowerBurst(e, x, y, t);
            return;
        }
        if (e.Kind is Fx.Magic or Fx.Arrow or Fx.Blow)
        {
            int a = (int)(x + (tx - x) * t), b = (int)(y + (ty - y) * t) - 8;
            if (e.Kind == Fx.Arrow)
                Arrow(a, b, Dir(e.Pos, e.Target), Light);
            else
            {
                img.Line(a - 3, b, a + 3, b, Light);
                img.Line(a, b - 3, a, b + 3, Mint);
                img.Glow(a, b, 10, 40, 32, 26);
            }
            return;
        }
        if (e.Kind == Fx.Coin)
        {
            Gem(e.Variant >= 20 ? 20 : 5, x, y - 15 - (int)(12 * t));
            return;
        }
        if (e.Kind == Fx.Warning)
        {
            if (age % 14 < 9)
            {
                img.Rect(x - 1, y - 22, 3, 7, Gold);
                img.Rect(x - 1, y - 13, 3, 3, Blood);
            }
            return;
        }
        uint color = e.Kind switch
        {
            Fx.Arrival => Mint,
            Fx.Fire => RGB(0xff7a2c),
            Fx.Sparks => Gold,
            Fx.Dust => RGB(0xdcaa77),
            Fx.Feathers => Bone,
            Fx.Wood => Amber,
            _ => Light
        };
        for (int i = 0; i < 9; i++)
        {
            double phase = i * 2.39 + e.Born;
            int r = e.Kind == Fx.Shock ? 32 : 5 + Noise(i, e.Born) % 10;
            int px = x + (int)(t * r * Math.Cos(phase) + (tx - x) * t * .6);
            int py = y + (int)(t * r * Math.Sin(phase) * .65 - 7 * Math.Sin(t * Math.PI) + (ty - y) * t * .5);
            img.Rect(px, py, i % 2 + 1, 1, color, (int)(255 * (1 - t)));
        }
    }
    void Diagnostic()
    {
        for (int p = 0; p < Size; p++)
        {
            int x = SX(p), y = SY(p);
            if (mine.Linked[p])
                img.Rect(x - 8, y - 8, 16, 16, Mint, 36);
            else if (mine.C[p].Hard)
                img.Dot(x, y, Blood);
            if (mine.C[p].Job?.Owner > 0)
                Diamond(x, y, 3, Gold);
        }
        foreach (var route in mine.Paths.Values)
            for (int i = 1; i < route.Length; i++)
                img.Line(SX(route[i - 1]), SY(route[i - 1]), SX(route[i]), SY(route[i]), Light);
    }
}
