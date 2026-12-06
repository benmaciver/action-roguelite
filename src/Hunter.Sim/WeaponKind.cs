namespace Hunter.Sim;

/// <summary>Equippable firearm kinds available to the Hunter during a Run.</summary>
public enum WeaponKind
{
    PulseRifle = 0,
    Shotgun = 1,
    Railgun = 2,
    GrenadeLauncher = 3,
}

/// <summary>HUD-ready state for one weapon slot (1..4).</summary>
public readonly record struct WeaponSlotState(
    int SlotNumber,
    WeaponKind Kind,
    string Name,
    bool Unlocked,
    bool Equipped);

/// <summary>Base stats, display name, and modifier mapping for one <see cref="WeaponKind"/>.</summary>
public readonly record struct WeaponSpec(
    string Name,
    int FireInterval,
    float ProjectileSpeed,
    float Damage,
    ModifierKind DamageModifier,
    ModifierKind FireRateModifier,
    ModifierKind ProjectileSpeedModifier);

/// <summary>Weapon slot order, display names, base stats, and modifier mappings.</summary>
public static class WeaponCatalog
{
    public static readonly WeaponKind[] All =
    {
        WeaponKind.PulseRifle,
        WeaponKind.Shotgun,
        WeaponKind.Railgun,
        WeaponKind.GrenadeLauncher,
    };

    static readonly WeaponSpec[] Specs =
    {
        new("Pulse Rifle", Tuning.PulseFireInterval, Tuning.PulseSpeed, Tuning.PulseDamage,
            ModifierKind.PulseRifleDamage, ModifierKind.PulseRifleFireRate, ModifierKind.PulseRifleProjectileSpeed),
        new("Shotgun", Tuning.ShotgunFireInterval, Tuning.ShotgunPelletSpeed, Tuning.ShotgunPelletDamage,
            ModifierKind.ShotgunDamage, ModifierKind.ShotgunFireRate, ModifierKind.ShotgunProjectileSpeed),
        new("Railgun", Tuning.RailgunFireInterval, Tuning.RailgunSpeed, Tuning.RailgunDamage,
            ModifierKind.RailgunDamage, ModifierKind.RailgunFireRate, ModifierKind.RailgunProjectileSpeed),
        new("Grenade Launcher", Tuning.GrenadeFireInterval, Tuning.GrenadeSpeed, Tuning.GrenadeDamage,
            ModifierKind.GrenadeLauncherDamage, ModifierKind.GrenadeLauncherFireRate, ModifierKind.GrenadeLauncherProjectileSpeed),
    };

    public static WeaponSpec GetSpec(WeaponKind kind)
    {
        if ((uint)kind >= (uint)Specs.Length)
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown weapon kind.");
        return Specs[(int)kind];
    }

    public static string GetName(WeaponKind kind) => GetSpec(kind).Name;
}
