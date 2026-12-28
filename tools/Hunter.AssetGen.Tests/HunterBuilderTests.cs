using Hunter.AssetGen.Builders;
using Hunter.AssetGen.Rasterization;
using Hunter.AssetGen.Recipes;

namespace Hunter.AssetGen.Tests;

public class HunterBuilderTests
{
    static RecipeConfig LoadDefaultRecipe()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "recipes.json");
        return RecipeConfig.Load(path);
    }

    [Fact]
    public void BuildAnimations_ProducesExpectedFrameCountsAndDistinctPoses()
    {
        var recipe = LoadDefaultRecipe();
        var anims = HunterBuilder.BuildAnimations(recipe, recipe.WorldUnitsPerPixel);

        Assert.Equal(4, anims.Count);
        Assert.Equal(2, anims["idle"].Count);
        Assert.Equal(6, anims["run"].Count);
        Assert.Single(anims["jump"]);
        Assert.Single(anims["fall"]);

        Assert.False(anims["idle"][0].Pixels.SequenceEqual(anims["idle"][1].Pixels));
        Assert.False(anims["jump"][0].Pixels.SequenceEqual(anims["fall"][0].Pixels));

        var runFrames = anims["run"];
        for (var i = 0; i < runFrames.Count; i++)
        {
            for (var j = i + 1; j < runFrames.Count; j++)
            {
                Assert.False(
                    runFrames[i].Pixels.SequenceEqual(runFrames[j].Pixels),
                    $"Run frames {i} and {j} should have distinct silhouettes.");
            }
        }
    }

    [Fact]
    public void BuildAnimations_AllFramesFitWithin48x84WorldBoundsWithUnclippedExteriorOutline()
    {
        var recipe = LoadDefaultRecipe();
        var scale = recipe.WorldUnitsPerPixel;
        var anims = HunterBuilder.BuildAnimations(recipe, scale);
        var outline = RgbaColor.FromHex(recipe.Palette.Outline);

        foreach (var (tag, frames) in anims)
        {
            for (var i = 0; i < frames.Count; i++)
            {
                var buf = frames[i];
                Assert.Equal((int)(48f / scale), buf.Width);
                Assert.Equal((int)(84f / scale), buf.Height);

                for (var y = 0; y < buf.Height; y++)
                {
                    for (var x = 0; x < buf.Width; x++)
                    {
                        var c = buf.GetPixel(x, y);
                        if (x == 0 || x == buf.Width - 1 || y == 0 || y == buf.Height - 1)
                        {
                            Assert.True(
                                c == RgbaColor.Transparent,
                                $"{tag}[{i}] border pixel at ({x},{y}) should be transparent to prevent outline clipping.");
                            continue;
                        }

                        if (c.A > 0 && c != outline)
                        {
                            Assert.True(buf.GetPixel(x - 1, y).A > 0, $"{tag}[{i}] missing left outline at ({x},{y})");
                            Assert.True(buf.GetPixel(x + 1, y).A > 0, $"{tag}[{i}] missing right outline at ({x},{y})");
                            Assert.True(buf.GetPixel(x, y - 1).A > 0, $"{tag}[{i}] missing top outline at ({x},{y})");
                            Assert.True(buf.GetPixel(x, y + 1).A > 0, $"{tag}[{i}] missing bottom outline at ({x},{y})");
                        }
                    }
                }
            }
        }
    }

    [Fact]
    public void BuildAnimations_UsesCommandoBandanaPaletteAndDarkerRearLimbShading()
    {
        var recipe = LoadDefaultRecipe();
        var p = recipe.Palette;
        var anims = HunterBuilder.BuildAnimations(recipe, recipe.WorldUnitsPerPixel);

        var idleColors = CollectUniqueColors(anims["idle"][0]);
        Assert.Contains(RgbaColor.FromHex(p.Outline), idleColors);
        Assert.Contains(RgbaColor.FromHex(p.BandanaHighlight), idleColors);
        Assert.Contains(RgbaColor.FromHex(p.BandanaBase), idleColors);
        Assert.Contains(RgbaColor.FromHex(p.VisorDark), idleColors);
        Assert.Contains(RgbaColor.FromHex(p.VisorGlint), idleColors);
        Assert.Contains(RgbaColor.FromHex(p.VestBase), idleColors);
        Assert.Contains(RgbaColor.FromHex(p.SkinBase), idleColors);
        Assert.Contains(RgbaColor.FromHex(p.PantsBase), idleColors);
        Assert.Contains(RgbaColor.FromHex(p.PantsRear), idleColors);
        Assert.Contains(RgbaColor.FromHex(p.BootBase), idleColors);
        Assert.Contains(RgbaColor.FromHex(p.BootShadow), idleColors);

        var frontPants = RgbaColor.FromHex(p.PantsBase);
        var rearPants = RgbaColor.FromHex(p.PantsRear);
        Assert.True(
            Luminance(rearPants) < Luminance(frontPants),
            "Rear leg pants color must be darker than front leg pants color.");
    }

    [Fact]
    public void BuildAimArm_UsesVestSkinGlovesAndShoulderPivotWithinUpperTorso()
    {
        var recipe = LoadDefaultRecipe();
        var p = recipe.Palette;
        var (armBuffer, armPivot) = HunterBuilder.BuildAimArm(recipe, recipe.WorldUnitsPerPixel);

        var armColors = CollectUniqueColors(armBuffer);
        Assert.Contains(RgbaColor.FromHex(p.Outline), armColors);
        Assert.Contains(RgbaColor.FromHex(p.VestBase), armColors);
        Assert.Contains(RgbaColor.FromHex(p.SkinBase), armColors);
        Assert.Contains(RgbaColor.FromHex(p.GloveBase), armColors);

        Assert.True(armPivot.X > 0 && armPivot.X < armBuffer.Width);
        Assert.True(armPivot.Y > 0 && armPivot.Y < armBuffer.Height);

        var shoulder = recipe.Hunter.ShoulderPivotWorld;
        Assert.Equal(24f, shoulder.X);
        Assert.InRange(shoulder.Y, 26f, 34f);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(2f)]
    [InlineData(4f)]
    public void BuildAnimationsAndAimArm_ScaleInverselyWithWorldUnitsPerPixel(float scale)
    {
        var recipe = LoadDefaultRecipe();
        var anims = HunterBuilder.BuildAnimations(recipe, scale);
        var firstIdle = anims["idle"][0];

        Assert.Equal((int)MathF.Round(48f / scale), firstIdle.Width);
        Assert.Equal((int)MathF.Round(84f / scale), firstIdle.Height);

        var (armBuffer, armPivot) = HunterBuilder.BuildAimArm(recipe, scale);
        Assert.Equal((int)MathF.Round(20f / scale), armBuffer.Width);
        Assert.Equal((int)MathF.Round(12f / scale), armBuffer.Height);
        Assert.Equal(4f / scale, armPivot.X);
        Assert.Equal(6f / scale, armPivot.Y);
    }

    static HashSet<RgbaColor> CollectUniqueColors(PixelBuffer buffer)
    {
        var colors = new HashSet<RgbaColor>();
        for (var y = 0; y < buffer.Height; y++)
        {
            for (var x = 0; x < buffer.Width; x++)
            {
                var c = buffer.GetPixel(x, y);
                if (c.A > 0)
                {
                    colors.Add(c);
                }
            }
        }
        return colors;
    }

    static float Luminance(RgbaColor c) => 0.2126f * c.R + 0.7152f * c.G + 0.0722f * c.B;
}
