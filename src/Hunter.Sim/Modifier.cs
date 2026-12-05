namespace Hunter.Sim;

/// <summary>The four Upgrade Draft modifier categories.</summary>
public enum ModifierGroup
{
    Weapon,
    Flow,
    Survival,
    AirRecoil,
}

/// <summary>The 12 stackable Upgrade Draft modifiers.</summary>
public enum ModifierKind
{
    WeaponDamage,
    WeaponFireRate,
    WeaponProjectileSpeed,
    FlowGainRate,
    FlowDecayReduction,
    FlowMaxBonus,
    ShieldRecharge,
    ShieldCapacity,
    HealthRestoreOnWaveClear,
    AirRecoilStrength,
    WallKickResetWindow,
    DoubleJumpHeight,
}

/// <summary>Metadata and group mapping for all 12 Upgrade Draft modifiers.</summary>
public static class ModifierCatalog
{
    public static readonly IReadOnlyList<ModifierKind> All = Enum.GetValues<ModifierKind>();

    public static ModifierGroup GetGroup(ModifierKind kind) => kind switch
    {
        ModifierKind.WeaponDamage or ModifierKind.WeaponFireRate or ModifierKind.WeaponProjectileSpeed => ModifierGroup.Weapon,
        ModifierKind.FlowGainRate or ModifierKind.FlowDecayReduction or ModifierKind.FlowMaxBonus => ModifierGroup.Flow,
        ModifierKind.ShieldRecharge or ModifierKind.ShieldCapacity or ModifierKind.HealthRestoreOnWaveClear => ModifierGroup.Survival,
        ModifierKind.AirRecoilStrength or ModifierKind.WallKickResetWindow or ModifierKind.DoubleJumpHeight => ModifierGroup.AirRecoil,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };
}
