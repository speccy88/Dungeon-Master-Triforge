using Triforge.Api;
using Microsoft.Xna.Framework;
using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;
using Room = ValboisDungeon.Core.Room;
using Act = ValboisDungeon.Core.Act;
using Unit = ValboisDungeon.Core.Unit;

namespace ValboisDungeon;

public sealed partial class ValboisDungeonMod
{
    int listOffset, inspectId;
    string TileName(int p)
    {
        var t = mine.C[p];
        if (t.Room != Room.None)
            return Label((Tool)t.Room);
        if (t.Device != Device.None)
            return Label((Tool)((int)t.Device + (int)Tool.Wall - 1));
        if (S.Gates.Contains(p))
            return "Galerie " + Lane(Array.IndexOf(S.Gates, p));
        if (t.Gems?.Count > 0)
            return t.Gems.Sum() + " rubis au sol";
        return t.Land switch
        {
            Ground.Well => "Puits de Valbois",
            Ground.Soil => "Terre meuble",
            Ground.Ore => t.Vein >= 0 ? "Filon riche" : "Filon ordinaire",
            Ground.Stone => "Roc indestructible",
            _ => t.Owned ? "Sol revendiqué" : "Passage libre"
        };
    }
    static string Activity(Unit a) => a.Act switch
    {
        Act.Dig => "Excavation",
        Act.Claim => "Revendication",
        Act.Build => a.Service >= 0 ? "Entretien" : "Construction",
        Act.Deposit => $"Transport · {a.Cargo} rubis",
        Act.Collect => "Ramassage",
        Act.Emerge => "Remonte du puits",
        Act.Eat => "Repas",
        Act.Sleep => "Repos",
        Act.Home => "Vers son lit",
        Act.Train => "Entraînement",
        Act.Craft => "Fabrication",
        Act.Fetch => "Vers une caisse",
        Act.Deliver => "Livraison",
        Act.Study => "Recherche",
        Act.Patrol => "Patrouille",
        Act.Defend => "En position",
        Act.Attack => "Combat",
        Act.Breach => "Brèche",
        Act.Flee => "À l'abri",
        Act.Retreat => "Repli",
        Act.Return => "Départ",
        Act.Windup => "Frappe imminente",
        Act.Walk => "En marche",
        _ => "Disponible"
    };
    string Binding(Buttons b) => $"{Game.Controls.Keyboard(b)?.Name ?? "-"} / {Game.Controls.Controller(b)?.Name ?? "-"}";
    void Modal(Brush g)
    {
        float w = panel switch
        {
            Panel.Well => 830,
            Panel.Defence => 726,
            Panel.Help => 816,
            Panel.Info => 530,
            Panel.Confirm => 505,
            _ => 604
        },
            h = panel switch
            {
                Panel.Well => 582,
                Panel.Defence => 544,
                Panel.Help => 578,
                Panel.Info => 433,
                Panel.Confirm => 236,
                _ => 505
            };
        float x = (g.W - w) / 2, y = (g.H - h) / 2;
        g.Box(x, y, w, h, true);
        string caption = panel switch
        {
            Panel.Rooms => "Aménager une salle",
            Panel.Well => "Le puits de Valbois",
            Panel.Defence => "Défendre les galeries",
            Panel.Info => "Inspection",
            Panel.Confirm => "Recommencer la partie",
            Panel.Shortcuts => "Commandes de la mine",
            _ => "Dungeon Master"
        };
        g.Text(caption, x + 25, y + 14, w - 140, 30, Gold, false, true);
        g.Rule(x + 18, y + 60, w - 36);
        switch (panel)
        {
            case Panel.Rooms:
                RoomsPanel(g, x, y);
                break;
            case Panel.Shortcuts:
                Shortcuts(g, x, y);
                break;
            case Panel.Defence:
                DefencePanel(g, x, y);
                break;
            case Panel.Well:
                WellPanel(g, x, y);
                break;
            case Panel.Info:
                InfoPanel(g, x, y);
                break;
            case Panel.Help:
                HelpPanel(g, x, y);
                break;
            case Panel.Confirm:
                g.Text("La colonie actuelle sera remplacée dans cet emplacement.", x + 24, y + 81, w - 48, 18);
                g.Text("La carte et les conditions de départ restent identiques.", x + 24, y + 113, w - 48, 17, Soft);
                g.Button(x + 24, y + 161, 204, 43, "Garder la colonie", Back);
                g.Button(x + 247, y + 161, 232, 43, "Recommencer", () => { Open(true); Save(); });
                break;
        }
        g.Button(x + w - 103, y + 15, 84, 34, "Fermer", Back);
        if (panel != Panel.Confirm)
            g.Text($"Choisir   {Binding(Buttons.A)}      Fermer   {Binding(Buttons.B)}      •      {(paused ? "En pause" : "Le temps passe")}", x + w / 2, y + h - 36, w - 45, 16, Soft, true);
    }
    void Shortcuts(Brush g, float x, float y)
    {
        g.Text("Utilisez la croix pour choisir une action.", x + 26, y + 78, 550, 19, Soft);
        void Entry(int i, string name, string icon, Action command)
        {
            g.Button(x + 25 + (i % 2) * 281, y + 124 + i / 2 * 61, 273, 49, name, command, false, icon);
        }
        Entry(0, "Zoom avant", null, () => { Zoom(1); Back(); });
        Entry(1, "Zoom arrière", null, () => { Zoom(-1); Back(); });
        Entry(2, "Salles", "Build", () => Toggle(Panel.Rooms));
        Entry(3, "Défense", "Defence", () => Toggle(Panel.Defence));
        Entry(4, "Recentrer", "Well", () => { Focus(Centre); Back(); });
        Entry(5, "Inspecter", "Inspect", () => Choose(Tool.Inspect));
        Entry(6, "Rallier", "Rally", () => Choose(Tool.Rally));
        Entry(7, "Creuser", "Dig", () => Choose(Tool.Dig));
        Entry(8, "Guide et partie", null, () => Toggle(Panel.Help));
        Entry(9, "Enregistrer", null, () => { Save(); Back(); Says("Partie sauvegardée"); });
        g.Text("Sur une statue, la même touche oriente le tir.", x + 25, y + 431, 546, 16, Gold);
    }
    void RoomsPanel(Brush g, float x, float y)
    {
        string[] info = ["100 rubis de capacité par case","1 lit pour 2 cases voisines","1 nid pour 4 cases · 1 poule en 20 s",
            "1 cible pour 4 cases · 3 rubis par séance","4 cases · fabriquer des dispositifs","4 cases · détection et sceau de lenteur"];
        g.Text("Tracez un rectangle sur le sol revendiqué. Prix par case.", x + 23, y + 72, 557, 18, Soft);
        for (int i = 0; i < 6; i++)
        {
            var t = (Tool)(i + 1);
            float top = y + 110 + 56 * i;
            bool hot = g.Hit(x + 20, top, 564, 50, () => Choose(t));
            g.Fill(x + 20, top, 564, 50, hot ? Sea : PanelLight);
            if (hot)
                g.Frame(x + 20, top, 564, 50, Jade);
            g.Icon(t.ToString(), x + 48, top + 24, 45);
            g.Text(Label(t), x + 82, top + 3, 295, 19, hot ? Jade : Cream);
            g.Text(info[i], x + 82, top + 26, 386, 16, Soft);
            g.Text($"{mine.Cost(t)} rubis", x + 469, top + 14, 104, 19, Gold);
        }
    }
    void DefencePanel(Brush g, float x, float y)
    {
        var kinds = new[] { Tool.Wall, Tool.Door, Tool.Spikes, Tool.Turret, Tool.Seal, Tool.Fix };
        string[] info = ["Bloque les deux camps", "Passage allié · verrou manuel", "Contact · 3 charges", "Tir droit · portée 6 · O pivote", "Lenteur · recherche requise", "Puits +40 ou ouvrage intact"];
        bool forge = mine.Count(Room.Forge) > 0, smith = S.People.Any(u => u.Role == Role.Smith && !u.Leaving);
        g.Text(!forge ? "Atelier requis pour les livraisons. Seuls les murs sont disponibles." : !smith ? "Atelier sans artisan · favorisez ce métier au puits." : "Un artisan prépare la caisse. Un lutin livre et arme le dispositif.", x + 23, y + 72, 674, 17, forge && smith ? Jade : Gold);
        for (int i = 0; i < kinds.Length; i++)
        {
            Tool t = kinds[i];
            float left = x + 22 + i % 2 * 345, top = y + 106 + i / 2 * 67;
            bool enabled = i == 0 || forge && smith && (t != Tool.Seal || mine.SlowSeal);
            bool hot = g.Hit(left, top, 336, 60, enabled ? () => Choose(t) : null);
            g.Fill(left, top, 336, 60, hot && enabled ? Sea : PanelLight);
            g.Icon(t.ToString(), left + 26, top + 29, 42);
            g.Text(Label(t), left + 55, top + 5, 165, 19, enabled ? Cream : Soft);
            g.Text(mine.Cost(t) + " R", left + 270, top + 5, 58, 18, Gold);
            g.Text(info[i], left + 55, top + 32, 270, 16, Soft);
            if (!enabled)
                g.Fill(left, top, 336, 60, Shadow * .38f);
        }
        g.Rule(x + 20, y + 313, 686);
        g.Text("Ralliement prioritaire", x + 23, y + 334, 218, 19);
        for (int i = 0; i < 2; i++)
        {
            int lane = i;
            g.Button(x + 243 + i * 128, y + 327, 120, 40, $"Bannière {i + 1}", () => { S.Defence = lane; Choose(Tool.Rally); }, i == S.Defence);
        }
        g.Button(x + 502, y + 327, 202, 40, S.Recall ? "Repli des blessés" : "Tenir la position", mine.SetRecall, S.Recall);
        g.Text("En cas d'égalité, la galerie A passe avant B, puis C. Alerte 45 s avant l'assaut.", x + 24, y + 382, 674, 17, Soft);
        string attack = S.Wave >= rules.Vagues.Length ? "Dernier assaut" : S.WaveOn ? "Combat en cours" : "Appeler l'assaut · 10 s";
        g.Button(x + 23, y + 429, 278, 51, attack, () => { mine.CallWave(); Back(); }, false, "Wave", S.WaveOn || S.Wave >= rules.Vagues.Length);
        string forecast = string.Join("    ", Enumerable.Range(0, 3).Select(i => $"{Lane(i)}  {S.Sound[i]}"));
        g.Text(forecast, x + 314, y + 444, 383, 18, Gold);
    }
    void WellPanel(Brush g, float x, float y)
    {
        Role? next = mine.NextResident();
        string guest = S.NoGuests ? "Arrivées suspendues" : next is { } r ? rules.Unités[r].Nom + " dans " + Clock(S.NextGuest - S.Time) :
            mine.FreeBeds == 0 ? "Aucun lit libre" : "Aucune famille admissible";
        g.Text(guest, x + 21, y + 72, 425, 21, Jade);
        g.Text($"{mine.FreeBeds} lits libres     {S.People.Count(u => u.Worker)} ouvriers     {S.Money} rubis", x + 22, y + 103, 406, 17, Soft);
        g.Button(x + 453, y + 78, 145, 39, S.NoGuests ? "Reprendre" : "Suspendre", () => S.NoGuests = !S.NoGuests, S.NoGuests);
        g.Button(x + 609, y + 78, 197, 39, S.PendingWorker > 0 ? "Sortie occupée" : $"+ Lutin · {rules.Lutin} rubis",
            () => mine.Hire(), false, null, S.Money < rules.Lutin || S.PendingWorker > 0);
        g.Rule(x + 19, y + 137, 791);
        g.Text("Favoriser une famille", x + 22, y + 151, 240, 20, Gold);
        g.Button(x + 297, y + 147, 112, 34, "Auto", () => S.Favoured = null, S.Favoured == null);
        g.Text("Habitants", x + 438, y + 151, 190, 20, Gold);
        var residents = S.People.Where(u => u.Resident).ToArray();
        if (residents.Length > 7)
        {
            g.Button(x + 707, y + 147, 44, 33, "-", () => listOffset = Math.Max(0, listOffset - 7));
            g.Button(x + 761, y + 147, 44, 33, "+", () => listOffset = Math.Min(residents.Length - 1, listOffset + 7));
        }
        for (int i = 0; i < Mine.Families.Length; i++)
        {
            Role role = Mine.Families[i];
            var spec = rules.Unités[role];
            string why = mine.Need(role);
            float top = y + 190 + i * 42;
            bool hot = g.Hit(x + 21, top, 388, 38, () => S.Favoured = S.Favoured == role ? null : role);
            g.Fill(x + 21, top, 388, 38, S.Favoured == role || hot ? Sea : PanelLight);
            g.Sprite(recipes.Frame(role.ToString(), 0), x + 42, top + 20, 36);
            g.Text(spec.Nom, x + 64, top + 8, 152, 17, S.Favoured == role ? Gold : Cream);
            g.Text(why == "" ? "Admissible" : why, x + 222, top + 9, 179, 15, why == "" ? Jade : Soft);
        }
        if (residents.Length == 0)
        {
            g.Text("La première recrue viendra du puits.", x + 437, y + 195, 363, 18);
            g.Text("Posez deux cases de dortoir côte à côte.", x + 437, y + 226, 363, 16, Soft);
        }
        listOffset = Math.Clamp(listOffset, 0, Math.Max(0, residents.Length - 1));
        for (int i = 0; i < Math.Min(7, residents.Length - listOffset); i++)
        {
            var u = residents[listOffset + i];
            float top = y + 190 + 42 * i;
            bool hot = g.Hit(x + 437, top, 365, 38, () => { inspectId = u.Id; selected = u.Pos; Toggle(Panel.Info); });
            g.Fill(x + 437, top, 365, 38, hot ? Sea : PanelLight);
            g.Text($"{mine.Data(u).Nom} {u.Id}", x + 448, top + 8, 146, 17);
            g.Text(Activity(u), x + 606, top + 9, 117, 15, Soft);
            g.Bar(x + 734, top + 15, 56, u.Hp, mine.Data(u).Vie, u.Hp * 3 < mine.Data(u).Vie ? Red : Jade);
        }
        g.Text($"Recherche   {Math.Min(100, 100 * S.Research / (2 * rules.Recherche * Hz))} %   ·   " + (mine.SlowSeal ? "Sceau acquis" : mine.Detection ? "Détection acquise" : "Détection en attente"), x + 438, y + 493, 367, 16, Lilac);
    }
}
