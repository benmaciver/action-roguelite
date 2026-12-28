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
                BuildBodyFrame(recipe, scale, bobY: 0f, frontLegAngle: 0.05f, rearLegAngle: -0.05f),
                BuildBodyFrame(recipe, scale, bobY: 2f, frontLegAngle: 0.05f, rearLegAngle: -0.05f)
            ],
            ["run"] = BuildRunFrames(recipe, scale),
            ["jump"] =
            [
                BuildBodyFrame(recipe, scale, bobY: -2f, frontLegAngle: -0.45f, rearLegAngle: 0.35f)
            ],
            ["fall"] =
            [
                BuildBodyFrame(recipe, scale, bobY: 0f, frontLegAngle: 0.25f, rearLegAngle: -0.35f)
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
            frames.Add(BuildBodyFrame(recipe, scale, bob, frontLegAngle: swing, rearLegAngle: -swing));
        }
        return frames;
    }

    // Cover Art V (1:1 48x84): Detailed Samurai leather jacket with cyan inner collar,
    // swept undercut hair + chrome temple plate, dark sunglasses, darker indigo jeans, dark high-top sneakers.
    static PixelBuffer BuildBodyFrame(
        RecipeConfig recipe,
        float scale,
        float bobY,
        float frontLegAngle,
        float rearLegAngle)
    {
        var p = recipe.Palette;
        var h = recipe.Hunter;
        var canvas = new WorldCanvas(h.CanvasWidthWorld, h.CanvasHeightWorld, scale);

        var outline = RgbaColor.FromHex(p.Outline);
        var centerX = h.CanvasWidthWorld * 0.5f;
        var hipY = h.CanvasHeightWorld - h.LegLengthWorld - 3f + bobY;
        var torsoTopY = hipY - h.TorsoHeightWorld;
        var headTopY = torsoTopY - h.HeadHeightWorld + 4f;

        var neonCyan = RgbaColor.FromHex("#00f0ff");
        var cyanMid = RgbaColor.FromHex("#06b6d4");
        var cyanDark = RgbaColor.FromHex("#0e7490");

        var leatherHi = RgbaColor.FromHex("#5c3221");
        var leatherBase = RgbaColor.FromHex("#3b1f14");
        var leatherShadow = RgbaColor.FromHex("#21100a");
        var teeDark = RgbaColor.FromHex("#141821");
        var samuraiGold = RgbaColor.FromHex("#eab308");
        var samuraiRed = RgbaColor.FromHex("#b91c1c");

        var hairDark = RgbaColor.FromHex("#231714");
        var hairBase = RgbaColor.FromHex("#38231e");
        var hairHi = RgbaColor.FromHex("#593a31");
        var chrome = RgbaColor.FromHex("#94a3b8");
        var chromeHi = RgbaColor.FromHex("#cbd5e1");

        var shadesFrame = RgbaColor.FromHex("#090b10");
        var shadesLens = RgbaColor.FromHex("#1e293b");
        var shadesGlint = RgbaColor.FromHex("#38bdf8");

        // Darker indigo blue jeans
        var jeansHi = RgbaColor.FromHex("#1e3a8a");
        var jeansBase = RgbaColor.FromHex("#172554");
        var jeansShadow = RgbaColor.FromHex("#0f172a");
        var jeansRear = RgbaColor.FromHex("#0c1324");

        // Darker high-top sneakers (charcoal/oxblood upper + muted slate-white sole & toe-cap)
        var sneakerUpper = RgbaColor.FromHex("#18181b");
        var sneakerAccent = RgbaColor.FromHex("#7f1d1d");
        var sneakerSole = RgbaColor.FromHex("#94a3b8");
        var sneakerRearUpper = RgbaColor.FromHex("#0f1014");
        var sneakerRearAccent = RgbaColor.FromHex("#450a0a");
        var sneakerRearSole = RgbaColor.FromHex("#64748b");

        // 1. Rear leg (darker jeans + darker high-top sneakers)
        DrawLegWithHighTops(canvas, centerX - 2.5f, hipY, h.LegLengthWorld - 2f, rearLegAngle,
            jeansRear, jeansRear, jeansRear, sneakerRearUpper, sneakerRearAccent, sneakerRearSole);

        // 2. Tall popped Samurai collar wrapping behind/beside neck with glowing cyan lining
        var torsoX = centerX - h.TorsoWidthWorld * 0.5f - 2f;
        var torsoW = h.TorsoWidthWorld + 4f;
        canvas.FillRect(torsoX, torsoTopY - 8f, 11f, 10f, leatherBase, leatherHi, leatherShadow);
        canvas.FillRect(torsoX + 2f, torsoTopY - 7f, 7f, 7f, cyanDark);
        canvas.FillRect(torsoX + 4f, torsoTopY - 6f, 4f, 6f, neonCyan);

        // 3. Torso: Samurai leather jacket worn on with lapel folds, pocket, and dark tee
        canvas.FillRect(torsoX, torsoTopY, torsoW, h.TorsoHeightWorld, leatherBase, leatherHi, leatherShadow);
        // Shoulder seam & panel shading
        canvas.FillRect(torsoX + 1f, torsoTopY + 1f, 8f, 5f, leatherHi);
        canvas.FillRect(torsoX + 2f, torsoTopY + 15f, 6f, 5f, leatherShadow); // side pocket
        canvas.FillRect(torsoX + 3f, torsoTopY + 15f, 4f, 1f, chrome);       // pocket zip

        // Open V-front showing charcoal tee + Samurai chest emblem + cyan collar trim
        canvas.FillRect(centerX + 2f, torsoTopY + 1f, 6f, 13f, teeDark);
        canvas.FillRect(centerX + 1f, torsoTopY, 2f, 13f, cyanMid);
        canvas.FillRect(centerX + 1f, torsoTopY + 1f, 1f, 10f, neonCyan);
        canvas.FillRect(centerX + 4f, torsoTopY + 5f, 3f, 3f, samuraiRed);
        canvas.FillRect(centerX + 4f, torsoTopY + 9f, 3f, 2f, samuraiGold);

        // Ribbed leather hem & belt buckle
        canvas.FillRect(torsoX, hipY - 4f, torsoW, 4f, leatherShadow);
        canvas.FillRect(centerX + 2f, hipY - 4f, 4f, 3f, chrome);

        // 4. Front leg (darker blue jeans + darker high-top sneakers)
        DrawLegWithHighTops(canvas, centerX + 2.5f, hipY, h.LegLengthWorld - 2f, frontLegAngle,
            jeansBase, jeansHi, jeansShadow, sneakerUpper, sneakerAccent, sneakerSole);

        // 5. Head: warm skin, sculpted jaw/nose, swept undercut hair, chrome temple, sunglasses
        var headX = centerX - h.HeadWidthWorld * 0.5f;
        canvas.FillRect(headX, headTopY, h.HeadWidthWorld, h.HeadHeightWorld,
            RgbaColor.FromHex(p.SkinBase), RgbaColor.FromHex(p.SkinHighlight), RgbaColor.FromHex(p.SkinShadow));
        // Subtle nose bridge & mouth line
        canvas.FillRect(headX + h.HeadWidthWorld - 2f, headTopY + 11f, 2f, 2f, RgbaColor.FromHex(p.SkinShadow));
        canvas.FillRect(headX + h.HeadWidthWorld - 5f, headTopY + 15f, 4f, 1f, RgbaColor.FromHex(p.SkinShadow));

        // Swept undercut hair + side-shaved fade
        canvas.FillRect(headX - 2f, headTopY - 3f, h.HeadWidthWorld + 3f, 5f, hairBase, hairHi, hairDark);
        canvas.FillRect(headX + h.HeadWidthWorld - 5f, headTopY - 4f, 6f, 4f, hairHi);
        canvas.FillRect(headX, headTopY + 2f, 6f, 7f, hairDark);
        // Chrome cyber-temple plate + subtle cheek cyberware trace
        canvas.FillRect(headX + 3f, headTopY + 4f, 3f, 3f, chrome, chromeHi, null);
        canvas.FillRect(headX + h.HeadWidthWorld - 6f, headTopY + 13f, 4f, 1f, cyanDark);

        // Sleek dark cyberpunk sunglasses with diagonal glint
        var shadesX = headX + 5f;
        var shadesY = headTopY + 7f;
        canvas.FillRect(shadesX - 2f, shadesY + 1f, 3f, 1f, shadesFrame); // temple arm
        canvas.FillRect(shadesX, shadesY, h.HeadWidthWorld - 3f, 5f, shadesFrame);
        canvas.FillRect(shadesX + 2f, shadesY + 1f, h.HeadWidthWorld - 6f, 3f, shadesLens);
        canvas.FillRect(shadesX + 10f, shadesY + 1f, 3f, 1f, shadesGlint);
        canvas.FillRect(shadesX + 9f, shadesY + 2f, 2f, 1f, shadesGlint);

        return canvas.Render(addOutline: true, outlineColor: outline);
    }

    static void DrawLegWithHighTops(
        WorldCanvas canvas,
        float hipX,
        float hipY,
        float length,
        float angleRad,
        RgbaColor jeansBase,
        RgbaColor jeansHi,
        RgbaColor jeansShadow,
        RgbaColor sneakerUpper,
        RgbaColor sneakerAccent,
        RgbaColor sneakerSole)
    {
        var pantsLen = length * 0.66f;
        var shoeLen = length * 0.34f;
        var sin = MathF.Sin(angleRad);
        var cos = MathF.Cos(angleRad);

        var pantsCx = hipX + sin * (pantsLen * 0.5f);
        var pantsCy = hipY + cos * (pantsLen * 0.5f);
        canvas.FillRotatedRect(pantsCx, pantsCy, 7.5f, pantsLen, -angleRad, jeansBase, jeansHi, jeansShadow);

        // Sneaker upper + dark red ankle/side panel
        var upperLen = shoeLen * 0.64f;
        var upperCx = hipX + sin * (pantsLen + upperLen * 0.5f) + 1f;
        var upperCy = hipY + cos * (pantsLen + upperLen * 0.5f);
        canvas.FillRotatedRect(upperCx, upperCy, 9f, upperLen, -angleRad, sneakerUpper, sneakerAccent, null);

        // Muted rubber sole & toe-cap
        var soleLen = shoeLen * 0.36f;
        var soleCx = hipX + sin * (pantsLen + upperLen + soleLen * 0.5f) + 2f;
        var soleCy = hipY + cos * (pantsLen + upperLen + soleLen * 0.5f);
        canvas.FillRotatedRect(soleCx, soleCy, 10.5f, soleLen, -angleRad, sneakerSole);
    }

    public static (PixelBuffer Buffer, PivotPoint Pivot) BuildAimArm(RecipeConfig recipe, float scale)
    {
        var p = recipe.Palette;
        var canvas = new WorldCanvas(20f, 12f, scale);

        // Detailed Samurai leather jacket sleeve + cyan cuff seam + fingerless glove
        canvas.FillRect(2f, 3f, 12f, 6f, RgbaColor.FromHex("#3b1f14"), RgbaColor.FromHex("#5c3221"), RgbaColor.FromHex("#21100a"));
        canvas.FillRect(3f, 4f, 3f, 4f, RgbaColor.FromHex("#5c3221")); // shoulder pad
        canvas.FillRect(12f, 3f, 2f, 6f, RgbaColor.FromHex("#00f0ff")); // cyan cuff glow
        canvas.FillRect(14f, 3f, 4f, 6f, RgbaColor.FromHex("#18181b"), null, RgbaColor.FromHex("#09090b"));

        var buffer = canvas.Render(addOutline: true, outlineColor: RgbaColor.FromHex(p.Outline));
        var pivot = new PivotPoint(4f / scale, 6f / scale);
        return (buffer, pivot);
    }
}
