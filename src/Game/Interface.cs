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

    // L'interface a sa propre échelle. Les cibles mémorisent exactement les rectangles peints.
    sealed class Brush(ValboisDungeonMod owner, UiPainter painter)
    {
        public readonly UiPainter P = painter;
        public float Scale = Math.Min(painter.Width / 1160f, painter.Height / 720f);
        public float W => P.Width / Scale;
        public float H => P.Height / Scale;
        public int U(float n) => (int)Math.Round(n * Scale);
        public Rectangle R(float x, float y, float w, float h) => new(U(x), U(y), U(x + w) - U(x), U(y + h) - U(y));
        public Vector2 V(float x, float y) => new(U(x), U(y));
        public void Fill(float x, float y, float w, float h, Color c)
        {
            if (w > 0 && h > 0)
                P.Fill(R(x, y, w, h), c);
        }
        public void Frame(float x, float y, float w, float h, Color c, int n = 1) => P.Frame(R(x, y, w, h), c, Math.Max(1, U(n)));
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
        public bool Hot(float x, float y, float w, float h) => owner.mouseActive && R(x, y, w, h).Contains(owner.lastX, owner.lastY);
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
            float left = U(x) - (center ? raw.X * zoom / 2 : 0);
            P.Text(text, MathF.Round(left), U(y) + Math.Max(1, U(1)), Shadow * .9f, font, zoom);
            P.Text(text, MathF.Round(left), U(y), color ?? Cream, font, zoom);
        }
        public void Icon(string key, float cx, float cy, float size = 40)
        {
            var i = Emblems.Icon(key);
            P.Pixels(i.W, i.H, i.Bits, R(cx - size / 2, cy - size / 2, size, size));
        }
        public void Sprite(Pixel i, float cx, float cy, float size)
        {
            if (i == null)
                return;
            float factor = size / Math.Max(i.W, i.H);
            if (factor >= 2)
                factor = MathF.Floor(factor);
            float w = i.W * factor, h = i.H * factor;
            P.Pixels(i.W, i.H, i.Bits, R(cx - w / 2, cy - h / 2, w, h));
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
            Fill(x, y + 2, w, h, Shadow);
            Fill(x + 1, y + 1, w - 2, h - 2, on ? Sea : hot ? new Color(69, 51, 51) : PanelLight);
            Frame(x, y, w, h, on ? Jade : hot ? Gold : disabled ? PanelLight : Edge);
            Fill(x + 2, y + 2, w - 4, 1, on ? Jade * .3f : Cream * .1f);
            if (icon != null)
                Icon(icon, x + 22, y + h / 2, Math.Min(40, h + 6));
            float extra = icon != null ? 36 : 0;
            Text(label, x + (w + extra) / 2, y + h / 2 - 11, w - 12 - extra, 18, disabled ? Soft * .52f : on ? Jade : hot ? Gold : Cream, true);
        }
    }
}
