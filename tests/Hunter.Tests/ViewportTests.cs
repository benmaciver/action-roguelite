using Hunter.Sim;

namespace Hunter.Tests;

public class ViewportTests
{
    [Theory]
    // window w,h -> expected scale, offsetX, offsetY, width, height of canvas on window
    [InlineData(1920, 1080, 1.0, 0, 0)]
    [InlineData(960, 540, 0.5, 0, 0)]
    [InlineData(3840, 1080, 1.0, 960, 0)]   // pillarbox on ultrawide
    [InlineData(1920, 2160, 1.0, 0, 540)]   // letterbox on tall window
    [InlineData(1280, 800, 2.0 / 3.0, 0, 40)] // 16:10 letterbox
    public void Canvas_is_uniformly_scaled_and_centered(int w, int h, double scale, double ox, double oy)
    {
        var v = CanvasViewport.Fit(w, h);
        Assert.Equal(scale, v.Scale, 3);
        Assert.Equal(ox, v.OffsetX, 2);
        Assert.Equal(oy, v.OffsetY, 2);
    }

    [Fact]
    public void Window_point_maps_back_to_canvas_coordinates()
    {
        var v = CanvasViewport.Fit(3840, 1080);
        var (cx, cy) = v.WindowToCanvas(960 + 960, 540);
        Assert.Equal(960, cx, 2);
        Assert.Equal(540, cy, 2);

        // Scaled and letterboxed window (Scale = 2/3, OffsetY = 40)
        var letterboxed = CanvasViewport.Fit(1280, 800);
        var (lx, ly) = letterboxed.WindowToCanvas(640, 40 + 360);
        Assert.Equal(960, lx, 2);
        Assert.Equal(540, ly, 2);
    }

    [Fact]
    public void TryWindowToCanvas_maps_inside_canvas_and_rejects_letterbox_margins()
    {
        var wide = CanvasViewport.Fit(2400, 1080); // OffsetX = 240, Scale = 1.0

        Assert.False(wide.TryWindowToCanvas(100, 540, out _, out _));
        Assert.False(wide.TryWindowToCanvas(2300, 540, out _, out _));

        Assert.True(wide.TryWindowToCanvas(240 + 960, 540, out var cx, out var cy));
        Assert.Equal(960, cx, 2);
        Assert.Equal(540, cy, 2);

        var tall = CanvasViewport.Fit(1280, 800); // Scale = 2/3, OffsetY = 40
        Assert.False(tall.TryWindowToCanvas(640, 20, out _, out _));
        Assert.True(tall.TryWindowToCanvas(640, 40 + 360, out var lx, out var ly));
        Assert.Equal(960, lx, 2);
        Assert.Equal(540, ly, 2);
    }
}
