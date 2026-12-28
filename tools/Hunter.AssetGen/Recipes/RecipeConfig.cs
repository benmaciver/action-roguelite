using System.Text.Json;
using System.Text.Json.Serialization;
using Hunter.AssetGen.Rasterization;

namespace Hunter.AssetGen.Recipes;

public sealed record WorldPoint(float X, float Y);

public sealed class PaletteConfig
{
    public string Outline { get; init; } = "#090b10";
    public string BandanaHighlight { get; init; } = "#e84545";
    public string BandanaBase { get; init; } = "#c93136";
    public string BandanaShadow { get; init; } = "#992228";
    public string VisorDark { get; init; } = "#182436";
    public string VisorGlint { get; init; } = "#64e1fa";
    public string SkinHighlight { get; init; } = "#f0be90";
    public string SkinBase { get; init; } = "#db9e6e";
    public string SkinShadow { get; init; } = "#c28658";
    public string VestHighlight { get; init; } = "#6b8252";
    public string VestBase { get; init; } = "#4c5f3a";
    public string VestShadow { get; init; } = "#2d3922";
    public string PantsBase { get; init; } = "#3d4758";
    public string PantsShadow { get; init; } = "#232934";
    public string PantsRear { get; init; } = "#1c212b";
    public string BootBase { get; init; } = "#242934";
    public string BootShadow { get; init; } = "#13161d";
    public string GloveBase { get; init; } = "#242934";
    public string GloveShadow { get; init; } = "#13161d";
    public string WeaponHighlight { get; init; } = "#5b677a";
    public string WeaponBase { get; init; } = "#242934";
    public string WeaponShadow { get; init; } = "#13161d";
    public string OpticCyan { get; init; } = "#58e4ff";
    public string RailgunMagenta { get; init; } = "#f060d0";
    public string MuzzleCore { get; init; } = "#fffbe0";
    public string MuzzleFlame { get; init; } = "#ffd43b";
    public string MuzzleTip { get; init; } = "#ff8c1a";

    public IEnumerable<RgbaColor> AllColors()
    {
        yield return RgbaColor.FromHex(Outline);
        yield return RgbaColor.FromHex(BandanaHighlight);
        yield return RgbaColor.FromHex(BandanaBase);
        yield return RgbaColor.FromHex(BandanaShadow);
        yield return RgbaColor.FromHex(VisorDark);
        yield return RgbaColor.FromHex(VisorGlint);
        yield return RgbaColor.FromHex(SkinHighlight);
        yield return RgbaColor.FromHex(SkinBase);
        yield return RgbaColor.FromHex(SkinShadow);
        yield return RgbaColor.FromHex(VestHighlight);
        yield return RgbaColor.FromHex(VestBase);
        yield return RgbaColor.FromHex(VestShadow);
        yield return RgbaColor.FromHex(PantsBase);
        yield return RgbaColor.FromHex(PantsShadow);
        yield return RgbaColor.FromHex(PantsRear);
        yield return RgbaColor.FromHex(BootBase);
        yield return RgbaColor.FromHex(BootShadow);
        yield return RgbaColor.FromHex(GloveBase);
        yield return RgbaColor.FromHex(GloveShadow);
        yield return RgbaColor.FromHex(WeaponHighlight);
        yield return RgbaColor.FromHex(WeaponBase);
        yield return RgbaColor.FromHex(WeaponShadow);
        yield return RgbaColor.FromHex(OpticCyan);
        yield return RgbaColor.FromHex(RailgunMagenta);
        yield return RgbaColor.FromHex(MuzzleCore);
        yield return RgbaColor.FromHex(MuzzleFlame);
        yield return RgbaColor.FromHex(MuzzleTip);
    }
}

public sealed class HunterRecipe
{
    public float CanvasWidthWorld { get; init; } = 48f;
    public float CanvasHeightWorld { get; init; } = 84f;
    public float HeadWidthWorld { get; init; } = 20f;
    public float HeadHeightWorld { get; init; } = 20f;
    public float TorsoWidthWorld { get; init; } = 20f;
    public float TorsoHeightWorld { get; init; } = 28f;
    public float LegLengthWorld { get; init; } = 28f;
    public WorldPoint ShoulderPivotWorld { get; init; } = new(24f, 30f);
}

public sealed class WeaponRecipe
{
    public float WidthWorld { get; init; }
    public float HeightWorld { get; init; }
    public WorldPoint PivotWorld { get; init; } = new(12f, 10f);
    public WorldPoint MuzzlePointWorld { get; init; } = new(36f, 8f);
}

public sealed class RecipeConfig
{
    static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public float WorldUnitsPerPixel { get; init; } = 2f;
    public PaletteConfig Palette { get; init; } = new();
    public HunterRecipe Hunter { get; init; } = new();
    public Dictionary<string, WeaponRecipe> Weapons { get; init; } = new();

    public static RecipeConfig Load(string path)
    {
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<RecipeConfig>(json, JsonOptions)
            ?? throw new InvalidDataException($"Failed to deserialize recipe config from '{path}'.");
    }
}
