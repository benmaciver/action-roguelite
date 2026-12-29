namespace Hunter.Sim;

/// <summary>Uniformly scaled, centered placement of the 1920x1080 virtual canvas in a window.</summary>
public readonly record struct CanvasViewport(double Scale, double OffsetX, double OffsetY)
{
    public const int CanvasWidth = 1920;
    public const int CanvasHeight = 1080;

    public static CanvasViewport Fit(int windowWidth, int windowHeight)
    {
        var scale = Math.Min((double)windowWidth / CanvasWidth, (double)windowHeight / CanvasHeight);
        return new CanvasViewport(scale,
            (windowWidth - CanvasWidth * scale) / 2,
            (windowHeight - CanvasHeight * scale) / 2);
    }

    public (double X, double Y) WindowToCanvas(double wx, double wy) =>
        ((wx - OffsetX) / Scale, (wy - OffsetY) / Scale);

    public bool TryWindowToCanvas(double wx, double wy, out double cx, out double cy)
    {
        if (Scale <= 0)
        {
            cx = 0;
            cy = 0;
            return false;
        }

        (cx, cy) = WindowToCanvas(wx, wy);
        return cx >= 0 && cx <= CanvasWidth && cy >= 0 && cy <= CanvasHeight;
    }
}
