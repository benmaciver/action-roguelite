using Hunter.Sim;

namespace Hunter.Tests;

public class RunProgressionTests
{
    static readonly (float X, float Y) DefaultSpawn = (90f, 120f);
    static readonly (float X, float Y) DefaultPortal = (900f, 120f);

    static HunterState NewHunter(
        float x = 90f,
        float y = 120f,
        float shield = Tuning.MaxShield,
        float health = Tuning.MaxHealth,
        bool grounded = true) => new()
        {
            X = x,
            PrevX = x,
            Y = y,
            PrevY = y,
            Shield = shield,
            Health = health,
            Grounded = grounded,
        };

    static bool[] UnlockedFlags(params WeaponKind[] unlocked) =>
        WeaponCatalog.All
            .Select(kind => unlocked.Contains(kind))
            .ToArray();

    [Fact]
    public void Damage_absorbs_shield_before_health_and_ends_run_once()
    {
        var progression = new RunProgression(seed: 1, DefaultSpawn, DefaultPortal);
        var hunter = NewHunter();
        hunter.Flow = 0.8f;

        Assert.Equal(new DamageResult(false, false), progression.DamageHunter(hunter, 0f));
        Assert.Equal(new DamageResult(false, false), progression.DamageHunter(hunter, -5f));
        Assert.False(hunter.Invulnerable);

        var first = progression.DamageHunter(hunter, 20f);
        Assert.Equal(new DamageResult(true, false), first);
        Assert.Equal(Tuning.MaxShield - 20f, hunter.Shield, 0.001f);
        Assert.Equal(Tuning.MaxHealth, hunter.Health);
        Assert.Equal(0.8f - Tuning.FlowHitLoss, hunter.Flow, 0.001f);
        Assert.True(hunter.Invulnerable);

        Assert.Equal(new DamageResult(false, false), progression.DamageHunter(hunter, 10f));
        Assert.Equal(Tuning.MaxShield - 20f, hunter.Shield, 0.001f);

        var lethal = progression.DamageHunter(hunter, Tuning.MaxShield + Tuning.MaxHealth, ignoreInvulnerability: true);
        Assert.Equal(new DamageResult(true, true), lethal);
        Assert.Equal(0f, hunter.Shield);
        Assert.Equal(0f, hunter.Health);
        Assert.True(progression.IsRunOver);

        Assert.Equal(new DamageResult(false, false), progression.DamageHunter(hunter, 10f, ignoreInvulnerability: true));
    }

    [Fact]
    public void UpdateVitals_recharges_shield_after_delay_and_respawns_from_pit()
    {
        var map = TileMap.Parse(
        [
            "..........",
            "..........",
            "..........",
            "####..####",
        ], out _);
        var progression = new RunProgression(seed: 2, (90f, 180f), DefaultPortal);
        var hunter = NewHunter(x: 90f, y: 180f, grounded: true);

        progression.DamageHunter(hunter, 20f);
        for (var i = 0; i < Tuning.ShieldRechargeDelayTicks; i++)
            progression.UpdateVitals(hunter, map);
        Assert.False(hunter.Invulnerable);
        Assert.Equal(Tuning.MaxShield - 20f, hunter.Shield, 0.001f);

        progression.UpdateVitals(hunter, map);
        Assert.True(hunter.Shield > Tuning.MaxShield - 20f);

        progression.ApplyModifier(hunter, ModifierKind.ShieldRecharge);
        var beforeBoosted = hunter.Shield;
        progression.UpdateVitals(hunter, map);
        var boostedGain = hunter.Shield - beforeBoosted;
        var expectedGain = Tuning.ShieldRechargePerSecond * (1f + Tuning.ShieldRechargePerStack) * Tuning.Dt;
        Assert.Equal(expectedGain, boostedGain, 0.001f);

        // Move off onto safe tile, then fall past bottom boundary while invulnerable.
        hunter.X = 150f;
        hunter.Y = 180f;
        hunter.Grounded = true;
        progression.UpdateVitals(hunter, map);
        progression.DamageHunter(hunter, 5f);
        var shieldBeforePit = hunter.Shield;

        hunter.Grounded = false;
        hunter.X = 300f;
        hunter.Y = (map.Height + 1) * Tuning.TileSize;
        var atBoundary = progression.UpdateVitals(hunter, map);
        Assert.Equal(new VitalsUpdateResult(false, false, false), atBoundary);

        hunter.Y = (map.Height + 1) * Tuning.TileSize + 1f;
        hunter.VX = 120f;
        hunter.VY = 240f;
        var pitResult = progression.UpdateVitals(hunter, map);
        Assert.Equal(new VitalsUpdateResult(true, false, true), pitResult);
        Assert.Equal(shieldBeforePit - Tuning.PitDamage, hunter.Shield, 0.001f);
        Assert.Equal(150f, hunter.X);
        Assert.Equal(180f, hunter.Y);
        Assert.Equal(0f, hunter.VX);
        Assert.Equal(0f, hunter.VY);
        Assert.True(hunter.Grounded);
    }

    [Fact]
    public void UpdateFlow_and_wall_kick_bonus_respect_modifiers_and_freeze()
    {
        var progression = new RunProgression(seed: 3, DefaultSpawn, DefaultPortal);
        var hunter = NewHunter(grounded: true);

        hunter.VX = Tuning.FlowMinMoveSpeed;
        progression.UpdateFlow(hunter);
        var speedGain = hunter.Flow;
        Assert.True(speedGain > 0f);

        hunter.VX = 0f;
        hunter.Grounded = false;
        progression.UpdateFlow(hunter);
        Assert.True(hunter.Flow > speedGain);

        hunter.Grounded = true;
        hunter.Flow = 0.5f;
        var beforeDecay = hunter.Flow;
        progression.UpdateFlow(hunter);
        Assert.Equal(Tuning.FlowDecayPerSecond * Tuning.Dt, beforeDecay - hunter.Flow, 0.0001f);

        progression.ApplyModifier(hunter, ModifierKind.FlowDecayReduction);
        var beforeReducedDecay = hunter.Flow;
        progression.UpdateFlow(hunter);
        Assert.Equal(
            Tuning.FlowDecayPerSecond * Tuning.FlowDecayFactorPerStack * Tuning.Dt,
            beforeReducedDecay - hunter.Flow,
            0.0001f);

        progression.ApplyModifier(hunter, ModifierKind.FlowGainRate);
        var beforeKick = hunter.Flow;
        progression.ApplyWallKickFlowBonus(hunter);
        Assert.Equal(
            Tuning.FlowWallKickBonus * (1f + Tuning.FlowGainRatePerStack),
            hunter.Flow - beforeKick,
            0.0001f);

        progression.FlowFrozen = true;
        var frozen = hunter.Flow;
        hunter.VX = Tuning.RunSpeed;
        progression.UpdateFlow(hunter);
        progression.ApplyWallKickFlowBonus(hunter);
        progression.DamageHunter(hunter, 5f);
        Assert.Equal(frozen, hunter.Flow);
    }

    [Fact]
    public void ApplyModifier_raises_capacities_and_returns_unlocked_weapon()
    {
        var progression = new RunProgression(seed: 4, DefaultSpawn, DefaultPortal);
        var hunter = NewHunter(shield: Tuning.MaxShield, health: Tuning.MaxHealth);

        Assert.Null(progression.ApplyModifier(hunter, ModifierKind.ShieldCapacity));
        Assert.Equal(1, progression.GetModifierStacks(ModifierKind.ShieldCapacity));
        Assert.Equal(Tuning.MaxShield + Tuning.ShieldCapacityPerStack, progression.MaxShield);
        Assert.Equal(Tuning.MaxShield + Tuning.ShieldCapacityPerStack, hunter.Shield);

        Assert.Null(progression.ApplyModifier(hunter, ModifierKind.HealthCapacity));
        Assert.Equal(Tuning.MaxHealth + Tuning.HealthCapacityPerStack, progression.MaxHealth);
        Assert.Equal(Tuning.MaxHealth + Tuning.HealthCapacityPerStack, hunter.Health);

        Assert.Equal(WeaponKind.Shotgun, progression.ApplyModifier(hunter, ModifierKind.UnlockShotgun));
        Assert.Equal(WeaponKind.SniperRifle, progression.ApplyModifier(hunter, ModifierKind.UnlockSniperRifle));
        Assert.Equal(WeaponKind.GrenadeLauncher, progression.ApplyModifier(hunter, ModifierKind.UnlockGrenadeLauncher));
        Assert.Equal(Tuning.MaxFlow, progression.MaxFlow);
    }

    [Fact]
    public void RecordWaveCleared_and_OpenDraft_and_SelectDraftChoice_filter_by_weapon_slots_heal_and_validate()
    {
        var progression = new RunProgression(seed: 77, DefaultSpawn, DefaultPortal);
        var hunter = NewHunter(health: Tuning.MaxHealth - 20f);

        Assert.Throws<InvalidOperationException>(() => progression.SelectDraftChoice(hunter, 0));

        progression.ApplyModifier(hunter, ModifierKind.HealthRestoreOnWaveClear);
        var unlockedFlags = UnlockedFlags(WeaponKind.AssaultRifle, WeaponKind.Shotgun);

        for (var i = 0; i < 20; i++)
        {
            var iterProgression = new RunProgression(seed: 100 + i, DefaultSpawn, DefaultPortal);
            var iterHunter = NewHunter(health: 50f);
            iterProgression.ApplyModifier(iterHunter, ModifierKind.HealthRestoreOnWaveClear);
            iterProgression.RecordWaveCleared(iterHunter);

            Assert.Equal(1, iterProgression.WavesCleared);
            Assert.Equal(50f, iterHunter.Health);
            Assert.False(iterProgression.IsDraftOpen);
            Assert.False(iterProgression.FlowFrozen);
            Assert.Empty(iterProgression.DraftChoices);

            var choices = iterProgression.OpenDraft(unlockedFlags);
            Assert.True(iterProgression.IsDraftOpen);
            Assert.True(iterProgression.FlowFrozen);
            Assert.Equal(3, choices.Count);
            Assert.Equal(3, choices.Distinct().Count());
            Assert.DoesNotContain(choices, c => c == ModifierKind.UnlockShotgun);
            Assert.DoesNotContain(choices, c => c == ModifierKind.SniperRifleDamage || c == ModifierKind.SniperRifleFireRate || c == ModifierKind.SniperRifleProjectileSpeed);
            Assert.DoesNotContain(choices, c => c == ModifierKind.GrenadeLauncherDamage || c == ModifierKind.GrenadeLauncherFireRate || c == ModifierKind.GrenadeLauncherProjectileSpeed);
        }

        progression.RecordWaveCleared(hunter);
        var waveChoices = progression.OpenDraft(unlockedFlags);
        Assert.Equal(Tuning.MaxHealth - 20f, hunter.Health);
        Assert.Throws<ArgumentOutOfRangeException>(() => progression.SelectDraftChoice(hunter, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => progression.SelectDraftChoice(hunter, waveChoices.Count));

        var chosenIndex = waveChoices
            .Select((choice, index) => (choice, index))
            .First(entry => entry.choice != ModifierKind.HealthCapacity && entry.choice != ModifierKind.HealthRestoreOnWaveClear)
            .index;
        var chosen = waveChoices[chosenIndex];
        var expectedWeapon = ModifierCatalog.TryGetUnlockWeapon(chosen, out var w) ? (WeaponKind?)w : null;
        var result = progression.SelectDraftChoice(hunter, chosenIndex);
        Assert.Equal(expectedWeapon, result.UnlockedWeapon);
        Assert.NotNull(result.NextRoom);
        Assert.Equal(Tuning.MaxHealth - 20f + Tuning.HealthRestorePerStack, hunter.Health);
        Assert.Equal(1, progression.GetModifierStacks(chosen));
        Assert.False(progression.IsDraftOpen);
        Assert.Empty(progression.DraftChoices);
        Assert.False(progression.IsPortalOpen);
        Assert.False(progression.FlowFrozen);
    }

    [Fact]
    public void TryEnterPortal_opens_draft_only_when_open_and_hunter_inside_and_SelectDraftChoice_loads_room()
    {
        var progression = new RunProgression(seed: 12, DefaultSpawn, DefaultPortal);
        var hunter = NewHunter(x: DefaultPortal.X, y: DefaultPortal.Y);
        var unlockedFlags = UnlockedFlags(WeaponKind.AssaultRifle);

        Assert.False(progression.TryEnterPortal(hunter, unlockedFlags));

        progression.RecordWaveCleared(hunter);
        progression.OpenPortal();
        Assert.True(progression.IsPortalOpen);
        Assert.True(progression.FlowFrozen);

        hunter.X = DefaultPortal.X + Tuning.PortalRadius + Tuning.HunterWidth;
        Assert.False(progression.TryEnterPortal(hunter, unlockedFlags));

        hunter.X = DefaultPortal.X;
        hunter.Y = DefaultPortal.Y;
        Assert.True(progression.TryEnterPortal(hunter, unlockedFlags));
        Assert.False(progression.IsPortalOpen);
        Assert.True(progression.IsDraftOpen);
        Assert.True(progression.FlowFrozen);
        Assert.Equal(3, progression.DraftChoices.Count);

        hunter.VX = 200f;
        hunter.VY = -50f;
        hunter.Grounded = true;

        var result = progression.SelectDraftChoice(hunter, 0);
        var room = result.NextRoom;
        Assert.False(progression.IsDraftOpen);
        Assert.False(progression.FlowFrozen);
        Assert.Equal(room.Portal, progression.PortalPosition);
        Assert.Equal(room.Spawn.X, hunter.X);
        Assert.Equal(room.Spawn.Y, hunter.Y);
        Assert.Equal(0f, hunter.VX);
        Assert.Equal(0f, hunter.VY);
        Assert.False(hunter.Grounded);
    }

    [Fact]
    public void HealthRestoreOnWaveClear_heals_on_new_level_load_even_after_picking_other_upgrades()
    {
        const float startingHealth = 40f;
        var progression = new RunProgression(seed: 12, DefaultSpawn, DefaultPortal);
        var hunter = NewHunter(health: startingHealth);
        var unlockedFlags = UnlockedFlags(WeaponKind.AssaultRifle);

        progression.ApplyModifier(hunter, ModifierKind.HealthRestoreOnWaveClear);
        Assert.Equal(startingHealth, hunter.Health);

        for (var wave = 1; wave <= 3; wave++)
        {
            var healthBeforeWaveClear = hunter.Health;
            progression.RecordWaveCleared(hunter);
            Assert.Equal(wave, progression.WavesCleared);
            Assert.Equal(healthBeforeWaveClear, hunter.Health);

            SelectNonRepairUpgradeAndEnterNextRoom(progression, hunter, unlockedFlags);
            Assert.Equal(healthBeforeWaveClear + Tuning.HealthRestorePerStack, hunter.Health);
        }

        static void SelectNonRepairUpgradeAndEnterNextRoom(
            RunProgression progression,
            HunterState hunter,
            IReadOnlyList<bool> unlockedFlags)
        {
            progression.OpenPortal();
            hunter.X = progression.PortalPosition.X;
            hunter.Y = progression.PortalPosition.Y;
            Assert.True(progression.TryEnterPortal(hunter, unlockedFlags));
            var healthBeforeLoad = hunter.Health;

            var nonRepairIndex = progression.DraftChoices
                .Select((choice, index) => (choice, index))
                .First(entry => entry.choice != ModifierKind.HealthRestoreOnWaveClear && entry.choice != ModifierKind.HealthCapacity)
                .index;
            progression.SelectDraftChoice(hunter, nonRepairIndex);
            Assert.Equal(healthBeforeLoad + Tuning.HealthRestorePerStack, hunter.Health);
        }
    }
}
