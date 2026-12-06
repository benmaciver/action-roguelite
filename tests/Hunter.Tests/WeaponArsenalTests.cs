using Hunter.Sim;
using static Hunter.Tests.TestRoom;

namespace Hunter.Tests;

public class WeaponArsenalTests
{
    static readonly string[] Room =
    {
        "....................",
        "....................",
        "#..@...............#",
        "####################",
    };

    [Fact]
    public void Run_starts_with_pulse_rifle_unlocked_and_equipped()
    {
        var w = Build(Room);

        Assert.Equal(WeaponKind.PulseRifle, w.ActiveWeapon);
        Assert.Equal("Pulse Rifle", w.ActiveWeaponName);
        Assert.True(w.IsWeaponUnlocked(WeaponKind.PulseRifle));
        Assert.False(w.IsWeaponUnlocked(WeaponKind.Shotgun));
        Assert.False(w.IsWeaponUnlocked(WeaponKind.Railgun));
        Assert.False(w.IsWeaponUnlocked(WeaponKind.GrenadeLauncher));

        Assert.Equal(4, w.WeaponSlots.Count);
        Assert.Equal(new WeaponSlotState(1, WeaponKind.PulseRifle, "Pulse Rifle", Unlocked: true, Equipped: true), w.WeaponSlots[0]);
        Assert.Equal(new WeaponSlotState(2, WeaponKind.Shotgun, "Shotgun", Unlocked: false, Equipped: false), w.WeaponSlots[1]);
        Assert.Equal(new WeaponSlotState(3, WeaponKind.Railgun, "Railgun", Unlocked: false, Equipped: false), w.WeaponSlots[2]);
        Assert.Equal(new WeaponSlotState(4, WeaponKind.GrenadeLauncher, "Grenade Launcher", Unlocked: false, Equipped: false), w.WeaponSlots[3]);
    }

    [Fact]
    public void Unlocking_a_weapon_marks_it_unlocked_and_equips_it()
    {
        var w = Build(Room);

        Assert.True(w.UnlockWeapon(WeaponKind.Shotgun));
        Assert.True(w.IsWeaponUnlocked(WeaponKind.Shotgun));
        Assert.Equal(WeaponKind.Shotgun, w.ActiveWeapon);
        Assert.Equal("Shotgun", w.ActiveWeaponName);
        Assert.Equal(new WeaponSlotState(1, WeaponKind.PulseRifle, "Pulse Rifle", Unlocked: true, Equipped: false), w.WeaponSlots[0]);
        Assert.Equal(new WeaponSlotState(2, WeaponKind.Shotgun, "Shotgun", Unlocked: true, Equipped: true), w.WeaponSlots[1]);

        Assert.False(w.UnlockWeapon(WeaponKind.Shotgun));
    }

    [Fact]
    public void Selecting_unlocked_weapon_slot_equips_it_and_locked_slots_are_ignored()
    {
        var w = Build(Room);
        w.UnlockWeapon(WeaponKind.Shotgun);
        w.UnlockWeapon(WeaponKind.Railgun);
        Assert.Equal(WeaponKind.Railgun, w.ActiveWeapon);

        w.Tick(new InputSnapshot { WeaponSlot = 1 });
        Assert.Equal(WeaponKind.PulseRifle, w.ActiveWeapon);
        Assert.True(w.WeaponSlots[0].Equipped);
        Assert.False(w.WeaponSlots[2].Equipped);

        w.Tick(new InputSnapshot { WeaponSlot = 4 });
        Assert.Equal(WeaponKind.PulseRifle, w.ActiveWeapon);

        w.Tick(new InputSnapshot { WeaponSlot = 2 });
        Assert.Equal(WeaponKind.Shotgun, w.ActiveWeapon);
    }

    [Fact]
    public void Holding_weapon_slot_key_does_not_retrigger_after_initial_press()
    {
        var w = Build(Room);
        w.UnlockWeapon(WeaponKind.Shotgun);

        w.Tick(new InputSnapshot { WeaponSlot = 1 });
        Assert.Equal(WeaponKind.PulseRifle, w.ActiveWeapon);

        // Switching to another weapon while slot 1 remains held does not snap back to slot 1.
        w.UnlockWeapon(WeaponKind.Railgun);
        w.Tick(new InputSnapshot { WeaponSlot = 1 });
        Assert.Equal(WeaponKind.Railgun, w.ActiveWeapon);

        // Releasing and pressing slot 1 again selects PulseRifle.
        w.Tick(new InputSnapshot { WeaponSlot = 0 });
        w.Tick(new InputSnapshot { WeaponSlot = 1 });
        Assert.Equal(WeaponKind.PulseRifle, w.ActiveWeapon);
    }

    [Fact]
    public void Scrolling_cycles_through_unlocked_weapons_and_skips_locked_slots()
    {
        var w = Build(Room);
        w.UnlockWeapon(WeaponKind.Railgun);
        Assert.Equal(WeaponKind.Railgun, w.ActiveWeapon);

        w.Tick(new InputSnapshot { WeaponScrollDelta = 1 });
        Assert.Equal(WeaponKind.PulseRifle, w.ActiveWeapon);

        w.Tick(new InputSnapshot { WeaponScrollDelta = 1 });
        Assert.Equal(WeaponKind.Railgun, w.ActiveWeapon);

        w.Tick(new InputSnapshot { WeaponScrollDelta = -1 });
        Assert.Equal(WeaponKind.PulseRifle, w.ActiveWeapon);

        w.Tick(new InputSnapshot { WeaponScrollDelta = -1 });
        Assert.Equal(WeaponKind.Railgun, w.ActiveWeapon);
    }

    [Fact]
    public void Holding_cycle_weapon_button_cycles_once_per_press()
    {
        var w = Build(Room);
        w.UnlockWeapon(WeaponKind.Shotgun);
        Assert.Equal(WeaponKind.Shotgun, w.ActiveWeapon);

        w.Tick(new InputSnapshot { CycleWeaponHeld = true });
        Assert.Equal(WeaponKind.PulseRifle, w.ActiveWeapon);

        w.Tick(new InputSnapshot { CycleWeaponHeld = true });
        Assert.Equal(WeaponKind.PulseRifle, w.ActiveWeapon);

        w.Tick(new InputSnapshot { CycleWeaponHeld = false });
        w.Tick(new InputSnapshot { CycleWeaponHeld = true });
        Assert.Equal(WeaponKind.Shotgun, w.ActiveWeapon);
    }

    [Fact]
    public void Cycling_with_only_pulse_rifle_unlocked_keeps_pulse_rifle_equipped()
    {
        var w = Build(Room);

        w.Tick(new InputSnapshot { WeaponScrollDelta = 1, CycleWeaponHeld = true });
        Assert.Equal(WeaponKind.PulseRifle, w.ActiveWeapon);

        w.Tick(new InputSnapshot { WeaponScrollDelta = -1 });
        Assert.Equal(WeaponKind.PulseRifle, w.ActiveWeapon);
    }

    [Fact]
    public void WeaponCatalog_GetSpec_throws_for_unknown_weapon_kind()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => WeaponCatalog.GetSpec((WeaponKind)4));
        Assert.Throws<ArgumentOutOfRangeException>(() => WeaponCatalog.GetSpec((WeaponKind)99));
    }

    [Fact]
    public void Unknown_weapon_kind_is_not_unlocked_and_cannot_be_unlocked()
    {
        var w = Build(Room);

        Assert.False(w.IsWeaponUnlocked((WeaponKind)4));
        Assert.False(w.UnlockWeapon((WeaponKind)4));
    }

    [Fact]
    public void Out_of_range_weapon_slot_input_leaves_active_weapon_unchanged()
    {
        var w = Build(Room);

        w.Tick(new InputSnapshot { WeaponSlot = 5 });

        Assert.Equal(WeaponKind.PulseRifle, w.ActiveWeapon);
    }

    [Fact]
    public void Scrolling_with_three_unlocked_weapons_cycles_in_opposite_directions()
    {
        var w = Build(Room);
        w.UnlockWeapon(WeaponKind.Shotgun);
        w.UnlockWeapon(WeaponKind.Railgun);

        w.Tick(new InputSnapshot { WeaponSlot = 1 });
        Assert.Equal(WeaponKind.PulseRifle, w.ActiveWeapon);

        w.Tick(new InputSnapshot { WeaponScrollDelta = 1 });
        Assert.Equal(WeaponKind.Shotgun, w.ActiveWeapon);

        w.Tick(new InputSnapshot { WeaponSlot = 1 });
        w.Tick(new InputSnapshot { WeaponScrollDelta = -1 });
        Assert.Equal(WeaponKind.Railgun, w.ActiveWeapon);
    }
}
