using Hunter.Sim;

namespace Hunter.Tests;

public class ProjectileVisualsTests
{
    [Theory]
    [InlineData(WeaponKind.AssaultRifle, 33f, 12f, 27f, 6f, 0f, -3f / 27f)]
    [InlineData(WeaponKind.SniperRifle, 66f, 13.5f, 57f, 4.5f, 0f, -4.5f / 57f)]
    [InlineData(WeaponKind.Shotgun, 22f, 14f, 14f, 8f, 0f, -4f / 14f)]
    [InlineData(WeaponKind.GrenadeLauncher, 13f, 13f, 8f, 7f, 0.5f, 0.5f)]
    public void GetScale_ReturnsExpectedVisualDimensions(
        WeaponKind weaponKind,
        float expectedGlowLength,
        float expectedGlowThickness,
        float expectedCoreLength,
        float expectedCoreThickness,
        float expectedGlowOriginX,
        float expectedCoreOriginX)
    {
        var scale = ProjectileVisuals.GetScale(weaponKind);

        Assert.Equal(expectedGlowLength, scale.GlowLength);
        Assert.Equal(expectedGlowThickness, scale.GlowThickness);
        Assert.Equal(expectedCoreLength, scale.CoreLength);
        Assert.Equal(expectedCoreThickness, scale.CoreThickness);
        Assert.Equal(expectedGlowOriginX, scale.GlowOriginX, precision: 4);
        Assert.Equal(expectedCoreOriginX, scale.CoreOriginX, precision: 4);
    }
}
