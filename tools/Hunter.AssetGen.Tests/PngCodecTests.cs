using Hunter.AssetGen.Imaging;
using Hunter.AssetGen.Rasterization;

namespace Hunter.AssetGen.Tests;

public class PngCodecTests
{
    [Fact]
    public void EncodeAndDecode_RoundTripsRgbaPixelsAndSignature()
    {
        var buffer = new PixelBuffer(3, 2);
        buffer.SetPixel(0, 0, RgbaColor.FromHex("#e84545"));
        buffer.SetPixel(1, 0, RgbaColor.Transparent);
        buffer.SetPixel(2, 0, RgbaColor.FromHex("#64e1fa"));
        buffer.SetPixel(0, 1, RgbaColor.FromHex("#090b10"));
        buffer.SetPixel(1, 1, new RgbaColor(255, 212, 59, 128));
        buffer.SetPixel(2, 1, RgbaColor.FromHex("#6b8252"));

        var pngBytes = PngCodec.Encode(buffer);

        // Standard 8-byte PNG signature
        byte[] expectedSignature = [137, 80, 78, 71, 13, 10, 26, 10];
        Assert.Equal(expectedSignature, pngBytes[..8]);

        var decoded = PngCodec.Decode(pngBytes);
        Assert.Equal(3, decoded.Width);
        Assert.Equal(2, decoded.Height);

        for (var y = 0; y < 2; y++)
        {
            for (var x = 0; x < 3; x++)
            {
                Assert.Equal(buffer.GetPixel(x, y), decoded.GetPixel(x, y));
            }
        }
    }
}
