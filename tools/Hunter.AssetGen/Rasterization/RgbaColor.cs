namespace Hunter.AssetGen.Rasterization;

public readonly record struct RgbaColor(byte R, byte G, byte B, byte A)
{
    public static readonly RgbaColor Transparent = new(0, 0, 0, 0);
    public static readonly RgbaColor DefaultOutline = FromHex("#090b10");

    public static RgbaColor FromHex(string hex)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hex);
        var span = hex.AsSpan().Trim();
        if (span.StartsWith("#"))
        {
            span = span[1..];
        }

        if (span.Length == 6)
        {
            var r = Convert.ToByte(span[..2].ToString(), 16);
            var g = Convert.ToByte(span[2..4].ToString(), 16);
            var b = Convert.ToByte(span[4..6].ToString(), 16);
            return new RgbaColor(r, g, b, 255);
        }

        if (span.Length == 8)
        {
            var r = Convert.ToByte(span[..2].ToString(), 16);
            var g = Convert.ToByte(span[2..4].ToString(), 16);
            var b = Convert.ToByte(span[4..6].ToString(), 16);
            var a = Convert.ToByte(span[6..8].ToString(), 16);
            return new RgbaColor(r, g, b, a);
        }

        throw new FormatException($"Invalid hex color '{hex}'. Expected #RRGGBB or #RRGGBBAA.");
    }
}
