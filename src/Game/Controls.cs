using Triforge.Api;
using Tool = ValboisDungeon.Core.Tool;
using Triforge.Presentation.Ui;
using Microsoft.Xna.Framework;
using Keys = Microsoft.Xna.Framework.Input.Keys;
using ValboisDungeon.Core;
using static ValboisDungeon.Core.Grid;

namespace ValboisDungeon;

public sealed partial class ValboisDungeonMod
{
    enum Panel
    {
        None, Rooms, Defence, Well, Info, Help, Confirm, Shortcuts, Realms, War, Plans, Bestiary
    }
    Panel panel;
    Tool tool;
    int cursor = -1, anchor = -1, heading, selected = -1, focus;
    int lastX = -1, lastY = -1, repeat;
    Buttons previous;
    bool mouseDrag, secondary, dragged;
    readonly List<(Rectangle rect, Action run)> targets = [];
    readonly List<Rectangle> covers = [];
    static readonly Tool[] tools = [Tool.Dig, Tool.Treasury, Tool.Dorm, Tool.Coop, Tool.Yard, Tool.Forge, Tool.Archive, Tool.Wall, Tool.Door, Tool.Spikes, Tool.Turret, Tool.Seal, Tool.Fix, Tool.Rally, Tool.Inspect, Tool.Priority, Tool.Cancel, Tool.Sell];
    int galleryClock;
    readonly Dictionary<string, ModControl> commands = [];
    string KeyText(string key) => commands[key].KeyboardText + " / " + commands[key].ControllerText;
    void Controls()
    {
        void KeyAction(string key, string label, Keys button, Action action, string pad = null)
        {
            // En 14.33 le résolveur des touches par défaut reparcourt récursivement chaque
            // touche précédente. Limiter les valeurs implicites et fixer les autres une seule fois,
            // avec le contrôle des conflits du SDK, sans toucher aux choix existants du joueur.
            var input = ControlInput.OfKey(button);
            bool implicitKey = key == "guide" || key == "pause";
            var ctl = context.AddControl(key, label, label, implicitKey ? input : null, pad == null ? null : ControlInput.OfController(pad));
            if (!implicitKey && !context.Settings.Has($"control.{key}.keyboard"))
                ctl.Set(input);
            commands[key] = ctl;
            if (report)
                Log($"commande {key} = {ctl.KeyboardText} / {ctl.ControllerText}");
            ctl.Pressed.Subscribe(() =>
            {
                if (!playing || !Game.World.IsPlaying || engineMenu)
                    return;
                bool travel = key is "cartes" or "miroir";
                bool info = panel != Panel.Realms && key is "guide" or "conseil";
                if (travel || S.End == Result.Running && (!StrategyOpen || info))
                    action();
            });
        }
        for (int i = 0; i < 7; i++)
        {
            var which = tools[i];
            KeyAction($"outil{i}", Label(which), Keys.D1 + i, () => Choose(which));
        }
        KeyAction("conseil", Tr("Conseil de guerre", "War table"), Keys.D0, () => Toggle(Panel.War));
        KeyAction("miroir", Tr("Miroir magique", "Magic Mirror"), Keys.Y, ShowMirror);
        KeyAction("cartes", Tr("Carte du monde", "World map"), Keys.D9, () => Toggle(Panel.Realms));
        KeyAction("pont", Label(Tool.Bridge), Keys.D8, () =>
        {
            if (S.Realm.Crossings())
                Choose(Tool.Bridge);
            else
                Says(Tr("Un pont nécessite de l'eau ou de la lave", "Bridges need water or lava"));
        });
        KeyAction("inspection", Tr("Inspecter", "Inspect"), Keys.I, () => Choose(Tool.Inspect));
        KeyAction("defense", Tr("Défendre", "Defend"), Keys.F, () => Toggle(Panel.Defence));
        KeyAction("ralliement", Tr("Rallier", "Rally"), Keys.R, () => Choose(Tool.Rally));
        KeyAction("fantome", Tr("Chevalier fantôme", "Phantom Knight"), Keys.End, () => SelectPower(Mine.PhantomPower));
        KeyAction("priorite", Tr("Priorité", "Priority"), Keys.U, () => Choose(Tool.Priority));
        KeyAction("annuler", Tr("Annuler un chantier", "Cancel job"), Keys.B, () => Choose(Tool.Cancel));
        KeyAction("vendre", Tr("Vendre", "Sell"), Keys.L, () => Choose(Tool.Sell));
        KeyAction("puits", Tr("Puits", "Well"), Keys.W, () => Toggle(Panel.Well));
        KeyAction("guide", "Guide", Keys.H, () => Toggle(Panel.Help));
        KeyAction("pause", Tr("Pause tactique", "Tactical pause"), Keys.Space, () => paused = !paused);
        KeyAction("vitesse", Tr("Vitesse", "Speed"), Keys.T, CycleSpeed);
        KeyAction("vague", Tr("Appeler l'assaut", "Call next wave"), Keys.N, () =>
        {
            // A single keypress must never release a protected first wave.
            if (mine.Protected)
            {
                if (panel != Panel.Defence)
                    Toggle(Panel.Defence);
            }
            else
                mine.CallWave();
        });
        KeyAction("orienter", Tr("Orienter", "Rotate"), Keys.O, Rotate);
        KeyAction("rapprocher", Tr("Zoom avant", "Zoom in"), Keys.PageUp, () => Zoom(1), "R2");
        KeyAction("eloigner", Tr("Zoom arrière", "Zoom out"), Keys.PageDown, () => Zoom(-1), "L2");
        KeyAction("recentrer", Tr("Recentrer", "Recenter"), Keys.Home, () => Focus(Centre));
        KeyAction("sauver", Tr("Sauvegarder", "Save"), Keys.K, () => { Save(); Says(Tr("Partie sauvegardée", "Game saved")); });
        KeyAction("diagnostic", Tr("Diagnostic", "Diagnostics"), Keys.G, () => mine.Debug = diagnose = !diagnose);
        KeyAction("galerie", Tr("Galerie du diagnostic", "Debug gallery"), Keys.J, () => { if (diagnose || exhibit) exhibit = !exhibit; });
    }
    void Choose(Tool mode)
    {
        tool = mode;
        shelf = ShelfFor(mode);
        panel = Panel.None;
        CancelDrag();
        if (report)
            Log("outil " + mode);
    }
    void Focus(int p)
    {
        if (!Valid(p))
            return;
        cursor = p;
        view.Center(p);
    }
    void Zoom(int step)
    {
        if (Valid(cursor))
            view.Change(step, view.ScreenX(cursor), view.ScreenY(cursor));
        else
            view.Change(step, view.Width / 2, view.Height / 2);
        if (report)
            Log($"zoom {view.Zoom}x");
    }
    void Rotate()
    {
        int p = panel == Panel.Info ? selected : cursor;
        if (Valid(p) && mine.C[p].Device == Device.Turret)
            mine.C[p].Facing = (mine.C[p].Facing + 1) % 4;
        else
            heading = (heading + 1) % 4;
    }
    void Says(string text) => mine.Say(text, cursor);
    void Toggle(Panel next)
    {
        CancelDrag();
        focus = 0;
        panel = panel == next ? Panel.None : next;
        if (panel == Panel.Realms)
            BeginBoard();
        if (panel == Panel.Plans)
            planImage = null;
        if (report)
            Log($"panneau {panel}");
    }
    void CancelDrag()
    {
        mouseDrag = false;
        anchor = -1;
        secondary = false;
    }
    void Back()
    {
        if (exhibit)
        {
            exhibit = false;
            return;
        }
        if (anchor >= 0)
        {
            CancelDrag();
            return;
        }
        if (panel == Panel.Bestiary)
        {
            Toggle(bookParent);
            focus = bookReturnFocus;
            return;
        }
        if (panel != Panel.None)
        {
            panel = Panel.None;
            if (report)
                Log("panneau None");
            return;
        }
        Choose(Tool.Inspect);
    }
    void Commit(int p)
    {
        if (p < 0 || anchor < 0)
        {
            CancelDrag();
            return;
        }
        int start = anchor;
        CancelDrag();
        if (tool == Tool.Inspect || (tool == Tool.Dig && mine.C[p].Land == Ground.Well && p == start))
        {
            if (report)
                Log($"inspection {X(p)},{Y(p)} zoom={view.Zoom}");
            inspectId = mine.AtCell[p]?.Id ?? 0;
            selected = p;
            panel = mine.C[p].Land == Ground.Well ? Panel.Well : Panel.Info;
            focus = 0;
            return;
        }
        if (Mine.PowerLane(tool) >= 0)
        {
            var cast = mine.OrderAt(p, tool);
            if (cast.Ok)
            {
                bool summoned = tool == Tool.Phantom;
                Choose(Tool.Inspect);
                if (summoned)
                    shelf = Shelf.Powers;
            }
            else
                Says(cast.Text);
            return;
        }
        var (n,reason) = mine.OrderArea(start,p,tool,heading);
        if (reason != null)
            Says((n > 0 ? (English ? $"{n} accepted · " : $"{n} retenu(s) · ") : "") + reason);
    }
    void Input(InputArgs e)
    {
        if (!playing)
        {
            StartInput(e);
            return;
        }
        if (!Game.World.IsPlaying)
            return;
        Buttons held = e.Held;
        e.Held = Buttons.None;
        Buttons pressed = held & ~previous, up = previous & ~held;
        previous = held;
        var mouse = Game.Mouse;
        int x = (int)Math.Round(origin.X + mouse.PictureX * scale.X), y = (int)Math.Round(origin.Y + mouse.PictureY * scale.Y);
        bool over = mouse.IsOver && scale.X > 0;
        bool moved = over && (x != lastX || y != lastY);
        if (moved || mouse.Left.IsPressed)
            mouseActive = over;
        if (!over || pressed != Buttons.None)
            mouseActive = false;
        if (!over && (mouseDrag || secondary))
            CancelDrag();
        if (over)
        {
            if (mouse.Right.IsPressed)
            {
                secondary = true;
                dragged = false;
                anchor = -1;
                mouseDrag = false;
            }
            if (secondary && mouse.Right.IsHeld && moved && lastX >= 0 && !mouse.Right.IsPressed && panel == Panel.None && !exhibit)
            {
                int dx = (int)Math.Round((lastX - x) / (float)view.Zoom), dy = (int)Math.Round((lastY - y) / (float)view.Zoom);
                if (dx != 0 || dy != 0)
                {
                    view.Pan(dx, dy);
                    dragged = true;
                }
            }
            if (secondary && mouse.Right.IsReleased)
            {
                secondary = false;
                if (!dragged)
                    Back();
            }
            lastX = x;
            lastY = y;
        }
        if ((pressed & Buttons.B) != 0)
        {
            Back();
            return;
        }
        if (exhibit)
            galleryClock++;
        bool blocked = covers.Any(r => r.Contains(x, y));
        if (over && mouse.Left.IsPressed && blocked)
        {
            if (panel == Panel.War && warMap.Contains(x, y))
            {
                Back();
                Focus(MapTile(x, y));
                return;
            }
            var button = targets.LastOrDefault(b => b.rect.Contains(x, y));
            CancelDrag();
            button.run?.Invoke();
            return;
        }
        if (exhibit)
            return;
        if (panel == Panel.Realms)
        {
            BoardInput(pressed);
            return;
        }
        if (panel == Panel.Bestiary)
        {
            BookInput(pressed);
            if (over && mouse.Left.IsPressed && !blocked)
                Back();
            return;
        }
        if (S.End == Result.Running && !StrategyOpen)
        {
            if ((pressed & Buttons.Start) != 0)
                paused = !paused;
            if ((pressed & Buttons.Select) != 0)
                CycleSpeed();
            if ((pressed & Buttons.X) != 0)
                Toggle(Panel.Well);
        }
        if (panel != Panel.None || S.End != Result.Running)
        {
            if ((pressed & (Buttons.Down | Buttons.Right)) != 0)
                focus++;
            if ((pressed & (Buttons.Up | Buttons.Left)) != 0)
                focus--;
            if ((pressed & Buttons.A) != 0 && targets.Count > 0)
                targets[(focus % targets.Count + targets.Count) % targets.Count].run();
            if (over && mouse.Left.IsPressed && !blocked)
            {
                panel = Panel.None;
                return;
            }
            return;
        }
        if (over && !blocked && !secondary)
        {
            if (mouse.Wheel != 0)
            {
                view.Change(Math.Sign(mouse.Wheel), x - playArea.X, y - playArea.Y);
                if (report)
                    Log($"zoom {view.Zoom}x");
            }
            if (moved || mouse.Left.IsPressed || mouseDrag)
                cursor = view.CellAt(x - playArea.X, y - playArea.Y);
            if (mouse.Left.IsPressed && cursor >= 0)
            {
                anchor = cursor;
                mouseDrag = true;
            }
            if (mouse.Left.IsReleased && mouseDrag)
                Commit(cursor);
        }
        else if (mouseDrag && mouse.Left.IsReleased)
            CancelDrag();
        if ((pressed & Buttons.Y) != 0)
        {
            if (tool == Tool.Turret || Valid(cursor) && mine.C[cursor].Device == Device.Turret)
                Rotate();
            else
                Toggle(Panel.Shortcuts);
            return;
        }
        if ((pressed & (Buttons.L | Buttons.R)) != 0)
            Choose(tools[(Array.IndexOf(tools, tool) + tools.Length + ((pressed & Buttons.L) != 0 ? -1 : 1)) % tools.Length]);
        const Buttons dirs = Buttons.Left | Buttons.Right | Buttons.Up | Buttons.Down;
        if ((held & dirs) == 0)
            repeat = 0;
        else if ((pressed & dirs) != 0 || --repeat <= 0)
        {
            repeat = (pressed & dirs) != 0 ? 14 : 5;
            int d = (held & Buttons.Left) != 0 ? 3 : (held & Buttons.Right) != 0 ? 1 : (held & Buttons.Up) != 0 ? 0 : 2;
            int q = Valid(cursor) ? Next(cursor, d) : Centre;
            if (q >= 0)
                cursor = q;
            int sx = view.ScreenX(cursor), sy = view.ScreenY(cursor);
            int pad = view.Width * 21 / 100, top = view.Height / 4;
            view.Pan((sx - Math.Clamp(sx, pad, view.Width - pad)) / view.Zoom, (sy - Math.Clamp(sy, top, view.Height - top)) / view.Zoom);
        }
        if ((pressed & Buttons.A) != 0 && Valid(cursor))
            anchor = cursor;
        if ((up & Buttons.A) != 0 && !mouseDrag && anchor >= 0)
            Commit(cursor);
    }
    static string Label(Tool t) => t switch
    {
        Tool.Dig => Tr("Creuser", "Dig"),
        Tool.Dorm => Tr("Dortoir", "Dormitory"),
        Tool.Treasury => Tr("Trésorerie", "Treasury"),
        Tool.Coop => Tr("Poulailler", "Chicken coop"),
        Tool.Yard => Tr("Entraînement", "Training yard"),
        Tool.Forge => Tr("Atelier", "Workshop"),
        Tool.Archive => Tr("Bibliothèque", "Library"),
        Tool.Wall => Tr("Mur renforcé", "Fortified wall"),
        Tool.Door => Tr("Porte", "Door"),
        Tool.Spikes => Tr("Pointes", "Spikes"),
        Tool.Turret => Tr("Statue", "Turret"),
        Tool.Seal => Tr("Sceau", "Seal"),
        Tool.Inspect => Tr("Inspecter", "Inspect"),
        Tool.Rally => Tr("Rallier", "Rally"),
        Tool.Priority => Tr("Priorité", "Priority"),
        Tool.Sell => Tr("Vendre", "Sell"),
        Tool.Fix => Tr("Réparer", "Repair"),
        Tool.Claim => Tr("Revendiquer", "Claim"),
        Tool.Cinder => RuneName(0),
        Tool.Mend => RuneName(2),
        Tool.Phantom => RuneName(Mine.PhantomPower),
        Tool.Bridge => Tr("Pont", "Bridge"),
        _ => Tr("Annuler", "Cancel")
    };
}
