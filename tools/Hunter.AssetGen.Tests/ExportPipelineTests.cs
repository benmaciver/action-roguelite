using System.Text.Json;
using Hunter.AssetGen.Export;
using Hunter.AssetGen.Imaging;
using Hunter.AssetGen.Rasterization;
using Hunter.AssetGen.Recipes;
using Hunter.Sim;

namespace Hunter.AssetGen.Tests;

public class ExportPipelineTests
{
    static string FindRecipePath()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "recipes.json");
        if (File.Exists(path)) return path;
        throw new FileNotFoundException("recipes.json not found in test output directory.", path);
    }

    [Fact]
    public void RecipeConfig_LoadsDefaultScalePaletteHunterAndAllWeapons()
    {
        var recipe = RecipeConfig.Load(FindRecipePath());

        Assert.Equal(2f, recipe.WorldUnitsPerPixel);
        Assert.NotNull(recipe.Palette);
        Assert.NotNull(recipe.Hunter);
        Assert.Equal(48f, recipe.Hunter.CanvasWidthWorld);
        Assert.Equal(84f, recipe.Hunter.CanvasHeightWorld);

        foreach (var kind in WeaponCatalog.All)
        {
            Assert.True(recipe.Weapons.ContainsKey(kind.ToString()), $"Missing weapon recipe for {kind}");
        }
    }

    [Fact]
    public void Export_WritesReadablePngAndCompleteMetadataContract()
    {
        var outDir = Path.Combine(Path.GetTempPath(), "hunter-assetgen-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var result = AssetExporter.Export(FindRecipePath(), outDir);

            Assert.True(File.Exists(result.PngPath));
            Assert.True(File.Exists(result.JsonPath));

            var sheet = PngCodec.Decode(File.ReadAllBytes(result.PngPath));
            var metadata = JsonSerializer.Deserialize<SpriteSheetMetadata>(
                File.ReadAllText(result.JsonPath),
                SpriteSheetMetadata.JsonOptions)!;

            Assert.Equal(2f, metadata.DrawScale);
            Assert.Equal(24, metadata.Hunter.FrameWidth);
            Assert.Equal(42, metadata.Hunter.FrameHeight);
            Assert.True(metadata.Hunter.ShoulderPivot.X > 0 && metadata.Hunter.ShoulderPivot.Y > 0);

            Assert.Equal(2, metadata.Hunter.Animations["idle"].Count);
            Assert.Equal(6, metadata.Hunter.Animations["run"].Count);
            Assert.Single(metadata.Hunter.Animations["jump"]);
            Assert.Single(metadata.Hunter.Animations["fall"]);

            var recipe = RecipeConfig.Load(FindRecipePath());
            var allowedColors = recipe.Palette.AllColors().ToHashSet();
            allowedColors.Add(RgbaColor.Transparent);

            foreach (var (tag, frames) in metadata.Hunter.Animations)
            {
                foreach (var frame in frames)
                {
                    AssertFrameWithinSheetAndNonEmpty(sheet, frame, $"hunter:{tag}");
                    AssertNoClippedBorderAndValidPalette(sheet, frame, allowedColors, $"hunter:{tag}");
                }
            }

            AssertFrameWithinSheetAndNonEmpty(sheet, metadata.Hunter.AimArm.Frame, "aimArm");

            foreach (var kind in WeaponCatalog.All)
            {
                var key = kind.ToString();
                Assert.True(metadata.Weapons.TryGetValue(key, out var weaponMeta), $"Missing weapon metadata for {key}");
                AssertFrameWithinSheetAndNonEmpty(sheet, weaponMeta.Frame, $"weapon:{key}");
                Assert.True(weaponMeta.MuzzlePoint.X > weaponMeta.Pivot.X, $"Weapon {key} muzzlePoint should be ahead of pivot.");
            }

            Assert.NotEmpty(metadata.MuzzleFlash.Frames);
            foreach (var frame in metadata.MuzzleFlash.Frames)
            {
                AssertFrameWithinSheetAndNonEmpty(sheet, frame, "muzzleFlash");
            }
        }
        finally
        {
            if (Directory.Exists(outDir)) Directory.Delete(outDir, recursive: true);
        }
    }

    [Fact]
    public void Export_RespectsScaleOverride()
    {
        var outDir = Path.Combine(Path.GetTempPath(), "hunter-assetgen-scale-" + Guid.NewGuid().ToString("N"));
        try
        {
            var result = AssetExporter.Export(FindRecipePath(), outDir, scaleOverride: 1f);
            var metadata = JsonSerializer.Deserialize<SpriteSheetMetadata>(
                File.ReadAllText(result.JsonPath),
                SpriteSheetMetadata.JsonOptions)!;

            Assert.Equal(1f, metadata.DrawScale);
            Assert.Equal(48, metadata.Hunter.FrameWidth);
            Assert.Equal(84, metadata.Hunter.FrameHeight);
        }
        finally
        {
            if (Directory.Exists(outDir)) Directory.Delete(outDir, recursive: true);
        }
    }

    [Fact]
    public void Cli_ExportCommand_AcceptsScaleAndOutFlags()
    {
        var outDir = Path.Combine(Path.GetTempPath(), "hunter-assetgen-cli-" + Guid.NewGuid().ToString("N"));
        try
        {
            var exitCode = Program.Run(["export", "--scale", "2", "--out", outDir]);
            Assert.Equal(0, exitCode);
            Assert.True(File.Exists(Path.Combine(outDir, "hunter-sheet.png")));
            Assert.True(File.Exists(Path.Combine(outDir, "hunter-sheet.json")));
        }
        finally
        {
            if (Directory.Exists(outDir)) Directory.Delete(outDir, recursive: true);
        }
    }

    static void AssertFrameWithinSheetAndNonEmpty(PixelBuffer sheet, FrameRect frame, string label)
    {
        Assert.True(frame.X >= 0 && frame.Y >= 0, $"{label} negative origin");
        Assert.True(frame.Width > 0 && frame.Height > 0, $"{label} non-positive size");
        Assert.True(frame.X + frame.Width <= sheet.Width, $"{label} exceeds sheet width");
        Assert.True(frame.Y + frame.Height <= sheet.Height, $"{label} exceeds sheet height");

        var opaqueCount = 0;
        for (var y = 0; y < frame.Height; y++)
        {
            for (var x = 0; x < frame.Width; x++)
            {
                if (sheet.GetPixel(frame.X + x, frame.Y + y).A > 0)
                {
                    opaqueCount++;
                }
            }
        }
        Assert.True(opaqueCount > 0, $"{label} frame has no opaque pixels");
    }

    static void AssertNoClippedBorderAndValidPalette(
        PixelBuffer sheet,
        FrameRect frame,
        HashSet<RgbaColor> allowedColors,
        string label)
    {
        for (var y = 0; y < frame.Height; y++)
        {
            for (var x = 0; x < frame.Width; x++)
            {
                var c = sheet.GetPixel(frame.X + x, frame.Y + y);
                Assert.True(allowedColors.Contains(c), $"{label} unexpected color ({c.R},{c.G},{c.B},{c.A}) at ({x},{y})");

                // Top, left, right borders should remain transparent so exterior outline is never clipped.
                // Bottom row may hold the boot outline or have 1px margin; we ensure at least 1px margin on top/left/right.
                if (x == 0 || x == frame.Width - 1 || y == 0)
                {
                    Assert.Equal(RgbaColor.Transparent, c);
                }
            }
        }
    }
}
