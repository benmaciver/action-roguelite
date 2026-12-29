using Hunter.AssetGen.Rasterization;

namespace Hunter.AssetGen.Imaging;

/// <summary>Bounding-box and transparent-margin cropping helpers for loaded sprite frames.</summary>
public static class SpriteCropper
{
    public readonly record struct PixelBounds(int MinX, int MinY, int MaxX, int MaxY)
    {
        public int Width => MaxX - MinX + 1;
        public int Height => MaxY - MinY + 1;
    }

    public static PixelBounds FindOpaqueBounds(PixelBuffer buffer, string sourceLabel)
    {
        var minX = buffer.Width;
        var minY = buffer.Height;
        var maxX = -1;
        var maxY = -1;

        for (var y = 0; y < buffer.Height; y++)
        {
            for (var x = 0; x < buffer.Width; x++)
            {
                if (buffer.GetPixel(x, y).A == 0) continue;
                minX = Math.Min(minX, x);
                minY = Math.Min(minY, y);
                maxX = Math.Max(maxX, x);
                maxY = Math.Max(maxY, y);
            }
        }

        if (maxX < minX || maxY < minY)
            throw new InvalidDataException($"Sprite '{sourceLabel}' contains no opaque pixels.");

        return new PixelBounds(minX, minY, maxX, maxY);
    }

    public static PixelBounds Union(IEnumerable<PixelBounds> boundsList)
    {
        using var enumerator = boundsList.GetEnumerator();
        if (!enumerator.MoveNext())
            throw new InvalidOperationException("Cannot compute union of empty bounds sequence.");

        var current = enumerator.Current;
        var minX = current.MinX;
        var minY = current.MinY;
        var maxX = current.MaxX;
        var maxY = current.MaxY;

        while (enumerator.MoveNext())
        {
            var next = enumerator.Current;
            minX = Math.Min(minX, next.MinX);
            minY = Math.Min(minY, next.MinY);
            maxX = Math.Max(maxX, next.MaxX);
            maxY = Math.Max(maxY, next.MaxY);
        }

        return new PixelBounds(minX, minY, maxX, maxY);
    }

    public static PixelBuffer Crop(PixelBuffer source, PixelBounds bounds)
    {
        var cropped = new PixelBuffer(bounds.Width, bounds.Height);
        for (var y = 0; y < bounds.Height; y++)
        {
            for (var x = 0; x < bounds.Width; x++)
            {
                cropped.SetPixel(x, y, source.GetPixel(bounds.MinX + x, bounds.MinY + y));
            }
        }
        return cropped;
    }

    public static PixelBuffer CropToOpaque(PixelBuffer source, string sourceLabel) =>
        Crop(source, FindOpaqueBounds(source, sourceLabel));
}
