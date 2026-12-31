using static ValboisDungeon.Core.Grid;
namespace ValboisDungeon.Core;

public sealed class View
{
    public int Width = 1280, Height = 720, Zoom = 3, X0, Y0;
    public int WorldWidth => Width / Zoom;
    public int WorldHeight => Height / Zoom;
    public int OffsetX => (Width - WorldWidth * Zoom) / 2;
    public int OffsetY => (Height - WorldHeight * Zoom) / 2;
    public int MapX(int sx) => X0 + (int)Math.Floor((sx - OffsetX) / (float)Zoom);
    public int MapY(int sy) => Y0 + (int)Math.Floor((sy - OffsetY) / (float)Zoom);
    public int CellAt(int sx, int sy) => sx < 0 || sy < 0 || sx >= Width || sy >= Height ? -1 : At(MapX(sx) >> 4, MapY(sy) >> 4);
    public int ScreenX(int p) => (X(p) * 16 + 8 - X0) * Zoom + OffsetX;
    public int ScreenY(int p) => (Y(p) * 16 + 8 - Y0) * Zoom + OffsetY;
    public int Normal => Math.Clamp((int)Math.Round(Math.Min(Width / 402f, Height / 240f)), 2, 7);
    public int Overview => Math.Max(1, Math.Min(Width, Height) / Pixels);
    public void Resize(int w, int h)
    {
        if (Width == w && Height == h)
            return;
        Width = w;
        Height = h;
        Zoom = Normal;
        Center(Centre);
    }
    public void Center(int p)
    {
        X0 = X(p) * 16 + 8 - WorldWidth / 2;
        Y0 = Y(p) * 16 + 8 - WorldHeight / 2;
        Clamp();
    }
    public void Pan(int x, int y)
    {
        X0 += x;
        Y0 += y;
        Clamp();
    }
    public void Change(int step, int sx, int sy)
    {
        int x = MapX(sx), y = MapY(sy);
        Zoom = Math.Clamp(Zoom + step, Math.Min(Normal, Overview), Normal + 3);
        Pan(x - MapX(sx), y - MapY(sy));
    }
    void Clamp()
    {
        // Marges sous les panneaux, y compris au bord. Un petit zoom cadre la mine entière.
        int gutter = WorldWidth * 21 / 100;
        X0 = WorldWidth >= Pixels + 2 * gutter ? (Pixels - WorldWidth) / 2 : Math.Clamp(X0, -gutter, Pixels + gutter - WorldWidth);
        int top = WorldHeight / 5, bottom = WorldHeight / 4;
        Y0 = WorldHeight >= Pixels + top + bottom ? (Pixels - WorldHeight) / 2 : Math.Clamp(Y0, -top, Pixels + bottom - WorldHeight);
    }
}
