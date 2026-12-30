using Triforge.Api;
namespace ValboisDungeon.Art;

public sealed partial class Pixel
{
    public Pixel(ModImage src)
    {
        W = src.Width;
        H = src.Height;
        Bits = src.GetPixels();
    }
}
