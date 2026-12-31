using Microsoft.Xna.Framework;
using Triforge.Presentation.Ui;
using ValboisDungeon.Art;

namespace ValboisDungeon;

public sealed partial class ValboisDungeonMod
{
    readonly Rail header = new(), dock = new();

    // Each call to UiPainter.Pixels ends a sprite batch, uploads a texture and
    // starts another batch. Compose the artwork for each rail once per frame
    // instead. Labels, counters and bars stay at the display's native resolution.
    sealed class Rail
    {
        Rectangle bounds;
        Color[] pixels = [];
        readonly List<Ink> captions = new(72);
        public readonly record struct Ink(Rectangle Box, Color Color, int Border = 0,
            string Text = null, UiTextSize Font = default, float Zoom = 1,
            string Photo = null, Rectangle Source = default);

        public void Begin(Rectangle area)
        {
            bounds = area;
            int length = area.Width * area.Height;
            if (pixels.Length != length)
                pixels = new Color[length];
            else
                Array.Clear(pixels);
            captions.Clear();
        }

        public void Overlay(Ink ink) => captions.Add(ink);

        public void Stamp(Pixel image, Rectangle dest)
        {
            // Match Triforge's whole-number, centered pixel scaling.
            int scale = Math.Min(dest.Width / image.W, dest.Height / image.H);
            if (scale >= 1)
            {
                int w = scale * image.W, h = scale * image.H;
                dest = new Rectangle(dest.X + (dest.Width - w) / 2, dest.Y + (dest.Height - h) / 2, w, h);
            }
            var clip = Rectangle.Intersect(bounds, dest);
            for (int y = clip.Top; y < clip.Bottom; y++)
            {
                int row = ((y - dest.Y) * image.H / dest.Height) * image.W;
                int start = (y - bounds.Y) * bounds.Width - bounds.X;
                for (int x = clip.Left; x < clip.Right; x++)
                {
                    uint rgba = image.Bits[row + (x - dest.X) * image.W / dest.Width];
                    if (rgba >= 0x80000000u)
                        pixels[start + x] = new Color(rgba | 0xff000000u);
                }
            }
        }

        public void Flush(UiPainter p, int offset)
        {
            p.Veil(bounds.Width, bounds.Height, pixels, bounds);
            foreach (var ink in captions)
            {
                var r = ink.Box;
                if (ink.Photo != null)
                    p.Photo(ink.Photo, r, ink.Source);
                else if (ink.Text != null)
                {
                    p.Text(ink.Text, r.X, r.Y + offset, Shadow * .9f, ink.Font, ink.Zoom);
                    p.Text(ink.Text, r.X, r.Y, ink.Color, ink.Font, ink.Zoom);
                }
                else if (ink.Border > 0)
                    p.Frame(r, ink.Color, ink.Border);
                else
                    p.Fill(r, ink.Color);
            }
        }
    }
}
