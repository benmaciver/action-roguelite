using System.Text.Json;
using Hunter.Sim;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Hunter.Game;

internal sealed record SpriteFrameRect(int X, int Y, int Width, int Height)
{
    public Rectangle ToXnaRectangle() => new(X, Y, Width, Height);
}

internal sealed record SpritePivotPoint(float X, float Y)
{
    public Vector2 ToVector2() => new(X, Y);
}

internal sealed record AimArmAssetMetadata(SpriteFrameRect Frame, SpritePivotPoint Pivot);

internal sealed record HunterAssetMetadata(
    int FrameWidth,
    int FrameHeight,
    SpritePivotPoint ShoulderPivot,
    Dictionary<string, List<SpriteFrameRect>> Animations,
    AimArmAssetMetadata AimArm);

internal sealed record WeaponAssetMetadata(
    SpriteFrameRect Frame,
    SpritePivotPoint Pivot,
    SpritePivotPoint MuzzlePoint);

internal sealed record MuzzleFlashAssetMetadata(
    List<SpriteFrameRect> Frames,
    SpritePivotPoint Pivot);

internal sealed record HunterSpriteSheetMetadata(
    float DrawScale,
    HunterAssetMetadata Hunter,
    Dictionary<string, WeaponAssetMetadata> Weapons,
    MuzzleFlashAssetMetadata MuzzleFlash);

/// <summary>Baked sprite sheet texture, white-alpha silhouette mask, and validated frame metadata.</summary>
internal sealed class HunterAssets : IDisposable
{
    static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    static readonly (string Tag, int ExpectedCount)[] RequiredAnimations =
    [
        ("idle", HunterSpritePose.IdleFrameCount),
        ("run", HunterSpritePose.RunFrameCount),
        ("jump", 1),
        ("fall", 1)
    ];

    public Texture2D SheetTexture { get; }
    public Texture2D MaskTexture { get; }
    public HunterSpriteSheetMetadata Metadata { get; }

    HunterAssets(Texture2D sheetTexture, Texture2D maskTexture, HunterSpriteSheetMetadata metadata)
    {
        SheetTexture = sheetTexture;
        MaskTexture = maskTexture;
        Metadata = metadata;
    }

    public static HunterAssets Load(GraphicsDevice graphicsDevice)
    {
        var assetsDir = Path.Combine(AppContext.BaseDirectory, "Assets");
        var pngPath = Path.Combine(assetsDir, "hunter-sheet.png");
        var jsonPath = Path.Combine(assetsDir, "hunter-sheet.json");

        if (!File.Exists(pngPath))
            throw new FileNotFoundException($"Missing required sprite sheet asset: {pngPath}", pngPath);
        if (!File.Exists(jsonPath))
            throw new FileNotFoundException($"Missing required sprite sheet metadata: {jsonPath}", jsonPath);

        Texture2D sheetTexture;
        using (var stream = File.OpenRead(pngPath))
        {
            sheetTexture = Texture2D.FromStream(graphicsDevice, stream);
        }

        try
        {
            var json = File.ReadAllText(jsonPath);
            var metadata = JsonSerializer.Deserialize<HunterSpriteSheetMetadata>(json, JsonOptions)
                ?? throw new InvalidDataException($"Failed to parse sprite sheet metadata: {jsonPath}");

            ValidateMetadata(metadata, sheetTexture.Width, sheetTexture.Height, jsonPath);

            var maskTexture = CreateWhiteAlphaMask(graphicsDevice, sheetTexture);
            return new HunterAssets(sheetTexture, maskTexture, metadata);
        }
        catch
        {
            sheetTexture.Dispose();
            throw;
        }
    }

    public Rectangle GetHunterBodyFrame(HunterSpriteSelection selection)
    {
        var frames = Metadata.Hunter.Animations[selection.AnimationTag];
        return frames[selection.FrameIndex].ToXnaRectangle();
    }

    public WeaponAssetMetadata GetWeapon(WeaponKind kind) => Metadata.Weapons[kind.ToString()];

    public Rectangle GetMuzzleFlashFrame(int frameIndex) => Metadata.MuzzleFlash.Frames[frameIndex].ToXnaRectangle();

    static Texture2D CreateWhiteAlphaMask(GraphicsDevice graphicsDevice, Texture2D source)
    {
        var pixels = new Color[source.Width * source.Height];
        source.GetData(pixels);

        var maskPixels = new Color[pixels.Length];
        for (var i = 0; i < pixels.Length; i++)
        {
            var a = pixels[i].A;
            maskPixels[i] = a == 0 ? Color.Transparent : new Color(a, a, a, a);
        }

        var mask = new Texture2D(graphicsDevice, source.Width, source.Height);
        mask.SetData(maskPixels);
        return mask;
    }

    static void ValidateMetadata(HunterSpriteSheetMetadata metadata, int sheetWidth, int sheetHeight, string jsonPath)
    {
        if (metadata.DrawScale <= 0f)
            throw new InvalidDataException($"Invalid drawScale ({metadata.DrawScale}) in {jsonPath}");

        if (metadata.Hunter is null)
            throw new InvalidDataException($"Missing hunter metadata in {jsonPath}");

        if (metadata.Hunter.FrameWidth <= 0 || metadata.Hunter.FrameHeight <= 0)
            throw new InvalidDataException($"Invalid hunter frame dimensions in {jsonPath}");

        if (metadata.Hunter.ShoulderPivot is null)
            throw new InvalidDataException($"Missing hunter shoulderPivot in {jsonPath}");

        if (metadata.Hunter.Animations is null)
            throw new InvalidDataException($"Missing hunter animations in {jsonPath}");

        foreach (var (tag, expectedCount) in RequiredAnimations)
        {
            if (!metadata.Hunter.Animations.TryGetValue(tag, out var frames) || frames is null || frames.Count != expectedCount)
                throw new InvalidDataException($"Expected {expectedCount} '{tag}' animation frame(s) in {jsonPath}");

            foreach (var frame in frames)
                ValidateFrame(frame, sheetWidth, sheetHeight, $"hunter.animations.{tag}", jsonPath);
        }

        if (metadata.Hunter.AimArm is null || metadata.Hunter.AimArm.Pivot is null)
            throw new InvalidDataException($"Missing hunter aimArm metadata in {jsonPath}");

        ValidateFrame(metadata.Hunter.AimArm.Frame, sheetWidth, sheetHeight, "hunter.aimArm.frame", jsonPath);

        if (metadata.Weapons is null)
            throw new InvalidDataException($"Missing weapons metadata in {jsonPath}");

        foreach (var kind in Enum.GetValues<WeaponKind>())
        {
            var key = kind.ToString();
            if (!metadata.Weapons.TryGetValue(key, out var weapon) || weapon is null || weapon.Pivot is null || weapon.MuzzlePoint is null)
                throw new InvalidDataException($"Missing weapon metadata for '{key}' in {jsonPath}");

            ValidateFrame(weapon.Frame, sheetWidth, sheetHeight, $"weapons.{key}.frame", jsonPath);
        }

        if (metadata.MuzzleFlash is null || metadata.MuzzleFlash.Frames is null || metadata.MuzzleFlash.Frames.Count == 0 || metadata.MuzzleFlash.Pivot is null)
            throw new InvalidDataException($"Missing muzzleFlash metadata in {jsonPath}");

        for (var i = 0; i < metadata.MuzzleFlash.Frames.Count; i++)
            ValidateFrame(metadata.MuzzleFlash.Frames[i], sheetWidth, sheetHeight, $"muzzleFlash.frames[{i}]", jsonPath);
    }

    static void ValidateFrame(SpriteFrameRect? frame, int sheetWidth, int sheetHeight, string label, string jsonPath)
    {
        if (frame is null || frame.Width <= 0 || frame.Height <= 0)
            throw new InvalidDataException($"Invalid frame '{label}' in {jsonPath}");

        if (frame.X < 0 || frame.Y < 0 || frame.X + frame.Width > sheetWidth || frame.Y + frame.Height > sheetHeight)
            throw new InvalidDataException($"Frame '{label}' exceeds sprite sheet bounds ({sheetWidth}x{sheetHeight}) in {jsonPath}");
    }

    public void Dispose()
    {
        MaskTexture.Dispose();
        SheetTexture.Dispose();
    }
}
