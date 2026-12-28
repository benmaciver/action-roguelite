using Hunter.AssetGen.Rasterization;

namespace Hunter.AssetGen.Tests;

public class RasterizerTests
{
    static readonly RgbaColor BaseColor = RgbaColor.FromHex("#6b8252");
    static readonly RgbaColor HighlightColor = RgbaColor.FromHex("#8aa36c");
    static readonly RgbaColor ShadowColor = RgbaColor.FromHex("#4c5f3a");
    static readonly RgbaColor OutlineColor = RgbaColor.FromHex("#090b10");

    [Fact]
    public void CenterPointSampling_RasterizesOnlyPixelsWhoseCenterIsInsideWorldRect()
    {
        var canvas = new WorldCanvas(widthWorld: 10f, heightWorld: 10f, worldUnitsPerPixel: 2f);
        canvas.FillRect(x: 2f, y: 2f, width: 4f, height: 4f, BaseColor);

        var buffer = canvas.Render(addOutline: false);

        Assert.Equal(5, buffer.Width);
        Assert.Equal(5, buffer.Height);

        for (var py = 0; py < 5; py++)
        {
            for (var px = 0; px < 5; px++)
            {
                var expectedFilled = px is 1 or 2 && py is 1 or 2;
                var pixel = buffer.GetPixel(px, py);
                if (expectedFilled)
                {
                    Assert.Equal(BaseColor, pixel);
                }
                else
                {
                    Assert.Equal(RgbaColor.Transparent, pixel);
                }
            }
        }
    }

    [Fact]
    public void ExteriorOutline_Adds4NeighborCardinalOutlineOnly()
    {
        var canvas = new WorldCanvas(widthWorld: 10f, heightWorld: 10f, worldUnitsPerPixel: 2f);
        // Single pixel at (2,2) -> world [4,6) x [4,6)
        canvas.FillRect(x: 4f, y: 4f, width: 2f, height: 2f, BaseColor);

        var buffer = canvas.Render(addOutline: true, outlineColor: OutlineColor);

        Assert.Equal(BaseColor, buffer.GetPixel(2, 2));
        // Cardinal neighbors are outlined
        Assert.Equal(OutlineColor, buffer.GetPixel(2, 1));
        Assert.Equal(OutlineColor, buffer.GetPixel(2, 3));
        Assert.Equal(OutlineColor, buffer.GetPixel(1, 2));
        Assert.Equal(OutlineColor, buffer.GetPixel(3, 2));
        // Diagonal neighbors remain transparent
        Assert.Equal(RgbaColor.Transparent, buffer.GetPixel(1, 1));
        Assert.Equal(RgbaColor.Transparent, buffer.GetPixel(3, 1));
        Assert.Equal(RgbaColor.Transparent, buffer.GetPixel(1, 3));
        Assert.Equal(RgbaColor.Transparent, buffer.GetPixel(3, 3));
    }

    [Fact]
    public void DirectionalEdgeShading_AppliesTopLeftHighlightAndBottomRightShadow()
    {
        var canvas = new WorldCanvas(widthWorld: 12f, heightWorld: 12f, worldUnitsPerPixel: 2f);
        // 3x3 pixel block at px [1..3], py [1..3] => world [2..8) x [2..8)
        canvas.FillRect(
            x: 2f,
            y: 2f,
            width: 6f,
            height: 6f,
            BaseColor,
            highlight: HighlightColor,
            shadow: ShadowColor);

        var buffer = canvas.Render(addOutline: false);

        // Top-left edges get highlight
        Assert.Equal(HighlightColor, buffer.GetPixel(1, 1));
        Assert.Equal(HighlightColor, buffer.GetPixel(2, 1));
        Assert.Equal(HighlightColor, buffer.GetPixel(1, 2));
        // Center remains base color
        Assert.Equal(BaseColor, buffer.GetPixel(2, 2));
        // Bottom-right edges get shadow
        Assert.Equal(ShadowColor, buffer.GetPixel(3, 3));
        Assert.Equal(ShadowColor, buffer.GetPixel(2, 3));
        Assert.Equal(ShadowColor, buffer.GetPixel(3, 2));
    }
}
