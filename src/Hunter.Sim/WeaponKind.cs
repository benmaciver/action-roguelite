namespace Hunter.Sim;

/// <summary>Equippable firearm kinds available to the Hunter during a Run.</summary>
public enum WeaponKind
{
    AssaultRifle = 0,
    Shotgun = 1,
    SniperRifle = 2,
    GrenadeLauncher = 3,
}

/// <summary>HUD-ready state for one weapon slot (1..4).</summary>
public readonly record struct WeaponSlotState(
    int SlotNumber,
    WeaponKind Kind,
    string Name,
    bool Unlocked,
    bool Equipped);

/// <summary>Base stats, simulation traits, display name, and modifier mapping for one <see cref="WeaponKind"/>.</summary>
public readonly record struct WeaponSpec(
    string Name,
    int FireInterval,
    float ProjectileSpeed,
    float Damage,
    ModifierKind DamageModifier,
    ModifierKind FireRateModifier,
    ModifierKind ProjectileSpeedModifier,
    int PelletCount = 1,
    float SpreadRad = 0f,
    float ProjectileGravity = 0f,
    bool CollidesWithOneWayPlatforms = false,
    bool Piercing = false,
    float BlastRadius = 0f,
    float BlastVisualRadius = 0f,
    int BlastVisualTicks = 0,
    ModifierKind? UnlockModifier = null,
    string ModifierTitlePrefix = "",
    string ModifierDescriptionPrefix = "");

/// <summary>Weapon slot order, display names, base stats, and modifier mappings.</summary>
public static class WeaponCatalog
{
    public static readonly WeaponKind[] All =
    {
        WeaponKind.AssaultRifle,
        WeaponKind.Shotgun,
        WeaponKind.SniperRifle,
        WeaponKind.GrenadeLauncher,
    };

    static readonly WeaponSpec[] Specs =
    {
        new("Assault Rifle", Tuning.AssaultRifleFireInterval, Tuning.AssaultRifleSpeed, Tuning.AssaultRifleDamage,
            ModifierKind.AssaultRifleDamage, ModifierKind.AssaultRifleFireRate, ModifierKind.AssaultRifleProjectileSpeed,
            ModifierTitlePrefix: "ASSAULT", ModifierDescriptionPrefix: "ASSAULT RIFLE"),
        new("Shotgun", Tuning.ShotgunFireInterval, Tuning.ShotgunPelletSpeed, Tuning.ShotgunPelletDamage,
            ModifierKind.ShotgunDamage, ModifierKind.ShotgunFireRate, ModifierKind.ShotgunProjectileSpeed,
            PelletCount: Tuning.ShotgunPelletCount, SpreadRad: Tuning.ShotgunSpreadRad,
            UnlockModifier: ModifierKind.UnlockShotgun,
            ModifierTitlePrefix: "SHOTGUN", ModifierDescriptionPrefix: "SHOTGUN"),
        new("Sniper Rifle", Tuning.SniperRifleFireInterval, Tuning.SniperRifleSpeed, Tuning.SniperRifleDamage,
            ModifierKind.SniperRifleDamage, ModifierKind.SniperRifleFireRate, ModifierKind.SniperRifleProjectileSpeed,
            Piercing: true,
            UnlockModifier: ModifierKind.UnlockSniperRifle,
            ModifierTitlePrefix: "SNIPER", ModifierDescriptionPrefix: "SNIPER RIFLE"),
        new("Grenade Launcher", Tuning.GrenadeFireInterval, Tuning.GrenadeSpeed, Tuning.GrenadeDamage,
            ModifierKind.GrenadeLauncherDamage, ModifierKind.GrenadeLauncherFireRate, ModifierKind.GrenadeLauncherProjectileSpeed,
            ProjectileGravity: Tuning.GrenadeGravity, CollidesWithOneWayPlatforms: true,
            BlastRadius: Tuning.GrenadeBlastRadius, BlastVisualRadius: Tuning.GrenadeBlastVisualRadius, BlastVisualTicks: Tuning.GrenadeBlastVisualTicks,
            UnlockModifier: ModifierKind.UnlockGrenadeLauncher,
            ModifierTitlePrefix: "GRENADE", ModifierDescriptionPrefix: "LAUNCHER"),
    };

    public static WeaponSpec GetSpec(WeaponKind kind)
    {
        if ((uint)kind >= (uint)Specs.Length)
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown weapon kind.");
        return Specs[(int)kind];
    }

    public static string GetName(WeaponKind kind) => GetSpec(kind).Name;
}
