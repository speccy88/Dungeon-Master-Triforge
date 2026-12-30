using System.Diagnostics;
using Triforge.Api;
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
    public override Version Version => new(1, 1, 0);
    public override string Author => "Valbois";
    public override string Description => "Dig for rupees, raise monsters and defend two underground colonies. Build bridges in Ember Rift and plan four waves at the war table. Single-player, English and French. Use a separate profile.";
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
    int ticks, speed = 1, slot;
    double cost;
    Vector2 origin, scale;
    public override void Load(ModContext ctx)
    {
        context = ctx;
        English = Game.Launch.Get("DM_LANG", ctx.Settings.Get("language", "en")) != "fr";
        content = ctx.PathOf("Content");
        rules = Rules.Load(content);
        maps = new[] { "valbois.map", "rift.map" }.Select(name => File.ReadAllLines(Path.Combine(content, name))).ToArray();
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
    // Preserve every original Valbois key. A second colony and its camera live in
    // the same Triforge file. Only the active mine is stepped or written.
    static string ColonyKey(Realm realm) => realm == Realm.Rift ? "faille" : "colonie";
    static string Prefix(Realm realm) => realm == Realm.Rift ? "rift_" : "";
    public override void OnSaving(ModFileData data)
    {
        if (playing && data.File == slot)
            Write(data);
    }
    void Write(ModFileData data)
    {
        data.Set("dungeonMaster", 1);
        string prefix = Prefix(S.Realm);
        data.Set("realm", (int)S.Realm);
        data.Set(ColonyKey(S.Realm), S);
        data.Set(prefix + "status", new[] { S.Time, S.Well, S.Wave, (int)S.End });
        if (S.End == Result.Won)
            data.Set(prefix + "best", Math.Max(data.Get(prefix + "best", 0), Stars));
        data.Set(prefix + "language", Language);
        data.Set(prefix + "phase", ticks);
        data.Set(prefix + "vitesse", speed);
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
        Realm realm = requested ?? (restart ? S.Realm : data.Get("realm", 0) == 1 ? Realm.Rift : Realm.Valbois);
        string key = ColonyKey(realm), prefix = Prefix(realm);
        Colony save = restart ? null : data.Get<Colony>(key);
        if (!restart && data.Has(key) && (save == null || save.Realm != realm))
            throw new InvalidDataException(Tr("Partie illisible. Copiez la sauvegarde avant de la restaurer.", "Unreadable save. Back up your file before restoring it."));
        if (save != null && data.Get(prefix + "language", "fr") != Language)
            save.Notices.Clear();
        mine = new(rules, maps[(int)realm], save, realm);
        if (report)
            mine.Trace = Log;
        ticks = save == null ? 0 : data.Get(prefix + "phase", 0);
        speed = save == null ? 1 : data.Get(prefix + "vitesse", 1);
        paused = save != null && data.Get(prefix + "pause", false);
        diagnose = exhibit = false;
        CancelDrag();
        panel = Panel.None;
        view.Zoom = view.Normal;
        view.Center(Centre);
        cursor = save == null ? At(20, 14) : data.Get(prefix + "curseur", Centre);
        tool = save == null ? Tool.Dig : (Tool)data.Get(prefix + "outil", 0);
        int[] camera = save == null ? null : data.Get<int[]>(prefix + "cadrage");
        if (camera is { Length: 5 } && camera[3] == view.Width && camera[4] == view.Height)
        {
            view.Zoom = camera[2];
            view.X0 = camera[0];
            view.Y0 = camera[1];
        }
        previous = Buttons.None;
        focus = repeat = heading = listOffset = nextNoise = 0;
        goalsHidden = false;
        direct = false;
        playing = true;
        Game.Mouse.ShowsPointer = true;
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
        if (!context.FileData.Has(ColonyKey(S.Realm)))
            Save();
        if (TimeStopped || S.End != Result.Running)
            return;
        ticks += speed;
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
        view.Resize(p.Width, p.Height);
        var image = scene.Draw(mine, view, ticks, tool, cursor, anchor, heading, anchor >= 0);
        p.Fill(new(0, 0, p.Width, p.Height), new Color(14, 12, 21));
        p.Pixels(image.W, image.H, image.Bits, new(view.OffsetX, view.OffsetY, image.W * view.Zoom, image.H * view.Zoom));
        Hud(p);
        if (!engineMenu)
            metrics?.Observe(mine, before);
    }
}
