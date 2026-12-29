using Hunter.Sim;

namespace Hunter.Tests;

public class ProjectileVisualsTests
{
    [Theory]
    [InlineData(WeaponKind.AssaultRifle, 33f, 12f, 27f, 6f)]
    [InlineData(WeaponKind.SniperRifle, 66f, 13.5f, 57f, 4.5f)]
    [InlineData(WeaponKind.Shotgun, 22f, 14f, 14f, 8f)]
    [InlineData(WeaponKind.GrenadeLauncher, 26f, 26f, 16f, 14f)]
    public void GetScale_ReturnsExpectedVisualDimensions(
        WeaponKind weaponKind,
        float expectedGlowLength,
        float expectedGlowThickness,
        float expectedCoreLength,
        float expectedCoreThickness)
    {
        var scale = ProjectileVisuals.GetScale(weaponKind);

        Assert.Equal(expectedGlowLength, scale.GlowLength);
        Assert.Equal(expectedGlowThickness, scale.GlowThickness);
        Assert.Equal(expectedCoreLength, scale.CoreLength);
        Assert.Equal(expectedCoreThickness, scale.CoreThickness);
    }
}
