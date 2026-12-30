using Triforge.Api;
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
        None, Rooms, Defence, Well, Info, Help, Confirm, Shortcuts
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
            ctl.Pressed.Subscribe(() => { if (playing && Game.World.IsPlaying) action(); });
        }
        for (int i = 0; i < 7; i++)
        {
            var which = tools[i];
            KeyAction($"outil{i}", Label(which), Keys.D1 + i, () => Choose(which));
        }
        KeyAction("inspection", "Inspecter", Keys.I, () => Choose(Tool.Inspect));
        KeyAction("defense", "Défendre", Keys.F, () => Toggle(Panel.Defence));
        KeyAction("ralliement", "Rallier", Keys.R, () => Choose(Tool.Rally));
        KeyAction("priorite", "Priorité", Keys.U, () => Choose(Tool.Priority));
        KeyAction("annuler", "Annuler un chantier", Keys.B, () => Choose(Tool.Cancel));
        KeyAction("vendre", "Vendre", Keys.L, () => Choose(Tool.Sell));
        KeyAction("puits", "Puits", Keys.W, () => Toggle(Panel.Well));
        KeyAction("guide", "Guide", Keys.H, () => Toggle(Panel.Help));
        KeyAction("pause", "Pause tactique", Keys.Space, () => paused = !paused);
        KeyAction("vitesse", "Vitesse", Keys.T, () => speed = 3 - speed);
        KeyAction("vague", "Appeler l'assaut", Keys.N, () => mine.CallWave());
        KeyAction("orienter", "Orienter", Keys.O, Rotate);
        KeyAction("rapprocher", "Zoom avant", Keys.PageUp, () => Zoom(1), "R2");
        KeyAction("eloigner", "Zoom arrière", Keys.PageDown, () => Zoom(-1), "L2");
        KeyAction("recentrer", "Recentrer", Keys.Home, () => Focus(Centre));
        KeyAction("sauver", "Sauvegarder", Keys.K, () => { Save(); Says("Partie sauvegardée"); });
        KeyAction("diagnostic", "Diagnostic", Keys.G, () => mine.Debug = diagnose = !diagnose);
        KeyAction("galerie", "Galerie du diagnostic", Keys.J, () => { if (diagnose || exhibit) exhibit = !exhibit; });
    }
    void Choose(Tool mode)
    {
        tool = mode;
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
        int n = 0;
        string reason = null;
        foreach (int q in Box(tool == Tool.Rally ? p : start, p))
        {
            var chk = mine.OrderAt(q, tool, heading);
            if (chk.Ok)
                n++;
            else
                reason ??= chk.Text;
        }
        if (reason != null)
            Says((n > 0 ? $"{n} retenu(s) · " : "") + reason);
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
            var button = targets.LastOrDefault(b => b.rect.Contains(x, y));
            CancelDrag();
            button.run?.Invoke();
            return;
        }
        if (exhibit)
            return;
        if ((pressed & Buttons.Start) != 0)
            paused = !paused;
        if ((pressed & Buttons.Select) != 0)
            speed = 3 - speed;
        if ((pressed & Buttons.X) != 0)
            Toggle(Panel.Well);
        if (S.End != Result.Running)
        {
            if ((pressed & Buttons.A) != 0)
            {
                Open(true);
                Save();
            }
            return;
        }
        if (panel != Panel.None)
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
                view.Change(Math.Sign(mouse.Wheel), x, y);
                if (report)
                    Log($"zoom {view.Zoom}x");
            }
            if (moved || mouse.Left.IsPressed || mouseDrag)
                cursor = view.CellAt(x, y);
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
        Tool.Dig => "Creuser",
        Tool.Dorm => "Dortoir",
        Tool.Treasury => "Trésorerie",
        Tool.Coop => "Poulailler",
        Tool.Yard => "Entraînement",
        Tool.Forge => "Atelier",
        Tool.Archive => "Bibliothèque",
        Tool.Wall => "Mur renforcé",
        Tool.Door => "Porte",
        Tool.Spikes => "Pointes",
        Tool.Turret => "Statue",
        Tool.Seal => "Sceau",
        Tool.Inspect => "Inspecter",
        Tool.Rally => "Rallier",
        Tool.Priority => "Priorité",
        Tool.Sell => "Vendre",
        Tool.Fix => "Réparer",
        Tool.Claim => "Revendiquer",
        _ => "Annuler"
    };
}
