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

/// <summary>Weapon slot order and display names.</summary>
public static class WeaponCatalog
{
    public static readonly WeaponKind[] All =
    {
        WeaponKind.PulseRifle,
        WeaponKind.Shotgun,
        WeaponKind.Railgun,
        WeaponKind.GrenadeLauncher,
    };

    public static string GetName(WeaponKind kind) => kind switch
    {
        WeaponKind.PulseRifle => "Pulse Rifle",
        WeaponKind.Shotgun => "Shotgun",
        WeaponKind.Railgun => "Railgun",
        WeaponKind.GrenadeLauncher => "Grenade Launcher",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown weapon kind."),
    };
}
