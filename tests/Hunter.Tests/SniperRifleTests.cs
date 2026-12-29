using Hunter.Sim;
using static Hunter.Tests.TestRoom;

namespace Hunter.Tests;

public class SniperRifleTests
{
    static readonly string[] Corridor =
    {
        "....................",
        "....................",
        "#..@...............#",
        "####################",
    };

    [Fact]
    public void Applying_UnlockSniperRifle_unlocks_and_equips_sniper_rifle()
    {
        var w = Build(Corridor);
        Assert.False(w.IsWeaponUnlocked(WeaponKind.SniperRifle));
        Assert.Equal(ModifierGroup.Weapon, ModifierCatalog.GetGroup(ModifierKind.UnlockSniperRifle));

        w.ApplyModifier(ModifierKind.UnlockSniperRifle);

        Assert.True(w.IsWeaponUnlocked(WeaponKind.SniperRifle));
        Assert.Equal(WeaponKind.SniperRifle, w.ActiveWeapon);
    }

    static void ClearWaveToOpenDraft(SimulationWorld w)
    {
        for (var k = 0; k < 4; k++)
            w.ApplyModifier(ModifierKind.ShieldCapacity);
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
        if (!w.IsPortalOpen) return;
        for (var tick = 0; tick < 3600 && !w.IsDraftOpen; tick++)
        {
            w.Tick(new InputSnapshot
            {
                MoveX = w.Hunter.X < w.PortalPosition.X ? 1 : -1,
                JumpHeld = tick % 30 < 18,
            });
        }
    }

    [Fact]
    public void Upgrade_draft_offers_UnlockSniperRifle_when_locked_and_excludes_it_once_unlocked()
    {
        var room = RoomGenerator.Generate(seed: 202);

        var sawUnlockOffer = false;
        for (var seed = 1; seed <= 30; seed++)
        {
            var w = new SimulationWorld(room.Map, room.Spawn, seed: seed, portal: room.Portal);
            w.StartWave();
            ClearWaveToOpenDraft(w);
            if (!w.IsDraftOpen) continue;

            var idx = -1;
            for (var i = 0; i < w.DraftChoices.Count; i++)
            {
                if (w.DraftChoices[i] == ModifierKind.UnlockSniperRifle)
                    idx = i;
            }
            if (idx >= 0)
            {
                sawUnlockOffer = true;
                w.SelectDraftChoice(idx);
                Assert.True(w.IsWeaponUnlocked(WeaponKind.SniperRifle));
                Assert.Equal(WeaponKind.SniperRifle, w.ActiveWeapon);
                break;
            }
        }
        Assert.True(sawUnlockOffer, "UnlockSniperRifle should be offered in Upgrade Draft when locked");

        var unlockedDraftsChecked = 0;
        for (var seed = 1; seed <= 30; seed++)
        {
            var w = new SimulationWorld(room.Map, room.Spawn, seed: seed, portal: room.Portal);
            w.UnlockWeapon(WeaponKind.SniperRifle);
            w.StartWave();
            ClearWaveToOpenDraft(w);
            if (!w.IsDraftOpen) continue;
            unlockedDraftsChecked++;
            Assert.DoesNotContain(ModifierKind.UnlockSniperRifle, w.DraftChoices);
        }
        Assert.True(unlockedDraftsChecked >= 20);
    }

    [Fact]
    public void Firing_sniper_rifle_spawns_high_velocity_slug_with_slower_fire_interval()
    {
        var w = Build(Corridor);
        w.UnlockWeapon(WeaponKind.SniperRifle);

        w.Tick(new InputSnapshot { Fire = true, AimX = 1, AimY = 0 });
        var proj = Assert.Single(w.Projectiles, p => p.Active);
        Assert.Equal(WeaponKind.SniperRifle, proj.WeaponKind);
        Assert.True(proj.VX > Tuning.AssaultRifleSpeed, $"SniperRifle speed ({proj.VX}) should exceed Assault Rifle ({Tuning.AssaultRifleSpeed})");
        Assert.Equal(Tuning.SniperRifleDamage, proj.Damage);
        Assert.Equal(1, w.ShotsFired);

        // Holding fire for AssaultRifleFireInterval ticks should NOT fire a second sniper rifle shot yet.
        w.Run(Tuning.AssaultRifleFireInterval, new InputSnapshot { Fire = true, AimX = 1, AimY = 0 });
        Assert.Equal(1, w.ShotsFired);

        // After SniperRifleFireInterval ticks total, the second shot fires.
        w.Run(Tuning.SniperRifleFireInterval - Tuning.AssaultRifleFireInterval, new InputSnapshot { Fire = true, AimX = 1, AimY = 0 });
        Assert.Equal(2, w.ShotsFired);
    }

    [Fact]
    public void SniperRifle_slug_pierces_multiple_enemies_damaging_each_once_and_does_not_stop_on_first_hit()
    {
        var w = Build(
            "....................",
            "....................",
            "#..@...............#",
            "####################");
        w.UnlockWeapon(WeaponKind.SniperRifle);
        var brute1 = w.SpawnBrute(6 * Tuning.TileSize, 3 * Tuning.TileSize);
        var brute2 = w.SpawnBrute(12 * Tuning.TileSize, 3 * Tuning.TileSize);

        w.Tick(new InputSnapshot { Fire = true, AimX = 1, AimY = 0 });
        w.Run(20, new InputSnapshot { AimX = 1, AimY = 0 });

        Assert.Equal(Tuning.BruteHealth - Tuning.SniperRifleDamage, brute1.Health, 0.01f);
        Assert.Equal(Tuning.BruteHealth - Tuning.SniperRifleDamage, brute2.Health, 0.01f);
    }

    [Fact]
    public void SniperRifle_slug_stops_at_solid_wall_and_does_not_hit_enemy_behind_wall()
    {
        var w = Build(
            "....................",
            "........#...........",
            "#..@....#..........#",
            "####################");
        w.UnlockWeapon(WeaponKind.SniperRifle);
        var frontBrute = w.SpawnBrute(6 * Tuning.TileSize, 3 * Tuning.TileSize);
        var behindBrute = w.SpawnBrute(12 * Tuning.TileSize, 3 * Tuning.TileSize);

        w.Tick(new InputSnapshot { Fire = true, AimX = 1, AimY = 0 });
        w.Run(20, new InputSnapshot { AimX = 1, AimY = 0 });

        Assert.Equal(Tuning.BruteHealth - Tuning.SniperRifleDamage, frontBrute.Health, 0.01f);
        Assert.Equal(Tuning.BruteHealth, behindBrute.Health, 0.01f);
        Assert.Equal(0, w.Projectiles.Count(p => p.Active));
    }

    [Fact]
    public void SniperRifle_slug_hits_multiple_enemies_in_nearest_first_order()
    {
        var w = Build(Corridor);
        w.UnlockWeapon(WeaponKind.SniperRifle);

        // Spawn far enemy first, near enemy second, both within a single 70px SniperRifle tick step from muzzle
        var muzzleX = WeaponSpriteTransform.ComputeForWeapon(
            w.Hunter.X,
            w.Hunter.Y,
            HunterPose.Compute(w.Hunter.Grounded, w.Hunter.VX, w.Hunter.VY, 1f, 0f, 0f),
            WeaponKind.SniperRifle,
            HunterSheetMetadata.Default).MuzzleWorldX;
        var farWalker = w.SpawnWalker(muzzleX + 55f, 3 * Tuning.TileSize);
        var nearWalker = w.SpawnWalker(muzzleX + 10f, 3 * Tuning.TileSize);

        var killedXs = new List<float>();
        w.EnemyKilled += (x, _, _, _) => killedXs.Add(x);

        w.Tick(new InputSnapshot { Fire = true, AimX = 1, AimY = 0 });
        w.Tick(Idle);

        Assert.Equal(2, killedXs.Count);
        Assert.Equal(nearWalker.X, killedXs[0], 0.01f);
        Assert.Equal(farWalker.X, killedXs[1], 0.01f);
    }

    [Fact]
    public void SniperRifle_slug_crossing_enemy_over_multiple_ticks_damages_enemy_only_once()
    {
        var w = Build(Corridor);
        w.UnlockWeapon(WeaponKind.SniperRifle);

        // SniperRifle moves 70 px/tick; place Brute so tick 3 ends inside its hitbox and tick 4 exits it
        var muzzleX = WeaponSpriteTransform.ComputeForWeapon(
            w.Hunter.X,
            w.Hunter.Y,
            HunterPose.Compute(w.Hunter.Grounded, w.Hunter.VX, w.Hunter.VY, 1f, 0f, 0f),
            WeaponKind.SniperRifle,
            HunterSheetMetadata.Default).MuzzleWorldX;
        var brute = w.SpawnBrute(muzzleX + 220f, 3 * Tuning.TileSize);

        var hitCount = 0;
        w.EnemyHit += (_, _, _, _) => hitCount++;

        w.Tick(new InputSnapshot { Fire = true, AimX = 1, AimY = 0 });
        w.Run(10, Idle);

        Assert.Equal(1, hitCount);
        Assert.Equal(Tuning.BruteHealth - Tuning.SniperRifleDamage, brute.Health, 0.01f);
    }
}
