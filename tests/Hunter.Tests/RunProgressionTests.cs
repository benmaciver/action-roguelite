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

    static WeaponSlotState[] SlotsWithUnlocked(params WeaponKind[] unlocked) =>
        WeaponCatalog.All
            .Select((kind, i) => new WeaponSlotState(i + 1, kind, WeaponCatalog.GetName(kind), unlocked.Contains(kind), i == 0))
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
        Assert.Equal(WeaponKind.Railgun, progression.ApplyModifier(hunter, ModifierKind.UnlockRailgun));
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
        var slots = SlotsWithUnlocked(WeaponKind.PulseRifle, WeaponKind.Shotgun);

        for (var i = 0; i < 20; i++)
        {
            var iterProgression = new RunProgression(seed: 100 + i, DefaultSpawn, DefaultPortal);
            var iterHunter = NewHunter(health: 50f);
            iterProgression.ApplyModifier(iterHunter, ModifierKind.HealthRestoreOnWaveClear);
            iterProgression.RecordWaveCleared(iterHunter);

            Assert.Equal(1, iterProgression.WavesCleared);
            Assert.Equal(50f + Tuning.HealthRestorePerStack, iterHunter.Health);
            Assert.False(iterProgression.IsDraftOpen);
            Assert.False(iterProgression.FlowFrozen);
            Assert.Empty(iterProgression.DraftChoices);

            var choices = iterProgression.OpenDraft(slots);
            Assert.True(iterProgression.IsDraftOpen);
            Assert.True(iterProgression.FlowFrozen);
            Assert.Equal(3, choices.Count);
            Assert.Equal(3, choices.Distinct().Count());
            Assert.DoesNotContain(choices, c => c == ModifierKind.UnlockShotgun);
            Assert.DoesNotContain(choices, c => c == ModifierKind.RailgunDamage || c == ModifierKind.RailgunFireRate || c == ModifierKind.RailgunProjectileSpeed);
            Assert.DoesNotContain(choices, c => c == ModifierKind.GrenadeLauncherDamage || c == ModifierKind.GrenadeLauncherFireRate || c == ModifierKind.GrenadeLauncherProjectileSpeed);
        }

        progression.RecordWaveCleared(hunter);
        var waveChoices = progression.OpenDraft(slots);
        Assert.Equal(Tuning.MaxHealth - 20f + Tuning.HealthRestorePerStack, hunter.Health);
        Assert.Throws<ArgumentOutOfRangeException>(() => progression.SelectDraftChoice(hunter, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => progression.SelectDraftChoice(hunter, waveChoices.Count));

        var chosen = waveChoices[0];
        var expectedWeapon = ModifierCatalog.TryGetUnlockWeapon(chosen, out var w) ? (WeaponKind?)w : null;
        var unlocked = progression.SelectDraftChoice(hunter, 0);
        Assert.Equal(expectedWeapon, unlocked);
        Assert.Equal(1, progression.GetModifierStacks(chosen));
        Assert.False(progression.IsDraftOpen);
        Assert.Empty(progression.DraftChoices);
        Assert.True(progression.IsPortalOpen);
    }

    [Fact]
    public void TryEnterPortal_generates_room_only_when_open_and_hunter_inside()
    {
        var progression = new RunProgression(seed: 12, DefaultSpawn, DefaultPortal);
        var hunter = NewHunter(x: DefaultPortal.X, y: DefaultPortal.Y);
        var slots = SlotsWithUnlocked(WeaponKind.PulseRifle);

        Assert.Null(progression.TryEnterPortal(hunter));

        progression.RecordWaveCleared(hunter);
        progression.OpenDraft(slots);
        progression.SelectDraftChoice(hunter, 0);
        Assert.True(progression.IsPortalOpen);
        Assert.True(progression.FlowFrozen);

        hunter.X = DefaultPortal.X + Tuning.PortalRadius + Tuning.HunterWidth;
        Assert.Null(progression.TryEnterPortal(hunter));

        hunter.X = DefaultPortal.X;
        hunter.Y = DefaultPortal.Y;
        hunter.VX = 200f;
        hunter.VY = -50f;
        hunter.Grounded = true;

        var room = progression.TryEnterPortal(hunter);
        Assert.NotNull(room);
        Assert.False(progression.IsPortalOpen);
        Assert.False(progression.FlowFrozen);
        Assert.Equal(room!.Portal, progression.PortalPosition);
        Assert.Equal(room.Spawn.X, hunter.X);
        Assert.Equal(room.Spawn.Y, hunter.Y);
        Assert.Equal(0f, hunter.VX);
        Assert.Equal(0f, hunter.VY);
        Assert.False(hunter.Grounded);
    }

    [Fact]
    public void Clone_copies_vitals_state_independently_for_reachability()
    {
        var map = TileMap.Parse(
        [
            "..........",
            "..........",
            "####..####",
        ], out _);
        var original = new RunProgression(seed: 5, (90f, 120f), DefaultPortal);
        var hunter = NewHunter(x: 90f, y: 120f, grounded: true);

        original.DamageHunter(hunter, 10f);
        for (var i = 0; i < 5; i++)
            original.UpdateVitals(hunter, map);

        var clone = original.Clone();
        var cloneHunter = NewHunter(x: 90f, y: 120f, shield: hunter.Shield, health: hunter.Health, grounded: true);
        cloneHunter.Invulnerable = hunter.Invulnerable;

        // Clone should inherit invulnerability so normal damage is still blocked.
        Assert.Equal(new DamageResult(false, false), clone.DamageHunter(cloneHunter, 10f));

        // Ending the run on the clone must not affect the original.
        Assert.Equal(new DamageResult(true, true), clone.DamageHunter(cloneHunter, 200f, ignoreInvulnerability: true));
        Assert.True(clone.IsRunOver);
        Assert.False(original.IsRunOver);
    }
}
