using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;
using static ValboisDungeon.Art.Pixel;

namespace ValboisDungeon.Art;

public sealed partial class Scene
{
    readonly record struct Layer(int X, int Y, int Order, Unit Actor = null, Bird Fowl = null, int Tile = -1);
    readonly List<Layer> elements = new(128);
    int ox, oy;
    int SX(int p) => X(p) * 16 + 8 - ox;
    int SY(int p) => Y(p) * 16 + 8 - oy;
    public Pixel Draw(Mine world, View view, int sub, Tool tool, int cursor, int anchor, int heading, bool marking)
    {
        Prepare(world);
        if (img == null || img.W != view.WorldWidth || img.H != view.WorldHeight)
            img = new(view.WorldWidth, view.WorldHeight);
        ox = view.X0;
        oy = view.Y0;
        tick = mine.S.Time * 6 + sub;
        int x0 = Math.Max(0, ox), x1 = Math.Min(Pixels, img.W + ox);
        if (ox < 0 || oy < 0 || ox + img.W > Pixels || oy + img.H > Pixels)
            Array.Fill(img.Bits, RGB(0x110e1c));
        for (int y = Math.Max(oy, 0); y < Math.Min(Pixels, img.H + oy); y++)
            Array.Copy(ground.Bits, y * Pixels + x0, img.Bits, (y - oy) * img.W + x0 - ox, x1 - x0);
        Embers();
        Atmosphere();
        int wx = SX(Centre), wy = SY(Centre);
        foreach (int p in veins)
        {
            int x = SX(p), y = SY(p), n = (tick + Noise(p, p)) % 124;
            if (n < 21)
            {
                int r = Math.Min(n, 21 - n) / 4;
                img.Line(x - 3 - r, y - 4, x - 3 + r, y - 4, Light);
                img.Line(x - 3, y - 4 - r, x - 3, y - 4 + r, Light);
            }
        }
        foreach (int p in lights)
            Lamp(SX(p), SY(p) + 5, p, false);
        if (mine.C[NearWell(-1, -3)] is { Room: Room.None, Device: Device.None })
            Lamp(wx - 24, wy - 44, 132, true);
        if (mine.C[NearWell(1, -3)] is { Room: Room.None, Device: Device.None })
            Lamp(wx + 24, wy - 44, 327, true);
        Well(wx, wy, false);
        foreach (var z in mine.S.People)
        {
            if (z.Role != Role.Zelda || z.Act != Act.Windup)
                continue;
            int phase = (tick / 4) % 3;
            foreach (int p in mine.LightBlade(z))
            {
                int x = SX(p), y = SY(p);
                img.Rect(x - 7, y - 7, 15, 15, Amber, 75 + 27 * phase);
                img.Frame(x - 7, y - 7, 15, 15, phase == 2 ? Light : Gold);
                img.Line(x - 4, y - 4, x + 4, y + 4, Gold);
                img.Line(x + 4, y - 4, x - 4, y + 4, Gold);
            }
        }
        elements.Clear();
        foreach (int p in props)
            elements.Add(new(SX(p), SY(p) + 6, 0, Tile: p));
        foreach (var b in mine.S.Birds)
        {
            int a = Math.Clamp(tick - b.Moved * 6, 0, 24);
            elements.Add(new((SX(b.Pos) * a + SX(b.Prev) * (24 - a)) / 24, (SY(b.Pos) * a + SY(b.Prev) * (24 - a)) / 24 + 6, 1, Fowl: b));
        }
        foreach (var u in mine.S.People)
        {
            int duration = 6 * u.Steps;
            int a = Math.Clamp(tick - u.Moved * 6, 0, duration);
            int x = SX(u.Pos), y = SY(u.Pos);
            if (a < duration)
            {
                x += (SX(u.Prev) - x) * (duration - a) / duration;
                y += (SY(u.Prev) - y) * (duration - a) / duration;
            }
            if (u.Passing && a < duration)
            {
                int shift = (int)Math.Round(6 * Math.Sin(Math.PI * a / duration));
                x += shift * (Y(u.Prev) - Y(u.Pos));
                y += shift * (X(u.Pos) - X(u.Prev));
            }
            if (u.Act == Act.Emerge && u.Role != Role.Phantom)
            {
                int age = Math.Clamp(tick - u.Born * 6, 0, 96);
                x = wx + (x - wx) * Math.Max(0, age - 53) / 43;
                y = wy + (y - wy) * Math.Max(0, age - 53) / 43 - Math.Min(age / 3, 11);
                y += Math.Max(0, age - 53) * 11 / 43;
            }
            elements.Add(new(x, y + 7, 2, u));
        }
        elements.Add(new(wx, wy + 9, 3));
        elements.Sort((a, b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.Order.CompareTo(b.Order));
        foreach (var layer in elements)
        {
            if (layer.X < -40 || layer.Y < -24 || layer.X > img.W + 40 || layer.Y > img.H + 40)
                continue;
            if (layer.Actor is { } a)
                Actor(a, layer.X, layer.Y);
            else if (layer.Fowl is { } f)
            {
                var pic = recipes.Frame("Cucco", (tick / 15 + f.Id) % 7 == 0 ? 1 : 0);
                img.Oval(layer.X, layer.Y - 1, 6, 2, Ink, 140);
                img.Paste(pic, layer.X - pic.W / 2, layer.Y - pic.H, f.Pos > f.Prev);
            }
            else if (layer.Tile >= 0)
                Prop(layer.Tile, layer.X, layer.Y, marking);
            else
                Well(wx, wy, true);
        }
        foreach (int p in mine.Piles)
        {
            var t = mine.C[p];
            int k = 0;
            foreach (int v in t.Gems)
            {
                int age = Math.Max(0, tick - t.DropTime * 6);
                int jump = age < 32 ? (int)(Math.Abs(Math.Sin(age * .19)) * (32 - age) * .38) : 0;
                Gem(v, SX(p) - 5 + Noise(p, k) % 11, SY(p) + 5 - k % 3 - jump);
                if (++k == 6)
                    break;
            }
        }
        foreach (int p in mine.WorkSites)
        {
            var c = mine.C[p];
            int x = SX(p), y = SY(p);
            if (c.Job.Box >= 0)
                Crate(SX(c.Job.Box), SY(c.Job.Box));
            if (c.Cracks != 0)
                Crack(x, y, c.Cracks);
            Hatch(x, y, c.Job.Urgent ? Gold : Mint, false);
            var (done, total) = mine.Progress(c);
            if (done > 0 && total >= Hz)
            {
                int width = Math.Clamp(12 * done / total, 1, 12);
                img.Rect(x - 7, y + 4, 14, 3, Ink);
                img.Rect(x - 6, y + 5, 12, 1, RGB(0x4d4140));
                img.Rect(x - 6, y + 5, width, 1, c.Land == Ground.Ore ? Gold : Mint);
                img.Dot(x + width - 7, y + 5, Light);
            }
            if (c.Job.What == Tool.Turret)
                Arrow(x, y, c.Job.Direction, Gold);
        }
        foreach (var e in mine.S.Events)
            Effect(e);
        for (int i = 0; i < 2; i++)
            if (Valid(mine.S.Rally[i]))
                Flag(i);
        if (!marking)
            Motes(wx, wy);
        if (mine.Debug)
            Diagnostic();
        if (mine.S.Pending is { Lane: not 1 } cast)
            PowerTarget(cast.Target, cast.Lane);
        if (Valid(cursor))
        {
            if (Mine.PowerLane(tool) >= 0)
                PowerTarget(cursor, Mine.PowerLane(tool));
            int x = SX(cursor), y = SY(cursor);
            bool validSite = !Valid(anchor) && mine.Check(cursor, tool).Ok;
            if (Valid(anchor))
                foreach (var (p, chk) in mine.Preview(anchor, cursor, tool))
                {
                    if (p == cursor)
                        validSite = chk.Ok;
                    Hatch(SX(p), SY(p), chk.Ok ? Mint : Blood, !chk.Ok);
                }
            if (tool == Tool.Turret || mine.C[cursor].Device == Device.Turret)
            {
                int d = tool == Tool.Turret ? heading : mine.C[cursor].Facing;
                int p = cursor;
                for (int i = 0; i < mine.R.Dispositifs[Device.Turret].Portée; i++)
                {
                    p = Next(p, d);
                    if (!Valid(p) || mine.C[p].Solid)
                        break;
                    Arrow(SX(p), SY(p), d, Gold);
                }
            }
            uint color = tool == Tool.Inspect ? Gold : validSite ? Mint : Blood;
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                {
                    int u = x + (i < 0 ? -8 : 4), v = y + (j < 0 ? -8 : 4);
                    img.Rect(u, y + (j < 0 ? -8 : 7), 4, 1, color);
                    img.Rect(x + (i < 0 ? -8 : 7), v, 1, 4, color);
                }
        }
        return img;
    }

    void Flag(int i)
    {
        int p = mine.S.Rally[i], x = SX(p) - 4, y = SY(p) - 5;
        uint color = i == 0 ? Blood : RGB(0xad88f9);
        img.Line(x - 1, y - 19, x - 1, y + 8, Ink);
        img.Line(x, y - 18, x, y + 7, Gold);
        img.Line(x + 1, y - 18, x + 1, y + 7, Ink);
        for (int j = 0; j < 11; j++)
        {
            int dy = (int)Math.Round(Math.Sin(tick * .09 + j * .4));
            int h = 9 - Math.Max(0, j - 5);
            img.Rect(x + j + 1, y - 18 + dy, 1, h, Ink);
            img.Rect(x + j + 1, y - 17 + dy, 1, h - 2, j % 5 == 0 ? Tint(color, 196) : color);
        }
        if (i == mine.S.Defence)
            Diamond(x, y - 19, 2, Gold);
        for (int j = 0; j <= i; j++)
            img.Rect(x + 3 + j * 3, y - 15, 1, 4, Light);
    }
    void Motes(int x, int y)
    {
        for (int i = 0; i < 23; i++)
        {
            int a = (tick + Noise(7, i)) % 232;
            double z = i * 2.39996 + a * .009;
            int radius = 52 - a / 5;
            int px = x + (int)(radius * Math.Cos(z)), py = y - 5 + (int)(radius * .65 * Math.Sin(z));
            img.Blend(px, py, Mint, Math.Clamp(Math.Min(a, 232 - a) * 3, 0, 162));
        }
    }
    void Gem(int v, int x, int y)
    {
        var gem = recipes.Frame(v == 20 ? "Red" : v == 5 ? "Blue" : "Green", 0);
        img.Paste(gem, x - gem.W / 2, y - gem.H + 2);
    }
    void Actor(Unit a, int x, int y)
    {
        int age = tick - a.Moved * 6;
        bool moving = age < a.Steps * 6, hit = a.Swing > mine.S.Time;
        bool sleeping = a.Act == Act.Sleep && a.Pos == a.Bed;
        int pose = moving ? tick / 7 + a.Id : hit ? 2 : (tick / 30 + a.Id) % 2;
        if (a.Role is Role.Knight or Role.Sapper or Role.Zelda)
            pose = (a.Face == 0 ? 4 : 0) + (a.Act == Act.Windup ? 3 : hit ? 2 : moving ? pose % 2 : 0);
        bool phantom = a.Role == Role.Phantom;
        if (phantom)
            pose = PhantomArt.Frame(a.Face, tick, moving, a.Swing * 6 - tick);
        bool hero = a.Role == Role.Hero;
        Pixel pic = hero ? recipes.Champion(a.Face, moving, hit, a.Exposed > mine.S.Time - 1, tick / (moving ? 5 : 3)) :
            recipes.Frame(a.Role.ToString(), pose);
        int hop = moving && !phantom ? (int)(Math.Sin(Math.PI * age / (a.Steps * 6)) * 2) : 0;
        if (a.Role == Role.Scout)
            hop += 4 + (int)(2 * Math.Cos(tick * .17));
        // Separate the two silhouettes in a north/south duel. Both feet
        // remain on the actual battle tiles, keeping hit testing unambiguous.
        int north = Next(a.Pos, 0), south = Next(a.Pos, 2);
        bool stacked = Valid(north) && mine.AtCell[north] != null;
        if (!moving && !stacked && Valid(south) && mine.AtCell[south] is { } foe && foe.Human != a.Human
            && (phantom || foe.Role == Role.Phantom))
            hop += 7;
        int dy = y - pic.H + pic.Overhang - hop + (hit ? 1 : 0), dx = x - pic.W / 2;
        if (a.Act == Act.Windup && a.Role != Role.Zelda)
        {
            img.Oval(x, y - 4, 29, 15, Blood, 63);
            for (int j = 0; j < 22; j++)
            {
                double phase = tick * .06 + j * Math.Tau / 22;
                img.Dot(x + (int)(29 * Math.Cos(phase)), y - 4 + (int)(15 * Math.Sin(phase)), j % 2 == 0 ? Light : Blood);
            }
        }
        if (a.Human)
        {
            for (int k = -4; k <= 4; k++)
                img.Rect(x - (4 - Math.Abs(k)) * 2, y - 3 + k, 1 + 4 * (4 - Math.Abs(k)), 1, k == 0 ? Ink : Blood, 185);
        }
        else
        {
            img.Oval(x, y - 3, 8, 4, Ink, 185);
            img.Oval(x, y - 3, 7, 3, Teal, 210);
            img.Oval(x, y - 4, 6, 3, Ink, 206);
        }
        if (sleeping)
        {
            for (int j = 0; j < pic.H; j++)
                for (int i = 0; i < pic.W; i++)
                {
                    uint c = pic.Get(i, j);
                    if (c >= 0x80000000)
                        img.Dot(x - pic.H / 2 + j, y - i, Tint(c, 195));
                }
            int top = y - 19 - (tick / 14 % 3);
            img.Rect(x + 3, top, 4, 1, Mint);
            img.Line(x + 6, top, x + 3, top + 4, Mint);
            img.Rect(x + 3, top + 4, 4, 1, Mint);
            return;
        }
        int flash = a.LastSeen > 0 && mine.S.Time - a.LastSeen < 2 ? 140 : 0;
        bool flip = a.Face == 1 && !hero;
        if (a.Act == Act.Emerge && tick - a.Born * 6 < 45)
        {
            int h = Math.Clamp((tick - a.Born * 6) * pic.H / 45, 1, pic.H);
            img.Paste(pic.Crop(0, 0, pic.W, h), dx, y - h, flip, 256, flash);
        }
        else
            img.Paste(pic, dx, dy, flip, 256, flash);
        if (phantom)
            PhantomGlow(a, x, y, dy, stacked);
        int sign = a.Face == 1 ? 1 : -1;
        if (a.Role == Role.Sapper || a.Worker && a.Act is Act.Dig or Act.Build or Act.Claim || a.Act is Act.Craft or Act.Train)
        {
            int h = hit && tick % 18 < 10 ? 0 : 7, u = x + sign * (h == 0 ? 13 : 8), v = y - 9 - h;
            img.Line(x + sign * 4, y - 7, u, v, Amber);
            img.Line(u - 2 * sign, v - 3, u + 2 * sign, v + 2, Light);
            img.Line(u - 1 * sign, v - 3, u + 3 * sign, v + 2, RGB(0x7583aa));
        }
        if (a.Crate >= 0)
            Crate(x, y - 10);
        if (a.Cargo > 0)
            Gem(a.Bag.Max(), x + sign * 5, y - 5);
        if (a.Act == Act.Eat && a.Busy > 0)
        {
            img.Oval(x + sign * 4, y - 9 + tick / 6 % 2, 4, 3, Bone);
            img.Dot(x + sign * 5, y - 11, Blood);
        }
        if (a.Champion)
        {
            int top = dy - 6;
            img.Line(x - 5, top, x - 3, top + 4, Gold);
            img.Line(x - 3, top + 4, x, top, Gold);
            img.Line(x, top, x + 3, top + 4, Gold);
            img.Line(x + 3, top + 4, x + 5, top, Gold);
            img.Rect(x - 4, top + 4, 9, 1, Gold);
            if (hero && (a.Act == Act.Windup || a.Swing > mine.S.Time || a.Exposed > mine.S.Time))
            {
                double q = a.Act == Act.Windup ? -Math.PI / 2 : tick * .21;
                int ax = x + 4 * sign, ay = y - 7, bx = ax + (int)(13 * Math.Cos(q)), by = ay + (int)(13 * Math.Sin(q));
                img.Line(ax, ay + 1, bx, by + 1, Ink);
                img.Line(ax, ay, bx, by, Bone);
                img.Line(ax, ay - 1, bx, by - 1, Light);
                img.Rect(ax - 2, ay, 5, 2, Gold);
            }
            if (hero && a.Face != 0)
                RoyalArt.LinkShield(img, x - sign * 5, y - 8, a.Protect > mine.S.Time);
        }
        // Une pointe pour les assaillants, un anneau ajouré pour les habitants.
        if (a.Human)
        {
            uint c = a.Role == Role.Sapper ? Gold : Blood;
            img.Rect(x - 3, y - 1, 7, 1, c);
            img.Rect(x - 2, y, 5, 1, c);
            img.Rect(x - 1, y + 1, 3, 1, c);
            img.Dot(x, y + 2, Light);
        }
        else
        {
            img.Rect(x - 4, y, 3, 1, Mint);
            img.Rect(x + 2, y, 3, 1, Mint);
            if (a.Mood < 45 || a.Hunger >= mine.R.Repas * Hz + 10 * Hz)
            {
                img.Rect(x, dy - 5, 2, 3, Gold);
                img.Rect(x, dy - 1, 2, 1, Gold);
            }
        }
        int health = mine.Data(a).Vie;
        if (phantom && stacked)
        {
            int height = Math.Max(1, a.Hp * 13 / health);
            img.Rect(x - 17, y - 23, 3, 15, Ink);
            img.Rect(x - 16, y - 9 - height, 1, height, Mint);
        }
        else if (a.Hp < health || a.Human)
        {
            img.Rect(x - 8, dy - 3, 16, 3, Ink);
            img.Rect(x - 7, dy - 2, Math.Max(1, a.Hp * 14 / health), 1, a.Human ? Blood : Mint);
        }
    }
    void Crate(int x, int y)
    {
        img.Rect(x - 6, y - 6, 12, 12, Ink);
        img.Rect(x - 5, y - 5, 10, 10, Amber);
        img.Frame(x - 5, y - 5, 10, 10, Gold);
        img.Line(x - 4, y - 4, x + 3, y + 3, Light);
        img.Line(x + 3, y - 4, x - 4, y + 3, Gold);
    }
    void Hatch(int x, int y, uint c, bool cross)
    {
        img.Rect(x - 8, y - 8, 16, 16, c, 35);
        for (int i = -6; i <= 6; i += 5)
            for (int j = -7; j < 8; j++)
                if (i - j >= -7 && i - j < 8)
                    img.Blend(x + j, y + i - j, c, 127);
        if (cross)
        {
            img.Line(x - 4, y - 4, x + 4, y + 4, c);
            img.Line(x - 4, y + 4, x + 4, y - 4, c);
        }
        img.Frame(x - 8, y - 8, 16, 16, c);
    }
    void Crack(int x, int y, int n)
    {
        for (int i = 0; i < n; i++)
        {
            int a = i == 0 ? -1 : 1, b = i == 1 ? 1 : -1;
            img.Line(x, y, x + a * 4, y + b * 2, Ink);
            img.Line(x + a * 4, y + b * 2, x + a * 3, y + b * 5, Ink);
            img.Line(x + a * 3, y + b * 5, x + a * 6, y + b * 7, Ink);
        }
    }
    void Arrow(int x, int y, int d, uint c)
    {
        int dx = d == 1 ? 1 : d == 3 ? -1 : 0, dy = d == 0 ? -1 : d == 2 ? 1 : 0;
        img.Line(x - dx * 4, y - dy * 4, x + dx * 4, y + dy * 4, c);
        img.Line(x - dy * 3, y + dx * 3, x + dx * 4, y + dy * 4, c);
        img.Line(x + dy * 3, y - dx * 3, x + dx * 4, y + dy * 4, c);
    }
}
