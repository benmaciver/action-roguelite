using Hunter.AssetGen.Export;
using Hunter.AssetGen.Rasterization;
using Hunter.AssetGen.Recipes;
using Hunter.Sim;

namespace Hunter.AssetGen.Builders;

public static class WeaponBuilder
{
    public static (PixelBuffer Buffer, PivotPoint Pivot, PivotPoint MuzzlePoint) BuildWeapon(
        WeaponKind kind,
        RecipeConfig recipe,
        float scale)
    {
        if (!recipe.Weapons.TryGetValue(kind.ToString(), out var spec))
        {
            throw new InvalidOperationException($"Recipe is missing weapon configuration for '{kind}'.");
        }
        var p = recipe.Palette;
        var canvas = new WorldCanvas(spec.WidthWorld, spec.HeightWorld, scale);

        var baseCol = RgbaColor.FromHex(p.WeaponBase);
        var hiCol = RgbaColor.FromHex(p.WeaponHighlight);
        var shCol = RgbaColor.FromHex(p.WeaponShadow);

        switch (kind)
        {
            case WeaponKind.PulseRifle:
                // Stock, receiver, Picatinny rail, holo optic with cyan glint, curved mag, muzzle brake
                canvas.FillRect(3f, 7f, 28f, 5f, baseCol, hiCol, shCol);
                canvas.FillRect(3f, 9f, 6f, 5f, baseCol, null, shCol);
                canvas.FillRect(11f, 5f, 17f, 2f, baseCol, hiCol, null);
                canvas.FillRect(14f, 3f, 8f, 3f, baseCol, hiCol, shCol);
                canvas.FillRect(16f, 4f, 4f, 2f, RgbaColor.FromHex(p.OpticCyan));
                canvas.FillRect(17f, 11f, 4f, 3f, baseCol, null, shCol);
                canvas.FillRect(18f, 13f, 4f, 3f, baseCol, null, shCol);
                canvas.FillRect(31f, 7f, 5f, 4f, baseCol, hiCol, shCol);
                canvas.FillRect(36f, 6f, 4f, 5f, baseCol, hiCol, shCol);
                break;

            case WeaponKind.Shotgun:
                // Full stock, receiver, long barrel, full-length underbarrel tube, ribbed pump forend
                canvas.FillRect(3f, 7f, 12f, 7f, baseCol, hiCol, shCol);
                canvas.FillRect(14f, 5f, 31f, 4f, baseCol, hiCol, shCol);
                canvas.FillRect(16f, 9f, 26f, 3f, shCol, baseCol, shCol);
                canvas.FillRect(22f, 9f, 11f, 4f, baseCol, hiCol, shCol);
                canvas.FillRect(24f, 10f, 2f, 3f, shCol);
                canvas.FillRect(28f, 10f, 2f, 3f, shCol);
                break;

            case WeaponKind.Railgun:
                // Long anti-materiel sniper railgun with scope, twin rails, magenta coil slit, heavy muzzle brake
                canvas.FillRect(3f, 8f, 18f, 7f, baseCol, hiCol, shCol);
                canvas.FillRect(14f, 4f, 15f, 4f, baseCol, hiCol, shCol);
                canvas.FillRect(20f, 7f, 27f, 2f, baseCol, hiCol, shCol);
                canvas.FillRect(20f, 11f, 27f, 2f, baseCol, null, shCol);
                canvas.FillRect(22f, 9f, 24f, 2f, RgbaColor.FromHex(p.RailgunMagenta));
                canvas.FillRect(46f, 6f, 5f, 8f, baseCol, hiCol, shCol);
                canvas.FillRect(48f, 9f, 3f, 2f, shCol);
                break;

            case WeaponKind.GrenadeLauncher:
                // Stock, 6-shot rotary drum cylinder, wide 40mm barrel, vertical foregrip
                canvas.FillRect(3f, 7f, 10f, 6f, baseCol, hiCol, shCol);
                canvas.FillEllipse(17f, 10f, 6f, 6f, baseCol, hiCol, shCol);
                canvas.FillRect(14f, 8f, 2f, 2f, shCol);
                canvas.FillRect(18f, 8f, 2f, 2f, shCol);
                canvas.FillRect(16f, 12f, 2f, 2f, shCol);
                canvas.FillRect(22f, 6f, 14f, 6f, baseCol, hiCol, shCol);
                canvas.FillRect(34f, 5f, 3f, 8f, baseCol, hiCol, shCol);
                canvas.FillRect(26f, 12f, 4f, 5f, baseCol, null, shCol);
                break;
        }

        var buffer = canvas.Render(addOutline: true, outlineColor: RgbaColor.FromHex(p.Outline));
        var pivot = new PivotPoint(spec.PivotWorld.X / scale, spec.PivotWorld.Y / scale);
        var muzzle = new PivotPoint(spec.MuzzlePointWorld.X / scale, spec.MuzzlePointWorld.Y / scale);
        return (buffer, pivot, muzzle);
    }

    public static (List<PixelBuffer> Frames, PivotPoint Pivot) BuildMuzzleFlash(RecipeConfig recipe, float scale)
    {
        var p = recipe.Palette;
        var core = RgbaColor.FromHex(p.MuzzleCore);
        var flame = RgbaColor.FromHex(p.MuzzleFlame);
        var tip = RgbaColor.FromHex(p.MuzzleTip);

        const float canvasW = 20f;
        const float canvasH = 16f;
        var cy = canvasH * 0.5f;

        var frames = new List<PixelBuffer>(2);

        // Frame 0: primary directional starburst
        var f0 = new WorldCanvas(canvasW, canvasH, scale);
        f0.FillRect(2f, cy - 2f, 17f, 4f, tip);
        f0.FillRotatedRect(9f, cy - 3f, 10f, 3f, -0.55f, tip);
        f0.FillRotatedRect(9f, cy + 3f, 10f, 3f, 0.55f, tip);
        f0.FillRect(3f, 1f, 4f, 14f, tip);
        f0.FillRect(2f, cy - 3f, 12f, 6f, flame);
        f0.FillRect(3f, cy - 5f, 5f, 10f, flame);
        f0.FillRect(2f, cy - 2f, 6f, 4f, core);
        frames.Add(f0.Render(addOutline: false));

        // Frame 1: tighter dissipating starburst
        var f1 = new WorldCanvas(canvasW, canvasH, scale);
        f1.FillRect(2f, cy - 1.5f, 14f, 3f, tip);
        f1.FillRotatedRect(8f, cy - 2.5f, 8f, 2.5f, -0.5f, tip);
        f1.FillRotatedRect(8f, cy + 2.5f, 8f, 2.5f, 0.5f, tip);
        f1.FillRect(2f, cy - 2.5f, 9f, 5f, flame);
        f1.FillRect(3f, cy - 4f, 4f, 8f, flame);
        f1.FillRect(2f, cy - 1.5f, 5f, 3f, core);
        frames.Add(f1.Render(addOutline: false));

        var pivot = new PivotPoint(2f / scale, cy / scale);
        return (frames, pivot);
    }
}
