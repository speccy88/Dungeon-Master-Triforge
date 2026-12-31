using Microsoft.Xna.Framework;
using Triforge.Api;
using Tool = ValboisDungeon.Core.Tool;
using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;
using Room = ValboisDungeon.Core.Room;
using Unit = ValboisDungeon.Core.Unit;

namespace ValboisDungeon;

public sealed partial class ValboisDungeonMod
{
    const int PortraitColumn = 304;
    bool InspectCoop => Valid(selected) && mine.C[selected].Room == Room.Coop;

    void InfoPanel(Brush g, float x, float y)
    {
        var u = mine.Find(inspectId);
        if (u != null || InspectCoop)
        {
            FramedPortrait(g, Face(u?.Role, u?.Id ?? 0), x + 24, y + 82, 288);
            x += PortraitColumn;
        }
        if (u != null)
        {
            var d = mine.Data(u);
            g.Text(d.Name + "  ·  " + u.Id, x + 27, y + 75, 470, 25, u.Human ? Red : Jade);
            g.Text(Activity(u), x + 27, y + 110, 470, 19);
            g.Text(u.Human ? Tr("Armée de la surface", "Army of the surface") : u.Worker ? (English ? $"Load   {u.Cargo} / {rules.Portage} rupees" : $"Sac   {u.Cargo} / {rules.Portage} rubis") : mine.Condition(u), x + 27, y + 138, 470, 17, Soft);
            void Stat(int i, string title, int amount, int cap, Color color)
            {
                float top = y + 178 + i * 30;
                g.Text(title, x + 27, top, 110, 16, Soft);
                g.Bar(x + 154, top + 6, 248, amount, cap, color, 9);
                g.Text($"{amount} / {cap}", x + 419, top, 87, 16, Cream);
            }
            Stat(0, Tr("Santé", "Health"), u.Hp, d.Vie, Red);
            if (u.Role == Role.Phantom)
            {
                Stat(1, Tr("Temps", "Time left"), (mine.PhantomLeft(u) + Hz - 1) / Hz, Mine.PhantomDuration / Hz, Lilac);
                Stat(2, Tr("Balayage", "Sweep"), u.Combo, 3, Gold);
                g.Text(Tr("Un coup sur trois frappe les ennemis à 2 cases.", "Every third blow hits enemies within two tiles."), x + 27, y + 277, 470, 17, Cream);
                g.Text(Tr("Sa garde dévie les tirs de face.", "His shield deflects frontal shots."), x + 27, y + 301, 470, 17, Gold);
            }
            else if (u.Resident)
            {
                Stat(1, Tr("Faim", "Hunger"), Math.Min(rules.Repas, u.Hunger / Hz), rules.Repas, Gold);
                Stat(2, "Fatigue", Math.Min(100, u.Tired / 10), 100, Blue);
                Stat(3, Tr("Moral", "Morale"), u.Mood, 100, Jade);
                Stat(4, Tr("Expérience", "Experience"), Math.Min(6, u.Xp), 6, Lilac);
                g.Button(x + 239, y + 338, 260, 42, Tr("Renvoyer au puits", "Send back to the well"), () => { mine.Dismiss(u); Back(); }, false, null, u.Leaving);
            }
            else
            {
                g.Text(u.Worker ? (English ? $"No wages due · Gems carried   {u.Bag.Count}" : $"Ouvrier sans paie à verser · {u.Bag.Count} pierre(s) portée(s)") : (English ? $"Attack   {d.Dégâts}     Range   {d.Portée}     Cooldown   {d.Délai / 10f:0.0} s" : $"Attaque   {d.Dégâts}     Portée   {d.Portée}     Délai   {d.Délai / 10f:0.0} s"), x + 27, y + 226, 477, 18);
                if (u.Role == Role.Zelda)
                    g.Text(Tr("Lame de lumière sur 3 cases. Frappez après l'éclair.", "Light blade hits 3 tiles. Counter after the flash."), x + 27, y + 265, 474, 17, Gold);
                if (u.Role == Role.Hero)
                    g.Text(Tr("Après sa frappe circulaire, il devient vulnérable.", "Vulnerable after a spin attack."), x + 27, y + 265, 474, 17, Gold);
            }
            g.Button(x + 26, y + 338, 191, 42, Tr("Localiser", "Locate"), () => { Focus(u.Pos); Back(); });
            return;
        }
        if (!Valid(selected))
            return;
        int q = selected;
        var c = mine.C[q];
        g.Text(TileName(q), x + 26, y + 76, 467, 25, Gold);
        g.Text((English ? $"Tile {X(q)}, {Y(q)}    ·    " : $"Case {X(q)}, {Y(q)}    ·    ") + (mine.Linked[q] ? Tr("Reliée au puits", "Connected to well") : c.Hard ? Tr("Infranchissable", "Impassable") : Tr("Accès bloqué", "Path blocked")), x + 27, y + 115, 465, 17, Soft);
        if (c.Room != Room.None)
        {
            var group = mine.Group[q];
            g.Text((English ? $"{group.Tiles.Count} tiles  ·  Stations   {group.Stations.Count}  ·  Tiles per station   {rules.Surfaces[c.Room]}" : $"{group.Tiles.Count} cases  ·  {group.Stations.Count} station(s)  ·  {rules.Surfaces[c.Room]} case(s) par station"), x + 26, y + 162, 469, 19);
            string why = c.Room switch
            {
                Room.Coop => group.Connected ? Tr("Un nid produit deux rations au maximum.", "Each nest holds up to two meals.") : Tr("Accès au nid bloqué", "Nest unreachable"),
                Room.Treasury => (English ? $"Stored   {S.Gold} / {mine.Capacity}      Reserved   {S.Reserved}" : $"Stock   {S.Gold} / {mine.Capacity}      Réservé   {S.Reserved}"),
                Room.Dorm => (English ? $"Free beds   {mine.FreeBeds}. A giant needs two beds." : $"{mine.FreeBeds} lits libres. Un colosse réserve deux lits."),
                Room.Forge => S.People.Any(a => a.Role == Role.Smith) ? Tr("Les caisses doivent être livrées par un lutin.", "An imp must deliver each crate.") : Tr("Atelier sans artisan", "No smith in the workshop"),
                Room.Archive => mine.SlowSeal ? Tr("Le sceau est disponible.", "Slowing seal available.") : Tr("Un arcaniste doit rejoindre le pupitre.", "An arcanist must reach the desk."),
                _ => English ? $"A {rules.Séance}-second session costs {rules.Frais} rupees." : $"Une séance dure {rules.Séance} s et coûte {rules.Frais} rubis."
            };
            g.Text(why, x + 26, y + 209, 471, 18, Jade);
            if (group.Stations.Count == 0)
                g.Text(Tr("Reliez plus de cases par un côté.", "Connect more tiles along an edge."), x + 26, y + 250, 476, 17, Red);
            g.Button(x + 26, y + 328, 218, 44, Tr("Agrandir", "Expand"), () => Choose((Tool)c.Room));
        }
        else if (c.Device != Device.None)
        {
            var d = rules.Dispositifs[c.Device];
            g.Text($"Structure   {c.Hp} / {d.Vie}", x + 27, y + 158, 466, 19);
            g.Bar(x + 27, y + 197, 465, c.Hp, d.Vie, Jade);
            if (c.Device == Device.Wall)
                g.Text(c.Braced ? Tr("Mur étayé · 25 % de dégâts en moins", "Braced wall · 25% less damage") : Tr("Un artisan libre peut renforcer ce mur.", "An idle smith can reinforce this wall."), x + 27, y + 224, 466, 18, Gold);
            if (c.Device == Device.Door)
                g.Button(x + 26, y + 263, 284, 44, c.Locked ? Tr("Déverrouiller", "Unlock") : Tr("Verrouiller", "Lock"), () => mine.ToggleDoor(q), c.Locked);
            else if (d.Charges > 0)
            {
                g.Text((English ? $"Charges   {c.Ammo} / {mine.Charges(c.Device)}     Range   {d.Portée}     Cooldown   {d.Délai / 10f:0.0} s" : $"Charges   {c.Ammo} / {mine.Charges(c.Device)}     Portée   {d.Portée}     Recharge   {d.Délai / 10f:0.0} s"), x + 26, y + 222, 472, 17);
                g.Text(c.Ammo == 0 ? Tr("Désarmé · artisan requis", "Disarmed · Smith needed") : c.ReadyAt > S.Time ? Tr("En recharge", "Recharging") : Tr("Prêt", "Ready"), x + 26, y + 258, 465, 18, Gold);
                if (c.Device == Device.Turret)
                    g.Button(x + 26, y + 328, 218, 44, Tr("Tourner · ", "Rotate · ") + Direction(c.Facing), Rotate);
            }
        }
        else
        {
            g.Text(mine.Check(q, Tool.Dig).Text, x + 26, y + 168, 473, 20, Jade);
            g.Text(c.Job is { } j ? $"{Label(j.What)} · " + (j.Owner > 0 ? (English ? $"worker #{j.Owner}" : $"occupant {j.Owner}") : Tr("en attente de passage", "waiting for access")) :
                c.Land == Ground.Ore ? Tr("Les lutins doivent apporter les rubis au trésor.", "Imps must carry the rupees to the treasury.") : Tr("Utilisez les outils au bas de la vue.", "Use the tools along the bottom."), x + 26, y + 211, 470, 17, Soft);
            if (mine.Check(q, Tool.Dig).Ok)
                g.Button(x + 26, y + 328, 218, 44, Tr("Marquer", "Mark"), () => { mine.OrderAt(q, Tool.Dig); Back(); });
            if (c.Job != null)
                g.Button(x + 26, y + 328, 218, 44, Tr("Annuler le travail", "Cancel job"), () => { mine.Cancel(q); Back(); });
        }
        if (c.Room != Room.None || c.Device != Device.None)
            g.Button(x + 285, y + 328, 212, 44, Tr("Vendre la case", "Sell tile"), () => { var r = mine.OrderAt(q, Tool.Sell); if (!r.Ok) Says(r.Text); Back(); });
    }
    void HelpPanel(Brush g, float x, float y)
    {
        g.Button(x + 344, y + 15, 197, 34, Tr("Plans de départ", "Starter plans"), () => Toggle(Panel.Plans), false, "Build");
        g.Button(x + 551, y + 15, 145, 34, Tr("English", "Français"), ChangeLanguage);
        g.Text(S.Realm.Name() + "    ·    " + S.Realm.Trait(), x + 26, y + 78, 763, 19, Jade);
        string[] left = [Tr("1   Creusez les 4 filons au nord-est du puits.", "1   Dig the four veins northeast of the well."),Tr("2   À gauche du puits, tracez un dortoir de 4 × 3.", "2   Plan a 4 × 3 dormitory left of the well."),Tr("3   À droite, posez un poulailler de 4 × 2.", "3   Place a 4 × 2 coop on the right."),Tr("4   Ajoutez 2 × 2 cases d'entraînement.", "4   Add a 2 × 2 training yard."),
            Tr("Le puits attend 3 défenseurs.", "Wave one waits for 3 defenders."),Tr("Vous aurez au moins 45 s de préavis.", "You get at least 45 seconds of warning."),Tr("La plus bruyante attire le prochain assaut.", "The loudest tunnel draws the next wave."),Tr("Deux bannières permettent de répartir la garde.", "Use two banners to divide the guard.")];
        if (S.Realm.Dark())
        {
            left[0] = Tr("1   Cherchez les filons dans Plans de départ.", "1   Find shifted veins in Starter plans.");
            left[1] = Tr("2   Vérifiez les salles héritées du miroir.", "2   Check which rooms crossed the mirror.");
            left[2] = Tr("3   Recrutez au puits avec W.", "3   Recruit a fresh guard at the well [W].");
            left[3] = Tr("4   Bâtissez de nouveaux pièges.", "4   Set new traps on the old approaches.");
        }
        for (int i = 0; i < left.Length; i++)
            g.Text(left[i], x + 27, y + 126 + i * 32 + (i > 3 ? 12 : 0), 376, 17, i < 4 ? Cream : Soft);
        string[] right = [(English ? $"{Binding(Buttons.A)}     Hold to select tiles" : $"{Binding(Buttons.A)}     Tracer en maintenant"),(English ? $"{Binding(Buttons.B)}     Cancel or close" : $"{Binding(Buttons.B)}     Annuler ou fermer"),
            (English ? $"{Binding(Buttons.L)} and {Binding(Buttons.R)}     Cycle tools" : $"{Binding(Buttons.L)} et {Binding(Buttons.R)}     Outil précédent ou suivant"),
            (English ? $"{Binding(Buttons.X)}     Recruits and residents" : $"{Binding(Buttons.X)}     Arrivées et habitants"),(English ? $"{Binding(Buttons.Y)}     Actions or rotate turret" : $"{Binding(Buttons.Y)}     Actions ou tourner une statue"),
            (English ? $"{Binding(Buttons.Start)}     Tactical pause" : $"{Binding(Buttons.Start)}     Pause tactique"),(English ? $"{Binding(Buttons.Select)} / T     Speed ×0.5 / ×1 / ×2" : $"{Binding(Buttons.Select)} / T     Vitesse ×0,5 / ×1 / ×2"),
            (English ? $"Zoom   {KeyText("rapprocher")} and {KeyText("eloigner")}" : $"Zoom   {KeyText("rapprocher")} et {KeyText("eloigner")}"),Tr("Flèches ou croix     Déplacer le curseur", "Arrow keys or D-pad     Move cursor")];
        for (int i = 0; i < right.Length; i++)
            g.Text(right[i], x + 433, y + 126 + i * 32, 350, 17);
        g.Text(Tr("Molette pour zoomer. Clic droit pour annuler, ou maintenez et glissez pour déplacer la vue.", "Scroll to zoom. Right-click to cancel or hold and drag to move the camera."), x + 29, y + 426, 753, 16, Gold);
        g.Button(x + 26, y + 475, 240, 43, Tr("Enregistrer maintenant", "Save now"), () => { Save(); Back(); Says(Tr("Partie sauvegardée", "Game saved")); });
        g.Button(x + 283, y + 475, 238, 43, Tr("Recommencer", "Restart"), () => Toggle(Panel.Confirm));
        g.Button(x + 539, y + 475, 250, 43, Tr("Carte du monde [9]", "World map [9]"), () => Toggle(Panel.Realms), false, "Maps");
    }
    void ResultPanel(Brush g)
    {
        bool won = S.End == Result.Won;
        float x = g.W / 2 - 275, y = g.H / 2 - 230;
        g.Box(x, y, 550, 460, true);
        if (won)
            Medallion(g.P, g.R(x + 237, y + 15, 76, 76));
        else
            g.Icon("Wave", x + 275, y + 53, 77);
        g.Text(won ? Tr("Victoire", "Victory") : Tr("Défaite", "Defeat"), x + 275, y + 95, 477, 43, won ? Gold : Red, true, true);
        g.Text(won ? Tr("La surface est vaincue. Le puits tient toujours.", "The invaders have fallen. Your well still stands.") : Tr("La margelle a cédé sous les coups de la surface.", "The invaders shattered your well."), x + 275, y + 156, 496, 18, Cream, true);
        g.Rule(x + 27, y + 203, 496);
        string[] labels = [Tr("Temps de siège", "Siege time"), Tr("Rubis extraits / déposés", "Rupees mined / deposited"), Tr("Pertes de la colonie / de la surface", "Losses · Colony / Surface"), Tr("Dégâts subis par le puits", "Damage to the well")];
        string[] values = [Clock(S.Time), $"{S.Extracted} / {S.Deposited}", $"{S.FriendlyLost} / {S.HumanLost}", S.Hit.ToString()];
        for (int i = 0; i < 4; i++)
        {
            g.Text(labels[i], x + 38, y + 214 + i * 30, 335, 18, Soft);
            g.Text(values[i], x + 431, y + 213 + i * 30, 140, 19, Jade, true);
        }
        if (won && S.Realm.OnRoute())
        {
            string reflection = S.Realm.Dark() ?
                Tr("Sceau obtenu   ·   +5 PV aux prochains puits", "Seal claimed   ·   +5 HP for future wells") :
                Tr("Miroir magique   ·   ", "Magic Mirror   ·   ") + S.Realm.Opposite().Name();
            if (S.Realm.Dark())
                g.Text(reflection, x + 275, y + 356, 492, 17, Jade, true);
            else
            {
                var key = commands["miroir"].KeyboardText;
                if (!string.IsNullOrWhiteSpace(key)) reflection += $"  [{key}]";
                g.Button(x + 28, y + 345, 495, 36, reflection, ShowMirror, false, "Mirror");
            }
        }
        if (mine.CanRecover)
        {
            g.Text(Tr("Gardez vos salles et vos rubis. Le recrutement reprend.", "Keep your rooms and rupees. Recruitment resumes."), x + 275, y + 356, 492, 16, Jade, true);
            g.Button(x + 28, y + 387, 161, 48, Tr("Rétablir le puits", "Recover mine"), () =>
            {
                if (!mine.RecoverMine())
                    return;
                paused = false;
                SetSpeed(1);
                Choose(Tool.Dig);
                Focus(Centre);
                Save();
            }, true);
            g.Button(x + 198, y + 387, 109, 48, Tr("Rejouer", "Restart"), () => { Open(true); Save(); });
        }
        else
            g.Button(x + 28, y + 387, 278, 48, Tr("Rejouer la même carte", "Play again"), () => { Open(true); Save(); });
        g.Button(x + 317, y + 387, 206, 48, won && S.Realm.OnRoute() ? Tr("Continuer", "Continue") : Tr("Carte du monde", "World map"), () => Toggle(Panel.Realms), false, "Maps");
        if (won)
            for (int i = 0; i < 3; i++)
                g.Jewel(x + 243 + i * 32, y + 191, i < Stars ? Gold : Edge, 6);
    }
    void DebugPanel(Brush g)
    {
        g.Box(12, g.H - 278, 365, 113);
        g.Text((English ? $"{S.People.Count} actors    {cost:F3} ms / tick    {S.Time}" : $"{S.People.Count} acteurs    {cost:F3} ms / pas    {S.Time}"), 26, g.H - 265, 332, 16, Gold);
        g.Text((English ? $"{mine.WorkSites.Count} jobs   {mine.Linked.Count(b => b)} reachable" : $"{mine.WorkSites.Count} chantiers   {mine.Linked.Count(b => b)} accessibles"), 26, g.H - 241, 325, 16);
        if (Valid(cursor))
            g.Text($"{TileName(cursor)}   [{X(cursor)}, {Y(cursor)}]   " + (mine.AtCell[cursor] is { } a ? Activity(a) : ""), 26, g.H - 218, 325, 16, Jade);
        g.Text(Tr("J   Galerie     G   Masquer", "J   Gallery     G   Hide"), 26, g.H - 195, 335, 16, Soft);
        foreach (var a in S.People)
            g.P.TextCentered(Activity(a), playArea.X + view.ScreenX(a.Pos), playArea.Y + view.ScreenY(a.Pos) - 26 * view.Zoom, Color.White, Triforge.Presentation.Ui.UiTextSize.Small);
    }
    void Gallery(Brush g)
    {
        float x = g.W / 2 - 496, y = g.H / 2 - 298;
        g.Box(x, y, 992, 596, true);
        g.Text(Tr("Galerie de contrôle", "Debug gallery"), x + 24, y + 14, 572, 28, Gold, false, true);
        int i = 0;
        foreach (var (name, frames) in recipes.Poses)
        {
            float px = x + 100 + i % 5 * 198, py = y + 104 + i / 5 * 93;
            g.Sprite(frames[(galleryClock / 12) % frames.Length], px, py, 66);
            g.Text(name, px, py + 34, 178, 15, Cream, true);
            i++;
        }
        int k = 0;
        foreach (var name in new[] { "Earth", "Stone", "Passage", "Claimed", "Treasury", "Dorm", "Coop", "Yard", "Forge", "Archive" })
        {
            float px = x + 63 + k++ * 96;
            g.Sprite(recipes[name], px, y + 501, 68);
            g.Text(name, px, y + 539, 90, 14, Soft, true);
        }
        g.Text(Tr("J pour revenir   ·   ", "J to return   ·   ") + recipes.Missing.Count + " substitutions", x + 585, y + 18, 382, 16, Jade, true);
        g.Button(x + 812, y + 14, 154, 37, Tr("Retour", "Back"), Back);
    }
}
