using Microsoft.Xna.Framework;
using ValboisDungeon.Art;
using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;
using Unit = ValboisDungeon.Core.Unit;

namespace ValboisDungeon;

public sealed partial class ValboisDungeonMod
{
    enum Shelf
    {
        Orders, Rooms, Defences, Powers, Colony
    }
    Shelf shelf;
    int rosterPage;
    static readonly Tool[] orders = [Tool.Dig, Tool.Rally, Tool.Priority, Tool.Cancel, Tool.Sell, Tool.Inspect];
    static readonly Tool[] rooms = [Tool.Treasury, Tool.Dorm, Tool.Coop, Tool.Yard, Tool.Forge, Tool.Archive, Tool.Bridge];
    static readonly Tool[] defences = [Tool.Wall, Tool.Door, Tool.Spikes, Tool.Turret, Tool.Seal, Tool.Fix];
    static Shelf ShelfFor(Tool t) => t switch
    {
        >= Tool.Treasury and <= Tool.Archive or Tool.Bridge => Shelf.Rooms,
        >= Tool.Wall and <= Tool.Fix => Shelf.Defences,
        Tool.Cinder or Tool.Mend or Tool.Phantom => Shelf.Powers,
        _ => Shelf.Orders
    };

    void Dock(Brush g)
    {
        float y = g.H - 144;
        g.Block(0, y, g.W, 144);
        g.Metal(Plate.Stone, 0, y + 38, g.W, 106);
        g.Metal(Plate.Rail, 0, y, g.W, 44);
        const float start = 171;
        float step = (g.W - start - 500) / 5;
        void Tab(float x, float w, string label, string icon, Action press, string tip, bool on = false, bool alarm = false)
        {
            bool hot = g.Hit(x, y + 2, w - 2, 40, press);
            if (hot)
                hint = tip;
            g.Metal(on ? Plate.Selected : hot ? Plate.Hover : alarm ? Plate.Warning : Plate.Button, x, y + 2, w - 2, 40);
            if (icon != null)
                g.Icon(icon, x + 21, y + 22, 31);
            float inset = icon == null ? 0 : 30;
            g.Text(label, x + (w + inset) / 2 - 1, y + 11, w - inset - 17, 17, on || hot ? Gold : Cream, true);
        }
        void Page(Shelf tab, string label, string icon, string tip)
        {
            Tab(start + (int)tab * step, step, label, icon, () =>
            {
                // Browsing another tray must never leave a hidden dig, sale or spell armed.
                if (ShelfFor(tool) != tab)
                    Choose(Tool.Inspect);
                shelf = tab;
                rosterPage = 0;
            }, tip, shelf == tab);
        }
        Page(Shelf.Orders, Tr("Ordres", "Orders"), "Dig", Tr("Creuser, rallier, vendre ou inspecter", "Dig, rally, sell or inspect a tile"));
        Page(Shelf.Rooms, Tr("Salles", "Rooms"), "Build", Tr("Construire une salle    ·    Prix par case", "Build a room    ·    Prices are per tile"));
        Page(Shelf.Defences, Tr("Défense", "Defenses"), "Defence", Tr("Pièges et murs    ·    F pour les tactiques", "Traps and walls    ·    F for tactics"));
        Page(Shelf.Powers, Tr("Pouvoirs", "Powers"), "Magic", Tr("Sorts de galerie et chevalier fantôme", "Gate spells and Phantom Knight") + PhantomKey);
        Page(Shelf.Colony, Tr("Créatures", "Creatures"), "Keeper", Tr("Voir les tâches et le moral de la colonie", "See each creature's activity and morale"));
        float end = g.W - 500;
        Tab(end + 8, 141, Tr("Plans de départ", "Starter plans"), "Maps", () => Toggle(Panel.Plans),
            Tr("Plans de départ    ·    Filons, dortoir, poulailler et entraînement", "Starter plans    ·    Queue the first dig, beds, food and training"), S.Tutorial);
        var extra = ExtraNoise();
        string forecast = Letters(Fronts(extra));
        string tag = extra != null ? Tr("Après", "If mined") : Outlook;
        Tab(end + 150, 142, Tr("Conseil", "War table"), "Wave", () => Toggle(Panel.War),
            $"{tag}   {forecast}    ·    " + Tr("Prévoir les chemins et lancer des pouvoirs  [0]", "Check routes and cast powers  [0]"), alarm: mine.Alert);
        Tab(end + 293, 109, Tr("Hyrule", "Hyrule"), "Maps", () => Toggle(Panel.Realms), RealmName(S.Realm) + "   ·   " + S.Realm.Trait() + "   [9]");
        Tab(end + 406, 46, Tr("EN", "FR"), null, ChangeLanguage, Tr("Switch to English", "Passer en français"));
        Tab(end + 452, 41, "?", null, () => Toggle(Panel.Help), Tr("Aide, commandes et sauvegarde  [H]", "Help, controls and save  [H]"));

        float top = y + 50, width = g.W - start - 458;
        switch (shelf)
        {
            case Shelf.Powers:
                Powers(g, start, top, width);
                break;
            case Shelf.Colony:
                Roster(g, start, top, width);
                break;
            default:
                Tools(g, start, top, width);
                break;
        }
        Status(g, g.W - 453, top, tag, forecast);
        float bx = g.W - 95;
        bool well = g.Hit(bx, top, 87, 84, () => Toggle(Panel.Well));
        if (well)
            hint = Tr("Puits    ·    Recruter des créatures ou engager un lutin  [W]", "Well    ·    Recruit creatures or hire an imp  [W]");
        g.Metal(well ? Plate.Hover : Plate.Inset, bx, top, 87, 84);
        g.Metal(Plate.Standard, bx + 4, top, 80, 84);
    }

    string ToolHint(Tool action)
    {
        if (Mine.RoomFor(action) is var room && room != Room.None)
        {
            int tiles = rules.Surfaces[room], total = tiles * mine.Cost(action);
            string text = English ? $"{Label(action)}   ·   {mine.Cost(action)} per tile   ·   {tiles} for a station ({total} rupees)"
                : $"{Label(action)}   ·   {mine.Cost(action)} par case   ·   {tiles} par poste ({total} rubis)";
            return text;
        }
        if (action >= Tool.Door && action <= Tool.Fix && Prerequisite(action) is { } need)
            return $"{Label(action)}    ·    {need}";
        return action switch
        {
            Tool.Dig => Tr("Creuser ou revendiquer le terrain    ·    Tracer à la souris  [1]", "Dig or claim ground    ·    Drag to mark tiles  [1]"),
            Tool.Priority => Tr("Servir ce chantier en premier  [U]", "Move a job to the front of the queue  [U]"),
            Tool.Cancel => Tr("Annuler le chantier et libérer les rubis  [B]", "Cancel the job and release its reserved rupees  [B]"),
            Tool.Rally => Tr("Placer ou retirer la bannière  [R]    ·    F pour choisir la bannière", "Place or remove a rally point  [R]    ·    F to choose a banner"),
            Tool.Sell => Tr("Vendre une salle ou un piège à moitié prix  [L]", "Sell a room or defense for half its price  [L]"),
            Tool.Inspect => Tr("Examiner une case ou une créature  [I]", "Inspect a tile or creature  [I]"),
            Tool.Bridge => Tr("Pont permanent    ·    Accessible aux ennemis  [8]", "Permanent crossing    ·    Enemies can use it too  [8]"),
            Tool.Turret => Tr("Tir droit    ·    O pour orienter", "Fires in a straight line    ·    O to rotate"),
            Tool.Door => Tr("Laisse passer les alliés    ·    Verrou manuel", "Allies pass through    ·    Manual lock"),
            Tool.Spikes => Tr("Dégâts de contact    ·    3 charges", "Contact damage    ·    3 charges"),
            Tool.Seal => Tr("Ralentit les ennemis    ·    4 charges", "Slows enemies    ·    4 charges"),
            Tool.Fix => Tr("Rend 40 PV au puits ou répare un dispositif", "Restore 40 well HP or repair a defense"),
            _ => Tr("Mur renforcé    ·    Bloque les deux camps", "Fortified wall    ·    Blocks both sides")
        };
    }
    string Prerequisite(Tool action)
    {
        if (action is < Tool.Door or > Tool.Fix)
            return null;
        if (mine.Count(Room.Forge) == 0)
            return Tr("Atelier requis · 4 cases", "Workshop needed · 4 tiles");
        if (!S.People.Any(a => a.Role == Role.Smith && !a.Leaving))
            return Tr("Artisan requis", "Smith needed");
        return action == Tool.Seal && !mine.SlowSeal ? Tr("Recherchez le sceau", "Research the seal first") : null;
    }
    void Tools(Brush g, float left, float y, float width)
    {
        Tool[] group = shelf == Shelf.Rooms ? rooms : shelf == Shelf.Defences ? defences : orders;
        int count = shelf == Shelf.Defences || shelf == Shelf.Rooms && S.Realm.Crossings() ? 7 : 6;
        float step = width / count;
        for (int i = 0; i < count; i++)
        {
            float x = left + i * step, w = step - 4;
            bool tactics = i == 6 && shelf == Shelf.Defences;
            var action = tactics ? Tool.Rally : group[i];
            int price = tactics ? 0 : mine.Cost(action);
            bool locked = Prerequisite(action) != null;
            bool hot = g.Hit(x, y, w, 84, locked ? null : () =>
            {
                if (tactics)
                    Toggle(Panel.Defence);
                else
                    Choose(action);
            });
            bool active = !tactics && tool == action;
            if (hot)
                hint = tactics ? Tr("Bannières, repli et appel de l'assaut  [F]", "Banners, retreat and early wave  [F]") : ToolHint(action);
            g.Metal(active ? Plate.Selected : hot ? Plate.Hover : Plate.Button, x, y, w, 84);
            g.Icon(tactics ? "Wave" : action.ToString(), x + w / 2, y + 30, w >= 80 ? 60 : 44);
            string label = tactics ? Tr("Tactique", "Tactics") : Label(action);
            g.Text(label, x + w / 2, y + 55, w - 13, 16, active || hot ? Gold : Cream, true);
            if (price > 0)
            {
                g.Fill(x + w - 30, y + 5, 25, 18, Shadow);
                g.Text(price.ToString(), x + w - 18, y + 5, 22, 15, S.Money < price ? Red : Gold, true);
            }
            if (locked)
            {
                g.Fill(x + 4, y + 4, w - 8, 50, Shadow * .59f);
                g.Frame(x + 10, y + 10, 7, 9, Gold, 2);
                g.Fill(x + 8, y + 15, 11, 9, Gold);
                g.Fill(x + 12, y + 17, 3, 5, Shadow);
            }
        }
    }

    void Powers(Brush g, float x, float y, float width)
    {
        float step = (width - Math.Min(267f, width * .36f)) / 3;
        for (int i = 0; i < 3; i++)
        {
            int lane = i;
            float left = x + step * i;
            var ready = mine.Ready(i);
            bool on = Mine.PowerLane(tool) == i || S.Pending?.Lane == i;
            bool hot = g.Hit(left, y, step - 4, 84, () => SelectPower(lane));
            if (hot)
                hint = $"{RuneName(i)}   ·   {RuneHelp(i)}   ·   {ready.Text}";
            g.Metal(on ? Plate.Selected : hot ? Plate.Hover : Plate.Button, left, y, step - 4, 84);
            g.Text(RuneName(i), left + step / 2 - 2, y + 7, step - 14, 17, ready.Ok || on ? Gold : Soft, true);
            g.Icon("Rune" + i, left + 24, y + 51, 40);
            g.Text(Lane(i), left + 43, y + 31, step - 53, 15, lanes[i]);
            string msg = S.Pending?.Lane == i ? Tr("Prévu", "Queued") : mine.Haste && i == 1 ? Clock(S.HasteUntil - S.Time + Hz - 1) :
                mine.CooldownLeft > 0 ? Clock(mine.CooldownLeft + Hz - 1) : S.Sound[i] + Tr(" bruit", " noise");
            g.Text(msg, left + 43, y + 52, step - 53, 16, ready.Ok ? Jade : Soft);
        }
        SummonCard(g, x + 3 * step, y, width - 3 * step - 4, 84);
    }
    void Roster(Brush g, float x, float y, float width)
    {
        Unit[] crew = S.People.Where(u => !u.Human && u.Alive).OrderByDescending(u => u.Role == Role.Phantom).ToArray();
        int perPage = Math.Max(6, (int)((width - 66) / 94));
        int pages = Math.Max(1, (crew.Length + perPage - 1) / perPage);
        rosterPage = Math.Clamp(rosterPage, 0, pages - 1);
        int start = rosterPage * perPage;
        float step = (width - 66) / perPage;
        for (int i = 0; i < perPage; i++)
        {
            float left = x + i * step, w = step - 4;
            if (i + start >= crew.Length)
            {
                g.Metal(Plate.Inset, left, y, w, 84);
                continue;
            }
            var u = crew[start + i];
            bool hot = g.Hit(left, y, w, 84, () =>
            {
                Focus(u.Pos);
                inspectId = u.Id;
                selected = u.Pos;
                Toggle(Panel.Info);
            });
            if (hot)
                hint = Duty(u);
            g.Metal(hot ? Plate.Hover : u.Mood < 40 ? Plate.Warning : Plate.Button, left, y, w, 84);
            Portrait(g, u.Role, left + 3, y + 3, w - 6, 73, u.Id);
            if (u.Role != Role.Miner)
                g.Fill(left + 3, y + 53, w - 6, 3, Shadow * .36f);
            g.Fill(left + 3, y + 56, w - 6, 20, Shadow * .79f);
            var data = mine.Data(u);
            g.Text(CardName(Face(u.Role, u.Id), w - 10), left + w / 2, y + 56, w - 10, 15, hot ? Gold : Cream, true);
            g.Bar(left + 3, y + 75, w - 6, u.Hp, data.Vie, u.Hp * 3 < data.Vie ? Red : Jade, 6);
            if (hot || u.Mood < 40)
                g.Frame(left + 1, y + 1, w - 2, 82, hot ? Gold : Red, 2);
        }
        float edge = x + width - 63;
        bool book = g.Hit(edge, y, 58, 41, () => OpenBook());
        if (book)
            hint = Tr("Bestiaire    ·    Portraits et conseils", "Bestiary    ·    Portraits and tactics");
        g.Metal(book ? Plate.Hover : Plate.Button, edge, y, 58, 41);
        g.Icon("Archive", edge + 29, y + 20, 40);
        void Page(int direction, float left)
        {
            float top = y + 43;
            bool hot = pages > 1 && g.Hit(left, top, 28, 41, () => rosterPage = (rosterPage + direction + pages) % pages);
            if (hot)
                hint = Tr("Créatures", "Creatures") + $"    ·    {rosterPage + 1} / {pages}";
            g.Metal(hot ? Plate.Hover : Plate.Button, left, top, 28, 41);
            g.Text(direction < 0 ? "<" : ">", left + 14, top + 7, 18, 21, pages > 1 ? Gold : Soft * .45f, true);
        }
        Page(-1, edge);
        Page(1, edge + 30);
    }
    string RecruitmentHint()
    {
        if (S.NoGuests)
            return Tr("Reprendre le recrutement au puits  [W]", "Resume recruitment at the well  [W]");
        if (mine.NextResident() is { } role)
            return rules.Unités[role].Name + Tr(" dans ", " in ") + Clock(S.NextGuest - S.Time) + "    ·    " + GuardCount;
        if (mine.FreeBeds == 0)
            return Tr("Construire deux cases de dortoir par lit  [3]", "Build two dormitory tiles per bed  [3]");
        if (mine.Count(Room.Coop) == 0)
            return Tr("Construire un poulailler de quatre cases  [4]", "Build a four-tile chicken coop  [4]");
        return Tr("Vérifier la sortie du puits et les recrues  [W]", "Check recruits and the well exit  [W]");
    }

    void Status(Brush g, float left, float y, string tag, string forecast)
    {
        g.Metal(Plate.Inset, left, y, 349, 84);
        void Counter(int i, string icon, string value, string tip, Action action)
        {
            float x = left + 6 + i * 90;
            bool hot = g.Hit(x, y + 4, 89, 35, action);
            if (hot)
                hint = tip;
            g.Icon(icon, x + 20, y + 21, 32);
            g.Text(value, x + 60, y + 11, 51, 17, hot ? Gold : Cream, true);
        }
        int beds = mine.Count(Room.Dorm), food = S.Birds.Count(b => b.Who == 0);
        Counter(0, "Dorm", $"{mine.OccupiedBeds.Count}/{beds}", Tr("Lits occupés    ·    Aménager le dortoir  [3]", "Beds occupied    ·    Build a dormitory  [3]"), () => Choose(Tool.Dorm));
        Counter(1, "Coop", $"{food}/{mine.Count(Room.Coop) * 2}", Tr("Rations disponibles    ·    Bâtir un poulailler  [4]", "Food available    ·    Build a coop  [4]"), () => Choose(Tool.Coop));
        for (int i = 0; i < 3; i++)
        {
            int lane = i;
            float x = left + 189 + i * 51;
            bool hot = g.Hit(x, y + 4, 50, 35, () => Focus(S.Gates[lane]));
            char letter = (char)('A' + lane);
            if (hot)
                hint = $"{Lane(i)}   ·   {S.Sound[i]}" + Tr(" bruit", " noise") + $"   ·   {tag}  {forecast}";
            g.Text($"{letter} {S.Sound[i]}", x + 25, y + 11, 46, 16, hot ? Cream : lanes[i], true);
            if (forecast.Contains(letter))
                g.Fill(x + 9, y + 31, 32, 2, mine.Alert ? Red : lanes[i]);
        }
        g.Rule(left + 11, y + 38, 327);
        bool shield = mine.Protected;
        int wave = Math.Min(mine.Waves.Length, S.Wave + (S.WaveOn ? 0 : 1));
        string status = shield ? Tr("Puits protégé", "Well protected") :
            S.WaveOn ? Tr("En combat", "Under attack") : (English ? $"Wave {wave}/{mine.Waves.Length}" : $"Assaut {wave}/{mine.Waves.Length}");
        string detail = shield ? S.NoGuests ? Tr("Recrutement en pause", "Recruitment paused") : GuardCount :
            S.WaveOn ? Letters(S.Fronts) : S.Wave >= mine.Waves.Length ? Tr("Terminé", "Finished") : Clock(S.NextWave - S.Time);
        bool over = g.Hit(left + 5, y + 41, 339, 39, () => Toggle(shield ? Panel.Well : Panel.Defence));
        if (over)
            hint = shield ? RecruitmentHint() :
                Tr("Défense, bannières et prochain assaut  [F]", "Defenses, rally flags and next wave  [F]");
        Color c = mine.Alert ? Red : shield ? Jade : Gold;
        g.Icon(shield ? "Defence" : "Wave", left + 26, y + 59, 34);
        g.Text(status, left + 46, y + 48, 135, 19, over ? Cream : c, false, true);
        g.Text(detail, left + 259, y + 49, 154, 16, mine.Alert ? Red : Cream, true);
    }
}
