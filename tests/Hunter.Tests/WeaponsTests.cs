using Hunter.Sim;

namespace Hunter.Tests;

public class WeaponsTests
{
    [Fact]
    public void Starts_with_assault_rifle_unlocked_and_equipped()
    {
        var weapons = new Weapons();

        Assert.Equal(WeaponKind.AssaultRifle, weapons.ActiveWeapon);
        Assert.Equal("Assault Rifle", weapons.ActiveWeaponName);
        Assert.True(weapons.IsWeaponUnlocked(WeaponKind.AssaultRifle));
        Assert.False(weapons.IsWeaponUnlocked(WeaponKind.Shotgun));
        Assert.False(weapons.IsWeaponUnlocked(WeaponKind.SniperRifle));
        Assert.False(weapons.IsWeaponUnlocked(WeaponKind.GrenadeLauncher));
        Assert.Equal(4, weapons.WeaponSlots.Count);
        Assert.Equal(new WeaponSlotState(1, WeaponKind.AssaultRifle, "Assault Rifle", Unlocked: true, Equipped: true), weapons.WeaponSlots[0]);
        Assert.Equal(new WeaponSlotState(2, WeaponKind.Shotgun, "Shotgun", Unlocked: false, Equipped: false), weapons.WeaponSlots[1]);
        Assert.Equal(new WeaponSlotState(3, WeaponKind.SniperRifle, "Sniper Rifle", Unlocked: false, Equipped: false), weapons.WeaponSlots[2]);
        Assert.Equal(new WeaponSlotState(4, WeaponKind.GrenadeLauncher, "Grenade Launcher", Unlocked: false, Equipped: false), weapons.WeaponSlots[3]);
    }

    [Fact]
    public void Unlock_weapon_equips_newly_unlocked_weapon_and_rejects_duplicates_or_invalid_kinds()
    {
        var weapons = new Weapons();

        Assert.True(weapons.UnlockWeapon(WeaponKind.Shotgun));
        Assert.True(weapons.IsWeaponUnlocked(WeaponKind.Shotgun));
        Assert.Equal(WeaponKind.Shotgun, weapons.ActiveWeapon);
        Assert.Equal("Shotgun", weapons.ActiveWeaponName);
        Assert.Equal(new WeaponSlotState(1, WeaponKind.AssaultRifle, "Assault Rifle", Unlocked: true, Equipped: false), weapons.WeaponSlots[0]);
        Assert.Equal(new WeaponSlotState(2, WeaponKind.Shotgun, "Shotgun", Unlocked: true, Equipped: true), weapons.WeaponSlots[1]);

        Assert.False(weapons.UnlockWeapon(WeaponKind.Shotgun));
        Assert.False(weapons.IsWeaponUnlocked((WeaponKind)4));
        Assert.False(weapons.UnlockWeapon((WeaponKind)4));
    }

    [Fact]
    public void Slot_selection_is_edge_triggered_and_ignores_locked_or_out_of_range_slots()
    {
        var weapons = new Weapons();
        weapons.UnlockWeapon(WeaponKind.Shotgun);
        weapons.UnlockWeapon(WeaponKind.SniperRifle);

        weapons.UpdateSelection(new InputSnapshot { WeaponSlot = 1 });
        Assert.Equal(WeaponKind.AssaultRifle, weapons.ActiveWeapon);
        Assert.True(weapons.WeaponSlots[0].Equipped);
        Assert.False(weapons.WeaponSlots[2].Equipped);

        // Locked slot and out-of-range slot are ignored.
        weapons.UpdateSelection(new InputSnapshot { WeaponSlot = 4 });
        Assert.Equal(WeaponKind.AssaultRifle, weapons.ActiveWeapon);
        weapons.UpdateSelection(new InputSnapshot { WeaponSlot = 5 });
        Assert.Equal(WeaponKind.AssaultRifle, weapons.ActiveWeapon);

        // Holding slot 1 after another unlock must not snap back.
        weapons.UpdateSelection(new InputSnapshot { WeaponSlot = 1 });
        weapons.UnlockWeapon(WeaponKind.GrenadeLauncher);
        weapons.UpdateSelection(new InputSnapshot { WeaponSlot = 1 });
        Assert.Equal(WeaponKind.GrenadeLauncher, weapons.ActiveWeapon);

        // Releasing and pressing slot 1 again equips Assault Rifle.
        weapons.UpdateSelection(new InputSnapshot { WeaponSlot = 0 });
        weapons.UpdateSelection(new InputSnapshot { WeaponSlot = 1 });
        Assert.Equal(WeaponKind.AssaultRifle, weapons.ActiveWeapon);
    }

    [Fact]
    public void Scroll_and_cycle_selection_skip_locked_weapons_and_cycle_button_is_edge_triggered()
    {
        var weapons = new Weapons();
        weapons.UpdateSelection(new InputSnapshot { WeaponScrollDelta = 1, CycleWeaponHeld = true });
        Assert.Equal(WeaponKind.AssaultRifle, weapons.ActiveWeapon);

        weapons.UnlockWeapon(WeaponKind.SniperRifle);
        weapons.UpdateSelection(new InputSnapshot { WeaponScrollDelta = 1 });
        Assert.Equal(WeaponKind.AssaultRifle, weapons.ActiveWeapon);
        weapons.UpdateSelection(new InputSnapshot { WeaponScrollDelta = -1 });
        Assert.Equal(WeaponKind.SniperRifle, weapons.ActiveWeapon);

        // Hold CycleWeaponHeld across two ticks: only first press cycles.
        weapons.UpdateSelection(new InputSnapshot { CycleWeaponHeld = false });
        weapons.UpdateSelection(new InputSnapshot { CycleWeaponHeld = true });
        Assert.Equal(WeaponKind.AssaultRifle, weapons.ActiveWeapon);
        weapons.UpdateSelection(new InputSnapshot { CycleWeaponHeld = true });
        Assert.Equal(WeaponKind.AssaultRifle, weapons.ActiveWeapon);

        weapons.UpdateSelection(new InputSnapshot { CycleWeaponHeld = false });
        weapons.UpdateSelection(new InputSnapshot { CycleWeaponHeld = true });
        Assert.Equal(WeaponKind.SniperRifle, weapons.ActiveWeapon);
    }

    static TileMap OpenMap() => TileMap.Parse(
        new[]
        {
            "..........",
            "..........",
            "..........",
            "##########",
        },
        out _);

    static HunterState HunterAt(float x, float y, bool grounded = true, float flow = 0f) =>
        new() { X = x, Y = y, Grounded = grounded, Flow = flow };

    static readonly WeaponModifierStacks NoModifiers = new(0, 0, 0, 0);

    [Fact]
    public void Firing_enforces_cooldown_updates_muzzle_flash_and_returns_projectile_request()
    {
        var weapons = new Weapons();
        var map = OpenMap();
        var hunter = HunterAt(5f * Tuning.TileSize, 3f * Tuning.TileSize);
        var fire = new InputSnapshot { Fire = true };

        var first = weapons.UpdateWeapon(fire, hunter, (1f, 0f), map, NoModifiers);
        Assert.True(first.ShotFired);
        Assert.Equal(-0.15f, first.Pitch, 0.0001f);
        Assert.Equal(0.45f, first.Volume, 0.0001f);
        Assert.Equal(1, weapons.ShotsFired);
        Assert.Equal(Tuning.MuzzleFlashTicks, weapons.MuzzleFlashTicks);
        var expectedTransform = WeaponSpriteTransform.ComputeForWeapon(
            hunter.X,
            hunter.Y,
            HunterPose.Compute(hunter.Grounded, hunter.VX, hunter.VY, 1f, 0f, 0f),
            WeaponKind.AssaultRifle,
            HunterSheetMetadata.Default);
        Assert.Equal(expectedTransform.MuzzleWorldX, weapons.MuzzleX, 0.001f);
        Assert.Equal(expectedTransform.MuzzleWorldY, weapons.MuzzleY, 0.001f);
        var req = Assert.Single(first.Projectiles);
        Assert.Equal(WeaponKind.AssaultRifle, req.WeaponKind);
        Assert.Equal(weapons.MuzzleX, req.X, 0.001f);
        Assert.Equal(weapons.MuzzleY, req.Y, 0.001f);
        Assert.Equal(1f, req.DirX, 0.001f);
        Assert.Equal(0f, req.DirY, 0.001f);
        Assert.Equal(Tuning.AssaultRifleSpeed, req.Speed, 0.001f);
        Assert.Equal(Tuning.AssaultRifleDamage, req.Damage, 0.001f);

        for (var i = 1; i < Tuning.AssaultRifleFireInterval; i++)
        {
            var blocked = weapons.UpdateWeapon(fire, hunter, (1f, 0f), map, NoModifiers);
            Assert.False(blocked.ShotFired);
            Assert.Empty(blocked.Projectiles);
        }
        Assert.Equal(1, weapons.ShotsFired);
        Assert.Equal(0, weapons.MuzzleFlashTicks);

        var second = weapons.UpdateWeapon(fire, hunter, (1f, 0f), map, NoModifiers);
        Assert.True(second.ShotFired);
        Assert.Equal(2, weapons.ShotsFired);
        Assert.Single(second.Projectiles);
    }

    [Fact]
    public void Wall_blocked_muzzle_reports_shot_fired_with_flash_and_no_projectiles()
    {
        var map = TileMap.Parse(
            new[]
            {
                "..#",
                "..#",
                "..#",
                "###",
            },
            out _);
        var weapons = new Weapons();
        var hunter = HunterAt(2f * Tuning.TileSize - 4f, 3f * Tuning.TileSize, grounded: true, flow: 0.5f);

        var result = weapons.UpdateWeapon(new InputSnapshot { Fire = true }, hunter, (1f, 0f), map, NoModifiers);

        Assert.True(result.ShotFired);
        Assert.Equal(-0.15f + 0.65f * 0.5f, result.Pitch, 0.0001f);
        Assert.Equal(0.45f + 0.55f * 0.5f, result.Volume, 0.0001f);
        Assert.Empty(result.Projectiles);
        Assert.Equal(1, weapons.ShotsFired);
        Assert.Equal(Tuning.MuzzleFlashTicks, weapons.MuzzleFlashTicks);
        Assert.Equal(-Tuning.ShotRecoil, hunter.VX, 0.001f);
    }

    [Theory]
    [InlineData(WeaponKind.AssaultRifle, 1f, 0f)]
    [InlineData(WeaponKind.AssaultRifle, -1f, 0f)]
    [InlineData(WeaponKind.Shotgun, 0f, -1f)]
    [InlineData(WeaponKind.SniperRifle, 0.6f, -0.8f)]
    public void Projectile_spawns_at_exact_weapon_sprite_muzzle_coordinates(WeaponKind kind, float aimX, float aimY)
    {
        var weapons = new Weapons(HunterSheetMetadata.Default);
        if (kind != WeaponKind.AssaultRifle)
            weapons.UnlockWeapon(kind);
        var map = OpenMap();
        var hunter = HunterAt(5f * Tuning.TileSize, 3f * Tuning.TileSize);

        var result = weapons.UpdateWeapon(new InputSnapshot { Fire = true }, hunter, (aimX, aimY), map, NoModifiers);

        Assert.True(result.ShotFired);
        var expected = WeaponSpriteTransform.ComputeForWeapon(
            hunter.X,
            hunter.Y,
            HunterPose.Compute(hunter.Grounded, hunter.VX, hunter.VY, aimX, aimY, 0f),
            kind,
            HunterSheetMetadata.Default);
        Assert.Equal(expected.MuzzleWorldX, weapons.MuzzleX, 0.001f);
        Assert.Equal(expected.MuzzleWorldY, weapons.MuzzleY, 0.001f);
        Assert.All(result.Projectiles, p =>
        {
            Assert.Equal(expected.MuzzleWorldX, p.X, 0.001f);
            Assert.Equal(expected.MuzzleWorldY, p.Y, 0.001f);
        });
    }

    [Fact]
    public void Recoil_applies_horizontally_when_grounded_and_clamps_vertical_recoil_in_air()
    {
        var map = OpenMap();
        var weapons = new Weapons();

        var grounded = HunterAt(5f * Tuning.TileSize, 3f * Tuning.TileSize, grounded: true);
        grounded.VY = 10f;
        weapons.UpdateWeapon(new InputSnapshot { Fire = true }, grounded, (0.6f, -0.8f), map, NoModifiers);
        Assert.Equal(-0.6f * Tuning.ShotRecoil, grounded.VX, 0.001f);
        Assert.Equal(10f, grounded.VY, 0.001f);

        var airUp = HunterAt(5f * Tuning.TileSize, 2f * Tuning.TileSize, grounded: false);
        var airWeapons = new Weapons();
        airWeapons.UpdateWeapon(new InputSnapshot { Fire = true }, airUp, (0f, 1f), map, NoModifiers);
        Assert.Equal(-Tuning.ShotRecoil, airUp.VY, 0.001f);

        var airFallingFast = HunterAt(5f * Tuning.TileSize, 2f * Tuning.TileSize, grounded: false);
        airFallingFast.VY = Tuning.MaxFallSpeed - 10f;
        var clampWeapons = new Weapons();
        clampWeapons.UpdateWeapon(new InputSnapshot { Fire = true }, airFallingFast, (0f, -1f), map, NoModifiers);
        Assert.Equal(Tuning.MaxFallSpeed, airFallingFast.VY, 0.001f);
    }

    [Fact]
    public void Flow_and_modifier_scaling_gate_max_flow_bonuses_and_clamp_cooldown_to_one()
    {
        var map = OpenMap();
        var fire = new InputSnapshot { Fire = true };
        var modifiers = new WeaponModifierStacks(
            MaxFlowStacks: 2,
            FireRateStacks: 1,
            ProjectileSpeedStacks: 1,
            DamageStacks: 1);

        var partialFlow = new Weapons();
        var halfHunter = HunterAt(5f * Tuning.TileSize, 3f * Tuning.TileSize, flow: 0.5f);
        var halfShot = partialFlow.UpdateWeapon(fire, halfHunter, (1f, 0f), map, modifiers);
        var halfProj = Assert.Single(halfShot.Projectiles);
        // 10 * (1 + 0.5 * 0.5) * 1.06 = 13.25; 2400 * 1.06 = 2544; 6 / (1.5 * 1.06) ≈ 3.77 -> 4 ticks.
        Assert.Equal(13.25f, halfProj.Damage, 0.001f);
        Assert.Equal(2544f, halfProj.Speed, 0.001f);
        for (var i = 1; i < 4; i++)
            Assert.False(partialFlow.UpdateWeapon(fire, halfHunter, (1f, 0f), map, modifiers).ShotFired);
        Assert.True(partialFlow.UpdateWeapon(fire, halfHunter, (1f, 0f), map, modifiers).ShotFired);

        var maxFlow = new Weapons();
        var maxHunter = HunterAt(5f * Tuning.TileSize, 3f * Tuning.TileSize, flow: Tuning.MaxFlow);
        var maxShot = maxFlow.UpdateWeapon(fire, maxHunter, (1f, 0f), map, modifiers);
        var maxProj = Assert.Single(maxShot.Projectiles);
        Assert.Equal(0.50f, maxShot.Pitch, 0.0001f);
        Assert.Equal(1.00f, maxShot.Volume, 0.0001f);
        // 10 * (1 + 0.5 + 2 * 0.06) * 1.06 = 17.172; 6 / (2.12 * 1.06) ≈ 2.67 -> 3 ticks.
        Assert.Equal(17.172f, maxProj.Damage, 0.001f);
        for (var i = 1; i < 3; i++)
            Assert.False(maxFlow.UpdateWeapon(fire, maxHunter, (1f, 0f), map, modifiers).ShotFired);
        Assert.True(maxFlow.UpdateWeapon(fire, maxHunter, (1f, 0f), map, modifiers).ShotFired);

        // Extreme fire-rate stacks still enforce a minimum 1-tick cooldown.
        var rapid = new Weapons();
        var extremeMods = new WeaponModifierStacks(MaxFlowStacks: 0, FireRateStacks: 1000, ProjectileSpeedStacks: 0, DamageStacks: 0);
        Assert.True(rapid.UpdateWeapon(fire, maxHunter, (1f, 0f), map, extremeMods).ShotFired);
        Assert.True(rapid.UpdateWeapon(fire, maxHunter, (1f, 0f), map, extremeMods).ShotFired);
    }

    [Fact]
    public void Shotgun_emits_symmetric_pellet_spread_around_aim_direction()
    {
        var map = OpenMap();
        var hunter = HunterAt(5f * Tuning.TileSize, 3f * Tuning.TileSize);
        var weapons = new Weapons();
        weapons.UnlockWeapon(WeaponKind.Shotgun);

        var horizontal = weapons.UpdateWeapon(new InputSnapshot { Fire = true }, hunter, (1f, 0f), map, NoModifiers);
        Assert.True(horizontal.ShotFired);
        Assert.Equal(Tuning.ShotgunPelletCount, horizontal.Projectiles.Count);
        var horizAngles = horizontal.Projectiles.Select(p => MathF.Atan2(p.DirY, p.DirX)).ToList();
        Assert.Equal(-Tuning.ShotgunSpreadRad / 2f, horizAngles.Min(), 0.001f);
        Assert.Equal(Tuning.ShotgunSpreadRad / 2f, horizAngles.Max(), 0.001f);
        Assert.All(horizontal.Projectiles, p =>
        {
            Assert.Equal(WeaponKind.Shotgun, p.WeaponKind);
            Assert.Equal(Tuning.ShotgunPelletSpeed, p.Speed, 0.001f);
            Assert.Equal(Tuning.ShotgunPelletDamage, p.Damage, 0.001f);
            Assert.Equal(1f, MathF.Sqrt(p.DirX * p.DirX + p.DirY * p.DirY), 0.001f);
        });

        var diagWeapons = new Weapons();
        diagWeapons.UnlockWeapon(WeaponKind.Shotgun);
        var invRoot2 = 1f / MathF.Sqrt(2f);
        var diagonal = diagWeapons.UpdateWeapon(new InputSnapshot { Fire = true }, hunter, (invRoot2, -invRoot2), map, NoModifiers);
        var diagAngles = diagonal.Projectiles.Select(p => MathF.Atan2(p.DirY, p.DirX)).OrderBy(a => a).ToList();
        var aimAngle = MathF.Atan2(-invRoot2, invRoot2);
        Assert.Equal(aimAngle - Tuning.ShotgunSpreadRad / 2f, diagAngles.First(), 0.001f);
        Assert.Equal(aimAngle + Tuning.ShotgunSpreadRad / 2f, diagAngles.Last(), 0.001f);
    }

    [Fact]
    public void WeaponCatalog_specs_define_all_simulation_traits_and_modifier_metadata()
    {
        var assaultRifle = WeaponCatalog.GetSpec(WeaponKind.AssaultRifle);
        Assert.Equal(1, assaultRifle.PelletCount);
        Assert.Equal(0f, assaultRifle.SpreadRad);
        Assert.Equal(0f, assaultRifle.ProjectileGravity);
        Assert.False(assaultRifle.CollidesWithOneWayPlatforms);
        Assert.False(assaultRifle.Piercing);
        Assert.Equal(0f, assaultRifle.BlastRadius);
        Assert.Null(assaultRifle.UnlockModifier);
        Assert.Equal("ASSAULT", assaultRifle.ModifierTitlePrefix);
        Assert.Equal("ASSAULT RIFLE", assaultRifle.ModifierDescriptionPrefix);

        var shotgun = WeaponCatalog.GetSpec(WeaponKind.Shotgun);
        Assert.Equal(Tuning.ShotgunPelletCount, shotgun.PelletCount);
        Assert.Equal(Tuning.ShotgunSpreadRad, shotgun.SpreadRad);
        Assert.Equal(0f, shotgun.ProjectileGravity);
        Assert.False(shotgun.CollidesWithOneWayPlatforms);
        Assert.False(shotgun.Piercing);
        Assert.Equal(0f, shotgun.BlastRadius);
        Assert.Equal(ModifierKind.UnlockShotgun, shotgun.UnlockModifier);
        Assert.Equal("SHOTGUN", shotgun.ModifierTitlePrefix);
        Assert.Equal("SHOTGUN", shotgun.ModifierDescriptionPrefix);

        var sniperRifle = WeaponCatalog.GetSpec(WeaponKind.SniperRifle);
        Assert.Equal(1, sniperRifle.PelletCount);
        Assert.Equal(0f, sniperRifle.SpreadRad);
        Assert.Equal(0f, sniperRifle.ProjectileGravity);
        Assert.False(sniperRifle.CollidesWithOneWayPlatforms);
        Assert.True(sniperRifle.Piercing);
        Assert.Equal(0f, sniperRifle.BlastRadius);
        Assert.Equal(ModifierKind.UnlockSniperRifle, sniperRifle.UnlockModifier);
        Assert.Equal("SNIPER", sniperRifle.ModifierTitlePrefix);
        Assert.Equal("SNIPER RIFLE", sniperRifle.ModifierDescriptionPrefix);

        var grenade = WeaponCatalog.GetSpec(WeaponKind.GrenadeLauncher);
        Assert.Equal(1, grenade.PelletCount);
        Assert.Equal(0f, grenade.SpreadRad);
        Assert.Equal(Tuning.GrenadeGravity, grenade.ProjectileGravity);
        Assert.True(grenade.CollidesWithOneWayPlatforms);
        Assert.False(grenade.Piercing);
        Assert.Equal(Tuning.GrenadeBlastRadius, grenade.BlastRadius);
        Assert.Equal(Tuning.GrenadeBlastVisualRadius, grenade.BlastVisualRadius);
        Assert.Equal(Tuning.GrenadeBlastVisualTicks, grenade.BlastVisualTicks);
        Assert.Equal(ModifierKind.UnlockGrenadeLauncher, grenade.UnlockModifier);
        Assert.Equal("GRENADE", grenade.ModifierTitlePrefix);
        Assert.Equal("LAUNCHER", grenade.ModifierDescriptionPrefix);
    }
}
