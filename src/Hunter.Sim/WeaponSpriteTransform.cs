namespace Hunter.Sim;

/// <summary>Sprite origin, vertical flip state, and world-space muzzle coordinates for an aimed Weapon.</summary>
public readonly record struct WeaponSpriteTransform(
    bool FlipVertically,
    float OriginX,
    float OriginY,
    float MuzzleWorldX,
    float MuzzleWorldY)
{
    public static float ComputeOriginY(float frameHeight, float pivotY, bool flipVertically) =>
        flipVertically ? frameHeight - pivotY : pivotY;

    public static int SelectMuzzleFlashFrameIndex(int muzzleFlashTicks, int frameCount)
    {
        if (frameCount <= 1) return 0;
        return Math.Clamp(Tuning.MuzzleFlashTicks - muzzleFlashTicks, 0, frameCount - 1);
    }

    public static WeaponSpriteTransform Compute(
        float shoulderX,
        float shoulderY,
        float aimAngle,
        float facing,
        float drawScale,
        float frameHeight,
        float pivotX,
        float pivotY,
        float muzzleX,
        float muzzleY)
    {
        var flipVertically = facing < 0f;
        var originY = ComputeOriginY(frameHeight, pivotY, flipVertically);
        var localX = (muzzleX - pivotX) * drawScale;
        var localY = (flipVertically ? -(muzzleY - pivotY) : (muzzleY - pivotY)) * drawScale;
        var cos = MathF.Cos(aimAngle);
        var sin = MathF.Sin(aimAngle);

        return new WeaponSpriteTransform(
            flipVertically,
            pivotX,
            originY,
            shoulderX + (localX * cos - localY * sin),
            shoulderY + (localX * sin + localY * cos));
    }
}
