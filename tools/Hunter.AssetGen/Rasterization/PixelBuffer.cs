namespace Hunter.AssetGen.Rasterization;

public sealed class PixelBuffer
{
    readonly RgbaColor[] _pixels;

    public int Width { get; }
    public int Height { get; }

    public PixelBuffer(int width, int height)
    {
        if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
        Width = width;
        Height = height;
        _pixels = new RgbaColor[width * height];
    }

    public RgbaColor GetPixel(int x, int y)
    {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height)
        {
            return RgbaColor.Transparent;
        }
        return _pixels[y * Width + x];
    }

    public void SetPixel(int x, int y, RgbaColor color)
    {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height)
        {
            return;
        }
        _pixels[y * Width + x] = color;
    }

    public ReadOnlySpan<RgbaColor> Pixels => _pixels;

    public PixelBuffer Clone()
    {
        var copy = new PixelBuffer(Width, Height);
        Array.Copy(_pixels, copy._pixels, _pixels.Length);
        return copy;
    }

    public void BlitFrom(PixelBuffer source, int dstX, int dstY)
    {
        for (var sy = 0; sy < source.Height; sy++)
        {
            for (var sx = 0; sx < source.Width; sx++)
            {
                var c = source.GetPixel(sx, sy);
                if (c.A > 0)
                {
                    SetPixel(dstX + sx, dstY + sy, c);
                }
            }
        }
    }
}
