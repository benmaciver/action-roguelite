using System.Text.Json;

namespace Hunter.AssetGen.Export;

public sealed record FrameRect(int X, int Y, int Width, int Height);

public sealed record PivotPoint(float X, float Y);

public sealed record ArmMetadata(FrameRect Frame, PivotPoint Pivot);

public sealed record HunterMetadata(
    int FrameWidth,
    int FrameHeight,
    PivotPoint ShoulderPivot,
    Dictionary<string, List<FrameRect>> Animations,
    ArmMetadata BackArm,
    ArmMetadata FrontArm);

public sealed record WeaponMetadata(
    FrameRect Frame,
    PivotPoint Pivot,
    PivotPoint MuzzlePoint);

public sealed record MuzzleFlashMetadata(
    List<FrameRect> Frames,
    PivotPoint Pivot);

public sealed record SpriteSheetMetadata(
    float DrawScale,
    HunterMetadata Hunter,
    Dictionary<string, WeaponMetadata> Weapons,
    MuzzleFlashMetadata MuzzleFlash)
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };
}
