using Buttons = Triforge.Api.Buttons;
using ValboisDungeon.Art;
using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;

namespace ValboisDungeon;

public sealed partial class ValboisDungeonMod
{
    Panel bookParent;
    int bookReturnFocus, bookChoice, bookColumn;

    void OpenBook(Role? enemy = null)
    {
        bookParent = panel;
        bookReturnFocus = focus;
        if (panel == Panel.Info)
        {
            var inspected = mine.Find(inspectId);
            bookChoice = Face(inspected?.Role, inspected?.Id ?? 0);
        }
        if (panel == Panel.War)
        {
            int wave = Math.Clamp(S.Wave - (S.WaveOn ? 1 : 0), 0, mine.Waves.Length - 1);
            bookChoice = Face(enemy ?? mine.Waves[wave].Rangs[0]);
        }
        Toggle(Panel.Bestiary);
        focus = bookChoice;
        if (bookChoice != PhantomFace)
            bookColumn = bookChoice % 4;
    }

    void PickPortrait(int index)
    {
        bookChoice = focus = index;
        if (index != PhantomFace)
            bookColumn = index % 4;
        if (report)
            Log($"portrait {index} {Species(index)?.ToString() ?? "Coop"}");
    }

    void BookInput(Buttons pressed)
    {
        int dx = (pressed & Buttons.Right) != 0 ? 1 : (pressed & Buttons.Left) != 0 ? -1 : 0;
        int dy = (pressed & Buttons.Down) != 0 ? 1 : (pressed & Buttons.Up) != 0 ? -1 : 0;
        if (dy != 0)
        {
            int row = (bookChoice / 4 + dy + 6) % 6;
            PickPortrait(row == 5 ? PhantomFace : bookColumn + 4 * row);
        }
        else if (dx != 0)
            PickPortrait(bookChoice == PhantomFace ? (dx > 0 ? 16 : 19)
                : (bookColumn + dx + 4) % 4 + 4 * (bookChoice / 4));
    }

    string PortraitName(int index) => Species(index) is { } role ? rules.Unités[role].Name : Tr("Poule", "Hen");

    string CardName(int index, float width) => Species(index) switch
    {
        Role.Guard when !English => "Garde",
        Role.Warden when !English => "Gardien",
        Role.Guard when width < 78 => "Guard",
        Role.Phantom => Tr("Fantôme", "Phantom"),
        _ => PortraitName(index)
    };

    // Share the same art, names, stats, recruitment checks and wave plan as
    // the actual mine. Reading the book never creates or selects a unit.
    void BookPanel(Brush g, float x, float y)
    {
        int shown = bookChoice;
        for (int i = 0; i < PhantomFace; i++)
        {
            int index = i;
            float l = x + 24 + i % 4 * 110, t = y + 76 + i / 4 * 94;
            bool hot = g.Hit(l, t, 104, 88, () => PickPortrait(index));
            if (hot)
                shown = i;
            Portrait(g, i, l, t, 104, 88);
            g.Fill(l, t + 66, 104, 22, Shadow * .82f);
            g.Text(CardName(i, 94), l + 52, t + 67, 94, 16, hot ? Gold : Cream, true);
            g.Frame(l, t, 104, 88, hot || i == bookChoice ? Gold : Edge, hot || i == bookChoice ? 2 : 1);
            if (i == bookChoice)
                g.Jewel(l + 2, t + 2, Gold, 4);
        }

        // A single wide slot for the summon. D-pad navigation remembers the
        // column above it when the player steps back into the regular grid.
        bool special = g.Hit(x + 24, y + 548, 434, 74, () => PickPortrait(PhantomFace));
        if (special)
            shown = PhantomFace;
        g.Metal(Plate.Inset, x + 24, y + 548, 434, 74);
        Portrait(g, PhantomFace, x + 27, y + 551, 68, 68);
        g.Text(PortraitName(PhantomFace), x + 110, y + 558, 227, 21, Lilac, false, true);
        g.Text(PhantomPrice, x + 110, y + 589, 332, 17, Cream);
        FlameMeter(g, x + 367, y + 573, 21);
        bool picked = special || bookChoice == PhantomFace;
        g.Frame(x + 24, y + 548, 434, 74, picked ? Gold : Lilac, picked ? 2 : 1);
        Role? role = Species(shown);
        bool army = role is >= Role.Foot and <= Role.Zelda;
        float cx = x + 725;
        g.Fill(x + 476, y + 81, 1, 536, Edge * .6f);
        g.Text(army ? Tr("Armée de la surface", "Army of the surface") :
                role == Role.Phantom ? Tr("Invocation unique", "Unique summon") : Tr("Colonie", "Colony"),
            x + 735, y + 20, 265, 18, army ? Red : role == Role.Phantom ? Lilac : Jade, true);
        g.Text(PortraitName(shown), cx, y + 74, 461, 28, Gold, true, true);
        FramedPortrait(g, shown, cx - 180, y + 115, 352);
        string stats, status;
        if (role is { } unit)
        {
            var d = rules.Unités[unit];
            string ability = d.Dégâts > 0
                ? Tr($"Attaque   {d.Dégâts}     Portée   {d.Portée}", $"Attack   {d.Dégâts}     Range   {d.Portée}")
                : Tr($"Charge   {rules.Portage} rubis", $"Load   {rules.Portage} rupees");
            stats = Tr($"{d.Vie} PV", $"{d.Vie} HP") + "     ·     " + ability;
            if (army)
            {
                string waves = string.Join(", ", mine.Waves.Select((w, i) => (w, i))
                    .Where(a => a.w.Rangs.Contains(unit)).Select(a => a.i + 1));
                status = waves.Length == 0 ? Tr("Absent de cette région", "Absent from this region")
                    : Tr("Assauts dans cette région   ·   ", "Waves in this region   ·   ") + waves;
            }
            else if (unit == Role.Phantom)
                status = Tr("Pouvoirs   ·   ", "Powers   ·   ") + PhantomStatus;
            else if (unit == Role.Miner)
                status = Tr($"Puits   ·   {rules.Lutin} rubis par lutin", $"Well   ·   {rules.Lutin} rupees per imp");
            else if (unit == Role.Courier)
                status = Tr($"Trésorerie   ·   {d.Trésors} cases et deux ouvriers", $"Treasury   ·   {d.Trésors} tiles and two workers");
            else
            {
                string need = mine.Need(unit);
                status = need != "" ? need : S.NoGuests ? Tr("Recrutement en pause", "Recruitment paused")
                    : Tr("Recrutement possible au puits", "Eligible to join at the well");
            }
        }
        else
        {
            stats = Tr($"Un nid   ·   {rules.Surfaces[Room.Coop]} cases de poulailler",
                $"One nest   ·   {rules.Surfaces[Room.Coop]} coop tiles");
            status = Tr($"Éclosion toutes les {rules.Éclosion} secondes", $"Hatches every {rules.Éclosion} seconds");
        }
        g.Text(stats, cx, y + 484, 456, 19, Cream, true);
        g.Rule(cx - 205, y + 517, 410);
        var (first, second) = FieldNote(shown);
        g.Text(first, cx, y + 532, 455, 18, Cream, true);
        g.Text(second, cx, y + 558, 455, 18, Cream, true);
        g.Text(status, cx, y + 596, 458, 18, army ? Gold : Jade, true);
    }

    static (string, string) FieldNote(int index) => Species(index) switch
    {
        Role.Miner when index == 0 => (Tr("Creuse et bâtit les salles de la colonie.", "Digs tunnels and builds rooms."),
            Tr("Marquez un filon à portée des galeries.", "Mark a vein next to an open tunnel.")),
        Role.Miner when index == 1 => (Tr("Un lutin livre les caisses de l'atelier.", "An imp carries crates from the workshop."),
            Tr("Gardez le trajet vers les pièges ouvert.", "Keep a path open to your traps.")),
        Role.Miner => (Tr("Les rubis au sol restent hors de la caisse.", "Loose rupees cannot pay for a room."),
            Tr("Raccourcissez le trajet vers le trésor.", "Build a treasury near your richest veins.")),
        Role.Courier => (Tr("Un lutin devient porteur en agrandissant", "Expanding the treasury promotes one imp."),
            Tr("la trésorerie. Il ramasse les rubis éloignés.", "The courier favors distant piles of rupees.")),
        Role.Scout => (Tr("Patrouille près des accès de la surface.", "Patrols the tunnels near the gates."),
            Tr("Repère les ennemis à dix cases.", "Spots invaders up to ten tiles away.")),
        Role.Sentinel => (Tr("Sa carapace amortit les coups de face.", "Its shell halves damage from the front."),
            Tr("Faites-lui tenir un passage étroit.", "Have it hold a narrow passage.")),
        Role.Pike => (Tr("Sa lance atteint la troisième case.", "A spear reaches three tiles."),
            Tr("Placez une sentinelle devant lui.", "Set a sentinel in front of it.")),
        Role.Guard => (Tr("Se relève une fois avec la moitié de ses PV", "Rises once at half health if a fellow"),
            Tr("si un allié résident est visible à deux cases.", "resident is in sight within two tiles.")),
        Role.Smith => (Tr("Forge les défenses et renforce les murs.", "Crafts defenses and braces walls."),
            Tr("Prévoyez une place libre à l'atelier.", "Keep a workstation free in the workshop.")),
        Role.Mage => (Tr("Étudie les sceaux à la bibliothèque.", "Studies seals in the library."),
            Tr("Laissez-lui de la place pour reculer.", "Leave room to retreat between spells.")),
        Role.Giant => (Tr("Frappe au sol et étourdit ses adversaires.", "A ground slam stuns nearby enemies."),
            Tr("Réservez deux lits et deux nids.", "Plan for two beds and two nests.")),
        Role.Warden => (Tr("Ses coups ralentissent sa cible.", "Each hit slows the target."),
            Tr("Protégez-le des flèches enflammées.", "Shield it from flaming arrows.")),
        Role.Phantom => (Tr("Battez 4 ennemis et invoquez-le sur vos terres.", "Defeat 4 invaders, then summon him on claimed ground."),
            Tr("Il chasse les héros et balaie tous les trois coups.", "He hunts heroes. Every third strike sweeps the area.")),
        Role.Foot => (Tr("Prend le chemin du puits à pied.", "Marches straight for the well."),
            Tr("Canalisez le groupe vers vos pièges.", "Funnel the group toward your traps.")),
        Role.Knight => (Tr("Il a presque deux fois la vie d'un fantassin.", "Has nearly twice the health of a footman."),
            Tr("Couvrez le passage de tirs croisés.", "Cover its route with crossing fire.")),
        Role.Bow => (Tr("Tire à distance, surtout contre les gardiens.", "Arrows deal extra damage to wardens."),
            Tr("Brisez sa ligne de tir avec un coude.", "Break line of sight with a bend.")),
        Role.Sapper => (Tr("Repère les pièges et brise les portes.", "Reveals nearby traps and breaks doors."),
            Tr("Visez-le avant qu'il atteigne le mur.", "Stop it before it reaches your wall.")),
        Role.Flail => (Tr("Son arme atteint la deuxième case.", "Its chain reaches two tiles."),
            Tr("Vos lanciers ont une case d'avance.", "Spearmen outrange it by one tile.")),
        Role.Hero => (Tr("Son bouclier dévie les tirs de face.", "His shield deflects shots from the front."),
            Tr("Contrez après son attaque circulaire.", "Counter just after the spinning strike.")),
        Role.Zelda => (Tr("Sa lame de lumière traverse trois cases.", "Her light blade sweeps three tiles ahead."),
            Tr("Écartez vos troupes, puis ripostez.", "Spread out, then strike after the flash.")),
        _ => (Tr("Chaque poule nourrit un habitant.", "Each hen feeds a resident."),
            Tr("Un nid contient au plus deux rations.", "A nest holds up to two meals."))
    };
}
