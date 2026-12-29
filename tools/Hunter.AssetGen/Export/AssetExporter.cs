using System.Text.Json;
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
        var fullRecipePath = Path.GetFullPath(recipePath);
        var baseDir = Path.GetDirectoryName(fullRecipePath) ?? Directory.GetCurrentDirectory();
        var recipe = RecipeConfig.Load(fullRecipePath);
        var drawScale = scaleOverride ?? recipe.DrawScale;
        if (drawScale <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(scaleOverride), "Scale must be positive.");
        }

        var loaded = LoadAllSprites(recipe, baseDir);
        var (sheet, placements) = PackFrames(loaded.Items);
        var metadata = AssembleMetadata(recipe, drawScale, loaded, placements);

        var pngBytes = PngCodec.Encode(sheet);
        var metadataJson = JsonSerializer.Serialize(metadata, SpriteSheetMetadata.JsonOptions);

        return new BuiltSpriteSheet(pngBytes, metadata, metadataJson);
    }

    static LoadedSprites LoadAllSprites(RecipeConfig recipe, string baseDir)
    {
        var rawBodyFrames = new Dictionary<string, List<(string Path, PixelBuffer Buffer)>>();
        var allBodyBounds = new List<SpriteCropper.PixelBounds>();

        foreach (var (tag, paths) in recipe.Hunter.Animations)
        {
            var list = new List<(string Path, PixelBuffer Buffer)>(paths.Count);
            foreach (var relPath in paths)
            {
                var buffer = LoadPng(baseDir, relPath);
                allBodyBounds.Add(SpriteCropper.FindOpaqueBounds(buffer, relPath));
                list.Add((relPath, buffer));
            }
            rawBodyFrames[tag] = list;
        }

        var unionBodyBounds = SpriteCropper.Union(allBodyBounds);
        var hunterAnims = new Dictionary<string, List<PixelBuffer>>();
        var items = new List<(string Key, PixelBuffer Buffer)>();

        foreach (var (tag, frames) in rawBodyFrames)
        {
            var croppedFrames = new List<PixelBuffer>(frames.Count);
            for (var i = 0; i < frames.Count; i++)
            {
                var cropped = SpriteCropper.Crop(frames[i].Buffer, unionBodyBounds);
                croppedFrames.Add(cropped);
                items.Add(($"hunter:{tag}:{i}", cropped));
            }
            hunterAnims[tag] = croppedFrames;
        }

        var backArmBuffer = LoadCroppedPng(baseDir, recipe.Hunter.BackArm.Path);
        var frontArmBuffer = LoadCroppedPng(baseDir, recipe.Hunter.FrontArm.Path);
        items.Add(("hunter:backArm", backArmBuffer));
        items.Add(("hunter:frontArm", frontArmBuffer));

        foreach (var kind in Enum.GetValues<WeaponKind>())
        {
            var key = kind.ToString();
            if (!recipe.Weapons.TryGetValue(key, out var weaponRecipe))
                throw new InvalidDataException($"Missing weapon recipe for '{key}'.");

            items.Add(($"weapon:{key}", LoadCroppedPng(baseDir, weaponRecipe.Path)));
        }

        var muzzleCount = recipe.MuzzleFlash.Frames.Count;
        if (muzzleCount == 0)
            throw new InvalidDataException("MuzzleFlash recipe must specify at least one frame.");

        for (var i = 0; i < muzzleCount; i++)
        {
            items.Add(($"muzzle:{i}", LoadCroppedPng(baseDir, recipe.MuzzleFlash.Frames[i])));
        }

        return new LoadedSprites(
            unionBodyBounds.Width,
            unionBodyBounds.Height,
            hunterAnims,
            muzzleCount,
            items);
    }

    static PixelBuffer LoadPng(string baseDir, string relativePath)
    {
        var fullPath = Path.GetFullPath(Path.Combine(baseDir, relativePath));
        if (!File.Exists(fullPath))
            throw new FileNotFoundException($"Missing source sprite PNG: {fullPath}", fullPath);

        return PngCodec.Decode(File.ReadAllBytes(fullPath));
    }

    static PixelBuffer LoadCroppedPng(string baseDir, string relativePath) =>
        SpriteCropper.CropToOpaque(LoadPng(baseDir, relativePath), relativePath);

    static (PixelBuffer Sheet, Dictionary<string, FrameRect> Placements) PackFrames(
        IReadOnlyList<(string Key, PixelBuffer Buffer)> items)
    {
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

        return (sheet, placements);
    }

    static SpriteSheetMetadata AssembleMetadata(
        RecipeConfig recipe,
        float drawScale,
        LoadedSprites loaded,
        IReadOnlyDictionary<string, FrameRect> placements)
    {
        var animRects = new Dictionary<string, List<FrameRect>>();
        foreach (var (tag, frames) in loaded.HunterAnims)
        {
            var list = new List<FrameRect>(frames.Count);
            for (var i = 0; i < frames.Count; i++)
            {
                list.Add(placements[$"hunter:{tag}:{i}"]);
            }
            animRects[tag] = list;
        }

        var weaponMeta = new Dictionary<string, WeaponMetadata>();
        foreach (var kind in Enum.GetValues<WeaponKind>())
        {
            var key = kind.ToString();
            var weaponRecipe = recipe.Weapons[key];
            weaponMeta[key] = new WeaponMetadata(
                placements[$"weapon:{key}"],
                weaponRecipe.Pivot,
                weaponRecipe.MuzzlePoint);
        }

        var muzzleRects = new List<FrameRect>(loaded.MuzzleCount);
        for (var i = 0; i < loaded.MuzzleCount; i++)
        {
            muzzleRects.Add(placements[$"muzzle:{i}"]);
        }

        return new SpriteSheetMetadata(
            DrawScale: drawScale,
            Hunter: new HunterMetadata(
                FrameWidth: loaded.FrameWidth,
                FrameHeight: loaded.FrameHeight,
                ShoulderPivot: recipe.Hunter.ShoulderPivot,
                Animations: animRects,
                BackArm: new ArmMetadata(placements["hunter:backArm"], recipe.Hunter.BackArm.Pivot),
                FrontArm: new ArmMetadata(placements["hunter:frontArm"], recipe.Hunter.FrontArm.Pivot)),
            Weapons: weaponMeta,
            MuzzleFlash: new MuzzleFlashMetadata(muzzleRects, recipe.MuzzleFlash.Pivot));
    }

    sealed record LoadedSprites(
        int FrameWidth,
        int FrameHeight,
        Dictionary<string, List<PixelBuffer>> HunterAnims,
        int MuzzleCount,
        List<(string Key, PixelBuffer Buffer)> Items);
}
