namespace Hunter.Sim;

/// <summary>Glow and core draw dimensions (in world units) for a Hunter Weapon projectile.</summary>
public readonly record struct ProjectileVisualScale(
    float GlowLength,
    float GlowThickness,
    float CoreLength,
    float CoreThickness);

/// <summary>Pure visual sizing for Hunter Weapon projectiles, independent of collision geometry.</summary>
public static class ProjectileVisuals
{
    public static ProjectileVisualScale GetScale(WeaponKind weaponKind) => weaponKind switch
    {
        WeaponKind.Shotgun => new(22f, 14f, 14f, 8f),
        WeaponKind.SniperRifle => new(66f, 13.5f, 57f, 4.5f),
        WeaponKind.GrenadeLauncher => new(26f, 26f, 16f, 14f),
        _ => new(33f, 12f, 27f, 6f),
    };
}
