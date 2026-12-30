using Microsoft.Xna.Framework;
using Triforge.Api;
using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;
using Room = ValboisDungeon.Core.Room;
using Unit = ValboisDungeon.Core.Unit;

namespace ValboisDungeon;

public sealed partial class ValboisDungeonMod
{
    void InfoPanel(Brush g, float x, float y)
    {
        var u = mine.Find(inspectId);
        if (u != null)
        {
            var d = mine.Data(u);
            g.Sprite(recipes.Frame(u.Role.ToString(), S.Time / 4), x + 61, y + 113, 74);
            g.Text(d.Nom + "  ·  " + u.Id, x + 111, y + 75, 383, 23, u.Human ? Red : Jade);
            g.Text(Activity(u), x + 111, y + 110, 374, 19);
            g.Text(u.Human ? "Armée de la surface" : u.Worker ? $"Sac   {u.Cargo} / {rules.Portage} rubis" : mine.Condition(u), x + 111, y + 138, 384, 17, Soft);
            void Stat(int i, string title, int amount, int cap, Color color)
            {
                float top = y + 178 + i * 30;
                g.Text(title, x + 27, top, 110, 16, Soft);
                g.Bar(x + 154, top + 6, 248, amount, cap, color, 9);
                g.Text($"{amount} / {cap}", x + 419, top, 87, 16, Cream);
            }
            Stat(0, "Santé", u.Hp, d.Vie, Red);
            if (u.Resident)
            {
                Stat(1, "Faim", Math.Min(rules.Repas, u.Hunger / Hz), rules.Repas, Gold);
                Stat(2, "Fatigue", Math.Min(100, u.Tired / 10), 100, Blue);
                Stat(3, "Moral", u.Mood, 100, Jade);
                Stat(4, "Expérience", Math.Min(6, u.Xp), 6, Lilac);
                g.Button(x + 239, y + 338, 260, 42, "Renvoyer au puits", () => { mine.Dismiss(u); Back(); }, false, null, u.Leaving);
            }
            else
            {
                g.Text(u.Worker ? $"Ouvrier sans paie à verser · {u.Bag.Count} pierre(s) portée(s)" : $"Attaque   {d.Dégâts}     Portée   {d.Portée}     Délai   {d.Délai / 10f:0.0} s", x + 27, y + 226, 477, 18);
                if (u.Role == Role.Hero)
                    g.Text("Après sa frappe circulaire, il devient vulnérable.", x + 27, y + 265, 474, 17, Gold);
            }
            g.Button(x + 26, y + 338, 191, 42, "Localiser", () => { Focus(u.Pos); Back(); });
            return;
        }
        if (!Valid(selected))
            return;
        int q = selected;
        var c = mine.C[q];
        g.Text(TileName(q), x + 26, y + 76, 467, 25, Gold);
        g.Text($"Case {X(q)}, {Y(q)}    ·    " + (mine.Linked[q] ? "Reliée au puits" : c.Hard ? "Infranchissable" : "Accès bloqué"), x + 27, y + 115, 465, 17, Soft);
        if (c.Room != Room.None)
        {
            var group = mine.Group[q];
            g.Text($"{group.Tiles.Count} cases  ·  {group.Stations.Count} station(s)  ·  {rules.Surfaces[c.Room]} case(s) par station", x + 26, y + 162, 469, 19);
            string why = c.Room switch
            {
                Room.Coop => group.Connected ? "Un nid produit deux rations au maximum." : "Accès au nid bloqué",
                Room.Treasury => $"Stock   {S.Gold} / {mine.Capacity}      Réservé   {S.Reserved}",
                Room.Dorm => $"{mine.FreeBeds} lits libres. Un colosse réserve deux lits.",
                Room.Forge => S.People.Any(a => a.Role == Role.Smith) ? "Les caisses doivent être livrées par un lutin." : "Atelier sans artisan",
                Room.Archive => mine.SlowSeal ? "Le sceau est disponible." : "Un arcaniste doit rejoindre le pupitre.",
                _ => "Une séance dure 20 s et coûte 3 rubis."
            };
            g.Text(why, x + 26, y + 209, 471, 18, Jade);
            if (group.Stations.Count == 0)
                g.Text("Reliez plus de cases par un côté.", x + 26, y + 250, 476, 17, Red);
            g.Button(x + 26, y + 328, 218, 44, "Agrandir", () => Choose((Tool)c.Room));
        }
        else if (c.Device != Device.None)
        {
            var d = rules.Dispositifs[c.Device];
            g.Text($"Structure   {c.Hp} / {d.Vie}", x + 27, y + 158, 466, 19);
            g.Bar(x + 27, y + 197, 465, c.Hp, d.Vie, Jade);
            if (c.Device == Device.Wall)
                g.Text(c.Braced ? "Mur étayé · 25 % de dégâts en moins" : "Un artisan libre peut renforcer ce mur.", x + 27, y + 224, 466, 18, Gold);
            if (c.Device == Device.Door)
                g.Button(x + 26, y + 263, 284, 44, c.Locked ? "Déverrouiller" : "Verrouiller", () => mine.ToggleDoor(q), c.Locked);
            else if (d.Charges > 0)
            {
                g.Text($"Charges   {c.Ammo} / {d.Charges}     Portée   {d.Portée}     Recharge   {d.Délai / 10f:0.0} s", x + 26, y + 222, 472, 17);
                g.Text(c.Ammo == 0 ? "Désarmé · artisan requis" : c.ReadyAt > S.Time ? "En recharge" : "Prêt", x + 26, y + 258, 465, 18, Gold);
                if (c.Device == Device.Turret)
                    g.Button(x + 26, y + 328, 218, 44, "Tourner · " + Direction(c.Facing), Rotate);
            }
        }
        else
        {
            g.Text(mine.Check(q, Tool.Dig).Text, x + 26, y + 168, 473, 20, Jade);
            g.Text(c.Job is { } j ? $"{Label(j.What)} · " + (j.Owner > 0 ? $"occupant {j.Owner}" : "en attente de passage") :
                c.Land == Ground.Ore ? "Les lutins doivent apporter les rubis au trésor." : "Utilisez les outils au bas de la vue.", x + 26, y + 211, 470, 17, Soft);
            if (mine.Check(q, Tool.Dig).Ok)
                g.Button(x + 26, y + 328, 218, 44, "Marquer", () => { mine.OrderAt(q, Tool.Dig); Back(); });
            if (c.Job != null)
                g.Button(x + 26, y + 328, 218, 44, "Annuler le travail", () => { mine.Cancel(q); Back(); });
        }
        if (c.Room != Room.None || c.Device != Device.None)
            g.Button(x + 285, y + 328, 212, 44, "Vendre la case", () => { var r = mine.OrderAt(q, Tool.Sell); if (!r.Ok) Says(r.Text); Back(); });
    }
    void HelpPanel(Brush g, float x, float y)
    {
        g.Text("Défendez les 300 points du puits. Éliminez le champion et toute son escorte.", x + 26, y + 78, 763, 19, Jade);
        string[] left = ["1   Creusez le filon à droite de l'escalier.","2   À gauche du puits, tracez un dortoir de 4 × 3.","3   À droite, posez un poulailler de 4 × 2.","4   Ajoutez 2 × 2 cases d'entraînement.",
            "Un filon riche ajoute deux points de bruit.","Les traits désignent sa galerie.  1 A, 2 B, 3 C.","La plus bruyante attire le prochain assaut.","Deux bannières permettent de répartir la garde."];
        for (int i = 0; i < left.Length; i++)
            g.Text(left[i], x + 27, y + 126 + i * 32 + (i > 3 ? 12 : 0), 376, 17, i < 4 ? Cream : Soft);
        string[] right = [$"{Binding(Buttons.A)}     Tracer en maintenant",$"{Binding(Buttons.B)}     Annuler ou fermer",
            $"{Binding(Buttons.L)} et {Binding(Buttons.R)}     Outil précédent ou suivant",
            $"{Binding(Buttons.X)}     Arrivées et habitants",$"{Binding(Buttons.Y)}     Actions ou tourner une statue",
            $"{Binding(Buttons.Start)}     Pause tactique",$"{Binding(Buttons.Select)}     Vitesse ×1 ou ×2",
            $"Zoom   {KeyText("rapprocher")} et {KeyText("eloigner")}","Flèches ou croix     Déplacer le curseur"];
        for (int i = 0; i < right.Length; i++)
            g.Text(right[i], x + 433, y + 126 + i * 32, 350, 17);
        g.Text("Molette pour zoomer. Clic droit pour annuler, ou maintenez et glissez pour déplacer la vue.", x + 29, y + 426, 753, 16, Gold);
        g.Button(x + 26, y + 475, 240, 43, "Enregistrer maintenant", () => { Save(); Back(); Says("Partie sauvegardée"); });
        g.Button(x + 283, y + 475, 238, 43, "Recommencer", () => Toggle(Panel.Confirm));
        g.Button(x + 539, y + 475, 250, 43, "Recentrer le puits", () => { Focus(Centre); Back(); });
    }
    void ResultPanel(Brush g)
    {
        bool won = S.End == Result.Won;
        float x = g.W / 2 - 275, y = g.H / 2 - 230;
        g.Box(x, y, 550, 460, true);
        g.Icon(won ? "Well" : "Wave", x + 275, y + 53, 77);
        g.Text(won ? "Victoire" : "Défaite", x + 275, y + 95, 477, 43, won ? Gold : Red, true, true);
        g.Text(won ? "Le champion est tombé. La colonie tient le puits." : "La margelle a cédé sous les coups de la surface.", x + 275, y + 156, 496, 18, Cream, true);
        g.Rule(x + 27, y + 203, 496);
        string[] labels = ["Temps de siège", "Rubis extraits / déposés", "Pertes de la colonie / de la surface", "Dégâts subis par le puits"];
        string[] values = [Clock(S.Time), $"{S.Extracted} / {S.Deposited}", $"{S.FriendlyLost} / {S.HumanLost}", S.Hit.ToString()];
        for (int i = 0; i < 4; i++)
        {
            g.Text(labels[i], x + 38, y + 221 + i * 35, 335, 18, Soft);
            g.Text(values[i], x + 431, y + 220 + i * 35, 140, 19, Jade, true);
        }
        g.Button(x + 110, y + 387, 330, 48, "Rejouer la même carte", () => { Open(true); Save(); }, true);
    }
    void DebugPanel(Brush g)
    {
        g.Box(12, g.H - 218, 365, 113);
        g.Text($"{S.People.Count} acteurs    {cost:F3} ms / pas    {S.Time}", 26, g.H - 205, 332, 16, Gold);
        g.Text($"{mine.WorkSites.Count} chantiers   {mine.Linked.Count(b => b)} accessibles", 26, g.H - 181, 325, 16);
        if (Valid(cursor))
            g.Text($"{TileName(cursor)}   [{X(cursor)}, {Y(cursor)}]   " + (mine.AtCell[cursor] is { } a ? Activity(a) : ""), 26, g.H - 158, 325, 16, Jade);
        g.Text("J   Galerie     G   Masquer", 26, g.H - 135, 335, 16, Soft);
        foreach (var a in S.People)
            g.P.TextCentered(Activity(a), view.ScreenX(a.Pos), view.ScreenY(a.Pos) - 26 * view.Zoom, Color.White, Triforge.Presentation.Ui.UiTextSize.Small);
    }
    void Gallery(Brush g)
    {
        float x = g.W / 2 - 496, y = g.H / 2 - 298;
        g.Box(x, y, 992, 596, true);
        g.Text("Galerie de contrôle", x + 24, y + 14, 572, 28, Gold, false, true);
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
        g.Text("J pour revenir   ·   " + recipes.Missing.Count + " substitutions", x + 585, y + 18, 382, 16, Jade, true);
        g.Button(x + 812, y + 14, 154, 37, "Retour", Back);
    }
}
