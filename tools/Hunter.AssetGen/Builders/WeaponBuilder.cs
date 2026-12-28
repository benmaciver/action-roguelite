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
        var spec = recipe.Weapons[kind.ToString()];
        var p = recipe.Palette;
        var canvas = new WorldCanvas(spec.WidthWorld, spec.HeightWorld, scale);

        var baseCol = RgbaColor.FromHex(p.WeaponBase);
        var hiCol = RgbaColor.FromHex(p.WeaponHighlight);
        var shCol = RgbaColor.FromHex(p.WeaponShadow);

        switch (kind)
        {
            case WeaponKind.PulseRifle:
                // Stock, receiver, Picatinny rail, holo optic with cyan glint, curved mag, muzzle brake
                canvas.FillRect(4f, 6f, 28f, 6f, baseCol, hiCol, shCol);
                canvas.FillRect(14f, 3f, 8f, 4f, baseCol, hiCol, shCol);
                canvas.FillRect(16f, 4f, 4f, 2f, RgbaColor.FromHex(p.OpticCyan));
                canvas.FillRect(18f, 11f, 5f, 5f, baseCol, null, shCol);
                canvas.FillRect(31f, 7f, 7f, 4f, baseCol, hiCol, shCol);
                break;

            case WeaponKind.Shotgun:
                // Full stock, receiver, long barrel, underbarrel tube, ribbed pump forend
                canvas.FillRect(3f, 7f, 12f, 7f, baseCol, hiCol, shCol);
                canvas.FillRect(14f, 5f, 30f, 4f, baseCol, hiCol, shCol);
                canvas.FillRect(16f, 9f, 24f, 3f, shCol, baseCol, shCol);
                canvas.FillRect(22f, 9f, 10f, 4f, baseCol, hiCol, shCol);
                break;

            case WeaponKind.Railgun:
                // Long anti-materiel sniper railgun with scope, twin rails, magenta coil slit, muzzle brake
                canvas.FillRect(3f, 8f, 18f, 7f, baseCol, hiCol, shCol);
                canvas.FillRect(14f, 4f, 14f, 4f, baseCol, hiCol, shCol);
                canvas.FillRect(20f, 7f, 30f, 2f, baseCol, hiCol, shCol);
                canvas.FillRect(20f, 11f, 30f, 2f, baseCol, null, shCol);
                canvas.FillRect(22f, 9f, 24f, 2f, RgbaColor.FromHex(p.RailgunMagenta));
                break;

            case WeaponKind.GrenadeLauncher:
                // Stock, 6-shot rotary drum cylinder, wide 40mm barrel, vertical foregrip
                canvas.FillRect(3f, 7f, 10f, 6f, baseCol, hiCol, shCol);
                canvas.FillEllipse(17f, 10f, 6f, 6f, baseCol, hiCol, shCol);
                canvas.FillRect(22f, 6f, 14f, 6f, baseCol, hiCol, shCol);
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

        var frames = new List<PixelBuffer>();
        for (var i = 0; i < 2; i++)
        {
            var w = i == 0 ? 20f : 16f;
            var h = i == 0 ? 16f : 12f;
            var canvas = new WorldCanvas(w, h, scale);
            var cy = h * 0.5f;

            // Directional starburst rays
            canvas.FillRect(2f, cy - 2f, w - 4f, 4f, tip);
            canvas.FillRect(2f, cy - 4f, w * 0.65f, 8f, flame);
            canvas.FillRect(4f, cy - 6f, 4f, 12f, flame);
            canvas.FillRect(2f, cy - 2f, w * 0.4f, 4f, core);

            frames.Add(canvas.Render(addOutline: false));
        }

        var pivot = new PivotPoint(2f / scale, 8f / scale);
        return (frames, pivot);
    }
}
