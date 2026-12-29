using Hunter.Sim;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Hunter.Game;

internal static class SpriteMetadataExtensions
{
    public static Rectangle ToXnaRectangle(this SpriteFrameRect rect) => new(rect.X, rect.Y, rect.Width, rect.Height);

    public static Vector2 ToVector2(this SpritePivotPoint point) => new(point.X, point.Y);
}

/// <summary>Android-compatible asset loader reading from MonoGame TitleContainer (APK assets).</summary>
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
        const string pngAsset = "Assets/hunter-sheet.png";
        const string jsonAsset = "Assets/hunter-sheet.json";

        using var pngStream = TitleContainer.OpenStream(pngAsset);
        var sheetTexture = Texture2D.FromStream(graphicsDevice, pngStream);

        try
        {
            using var jsonStream = TitleContainer.OpenStream(jsonAsset);
            using var reader = new StreamReader(jsonStream);
            var json = reader.ReadToEnd();
            var metadata = HunterSheetMetadata.ParseAndValidate(json, sheetTexture.Width, sheetTexture.Height, jsonAsset);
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

    public void Dispose()
    {
        MaskTexture.Dispose();
        SheetTexture.Dispose();
    }
}
