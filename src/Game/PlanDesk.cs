using Microsoft.Xna.Framework;
using ValboisDungeon.Core;
using ValboisDungeon.Art;
using static ValboisDungeon.Core.Grid;

namespace ValboisDungeon;

public sealed partial class ValboisDungeonMod
{
    readonly View sketch = new() { Width = 17 * 16, Height = 11 * 16, Zoom = 1 };
    Scene planScene;
    Pixel planImage;
    void DrawPreview(Brush g, float left, float top, int pitch)
    {
        // UiPainter.Pixels uses integer zoom. At non-integer display scales,
        // prepare the exact displayed size once so the outlines stay on the tiles.
        var area = g.R(left, top, pitch * 17, pitch * 11);
        if (planImage == null || planImage.W != area.Width || planImage.H != area.Height)
        {
            planScene ??= new Scene(recipes);
            sketch.Center(Centre);
            var source = planScene.Draw(mine, sketch, ticks, Tool.Inspect, -1, -1, 0, false);
            planImage = new Pixel(area.Width, area.Height);
            for (int j = 0; j < area.Height; j++)
                for (int i = 0; i < area.Width; i++)
                    planImage.Bits[j * area.Width + i] = source.Bits[j * source.H / area.Height * source.W + i * source.W / area.Width];
        }
        g.P.Pixels(area.Width, area.Height, planImage.Bits, area);
    }
    static readonly Color[] planColors = [Gold, Red, Jade, Lilac];

    string LayoutTip(List<int> additions)
    {
        var (stations, needed) = mine.Layout(tool, additions);
        if (stations == 0)
            return English ? $"Next station · {needed} more connected" : $"Prochain poste · encore {needed} à relier";
        string name = tool switch
        {
            Tool.Dorm => Tr("Lits", "Beds"),
            Tool.Coop => Tr("Nids", "Nests"),
            Tool.Yard => Tr("Cibles", "Targets"),
            Tool.Treasury => Tr("Capacité", "Storage"),
            Tool.Forge => Tr("Forges", "Workbenches"),
            _ => Tr("Pupitres", "Desks")
        };
        return Tr("Après travaux · ", "After work · ") + name + "  " + (tool == Tool.Treasury ? stations * rules.Trésor : stations);
    }
    void PlansPanel(Brush g, float x, float y)
    {
        // Paint a true, static view of this colony at the original zoom, even
        // when the player has panned to the other side of the mine.
        const int pitch = 32;
        float left = x + 24, top = y + 116;
        g.Text(Tr("Plan du puits", "Around the well"), left, y + 77, 224, 21, Cream);
        g.Text(English ? $"{S.Money} rupees available" : $"{S.Money} rubis disponibles", left + 420, y + 77, 241, 20, Gold, true);
        DrawPreview(g, left, top, pitch);
        g.Frame(left, top, pitch * 17, pitch * 11, Edge, 2);
        float rx = x + 589;
        g.Text(Tr("Chaque bouton passe un ordre aux lutins.", "Choose a plan to give your imps an order."), rx + 4, y + 80, 415, 17, Soft);
        for (int i = 0; i < Mine.StartPlans.Length; i++)
        {
            var plan = Mine.StartPlans[i];
            Estimate estimate = mine.EstimatePlan(plan);
            Color color = planColors[i];
            string key = (1 + (int)plan.Tool).ToString();
            float row = y + 116 + 90 * i;
            bool hot = g.Hit(rx, row, 426, 83, estimate.CanPlace ? () => { if (mine.PlacePlan(plan)) planImage = null; } : null);
            bool busy = !estimate.CanPlace && estimate.Queued > 0 && estimate.Conflict == null;
            string action = estimate.Conflict != null ? Tr("Bloqué", "Blocked") : busy ? Tr("Prévu", "Queued") :
                !estimate.CanPlace ? Tr("Terminé", "Done") : Tr("Planifier", "Queue");
            string description = i switch
            {
                0 when S.MirrorVeins.Length > 0 => Tr($"Filons déplacés  ·  {S.MirrorVeins.Length}", $"Shifted veins  ·  {S.MirrorVeins.Length}"),
                0 => Tr("4 filons · bruit au nord", "4 veins · north noise"),
                1 => Tr("4 × 3 · six lits", "4 × 3 · six beds"),
                2 => Tr("4 × 2 · deux nids", "4 × 2 · two nests"),
                _ => Tr("2 × 2 · une cible", "2 × 2 · one target")
            };
            string amount = i == 0 ? "+" + estimate.Yield : "-" + estimate.Price;
            if (estimate.Conflict != null)
                description = estimate.Conflict;
            g.Fill(rx, row, 426, 83, hot && estimate.CanPlace ? Sea : PanelLight);
            g.Frame(rx, row, 426, 83, hot && estimate.CanPlace ? color : Shadow);
            g.Fill(rx, row, 4, 83, color);
            g.Icon(plan.Tool.ToString(), rx + 35, row + 38, 48);
            g.Text(key + "   " + Label(plan.Tool), rx + 67, row + 11, 219, 20, color);
            g.Text(description, rx + 67, row + 44, 219, 16, estimate.Conflict == null ? Cream : Red);
            g.Text(action, rx + 357, row + (estimate.CanPlace ? 13 : 26), 124, 18, estimate.CanPlace ? Jade : Soft, true);
            if (estimate.CanPlace)
                g.Text(amount + Tr(" rubis", " rupees"), rx + 357, row + 42, 123, 16, Gold, true);

            if (i == 0 && S.MirrorVeins.Length > 0)
            {
                foreach (int pos in S.MirrorVeins)
                {
                    float px = left + (X(pos) - Mid + 8) * pitch, py = top + (Y(pos) - Mid + 5) * pitch;
                    if (mine.C[pos].Land != Ground.Ore)
                        continue;
                    g.Fill(px, py, pitch, pitch, color * (hot ? .33f : .13f));
                    g.Frame(px+1, py+1, pitch-2, pitch-2, color, hot ? 3 : 2);
                }
                continue;
            }
            float u = left + (X(plan.From) - Mid + 8) * pitch, v = top + (Y(plan.From) - Mid + 5) * pitch;
            float w = (X(plan.To) - X(plan.From) + 1) * pitch, h = (Y(plan.To) - Y(plan.From) + 1) * pitch;
            g.Fill(u, v, w, h, color * (hot ? .33f : .13f));
            g.Frame(u + 1, v + 1, w - 2, h - 2, color, hot ? 3 : 2);
            g.Fill(u + w / 2 - 12, v + h / 2 - 14, 24, 28, Shadow);
            g.Text(key, u + w / 2, v + h / 2 - 12, 21, 19, color, true);
        }
        g.Text(Tr("Ou tracez les rectangles vous-même avec les touches indiquées.", "Prefer to draw your own? Use the numbered tools to drag these rectangles."), x + 26, y + 490, 620, 17, Soft);
        g.Text(Tr("Annuler un chantier avec B", "B cancels a pending job"), x + 865, y + 490, 275, 17, Gold, true);
        g.Rule(x + 24, y + 528, 990);
        g.Text(Tr("Les salles réservent les rubis. Le butin extrait n'est disponible qu'après son dépôt.", "Room costs are reserved immediately. Mined rupees are available once delivered."), x + 519, y + 544, 900, 18, Jade, true);
    }
}
