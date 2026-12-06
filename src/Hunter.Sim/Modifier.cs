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
    WeaponDamage,
    WeaponFireRate,
    WeaponProjectileSpeed,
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

    public static ModifierGroup GetGroup(ModifierKind kind) => kind switch
    {
        ModifierKind.WeaponDamage
            or ModifierKind.WeaponFireRate
            or ModifierKind.WeaponProjectileSpeed
            or ModifierKind.UnlockShotgun
            or ModifierKind.UnlockRailgun
            or ModifierKind.UnlockGrenadeLauncher => ModifierGroup.Weapon,
        ModifierKind.FlowGainRate or ModifierKind.FlowDecayReduction or ModifierKind.FlowMaxBonus => ModifierGroup.Flow,
        ModifierKind.ShieldRecharge or ModifierKind.ShieldCapacity or ModifierKind.HealthRestoreOnWaveClear or ModifierKind.HealthCapacity => ModifierGroup.Survival,
        ModifierKind.WallKickResetWindow or ModifierKind.DoubleJumpHeight => ModifierGroup.Mobility,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };
}
