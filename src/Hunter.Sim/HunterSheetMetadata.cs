using System.Text.Json;

namespace Hunter.Sim;

/// <summary>Pixel rectangle within the baked sprite sheet texture.</summary>
public sealed record SpriteFrameRect(int X, int Y, int Width, int Height);

/// <summary>Local pivot or attachment point in unscaled sprite pixels.</summary>
public sealed record SpritePivotPoint(float X, float Y);

/// <summary>Sprite sheet frame and shoulder pivot for a Hunter arm layer.</summary>
public sealed record ArmAssetMetadata(SpriteFrameRect Frame, SpritePivotPoint Pivot);

/// <summary>Hunter sprite frame dimensions, shoulder pivot, animations, and arm metadata.</summary>
public sealed record HunterAssetMetadata(
    int FrameWidth,
    int FrameHeight,
    SpritePivotPoint ShoulderPivot,
    Dictionary<string, List<SpriteFrameRect>> Animations,
    ArmAssetMetadata BackArm,
    ArmAssetMetadata FrontArm);

/// <summary>Weapon sprite frame, shoulder pivot, and muzzle attachment point.</summary>
public sealed record WeaponAssetMetadata(
    SpriteFrameRect Frame,
    SpritePivotPoint Pivot,
    SpritePivotPoint MuzzlePoint);

/// <summary>Muzzle flash animation frames and pivot point.</summary>
public sealed record MuzzleFlashAssetMetadata(
    List<SpriteFrameRect> Frames,
    SpritePivotPoint Pivot);

/// <summary>Validated sprite sheet layout and pivot metadata for the Hunter and Weapons.</summary>
public sealed record HunterSpriteSheetMetadata(
    float DrawScale,
    HunterAssetMetadata Hunter,
    Dictionary<string, WeaponAssetMetadata> Weapons,
    MuzzleFlashAssetMetadata MuzzleFlash);

/// <summary>Pure JSON parsing and bounds/completeness validation for <see cref="HunterSpriteSheetMetadata"/>.</summary>
public static class HunterSheetMetadata
{
    /// <summary>Default sprite sheet layout matching the baked hunter-sheet.json asset.</summary>
    public static HunterSpriteSheetMetadata Default { get; } = CreateDefault();

    static HunterSpriteSheetMetadata CreateDefault() => new(
        DrawScale: 2f,
        Hunter: new HunterAssetMetadata(
            FrameWidth: 24,
            FrameHeight: 42,
            ShoulderPivot: new SpritePivotPoint(12f, 15f),
            Animations: new Dictionary<string, List<SpriteFrameRect>>
            {
                ["idle"] = Enumerable.Range(0, HunterSpritePose.IdleFrameCount)
                    .Select(i => new SpriteFrameRect(1 + i * 25, 1, 24, 42))
                    .ToList(),
                ["run"] = Enumerable.Range(0, HunterSpritePose.RunFrameCount)
                    .Select(i => new SpriteFrameRect(1 + i * 25, 44, 24, 42))
                    .ToList(),
                ["jump"] = Enumerable.Range(0, HunterSpritePose.JumpFrameCount)
                    .Select(i => new SpriteFrameRect(1 + i * 25, 87, 24, 42))
                    .ToList(),
                ["fall"] = Enumerable.Range(0, HunterSpritePose.FallFrameCount)
                    .Select(i => new SpriteFrameRect(101 + i * 25, 87, 24, 42))
                    .ToList()
            },
            BackArm: new ArmAssetMetadata(new SpriteFrameRect(1, 130, 10, 6), new SpritePivotPoint(2f, 3f)),
            FrontArm: new ArmAssetMetadata(new SpriteFrameRect(12, 130, 12, 6), new SpritePivotPoint(3f, 3f))),
        Weapons: new Dictionary<string, WeaponAssetMetadata>
        {
            [nameof(WeaponKind.AssaultRifle)] = new(new(25, 130, 21, 9), new(6f, 5f), new(20f, 4.5f)),
            [nameof(WeaponKind.Shotgun)] = new(new(47, 130, 24, 9), new(6f, 5f), new(22.5f, 3.5f)),
            [nameof(WeaponKind.SniperRifle)] = new(new(72, 130, 27, 10), new(7f, 5.5f), new(25.5f, 5f)),
            [nameof(WeaponKind.GrenadeLauncher)] = new(new(100, 130, 20, 10), new(6f, 5f), new(18.5f, 4.5f))
        },
        MuzzleFlash: new MuzzleFlashAssetMetadata(
            Frames: [new(121, 130, 10, 8), new(132, 130, 10, 8)],
            Pivot: new SpritePivotPoint(1f, 4f)));

    static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    static readonly (string Tag, int ExpectedCount)[] RequiredAnimations =
    [
        ("idle", HunterSpritePose.IdleFrameCount),
        ("run", HunterSpritePose.RunFrameCount),
        ("jump", HunterSpritePose.JumpFrameCount),
        ("fall", HunterSpritePose.FallFrameCount)
    ];

    public static HunterSpriteSheetMetadata ParseAndValidate(
        string json,
        int sheetWidth,
        int sheetHeight,
        string sourceName)
    {
        var metadata = JsonSerializer.Deserialize<HunterSpriteSheetMetadata>(json, JsonOptions)
            ?? throw new InvalidDataException($"Failed to parse sprite sheet metadata: {sourceName}");

        Validate(metadata, sheetWidth, sheetHeight, sourceName);
        return metadata;
    }

    public static void Validate(
        HunterSpriteSheetMetadata metadata,
        int sheetWidth,
        int sheetHeight,
        string sourceName)
    {
        if (metadata.DrawScale <= 0f)
            throw new InvalidDataException($"Invalid drawScale ({metadata.DrawScale}) in {sourceName}");

        ValidateHunter(metadata.Hunter, sheetWidth, sheetHeight, sourceName);
        ValidateWeapons(metadata.Weapons, sheetWidth, sheetHeight, sourceName);
        ValidateMuzzleFlash(metadata.MuzzleFlash, sheetWidth, sheetHeight, sourceName);
    }

    static void ValidateHunter(HunterAssetMetadata? hunter, int sheetWidth, int sheetHeight, string sourceName)
    {
        if (hunter is null)
            throw new InvalidDataException($"Missing hunter metadata in {sourceName}");

        if (hunter.FrameWidth <= 0 || hunter.FrameHeight <= 0)
            throw new InvalidDataException($"Invalid hunter frame dimensions in {sourceName}");

        if (hunter.ShoulderPivot is null)
            throw new InvalidDataException($"Missing hunter shoulderPivot in {sourceName}");

        ValidateAnimations(hunter.Animations, sheetWidth, sheetHeight, sourceName);
        ValidateArm(hunter.BackArm, "backArm", sheetWidth, sheetHeight, sourceName);
        ValidateArm(hunter.FrontArm, "frontArm", sheetWidth, sheetHeight, sourceName);
    }

    static void ValidateAnimations(
        Dictionary<string, List<SpriteFrameRect>>? animations,
        int sheetWidth,
        int sheetHeight,
        string sourceName)
    {
        if (animations is null)
            throw new InvalidDataException($"Missing hunter animations in {sourceName}");

        foreach (var (tag, expectedCount) in RequiredAnimations)
        {
            if (!animations.TryGetValue(tag, out var frames) || frames is null || frames.Count != expectedCount)
                throw new InvalidDataException($"Expected {expectedCount} '{tag}' animation frame(s) in {sourceName}");

            ValidateFrameList(frames, sheetWidth, sheetHeight, $"hunter.animations.{tag}", sourceName);
        }
    }

    static void ValidateArm(ArmAssetMetadata? arm, string armName, int sheetWidth, int sheetHeight, string sourceName)
    {
        if (arm is null || arm.Pivot is null)
            throw new InvalidDataException($"Missing hunter {armName} metadata in {sourceName}");

        ValidateFrame(arm.Frame, sheetWidth, sheetHeight, $"hunter.{armName}.frame", sourceName);
    }

    static void ValidateWeapons(
        Dictionary<string, WeaponAssetMetadata>? weapons,
        int sheetWidth,
        int sheetHeight,
        string sourceName)
    {
        if (weapons is null)
            throw new InvalidDataException($"Missing weapons metadata in {sourceName}");

        foreach (var kind in Enum.GetValues<WeaponKind>())
        {
            var key = kind.ToString();
            weapons.TryGetValue(key, out var weapon);
            ValidateWeapon(weapon, key, sheetWidth, sheetHeight, sourceName);
        }
    }

    static void ValidateWeapon(
        WeaponAssetMetadata? weapon,
        string key,
        int sheetWidth,
        int sheetHeight,
        string sourceName)
    {
        if (weapon is null || weapon.Pivot is null || weapon.MuzzlePoint is null)
            throw new InvalidDataException($"Missing weapon metadata for '{key}' in {sourceName}");

        ValidateFrame(weapon.Frame, sheetWidth, sheetHeight, $"weapons.{key}.frame", sourceName);
    }

    static void ValidateMuzzleFlash(
        MuzzleFlashAssetMetadata? muzzleFlash,
        int sheetWidth,
        int sheetHeight,
        string sourceName)
    {
        if (muzzleFlash is null || muzzleFlash.Frames is null || muzzleFlash.Frames.Count == 0 || muzzleFlash.Pivot is null)
            throw new InvalidDataException($"Missing muzzleFlash metadata in {sourceName}");

        ValidateFrameList(muzzleFlash.Frames, sheetWidth, sheetHeight, "muzzleFlash.frames", sourceName);
    }

    static void ValidateFrameList(
        IReadOnlyList<SpriteFrameRect> frames,
        int sheetWidth,
        int sheetHeight,
        string prefix,
        string sourceName)
    {
        for (var i = 0; i < frames.Count; i++)
            ValidateFrame(frames[i], sheetWidth, sheetHeight, $"{prefix}[{i}]", sourceName);
    }

    static void ValidateFrame(
        SpriteFrameRect? frame,
        int sheetWidth,
        int sheetHeight,
        string label,
        string sourceName)
    {
        if (frame is null || frame.Width <= 0 || frame.Height <= 0)
            throw new InvalidDataException($"Invalid frame '{label}' in {sourceName}");

        if (!IsFrameWithinBounds(frame, sheetWidth, sheetHeight))
            throw new InvalidDataException($"Frame '{label}' exceeds sprite sheet bounds ({sheetWidth}x{sheetHeight}) in {sourceName}");
    }

    static bool IsFrameWithinBounds(SpriteFrameRect frame, int sheetWidth, int sheetHeight) =>
        frame.X >= 0 &&
        frame.Y >= 0 &&
        frame.X + frame.Width <= sheetWidth &&
        frame.Y + frame.Height <= sheetHeight;
}
