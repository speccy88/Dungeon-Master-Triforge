using Triforge.Api;
using Triforge.Presentation.Ui;
using Microsoft.Xna.Framework;
using ValboisDungeon.Core;
using ValboisDungeon.Art;
using static ValboisDungeon.Core.Grid;

namespace ValboisDungeon;

public sealed partial class ValboisDungeonMod
{
    bool TimeStopped => paused || exhibit || panel != Panel.None;
    int Stars => S.End != Result.Won ? 0 : 1 + (S.Hit == 0 ? 1 : 0) + (S.FriendlyLost == 0 ? 1 : 0);
    string WellName => S.Realm switch
    {
        Realm.Valbois => Tr("Puits de Valbois", "Well of Valbois"),
        Realm.Rift => Tr("Puits de la Faille", "Ember Well"),
        _ => S.Realm.Name() + Tr("  ·  Puits", "  ·  Well")
    };
    static string RealmName(Realm realm) => realm.Name();

    Realm chosen;
    int boardTime, turnTime, secured, seals, boardRow;
    readonly WorldBoard[] boards = new WorldBoard[2];
    readonly Point[] atlasSize = new Point[2];
    readonly int[][] ranks = [new int[Hyrule.Route.Length], new int[Hyrule.Route.Length]];
    readonly int[] inherited = new int[Hyrule.Route.Length];
    readonly Dictionary<Realm, int[]> history = [];
    Pixel boardResize;
    int Best(Realm r) => Math.Max(r == S.Realm ? Stars : 0, context.FileData.Get(r.Prefix() + "best", 0));
    void BeginBoard()
    {
        exhibit = false;
        history.Clear();
        boardRow = boardTime = 0;
        turnTime = -50;
        var data = context.FileData;
        foreach (var r in Enum.GetValues<Realm>())
        {
            history[r] = r == S.Realm ? [S.Time, S.Well, S.Wave, (int)S.End] : data.Get<int[]>(r.Prefix() + "status");
            if (!r.OnRoute())
                continue;
            ranks[r.Dark() ? 1 : 0][r.Index()] = Best(r);
            if (!r.Dark())
                inherited[r.Index()] = Mine.ImprintRooms(data.Get<string>(r.Prefix() + "imprint"));
        }
        secured = Hyrule.Cleared(Best);
        seals = ranks[1].Count(v => v > 0);
        chosen = S.Realm;
        if (!chosen.OnRoute() || S.End == Result.Won)
        {
            if (secured < Hyrule.Route.Length)
                chosen = Hyrule.Route[secured];
            else
                chosen = Hyrule.Shadow.FirstOrDefault(r => Best(r) == 0, Realm.Castle);
        }
    }
    void PickSite(Realm r)
    {
        if (!r.OnRoute())
            return;
        if (chosen.Dark() != r.Dark())
            turnTime = boardTime;
        chosen = r;
        boardRow = 0;
        if (report)
            Log($"carte {r} · {(r.Unlocked(secured) ? "ouvert" : "fermé")}");
    }
    void TurnMirror() => PickSite(chosen.Opposite());
    void ShowMirror()
    {
        if (panel == Panel.Realms)
        {
            TurnMirror();
            return;
        }
        Toggle(Panel.Realms);
        // Continue follows the unlocked route. A direct Mirror command
        // always reflects this colony, including just after a victory.
        PickSite(S.Realm.OnRoute() ? S.Realm.Opposite() : chosen.Opposite());
    }

    void SwitchTo(Realm realm)
    {
        if (!realm.Unlocked(secured))
            return;
        if (realm == S.Realm)
        {
            Back();
            Save();
            return;
        }
        Save();
        Open(false, realm);
        Save();
    }
    void BoardInput(Buttons pressed)
    {
        if ((pressed & (Buttons.L | Buttons.R | Buttons.Y)) != 0)
            TurnMirror();
        if ((pressed & (Buttons.Up | Buttons.Down)) != 0)
            boardRow = boardRow == 0 ? 1 : 0;
        if ((pressed & (Buttons.Left | Buttons.Right)) != 0)
        {
            int delta = (pressed & Buttons.Right) != 0 ? 1 : -1;
            var route = chosen.Dark() ? Hyrule.Shadow : Hyrule.Route;
            if (boardRow > 0)
                boardRow = 3 - boardRow;
            else
                PickSite(route[(chosen.Index() + delta + route.Length) % route.Length]);
        }
        if ((pressed & (Buttons.A | Buttons.Start)) != 0)
            SwitchTo(boardRow == 1 ? Realm.Valbois : boardRow == 2 ? Realm.Rift : chosen);
    }

    string Record(Realm r)
    {
        var status = history[r];
        if (status is not { Length: 4 } || status[0] == 0)
            return Tr("Nouvelle colonie", "New colony");
        return (Result)status[3] switch
        {
            Result.Won => Tr("Victoire", "Victory") + "   ·   " + Clock(status[0]),
            Result.Lost => Tr("Défaite", "Defeat") + "   ·   " + Clock(status[0]),
            _ => Clock(status[0]) + Tr("   ·   Puits ", "   ·   Well ") + status[1] +
                Tr("   ·   Assauts ", "   ·   Waves ") + status[2] + "/" + rules.Campaign(r).Length
        };
    }

    static (string first, string second) Briefing(Realm r) => r switch
    {
        Realm.Woods => (Tr("Les patrouilles se perdent sous la canopée.", "Patrols wind through a maze of roots."), Tr("Ouvrez les plans de départ pour recruter.", "Use Starter plans to recruit your first guards.")),
        Realm.Kakariko => (Tr("Des soldats rôdent sous les chaumières.", "Soldiers are searching the village cellars."), Tr("Bloquez les ruelles avec des portes.", "Build doors across the narrow alleys.")),
        Realm.Desert => (Tr("Deux détachements traversent les dunes.", "Two patrols are crossing the dunes."), Tr("Creusez entre les piliers des tombeaux.", "Dig between the pillars of the buried tombs.")),
        Realm.Swamp => (Tr("Les joncs cachent des veines de rubis.", "Rich seams lie beyond the reeds."), Tr("Un pont aide aussi les envahisseurs.", "The enemy can cross your bridges too.")),
        Realm.Lake => (Tr("Les îlots n'ont que de minces accès.", "Narrow causeways connect the islands."), Tr("Alignez vos tirs le long de la rive.", "Aim down the long, exposed causeways.")),
        Realm.Eastern => (Tr("Les archers tiennent la colonnade.", "Archers guard the temple colonnade."), Tr("Un sceau peut les clouer sur place.", "Research seals to slow their advance.")),
        Realm.Falls => (Tr("L'eau vive divise les galeries.", "Fast water divides the tunnels."), Tr("Couvrez vos ponts avec des tourelles.", "Cover your bridges with turrets.")),
        Realm.Mountain => (Tr("La lave coupe les routes de la montagne.", "Lava splits the mountain passes."), Tr("Dépensez le bruit avant le prochain assaut.", "Spend noise before the next wave locks in.")),
        Realm.Castle => (Tr("L'armée royale franchit les douves.", "The royal army is crossing the moat."), Tr("Gardez une réserve près du puits.", "Keep a reserve close to your well.")),
        _ => (Tr("Vos salles, tunnels et ponts vous suivent.", "Your rooms, tunnels and bridges cross over."), Tr("Les filons se déplacent. Réarmez les accès.", "Veins shift. Rebuild your defenses."))
    };

    void Vista(Brush g, float x, float y, float width, float height)
    {
        int sheet = chosen.Dark() ? 1 : 0, index = chosen.Index();
        string path = Path.Combine(content, sheet == 1 ? "shadow.png" : "light.png");
        var area = g.R(x, y, width, height);
        // Each atlas is three columns by three rows. The first call reads
        // the size and caches the texture without drawing it on the board.
        if (atlasSize[sheet] == Point.Zero)
            atlasSize[sheet] = g.P.Photo(path, area, alpha: 0);
        int w = atlasSize[sheet].X / 3, h = atlasSize[sheet].Y / 3;
        if (w > 12 && h > 12)
            g.P.Photo(path, area, new Rectangle(index % 3 * w + 6, index / 3 * h + 6, w - 12, h - 12));
    }

    void CampaignScreen(UiPainter p)
    {
        if (surfaceWidth != p.Width || surfaceHeight != p.Height)
        {
            plates.Clear();
            surfaceWidth = p.Width;
            surfaceHeight = p.Height;
        }
        targets.Clear();
        covers.Clear();
        var g = new Brush(this, p, playArea);
        g.Block(0, 0, g.W, g.H);
        float x = (g.W - 1144) / 2, y = (g.H - 680) / 2;
        bool dark = chosen.Dark();
        Color accent = dark ? Lilac : Gold;
        int i = chosen.Index();
        var route = dark ? Hyrule.Shadow : Hyrule.Route;
        bool playable = chosen.Unlocked(secured);
        var score = ranks[dark ? 1 : 0];
        var board = boards[dark ? 1 : 0] ??= new WorldBoard(dark);
        g.Fill(0, 0, g.W, g.H, Shadow);
        g.Metal(Plate.Stone, x - 7, y - 7, 1158, 694);
        g.Frame(x - 6, y - 6, 1156, 692, Edge);
        g.Metal(Plate.Rail, x, y, 748, 58);
        Medallion(p, g.R(x + 7, y + 2, 54, 54));
        g.Text("Hyrule", x + 74, y + 7, 188, 37, Gold, false, true);
        g.Text(dark ? Tr("Monde des Ténèbres", "Dark World") : Tr("Monde de la Lumière", "Light World"), x + 360, y + 15, 310, 23, dark ? Lilac : Cream, true, true);
        bool mirrorHot = g.Hit(x + 534, y + 6, 205, 46, TurnMirror) && mouseActive;
        g.Metal(mirrorHot ? Plate.Hover : Plate.Button, x + 534, y + 6, 205, 46);
        g.Icon("Mirror", x + 557, y + 29, 40);
        string key = commands["miroir"].KeyboardText;
        string shortcut = string.IsNullOrWhiteSpace(key) ? "" : $"  [{key}]";
        g.Text(Tr("Miroir magique", "Magic Mirror") + shortcut, x + 655, y + 18, 151, 17, mirrorHot ? Gold : Cream, true);
        float left = x + 6, top = y + 62;
        int over = -1;
        for (int n = 0; n < route.Length; n++)
        {
            Realm realm = route[n];
            var (px, py) = board.Pins[n];
            if (g.Hit(left + px - 26, top + py - 28, 52, 56, () => PickSite(realm)) && mouseActive)
                over = n;
        }
        board.Mark(boardTime, i, over, secured, score);
        int time = boardTime - turnTime;
        if (time >= 0 && time < 24)
        {
            int sx = time * (WorldBoard.W + 140) / 24 - 70;
            for (int k = -60; k <= 60; k++)
                board.Image.Rect(sx + k, 0, 1, WorldBoard.H, dark ? Pixel.RGB(0xc786ff) : Pixel.RGB(0xffebac), (60 - Math.Abs(k)) * 3);
        }
        var region = g.R(left, top, WorldBoard.W, WorldBoard.H);
        if (region.Width != WorldBoard.W || region.Height != WorldBoard.H)
        {
            if (boardResize?.W != region.Width || boardResize.H != region.Height)
                boardResize = new Pixel(region.Width, region.Height);
            Brush.ScaleInto(board.Image, boardResize);
            p.Pixels(boardResize.W, boardResize.H, boardResize.Bits, region);
        }
        else
            p.Pixels(board.Image.W, board.Image.H, board.Image.Bits, region);
        for (int n = 0; n < route.Length; n++)
        {
            var (px, py) = board.Pins[n];
            g.Text((n + 1).ToString(), left + px, top + py - 11, 24, 19, n == i ? Gold : Cream, true, true);
        }
        if (over >= 0)
        {
            var (px, py) = board.Pins[over];
            float tx = left + Math.Clamp(px, 114, WorldBoard.W - 114), ty = top + py + (py > 490 ? -82 : 33);
            g.Fill(tx - 111, ty, 222, 34, Shadow * .96f);
            g.Frame(tx - 111, ty, 222, 34, Edge);
            g.Text(route[over].Name(), tx, ty + 6, 205, 17, accent, true);
        }
        g.Metal(Plate.Inset, x, y + 620, 748, 60);
        for (int k = 0; k < 9; k++)
            g.Jewel(x + 25 + k * 21, y + 650, score[k] > 0 ? Jade : k == i ? accent : Edge, k == i ? 8 : 5);
        g.Text(Tr("Conquêtes", "Conquests") + "   " + (dark ? seals : secured) + " / " + route.Length, x + 311, y + 637, 206, 20, Cream, true);
        g.Text(Tr("Sceaux", "Seals") + "  " + seals + "    ·    +" + (seals * Hyrule.SealHp) + Tr(" PV du puits", " well HP"), x + 576, y + 637, 292, 20, Jade, true);
        Dossier(g, x + 756, y, playable, accent, score[i]);
    }
    void Dossier(Brush g, float x, float y, bool playable, Color accent, int record)
    {
        const float w = 388;
        float cx = x + w / 2;
        var data = history[chosen];
        int i = chosen.Index();
        bool dark = chosen.Dark(), finished = secured == Hyrule.Route.Length && seals == Hyrule.Route.Length;
        g.Metal(Plate.Inset, x, y, w, 554);
        g.Metal(Plate.Rail, x, y, w, 58);
        g.Text(finished ? Tr("Hyrule conquise", "Hyrule conquered") : "Dungeon Master", x + 17, y + 11, 256, 26, Gold, false, true);
        g.Button(x + w - 105, y + 8, 47, 42, Tr("EN", "FR"), ChangeLanguage);
        g.Button(x + w - 54, y + 8, 45, 42, "X", Back);
        Vista(g, x + 8, y + 64, w - 16, 180);
        g.Frame(x + 7, y + 63, w - 14, 182, Edge);
        g.Fill(x + 8, y + 210, w - 16, 34, Shadow * .80f);
        g.Text((dark ? Tr("Reflet", "Reflection") : Tr("Région", "Region")) + "   " + (i + 1) + " / 9", x + 22, y + 216, 176, 17, Cream);
        for (int n = 0; n < 3; n++)
            g.Jewel(x + w - 88 + 26 * n, y + 227, record > n ? Gold : Edge, 7);
        g.Text(chosen.Name(), cx, y + 253, w - 36, 29, accent, true, true);
        var waves = rules.Campaign(chosen);
        string schedule = English ? $"{waves.Length} waves    ·    First wave from {Clock(waves[0].À * Hz)}" : $"{waves.Length} assauts    ·    Dès {Clock(waves[0].À * Hz)}";
        string detail = data is { Length: 4 } && data[0] > 0 ? Record(chosen) : schedule;
        g.Text(detail, cx, y + 295, w - 28, 17, Soft, true);
        g.Rule(x + 18, y + 326, w - 36);
        var (intro, tip) = Briefing(chosen);
        g.Text(intro, cx, y + 340, w - 26, 17, Cream, true);
        g.Text(tip, cx, y + 365, w - 26, 17, Cream, true);
        g.Text(chosen.Trait(), cx, y + 396, w - 28, 18, Jade, true);
        var prerequisite = dark ? chosen.Light() : Hyrule.Route[Math.Max(0, i - 1)];
        string condition = Tr("Gagnez à ", "Win at ") + prerequisite.Name();
        string action = data is { Length: 4 } && data[0] > 0 ?
            (Result)data[3] switch
            {
                Result.Won => Tr("Voir la victoire", "Review victory"),
                Result.Lost => Tr("Reprendre après la défaite", "Review defeat"),
                _ => Tr("Reprendre", "Resume siege")
            }
            : Tr("Fonder la colonie", "Start siege");
        bool active = g.Hit(x + 17, y + 436, w - 34, 54, playable ? () => SwitchTo(chosen) : null);
        g.Metal(!playable ? Plate.Button : active && mouseActive || !mouseActive && boardRow == 0 ? Plate.Hover : Plate.Selected, x + 17, y + 436, w - 34, 54);
        g.Text(playable ? action : condition, cx, y + 448, w - 54, 23, playable ? Gold : Soft, true, true);
        string reward = dark ?
            (record > 0 ? Tr("Sceau obtenu  ·  +5 PV", "Seal claimed  ·  +5 well HP") : Tr("Victoire  ·  +5 PV aux prochains puits", "Win  ·  +5 HP for future wells")) :
            (record > 0 ? Tr("Reflet ouvert", "Reflection open") : Tr("Débloque", "Unlocks")) + "   ·   " + chosen.Opposite().Name();
        g.Text(reward, cx, y + 500, w - 36, 17, accent, true);
        g.Text(dark && playable && data is not { Length: 4 } ? Tr($"{inherited[i]} cases de salles héritées", $"{inherited[i]} room tiles inherited") :
            Tr("Choisissez un lieu sur la carte", "Choose a location on the map"), cx, y + 525, w - 28, 15, Soft, true);

        g.Metal(Plate.Inset, x, y + 560, w, 120);
        g.Text(Tr("Parties libres", "Free play"), cx, y + 568, w - 30, 20, Gold, true, true);
        for (int z = 0; z < 2; z++)
        {
            var r = (Realm)z;
            float left = x + 9 + z * 188;
            bool hover = g.Hit(left, y + 602, 182, 68, () => SwitchTo(r));
            bool focusFree = mouseActive ? hover : boardRow == z + 1;
            g.Metal(focusFree ? Plate.Hover : Plate.Button, left, y + 602, 182, 68);
            g.Text(r.Name(), left + 91, y + 610, 163, 20, focusFree ? Gold : Cream, true);
            string label = history[r] is { Length: 4 } h && h[0] > 0 ? Clock(h[0]) :
                z == 0 ? Tr("Fondation", "Foundations") : Tr("Défi de lave", "Lava challenge");
            g.Text(label, left + 91, y + 640, 164, 15, r == S.Realm ? Jade : Soft, true);
        }
    }
}
