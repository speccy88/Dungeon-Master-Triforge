using Microsoft.Xna.Framework;
using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;
namespace ValboisDungeon;

public sealed partial class ValboisDungeonMod
{
    static string RuneName(int lane) => lane switch
    {
        0 => Tr("Braise", "Cinder burst"),
        1 => Tr("Hâte", "Quick hands"),
        _ => Tr("Soin", "Mend")
    };
    static string RuneHelp(int lane) => lane switch
    {
        0 => Tr("20 dégâts en zone · étourdit les soldats 1 s", "20 area damage · stuns troops for 1s"),
        1 => Tr("Ouvriers rapides · travail doublé pendant 20 s", "Faster workers · double work speed for 20s"),
        _ => Tr("Rend 35 PV à chaque allié dans la zone", "Heal each wounded ally in range for 35 HP")
    };
    static string Letters(IEnumerable<int> fronts) => string.Join(" + ", fronts.Select(i => (char)('A' + i)));
    int[] Fronts(int[] extra = null) => S.WaveOn && S.Fronts.Length > 0 ? S.Fronts : mine.NextFronts(extra);
    string Outlook => S.WaveOn ? Tr("Assaut", "Attacking") : S.Lanes.Length > 0 ? Tr("Fixé", "Locked") : Tr("Prévu", "Likely");
    bool StrategyOpen => panel is Panel.Realms or Panel.War or Panel.Plans;
    void SelectPower(int lane)
    {
        if (S.Pending?.Lane == lane)
        {
            S.Pending = null;
            Says(Tr("Pouvoir annulé", "Power cancelled"));
            return;
        }
        var status = mine.Ready(lane);
        if (!status.Ok)
        {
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
            Choose(lane == 0 ? Tool.Cinder : Tool.Mend);
    }
    int[] ExtraNoise()
    {
        if (tool != Tool.Dig || !Valid(cursor) || !Valid(anchor) || S.Lanes.Length != 0 || S.WaveOn)
            return null;
        int[] extra = null;
        foreach (var (q, check) in mine.Preview(anchor, cursor, tool))
            if (check.Ok && mine.C[q].Vein >= 0)
                (extra ??= new int[3])[mine.C[q].Vein] += 2;
        return extra;
    }
    void OutlookButton(Brush g, float x, float y)
    {
        var extra = ExtraNoise();
        int[] fronts = Fronts(extra);
        g.Block(x, y, 168, 56);
        bool hot = g.Hit(x, y, 168, 56, () => Toggle(Panel.War));
        g.Fill(x, y, 168, 56, hot ? Sea : PanelBack);
        g.Frame(x, y, 168, 56, hot ? Jade : Edge);
        g.Text(Tr("Conseil [0]", "War table [0]"), x + 84, y + 4, 149, 18, Gold, true);
        string tag = extra != null ? Tr("Après", "If mined") : Outlook;
        g.Text(tag + "  " + Letters(fronts), x + 84, y + 30, 150, 16, mine.Alert ? Red : extra == null ? Cream : Jade, true);
        if (S.Pending == null && S.Casts == 0 && S.Sound.All(k => k == 0))
            return;
        float top = y + 63;
        g.Box(x, top, 168, 84);
        for (int i = 0; i < 3; i++)
        {
            int lane = i;
            float cx = x + 34 + i * 50;
            bool armed = Mine.PowerLane(tool) == i || S.Pending?.Lane == i;
            bool ready = mine.Ready(lane).Ok;
            bool over = g.Hit(cx - 23, top + 8, 46, 45, () => SelectPower(lane));
            g.Fill(cx - 23, top + 8, 46, 45, armed ? Sea : over ? PanelLight : Night);
            g.Frame(cx - 23, top + 8, 46, 45, armed || over || ready ? lanes[i] : Edge);
            g.Icon("Rune" + i, cx, top + 30, 39);
            if (!ready && !armed)
                g.Fill(cx - 22, top + 9, 44, 43, Shadow * .62f);
        }
        int hover = Enumerable.Range(0, 3).FirstOrDefault(i => g.Hot(x + 11 + 50 * i, top + 8, 46, 45), -1);
        string detail = S.Pending != null ? Tr("En attente", "Queued") + " · " + Letters([S.Pending.Lane]) :
            hover >= 0 ? RuneName(hover) + " · " + S.Sound[hover] :
            mine.Haste ? Tr("Hâte ", "Haste ") + Clock(S.HasteUntil - S.Time + Hz - 1) :
            mine.CooldownLeft > 0 ? Tr("Recharge ", "Ready in ") + Clock(mine.CooldownLeft + Hz - 1) :
            Tr("Pouvoir · 1 bruit", "Powers · 1 noise");
        g.Text(detail, x + 84, top + 56, 148, 16, Jade, true);
    }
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
        float Left(int p) => area.Left / g.Scale + (X(p) + .5f) * pitch;
        float TopOf(int p) => area.Top / g.Scale + (Y(p) + .5f) * pitch;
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
        g.Text(Tr("Itinéraires estimés. Les troupes peuvent dévier.", "Estimated paths. Troops can change course."), x + 216, y + 515, 389, 16, Soft, true);
        g.Text(Tr("Priorité aux accès ouverts puis au bruit.", "Open routes come first, then the loudest."), x + 216, y + 543, 389, 16, Cream, true);
        g.Text(Tr("Égalité  ·  A puis B puis C", "Ties  ·  A before B before C"), x + 216, y + 568, 389, 16, Cream, true);

        float rx = x + 440;
        string time = S.WaveOn ? Tr("Combat en cours", "Under attack") :
            S.Lanes.Length > 0 ? Tr("Arrivée dans ", "Arrives in ") + Clock(S.NextWave - S.Time) :
            Tr("Choix fixé dans ", "Locks in ") + Clock(S.NextWave - S.Time - rules.Préavis * Hz);
        g.Text(Tr("Assaut ", "Wave ") + (wi + 1) + " / " + mine.Waves.Length, rx, y + 78, 203, 21, Cream);
        g.Text(time, rx + 355, y + 78, 250, 19, mine.Alert ? Red : Gold, true);
        float left = rx;
        foreach (var squad in wave.Rangs.GroupBy(r => r))
        {
            g.Sprite(recipes.Frame(squad.Key.ToString(), 0), left + 20, y + 135, 43);
            g.Text("×" + squad.Count(), left + 42, y + 125, 38, 17, Cream);
            left += 79;
        }
        g.Text(Tr("Un filon riche donne 2 bruits. Chaque pouvoir en utilise 1.", "A rich vein adds 2 noise. Each power spends 1 from its gate."), rx, y + 174, 489, 17, Jade);
        g.Text(Tr("Le bruit change la cible jusqu'au verrouillage.", "Spend noise before lock to change the likely target."), rx, y + 199, 489, 16, Soft);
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
    }
}
