using System.Text.Json;
using Hunter.AssetGen.Export;
using Hunter.AssetGen.Imaging;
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
    public void RecipeConfig_LoadsDefaultDrawScaleHunterAndAllWeapons()
    {
        var recipe = RecipeConfig.Load(FindRecipePath());

        Assert.Equal(1.7f, recipe.DrawScale);
        Assert.NotNull(recipe.Hunter);
        Assert.Equal(HunterSpritePose.IdleFrameCount, recipe.Hunter.Animations["idle"].Count);
        Assert.Equal(HunterSpritePose.RunFrameCount, recipe.Hunter.Animations["run"].Count);
        Assert.Equal(HunterSpritePose.JumpFrameCount, recipe.Hunter.Animations["jump"].Count);
        Assert.Equal(HunterSpritePose.FallFrameCount, recipe.Hunter.Animations["fall"].Count);

        foreach (var kind in Enum.GetValues<WeaponKind>())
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

            Assert.Equal(1.7f, metadata.DrawScale);
            Assert.Equal(34, metadata.Hunter.FrameWidth);
            Assert.Equal(54, metadata.Hunter.FrameHeight);
            Assert.True(metadata.Hunter.ShoulderPivot.X > 0 && metadata.Hunter.ShoulderPivot.Y > 0);

            Assert.Equal(8, metadata.Hunter.Animations["idle"].Count);
            Assert.Equal(10, metadata.Hunter.Animations["run"].Count);
            Assert.Equal(4, metadata.Hunter.Animations["jump"].Count);
            Assert.Equal(3, metadata.Hunter.Animations["fall"].Count);

            foreach (var (tag, frames) in metadata.Hunter.Animations)
            {
                foreach (var frame in frames)
                {
                    AssertFrameWithinSheetAndNonEmpty(sheet, frame, $"hunter:{tag}");
                    if (tag == "idle")
                        AssertFeetFlushWithBottom(sheet, frame, $"hunter:{tag}");
                }
            }

            AssertFrameWithinSheetAndNonEmpty(sheet, metadata.Hunter.BackArm.Frame, "backArm");
            AssertFrameWithinSheetAndNonEmpty(sheet, metadata.Hunter.FrontArm.Frame, "frontArm");

            foreach (var kind in Enum.GetValues<WeaponKind>())
            {
                var key = kind.ToString();
                Assert.True(metadata.Weapons.TryGetValue(key, out var weaponMeta), $"Missing weapon metadata for {key}");
                AssertFrameWithinSheetAndNonEmpty(sheet, weaponMeta.Frame, $"weapon:{key}");
                Assert.True(weaponMeta.MuzzlePoint.X > weaponMeta.Pivot.X, $"Weapon {key} muzzlePoint should be ahead of pivot.");
            }

            Assert.Single(metadata.MuzzleFlash.Frames);
            AssertFrameWithinSheetAndNonEmpty(sheet, metadata.MuzzleFlash.Frames[0], "muzzleFlash");

            // Verify contract compatibility with HunterSheetMetadata in Hunter.Sim
            var simMetadata = HunterSheetMetadata.ParseAndValidate(
                File.ReadAllText(result.JsonPath),
                sheet.Width,
                sheet.Height,
                "hunter-sheet.json");
            Assert.Equal(metadata.DrawScale, simMetadata.DrawScale);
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
            var result = AssetExporter.Export(FindRecipePath(), outDir, scaleOverride: 2.5f);
            var metadata = JsonSerializer.Deserialize<SpriteSheetMetadata>(
                File.ReadAllText(result.JsonPath),
                SpriteSheetMetadata.JsonOptions)!;

            Assert.Equal(2.5f, metadata.DrawScale);
        }
        finally
        {
            if (Directory.Exists(outDir)) Directory.Delete(outDir, recursive: true);
        }
    }

    [Fact]
    public void Cli_ExportCommand_AcceptsScaleAndOutFlags()
    {
        var outDir = Path.Combine(Path.GetTempPath(), "hunter-assetgen-cli-export-" + Guid.NewGuid().ToString("N"));
        try
        {
            var exitCode = Program.Run(["export", "--scale", "2.5", "--out", outDir]);
            Assert.Equal(0, exitCode);

            var jsonPath = Path.Combine(outDir, "hunter-sheet.json");
            Assert.True(File.Exists(jsonPath));
            var metadata = JsonSerializer.Deserialize<SpriteSheetMetadata>(
                File.ReadAllText(jsonPath),
                SpriteSheetMetadata.JsonOptions)!;

            Assert.Equal(2.5f, metadata.DrawScale);
        }
        finally
        {
            if (Directory.Exists(outDir)) Directory.Delete(outDir, recursive: true);
        }
    }

    static void AssertFrameWithinSheetAndNonEmpty(Rasterization.PixelBuffer sheet, FrameRect frame, string label)
    {
        Assert.True(frame.X >= 0 && frame.Y >= 0, $"{label} origin must be non-negative.");
        Assert.True(frame.Width > 0 && frame.Height > 0, $"{label} dimensions must be positive.");
        Assert.True(frame.X + frame.Width <= sheet.Width, $"{label} exceeds sheet width.");
        Assert.True(frame.Y + frame.Height <= sheet.Height, $"{label} exceeds sheet height.");

        var hasOpaque = false;
        for (var y = frame.Y; y < frame.Y + frame.Height && !hasOpaque; y++)
        {
            for (var x = frame.X; x < frame.X + frame.Width; x++)
            {
                if (sheet.GetPixel(x, y).A > 0)
                {
                    hasOpaque = true;
                    break;
                }
            }
        }

        Assert.True(hasOpaque, $"{label} frame must contain at least one opaque pixel.");
    }

    static void AssertFeetFlushWithBottom(Rasterization.PixelBuffer sheet, FrameRect frame, string label)
    {
        var bottomY = frame.Y + frame.Height - 1;
        var hasBottomPixel = false;
        for (var x = frame.X; x < frame.X + frame.Width; x++)
        {
            if (sheet.GetPixel(x, bottomY).A > 0)
            {
                hasBottomPixel = true;
                break;
            }
        }

        Assert.True(hasBottomPixel, $"{label} feet should touch the bottom row of the cropped frame.");
    }
}
