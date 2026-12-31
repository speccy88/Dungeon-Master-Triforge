using Triforge.Api;
using Tool = ValboisDungeon.Core.Tool;
using Microsoft.Xna.Framework;
using ValboisDungeon.Core;
using ValboisDungeon.Art;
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
            return Tr("Galerie ", "Tunnel ") + Lane(Array.IndexOf(S.Gates, p));
        if (t.Gems?.Count > 0)
            return t.Gems.Sum() + Tr(" rubis au sol", " loose rupees");
        return t.Land switch
        {
            Ground.Well => WellName,
            Ground.Water => Tr("Eau · pont [8]", "Water · bridge [8]"),
            Ground.Lava => Tr("Lave · pont [8]", "Lava · bridge [8]"),
            Ground.Floor when t.Bridge => Label(Tool.Bridge),
            Ground.Soil => S.Realm == Realm.Desert ? Tr("Sable", "Sand") : Tr("Terre meuble", "Soft earth"),
            Ground.Ore => t.Vein >= 0 ? Tr("Filon riche", "Rich vein") : Tr("Filon ordinaire", "Common vein"),
            Ground.Stone => Tr("Roc indestructible", "Solid bedrock"),
            _ => t.Owned ? Tr("Sol revendiqué", "Claimed ground") : Tr("Passage libre", "Open passage")
        };
    }
    static string Activity(Unit a) => a.Act switch
    {
        Act.Dig => Tr("Excavation", "Digging"),
        Act.Claim => Tr("Revendication", "Claiming"),
        Act.Build => a.Service >= 0 ? Tr("Entretien", "Repairing") : Tr("Construction", "Building"),
        Act.Deposit => (English ? $"Hauling · {a.Cargo} rupees" : $"Transport · {a.Cargo} rubis"),
        Act.Collect => Tr("Ramassage", "Gathering"),
        Act.Emerge => Tr("Remonte du puits", "Emerging"),
        Act.Eat => Tr("Repas", "Eating"),
        Act.Sleep => Tr("Repos", "Resting"),
        Act.Home => Tr("Vers son lit", "Going to bed"),
        Act.Train => Tr("Entraînement", "Training"),
        Act.Craft => Tr("Fabrication", "Crafting"),
        Act.Fetch => Tr("Vers une caisse", "Collecting crate"),
        Act.Deliver => Tr("Livraison", "Delivering"),
        Act.Study => Tr("Recherche", "Researching"),
        Act.Patrol => Tr("Patrouille", "On patrol"),
        Act.Defend => Tr("En position", "On guard"),
        Act.Attack => Tr("Combat", "Fighting"),
        Act.Breach => Tr("Brèche", "Breaching"),
        Act.Flee => Tr("À l'abri", "Taking cover"),
        Act.Retreat => Tr("Repli", "Retreating"),
        Act.Return => Tr("Départ", "Leaving"),
        Act.Windup => Tr("Frappe imminente", "Strike imminent"),
        Act.Walk => Tr("En marche", "Marching"),
        _ => Tr("Disponible", "Ready")
    };
    string Binding(Buttons b) => $"{Game.Controls.Keyboard(b)?.Name ?? "-"} / {Game.Controls.Controller(b)?.Name ?? "-"}";
    void Modal(Brush g)
    {
        float w = panel switch
        {
            Panel.Well => 830,
            Panel.Defence => 726,
            Panel.Help => 816,
            Panel.War => 950,
            Panel.Plans => 1038,
            Panel.Bestiary => 994,
            Panel.Info => 530 + (mine.Find(inspectId) != null || InspectCoop ? PortraitColumn : 0),
            Panel.Confirm => 505,
            _ => 604
        },
            h = panel switch
            {
                Panel.Well => 582,
                Panel.Defence => 544,
                Panel.Help => 578,
                Panel.War => 644,
                Panel.Plans => 652,
                Panel.Bestiary => 680,
                Panel.Rooms when S.Realm.Crossings() => 561,
                Panel.Shortcuts => 556,
                Panel.Info => 433,
                Panel.Confirm => 236,
                _ => 505
            };
        float x = (g.W - w) / 2, y = (g.H - h) / 2;
        g.Box(x, y, w, h, true);
        g.Metal(Plate.Rail,x+4,y+4,w-8,56);
        string caption = panel switch
        {
            Panel.Rooms => Tr("Aménager une salle", "Build a room"),
            Panel.Well => WellName,
            Panel.War => Tr("Conseil de guerre", "War table"),
            Panel.Plans => Tr("Plans de départ", "Starter plans"),
            Panel.Defence => Tr("Défendre les galeries", "Defend the tunnels"),
            Panel.Info => "Inspection",
            Panel.Bestiary => Tr("Bestiaire", "Bestiary"),
            Panel.Confirm => Tr("Recommencer la partie", "Restart game"),
            Panel.Shortcuts => Tr("Commandes de la mine", "Dungeon controls"),
            _ => "Dungeon Master"
        };
        bool bookLink = panel is Panel.Well or Panel.War || panel == Panel.Info && w > 530;
        g.Text(caption, x + 25, y + 14, w - (bookLink ? 313 : 140), 30, Gold, false, true);
        g.Rule(x + 18, y + 60, w - 36);
        switch (panel)
        {
            case Panel.Bestiary:
                BookPanel(g, x, y);
                break;
            case Panel.Plans:
                PlansPanel(g, x, y);
                break;
            case Panel.War:
                WarPanel(g, x, y);
                break;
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
                g.Text(Tr("La colonie actuelle sera remplacée dans cet emplacement.", "This will replace your colony in the current save slot."), x + 24, y + 81, w - 48, 18);
                g.Text(Tr("La carte et les conditions de départ restent identiques.", "The map and starting conditions stay the same."), x + 24, y + 113, w - 48, 17, Soft);
                g.Button(x + 24, y + 161, 204, 43, Tr("Garder la colonie", "Keep playing"), Back);
                g.Button(x + 247, y + 161, 232, 43, Tr("Recommencer", "Restart"), () => { Open(true); Save(); });
                break;
        }
        if (bookLink)
            g.Button(x + w - 277, y + 15, 163, 34, Tr("Bestiaire", "Bestiary"), () => OpenBook(), false, "Archive");
        bool nestedBook = panel == Panel.Bestiary && bookParent != Panel.None;
        g.Button(x + w - 103, y + 15, 84, 34, nestedBook ? Tr("Retour", "Back") : Tr("Fermer", "Close"), Back);
        if (panel == Panel.Bestiary)
            g.Text(Tr("Parcourir avec la croix    ·    Retour   ", "Browse with the D-pad    ·    Back   ") +
                Binding(Buttons.B) + Tr("    ·    En pause", "    ·    Paused"), x + w / 2, y + h - 36, w - 45, 16, Soft, true);
        else if (panel != Panel.Confirm)
            g.Text((English ? $"Select   {Binding(Buttons.A)}      Close   {Binding(Buttons.B)}      •      {(TimeStopped ? "Paused" : "Time is running")}" : $"Choisir   {Binding(Buttons.A)}      Fermer   {Binding(Buttons.B)}      •      {(TimeStopped ? "En pause" : "Le temps passe")}"), x + w / 2, y + h - 36, w - 45, 16, Soft, true);
    }
    void Shortcuts(Brush g, float x, float y)
    {
        g.Text(Tr("Utilisez la croix pour choisir une action.", "Use the D-pad to choose an action."), x + 26, y + 78, 550, 19, Soft);
        void Entry(int i, string name, string icon, Action command)
        {
            g.Button(x + 25 + (i % 2) * 281, y + 124 + i / 2 * 61, 273, 49, name, command, false, icon);
        }
        Entry(0, Tr("Zoom avant", "Zoom in"), null, () => { Zoom(1); Back(); });
        Entry(1, Tr("Zoom arrière", "Zoom out"), null, () => { Zoom(-1); Back(); });
        Entry(2, Tr("Salles", "Rooms"), "Build", () => Toggle(Panel.Rooms));
        Entry(3, Tr("Défense", "Defenses"), "Defence", () => Toggle(Panel.Defence));
        Entry(4, Tr("Recentrer", "Recenter"), "Well", () => { Focus(Centre); Back(); });
        Entry(5, Tr("Inspecter", "Inspect"), "Inspect", () => Choose(Tool.Inspect));
        Entry(6, Tr("Rallier", "Rally"), "Rally", () => Choose(Tool.Rally));
        Entry(7, Tr("Creuser", "Dig"), "Dig", () => Choose(Tool.Dig));
        Entry(8, Tr("Guide et partie", "Guide and game"), null, () => Toggle(Panel.Help));
        Entry(9, Tr("Enregistrer", "Save"), null, () => { Save(); Back(); Says(Tr("Partie sauvegardée", "Game saved")); });
        Entry(10, Tr("Carte du monde", "World map"), "Maps", () => Toggle(Panel.Realms));
        Entry(11, Tr("Conseil de guerre", "War table"), "Wave", () => Toggle(Panel.War));
    }
    void RoomsPanel(Brush g, float x, float y)
    {
        string[] info = [Tr("100 rubis de capacité par case", "Stores 100 rupees per tile"),Tr("1 lit pour 2 cases voisines", "1 bed per 2 connected tiles"),Tr("1 nid pour 4 cases · 1 poule en 20 s", "1 nest per 4 tiles · 1 chicken every 20 s"),
            Tr("1 cible pour 4 cases · 3 rubis par séance", "1 target per 4 tiles · 3 rupees per session"),Tr("4 cases · fabriquer des dispositifs", "4 tiles · Craft defenses"),Tr("4 cases · détection et sceau de lenteur", "4 tiles · Detection and slowing seal"),
            Tr("Passage permanent pour les deux camps", "Permanent crossing for both sides")];
        g.Text(Tr("Tracez un rectangle sur le sol revendiqué. Prix par case.", "Drag over claimed ground. Prices are per tile."), x + 23, y + 72, 557, 18, Soft);
        for (int i = 0; i < (S.Realm.Crossings() ? 7 : 6); i++)
        {
            var t = i == 6 ? Tool.Bridge : (Tool)(i + 1);
            float top = y + 110 + 56 * i;
            bool hot = g.Hit(x + 20, top, 564, 50, () => Choose(t));
            g.Fill(x + 20, top, 564, 50, hot ? Sea : PanelLight);
            if (hot)
                g.Frame(x + 20, top, 564, 50, Jade);
            g.Icon(t.ToString(), x + 48, top + 24, 45);
            g.Text(Label(t), x + 82, top + 3, 295, 19, hot ? Jade : Cream);
            g.Text(info[i], x + 82, top + 26, 386, 16, Soft);
            g.Text((English ? $"{mine.Cost(t)} rupees" : $"{mine.Cost(t)} rubis"), x + 469, top + 14, 104, 19, Gold);
        }
    }
    void DefencePanel(Brush g, float x, float y)
    {
        var kinds = new[] { Tool.Wall, Tool.Door, Tool.Spikes, Tool.Turret, Tool.Seal, Tool.Fix };
        string[] info = [Tr("Bloque les deux camps", "Blocks both sides"), Tr("Passage allié · verrou manuel", "Allies pass · Manual lock"), "Contact · 3 charges", Tr("Tir droit · portée 6 · O pivote", "Range 6 · O to rotate"), Tr("Lenteur · recherche requise", "Slows enemies · Research first"), Tr("Puits +40 ou ouvrage intact", "Well +40 HP or full repair")];
        bool forge = mine.Count(Room.Forge) > 0, smith = S.People.Any(u => u.Role == Role.Smith && !u.Leaving);
        g.Text(!forge ? Tr("Atelier requis pour les livraisons. Seuls les murs sont disponibles.", "Build a workshop to deliver defenses. For now, you can build walls.") : !smith ? Tr("Atelier sans artisan · favorisez ce métier au puits.", "No smith in the workshop · Favor smiths at the well.") : Tr("Un artisan prépare la caisse. Un lutin livre et arme le dispositif.", "A smith makes the crate. An imp delivers and arms the device."), x + 23, y + 72, 674, 17, forge && smith ? Jade : Gold);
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
        g.Text(Tr("Ralliement prioritaire", "Primary rally point"), x + 23, y + 334, 218, 19);
        for (int i = 0; i < 2; i++)
        {
            int lane = i;
            g.Button(x + 243 + i * 128, y + 327, 120, 40, (English ? $"Banner {i + 1}" : $"Bannière {i + 1}"), () => { S.Defence = lane; Choose(Tool.Rally); }, i == S.Defence);
        }
        g.Button(x + 502, y + 327, 202, 40, S.Recall ? Tr("Repli des blessés", "Wounded retreat") : Tr("Tenir la position", "Hold position"), mine.SetRecall, S.Recall);
        g.Text(mine.Protected ?
            Tr("Puits protégé. Un appel manuel lance le premier assaut dans 10 s.", "Your well is protected. Calling now brings the first wave in 10 seconds.") :
            Tr("En cas d'égalité, la galerie A passe avant B, puis C. Alerte 45 s avant l'assaut.", "Ties favor A, then B, then C. Watch for a warning 45 s before the wave."), x + 24, y + 382, 674, 17, Soft);
        string attack = S.Wave >= mine.Waves.Length ? Tr("Dernier assaut", "Final wave") : S.WaveOn ? Tr("Combat en cours", "Under attack") : mine.Protected ? Tr("Lever la protection · 10 s", "End protection · 10 s") : Tr("Appeler l'assaut · 10 s", "Call next wave · 10 s");
        g.Button(x + 23, y + 429, 278, 51, attack, () => { mine.CallWave(); Back(); }, false, "Wave", S.WaveOn || S.Wave >= mine.Waves.Length);
        string forecast = string.Join("    ", Enumerable.Range(0, 3).Select(i => $"{Lane(i)}  {S.Sound[i]}"));
        g.Text(forecast, x + 314, y + 444, 383, 18, Gold);
    }
    void WellPanel(Brush g, float x, float y)
    {
        Role? next = mine.NextResident();
        string guest = S.NoGuests ? Tr("Arrivées suspendues", "Recruitment paused") : next is { } r ? rules.Unités[r].Name + Tr(" dans ", " in ") + Clock(S.NextGuest - S.Time) :
            mine.FreeBeds == 0 ? Tr("Aucun lit libre", "No free beds") : Tr("Aucune famille admissible", "No eligible recruits");
        g.Text(guest, x + 21, y + 72, 425, 21, Jade);
        g.Text((English ? $"{mine.FreeBeds} free beds     {S.People.Count(u => u.Worker)} workers     {S.Money} rupees" : $"{mine.FreeBeds} lits libres     {S.People.Count(u => u.Worker)} ouvriers     {S.Money} rubis"), x + 22, y + 103, 406, 17, Soft);
        g.Button(x + 453, y + 78, 145, 39, S.NoGuests ? Tr("Recruter", "Resume recruits") : Tr("Suspendre", "Pause recruits"), () => S.NoGuests = !S.NoGuests, S.NoGuests);
        g.Button(x + 609, y + 78, 197, 39, S.PendingWorker > 0 ? Tr("Sortie occupée", "Exit blocked") : (English ? $"+ Imp · {rules.Lutin} rupees" : $"+ Lutin · {rules.Lutin} rubis"),
            () => mine.Hire(), false, null, S.Money < rules.Lutin || S.PendingWorker > 0);
        g.Rule(x + 19, y + 137, 791);
        g.Text(Tr("Favoriser une famille", "Favor a recruit"), x + 22, y + 151, 240, 20, Gold);
        g.Button(x + 297, y + 147, 112, 34, "Auto", () => S.Favoured = null, S.Favoured == null);
        g.Text(Tr("Habitants", "Residents"), x + 438, y + 151, 190, 20, Gold);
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
            Portrait(g, role, x + 22, top + 1, 36, 36);
            g.Text(spec.Name, x + 64, top + 8, 152, 17, S.Favoured == role ? Gold : Cream);
            g.Text(why == "" ? Tr("Admissible", "Eligible") : why, x + 222, top + 9, 179, 15, why == "" ? Jade : Soft);
        }
        if (residents.Length == 0)
        {
            g.Text(Tr("La première recrue viendra du puits.", "The first recruit will emerge from the well."), x + 437, y + 195, 363, 18);
            g.Text(Tr("Posez deux cases de dortoir côte à côte.", "Place two dormitory tiles side by side."), x + 437, y + 226, 363, 16, Soft);
        }
        listOffset = Math.Clamp(listOffset, 0, Math.Max(0, residents.Length - 1));
        for (int i = 0; i < Math.Min(7, residents.Length - listOffset); i++)
        {
            var u = residents[listOffset + i];
            float top = y + 190 + 42 * i;
            bool hot = g.Hit(x + 437, top, 365, 38, () => { inspectId = u.Id; selected = u.Pos; Toggle(Panel.Info); });
            g.Fill(x + 437, top, 365, 38, hot ? Sea : PanelLight);
            Portrait(g, u.Role, x + 438, top + 1, 36, 36, u.Id);
            g.Text($"{mine.Data(u).Name} {u.Id}", x + 481, top + 8, 118, 17);
            g.Text(Activity(u), x + 606, top + 9, 117, 15, Soft);
            g.Bar(x + 734, top + 15, 56, u.Hp, mine.Data(u).Vie, u.Hp * 3 < mine.Data(u).Vie ? Red : Jade);
        }
        g.Text((English ? $"Research   {Math.Min(100, 100 * S.Research / (2 * mine.StudyTicks))} %   ·   " : $"Recherche   {Math.Min(100, 100 * S.Research / (2 * mine.StudyTicks))} %   ·   ") + (mine.SlowSeal ? Tr("Sceau acquis", "Seal unlocked") : mine.Detection ? Tr("Détection acquise", "Detection unlocked") : Tr("Détection en attente", "Detection pending")), x + 438, y + 493, 367, 16, Lilac);
    }
}
