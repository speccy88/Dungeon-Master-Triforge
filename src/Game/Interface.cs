using Microsoft.Xna.Framework;
using Triforge.Presentation.Ui;
using ValboisDungeon.Art;
namespace ValboisDungeon;

public sealed partial class ValboisDungeonMod
{
    static readonly Color Shadow = new(13, 11, 21), PanelBack = new(25, 24, 37), PanelLight = new(44, 41, 57),
        Sea = new(32, 67, 72), Night = new(18, 32, 41), Jade = new(93, 224, 195), Cream = new(253, 239, 209),
        Gold = new(255, 199, 100), Edge = new(150, 104, 64), Soft = new(196, 186, 175), Red = new(255, 115, 102),
        Lilac = new(208, 158, 255), Blue = new(116, 204, 251);
    static readonly Color[] lanes = [new(253, 151, 95), Blue, Lilac];
    readonly Dictionary<(Plate, int, int, int, int), Pixel> plates = [];
    Pixel dialScale;
    int surfaceWidth, surfaceHeight;

    // GameMouse accepts presses only over GameView. Center the board, camera,
    // HUD and its hit targets on that same picture for letterboxed profiles.
    // Ignore the one-pixel rounding margins from scaling the console output.
    static Rectangle PlayArea(UiPainter p)
    {
        var window = new Rectangle(0, 0, p.Width, p.Height);
        var picture = Rectangle.Intersect(p.GameView, window);
        if (picture.Width == 0 || picture.Height == 0)
            return window;
        int x = Math.Min(picture.Left, p.Width - picture.Right);
        int y = Math.Min(picture.Top, p.Height - picture.Bottom);
        window.Inflate(x > 2 ? -x : 0, y > 2 ? -y : 0);
        return window;
    }

    // L'interface a sa propre échelle. Les cibles mémorisent exactement les rectangles peints.
    sealed class Brush(ValboisDungeonMod owner, UiPainter painter, Rectangle area)
    {
        public bool Obscured;
        Rail rail;
        public void Begin(Rail strip, float y, float h)
        {
            rail = strip;
            rail.Begin(R(0, y, W, h));
        }
        public void Flush()
        {
            rail.Flush(P, Math.Max(1, U(1)));
            rail = null;
        }
        void Image(Pixel p, Rectangle r)
        {
            if (rail != null)
                rail.Stamp(p, r);
            else
                P.Pixels(p.W, p.H, p.Bits, r);
        }
        public readonly UiPainter P = painter;
        public readonly Rectangle Bounds = area;
        public readonly float Scale = Math.Min(area.Width / 1160f, area.Height / 720f);
        public float W => Bounds.Width / Scale;
        public float H => Bounds.Height / Scale;
        public int U(float n) => (int)Math.Round(n * Scale);
        public Rectangle R(float x, float y, float w, float h) =>
            new(Bounds.X + U(x), Bounds.Y + U(y), U(x + w) - U(x), U(y + h) - U(y));
        public Vector2 V(float x, float y) => new(Bounds.X + U(x), Bounds.Y + U(y));
        public void Photo(string path, Rectangle area, Rectangle source)
        {
            if (rail != null)
                rail.Overlay(new(area, Color.White, Photo: path, Source: source));
            else
                P.Photo(path, area, source);
        }
        public void Fill(float x, float y, float w, float h, Color c)
        {
            if (w <= 0 || h <= 0)
                return;
            var r = R(x, y, w, h);
            if (rail != null)
                rail.Overlay(new(r, c));
            else
                P.Fill(r, c);
        }
        public void Frame(float x, float y, float w, float h, Color c, int n = 1)
        {
            var r = R(x, y, w, h);
            int line = Math.Max(1, U(n));
            if (rail != null)
                rail.Overlay(new(r, c, line));
            else
                P.Frame(r, c, line);
        }
        public void Line(float x, float y, float u, float v, Color c, float t = 1) => P.Line(V(x, y), V(u, v), Math.Max(1, t * Scale), c);
        public void Rule(float x, float y, float w)
        {
            Fill(x, y, w, 1, Shadow);
            Fill(x, y + 1, w, 1, Edge * .48f);
        }
        public void Jewel(float x, float y, Color col, int r = 3)
        {
            for (int d = -r; d <= r; d++)
            {
                int w = r - Math.Abs(d);
                Fill(x - w, y + d, 2 * w + 1, 1, d < 0 ? col : Color.Lerp(col, Edge, .4f));
            }
            Fill(x - 1, y - 1, 2, 2, Cream);
        }
        public void Block(float x, float y, float w, float h) => owner.covers.Add(R(x, y, w, h));
        public bool Hot(float x, float y, float w, float h) => !Obscured && owner.mouseActive && R(x, y, w, h).Contains(owner.lastX, owner.lastY);
        public void Box(float x, float y, float w, float h, bool light = false, bool cover = true)
        {
            if (cover)
                Block(x, y, w, h);
            Fill(x + 4, y + 6, w - 3, h - 1, Color.Black * .42f);
            Fill(x + 3, y, w - 6, h, Shadow);
            Fill(x, y + 3, w, h - 6, Shadow);
            Fill(x + 4, y + 4, w - 8, h - 8, PanelBack * .978f);
            Frame(x + 2, y + 2, w - 4, h - 4, light ? Gold : Edge);
            Fill(x + 4, y + 4, w - 8, 2, light ? Edge : PanelLight);
            Fill(x + 7, y + 2, w - 14, 1, light ? Cream : Gold * .6f);
            Fill(x + 4, y + h - 6, w - 8, 1, Shadow);
            foreach (float d in new[] { x + 5, x + w - 8 })
                foreach (float e in new[] { y + 5, y + h - 8 })
                {
                    Fill(d, e, 3, 3, Edge);
                    Fill(d, e, 2, 1, Gold);
                }
        }
        public void Text(string text, float x, float y, float width, float size = 17, Color? color = null, bool center = false, bool title = false)
        {
            if (string.IsNullOrWhiteSpace(text) || width <= 0)
                return;
            text = text.Replace('’', '\'').Replace('—', '-').Replace('–', '-').Replace('×', 'x');
            var font = title ? UiTextSize.Title : size > 23 ? UiTextSize.Large : size < 18 ? UiTextSize.Small : UiTextSize.Normal;
            var raw = P.Measure(text, font);
            float zoom = Math.Min(Scale * size / (title ? 32f : font == UiTextSize.Large ? 30f : font == UiTextSize.Small ? 20f : 22f) / P.S, Scale * width / Math.Max(1, raw.X));
            float left = Bounds.X + U(x) - (center ? raw.X * zoom / 2 : 0);
            int top = Bounds.Y + U(y);
            if (rail != null)
            {
                rail.Overlay(new(new((int)MathF.Round(left), top, 0, 0), color ?? Cream,
                    Text: text, Font: font, Zoom: zoom));
                return;
            }
            P.Text(text, MathF.Round(left), top + Math.Max(1, U(1)), Shadow * .9f, font, zoom);
            P.Text(text, MathF.Round(left), top, color ?? Cream, font, zoom);
        }
        public void Icon(string key, float cx, float cy, float size = 40)
        {
            var i = Emblems.Icon(key);
            Image(i, R(cx - size / 2, cy - size / 2, size, size));
        }
        // UiPainter.Pixels rounds an enlarged sprite to whole multiples.
        // Prepare fractional sizes once so every edge lands on its hit box.
        static bool Fits(Pixel p, Rectangle r) => p.W > r.Width || p.H > r.Height ||
            r.Width % p.W == 0 && r.Height % p.H == 0 && r.Width / p.W == r.Height / p.H;
        public static void ScaleInto(Pixel src, Pixel dest)
        {
            for (int j = 0; j < dest.H; j++)
                for (int i = 0; i < dest.W; i++)
                    dest.Bits[j * dest.W + i] = src.Bits[j * src.H / dest.H * src.W + i * src.W / dest.W];
        }
        public void Raster(Pixel p, Rectangle r)
        {
            if (!Fits(p, r))
            {
                if (owner.dialScale?.W != r.Width || owner.dialScale.H != r.Height)
                    owner.dialScale = new(r.Width, r.Height);
                ScaleInto(p, owner.dialScale);
                p = owner.dialScale;
            }
            Image(p, r);
        }
        public void Metal(Plate style, float x, float y, float w, float h)
        {
            var r = R(x, y, w, h);
            var key = (style, (int)Math.Round(w), (int)Math.Round(h), r.Width, r.Height);
            if (!owner.plates.TryGetValue(key, out var p))
            {
                p = Metalwork.Paint(style, key.Item2, key.Item3);
                if (!Fits(p, r))
                {
                    var resized = new Pixel(r.Width, r.Height);
                    ScaleInto(p, resized);
                    p = resized;
                }
                owner.plates.Add(key, p);
            }
            Image(p, r);
        }
        public void Sprite(Pixel i, float cx, float cy, float size)
        {
            if (i == null)
                return;
            float factor = size / Math.Max(i.W, i.H);
            if (factor >= 2)
                factor = MathF.Floor(factor);
            float w = i.W * factor, h = i.H * factor;
            Image(i, R(cx - w / 2, cy - h / 2, w, h));
        }
        public void Bar(float x, float y, float w, int value, int max, Color c, float h = 7)
        {
            Fill(x, y, w, h, Shadow);
            float len = (w - 2) * Math.Clamp(value / (float)Math.Max(1, max), 0, 1);
            Fill(x + 1, y + 1, len, h - 2, c);
            Fill(x + 1, y + 1, len, 1, Cream * .64f);
        }
        public bool Hit(float x, float y, float w, float h, Action action)
        {
            if (Obscured)
                return false;
            bool active = Hot(x, y, w, h);
            if (action != null)
            {
                owner.targets.Add((R(x, y, w, h), action));
                active |= (owner.panel != Panel.None || owner.S.End != Core.Result.Running) && !owner.mouseActive && owner.focus == owner.targets.Count - 1;
            }
            return active;
        }
        public void Button(float x, float y, float w, float h, string label, Action action, bool on = false, string icon = null, bool disabled = false)
        {
            bool hot = Hit(x, y, w, h, disabled ? null : action) && !disabled;
            Metal(on ? Plate.Selected : hot ? Plate.Hover : disabled ? Plate.Inset : Plate.Button, x, y, w, h);
            if (icon != null)
                Icon(icon, x + 22, y + h / 2, Math.Min(40, h + 6));
            float extra = icon != null ? 36 : 0;
            Text(label, x + (w + extra) / 2, y + h / 2 - 11, w - 12 - extra, 18, disabled ? Soft * .52f : on ? Jade : hot ? Gold : Cream, true);
        }
    }
}
