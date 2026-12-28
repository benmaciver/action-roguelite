using Hunter.AssetGen.Export;
using Hunter.AssetGen.Rasterization;
using Hunter.AssetGen.Recipes;

namespace Hunter.AssetGen.Builders;

public static class HunterBuilder
{
    public static Dictionary<string, List<PixelBuffer>> BuildAnimations(RecipeConfig recipe, float scale)
    {
        var anims = new Dictionary<string, List<PixelBuffer>>
        {
            ["idle"] =
            [
                BuildBodyFrame(recipe, scale, bobY: 0f, frontLegAngle: 0.05f, rearLegAngle: -0.05f, tailOffsetY: 0f),
                BuildBodyFrame(recipe, scale, bobY: 2f, frontLegAngle: 0.05f, rearLegAngle: -0.05f, tailOffsetY: 1f)
            ],
            ["run"] = BuildRunFrames(recipe, scale),
            ["jump"] =
            [
                BuildBodyFrame(recipe, scale, bobY: -2f, frontLegAngle: -0.45f, rearLegAngle: 0.35f, tailOffsetY: 2f)
            ],
            ["fall"] =
            [
                BuildBodyFrame(recipe, scale, bobY: 0f, frontLegAngle: 0.25f, rearLegAngle: -0.35f, tailOffsetY: -2f)
            ]
        };
        return anims;
    }

    static List<PixelBuffer> BuildRunFrames(RecipeConfig recipe, float scale)
    {
        var frames = new List<PixelBuffer>(6);
        for (var i = 0; i < 6; i++)
        {
            var phase = (i + 0.25f) * (MathF.PI * 2f / 6f);
            var swing = MathF.Sin(phase) * 0.52f;
            var bob = -MathF.Abs(MathF.Sin(phase)) * 2.5f;
            var tailY = MathF.Cos(phase) * 2f;
            frames.Add(BuildBodyFrame(recipe, scale, bob, frontLegAngle: swing, rearLegAngle: -swing, tailOffsetY: tailY));
        }
        return frames;
    }

    static PixelBuffer BuildBodyFrame(
        RecipeConfig recipe,
        float scale,
        float bobY,
        float frontLegAngle,
        float rearLegAngle,
        float tailOffsetY)
    {
        var p = recipe.Palette;
        var h = recipe.Hunter;
        var canvas = new WorldCanvas(h.CanvasWidthWorld, h.CanvasHeightWorld, scale);

        var outline = RgbaColor.FromHex(p.Outline);
        var centerX = h.CanvasWidthWorld * 0.5f;
        var hipY = h.CanvasHeightWorld - h.LegLengthWorld - 4f + bobY;
        var torsoTopY = hipY - h.TorsoHeightWorld;
        var headTopY = torsoTopY - h.HeadHeightWorld + 2f;

        // 1. Rear leg (darker shading for limb separation)
        DrawLeg(canvas, centerX - 2f, hipY, h.LegLengthWorld - 2f, rearLegAngle,
            RgbaColor.FromHex(p.PantsRear), RgbaColor.FromHex(p.PantsRear),
            RgbaColor.FromHex(p.BootShadow), RgbaColor.FromHex(p.BootShadow));

        // 2. Bandana trailing tail
        canvas.FillRect(
            centerX - h.HeadWidthWorld * 0.5f - 8f,
            headTopY + 4f + tailOffsetY,
            8f,
            4f,
            RgbaColor.FromHex(p.BandanaBase),
            RgbaColor.FromHex(p.BandanaHighlight),
            RgbaColor.FromHex(p.BandanaShadow));

        // 3. Torso (olive tactical vest)
        canvas.FillRect(
            centerX - h.TorsoWidthWorld * 0.5f,
            torsoTopY,
            h.TorsoWidthWorld,
            h.TorsoHeightWorld,
            RgbaColor.FromHex(p.VestBase),
            RgbaColor.FromHex(p.VestHighlight),
            RgbaColor.FromHex(p.VestShadow));

        // 4. Front leg (cargo pants + combat boot)
        DrawLeg(canvas, centerX + 2f, hipY, h.LegLengthWorld - 2f, frontLegAngle,
            RgbaColor.FromHex(p.PantsBase), RgbaColor.FromHex(p.PantsShadow),
            RgbaColor.FromHex(p.BootBase), RgbaColor.FromHex(p.BootShadow));

        // 5. Head (skin + crimson bandana + tactical shades with cyan glint)
        var headX = centerX - h.HeadWidthWorld * 0.5f;
        canvas.FillRect(
            headX,
            headTopY,
            h.HeadWidthWorld,
            h.HeadHeightWorld,
            RgbaColor.FromHex(p.SkinBase),
            RgbaColor.FromHex(p.SkinHighlight),
            RgbaColor.FromHex(p.SkinShadow));

        // Bandana wrap across forehead
        canvas.FillRect(
            headX,
            headTopY,
            h.HeadWidthWorld,
            7f,
            RgbaColor.FromHex(p.BandanaBase),
            RgbaColor.FromHex(p.BandanaHighlight),
            RgbaColor.FromHex(p.BandanaShadow));

        // Tactical shades (right-facing)
        var visorX = headX + h.HeadWidthWorld - 12f;
        var visorY = headTopY + 8f;
        canvas.FillRect(visorX, visorY, 12f, 6f, RgbaColor.FromHex(p.VisorDark));
        canvas.FillRect(visorX + 6f, visorY + 1f, 4f, 2f, RgbaColor.FromHex(p.VisorGlint));

        return canvas.Render(addOutline: true, outlineColor: outline);
    }

    static void DrawLeg(
        WorldCanvas canvas,
        float hipX,
        float hipY,
        float length,
        float angleRad,
        RgbaColor pantsBase,
        RgbaColor pantsShadow,
        RgbaColor bootBase,
        RgbaColor bootShadow)
    {
        var pantsLen = length * 0.68f;
        var bootLen = length * 0.32f;
        var sin = MathF.Sin(angleRad);
        var cos = MathF.Cos(angleRad);

        var pantsCx = hipX + sin * (pantsLen * 0.5f);
        var pantsCy = hipY + cos * (pantsLen * 0.5f);
        canvas.FillRotatedRect(pantsCx, pantsCy, 7f, pantsLen, -angleRad, pantsBase, null, pantsShadow);

        var bootCx = hipX + sin * (pantsLen + bootLen * 0.5f) + 1.5f;
        var bootCy = hipY + cos * (pantsLen + bootLen * 0.5f);
        canvas.FillRotatedRect(bootCx, bootCy, 9f, bootLen, -angleRad, bootBase, null, bootShadow);
    }

    public static (PixelBuffer Buffer, PivotPoint Pivot) BuildAimArm(RecipeConfig recipe, float scale)
    {
        var p = recipe.Palette;
        var widthWorld = 20f;
        var heightWorld = 12f;
        var canvas = new WorldCanvas(widthWorld, heightWorld, scale);

        // Sleeve/shoulder + forearm + gloved hand
        canvas.FillRect(2f, 3f, 7f, 6f, RgbaColor.FromHex(p.VestBase), RgbaColor.FromHex(p.VestHighlight), RgbaColor.FromHex(p.VestShadow));
        canvas.FillRect(8f, 4f, 6f, 4f, RgbaColor.FromHex(p.SkinBase), RgbaColor.FromHex(p.SkinHighlight), RgbaColor.FromHex(p.SkinShadow));
        canvas.FillRect(13f, 3f, 5f, 6f, RgbaColor.FromHex(p.GloveBase), null, RgbaColor.FromHex(p.GloveShadow));

        var buffer = canvas.Render(addOutline: true, outlineColor: RgbaColor.FromHex(p.Outline));
        var pivot = new PivotPoint(4f / scale, 6f / scale);
        return (buffer, pivot);
    }
}
