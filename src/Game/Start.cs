using Triforge.Api;
using Triforge.Presentation.Ui;
using Microsoft.Xna.Framework;
using ValboisDungeon.Core;
using ValboisDungeon.Art;

namespace ValboisDungeon;

public sealed partial class ValboisDungeonMod
{
    // Le lanceur dédié peut ouvrir l'emplacement 1 d'un profil neuf ou de cette colonie.
    // Les profils qui contiennent une autre aventure gardent leur sélection de fichiers native.
    bool direct, creating;
    int startFrames, selectFrames, nameFrames;
    void Startup()
    {
        direct = Game.Launch.Get("DM_DIRECT") == "1" && Game.Launch.Get("TF_TESTHERE") == null;
        Game.Ui.Title.Replace(Title);
        Game.Events.FileSelect.Opened.Subscribe(_ =>
        {
            selectFrames = 0;
            if (playing)
                Leave();
        });
    }
    void StartInput(InputArgs e)
    {
        if (!direct || playing)
            return;
        if (++startFrames > 620)
        {
            direct = false;
            Log(Tr("Choix manuel de l'emplacement", "Manual slot selection"));
            return;
        }
        if (Game.World.Module == GameModule.Intro)
        {
            e.Held = Buttons.None;
            if (startFrames > 14)
                Game.Ui.Title.ToFileSelect();
        }
        if (Game.World.Module == GameModule.FileSelect)
        {
            e.Held = Buttons.None;
            if (++selectFrames < 32 || selectFrames % 15 != 2)
                return;
            if (Game.Ui.FileSelect.Cursor != 0 || (!creating && Game.Ui.FileSelect.FileExists(1) &&
                context.FileData.GetOf(1, "dungeonMaster", 0) != 1))
            {
                direct = false;
                return;
            }
            e.Held = Buttons.Start;
        }
        if (Game.World.Module == GameModule.NamePlayer)
        {
            creating = true;
            nameFrames++;
            e.Held = nameFrames == 75 ? Buttons.A : nameFrames > 83 && nameFrames % 15 == 0 ? Buttons.Start : Buttons.None;
        }
    }
    string emblem, badge;
    void Medallion(UiPainter p, Rectangle dest)
    {
        emblem ??= context.PathOf("package/icon.png");
        badge ??= context.PathOf("Content/medal.png");
        p.Photo(dest.Width <= 120 ? badge : emblem, dest);
    }
    Pixel frontispiece;
    void Title(UiPainter p)
    {
        frontispiece ??= Insignia.Title();
        p.Fill(new(0, 0, p.Width, p.Height), new Color(9, 9, 24));
        int factor = Math.Max(1, Math.Min(p.Width / 320, p.Height / 180));
        int w = factor * 320, h = factor * 180, x = (p.Width - w) / 2, y = (p.Height - h) / 2;
        p.Pixels(320, 180, frontispiece.Bits, new(x, y, w, h));
        Medallion(p, new(x + 120 * factor, y + 8 * factor, 80 * factor, 80 * factor));
        var g = new Brush(this, p, new Rectangle(0, 0, p.Width, p.Height));
        float cy = (y + 137 * factor) / g.Scale;
        string prompt = direct ? Tr("Les deux mondes d'Hyrule", "Two worlds of Hyrule") : (English ? $"{Binding(Buttons.Start)}     Choose a save slot" : $"{Binding(Buttons.Start)}     Choisir une partie");
        g.Text(prompt, g.W / 2, cy, g.W * .46f, 24, Cream, true);
        if (direct)
        {
            float len = Math.Min(1, startFrames / 188f);
            g.Fill(g.W / 2 - 86, cy + 40, 172, 3, Night);
            g.Fill(g.W / 2 - 86, cy + 40, 172 * len, 3, Jade);
        }
    }
}
