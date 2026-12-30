using Triforge.Presentation.Ui;
using Microsoft.Xna.Framework;
using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;
using static ValboisDungeon.Art.Pixel;
using Room = ValboisDungeon.Core.Room;
namespace ValboisDungeon;

public sealed partial class ValboisDungeonMod
{
    bool mouseActive, goalsHidden;
    readonly uint[] mini = new uint[Size];
    static readonly (string Icon, string Fr, string En, Tool Action)[] dock = [
        ("Dig","Creuser","Dig",Tool.Dig),("Build","Salles","Rooms",Tool.Dorm),("Defence","Défense","Defenses",Tool.Door),
        ("Rally","Rallier","Rally",Tool.Rally),("Priority","Priorité","Priority",Tool.Priority),("Cancel","Annuler","Cancel",Tool.Cancel),
        ("Sell","Vendre","Sell",Tool.Sell),("Inspect","Inspecter","Inspect",Tool.Inspect),("Well","Puits","Well",Tool.Claim)];
    void Hud(UiPainter p)
    {
        targets.Clear();
        covers.Clear();
        var g = new Brush(this, p);
        Top(g);
        Map(g);
        Dock(g);
        if (ShowGoals)
            Goals(g);
        DefenceStatus(g);
        Alert(g);
        if (diagnose)
            DebugPanel(g);
        if (S.End != Result.Running || panel != Panel.None || exhibit)
        {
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
    void Top(Brush g)
    {
        g.Block(0, 0, g.W, 69);
        g.Fill(0, 0, g.W, 69, Shadow);
        g.Fill(0, 0, g.W, 64, PanelBack);
        g.Fill(0, 0, g.W, 3, PanelLight);
        g.Fill(0, 64, g.W, 2, Edge);
        g.Fill(0, 66, g.W, 1, Gold * .5f);
        float end = g.W - 244;
        void Stat(float from, float to, string icon, string big, string small, Action click = null, Color? col = null)
        {
            float x = from * end, w = (to - from) * end;
            if (click != null && g.Hit(x, 1, w, 63, click))
                g.Fill(x + 1, 3, w - 3, 60, Sea);
            g.Icon(icon, x + 28, 32, 44);
            g.Text(big, x + 53, 7, w - 60, 24, col ?? Cream);
            if (small != "")
                g.Text(small, x + 53, 36, w - 57, 16, Soft);
            g.Fill(x + w - 2, 12, 1, 39, Shadow);
            g.Fill(x + w - 1, 12, 1, 39, Edge * .58f);
        }
        Stat(0, .245f, "Money", S.Money + Tr(" rubis", S.Money == 1 ? " rupee" : " rupees"), (English ? $"{S.Reserved} held   {S.Loose} loose   {S.Transit} hauling" : $"{S.Reserved} rés.   {S.Loose} sol   {S.Transit} trajet"),
            () => { if (mine.Count(Room.Treasury) > 0) Focus(mine.Stations[(int)Room.Treasury][0]); }, Gold);
        Stat(.245f, .385f, "Dorm", $"{mine.OccupiedBeds.Count} / {mine.Count(Room.Dorm)}", Tr("Lits", "Beds"), () => Toggle(Panel.Well));
        Stat(.385f, .525f, "Coop", $"{S.Birds.Count(b => b.Who == 0)} / {mine.Count(Room.Coop) * 2}", Tr("Rations", "Food"), () => Choose(Tool.Coop));
        Stat(.525f, .745f, "Well", $"{S.Well} / {rules.Puits}", "", () => { Focus(Centre); Toggle(Panel.Well); }, Jade);
        g.Bar(.525f * end + 53, 41, .22f * end - 72, S.Well, rules.Puits, S.Well < 100 ? Red : Jade, 10);
        string until = S.WaveOn ? Tr("Combat en cours", "Under attack") : S.Wave >= mine.Waves.Length ? Tr("Terminé", "Finished") :
            S.Lanes.Length > 0 ? Tr("Dans ", "In ") + Clock(S.NextWave - S.Time) : Tr("Arrivée dans ", "Arrives in ") + Clock(S.NextWave - S.Time);
        int n = Math.Min(mine.Waves.Length, S.Wave + (S.WaveOn ? 0 : 1));
        Stat(.745f, 1, "Wave", (English ? $"Wave {n} / {mine.Waves.Length}" : $"Assaut {n} / {mine.Waves.Length}"), until, () => Toggle(Panel.Defence), mine.Alert ? Red : Gold);
        g.Text(Clock(S.Time), end + 51, 17, 92, 22, Cream, true);
        g.Button(end + 104, 11, 61, 40, paused ? Tr("Jouer", "Play") : "Pause", () => paused = !paused, paused);
        g.Button(end + 173, 11, 58, 40, "×" + speed, () => speed = 3 - speed, speed == 2);
        if (paused)
        {
            g.Box(g.W / 2 - 110, 74, 220, 33, true);
            g.Text(Tr("PAUSE   ·   Planification", "PAUSED   ·   Planning"), g.W / 2, 80, 204, 17, Gold, true);
        }
    }
    void Goals(Brush g)
    {
        float x = 12, y = 82, w = 216;
        g.Box(x, y, w, goalsHidden ? 39 : 192);
        g.Hit(x, y, w, 38, () => goalsHidden = !goalsHidden);
        g.Text(Tr("Premiers travaux", "First orders"), x + 14, y + 8, w - 46, 19, Gold);
        g.Text(goalsHidden ? "+" : "-", x + w - 23, y + 7, 14, 19, Soft);
        if (goalsHidden)
            return;
        g.Button(x + 11, y + 143, w - 22, 37, Tr("Plans de départ", "Starter plans"), () => Toggle(Panel.Plans), false, "Build");
        var goals = new (string text, bool done, Action act)[]{
            (Tr("Marquer un filon", "Mark a vein"),S.Marked,()=>{Choose(Tool.Dig);Focus(At(20,14));}),
            (Tr("Extraire les rubis", "Mine the rupees"),S.Mined,()=>Choose(Tool.Dig)),
            (Tr("Observer le dépôt", "Bank the loot"),S.Deposited>0,()=>Focus(At(10,15))),
            (Tr("Bâtir un dortoir", "Build a dormitory"),mine.Count(Room.Dorm) > 0,()=>Choose(Tool.Dorm))};
        for (int i = 0; i < 4; i++)
        {
            var (text, done, click) = goals[i];
            float top = y + 37 + i * 25;
            if (g.Hit(x + 4, top, w - 8, 25, click))
                g.Fill(x + 7, top, w - 14, 23, Sea);
            g.Frame(x + 16, top + 5, 11, 11, done ? Jade : Edge);
            if (done)
            {
                g.Line(x + 17, top + 9, x + 21, top + 13, Jade, 2);
                g.Line(x + 21, top + 13, x + 26, top + 6, Jade, 2);
            }
            g.Text(text, x + 37, top, w - 46, 17, done ? Jade : Cream);
        }
    }
    void Map(Brush g)
    {
        float x = g.W - 180, y = 82;
        g.Box(x, y, 168, 201);
        for (int p = 0; p < Size; p++)
        {
            var t = mine.C[p];
            uint c = t.Land switch
            {
                Ground.Soil => RGB(0x3a2830),
                Ground.Lava => RGB(0xe54e27),
                Ground.Floor when t.Bridge => RGB(0xf9e5b5),
                Ground.Stone => RGB(0x181523),
                Ground.Well => RGB(0x70ffe1),
                Ground.Ore => RGB(0xe79b35),
                _ => t.Device == Device.Wall ? RGB(0x16141e) : t.Room != Room.None ?
                    RGB(t.Room switch
                    {
                        Room.Dorm => 0xd35b73,
                        Room.Coop => 0xe4a357,
                        Room.Archive => 0xa96cd9,
                        Room.Forge => 0xf06540,
                        _ => 0xe8c468
                    }) :
                    t.Owned ? RGB(0x857985) : RGB(0x846b55)
            };
            mini[p] = t.Job != null ? RGB(0x6be5cc) : c;
        }
        foreach (var unit in S.People)
            if (mine.Spotted(unit))
                mini[unit.Pos] = unit.Human ? RGB(0xff333f) : unit.Worker ? RGB(0xe6eeed) : RGB(0x40eaea);
        var mapRect = g.R(x + 20, y + 13, 128, 128);
        int side = Math.Max(32, 32 * (mapRect.Width / 32));
        mapRect = new(mapRect.Center.X - side / 2, mapRect.Center.Y - side / 2, side, side);
        g.P.Pixels(N, N, mini, mapRect);
        g.P.Frame(mapRect, Shadow, 1);
        float size = side / g.Scale, unitWidth = size / 32, mx = mapRect.Left / g.Scale, my = mapRect.Top / g.Scale;
        targets.Add((mapRect, () =>
        {
            int p = At((lastX - mapRect.X) * N / side, (lastY - mapRect.Y) * N / side);
            Focus(p);
        }
        ));
        float left = Math.Max(0, view.X0) * unitWidth / 16f, top = Math.Max(0, view.Y0) * unitWidth / 16f;
        float right = Math.Min(512, view.X0 + view.WorldWidth) * unitWidth / 16f, bottom = Math.Min(512, view.Y0 + view.WorldHeight) * unitWidth / 16f;
        g.Frame(mx + left, my + top, right - left, bottom - top, Cream * .72f);
        for (int i = 0; i < 3; i++)
        {
            int gate = S.Gates[i], lane = i;
            bool hot = S.Lanes.Contains(lane);
            float px = mx + (X(gate) + .5f) * unitWidth, py = my + (Y(gate) + .5f) * unitWidth;
            g.Jewel(px, py, hot ? Red : lanes[i], 4);
            if (hot)
            {
                g.Frame(px - 7, py - 7, 15, 15, Red);
                float ux = px + (i == 2 ? -18 : 15), uy = py + (i == 1 ? 12 : -9);
                var wave = mine.Waves[Math.Min(S.Wave, mine.Waves.Length - 1)];
                g.Fill(ux - 11, uy - 12, 22, 24, Shadow);
                g.Sprite(recipes.Frame(wave.Rangs[Array.IndexOf(S.Lanes, i)].ToString(), 0), ux, uy, 24);
            }
            float col = x + 9 + i * 50;
            if (g.Hit(col, y + 150, 49, 39, () => Focus(S.Gates[lane])))
                g.Fill(col, y + 150, 49, 39, Sea);
            g.Text($"{(char)('A' + i)} {S.Sound[i]}", col + 25, y + 148, 46, 18, hot ? Red : lanes[i], true);
            g.Text(i == 0 ? Tr("Ouest", "West") : i == 1 ? Tr("Nord", "North") : Tr("Est", "East"), col + 25, y + 172, 45, 14, Soft, true);
        }
        foreach (int flag in S.Rally)
            if (Valid(flag))
                g.Jewel(mx + X(flag) * unitWidth, my + Y(flag) * unitWidth, Gold);
        g.Block(x, y + 207, 168, 34);
        g.Button(x, y + 207, 41, 34, "-", () => Zoom(-1));
        g.Button(x + 45, y + 207, 78, 34, Tr("Centre", "Center"), () => Focus(Centre));
        g.Button(x + 127, y + 207, 41, 34, "+", () => Zoom(1));
        OutlookButton(g, x, y + 292);
        g.Block(x, y + 249, 168, 36);
        g.Button(x, y + 249, 168, 36, RealmName(S.Realm) + "  [9]", () => Toggle(Panel.Realms), false, "Maps");
    }
    void Dock(Brush g)
    {
        float y = g.H - 94;
        g.Block(0, y, g.W, 94);
        g.Fill(0, y, g.W, 94, Shadow);
        g.Fill(0, y + 1, g.W, 2, Edge);
        g.Fill(0, y + 4, g.W, 90, PanelBack);
        g.Fill(0, y + 4, g.W, 1, Gold * .45f);
        float step = (g.W - 348) / dock.Length;
        for (int i = 0; i < dock.Length; i++)
        {
            var (art, fr, en, action) = dock[i];
            string name = Tr(fr, en);
            bool rooms = art == "Build", defences = art == "Defence";
            bool active = rooms ? Mine.RoomFor(tool) != Room.None || tool == Tool.Bridge : defences ? tool >= Tool.Wall && tool <= Tool.Fix : tool == action;
            float x = 10 + i * step, w = step - 5;
            bool hot = g.Hit(x, y + 9, w, 78, () =>
            {
                if (rooms)
                    Toggle(Panel.Rooms);
                else if (defences)
                    Toggle(Panel.Defence);
                else if (action == Tool.Claim)
                    Toggle(Panel.Well);
                else
                    Choose(action);
            });
            g.Fill(x, y + 9, w, 78, active ? Sea : hot ? new Color(78, 54, 49) : PanelLight);
            g.Frame(x, y + 9, w, 78, active ? Jade : hot ? Gold : new Color(77, 62, 66));
            if (active)
                g.Fill(x + 2, y + 10, w - 4, 2, Jade);
            g.Icon(active && (rooms || defences) ? tool.ToString() : art, x + w / 2, y + 34, 46);
            g.Text(active && (rooms || defences) ? Label(tool) : name, x + w / 2, y + 58, w - 7, 17, active ? Jade : hot ? Gold : Cream, true);
            if (rooms || defences)
                g.Jewel(x + w - 9, y + 18, Gold, 2);
        }
        float xx = g.W - 325;
        g.Fill(xx, y + 14, 1, 68, Edge);
        var description = Describe();
        g.Text(description.title, xx + 13, y + 11, 213, 20, Gold);
        g.Text(description.detail, xx + 13, y + 39, 293, 16, Cream);
        g.Text(description.tip, xx + 13, y + 62, 300, 15, Soft);
        g.Button(g.W - 102, y + 10, 46, 29, Tr("EN", "FR"), ChangeLanguage);
        g.Button(g.W - 49, y + 10, 38, 29, "?", () => Toggle(Panel.Help));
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
                        sound[mine.C[q].Vein] += 2;
                }
                else
                {
                    if (no++ == 0)
                        why = check.Text;
                }
            }
            string echo = tool == Tool.Dig && sound.Sum() > 0 ?
                "  ·  " + string.Join("  ", Enumerable.Range(0, 3).Where(i => sound[i] > 0).Select(i => $"+{sound[i]}{(char)('A'+i)}")) : "";
            return ((English ? $"{text} · Tiles  {n}" : $"{text} · {n} case(s)"), tool == Tool.Dig ? (English ? $"{reward} rupees to mine" : $"{reward} rubis à extraire") + echo : (English ? $"{Math.Abs(cost)} rupees " : $"{Math.Abs(cost)} rubis ") + (cost < 0 ? Tr("récupérés", "refunded") : Tr("à réserver", "to reserve")),
                no > 0 ? (English ? $"{no} skipped · {why}" : $"{no} refus · {why}") : building is { Count: > 0 } ? LayoutTip(building) : Tr("Relâchez pour confirmer", "Release to confirm"));
        }
        if (mine.AtCell[cursor] is { } a && tool == Tool.Inspect)
            return (mine.Data(a).Name, Activity(a), a.Human ? Tr("Assaillant", "Invader") : a.Worker ? Tr("Travailleur", "Worker") : mine.Condition(a));
        string name = TileName(cursor);
        var chk = mine.Check(cursor, tool);
        if (t.Land == Ground.Well && tool is Tool.Dig or Tool.Inspect)
            return (WellName, (English ? $"{S.Well} / {rules.Puits} durability" : $"{S.Well} / {rules.Puits} points de structure"), Tr("Cliquez pour gérer les arrivées", "Click to manage recruits"));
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
        float y = ShowGoals ? (goalsHidden ? 131 : 284) : 82;
        var hero = S.People.FirstOrDefault(a => a.Role == Role.Hero);
        var enemies = S.People.Where(a => a.Human).ToArray();
        var threat = hero ?? enemies.Where(mine.Spotted).OrderBy(a => Distance(a.Pos, Centre)).FirstOrDefault();
        int lane = S.Lanes.Length > 0 ? S.Lanes[0] : S.Queue.Count > 0 ? S.Queue[0].Lane : -1;
        int p = threat?.Pos ?? (lane >= 0 ? S.Gates[lane] : -1);
        string line = S.WaveOn ? (hero != null ? Tr("Le champion", "The champion") : Tr("Assaut en cours", "Under siege")) : Tr("Galeries en alerte", "Enemy sighted");
        string detail;
        if (hero != null)
            detail = hero.Act == Act.Windup ? Tr("Frappe circulaire !", "Spin attack!") :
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
            g.Sprite(recipes.Frame("Hero", 0), 39, y + 29, 41);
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
        float w = Math.Clamp(text.Length * 10 + 70, 240, 438), x = g.W / 2 - w / 2, y = paused ? 118 : 82;
        g.Box(x, y, w, 42, danger);
        g.Jewel(x + 19, y + 20, danger ? Red : Jade);
        g.Text(text, g.W / 2 + 4, y + 9, w - 62, 19, danger ? Gold : Cream, true);
        g.Hit(x, y, w, 42, () => Focus(notice?.Pos ?? (S.Lanes.Length > 0 ? S.Gates[S.Lanes[0]] : Centre)));
    }
}
