using System.Buffers.Binary;
using System.IO.Compression;
using Hunter.AssetGen.Rasterization;

namespace Hunter.AssetGen.Imaging;

/// <summary>Pure-stdlib RGBA PNG encoder and decoder (8-bit RGBA, filter type 0).</summary>
public static class PngCodec
{
    static readonly byte[] Signature = [137, 80, 78, 71, 13, 10, 26, 10];
    static readonly uint[] CrcTable = BuildCrcTable();

    public static byte[] Encode(PixelBuffer buffer)
    {
        ArgumentNullException.ThrowIfNull(buffer);

        using var ms = new MemoryStream();
        ms.Write(Signature);

        Span<byte> ihdr = stackalloc byte[13];
        BinaryPrimitives.WriteInt32BigEndian(ihdr[0..4], buffer.Width);
        BinaryPrimitives.WriteInt32BigEndian(ihdr[4..8], buffer.Height);
        ihdr[8] = 8;  // bit depth
        ihdr[9] = 6;  // color type: RGBA
        ihdr[10] = 0; // compression method
        ihdr[11] = 0; // filter method
        ihdr[12] = 0; // interlace method
        WriteChunk(ms, "IHDR"u8, ihdr);

        var rawScanlines = new byte[buffer.Height * (1 + buffer.Width * 4)];
        for (var y = 0; y < buffer.Height; y++)
        {
            var rowOffset = y * (1 + buffer.Width * 4);
            rawScanlines[rowOffset] = 0; // filter type None
            for (var x = 0; x < buffer.Width; x++)
            {
                var p = buffer.GetPixel(x, y);
                var pxOffset = rowOffset + 1 + x * 4;
                rawScanlines[pxOffset] = p.R;
                rawScanlines[pxOffset + 1] = p.G;
                rawScanlines[pxOffset + 2] = p.B;
                rawScanlines[pxOffset + 3] = p.A;
            }
        }

        byte[] compressedIdat;
        using (var idatStream = new MemoryStream())
        {
            using (var zlib = new ZLibStream(idatStream, CompressionLevel.Optimal, leaveOpen: true))
            {
                zlib.Write(rawScanlines);
            }
            compressedIdat = idatStream.ToArray();
        }

        WriteChunk(ms, "IDAT"u8, compressedIdat);
        WriteChunk(ms, "IEND"u8, ReadOnlySpan<byte>.Empty);
        return ms.ToArray();
    }

    public static PixelBuffer Decode(byte[] pngBytes)
    {
        ArgumentNullException.ThrowIfNull(pngBytes);
        if (pngBytes.Length < 8 || !pngBytes.AsSpan(0, 8).SequenceEqual(Signature))
        {
            throw new InvalidDataException("Invalid PNG signature.");
        }

        using var idatBuffer = new MemoryStream();
        var (width, height) = ReadChunks(pngBytes, idatBuffer);

        if (width <= 0 || height <= 0)
        {
            throw new InvalidDataException("Missing or invalid PNG IHDR chunk.");
        }

        if (idatBuffer.Length == 0)
        {
            throw new InvalidDataException("Missing PNG IDAT chunk.");
        }

        idatBuffer.Position = 0;
        var raw = new byte[height * (1 + width * 4)];
        using (var zlib = new ZLibStream(idatBuffer, CompressionMode.Decompress))
        {
            zlib.ReadExactly(raw);
        }

        return UnfilterScanlines(raw, width, height);
    }

    static (int Width, int Height) ReadChunks(byte[] pngBytes, MemoryStream idatBuffer)
    {
        var pos = 8;
        var width = 0;
        var height = 0;

        while (pos + 12 <= pngBytes.Length)
        {
            var length = BinaryPrimitives.ReadInt32BigEndian(pngBytes.AsSpan(pos, 4));
            var typeSpan = pngBytes.AsSpan(pos + 4, 4);
            var dataSpan = pngBytes.AsSpan(pos + 8, length);
            var expectedCrc = BinaryPrimitives.ReadUInt32BigEndian(pngBytes.AsSpan(pos + 8 + length, 4));
            if (expectedCrc != ComputeCrc32(typeSpan, dataSpan))
            {
                throw new InvalidDataException("PNG chunk CRC mismatch.");
            }

            if (typeSpan.SequenceEqual("IHDR"u8))
            {
                width = BinaryPrimitives.ReadInt32BigEndian(dataSpan[0..4]);
                height = BinaryPrimitives.ReadInt32BigEndian(dataSpan[4..8]);
                var bitDepth = dataSpan[8];
                var colorType = dataSpan[9];
                if (bitDepth != 8 || colorType != 6)
                {
                    throw new NotSupportedException($"Only 8-bit RGBA PNGs are supported (got depth={bitDepth}, colorType={colorType}).");
                }
            }
            else if (typeSpan.SequenceEqual("IDAT"u8))
            {
                idatBuffer.Write(dataSpan);
            }
            else if (typeSpan.SequenceEqual("IEND"u8))
            {
                break;
            }

            pos += 12 + length;
        }

        return (width, height);
    }

    static PixelBuffer UnfilterScanlines(byte[] raw, int width, int height)
    {
        const int bytesPerPixel = 4;
        var rowBytes = width * bytesPerPixel;
        var reconstructed = UnfilterBytes(raw, height, rowBytes, bytesPerPixel);
        return PopulateBuffer(reconstructed, width, height, rowBytes, bytesPerPixel);
    }

    static byte[] UnfilterBytes(byte[] raw, int height, int rowBytes, int bytesPerPixel)
    {
        var stride = 1 + rowBytes;
        var reconstructed = new byte[height * rowBytes];

        for (var y = 0; y < height; y++)
        {
            var rawRowOffset = y * stride;
            var filter = raw[rawRowOffset];
            var reconRowOffset = y * rowBytes;

            for (var x = 0; x < rowBytes; x++)
            {
                var left = x >= bytesPerPixel ? reconstructed[reconRowOffset + x - bytesPerPixel] : 0;
                var up = y > 0 ? reconstructed[reconRowOffset - rowBytes + x] : 0;
                var upLeft = x >= bytesPerPixel && y > 0 ? reconstructed[reconRowOffset - rowBytes + x - bytesPerPixel] : 0;
                var predicted = filter switch
                {
                    0 => 0,
                    1 => left,
                    2 => up,
                    3 => (left + up) / 2,
                    4 => PaethPredictor(left, up, upLeft),
                    _ => throw new NotSupportedException($"Unsupported PNG scanline filter {filter}.")
                };

                reconstructed[reconRowOffset + x] = (byte)(raw[rawRowOffset + 1 + x] + predicted);
            }
        }

        return reconstructed;
    }

    static PixelBuffer PopulateBuffer(byte[] reconstructed, int width, int height, int rowBytes, int bytesPerPixel)
    {
        var result = new PixelBuffer(width, height);
        for (var y = 0; y < height; y++)
        {
            var reconRowOffset = y * rowBytes;
            for (var x = 0; x < width; x++)
            {
                var pxOffset = reconRowOffset + x * bytesPerPixel;
                result.SetPixel(x, y, new RgbaColor(
                    reconstructed[pxOffset],
                    reconstructed[pxOffset + 1],
                    reconstructed[pxOffset + 2],
                    reconstructed[pxOffset + 3]));
            }
        }

        return result;
    }

    static int PaethPredictor(int left, int up, int upLeft)
    {
        var estimate = left + up - upLeft;
        var distLeft = Math.Abs(estimate - left);
        var distUp = Math.Abs(estimate - up);
        var distUpLeft = Math.Abs(estimate - upLeft);
        if (distLeft <= distUp && distLeft <= distUpLeft) return left;
        return distUp <= distUpLeft ? up : upLeft;
    }

    static void WriteChunk(Stream stream, ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        Span<byte> lenBytes = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(lenBytes, data.Length);
        stream.Write(lenBytes);
        stream.Write(type);
        stream.Write(data);

        Span<byte> crcBytes = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(crcBytes, ComputeCrc32(type, data));
        stream.Write(crcBytes);
    }

    static uint ComputeCrc32(ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var b in type)
        {
            crc = CrcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
        }
        foreach (var b in data)
        {
            crc = CrcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
        }
        return crc ^ 0xFFFFFFFFu;
    }

    static uint[] BuildCrcTable()
    {
        var table = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            var c = n;
            for (var k = 0; k < 8; k++)
            {
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            }
            table[n] = c;
        }
        return table;
    }
}
