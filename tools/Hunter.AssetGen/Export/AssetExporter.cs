using System.Text.Json;
using Hunter.AssetGen.Builders;
using Hunter.AssetGen.Imaging;
using Hunter.AssetGen.Rasterization;
using Hunter.AssetGen.Recipes;
using Hunter.Sim;

namespace Hunter.AssetGen.Export;

public sealed record BuiltSpriteSheet(byte[] PngBytes, SpriteSheetMetadata Metadata, string MetadataJson);

public sealed record ExportResult(string PngPath, string JsonPath, SpriteSheetMetadata Metadata);

public static class AssetExporter
{
    const int PaddingPx = 1;

    public static ExportResult Export(string recipePath, string outDir, float? scaleOverride = null)
    {
        var built = BuildSheet(recipePath, scaleOverride);

        Directory.CreateDirectory(outDir);
        var pngPath = Path.Combine(outDir, "hunter-sheet.png");
        var jsonPath = Path.Combine(outDir, "hunter-sheet.json");

        File.WriteAllBytes(pngPath, built.PngBytes);
        File.WriteAllText(jsonPath, built.MetadataJson);

        return new ExportResult(pngPath, jsonPath, built.Metadata);
    }

    public static BuiltSpriteSheet BuildSheet(string recipePath, float? scaleOverride = null)
    {
        var recipe = RecipeConfig.Load(recipePath);
        var scale = scaleOverride ?? recipe.WorldUnitsPerPixel;
        if (scale <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(scaleOverride), "Scale must be positive.");
        }

        var hunterAnims = HunterBuilder.BuildAnimations(recipe, scale);
        var (aimArmBuffer, aimArmPivot) = HunterBuilder.BuildAimArm(recipe, scale);

        var weaponSprites = new Dictionary<WeaponKind, (PixelBuffer Buffer, PivotPoint Pivot, PivotPoint Muzzle)>();
        foreach (var kind in WeaponCatalog.All)
        {
            weaponSprites[kind] = WeaponBuilder.BuildWeapon(kind, recipe, scale);
        }

        var (muzzleFrames, muzzlePivot) = WeaponBuilder.BuildMuzzleFlash(recipe, scale);

        // Simple shelf-packing with 1px padding between sprites
        var items = new List<(string Key, PixelBuffer Buffer)>();
        foreach (var (tag, frames) in hunterAnims)
        {
            for (var i = 0; i < frames.Count; i++)
            {
                items.Add(($"hunter:{tag}:{i}", frames[i]));
            }
        }
        items.Add(("hunter:aimArm", aimArmBuffer));
        foreach (var kind in WeaponCatalog.All)
        {
            items.Add(($"weapon:{kind}", weaponSprites[kind].Buffer));
        }
        for (var i = 0; i < muzzleFrames.Count; i++)
        {
            items.Add(($"muzzle:{i}", muzzleFrames[i]));
        }

        var maxRowWidth = Math.Max(256, items.Max(x => x.Buffer.Width) + PaddingPx * 2);
        var cursorX = PaddingPx;
        var cursorY = PaddingPx;
        var rowHeight = 0;
        var sheetWidth = 0;
        var placements = new Dictionary<string, FrameRect>();

        foreach (var (key, buf) in items)
        {
            if (cursorX + buf.Width + PaddingPx > maxRowWidth)
            {
                cursorX = PaddingPx;
                cursorY += rowHeight + PaddingPx;
                rowHeight = 0;
            }

            placements[key] = new FrameRect(cursorX, cursorY, buf.Width, buf.Height);
            rowHeight = Math.Max(rowHeight, buf.Height);
            cursorX += buf.Width + PaddingPx;
            sheetWidth = Math.Max(sheetWidth, cursorX);
        }

        var sheetHeight = cursorY + rowHeight + PaddingPx;
        var sheet = new PixelBuffer(sheetWidth, sheetHeight);
        foreach (var (key, buf) in items)
        {
            var rect = placements[key];
            sheet.BlitFrom(buf, rect.X, rect.Y);
        }

        var animRects = new Dictionary<string, List<FrameRect>>();
        foreach (var (tag, frames) in hunterAnims)
        {
            var list = new List<FrameRect>(frames.Count);
            for (var i = 0; i < frames.Count; i++)
            {
                list.Add(placements[$"hunter:{tag}:{i}"]);
            }
            animRects[tag] = list;
        }

        var weaponMeta = new Dictionary<string, WeaponMetadata>();
        foreach (var kind in WeaponCatalog.All)
        {
            var (_, pivot, muzzle) = weaponSprites[kind];
            weaponMeta[kind.ToString()] = new WeaponMetadata(placements[$"weapon:{kind}"], pivot, muzzle);
        }

        var muzzleRects = new List<FrameRect>(muzzleFrames.Count);
        for (var i = 0; i < muzzleFrames.Count; i++)
        {
            muzzleRects.Add(placements[$"muzzle:{i}"]);
        }

        var firstIdle = hunterAnims["idle"][0];
        var shoulderPivot = new PivotPoint(
            recipe.Hunter.ShoulderPivotWorld.X / scale,
            recipe.Hunter.ShoulderPivotWorld.Y / scale);

        var metadata = new SpriteSheetMetadata(
            DrawScale: scale,
            Hunter: new HunterMetadata(
                FrameWidth: firstIdle.Width,
                FrameHeight: firstIdle.Height,
                ShoulderPivot: shoulderPivot,
                Animations: animRects,
                AimArm: new AimArmMetadata(placements["hunter:aimArm"], aimArmPivot)),
            Weapons: weaponMeta,
            MuzzleFlash: new MuzzleFlashMetadata(muzzleRects, muzzlePivot));

        var pngBytes = PngCodec.Encode(sheet);
        var metadataJson = JsonSerializer.Serialize(metadata, SpriteSheetMetadata.JsonOptions);

        return new BuiltSpriteSheet(pngBytes, metadata, metadataJson);
    }
}
