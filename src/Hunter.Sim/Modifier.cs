namespace Hunter.Sim;

/// <summary>The four Upgrade Draft modifier categories.</summary>
public enum ModifierGroup
{
    Weapon,
    Flow,
    Survival,
    Mobility,
}

/// <summary>The Upgrade Draft modifiers.</summary>
public enum ModifierKind
{
    PulseRifleDamage,
    PulseRifleFireRate,
    PulseRifleProjectileSpeed,
    ShotgunDamage,
    ShotgunFireRate,
    ShotgunProjectileSpeed,
    RailgunDamage,
    RailgunFireRate,
    RailgunProjectileSpeed,
    GrenadeLauncherDamage,
    GrenadeLauncherFireRate,
    GrenadeLauncherProjectileSpeed,
    UnlockShotgun,
    UnlockGrenadeLauncher,
    FlowGainRate,
    FlowDecayReduction,
    FlowMaxBonus,
    ShieldRecharge,
    ShieldCapacity,
    HealthRestoreOnWaveClear,
    HealthCapacity,
    WallKickResetWindow,
    DoubleJumpHeight,
    UnlockRailgun,
}

/// <summary>Metadata and group mapping for all Upgrade Draft modifiers.</summary>
public static class ModifierCatalog
{
    public static readonly IReadOnlyList<ModifierKind> All = Enum.GetValues<ModifierKind>();

    public static ModifierGroup GetGroup(ModifierKind kind)
    {
        if (TryGetWeaponTarget(kind, out _) || TryGetUnlockWeapon(kind, out _))
            return ModifierGroup.Weapon;

        return kind switch
        {
            ModifierKind.FlowGainRate or ModifierKind.FlowDecayReduction or ModifierKind.FlowMaxBonus => ModifierGroup.Flow,
            ModifierKind.ShieldRecharge or ModifierKind.ShieldCapacity or ModifierKind.HealthRestoreOnWaveClear or ModifierKind.HealthCapacity => ModifierGroup.Survival,
            ModifierKind.WallKickResetWindow or ModifierKind.DoubleJumpHeight => ModifierGroup.Mobility,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };
    }

    /// <summary>Returns the (Damage, FireRate, ProjectileSpeed) modifiers for a given weapon.</summary>
    public static (ModifierKind Damage, ModifierKind FireRate, ModifierKind ProjectileSpeed) GetWeaponStatModifiers(WeaponKind weapon)
    {
        var spec = WeaponCatalog.GetSpec(weapon);
        return (spec.DamageModifier, spec.FireRateModifier, spec.ProjectileSpeedModifier);
    }

    /// <summary>Returns true and outputs the target weapon if <paramref name="kind"/> is a per-weapon stat modifier.</summary>
    public static bool TryGetWeaponTarget(ModifierKind kind, out WeaponKind weapon)
    {
        foreach (var candidate in WeaponCatalog.All)
        {
            var spec = WeaponCatalog.GetSpec(candidate);
            if (kind == spec.DamageModifier || kind == spec.FireRateModifier || kind == spec.ProjectileSpeedModifier)
            {
                weapon = candidate;
                return true;
            }
        }

        weapon = default;
        return false;
    }

    /// <summary>Returns true and outputs the unlocked weapon if <paramref name="kind"/> is a weapon unlock modifier.</summary>
    public static bool TryGetUnlockWeapon(ModifierKind kind, out WeaponKind weapon)
    {
        switch (kind)
        {
            case ModifierKind.UnlockShotgun:
                weapon = WeaponKind.Shotgun;
                return true;
            case ModifierKind.UnlockRailgun:
                weapon = WeaponKind.Railgun;
                return true;
            case ModifierKind.UnlockGrenadeLauncher:
                weapon = WeaponKind.GrenadeLauncher;
                return true;
            default:
                weapon = default;
                return false;
        }
    }
}
