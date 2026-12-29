using Hunter.Sim;
using static Hunter.Tests.TestRoom;

namespace Hunter.Tests;

public class ModifierTests
{
    static readonly string[] Flat =
    {
        "........................................",
        "........................................",
        "..@.....................................",
        "########################################",
    };

    [Fact]
    public void Weapon_modifiers_work_and_stack()
    {
        var baseW = Build(Flat);
        baseW.Tick(new InputSnapshot { Fire = true, AimX = 1 });
        var baseProj = Assert.Single(baseW.Projectiles, p => p.Active);
        var baseSpeed = baseProj.VX;
        var baseStart = baseW.ShotsFired;
        baseW.Run(Tuning.AssaultRifleFireInterval * 10, new InputSnapshot { Fire = true, AimX = 1 });
        var baseShots = baseW.ShotsFired - baseStart;

        var oneW = Build(Flat);
        oneW.ApplyModifier(ModifierKind.AssaultRifleDamage);
        oneW.ApplyModifier(ModifierKind.AssaultRifleFireRate);
        oneW.ApplyModifier(ModifierKind.AssaultRifleProjectileSpeed);
        oneW.Tick(new InputSnapshot { Fire = true, AimX = 1 });
        var oneProj = Assert.Single(oneW.Projectiles, p => p.Active);
        var oneStart = oneW.ShotsFired;
        oneW.Run(Tuning.AssaultRifleFireInterval * 10, new InputSnapshot { Fire = true, AimX = 1 });
        var oneShots = oneW.ShotsFired - oneStart;

        var twoW = Build(Flat);
        twoW.ApplyModifier(ModifierKind.AssaultRifleDamage);
        twoW.ApplyModifier(ModifierKind.AssaultRifleDamage);
        twoW.ApplyModifier(ModifierKind.AssaultRifleFireRate);
        twoW.ApplyModifier(ModifierKind.AssaultRifleFireRate);
        twoW.ApplyModifier(ModifierKind.AssaultRifleProjectileSpeed);
        twoW.ApplyModifier(ModifierKind.AssaultRifleProjectileSpeed);
        twoW.Tick(new InputSnapshot { Fire = true, AimX = 1 });
        var twoProj = Assert.Single(twoW.Projectiles, p => p.Active);
        var twoStart = twoW.ShotsFired;
        twoW.Run(Tuning.AssaultRifleFireInterval * 10, new InputSnapshot { Fire = true, AimX = 1 });
        var twoShots = twoW.ShotsFired - twoStart;

        twoW.ApplyModifier(ModifierKind.AssaultRifleFireRate);
        var threeStart = twoW.ShotsFired;
        twoW.Run(Tuning.AssaultRifleFireInterval * 10, new InputSnapshot { Fire = true, AimX = 1 });
        var threeShots = twoW.ShotsFired - threeStart;

        Assert.Equal(10.6f, oneProj.Damage, 0.01f);
        Assert.Equal(11.2f, twoProj.Damage, 0.01f);
        Assert.True(oneProj.Damage > baseProj.Damage);
        Assert.True(twoProj.Damage > oneProj.Damage);

        Assert.True(oneShots >= baseShots);
        Assert.True(twoShots > oneShots);
        Assert.True(threeShots >= twoShots);

        Assert.Equal(2544f, oneProj.VX, 0.01f);
        Assert.Equal(Tuning.AssaultRifleSpeed * (1f + Tuning.WeaponProjectileSpeedPerStack), oneProj.VX, 0.01f);
        Assert.True(oneProj.VX > baseSpeed);
        Assert.True(twoProj.VX > oneProj.VX);
    }

    [Fact]
    public void Flow_modifiers_work_and_stack()
    {
        // FlowGainRate
        var gain0 = Build(Flat);
        var gain1 = Build(Flat);
        gain1.ApplyModifier(ModifierKind.FlowGainRate);
        var gain2 = Build(Flat);
        gain2.ApplyModifier(ModifierKind.FlowGainRate);
        gain2.ApplyModifier(ModifierKind.FlowGainRate);

        gain0.Run(45, Right);
        gain1.Run(45, Right);
        gain2.Run(45, Right);

        Assert.True(gain1.Hunter.Flow > gain0.Hunter.Flow);
        Assert.True(gain2.Hunter.Flow > gain1.Hunter.Flow);
        Assert.Equal(
            gain0.Hunter.Flow * 1.06f,
            gain1.Hunter.Flow,
            0.0001f);

        // FlowGainRate while airborne
        var airGain = Build(Flat);
        airGain.ApplyModifier(ModifierKind.FlowGainRate);
        airGain.Run(10, Idle);
        airGain.Tick(Jump);
        var beforeAir = airGain.Hunter.Flow;
        airGain.Tick(Idle);
        Assert.Equal(
            0.20f * 1.06f * Tuning.Dt,
            airGain.Hunter.Flow - beforeAir,
            0.0001f);

        // FlowDecayReduction
        var dec0 = Build(Flat);
        var dec1 = Build(Flat);
        dec1.ApplyModifier(ModifierKind.FlowDecayReduction);
        var dec2 = Build(Flat);
        dec2.ApplyModifier(ModifierKind.FlowDecayReduction);
        dec2.ApplyModifier(ModifierKind.FlowDecayReduction);

        dec0.Run(120, Right);
        dec1.Run(120, Right);
        dec2.Run(120, Right);
        dec0.Run(10, Idle); // decelerate to zero before measuring pure decay
        dec1.Run(10, Idle);
        dec2.Run(10, Idle);
        var f0Before = dec0.Hunter.Flow;
        var f1Before = dec1.Hunter.Flow;
        var f2Before = dec2.Hunter.Flow;

        dec0.Run(60, Idle);
        dec1.Run(60, Idle);
        dec2.Run(60, Idle);

        var loss0 = f0Before - dec0.Hunter.Flow;
        var loss1 = f1Before - dec1.Hunter.Flow;
        var loss2 = f2Before - dec2.Hunter.Flow;
        Assert.Equal(loss0 * 0.94f, loss1, 0.0001f);
        Assert.True(loss1 < loss0);
        Assert.True(loss2 < loss1);

        // FlowMaxBonus (active at 100% Flow)
        static (float dmg, int shots) MeasureAtMaxFlow(int stacks)
        {
            var w = Build(Flat);
            w.ApplyModifier(ModifierKind.UnlockShotgun);
            for (var i = 0; i < stacks; i++) w.ApplyModifier(ModifierKind.FlowMaxBonus);
            for (var i = 0; i < 600 && !w.Hunter.IsMaxFlow; i++)
                w.Tick((i / 40) % 2 == 0 ? Right : Left);
            Assert.True(w.Hunter.IsMaxFlow);
            w.FlowFrozen = true;
            w.Tick(new InputSnapshot { WeaponSlot = 1, Fire = true, AimX = 1 });
            var dmg = w.Projectiles.First(p => p.Active).Damage;
            w.Tick(new InputSnapshot { WeaponSlot = 2 });
            var start = w.ShotsFired;
            w.Run(Tuning.ShotgunFireInterval * 6, new InputSnapshot { Fire = true, AimX = 1 });
            return (dmg, w.ShotsFired - start);
        }

        var max0 = MeasureAtMaxFlow(0);
        var max1 = MeasureAtMaxFlow(1);
        var max2 = MeasureAtMaxFlow(2);
        Assert.Equal(15.60f, max1.dmg, 0.01f);
        Assert.Equal(16.20f, max2.dmg, 0.01f);
        Assert.True(max1.dmg > max0.dmg);
        Assert.True(max2.dmg > max1.dmg);
        Assert.True(max1.shots >= max0.shots);
        Assert.True(max2.shots > max0.shots);
    }

    [Fact]
    public void Survival_modifiers_work_and_stack()
    {
        // ShieldCapacity
        var cap0 = Build(Flat);
        var cap1 = Build(Flat);
        cap1.ApplyModifier(ModifierKind.ShieldCapacity);
        var cap2 = Build(Flat);
        cap2.ApplyModifier(ModifierKind.ShieldCapacity);
        cap2.ApplyModifier(ModifierKind.ShieldCapacity);

        Assert.Equal(59f, cap1.MaxShield, 0.01f);
        Assert.Equal(68f, cap2.MaxShield, 0.01f);
        Assert.True(cap1.Hunter.Shield > cap0.Hunter.Shield);
        Assert.True(cap2.Hunter.Shield > cap1.Hunter.Shield);
        Assert.Equal(cap1.MaxShield, cap1.Hunter.Shield);
        Assert.Equal(cap2.MaxShield, cap2.Hunter.Shield);

        // ShieldRecharge
        static float MeasureShieldRecharge(int stacks)
        {
            var w = Build(Flat);
            for (var i = 0; i < stacks; i++) w.ApplyModifier(ModifierKind.ShieldRecharge);
            w.DamageHunter(Tuning.MaxShield);
            Assert.Equal(0f, w.Hunter.Shield);
            w.Run(Tuning.ShieldRechargeDelayTicks + 30, Idle);
            return w.Hunter.Shield;
        }

        var rec0 = MeasureShieldRecharge(0);
        var rec1 = MeasureShieldRecharge(1);
        var rec2 = MeasureShieldRecharge(2);
        Assert.Equal(rec0 * 1.06f, rec1, 0.01f);
        Assert.True(rec1 > rec0);
        Assert.True(rec2 > rec1);

        // HealthRestoreOnWaveClear (heals on new level load, not on wave clear)
        static float MeasureLevelLoadHeal(int stacks)
        {
            var w = Build(Flat);
            for (var i = 0; i < stacks; i++) w.ApplyModifier(ModifierKind.HealthRestoreOnWaveClear);
            w.DamageHunter(Tuning.MaxShield + 40f);
            var damagedHealth = w.Hunter.Health;
            Assert.True(damagedHealth < Tuning.MaxHealth);

            w.StartWave();
            for (var tick = 0; tick < 3600 && !w.IsWaveCleared; tick++)
            {
                var input = Idle;
                if (w.Enemies.Count > 0)
                {
                    var target = w.Enemies[0];
                    var dx = target.X - w.Hunter.X;
                    var dy = (target.Y - target.Height / 2f) - (w.Hunter.Y - Tuning.HunterHeight / 2f);
                    var len = MathF.Sqrt(dx * dx + dy * dy);
                    if (len > 0.001f)
                    {
                        input = new InputSnapshot
                        {
                            MoveX = MathF.Abs(dx) > 40f ? MathF.Sign(dx) : 0f,
                            JumpHeld = target.Y < w.Hunter.Y - 60f && tick % 20 == 0,
                            AimX = dx / len,
                            AimY = dy / len,
                            Fire = true,
                        };
                    }
                }
                w.Tick(input);
            }
            Assert.True(w.IsWaveCleared);
            Assert.Equal(damagedHealth, w.Hunter.Health);

            w.Hunter.X = w.PortalPosition.X;
            w.Hunter.Y = w.PortalPosition.Y;
            w.Tick(Idle);
            Assert.True(w.IsDraftOpen);
            Assert.Equal(damagedHealth, w.Hunter.Health);

            var nonHealthIndex = w.DraftChoices
                .Select((choice, index) => (choice, index))
                .First(entry => entry.choice != ModifierKind.HealthRestoreOnWaveClear && entry.choice != ModifierKind.HealthCapacity)
                .index;
            w.SelectDraftChoice(nonHealthIndex);
            return w.Hunter.Health - damagedHealth;
        }

        var heal0 = MeasureLevelLoadHeal(0);
        var heal1 = MeasureLevelLoadHeal(1);
        var heal2 = MeasureLevelLoadHeal(2);
        Assert.Equal(0f, heal0);
        Assert.Equal(9f, heal1, 0.01f);
        Assert.Equal(18f, heal2, 0.01f);
        Assert.True(heal2 > heal1);
    }

    [Fact]
    public void Mobility_modifiers_work_and_stack()
    {
        // DoubleJumpHeight
        static float MeasureDoubleJumpVy(int stacks)
        {
            var w = Build(Flat);
            for (var i = 0; i < stacks; i++) w.ApplyModifier(ModifierKind.DoubleJumpHeight);
            w.Run(2, Idle);
            w.Tick(Jump);
            w.Tick(Idle); // release jump
            w.Tick(Jump); // double jump
            return -w.Hunter.VY;
        }

        var dj0 = MeasureDoubleJumpVy(0);
        var dj1 = MeasureDoubleJumpVy(1);
        var dj2 = MeasureDoubleJumpVy(2);
        Assert.Equal(950f * 1.06f - Tuning.Gravity * Tuning.Dt, dj1, 0.1f);
        Assert.True(dj1 > dj0);
        Assert.True(dj2 > dj1);

        // WallKickResetWindow: wider grace window after leaving a wall
        var shaft = new[]
        {
            "#........#",
            "#........#",
            "#........#",
            "#........#",
            "#...@....#",
            "##########",
        };
        bool CanWallKickAfterLeavingWall(int stacks, int awayTicks)
        {
            var w = Build(shaft);
            for (var i = 0; i < stacks; i++) w.ApplyModifier(ModifierKind.WallKickResetWindow);
            w.Run(5, Idle);
            w.Tick(Jump);
            var moveLeftHeld = new InputSnapshot { MoveX = -1, JumpHeld = true };
            for (var i = 0; i < 40 && w.Hunter.X > 60 + Tuning.HunterWidth / 2 + 0.5f; i++)
                w.Tick(moveLeftHeld);
            w.Run(awayTicks, Right); // move away from left wall for awayTicks without JumpHeld
            w.Tick(Jump); // attempt wall-kick
            return w.Hunter.CanDoubleJump && w.Hunter.VX > 0;
        }

        // At 0 stacks, awayTicks = Tuning.WallKickGraceTicks + 2 is past the base grace window
        Assert.False(CanWallKickAfterLeavingWall(0, Tuning.WallKickGraceTicks + 2));
        Assert.True(CanWallKickAfterLeavingWall(1, Tuning.WallKickGraceTicks + 2));
        Assert.False(CanWallKickAfterLeavingWall(1, Tuning.WallKickGraceTicks + Tuning.WallKickGraceTicksPerStack + 2));
        Assert.True(CanWallKickAfterLeavingWall(2, Tuning.WallKickGraceTicks + Tuning.WallKickGraceTicksPerStack + 2));
    }

    [Fact]
    public void ModifierCatalog_GetGroup_maps_all_modifiers()
    {
        Assert.Equal(24, ModifierCatalog.All.Count);

        Assert.Equal(ModifierGroup.Weapon, ModifierCatalog.GetGroup(ModifierKind.AssaultRifleDamage));
        Assert.Equal(ModifierGroup.Weapon, ModifierCatalog.GetGroup(ModifierKind.AssaultRifleFireRate));
        Assert.Equal(ModifierGroup.Weapon, ModifierCatalog.GetGroup(ModifierKind.AssaultRifleProjectileSpeed));
        Assert.Equal(ModifierGroup.Weapon, ModifierCatalog.GetGroup(ModifierKind.ShotgunDamage));
        Assert.Equal(ModifierGroup.Weapon, ModifierCatalog.GetGroup(ModifierKind.ShotgunFireRate));
        Assert.Equal(ModifierGroup.Weapon, ModifierCatalog.GetGroup(ModifierKind.ShotgunProjectileSpeed));
        Assert.Equal(ModifierGroup.Weapon, ModifierCatalog.GetGroup(ModifierKind.SniperRifleDamage));
        Assert.Equal(ModifierGroup.Weapon, ModifierCatalog.GetGroup(ModifierKind.SniperRifleFireRate));
        Assert.Equal(ModifierGroup.Weapon, ModifierCatalog.GetGroup(ModifierKind.SniperRifleProjectileSpeed));
        Assert.Equal(ModifierGroup.Weapon, ModifierCatalog.GetGroup(ModifierKind.GrenadeLauncherDamage));
        Assert.Equal(ModifierGroup.Weapon, ModifierCatalog.GetGroup(ModifierKind.GrenadeLauncherFireRate));
        Assert.Equal(ModifierGroup.Weapon, ModifierCatalog.GetGroup(ModifierKind.GrenadeLauncherProjectileSpeed));
        Assert.Equal(ModifierGroup.Weapon, ModifierCatalog.GetGroup(ModifierKind.UnlockShotgun));
        Assert.Equal(ModifierGroup.Weapon, ModifierCatalog.GetGroup(ModifierKind.UnlockSniperRifle));
        Assert.Equal(ModifierGroup.Weapon, ModifierCatalog.GetGroup(ModifierKind.UnlockGrenadeLauncher));

        Assert.Equal(ModifierGroup.Flow, ModifierCatalog.GetGroup(ModifierKind.FlowGainRate));
        Assert.Equal(ModifierGroup.Flow, ModifierCatalog.GetGroup(ModifierKind.FlowDecayReduction));
        Assert.Equal(ModifierGroup.Flow, ModifierCatalog.GetGroup(ModifierKind.FlowMaxBonus));

        Assert.Equal(ModifierGroup.Survival, ModifierCatalog.GetGroup(ModifierKind.ShieldRecharge));
        Assert.Equal(ModifierGroup.Survival, ModifierCatalog.GetGroup(ModifierKind.ShieldCapacity));
        Assert.Equal(ModifierGroup.Survival, ModifierCatalog.GetGroup(ModifierKind.HealthRestoreOnWaveClear));
        Assert.Equal(ModifierGroup.Survival, ModifierCatalog.GetGroup(ModifierKind.HealthCapacity));

        Assert.Equal(ModifierGroup.Mobility, ModifierCatalog.GetGroup(ModifierKind.WallKickResetWindow));
        Assert.Equal(ModifierGroup.Mobility, ModifierCatalog.GetGroup(ModifierKind.DoubleJumpHeight));

        Assert.Throws<ArgumentOutOfRangeException>(() => ModifierCatalog.GetGroup((ModifierKind)999));
    }

    [Fact]
    public void MaxFlow_remains_fixed_at_one_regardless_of_modifier_stacks()
    {
        var w = Build(Flat);
        for (var i = 0; i < 3; i++)
        {
            w.ApplyModifier(ModifierKind.FlowGainRate);
            w.ApplyModifier(ModifierKind.FlowDecayReduction);
            w.ApplyModifier(ModifierKind.FlowMaxBonus);
        }

        Assert.Equal(1.0f, w.MaxFlow);
        for (var i = 0; i < 600 && !w.Hunter.IsMaxFlow; i++)
            w.Tick((i / 40) % 2 == 0 ? Right : Left);
        Assert.True(w.Hunter.IsMaxFlow);
        Assert.Equal(1.0f, w.Hunter.Flow, 0.0001f);
    }

    [Fact]
    public void HealthCapacity_increases_max_health_heals_immediately_and_wave_clear_clamps_to_new_max()
    {
        var full = Build(Flat);
        full.ApplyModifier(ModifierKind.HealthCapacity);
        Assert.Equal(109f, full.MaxHealth, 0.01f);
        Assert.Equal(109f, full.Hunter.Health, 0.01f);

        full.ApplyModifier(ModifierKind.HealthCapacity);
        Assert.Equal(118f, full.MaxHealth, 0.01f);
        Assert.Equal(118f, full.Hunter.Health, 0.01f);

        // Damaged hunter gets +9 immediate heal without exceeding new MaxHealth
        var damaged = Build(Flat);
        damaged.DamageHunter(Tuning.MaxShield + 50f);
        Assert.Equal(50f, damaged.Hunter.Health, 0.01f);
        damaged.ApplyModifier(ModifierKind.HealthCapacity);
        Assert.Equal(109f, damaged.MaxHealth, 0.01f);
        Assert.Equal(59f, damaged.Hunter.Health, 0.01f);

        // Wave-clear heal clamps to MaxHealth (109), not base Tuning.MaxHealth (100)
        var waveHeal = Build(Flat);
        waveHeal.ApplyModifier(ModifierKind.HealthCapacity);
        waveHeal.ApplyModifier(ModifierKind.HealthRestoreOnWaveClear);
        waveHeal.DamageHunter(Tuning.MaxShield + 10.5f); // 109 - 10.5 = 98.5
        Assert.Equal(98.5f, waveHeal.Hunter.Health, 0.01f);

        waveHeal.StartWave();
        for (var tick = 0; tick < 3600 && !waveHeal.IsWaveCleared; tick++)
        {
            var input = Idle;
            if (waveHeal.Enemies.Count > 0)
            {
                var target = waveHeal.Enemies[0];
                var dx = target.X - waveHeal.Hunter.X;
                var dy = (target.Y - target.Height / 2f) - (waveHeal.Hunter.Y - Tuning.HunterHeight / 2f);
                var len = MathF.Sqrt(dx * dx + dy * dy);
                if (len > 0.001f)
                {
                    input = new InputSnapshot
                    {
                        MoveX = MathF.Abs(dx) > 40f ? MathF.Sign(dx) : 0f,
                        JumpHeld = target.Y < waveHeal.Hunter.Y - 60f && tick % 20 == 0,
                        AimX = dx / len,
                        AimY = dy / len,
                        Fire = true,
                    };
                }
            }
            waveHeal.Tick(input);
        }

        Assert.True(waveHeal.IsWaveCleared);
        Assert.Equal(98.5f, waveHeal.Hunter.Health, 0.01f);

        waveHeal.Hunter.X = waveHeal.PortalPosition.X;
        waveHeal.Hunter.Y = waveHeal.PortalPosition.Y;
        waveHeal.Tick(Idle);
        Assert.True(waveHeal.IsDraftOpen);

        var nonHealthIndex = waveHeal.DraftChoices
            .Select((choice, index) => (choice, index))
            .First(entry => entry.choice != ModifierKind.HealthRestoreOnWaveClear && entry.choice != ModifierKind.HealthCapacity)
            .index;
        waveHeal.SelectDraftChoice(nonHealthIndex);
        Assert.Equal(107.5f, waveHeal.Hunter.Health, 0.01f);
    }

    [Fact]
    public void Per_weapon_modifiers_affect_only_their_target_weapon()
    {
        static (float Damage, float Speed, int Shots) MeasureWeapon(
            WeaponKind weapon,
            params ModifierKind[] modifiers)
        {
            var w = Build(Flat);
            w.ApplyModifier(ModifierKind.UnlockShotgun);
            w.ApplyModifier(ModifierKind.UnlockSniperRifle);
            w.ApplyModifier(ModifierKind.UnlockGrenadeLauncher);
            foreach (var m in modifiers)
                w.ApplyModifier(m);

            var slot = (int)weapon + 1;
            w.Tick(new InputSnapshot { WeaponSlot = slot });
            Assert.Equal(weapon, w.ActiveWeapon);

            w.Tick(new InputSnapshot { Fire = true, AimX = 1 });
            var proj = w.Projectiles.First(p => p.Active);
            var speed = MathF.Sqrt(proj.VX * proj.VX + proj.VY * proj.VY);
            var damage = proj.Damage;

            var startShots = w.ShotsFired;
            w.Run(320, new InputSnapshot { Fire = true, AimX = 1 });
            var shots = w.ShotsFired - startShots;
            return (damage, speed, shots);
        }

        var baseAssaultRifle = MeasureWeapon(WeaponKind.AssaultRifle);
        var baseShotgun = MeasureWeapon(WeaponKind.Shotgun);
        var baseSniperRifle = MeasureWeapon(WeaponKind.SniperRifle);
        var baseGrenade = MeasureWeapon(WeaponKind.GrenadeLauncher);

        // Boosting AssaultRifle does not affect Shotgun, SniperRifle, or GrenadeLauncher
        var assaultBoostedShotgun = MeasureWeapon(
            WeaponKind.Shotgun,
            ModifierKind.AssaultRifleDamage,
            ModifierKind.AssaultRifleDamage,
            ModifierKind.AssaultRifleFireRate,
            ModifierKind.AssaultRifleFireRate,
            ModifierKind.AssaultRifleProjectileSpeed,
            ModifierKind.AssaultRifleProjectileSpeed);
        Assert.Equal(baseShotgun.Damage, assaultBoostedShotgun.Damage, 0.01f);
        Assert.Equal(baseShotgun.Speed, assaultBoostedShotgun.Speed, 0.01f);
        Assert.Equal(baseShotgun.Shots, assaultBoostedShotgun.Shots);

        var assaultBoostedSniperRifle = MeasureWeapon(
            WeaponKind.SniperRifle,
            ModifierKind.AssaultRifleDamage,
            ModifierKind.AssaultRifleFireRate,
            ModifierKind.AssaultRifleProjectileSpeed);
        Assert.Equal(baseSniperRifle.Damage, assaultBoostedSniperRifle.Damage, 0.01f);
        Assert.Equal(baseSniperRifle.Speed, assaultBoostedSniperRifle.Speed, 0.01f);
        Assert.Equal(baseSniperRifle.Shots, assaultBoostedSniperRifle.Shots);

        var assaultBoostedGrenade = MeasureWeapon(
            WeaponKind.GrenadeLauncher,
            ModifierKind.AssaultRifleDamage,
            ModifierKind.AssaultRifleFireRate,
            ModifierKind.AssaultRifleProjectileSpeed);
        Assert.Equal(baseGrenade.Damage, assaultBoostedGrenade.Damage, 0.01f);
        Assert.Equal(baseGrenade.Speed, assaultBoostedGrenade.Speed, 0.01f);
        Assert.Equal(baseGrenade.Shots, assaultBoostedGrenade.Shots);

        // Boosting Shotgun, SniperRifle, GrenadeLauncher affects each target weapon but not AssaultRifle
        var boostedShotgun = MeasureWeapon(
            WeaponKind.Shotgun,
            ModifierKind.ShotgunDamage,
            ModifierKind.ShotgunFireRate,
            ModifierKind.ShotgunFireRate,
            ModifierKind.ShotgunProjectileSpeed);
        Assert.Equal(baseShotgun.Damage * (1f + Tuning.WeaponDamagePerStack), boostedShotgun.Damage, 0.01f);
        Assert.Equal(baseShotgun.Speed * (1f + Tuning.WeaponProjectileSpeedPerStack), boostedShotgun.Speed, 0.01f);
        Assert.True(boostedShotgun.Shots > baseShotgun.Shots);

        var boostedSniperRifle = MeasureWeapon(
            WeaponKind.SniperRifle,
            ModifierKind.SniperRifleDamage,
            ModifierKind.SniperRifleFireRate,
            ModifierKind.SniperRifleFireRate,
            ModifierKind.SniperRifleProjectileSpeed);
        Assert.Equal(baseSniperRifle.Damage * (1f + Tuning.WeaponDamagePerStack), boostedSniperRifle.Damage, 0.01f);
        Assert.Equal(baseSniperRifle.Speed * (1f + Tuning.WeaponProjectileSpeedPerStack), boostedSniperRifle.Speed, 0.01f);
        Assert.True(boostedSniperRifle.Shots > baseSniperRifle.Shots);

        var boostedGrenade = MeasureWeapon(
            WeaponKind.GrenadeLauncher,
            ModifierKind.GrenadeLauncherDamage,
            ModifierKind.GrenadeLauncherFireRate,
            ModifierKind.GrenadeLauncherFireRate,
            ModifierKind.GrenadeLauncherProjectileSpeed);
        Assert.Equal(baseGrenade.Damage * (1f + Tuning.WeaponDamagePerStack), boostedGrenade.Damage, 0.01f);
        Assert.Equal(baseGrenade.Speed * (1f + Tuning.WeaponProjectileSpeedPerStack), boostedGrenade.Speed, 0.01f);
        Assert.True(boostedGrenade.Shots > baseGrenade.Shots);

        var otherBoostedAssaultRifle = MeasureWeapon(
            WeaponKind.AssaultRifle,
            ModifierKind.ShotgunDamage,
            ModifierKind.ShotgunFireRate,
            ModifierKind.ShotgunProjectileSpeed,
            ModifierKind.SniperRifleDamage,
            ModifierKind.SniperRifleFireRate,
            ModifierKind.SniperRifleProjectileSpeed,
            ModifierKind.GrenadeLauncherDamage,
            ModifierKind.GrenadeLauncherFireRate,
            ModifierKind.GrenadeLauncherProjectileSpeed);
        Assert.Equal(baseAssaultRifle.Damage, otherBoostedAssaultRifle.Damage, 0.01f);
        Assert.Equal(baseAssaultRifle.Speed, otherBoostedAssaultRifle.Speed, 0.01f);
        Assert.Equal(baseAssaultRifle.Shots, otherBoostedAssaultRifle.Shots);
    }

    [Fact]
    public void ModifierCatalog_TryGetUnlockWeapon_maps_unlock_modifiers_from_weapon_specs()
    {
        Assert.True(ModifierCatalog.TryGetUnlockWeapon(ModifierKind.UnlockShotgun, out var shotgun));
        Assert.Equal(WeaponKind.Shotgun, shotgun);
        Assert.True(ModifierCatalog.TryGetUnlockWeapon(ModifierKind.UnlockSniperRifle, out var sniperRifle));
        Assert.Equal(WeaponKind.SniperRifle, sniperRifle);
        Assert.True(ModifierCatalog.TryGetUnlockWeapon(ModifierKind.UnlockGrenadeLauncher, out var grenade));
        Assert.Equal(WeaponKind.GrenadeLauncher, grenade);
        Assert.False(ModifierCatalog.TryGetUnlockWeapon(ModifierKind.AssaultRifleDamage, out _));
        Assert.False(ModifierCatalog.TryGetUnlockWeapon(ModifierKind.FlowGainRate, out _));
    }

    [Fact]
    public void FlowMaxBonus_does_not_apply_below_max_flow()
    {
        var baseW = Build(Flat);
        baseW.FlowFrozen = true;
        Assert.False(baseW.Hunter.IsMaxFlow);
        baseW.Tick(new InputSnapshot { Fire = true, AimX = 1 });
        var baseDamage = baseW.Projectiles.First(p => p.Active).Damage;
        var baseStart = baseW.ShotsFired;
        baseW.Run(Tuning.AssaultRifleFireInterval * 10, new InputSnapshot { Fire = true, AimX = 1 });
        var baseShots = baseW.ShotsFired - baseStart;

        var bonusW = Build(Flat);
        bonusW.ApplyModifier(ModifierKind.FlowMaxBonus);
        bonusW.ApplyModifier(ModifierKind.FlowMaxBonus);
        bonusW.FlowFrozen = true;
        Assert.False(bonusW.Hunter.IsMaxFlow);
        bonusW.Tick(new InputSnapshot { Fire = true, AimX = 1 });
        var bonusDamage = bonusW.Projectiles.First(p => p.Active).Damage;
        var bonusStart = bonusW.ShotsFired;
        bonusW.Run(Tuning.AssaultRifleFireInterval * 10, new InputSnapshot { Fire = true, AimX = 1 });
        var bonusShots = bonusW.ShotsFired - bonusStart;

        Assert.Equal(baseDamage, bonusDamage, 0.001f);
        Assert.Equal(baseShots, bonusShots);
    }

    [Fact]
    public void ModifierCatalog_GetDisplayText_returns_expected_text_for_all_modifiers()
    {
        var expected = new Dictionary<ModifierKind, (string Title, string Description)>
        {
            [ModifierKind.AssaultRifleDamage] = ("ASSAULT DAMAGE", "ASSAULT RIFLE 6% DMG"),
            [ModifierKind.AssaultRifleFireRate] = ("ASSAULT RATE", "ASSAULT RIFLE 6% RATE"),
            [ModifierKind.AssaultRifleProjectileSpeed] = ("ASSAULT VELOCITY", "ASSAULT RIFLE 6% SPD"),
            [ModifierKind.ShotgunDamage] = ("SHOTGUN DAMAGE", "SHOTGUN 6% DMG"),
            [ModifierKind.ShotgunFireRate] = ("SHOTGUN RATE", "SHOTGUN 6% RATE"),
            [ModifierKind.ShotgunProjectileSpeed] = ("SHOTGUN VELOCITY", "SHOTGUN 6% SPD"),
            [ModifierKind.SniperRifleDamage] = ("SNIPER DAMAGE", "SNIPER RIFLE 6% DMG"),
            [ModifierKind.SniperRifleFireRate] = ("SNIPER RATE", "SNIPER RIFLE 6% RATE"),
            [ModifierKind.SniperRifleProjectileSpeed] = ("SNIPER VELOCITY", "SNIPER RIFLE 6% SPD"),
            [ModifierKind.GrenadeLauncherDamage] = ("GRENADE DAMAGE", "LAUNCHER 6% DMG"),
            [ModifierKind.GrenadeLauncherFireRate] = ("GRENADE RATE", "LAUNCHER 6% RATE"),
            [ModifierKind.GrenadeLauncherProjectileSpeed] = ("GRENADE VELOCITY", "LAUNCHER 6% SPD"),
            [ModifierKind.UnlockShotgun] = ("SHOTGUN", "UNLOCK SPREAD WEAPON"),
            [ModifierKind.UnlockGrenadeLauncher] = ("GRENADE LAUNCHER", "UNLOCK WEAPON"),
            [ModifierKind.FlowGainRate] = ("MOMENTUM", "6% FLOW GAIN"),
            [ModifierKind.FlowDecayReduction] = ("INERTIA", "6% LESS DECAY"),
            [ModifierKind.FlowMaxBonus] = ("PEAK SURGE", "MAX FLOW BONUS"),
            [ModifierKind.ShieldRecharge] = ("CAPACITOR", "6% SHIELD REGEN"),
            [ModifierKind.ShieldCapacity] = ("AEGIS CELL", "9 MAX SHIELD"),
            [ModifierKind.HealthRestoreOnWaveClear] = ("NANOREPAIR", "9 HP PER WAVE"),
            [ModifierKind.HealthCapacity] = ("VITALITY CORE", "9 MAX HEALTH"),
            [ModifierKind.WallKickResetWindow] = ("GRIP PADS", "WALL GRACE WINDOW"),
            [ModifierKind.DoubleJumpHeight] = ("JET BOOTS", "6% DOUBLE JUMP"),
            [ModifierKind.UnlockSniperRifle] = ("SNIPER RIFLE", "PIERCING SLUG"),
        };

        Assert.Equal(ModifierCatalog.All.Count, expected.Count);
        foreach (var kind in ModifierCatalog.All)
            Assert.Equal(expected[kind], ModifierCatalog.GetDisplayText(kind));

        Assert.Equal(("MODIFIER", "STACKABLE BONUS"), ModifierCatalog.GetDisplayText((ModifierKind)999));
    }
}
