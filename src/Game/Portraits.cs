using Microsoft.Xna.Framework;
using ValboisDungeon.Core;

namespace ValboisDungeon;

public sealed partial class ValboisDungeonMod
{
    const int PhantomFace = 20;
    readonly string[] portraitPaths = new string[3];
    readonly Point[] portraitSizes = new Point[3];

    // The first three cells are distinct imps. Their appearance follows the
    // unit ID across reorderings, deaths and save/load, never its slot in the tray.
    static int Face(Role? role, int id = 0) => role switch
    {
        null => 19, // coop
        Role.Phantom => PhantomFace,
        Role.Miner => Math.Max(0, id - 1) % 3,
        _ => (int)role.Value + 2
    };

    static Role? Species(int index) => index switch
    {
        19 => null,
        PhantomFace => Role.Phantom,
        _ => (Role)Math.Max(0, index - 2)
    };

    void Portrait(Brush g, Role? role, float x, float y, float w, float h, int id = 0) =>
        Portrait(g, Face(role, id), x, y, w, h);

    void Portrait(Brush g, int index, float x, float y, float w, float h)
    {
        bool colony = index < 12;
        bool phantom = index == PhantomFace;
        int sheet = phantom ? 2 : colony ? 0 : 1;
        int tile = phantom ? 0 : index - sheet * 12;
        var dest = g.R(x, y, w, h);
        if (dest.Width <= 0 || dest.Height <= 0)
            return;
        string path = portraitPaths[sheet] ??= Path.Combine(content, phantom ? "phantom.png" : colony ? "creatures.png" : "surface.png");
        if (portraitSizes[sheet] == Point.Zero)
            portraitSizes[sheet] = g.P.Photo(path, dest, alpha: 0);
        Point size = portraitSizes[sheet];
        if (size == Point.Zero)
            return;
        // Work from the fractional grid edges. The surface atlas has an odd
        // height. Inset the seams before covering the card at its actual aspect.
        int columns = phantom ? 1 : 4, rows = phantom ? 1 : colony ? 3 : 2, bleed = phantom ? 0 : 5;
        int col = tile % columns, row = tile / columns;
        int l = col * size.X / columns + bleed, t = row * size.Y / rows + bleed;
        int sw = (col + 1) * size.X / columns - bleed - l, sh = (row + 1) * size.Y / rows - bleed - t;
        int cw = Math.Min(sw, (int)Math.Round(sh * (double)dest.Width / dest.Height));
        int ch = Math.Min(sh, (int)Math.Round(sw * (double)dest.Height / dest.Width));
        // Keep the eyes clear of the caption, even on a wide screen.
        float anchor = Species(index) switch
        {
            Role.Miner => 1,
            Role.Giant => 0,
            Role.Phantom => .32f,
            Role.Warden or Role.Smith or Role.Courier or Role.Guard => .22f,
            Role.Scout or Role.Mage or Role.Sentinel => .75f,
            _ => .5f
        };
        g.Photo(path, dest, new Rectangle(l + (sw - cw) / 2, t + (int)Math.Round((sh - ch) * anchor), cw, ch));
    }

    void FramedPortrait(Brush g, int index, float l, float t, int side)
    {
        g.Fill(l - 1, t - 1, side + 10, side + 10, Shadow);
        Portrait(g, index, l + 4, t + 4, side, side);
        g.Frame(l, t, side + 8, side + 8, Edge);
        g.Frame(l + 3, t + 3, side + 2, side + 2, Gold * .68f);
        for (int i = 0; i < 4; i++)
            g.Jewel(l + (i % 2) * (side + 7), t + (i / 2) * (side + 7), Gold, 4);
    }
}
