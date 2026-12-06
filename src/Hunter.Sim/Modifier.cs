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
        if (TryGetWeaponTarget(kind, out _))
            return ModifierGroup.Weapon;

        return kind switch
        {
            ModifierKind.UnlockShotgun
                or ModifierKind.UnlockRailgun
                or ModifierKind.UnlockGrenadeLauncher => ModifierGroup.Weapon,
            ModifierKind.FlowGainRate or ModifierKind.FlowDecayReduction or ModifierKind.FlowMaxBonus => ModifierGroup.Flow,
            ModifierKind.ShieldRecharge or ModifierKind.ShieldCapacity or ModifierKind.HealthRestoreOnWaveClear or ModifierKind.HealthCapacity => ModifierGroup.Survival,
            ModifierKind.WallKickResetWindow or ModifierKind.DoubleJumpHeight => ModifierGroup.Mobility,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };
    }

    /// <summary>Returns the (Damage, FireRate, ProjectileSpeed) modifiers for a given weapon.</summary>
    public static (ModifierKind Damage, ModifierKind FireRate, ModifierKind ProjectileSpeed) GetWeaponStatModifiers(WeaponKind weapon) => weapon switch
    {
        WeaponKind.PulseRifle => (ModifierKind.PulseRifleDamage, ModifierKind.PulseRifleFireRate, ModifierKind.PulseRifleProjectileSpeed),
        WeaponKind.Shotgun => (ModifierKind.ShotgunDamage, ModifierKind.ShotgunFireRate, ModifierKind.ShotgunProjectileSpeed),
        WeaponKind.Railgun => (ModifierKind.RailgunDamage, ModifierKind.RailgunFireRate, ModifierKind.RailgunProjectileSpeed),
        WeaponKind.GrenadeLauncher => (ModifierKind.GrenadeLauncherDamage, ModifierKind.GrenadeLauncherFireRate, ModifierKind.GrenadeLauncherProjectileSpeed),
        _ => throw new ArgumentOutOfRangeException(nameof(weapon), weapon, null),
    };

    /// <summary>Returns true and outputs the target weapon if <paramref name="kind"/> is a per-weapon stat modifier.</summary>
    public static bool TryGetWeaponTarget(ModifierKind kind, out WeaponKind weapon)
    {
        switch (kind)
        {
            case ModifierKind.PulseRifleDamage:
            case ModifierKind.PulseRifleFireRate:
            case ModifierKind.PulseRifleProjectileSpeed:
                weapon = WeaponKind.PulseRifle;
                return true;
            case ModifierKind.ShotgunDamage:
            case ModifierKind.ShotgunFireRate:
            case ModifierKind.ShotgunProjectileSpeed:
                weapon = WeaponKind.Shotgun;
                return true;
            case ModifierKind.RailgunDamage:
            case ModifierKind.RailgunFireRate:
            case ModifierKind.RailgunProjectileSpeed:
                weapon = WeaponKind.Railgun;
                return true;
            case ModifierKind.GrenadeLauncherDamage:
            case ModifierKind.GrenadeLauncherFireRate:
            case ModifierKind.GrenadeLauncherProjectileSpeed:
                weapon = WeaponKind.GrenadeLauncher;
                return true;
            default:
                weapon = default;
                return false;
        }
    }
}
