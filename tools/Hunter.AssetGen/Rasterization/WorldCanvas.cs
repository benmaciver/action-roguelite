namespace Hunter.AssetGen.Rasterization;

public sealed class WorldCanvas
{
    readonly PixelBuffer _buffer;
    readonly float _worldUnitsPerPixel;
    readonly int _edgeThicknessPx;

    public int WidthPx => _buffer.Width;
    public int HeightPx => _buffer.Height;
    public float WorldUnitsPerPixel => _worldUnitsPerPixel;

    public WorldCanvas(float widthWorld, float heightWorld, float worldUnitsPerPixel)
    {
        if (worldUnitsPerPixel <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(worldUnitsPerPixel));
        }

        _worldUnitsPerPixel = worldUnitsPerPixel;
        _edgeThicknessPx = Math.Max(1, (int)MathF.Round(2f / worldUnitsPerPixel));
        var widthPx = Math.Max(1, (int)MathF.Round(widthWorld / worldUnitsPerPixel));
        var heightPx = Math.Max(1, (int)MathF.Round(heightWorld / worldUnitsPerPixel));
        _buffer = new PixelBuffer(widthPx, heightPx);
    }

    public void FillRect(
        float x,
        float y,
        float width,
        float height,
        RgbaColor baseColor,
        RgbaColor? highlight = null,
        RgbaColor? shadow = null)
    {
        FillShape(
            (wx, wy) => wx >= x && wx < x + width && wy >= y && wy < y + height,
            baseColor,
            highlight,
            shadow);
    }

    public void FillRotatedRect(
        float cx,
        float cy,
        float width,
        float height,
        float angleRad,
        RgbaColor baseColor,
        RgbaColor? highlight = null,
        RgbaColor? shadow = null)
    {
        var cos = MathF.Cos(-angleRad);
        var sin = MathF.Sin(-angleRad);
        var halfW = width * 0.5f;
        var halfH = height * 0.5f;

        FillShape((wx, wy) =>
        {
            var dx = wx - cx;
            var dy = wy - cy;
            var lx = dx * cos - dy * sin;
            var ly = dx * sin + dy * cos;
            return lx >= -halfW && lx < halfW && ly >= -halfH && ly < halfH;
        }, baseColor, highlight, shadow);
    }

    public void FillEllipse(
        float cx,
        float cy,
        float rx,
        float ry,
        RgbaColor baseColor,
        RgbaColor? highlight = null,
        RgbaColor? shadow = null)
    {
        if (rx <= 0f || ry <= 0f) return;

        FillShape((wx, wy) =>
        {
            var nx = (wx - cx) / rx;
            var ny = (wy - cy) / ry;
            return nx * nx + ny * ny <= 1f;
        }, baseColor, highlight, shadow);
    }

    public void FillShape(
        Func<float, float, bool> containsWorldPoint,
        RgbaColor baseColor,
        RgbaColor? highlight = null,
        RgbaColor? shadow = null)
    {
        var w = _buffer.Width;
        var h = _buffer.Height;
        var mask = BuildMask(containsWorldPoint, w, h);

        for (var py = 0; py < h; py++)
        {
            for (var px = 0; px < w; px++)
            {
                if (!mask[py * w + px]) continue;

                var color = ResolveShadeColor(mask, w, h, px, py, baseColor, highlight, shadow);
                _buffer.SetPixel(px, py, color);
            }
        }
    }

    bool[] BuildMask(Func<float, float, bool> containsWorldPoint, int w, int h)
    {
        var mask = new bool[w * h];
        for (var py = 0; py < h; py++)
        {
            var wy = (py + 0.5f) * _worldUnitsPerPixel;
            for (var px = 0; px < w; px++)
            {
                var wx = (px + 0.5f) * _worldUnitsPerPixel;
                mask[py * w + px] = containsWorldPoint(wx, wy);
            }
        }
        return mask;
    }

    RgbaColor ResolveShadeColor(
        bool[] mask,
        int w,
        int h,
        int px,
        int py,
        RgbaColor baseColor,
        RgbaColor? highlight,
        RgbaColor? shadow)
    {
        if (!highlight.HasValue && !shadow.HasValue)
        {
            return baseColor;
        }

        var topLeftExposed = IsAnyDirectionExposed(mask, w, h, px, py, -1, 0, 0, -1);
        var bottomRightExposed = IsAnyDirectionExposed(mask, w, h, px, py, 1, 0, 0, 1);

        if (bottomRightExposed && !topLeftExposed)
        {
            return shadow ?? baseColor;
        }

        if (topLeftExposed && !bottomRightExposed)
        {
            return highlight ?? baseColor;
        }

        return baseColor;
    }

    bool IsAnyDirectionExposed(bool[] mask, int w, int h, int px, int py, int dx1, int dy1, int dx2, int dy2) =>
        IsDirectionExposed(mask, w, h, px, py, dx1, dy1) || IsDirectionExposed(mask, w, h, px, py, dx2, dy2);

    public PixelBuffer Render(bool addOutline = true, RgbaColor? outlineColor = null)
    {
        var result = _buffer.Clone();
        if (!addOutline)
        {
            return result;
        }

        var outline = outlineColor ?? RgbaColor.DefaultOutline;
        var w = _buffer.Width;
        var h = _buffer.Height;

        for (var py = 0; py < h; py++)
        {
            for (var px = 0; px < w; px++)
            {
                if (_buffer.GetPixel(px, py).A > 0) continue;

                if (_buffer.GetPixel(px - 1, py).A > 0 ||
                    _buffer.GetPixel(px + 1, py).A > 0 ||
                    _buffer.GetPixel(px, py - 1).A > 0 ||
                    _buffer.GetPixel(px, py + 1).A > 0)
                {
                    result.SetPixel(px, py, outline);
                }
            }
        }

        return result;
    }

    bool IsDirectionExposed(bool[] mask, int w, int h, int px, int py, int dx, int dy)
    {
        for (var step = 1; step <= _edgeThicknessPx; step++)
        {
            var nx = px + dx * step;
            var ny = py + dy * step;
            if ((uint)nx >= (uint)w || (uint)ny >= (uint)h || !mask[ny * w + nx])
            {
                return true;
            }
        }
        return false;
    }
}
