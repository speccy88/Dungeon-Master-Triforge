using System.Runtime.CompilerServices;

namespace ValboisDungeon.Art;

// Pixels Triforge 0xAABBGGRR. Coordonnées du terrain à l'échelle de la grille, sans interpolation de texture.
public sealed partial class Pixel
{
    public readonly int W, H;
    public readonly uint[] Bits;
    public Pixel(int w, int h)
    {
        W = w;
        H = h;
        Bits = new uint[w * h];
    }
    public static uint RGB(int c) => 0xff000000u | ((uint)c & 255) << 16 | ((uint)c & 65280) | ((uint)c >> 16 & 255);
    public static int Red(uint c) => (int)(c & 255);
    public static int Green(uint c) => (int)(c >> 8 & 255);
    public static int Blue(uint c) => (int)(c >> 16 & 255);
    public static uint Pack(int r, int g, int b) => 0xff000000u | (uint)Math.Clamp(r, 0, 255) | (uint)Math.Clamp(g, 0, 255) << 8 | (uint)Math.Clamp(b, 0, 255) << 16;
    public static uint Mix(uint a, uint b, int weight) => Pack(Red(a) + ((Red(b) - Red(a)) * weight >> 8),
        Green(a) + ((Green(b) - Green(a)) * weight >> 8), Blue(a) + ((Blue(b) - Blue(a)) * weight >> 8));
    public static uint Add(uint a, int r, int g, int b) => Pack(Red(a) + r, Green(a) + g, Blue(a) + b);
    public static uint Tint(uint a, int v) => Pack(Red(a) * v >> 8, Green(a) * v >> 8, Blue(a) * v >> 8);
    public static int Noise(int x, int y)
    {
        uint h = unchecked((uint)(x * 1597334677 + y * 3812015801L));
        h ^= h >> 16;
        h *= 0x7feb352d;
        h ^= h >> 15;
        return (int)(h & 255);
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dot(int x, int y, uint c)
    {
        if ((uint)x < W && (uint)y < H)
            Bits[y * W + x] = c;
    }
    public uint Get(int x, int y) => (uint)x < W && (uint)y < H ? Bits[y * W + x] : 0;
    public void Blend(int x, int y, uint c, int v)
    {
        if ((uint)x < W && (uint)y < H)
            Bits[y * W + x] = Mix(Bits[y * W + x], c, v);
    }
    public void Rect(int x, int y, int w, int h, uint c, int alpha = 256)
    {
        int right = Math.Min(x + w, W), bottom = Math.Min(y + h, H);
        x = Math.Max(0, x);
        y = Math.Max(0, y);
        if (right <= x)
            return;
        for (int yy = y; yy < bottom; yy++)
        {
            if (alpha >= 256)
                Array.Fill(Bits, c, yy * W + x, right - x);
            else
                for (int k = yy * W + x; k < yy * W + right; k++)
                    Bits[k] = Mix(Bits[k], c, alpha);
        }
    }
    public void Frame(int x, int y, int w, int h, uint c)
    {
        Rect(x, y, w, 1, c);
        Rect(x, y + h - 1, w, 1, c);
        Rect(x, y, 1, h, c);
        Rect(x + w - 1, y, 1, h, c);
    }
    public void Line(int x, int y, int u, int v, uint c)
    {
        int dx = Math.Abs(u - x), dy = Math.Abs(v - y), sx = x < u ? 1 : -1, sy = y < v ? 1 : -1, e = dx - dy;
        while (true)
        {
            Dot(x, y, c);
            if (x == u && y == v)
                break;
            int t = 2 * e;
            if (t > -dy)
            {
                e -= dy;
                x += sx;
            }
            if (t < dx)
            {
                e += dx;
                y += sy;
            }
        }
    }
    public void Oval(int x, int y, int rx, int ry, uint c, int alpha = 256)
    {
        for (int i = -ry; i <= ry; i++)
        {
            int h = (int)Math.Round(rx * Math.Sqrt(Math.Max(0, 1.0 - i * i / (ry * ry + 0.7))));
            Rect(x - h, y + i, 2 * h + 1, 1, c, alpha);
        }
    }
    public void Glow(int x, int y, int radius, int r, int g, int b)
    {
        int rr = radius * radius;
        for (int j = Math.Max(y - radius, 0); j <= Math.Min(y + radius, H - 1); j++)
        {
            int y2 = (j - y) * (j - y);
            for (int i = Math.Max(x - radius, 0); i <= Math.Min(x + radius, W - 1); i++)
            {
                int d2 = (i - x) * (i - x) + y2;
                if (d2 >= rr)
                    continue;
                int a = 256 - (d2 << 8) / rr;
                a = a * a >> 8;
                Bits[j * W + i] = Add(Bits[j * W + i], a * r >> 8, a * g >> 8, a * b >> 8);
            }
        }
    }
    public void Paste(Pixel o, int x, int y, bool mirror = false, int alpha = 256, int flash = 0)
    {
        if (o == null)
            return;
        int end = Math.Min(W - x, o.W);
        for (int j = Math.Max(0, -y); j < Math.Min(H - y, o.H); j++)
            for (int i = Math.Max(0, -x); i < end; i++)
            {
                uint c = o.Bits[j * o.W + (mirror ? o.W - 1 - i : i)];
                if (c < 0x80000000)
                    continue;
                int k = (j + y) * W + i + x;
                if (flash != 0)
                    c = Mix(c, 0xfff4eeffu, flash);
                Bits[k] = alpha >= 256 ? c : Mix(Bits[k], c, alpha);
            }
    }
    public int Overhang
    {
        get; private set;
    }
    // Le pied fourni par l'API peut être au-dessus du bas de l'image (armes en saillie).
    public Pixel Actor(int feet, int maxWidth, int maxHeight)
    {
        int left = W, top = H, right = -1, bottom = -1;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                if (Get(x, y) < 0x80000000)
                    continue;
                left = Math.Min(left, x);
                top = Math.Min(top, y);
                right = Math.Max(right, x);
                bottom = Math.Max(bottom, y);
            }
        if (right < left)
            return this;
        var cropped = Crop(left, top, right - left + 1, bottom - top + 1);
        var result = cropped.Fit(maxWidth, maxHeight);
        int delta = (bottom + 1 - feet) * result.H / cropped.H;
        result.Overhang = Math.Clamp(delta, 0, Math.Min(7, result.H / 3));
        return result;
    }
    public Pixel Fit(int maxWidth, int maxHeight)
    {
        float scale = Math.Min((float)maxWidth / W, (float)maxHeight / H);
        if (scale >= 1)
            return this;
        int w = Math.Max(1, (int)Math.Round(W * scale)), h = Math.Max(1, (int)Math.Round(H * scale));
        Pixel pic = new(w, h);
        for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++)
                pic.Dot(i, j, Get((2 * i + 1) * W / (2 * w), (2 * j + 1) * H / (2 * h)));
        return pic;
    }
    public Pixel Repaint(Func<uint, uint> convert)
    {
        Pixel img = new(W, H);
        for (int k = 0; k < Bits.Length; k++)
            img.Bits[k] = Bits[k] < 0x80000000 ? 0 : convert(Bits[k]);
        return img;
    }
    public Pixel Crop(int x, int y, int w, int h)
    {
        var img = new Pixel(w, h);
        img.Paste(this, -x, -y);
        return img;
    }
}
