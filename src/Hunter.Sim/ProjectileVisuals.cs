namespace Hunter.Sim;

/// <summary>Glow and core draw dimensions and normalized X origins for a Hunter Weapon projectile.</summary>
public readonly record struct ProjectileVisualScale(
    float GlowLength,
    float GlowThickness,
    float CoreLength,
    float CoreThickness,
    float GlowOriginX,
    float CoreOriginX);

/// <summary>Pure visual sizing for Hunter Weapon projectiles, independent of collision geometry.</summary>
public static class ProjectileVisuals
{
    public static ProjectileVisualScale GetScale(WeaponKind weaponKind) => weaponKind switch
    {
        WeaponKind.Shotgun => MuzzleAnchored(22f, 14f, 14f, 8f),
        WeaponKind.SniperRifle => MuzzleAnchored(66f, 13.5f, 57f, 4.5f),
        WeaponKind.GrenadeLauncher => new(13f, 13f, 8f, 7f, 0.5f, 0.5f),
        _ => MuzzleAnchored(33f, 12f, 27f, 6f),
    };

    static ProjectileVisualScale MuzzleAnchored(
        float glowLength,
        float glowThickness,
        float coreLength,
        float coreThickness) =>
        new(
            glowLength,
            glowThickness,
            coreLength,
            coreThickness,
            GlowOriginX: 0f,
            CoreOriginX: -(glowLength - coreLength) / (2f * coreLength));
}
