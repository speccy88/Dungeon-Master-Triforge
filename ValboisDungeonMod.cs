using System.Diagnostics;
using Triforge.Api;
using Tool = ValboisDungeon.Core.Tool;
using Triforge.Presentation.Ui;
using Microsoft.Xna.Framework;
using ValboisDungeon.Core;
using ValboisDungeon.Art;
using static ValboisDungeon.Core.Grid;

namespace ValboisDungeon;

public sealed partial class ValboisDungeonMod : Mod
{
    public override string Id => "ValboisDungeon";
    public override string Name => "Dungeon Master";
    public override Version Version => new(1, 3, 0);
    public override string Author => "Valbois";
    public override string Description => "Raise a colony under Hyrule. Win nine sieges, reflect the dungeons into the Dark World, or play two standalone mines. Single-player, English and French. Use a separate profile.";
    public override void LoadServer(ModServer server)
    {
    } // Jeu solo.

    ModContext context;
    string content;
    Rules rules;
    string[][] maps;
    Mine mine;
    Colony S => mine.S;
    Recipes recipes;
    Scene scene;
    readonly View view = new();
    bool playing, report, paused, diagnose, exhibit, engineMenu;
    // Keep the old 0..5 animation phase and 1x/2x save values. Half speed
    // advances the animation on alternate frames, including across a reload.
    int ticks, speed = 1, slot;
    bool halfFrame;
    void SetSpeed(int value)
    {
        speed = Math.Clamp(value, 0, 2);
        halfFrame = false;
    }
    void CycleSpeed() => SetSpeed((speed + 1) % 3);
    double cost;
    Vector2 origin, scale;
    Rectangle playArea;
    public override void Load(ModContext ctx)
    {
        context = ctx;
        English = Game.Launch.Get("DM_LANG", ctx.Settings.Get("language", "en")) != "fr";
        content = ctx.PathOf("Content");
        rules = Rules.Load(content);
        maps = Enum.GetValues<Realm>().Select(r => File.ReadAllLines(Path.Combine(content, r.FileName()))).ToArray();
        report = Game.Launch.Get("DM_LOG", "0") == "1";
        if (Game.Launch.Get("DM_PERF", "0") == "1")
        {
            metrics = new();
            Game.Events.Program.Quitting.Subscribe(_ => Log(metrics.Summary()));
        }
        Game.Sound.MusicOff = true;
        Game.Story.SetRule(StoryRule.Rain, () => false);
        Startup();
        var world = ctx.CreateWorld("Mine");
        world.Name = Tr("Le puits de Valbois", "The Well of Valbois");
        world.SetSize(1, 1);
        world.SetLookFrom(0, AreaId.LinksHouse);
        world.Fill(0, 0, 0, 32, 32, (int)OverworldTile.Grass);
        Game.Story.NewFile.StartOutdoors(world, 0, 16, 16);
        Game.Story.NewFile.Hearts = 3;
        Controls();
        if (report)
        {
            Log("Modules " + string.Join(",", Enum.GetNames<GameModule>()));
            Log("Polices " + string.Join(",", Enum.GetNames<UiTextSize>()));
            Log("Poses " + string.Join(",", Enum.GetNames<BodyPose>()));
            Log("Orientation " + string.Join(",", Enum.GetNames<Facing>()));
            Game.Events.Game.ModuleChanged.Subscribe(_ => Log($"module {Game.World.Module}"));
            Game.Events.FileSelect.Opened.Subscribe(e => Log($"fichiers F{e.Frame}"));
            Game.Events.FileSelect.FileCreated.Subscribe(_ => Log("fichier créé"));
        }
        Game.Events.Game.FileStarted.Subscribe(_ => Open());
        Game.Events.Game.StateLoaded.Subscribe(_ => Open());
        Game.Events.Game.Reset.Subscribe(_ => Leave());
        Game.Events.Program.Paused.Subscribe(_ =>
        {
            engineMenu = true;
            CancelDrag();
            if (panel != Panel.Realms)
                panel = Panel.None;
            exhibit = false;
            Save();
        });
        Game.Events.Program.Resumed.Subscribe(_ => engineMenu = false);
        Game.Events.Program.Quitting.Subscribe(_ => Save());
        Game.Events.Input.Read.Subscribe(Input);
        Game.Events.Frame.Ended.Subscribe(e => Update(e.Frame));
        Game.Ui.Hud.AddFixed(Paint);
        Game.Ui.Hud.AddUnder(p =>
        {
            if (engineMenu && playing && scene != null)
                Paint(p);
        });
    }
    // One independent colony per site. The two free-play games retain their
    // original save keys, even after importing a pre-campaign slot.
    public override void OnSaving(ModFileData data)
    {
        if (playing && data.File == slot)
            Write(data);
    }
    void Write(ModFileData data)
    {
        data.Set("dungeonMaster", 1);
        string prefix = S.Realm.Prefix();
        data.Set("realm", (int)S.Realm);
        data.Set(S.Realm.Key(), S);
        data.Set(prefix + "status", new[] { S.Time, S.Well, S.Wave, (int)S.End });
        data.Set("campaignBoard", panel == Panel.Realms);
        if (panel == Panel.Realms)
            data.Set("campaignSelection", (int)chosen);
        if (S.End == Result.Won)
        {
            data.Set(prefix + "best", Math.Max(data.Get(prefix + "best", 0), Stars));
            if (mine.Imprint() is { } stamp)
                data.Set(prefix + "imprint", stamp);
        }
        data.Set(prefix + "language", Language);
        data.Set(prefix + "phase", ticks);
        data.Set(prefix + "vitesse", Math.Max(speed, 1));
        data.Set(prefix + "lent", speed == 0);
        data.Set(prefix + "demiPas", halfFrame);
        data.Set(prefix + "pause", paused);
        data.Set(prefix + "curseur", cursor);
        data.Set(prefix + "outil", (int)tool);
        data.Set(prefix + "cadrage", new int[] { view.X0, view.Y0, view.Zoom, view.Width, view.Height });
    }
    void Save()
    {
        if (!playing || slot == 0 || context.FileData.File != slot)
            return;
        long start = metrics == null ? 0 : Stopwatch.GetTimestamp();
        Write(context.FileData);
        context.FileData.Save();
        if (metrics != null)
            Log(FormattableString.Invariant($"DM_SAVE t={S.Time} ms={Stopwatch.GetElapsedTime(start).TotalMilliseconds:F3}"));
    }
    void ChangeLanguage()
    {
        English = !English;
        context.Settings.Set("language", Language);
        S.Notices.Clear();
        CancelDrag();
        if (report)
            Log("language " + Language);
    }
    void Leave()
    {
        playing = false;
        Game.Mouse.ShowsPointer = false;
        Game.Ui.Hud.ResetParts();
        CancelDrag();
        panel = Panel.None;
    }
    void Open(bool restart = false, Realm? requested = null)
    {
        var data = context.FileData;
        slot = data.File;
        if (slot <= 0)
        {
            Leave();
            return;
        }
        bool first = !data.Has("realm") && !data.Has(Realm.Valbois.Key());
        Realm realm = requested ?? (restart ? S.Realm : (Realm)data.Get("realm", first ? (int)Realm.Woods : 0));
        if (!Enum.IsDefined(realm))
            throw new InvalidDataException(Tr("Région inconnue", "Unknown region"));
        string key = realm.Key(), prefix = realm.Prefix();
        Colony save = restart ? null : data.Get<Colony>(key);
        if (!restart && data.Has(key) && (save == null || save.Realm != realm))
            throw new InvalidDataException(Tr("Partie illisible. Copiez la sauvegarde avant de la restaurer.", "Unreadable save. Back up your file before restoring it."));
        if (save != null && data.Get(prefix + "language", "fr") != Language)
            save.Notices.Clear();
        bool expand = save?.Grid?.Length == Mine.LegacySide * Mine.LegacySide;
        string imprint = realm.Dark() && save == null ? data.Get<string>(realm.Light().Prefix() + "imprint") : null;
        int seals = Hyrule.Shadow.Count(r => data.Get(r.Prefix() + "best", 0) > 0);
        mine = new(rules, maps[(int)realm], save, realm, imprint, seals);
        if (report)
            mine.Trace = Log;
        ticks = save == null ? 0 : data.Get(prefix + "phase", 0);
        SetSpeed(save == null ? 1 : data.Get(prefix + "lent", false) ? 0 : data.Get(prefix + "vitesse", 1));
        halfFrame = speed == 0 && data.Get(prefix + "demiPas", false);
        paused = save != null && data.Get(prefix + "pause", false);
        diagnose = exhibit = false;
        CancelDrag();
        panel = Panel.None;
        view.Zoom = view.Normal;
        view.Center(Centre);
        cursor = save == null ? NearWell(4, -2) : data.Get(prefix + "curseur", Centre);
        if (expand) cursor = Mine.ExpandCell(cursor);
        tool = save == null ? Tool.Dig : (Tool)data.Get(prefix + "outil", 0);
        int[] camera = save == null ? null : data.Get<int[]>(prefix + "cadrage");
        if (camera is { Length: 5 } && camera[3] == view.Width && camera[4] == view.Height)
        {
            view.Zoom = camera[2];
            view.X0 = camera[0] + (expand ? Mine.Padding * 16 : 0);
            view.Y0 = camera[1] + (expand ? Mine.Padding * 16 : 0);
        }
        // A held confirmation must not start digging in the new colony.
        if (!restart && requested == null) previous = Buttons.None;
        focus = repeat = heading = listOffset = nextNoise = 0;
        shelf = ShelfFor(tool);
        rosterPage = 0;
        direct = false;
        playing = true;
        Game.Mouse.ShowsPointer = true;
        planImage = null;
        if (!restart && requested == null && (first || data.Get("campaignBoard", false)))
        {
            Toggle(Panel.Realms);
            var selection = (Realm)data.Get("campaignSelection", (int)chosen);
            if (selection.OnRoute())
                chosen = selection;
        }
        foreach (var part in Enum.GetValues<HudPart>())
            Game.Ui.Hud.SetPart(part, 0, 0, true);
        Log($"Dungeon Master · emplacement {slot} · {(save == null ? "fondation" : "reprise")} · {Clock(S.Time)} · {realm}");
    }
    void Update(long frame)
    {
        if (!playing || !Game.World.IsPlaying)
            return;
        if (scene == null)
        {
            recipes = new Recipes(content, Game.Launch.Get("DM_SUBSTITUTES", "0") == "1");
            scene = new Scene(recipes);
            Log($"API {ModApi.Version}, {recipes.Poses.Count} acteurs et objets, {recipes.Textures.Count} motifs, {recipes.Missing.Count} substitutions. {string.Join(", ", recipes.Missing)}");
            if (report)
                Log(string.Join("  ", recipes.Sizes));
            if (report)
                Log($"Camera indépendante · {Game.Camera} · cellule native {Game.World.Tiles.ShownAt(Game.Link.X, Game.Link.Y)}");
        }
        if (!context.FileData.Has(S.Realm.Key()))
            Save();
        if (panel == Panel.Realms) boardTime++;
        if (TimeStopped || S.End != Result.Running)
            return;
        if (speed == 0)
        {
            halfFrame = !halfFrame;
            if (halfFrame)
                return;
        }
        ticks += Math.Max(speed, 1);
        if (ticks >= 6)
        {
            ticks -= 6;
            long then = Stopwatch.GetTimestamp();
            mine.Step();
            cost = Stopwatch.GetElapsedTime(then).TotalMilliseconds;
            metrics?.Step(cost);
            PlayEffects();
            if (S.End != Result.Running || S.Time % 100 == 0)
                Save();
            if (report && (S.Time % 300 == 0 || S.End != Result.Running))
                Log($"F{frame} t={S.Time} {S.End} puits={S.Well} or={S.Gold} réservé={S.Reserved} extrait={S.Extracted} déposé={S.Deposited} acteurs={S.People.Count} repas={S.Meals} pertes={S.FriendlyLost}/{S.HumanLost} vagues={S.Wave}");
        }
    }
    void Paint(UiPainter p)
    {
        if (direct && !playing)
        {
            Title(p);
            return;
        }
        if (!playing || (!Game.World.IsPlaying && !engineMenu) || scene == null)
            return;
        long before = metrics == null ? 0 : Stopwatch.GetTimestamp();
        origin = p.GamePoint(0, 0);
        scale = (p.GamePoint(256, 256) - origin) / 256f;
        var area = PlayArea(p);
        if (report && playArea != area)
            Log($"HUD {p.Width}x{p.Height} play={area.X},{area.Y},{area.Width},{area.Height}");
        playArea = area;
        view.Resize(area.Width, area.Height);
        p.Fill(new(0, 0, p.Width, p.Height), new Color(14, 12, 21));
        if (panel == Panel.Realms && !exhibit)
        {
            CampaignScreen(p);
            return;
        }
        var image = scene.Draw(mine, view, ticks, tool, cursor, anchor, heading, anchor >= 0);
        p.Pixels(image.W, image.H, image.Bits, new(area.X + view.OffsetX, area.Y + view.OffsetY,
            image.W * view.Zoom, image.H * view.Zoom));
        long hudStart = metrics == null ? 0 : Stopwatch.GetTimestamp();
        Hud(p);
        if (!engineMenu)
            metrics?.Observe(mine, before, hudStart);
    }
}
