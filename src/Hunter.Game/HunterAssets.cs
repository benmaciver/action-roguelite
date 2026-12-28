using Hunter.Sim;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Hunter.Game;

internal static class SpriteMetadataExtensions
{
    public static Rectangle ToXnaRectangle(this SpriteFrameRect rect) => new(rect.X, rect.Y, rect.Width, rect.Height);

    public static Vector2 ToVector2(this SpritePivotPoint point) => new(point.X, point.Y);
}

/// <summary>Baked sprite sheet texture, white-alpha silhouette mask, and validated frame metadata.</summary>
internal sealed class HunterAssets : IDisposable
{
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

        EnsureFileExists(pngPath, "sprite sheet asset");
        EnsureFileExists(jsonPath, "sprite sheet metadata");

        var sheetTexture = LoadTextureFromFile(graphicsDevice, pngPath);
        return LoadWithSheetTexture(graphicsDevice, sheetTexture, jsonPath);
    }

    public Rectangle GetHunterBodyFrame(HunterSpriteSelection selection)
    {
        var frames = Metadata.Hunter.Animations[selection.AnimationTag];
        return frames[selection.FrameIndex].ToXnaRectangle();
    }

    public WeaponAssetMetadata GetWeapon(WeaponKind kind) => Metadata.Weapons[kind.ToString()];

    public Rectangle GetMuzzleFlashFrame(int frameIndex) => Metadata.MuzzleFlash.Frames[frameIndex].ToXnaRectangle();

    static void EnsureFileExists(string path, string description)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException($"Missing required {description}: {path}", path);
    }

    static Texture2D LoadTextureFromFile(GraphicsDevice graphicsDevice, string pngPath)
    {
        using var stream = File.OpenRead(pngPath);
        return Texture2D.FromStream(graphicsDevice, stream);
    }

    static HunterAssets LoadWithSheetTexture(GraphicsDevice graphicsDevice, Texture2D sheetTexture, string jsonPath)
    {
        try
        {
            var json = File.ReadAllText(jsonPath);
            var metadata = HunterSheetMetadata.ParseAndValidate(json, sheetTexture.Width, sheetTexture.Height, jsonPath);
            var maskTexture = CreateWhiteAlphaMask(graphicsDevice, sheetTexture);
            return new HunterAssets(sheetTexture, maskTexture, metadata);
        }
        catch
        {
            sheetTexture.Dispose();
            throw;
        }
    }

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

    public void Dispose()
    {
        MaskTexture.Dispose();
        SheetTexture.Dispose();
    }
}
