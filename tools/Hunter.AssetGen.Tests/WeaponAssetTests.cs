using System.Text.Json;
using Hunter.AssetGen.Export;
using Hunter.AssetGen.Imaging;
using Hunter.AssetGen.Rasterization;
using Hunter.AssetGen.Recipes;
using Hunter.Sim;

namespace Hunter.AssetGen.Tests;

public class WeaponAssetTests
{
    static string FindRecipePath()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "recipes.json");
        if (File.Exists(path)) return path;
        throw new FileNotFoundException("recipes.json not found in test output directory.", path);
    }

    [Theory]
    [InlineData(WeaponKind.PulseRifle, 38f, 14f)]
    [InlineData(WeaponKind.Shotgun, 44f, 14f)]
    [InlineData(WeaponKind.Railgun, 50f, 16f)]
    [InlineData(WeaponKind.GrenadeLauncher, 36f, 16f)]
    public void Export_ProducesExpectedWeaponDimensionsAndPivots(
        WeaponKind kind,
        float expectedBodyWidthWorld,
        float expectedBodyHeightWorld)
    {
        var outDir = Path.Combine(Path.GetTempPath(), "hunter-weapon-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var result = AssetExporter.Export(FindRecipePath(), outDir);
            var metadata = JsonSerializer.Deserialize<SpriteSheetMetadata>(
                File.ReadAllText(result.JsonPath),
                SpriteSheetMetadata.JsonOptions)!;

            var weapon = metadata.Weapons[kind.ToString()];
            var scale = metadata.DrawScale;

            // Body + 2px exterior outline padding (4 wu at 2:1)
            Assert.Equal(expectedBodyWidthWorld + 4f, weapon.Frame.Width * scale);
            Assert.Equal(expectedBodyHeightWorld + 4f, weapon.Frame.Height * scale);

            // Pivot inside weapon frame, muzzlePoint ahead of pivot at barrel tip
            Assert.InRange(weapon.Pivot.X, 1f, weapon.Frame.Width - 2f);
            Assert.InRange(weapon.Pivot.Y, 1f, weapon.Frame.Height - 2f);
            Assert.True(weapon.MuzzlePoint.X > weapon.Pivot.X);
            Assert.InRange(weapon.MuzzlePoint.X, weapon.Frame.Width - 3f, weapon.Frame.Width);

            // Combined arm reach (~12 wu from shoulder/center) + barrel reach aligns near Tuning.MuzzleDistance (50)
            const float armReachWorld = 12f;
            var totalReachWorld = armReachWorld + (weapon.MuzzlePoint.X - weapon.Pivot.X) * scale;
            Assert.InRange(totalReachWorld, Tuning.MuzzleDistance - 16f, Tuning.MuzzleDistance + 4f);
        }
        finally
        {
            if (Directory.Exists(outDir)) Directory.Delete(outDir, recursive: true);
        }
    }

    [Fact]
    public void Export_WeaponsUseMilitaryPaletteSignatureAccentsAndUnclippedOutlines()
    {
        var outDir = Path.Combine(Path.GetTempPath(), "hunter-weapon-pal-" + Guid.NewGuid().ToString("N"));
        try
        {
            var recipe = RecipeConfig.Load(FindRecipePath());
            var p = recipe.Palette;
            var outline = RgbaColor.FromHex(p.Outline);
            var baseCol = RgbaColor.FromHex(p.WeaponBase);
            var hiCol = RgbaColor.FromHex(p.WeaponHighlight);
            var shCol = RgbaColor.FromHex(p.WeaponShadow);
            var opticCyan = RgbaColor.FromHex(p.OpticCyan);
            var railgunMagenta = RgbaColor.FromHex(p.RailgunMagenta);

            var result = AssetExporter.Export(FindRecipePath(), outDir);
            var sheet = PngCodec.Decode(File.ReadAllBytes(result.PngPath));

            foreach (var kind in WeaponCatalog.All)
            {
                var frame = result.Metadata.Weapons[kind.ToString()].Frame;
                var allowed = new HashSet<RgbaColor>
                {
                    RgbaColor.Transparent,
                    outline,
                    baseCol,
                    hiCol,
                    shCol
                };
                if (kind == WeaponKind.PulseRifle) allowed.Add(opticCyan);
                if (kind == WeaponKind.Railgun) allowed.Add(railgunMagenta);

                var colorsFound = new HashSet<RgbaColor>();
                for (var y = 0; y < frame.Height; y++)
                {
                    for (var x = 0; x < frame.Width; x++)
                    {
                        var c = sheet.GetPixel(frame.X + x, frame.Y + y);
                        Assert.True(allowed.Contains(c), $"{kind} has unexpected color ({c.R},{c.G},{c.B},{c.A}) at ({x},{y})");
                        colorsFound.Add(c);

                        if (x == 0 || x == frame.Width - 1 || y == 0 || y == frame.Height - 1)
                        {
                            Assert.True(c == RgbaColor.Transparent || c == outline,
                                $"{kind} clipped non-outline pixel at border ({x},{y})");
                        }
                    }
                }

                Assert.Contains(outline, colorsFound);
                Assert.Contains(baseCol, colorsFound);
                Assert.Contains(hiCol, colorsFound);
                Assert.Contains(shCol, colorsFound);

                if (kind == WeaponKind.PulseRifle) Assert.Contains(opticCyan, colorsFound);
                if (kind == WeaponKind.Railgun) Assert.Contains(railgunMagenta, colorsFound);
            }
        }
        finally
        {
            if (Directory.Exists(outDir)) Directory.Delete(outDir, recursive: true);
        }
    }

    [Fact]
    public void Export_MuzzleFlashHasTwoDistinctStarburstFramesWithAlignedPivot()
    {
        var outDir = Path.Combine(Path.GetTempPath(), "hunter-muzzle-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var recipe = RecipeConfig.Load(FindRecipePath());
            var p = recipe.Palette;
            var core = RgbaColor.FromHex(p.MuzzleCore);
            var flame = RgbaColor.FromHex(p.MuzzleFlame);
            var tip = RgbaColor.FromHex(p.MuzzleTip);
            var allowed = new HashSet<RgbaColor> { RgbaColor.Transparent, core, flame, tip };

            var result = AssetExporter.Export(FindRecipePath(), outDir);
            var sheet = PngCodec.Decode(File.ReadAllBytes(result.PngPath));
            var muzzle = result.Metadata.MuzzleFlash;

            Assert.Equal(2, muzzle.Frames.Count);
            Assert.Equal(muzzle.Frames[0].Width, muzzle.Frames[1].Width);
            Assert.Equal(muzzle.Frames[0].Height, muzzle.Frames[1].Height);
            Assert.Equal(muzzle.Frames[0].Height * 0.5f, muzzle.Pivot.Y);

            var frameSignatures = new List<string>();
            foreach (var frame in muzzle.Frames)
            {
                var colorsFound = new HashSet<RgbaColor>();
                var nonEmpty = 0;
                for (var y = 0; y < frame.Height; y++)
                {
                    for (var x = 0; x < frame.Width; x++)
                    {
                        var c = sheet.GetPixel(frame.X + x, frame.Y + y);
                        Assert.True(allowed.Contains(c), $"Muzzle flash has unexpected color ({c.R},{c.G},{c.B},{c.A})");
                        if (c.A > 0)
                        {
                            nonEmpty++;
                            colorsFound.Add(c);
                        }
                    }
                }

                Assert.Contains(core, colorsFound);
                Assert.Contains(flame, colorsFound);
                Assert.Contains(tip, colorsFound);
                frameSignatures.Add($"{nonEmpty}");
            }

            Assert.NotEqual(frameSignatures[0], frameSignatures[1]);
        }
        finally
        {
            if (Directory.Exists(outDir)) Directory.Delete(outDir, recursive: true);
        }
    }

    [Fact]
    public void BuildWeapon_ThrowsInvalidOperationException_WhenWeaponKindMissing()
    {
        var recipe = RecipeConfig.Load(FindRecipePath());
        recipe.Weapons.Remove(WeaponKind.Railgun.ToString());

        var ex = Assert.Throws<InvalidOperationException>(
            () => Builders.WeaponBuilder.BuildWeapon(WeaponKind.Railgun, recipe, recipe.WorldUnitsPerPixel));

        Assert.Contains(WeaponKind.Railgun.ToString(), ex.Message);
    }
}
