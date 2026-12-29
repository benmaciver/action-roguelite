using Hunter.Sim;
using Xunit;

namespace Hunter.Tests;

public class WeaponSpriteTransformTests
{
    [Theory]
    [InlineData(1f, 9f, 6f, 5f, false, 6f, 5f)]
    [InlineData(0f, 9f, 6f, 5f, false, 6f, 5f)]
    [InlineData(-1f, 9f, 6f, 5f, true, 6f, 4f)]
    [InlineData(-1f, 10f, 7f, 5.5f, true, 7f, 4.5f)]
    public void Compute_Facing_FlipsVerticallyAndAdjustsOriginYWhenNegative(
        float facing,
        float frameHeight,
        float pivotX,
        float pivotY,
        bool expectedFlip,
        float expectedOriginX,
        float expectedOriginY)
    {
        var transform = WeaponSpriteTransform.Compute(
            shoulderX: 0f,
            shoulderY: 0f,
            aimAngle: 0f,
            facing: facing,
            drawScale: 2f,
            frameHeight: frameHeight,
            pivotX: pivotX,
            pivotY: pivotY,
            muzzleX: 20f,
            muzzleY: 4.5f);

        Assert.Equal(expectedFlip, transform.FlipVertically);
        Assert.Equal(expectedOriginX, transform.OriginX, precision: 3);
        Assert.Equal(expectedOriginY, transform.OriginY, precision: 3);
    }

    [Theory]
    // Facing right (aimAngle = 0): dx = (20 - 6) * 2 = 28, dy = (4.5 - 5) * 2 = -1
    [InlineData(1f, 0f, 128f, 199f)]
    // Facing right, aiming straight down (pi/2): (28, -1) -> (1, 28)
    [InlineData(1f, MathF.PI / 2f, 101f, 228f)]
    // Facing right, aiming straight up (-pi/2): (28, -1) -> (-1, -28)
    [InlineData(1f, -MathF.PI / 2f, 99f, 172f)]
    // Facing left (aimAngle = pi), flipped vertically: local (28, +1) rotated pi -> (-28, -1)
    [InlineData(-1f, MathF.PI, 72f, 199f)]
    // Facing left, aiming down-left (3*pi/4): local (28, +1) rotated 135 deg
    [InlineData(-1f, 3f * MathF.PI / 4f, 79.4939f, 219.0919f)]
    // Facing left, aiming up-left (-3*pi/4): local (28, +1) rotated -135 deg
    [InlineData(-1f, -3f * MathF.PI / 4f, 80.9081f, 179.4939f)]
    public void Compute_MuzzleWorldPosition_RotatesAndFlipsWithFacing(
        float facing,
        float aimAngle,
        float expectedMuzzleWorldX,
        float expectedMuzzleWorldY)
    {
        var transform = WeaponSpriteTransform.Compute(
            shoulderX: 100f,
            shoulderY: 200f,
            aimAngle: aimAngle,
            facing: facing,
            drawScale: 2f,
            frameHeight: 9f,
            pivotX: 6f,
            pivotY: 5f,
            muzzleX: 20f,
            muzzleY: 4.5f);

        Assert.Equal(expectedMuzzleWorldX, transform.MuzzleWorldX, precision: 3);
        Assert.Equal(expectedMuzzleWorldY, transform.MuzzleWorldY, precision: 3);
    }

    [Theory]
    [InlineData(3, 2, 0)]
    [InlineData(2, 2, 1)]
    [InlineData(1, 2, 1)]
    [InlineData(3, 1, 0)]
    [InlineData(2, 1, 0)]
    public void SelectMuzzleFlashFrameIndex_MapsDecayTicksAcrossAvailableFrames(
        int muzzleFlashTicks,
        int frameCount,
        int expectedFrameIndex)
    {
        var index = WeaponSpriteTransform.SelectMuzzleFlashFrameIndex(muzzleFlashTicks, frameCount);

        Assert.Equal(expectedFrameIndex, index);
    }
}
