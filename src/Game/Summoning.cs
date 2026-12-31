using ValboisDungeon.Core;
using ValboisDungeon.Art;
using static ValboisDungeon.Core.Grid;

namespace ValboisDungeon;

public sealed partial class ValboisDungeonMod
{
    string PhantomKey => commands.TryGetValue("fantome", out var control) &&
        !string.IsNullOrWhiteSpace(control.KeyboardText) ? $"  [{control.KeyboardText}]" : "";

    string PhantomPrice => Tr($"{Mine.PhantomCost} rubis   ·   30 s   ·   Une fois par siège",
        $"{Mine.PhantomCost} rupees   ·   30s   ·   Once per siege");

    string PhantomStatus => S.Pending?.Lane == Mine.PhantomPower
        ? Tr("Prévu   ·   Annuler", "Queued   ·   Cancel") : mine.Ready(Mine.PhantomPower).Text;

    void FlameMeter(Brush g, float x, float y, float step)
    {
        for (int i = 0; i < Mine.PhantomFlames; i++)
        {
            float cx = x + i * step;
            bool live = mine.Flames > i;
            g.Jewel(cx, y, live ? Lilac : Edge, 6);
            if (live)
            {
                g.Fill(cx - 1, y - 7, 2, 11, Cream);
                g.Fill(cx - 2, y - 2, 5, 4, Lilac);
                g.Fill(cx - 1, y - 1, 2, 3, Cream);
            }
        }
    }

    void SummonCard(Brush g, float x, float y, float w, float h)
    {
        bool war = panel == Panel.War && h < 70;
        bool on = tool == Tool.Phantom || S.Pending?.Lane == Mine.PhantomPower;
        bool ready = mine.Ready(Mine.PhantomPower).Ok;
        bool hot = g.Hit(x, y, w, h, () => SelectPower(Mine.PhantomPower));
        var knight = mine.Phantom;
        if (hot)
            hint = knight != null ? Duty(knight) : PhantomPrice + "    ·    " + PhantomStatus + PhantomKey;
        g.Metal(on ? Plate.Selected : hot ? Plate.Hover : Plate.Inset, x, y, w, h);
        int side = (int)h - 8;
        Portrait(g, PhantomFace, x + 4, y + 4, side, side);
        float left = x + h + 2, limit = w - h - 10;
        g.Text(RuneName(Mine.PhantomPower), left, y + (war ? 4 : 7), limit - (war ? 95 : 0),
            war ? 18 : 16, on || hot ? Gold : Lilac, false, true);
        if (knight != null)
        {
            g.Text(Tr("Localiser   ·   ", "Locate   ·   ") + Clock(mine.PhantomLeft(knight) + Hz - 1),
                left, y + (war ? 26 : 33), limit, 16, Cream);
            g.Bar(war ? x + w - 110 : left, y + (war ? 13 : 62), war ? 94 : limit,
                mine.PhantomLeft(knight), Mine.PhantomDuration, Lilac);
        }
        else
        {
            if (!war)
                g.Text(Tr("25 rubis   ·   30 s", "25 rupees   ·   30s"), left, y + 29, limit, 15, Gold);
            if (!S.PhantomCalled)
            {
                if (!war)
                    g.Fill(x + 4, y + h - 23, side, 19, Shadow * .78f);
                FlameMeter(g, war ? x + w - 85 : x + 16, y + (war ? 15 : h - 13), war ? 20 : 17);
            }
            g.Text((war && ready ? PhantomPrice : PhantomStatus), left, y + (war ? 26 : 54),
                limit, 15, ready ? Jade : Cream);
        }
        if (ready || on || knight != null)
            g.Frame(x + 1, y + 1, w - 2, h - 2, on ? Gold : Lilac, 2);
    }
}
