using Triforge.Presentation.Ui;
using Microsoft.Xna.Framework;
using ValboisDungeon.Core;
using ValboisDungeon.Art;
using static ValboisDungeon.Core.Grid;
using Room = ValboisDungeon.Core.Room;
namespace ValboisDungeon;

public sealed partial class ValboisDungeonMod
{
    bool mouseActive;
    string hint;
    string GuardCount => English ? $"{mine.Defenders} / {Mine.OpeningGuard} defenders" : $"{mine.Defenders} / {Mine.OpeningGuard} défenseurs";

    void Hud(UiPainter p)
    {
        if (surfaceWidth != p.Width || surfaceHeight != p.Height)
        {
            plates.Clear();
            surfaceWidth = p.Width;
            surfaceHeight = p.Height;
        }
        targets.Clear();
        covers.Clear();
        hint = null;
        var g = new Brush(this, p, playArea) { Obscured = S.End != Result.Running || panel != Panel.None || exhibit };
        g.Begin(dock, g.H - 154, 154);
        Dock(g);
        PaintDial(g, 9, g.H - 153);
        g.Flush();
        Medallion(p, g.R(g.W - 80, g.H - 82, 58, 58));
        g.Begin(header, 0, 80);
        Top(g);
        g.Flush();
        DefenceStatus(g);
        Alert(g);
        if (diagnose)
            DebugPanel(g);
        if (g.Obscured)
        {
            g.Obscured = false;
            targets.Clear();
            covers.Clear();
            g.Fill(0, 0, g.W, g.H, Shadow * .60f);
            if (exhibit)
                Gallery(g);
            else if (S.End != Result.Running && panel != Panel.Realms)
                ResultPanel(g);
            else
                Modal(g);
            if (targets.Count > 0)
                focus = (focus % targets.Count + targets.Count) % targets.Count;
        }
    }

    string Wallet => English
        ? $"{S.Gold} stored / {mine.Capacity}    ·    {S.Reserved} held    ·    {S.Transit} hauling    ·    {S.Loose} loose"
        : $"{S.Gold} en caisse / {mine.Capacity}    ·    {S.Reserved} réservés    ·    {S.Transit} en route    ·    {S.Loose} au sol";
    (string Text, Color Color) CashFlow()
    {
        int pay = S.People.Where(u => u.Resident && !u.Leaving && u.Alive)
            .Sum(u => u.Debt + (u.Due <= S.Time + 30 * Hz ? rules.Salaire : 0));
        if (pay > S.Money)
            return (English ? $"{pay} wages due" : $"{pay} de paie", Red);
        if (S.Reserved > 0)
            return (English ? $"{S.Reserved} held" : $"{S.Reserved} réservés", Soft);
        if (S.Transit > 0)
            return (English ? $"+{S.Transit} on the way" : $"+{S.Transit} en route", Jade);
        if (S.Loose > 0)
            return (English ? $"{S.Loose} loose" : $"{S.Loose} au sol", Gold);
        if (pay > 0)
            return (English ? $"{pay} wages due" : $"{pay} de paie", Soft);
        return ($"{S.Gold} / {mine.Capacity}", Soft);
    }
    string Duty(Core.Unit a)
    {
        string extra = a.Role == Role.Phantom ? mine.Condition(a) : a.Human ? Tr("Assaillant", "Invader") : a.Worker
            ? (English ? $"Bag {a.Cargo}/{rules.Portage}" : $"Sac {a.Cargo}/{rules.Portage}")
            : (English ? $"Morale {a.Mood}%" : $"Moral {a.Mood} %");
        if (a.Worker && Valid(a.Task) && mine.C[a.Task].Job != null)
        {
            var (done, total) = mine.Progress(mine.C[a.Task]);
            if (done > 0)
                extra = $"{done * 100 / total}%   ·   {Remaining(mine.C[a.Task])}";
        }
        return $"{mine.Data(a).Name}  #{a.Id}    ·    {Activity(a)}    ·    {extra}    ·    {a.Hp}/{mine.Data(a).Vie}" + Tr(" PV", " HP");
    }
    string Remaining(Cell cell)
    {
        var (done, total) = mine.Progress(cell);
        int left = Math.Max(0, total - done);
        if (mine.Haste && !(cell.Job.Factory && !cell.Job.Made))
            left -= Math.Min((left / 2), S.HasteUntil - S.Time);
        int seconds = (left + Hz - 1) / Hz;
        return English ? $"{seconds}s work left" : $"{seconds} s de travail";
    }
    string ContextLine()
    {
        if (hint != null)
            return hint;
        if (S.Time < 4 * Hz && !Valid(anchor) && tool == Tool.Dig && S.Realm.OnRoute() &&
            (!Valid(cursor) || mine.C[cursor] is { Land: Ground.Floor or Ground.Well, Job: null }))
            return S.Realm.Name() + "    ·    " + S.Realm.Trait();
        if (!Valid(anchor) && Valid(cursor) && mine.AtCell[cursor] is { } u &&
            (tool is Tool.Inspect or Tool.Dig) && mine.Spotted(u))
            return Duty(u);
        var (title, detail, tip) = Describe();
        if (Valid(anchor) || !Valid(cursor) || Mine.PowerLane(tool) >= 0)
            return $"{title}    ·    {detail}    ·    {tip}";
        var t = mine.C[cursor];
        if (t.Job is { } job)
        {
            string jobState = job.Made ? detail : job.Factory ? Tr("Fabrication", "Crafting") : detail;
            return $"{title}    ·    {jobState}    ·    {Remaining(t)}";
        }
        if (t.Land == Ground.Ore && tool is Tool.Dig or Tool.Inspect)
        {
            int seconds = mine.WorkNeeded(Tool.Dig, t) / Hz;
            return $"{title}    ·    {detail}    ·    " + (English ? $"{seconds}s to mine" : $"{seconds} s à creuser");
        }
        if (tool == Tool.Dig && t.Land == Ground.Soil)
            return Tr("Terre meuble    ·    Marquez la roche pour que les lutins la creusent.", "Soft earth    ·    Mark this tile to send your imps digging.");
        if (tool == Tool.Dig && t.Room != Room.None)
            return $"{title}    ·    {mine.Group[cursor].Stations.Count} " + Tr("poste(s)    ·    I pour inspecter", "stations    ·    I to inspect");
        if (tool == Tool.Dig && !mine.Check(cursor, tool).Ok && t.Land == Ground.Floor && t.Owned && !t.Solid)
            return $"{title}    ·    " + Tr("Choisissez une salle à construire.", "Choose a room to build here.");
        return $"{title}    ·    {detail}    ·    {tip}";
    }

    void Top(Brush g)
    {
        g.Block(0, 0, g.W, 45);
        g.Metal(Plate.Rail, 0, 0, g.W, 45);
        g.Metal(Plate.Inset, 25, 1, 139, 42);
        g.Metal(Plate.Inset, 186, 1, 156, 42);
        g.Metal(Plate.Heart, 3, 0, 55, 55);
        g.Metal(Plate.Coin, 166, 0, 55, 55);
        g.Block(3, 0, 55, 55);
        g.Block(166, 0, 55, 55);
        if (g.Hit(3, 0, 161, 45, () => { Focus(Centre); Toggle(Panel.Well); }))
            hint = WellName + "    ·    " + (mine.Protected ? GuardCount : Tr("Gérer les recrues [W]", "Manage recruits [W]"));
        if (g.Hit(166, 0, 176, 45, () => { if (mine.Count(Room.Treasury) > 0) Focus(mine.Stations[(int)Room.Treasury][0]); }))
            hint = Wallet;
        g.Text($"{S.Well} / {mine.MaxWell}", 109, 4, 87, 22, S.Well < 100 ? Red : Jade, true, true);
        g.Bar(64, 29, 88, S.Well, mine.MaxWell, S.Well < 100 ? Red : Jade, 7);
        g.Text(S.Money + Tr(" rubis", S.Money == 1 ? " rupee" : " rupees"), 278, 2, 109, 22, Gold, true, true);
        var cash = CashFlow();
        g.Text(cash.Text, 278, 22, 112, 14, cash.Color, true);

        float right = g.W - 246;
        g.Metal(Plate.Inset, right, 1, 79, 42);
        g.Text(Clock(S.Time), right + 39, 11, 70, 18, paused ? Gold : Cream, true);
        bool over = g.Hit(right + 80, 1, 40, 42, () => paused = !paused);
        if (over)
            hint = paused ? Tr("Reprendre  [Espace]", "Resume  [Space]") : Tr("Pause tactique  [Espace]", "Tactical pause  [Space]");
        g.Metal(paused ? Plate.Selected : over ? Plate.Hover : Plate.Button, right + 80, 1, 40, 42);
        if (paused)
        {
            for (int i = -8; i <= 8; i++)
                g.Fill(right + 95, 22 + i, 14 - Math.Abs(i) * 1.5f, 1, Gold);
        }
        else
        {
            g.Fill(right + 94, 15, 4, 15, Cream);
            g.Fill(right + 102, 15, 4, 15, Cream);
        }
        for (int i = 0; i <= 2; i++)
        {
            int rate = i;
            float x = right + 121 + 41 * i;
            bool hot = g.Hit(x, 1, 41, 42, () => SetSpeed(rate));
            if (hot)
                hint = Tr("Vitesse  [T]    ·    Ralenti, normal ou accéléré", "Speed  [T]    ·    Half, normal or double speed");
            g.Metal(speed == i ? Plate.Selected : hot ? Plate.Hover : Plate.Button, x, 1, 41, 42);
            g.Text(i == 0 ? Tr("0,5x", "0.5x") : i + "x", x + 20, 12, 31, 16, speed == i ? Gold : Cream, true);
        }
        g.Text(ContextLine(), 357, 10, right - 371, 21, hint == null ? Cream : Gold, false, true);
        if (paused)
        {
            g.Metal(Plate.Inset, g.W / 2 - 97, 49, 194, 31);
            g.Block(g.W / 2 - 97, 49, 194, 31);
            g.Text(Tr("PAUSE   ·   Planification", "PAUSED   ·   Planning"), g.W / 2, 54, 173, 16, Gold, true);
        }
    }
    (string title, string detail, string tip) Describe()
    {
        string text = Label(tool);
        if (!Valid(cursor))
            return (text, Tr("Survolez la mine", "Point at a tile"), Tr("H · Guide   /   Espace · Pause", "H · Guide   /   Space · Pause"));
        var t = mine.C[cursor];
        int lane = Mine.PowerLane(tool);
        if (lane >= 0)
            return (RuneName(lane), mine.CheckPower(lane, cursor).Text, RuneHelp(lane));
        if (Valid(anchor))
        {
            var budget = mine.Quote(anchor, cursor, tool);
            if (budget.Balance < 0)
                return (text, (English ? $"{budget.Tiles} tiles for {budget.Price} rupees" : $"{budget.Tiles} cases pour {budget.Price} rubis"), budget.Shortage);
            int n = 0, no = 0, cost = 0, reward = 0;
            string why = "";
            int[] sound = new int[3];
            List<int> building = Mine.RoomFor(tool) != Room.None ? [] : null;
            foreach (var (q, check) in mine.Preview(anchor, cursor, tool))
            {
                if (check.Ok)
                {
                    n++;
                    building?.Add(q);
                    cost += check.Price;
                    reward += mine.Value(mine.C[q]);
                    if (mine.C[q].Vein >= 0)
                        sound[mine.C[q].Vein] += mine.VeinNoise;
                }
                else
                {
                    if (no++ == 0)
                        why = check.Text;
                }
            }
            string echo = tool == Tool.Dig && sound.Sum() > 0 ?
                "  ·  " + string.Join("  ", Enumerable.Range(0, 3).Where(i => sound[i] > 0).Select(i => $"+{sound[i]}{(char)('A' + i)}")) : "";
            if (budget.Tiles > 0)
                return (text, English ? $"{n} tiles, {cost} rupees, {budget.Balance} left" : $"{n} cases, {cost} rubis, reste {budget.Balance}",
                    no > 0 ? (English ? $"{no} skipped · {why}" : $"{no} refus · {why}") : building != null ? LayoutTip(building) : Tr("Passage permanent", "Permanent crossing"));
            return ((English ? $"{text} · Tiles  {n}" : $"{text} · {n} case(s)"), tool == Tool.Dig ? (English ? $"{reward} rupees to mine" : $"{reward} rubis à extraire") + echo : (English ? $"{Math.Abs(cost)} rupees " : $"{Math.Abs(cost)} rubis ") + (cost < 0 ? Tr("récupérés", "refunded") : Tr("à réserver", "to reserve")),
                no > 0 ? (English ? $"{no} skipped · {why}" : $"{no} refus · {why}") : building is { Count: > 0 } ? LayoutTip(building) : Tr("Relâchez pour confirmer", "Release to confirm"));
        }
        if (mine.AtCell[cursor] is { } a && tool == Tool.Inspect)
            return (mine.Data(a).Name, Activity(a), a.Human ? Tr("Assaillant", "Invader") : a.Worker ? Tr("Travailleur", "Worker") : mine.Condition(a));
        string name = TileName(cursor);
        var chk = mine.Check(cursor, tool);
        if (t.Land == Ground.Well && tool is Tool.Dig or Tool.Inspect)
            return (WellName, (English ? $"{S.Well} / {mine.MaxWell} durability" : $"{S.Well} / {mine.MaxWell} points de structure"), Tr("Cliquez pour gérer les arrivées", "Click to manage recruits"));
        if (t.Job is { } j)
            return (Tr("Chantier · ", "Job · ") + Label(j.What), j.Made ? Tr("Caisse prête", "Crate ready") : j.Owner == 0 ? Tr("En attente", "Waiting") : (English ? $"Claimed by #{j.Owner}" : $"Réservé par le n° {j.Owner}"),
            Tr("Priorité ou Annuler pour modifier", "Set priority or cancel job"));
        if (tool == Tool.Dig || tool == Tool.Inspect)
            return (name, t.Land == Ground.Ore ? mine.Check(cursor, Tool.Dig).Text : tool == Tool.Inspect ? Tr("Cliquer pour examiner", "Click to inspect") : chk.Text,
               tool == Tool.Dig ? Tr("Glisser pour tracer   /   Clic droit pour quitter", "Drag to plan   /   Right-click to cancel") : Tr("Clic droit pour fermer", "Right-click to close"));
        return (text + (chk.Price > 0 ? (English ? $" · {chk.Price} rupees" : $" · {chk.Price} rubis") : ""), chk.Ok ? name : chk.Text,
            tool == Tool.Turret ? (English ? $"{Direction(heading)} · O to rotate" : $"{Direction(heading)} · O pour tourner") : tool == Tool.Rally ? (English ? $"Banner {S.Defence + 1} · Click again to remove" : $"Bannière {S.Defence + 1} · recliquer pour l'enlever") : Tr("Glisser pour tracer   /   Clic droit pour quitter", "Drag to plan   /   Right-click to cancel"));
    }
    void DefenceStatus(Brush g)
    {
        if (!mine.Alert || S.End != Result.Running)
            return;
        float y = 61;
        var hero = S.People.Where(a => a.Champion).OrderByDescending(a => a.Act == Core.Act.Windup)
            .ThenBy(a => Distance(a.Pos, Centre)).FirstOrDefault();
        var enemies = S.People.Where(a => a.Human).ToArray();
        var threat = hero ?? enemies.Where(mine.Spotted).OrderBy(a => Distance(a.Pos, Centre)).FirstOrDefault();
        int lane = S.Lanes.Length > 0 ? S.Lanes[0] : S.Queue.Count > 0 ? S.Queue[0].Lane : -1;
        int p = threat?.Pos ?? (lane >= 0 ? S.Gates[lane] : -1);
        string line = S.WaveOn ? (hero != null ? mine.Data(hero).Name : Tr("Assaut en cours", "Under siege")) : Tr("Galeries en alerte", "Enemy sighted");
        string detail;
        if (hero != null)
            detail = hero.Act == Act.Windup ? (hero.Role == Role.Zelda ? Tr("Lame de lumière !", "Light blade!") : Tr("Frappe circulaire !", "Spin attack!")) :
            hero.Exposed > S.Time ? Tr("Vulnérable !", "Vulnerable!") : hero.Protect > S.Time ? Tr("Bouclier levé", "Shield up") : Activity(hero);
        else if (S.Lanes.Length > 0)
            detail = string.Join(" + ", S.Lanes.Select(i => i == 0 ? Tr("Ouest", "West") : i == 1 ? Tr("Nord", "North") : Tr("Est", "East")));
        else
            detail = (English ? $"{enemies.Length} here · {S.Queue.Count} on the way" : $"{enemies.Length} sur place · {S.Queue.Count} à venir");
        float h = hero != null ? 112 : 82;
        g.Box(12, y, 216, h, true);
        if (p >= 0 && g.Hit(16, y + 4, 208, h - 8, () => Focus(p)))
            g.Fill(17, y + 5, 206, h - 10, Sea);
        if (hero != null)
            Portrait(g, hero.Role, 21, y + 8, 36, 36, hero.Id);
        else
            g.Icon("Wave", 39, y + 25, 35);
        g.Text(line, 62, y + 12, 156, 19, hero != null ? Red : Gold);
        g.Text(detail, 28, y + 46, 188, 17, hero?.Act == Act.Windup ? Red : Cream);
        if (hero != null)
        {
            g.Bar(28, y + 79, 113, hero.Hp, mine.Data(hero).Vie, hero.Exposed > S.Time ? Gold : Red);
            g.Text(hero.Hp + Tr(" PV", " HP"), 151, y + 73, 65, 16, Soft);
        }
    }
    void Alert(Brush g)
    {
        var notice = S.Notices.LastOrDefault(n => n.Warning) ?? S.Notices.LastOrDefault();
        if (notice == null && S.Lanes.Length == 0 && !S.Full)
            return;
        string text = notice?.Text ?? (S.Full ? Tr("Trésorerie pleine", "Treasury full") : Tr("Assaut · ", "Wave · ") + string.Join(" + ", S.Lanes.Select(Lane)));
        bool danger = notice?.Warning ?? true;
        float w = Math.Clamp(text.Length * 10 + 70, 240, 438), x = g.W / 2 - w / 2, y = paused ? 87 : 55;
        g.Box(x, y, w, 42, danger);
        g.Jewel(x + 19, y + 20, danger ? Red : Jade);
        g.Text(text, g.W / 2 + 4, y + 9, w - 62, 19, danger ? Gold : Cream, true);
        g.Hit(x, y, w, 42, () => Focus(notice?.Pos ?? (S.Lanes.Length > 0 ? S.Gates[S.Lanes[0]] : Centre)));
    }
}
