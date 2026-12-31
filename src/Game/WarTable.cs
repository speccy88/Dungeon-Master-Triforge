using Microsoft.Xna.Framework;
using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;
namespace ValboisDungeon;

public sealed partial class ValboisDungeonMod
{
    static string RuneName(int lane) => lane switch
    {
        Mine.PhantomPower => Tr("Chevalier fantôme", "Phantom Knight"),
        0 => Tr("Braise", "Cinder burst"),
        1 => Tr("Hâte", "Quick hands"),
        _ => Tr("Soin", "Mend")
    };
    static string RuneHelp(int lane) => lane switch
    {
        Mine.PhantomPower => Tr("Case libre sur votre territoire · 25 rubis", "Empty claimed tile · 25 rupees"),
        0 => Tr("20 dégâts en zone · étourdit les soldats 1 s", "20 area damage · stuns troops for 1s"),
        1 => Tr("Ouvriers rapides · travail doublé pendant 20 s", "Faster workers · double work speed for 20s"),
        _ => Tr("Rend 35 PV à chaque allié dans la zone", "Heal each wounded ally in range for 35 HP")
    };
    static string Letters(IEnumerable<int> fronts) => string.Join(" + ", fronts.Select(i => (char)('A' + i)));
    int[] Fronts(int[] extra = null) => S.WaveOn && S.Fronts.Length > 0 ? S.Fronts : mine.NextFronts(extra);
    string Outlook => S.WaveOn ? Tr("Assaut", "Attacking") : S.Lanes.Length > 0 ? Tr("Fixé", "Locked") : Tr("Prévu", "Likely");
    bool StrategyOpen => panel is Panel.Realms or Panel.War or Panel.Plans or Panel.Bestiary;
    void SelectPower(int lane)
    {
        if (S.Pending?.Lane == lane)
        {
            S.Pending = null;
            Says(Tr("Pouvoir annulé", "Power cancelled"));
            return;
        }
        if (lane == Mine.PhantomPower && mine.Phantom is { } knight)
        {
            Focus(knight.Pos);
            inspectId = knight.Id;
            selected = knight.Pos;
            Toggle(Panel.Info);
            return;
        }
        var status = mine.Ready(lane);
        if (!status.Ok)
        {
            if (lane == Mine.PhantomPower && panel == Panel.War)
                OpenBook(Role.Phantom);
            else
                Says(status.Text);
            return;
        }
        if (lane == 1)
        {
            var order = mine.Invoke(1, Centre);
            if (!order.Ok)
            {
                Says(order.Text);
                return;
            }
            if (panel == Panel.War)
                Back();
        }
        else
            Choose(lane == Mine.PhantomPower ? Tool.Phantom : lane == 0 ? Tool.Cinder : Tool.Mend);
    }
    int[] ExtraNoise()
    {
        if (tool != Tool.Dig || !Valid(cursor) || !Valid(anchor) || S.Lanes.Length != 0 || S.WaveOn)
            return null;
        int[] extra = null;
        foreach (var (q, check) in mine.Preview(anchor, cursor, tool))
            if (check.Ok && mine.C[q].Vein >= 0)
                (extra ??= new int[3])[mine.C[q].Vein] += mine.VeinNoise;
        return extra;
    }
    Rectangle warMap;
    int MapTile(int x, int y) => At((x - warMap.Left) * N / warMap.Width, (y - warMap.Top) * N / warMap.Height);
    void WarPanel(Brush g, float x, float y)
    {
        var fronts = Fronts();
        int wi = Math.Clamp(S.Wave - (S.WaveOn ? 1 : 0), 0, mine.Waves.Length - 1);
        var wave = mine.Waves[wi];
        g.Text(RealmName(S.Realm) + "   ·   " + Outlook + "   " + Letters(fronts), x + 216, y + 79, 378, 21, mine.Alert ? Red : Gold, true);
        var area = g.R(x + 24, y + 113, 384, 384);
        int side = Math.Max(N, N * (area.Width / N));
        area = new(area.Center.X - side / 2, area.Center.Y - side / 2, side, side);
        float pitch = side / g.Scale / N;
        float Left(int p) => (area.Left - g.Bounds.X) / g.Scale + (X(p) + .5f) * pitch;
        float TopOf(int p) => (area.Top - g.Bounds.Y) / g.Scale + (Y(p) + .5f) * pitch;
        warMap = area;
        g.P.Pixels(N, N, mini, area);
        g.P.Frame(area, Edge, 2);
        for (int lane = 0; lane < 3; lane++)
        {
            bool active = fronts.Contains(lane);
            var path = mine.Approach(lane);
            Color col = lanes[lane];
            for (int i = 1; i < path.Count; i++)
            {
                int p = path[i - 1], q = path[i];
                float ax = Left(p), ay = TopOf(p), bx = Left(q), by = TopOf(q);
                if (active)
                {
                    g.Line(ax, ay, bx, by, Shadow, 5);
                    g.Line(ax, ay, bx, by, col, 2);
                }
                if (i % 3 == 1 || !active)
                    g.Jewel(bx, by, active ? Cream : col * .9f, active ? 3 : 2);
            }
            int gate = S.Gates[lane];
            float cx = Left(gate), cy = TopOf(gate);
            g.Fill(cx - 11, cy - 12, 22, 25, Shadow);
            g.Frame(cx - 11, cy - 12, 22, 25, col);
            g.Text(((char)('A' + lane)).ToString(), cx, cy - 11, 19, 18, col, true);
        }
        string preview = Tr("Cliquez sur la carte pour vous y rendre.", "Click the map to move your camera.");
        if (mouseActive && area.Contains(lastX, lastY))
        {
            int tile = MapTile(lastX, lastY);
            g.Frame(Left(tile) - pitch / 2 - 1, TopOf(tile) - pitch / 2 - 1, pitch + 2, pitch + 2, Cream);
            var cell = mine.C[tile];
            preview = $"{X(tile)}, {Y(tile)}    ·    {TileName(tile)}    ·    ";
            preview += cell.Land == Ground.Ore ?
                mine.Value(cell) + Tr(" rubis", " rupees") :
                Tr("Cliquer pour centrer", "Click to center");
        }
        g.Text(preview, x + 216, y + 500, 389, 16, Gold, true);
        string routes = string.Join("     ", Enumerable.Range(0, 3).Select(lane =>
            $"{(char)('A' + lane)}  {Math.Max(0, mine.Approach(lane).Count - 1)}"));
        g.Text(Tr("Trajets en cases   ·   ", "Path length in tiles   ·   ") + routes, x + 216, y + 522, 389, 16, Cream, true);

        float rx = x + 440;
        string time = mine.Protected ? Tr("Puits protégé", "Well protected") : S.WaveOn ? Tr("Combat en cours", "Under attack") :
            S.Lanes.Length > 0 ? Tr("Arrivée dans ", "Arrives in ") + Clock(S.NextWave - S.Time) :
            Tr("Choix fixé dans ", "Locks in ") + Clock(S.NextWave - S.Time - rules.Préavis * Hz);
        g.Text(Tr("Assaut ", "Wave ") + (wi + 1) + " / " + mine.Waves.Length, rx, y + 78, 203, 21, Cream);
        g.Text(time, rx + 355, y + 78, 250, 19, mine.Alert ? Red : Gold, true);
        g.Text(mine.Protected ? GuardCount + Tr(" · puis 45 s de préavis", " · then 45 seconds of warning") :
            Tr($"Filon riche  +{mine.VeinNoise} bruit. Un sort de galerie coûte 1 bruit.", $"A rich vein adds {mine.VeinNoise} noise. A gate spell uses 1 noise."), rx, y + 174, 489, 17, Jade);
        g.Text(Tr("Priorité aux accès ouverts puis au bruit, avant verrouillage.", "Open gates first, then noise until the wave locks in."), rx, y + 199, 489, 16, Soft);
        for (int i = 0; i < 3; i++)
        {
            int lane = i;
            float row = y + 238 + i * 102;
            bool chosen = fronts.Contains(i);
            g.Fill(rx, row, 487, 93, chosen ? PanelLight : Night);
            g.Fill(rx, row, 4, 93, lanes[i]);
            g.Text(Lane(i) + "  ·  " + S.Sound[i] + Tr(" bruit", " noise"), rx + 16, row + 7, 200, 18, lanes[i]);
            g.Text(!mine.OpenGate(i) ? Tr("Barrée", "Blocked") : chosen ? Outlook : Tr("Ouverte", "Open"), rx + 221, row + 8, 91, 16, chosen ? Gold : Soft);
            g.Text(RuneHelp(i), rx + 16, row + 37, 303, 16, Cream);
            bool cancel = S.Pending?.Lane == i;
            var ready = mine.Ready(i);
            g.Text(cancel ? Tr("En attente de reprise", "Queued for the next tick") : ready.Text, rx + 16, row + 63, 306, 16, ready.Ok ? Jade : Soft);
            g.Button(rx + 325, row + 7, 153, 36, cancel ? Tr("Annuler", "Cancel") : RuneName(i), () => SelectPower(lane), cancel, "Rune" + i, !cancel && !ready.Ok);
            g.Button(rx + 325, row + 49, 153, 36, Tr("Voir l'entrée", "View gate"), () => { Back(); Focus(S.Gates[lane]); });
        }
        g.Text(Tr("Recharge partagée de 12 s. À l'arrivée, le bruit des accès visés est divisé par deux.",
            "12s shared cooldown. The wave halves noise at the gates it uses."), rx, y + 558, 487, 16, Soft);
        // Register portraits after the powers to keep the existing controller order.
        float left = rx;
        var squads = wave.Rangs.GroupBy(r => r).ToArray();
        float slot = Math.Min(91, 487f / Math.Max(1, squads.Length));
        foreach (var squad in squads)
        {
            float avatar = Math.Min(50, slot - 30);
            bool hot = g.Hit(left, y + 110, slot - 2, 52, () => OpenBook(squad.Key));
            Portrait(g, squad.Key, left, y + 136 - avatar / 2, avatar, avatar);
            g.Frame(left, y + 136 - avatar / 2, avatar, avatar, hot ? Gold : Edge, hot ? 2 : 1);
            g.Text("×" + squad.Count(), left + avatar + 4, y + 125, slot - avatar - 6, 17, hot ? Gold : Cream);
            left += slot;
        }
        SummonCard(g, x + 24, y + 548, 384, 52);
    }
}
