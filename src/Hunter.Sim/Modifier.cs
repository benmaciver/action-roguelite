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

    /// <summary>Returns the HUD title and description for <paramref name="kind"/>.</summary>
    public static (string Title, string Description) GetDisplayText(ModifierKind kind)
    {
        if (TryGetWeaponTarget(kind, out var weapon))
            return GetWeaponModifierText(weapon, kind);

        return kind switch
        {
            ModifierKind.UnlockShotgun => ("SHOTGUN", "UNLOCK SPREAD WEAPON"),
            ModifierKind.UnlockGrenadeLauncher => ("GRENADE LAUNCHER", "UNLOCK WEAPON"),
            ModifierKind.FlowGainRate => ("MOMENTUM", "6% FLOW GAIN"),
            ModifierKind.FlowDecayReduction => ("INERTIA", "6% LESS DECAY"),
            ModifierKind.FlowMaxBonus => ("PEAK SURGE", "MAX FLOW BONUS"),
            ModifierKind.ShieldRecharge => ("CAPACITOR", "6% SHIELD REGEN"),
            ModifierKind.ShieldCapacity => ("AEGIS CELL", "9 MAX SHIELD"),
            ModifierKind.HealthRestoreOnWaveClear => ("NANOREPAIR", "9 HP PER WAVE"),
            ModifierKind.HealthCapacity => ("VITALITY CORE", "9 MAX HEALTH"),
            ModifierKind.WallKickResetWindow => ("GRIP PADS", "WALL GRACE WINDOW"),
            ModifierKind.DoubleJumpHeight => ("JET BOOTS", "6% DOUBLE JUMP"),
            ModifierKind.UnlockRailgun => ("RAILGUN", "PIERCING SLUG"),
            _ => ("MODIFIER", "STACKABLE BONUS"),
        };
    }

    static (string Title, string Description) GetWeaponModifierText(WeaponKind weapon, ModifierKind kind)
    {
        var (titlePrefix, descPrefix) = weapon switch
        {
            WeaponKind.PulseRifle => ("PULSE", "PULSE RIFLE"),
            WeaponKind.Shotgun => ("SHOTGUN", "SHOTGUN"),
            WeaponKind.Railgun => ("RAILGUN", "RAILGUN"),
            WeaponKind.GrenadeLauncher => ("GRENADE", "LAUNCHER"),
            _ => ("WEAPON", "WEAPON"),
        };
        var spec = WeaponCatalog.GetSpec(weapon);
        if (kind == spec.DamageModifier)
            return ($"{titlePrefix} DAMAGE", $"{descPrefix} 6% DMG");
        if (kind == spec.FireRateModifier)
            return ($"{titlePrefix} RATE", $"{descPrefix} 6% RATE");
        return ($"{titlePrefix} VELOCITY", $"{descPrefix} 6% SPD");
    }
}
