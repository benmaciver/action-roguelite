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

    [Theory]
    [InlineData(new byte[] { 1, 2, 3 })]
    [InlineData(new byte[] { 0, 80, 78, 71, 13, 10, 26, 10 })]
    public void Decode_ThrowsOnInvalidSignature(byte[] bytes)
    {
        Assert.Throws<InvalidDataException>(() => PngCodec.Decode(bytes));
    }

    [Fact]
    public void Decode_ThrowsOnMissingIhdr()
    {
        var png = BuildPng([("IEND", [])]);

        Assert.Throws<InvalidDataException>(() => PngCodec.Decode(png));
    }

    [Fact]
    public void Decode_ThrowsOnMissingIdat()
    {
        var ihdr = new byte[13];
        ihdr[3] = 1; // width = 1
        ihdr[7] = 1; // height = 1
        ihdr[8] = 8; // bit depth
        ihdr[9] = 6; // RGBA
        var png = BuildPng([("IHDR", ihdr), ("IEND", [])]);

        Assert.Throws<InvalidDataException>(() => PngCodec.Decode(png));
    }

    [Fact]
    public void Decode_ThrowsOnNonRgbaPng()
    {
        var ihdr = new byte[13];
        ihdr[3] = 1; // width = 1
        ihdr[7] = 1; // height = 1
        ihdr[8] = 8; // bit depth
        ihdr[9] = 2; // RGB (not RGBA)
        var png = BuildPng([("IHDR", ihdr), ("IEND", [])]);

        Assert.Throws<NotSupportedException>(() => PngCodec.Decode(png));
    }

    [Fact]
    public void Decode_ThrowsOnChunkCrcMismatch()
    {
        var buffer = new PixelBuffer(1, 1);
        var png = PngCodec.Encode(buffer);
        // Flip a byte in the first chunk's CRC (bytes 8..12 len, 12..16 type, 16..29 IHDR data, 29..33 CRC)
        png[32] ^= 0xFF;

        Assert.Throws<InvalidDataException>(() => PngCodec.Decode(png));
    }

    static byte[] BuildPng((string Type, byte[] Data)[] chunks)
    {
        using var ms = new MemoryStream();
        ms.Write([137, 80, 78, 71, 13, 10, 26, 10]);
        Span<byte> lenBytes = stackalloc byte[4];
        Span<byte> crcBytes = stackalloc byte[4];
        foreach (var (type, data) in chunks)
        {
            var typeBytes = System.Text.Encoding.ASCII.GetBytes(type);
            System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(lenBytes, data.Length);
            ms.Write(lenBytes);
            ms.Write(typeBytes);
            ms.Write(data);

            var crc = ComputeCrc32(typeBytes, data);
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(crcBytes, crc);
            ms.Write(crcBytes);
        }
        return ms.ToArray();
    }

    static uint ComputeCrc32(ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var b in type) crc = UpdateCrc(crc, b);
        foreach (var b in data) crc = UpdateCrc(crc, b);
        return crc ^ 0xFFFFFFFFu;

        static uint UpdateCrc(uint c, byte b)
        {
            c ^= b;
            for (var k = 0; k < 8; k++)
            {
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            }
            return c;
        }
    }
}
