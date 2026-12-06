namespace Hunter.Sim;

/// <summary>The four Upgrade Draft modifier categories.</summary>
public enum ModifierGroup
{
    Weapon,
    Flow,
    Survival,
    Mobility,
}

/// <summary>Upgrade Draft modifiers.</summary>
public enum ModifierKind
{
    WeaponDamage,
    WeaponFireRate,
    WeaponProjectileSpeed,
    UnlockGrenadeLauncher,
    FlowGainRate,
    FlowDecayReduction,
    FlowMaxBonus,
    ShieldRecharge,
    ShieldCapacity,
    HealthRestoreOnWaveClear,
    WallKickResetWindow,
    DoubleJumpHeight,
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
            or ModifierKind.UnlockGrenadeLauncher => ModifierGroup.Weapon,
        ModifierKind.FlowGainRate or ModifierKind.FlowDecayReduction or ModifierKind.FlowMaxBonus => ModifierGroup.Flow,
        ModifierKind.ShieldRecharge or ModifierKind.ShieldCapacity or ModifierKind.HealthRestoreOnWaveClear => ModifierGroup.Survival,
        ModifierKind.WallKickResetWindow or ModifierKind.DoubleJumpHeight => ModifierGroup.Mobility,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };
}
