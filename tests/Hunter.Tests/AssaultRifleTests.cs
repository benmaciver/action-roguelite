using Hunter.Sim;
using static Hunter.Tests.TestRoom;

namespace Hunter.Tests;

public class AssaultRifleTests
{
    static readonly string[] Corridor =
    {
        "....................",
        "....................",
        "#..@...............#",
        "####################",
    };

    static InputSnapshot Shoot(float ax, float ay) => new() { Fire = true, AimX = ax, AimY = ay };
    static int Active(SimulationWorld w) => w.Projectiles.Count(p => p.Active);

    [Fact]
    public void Firing_spawns_a_fast_projectile_at_the_muzzle_travelling_along_the_aim()
    {
        var w = Build(Corridor);
        w.Tick(Shoot(0, -1));
        var p = Assert.Single(w.Projectiles, p => p.Active);
        Assert.Equal(0, p.VX, 0.01);
        Assert.Equal(-Tuning.AssaultRifleSpeed, p.VY, 0.01);
        Assert.True(Tuning.AssaultRifleSpeed >= 1500, "assault rifle projectiles are fast");
        Assert.True(p.Y < w.Hunter.Y - Tuning.HunterHeight / 2, "spawned above the hunter's center, at the muzzle");
        Assert.Equal(w.MuzzleX, p.X, 0.01);
        Assert.Equal(w.MuzzleY, p.Y, 0.01);
    }

    [Fact]
    public void Holding_fire_shoots_rapidly_at_the_fire_interval_and_releasing_stops_it()
    {
        var w = Build(Corridor);
        w.Run(Tuning.AssaultRifleFireInterval * 5, Shoot(1, 0));
        Assert.Equal(5, w.ShotsFired);
        w.Run(30, new InputSnapshot { AimX = 1 });
        Assert.Equal(5, w.ShotsFired);
    }

    [Fact]
    public void Projectile_stops_at_a_solid_tile_and_frees_its_pool_slot()
    {
        var w = Build(Corridor);
        w.Tick(Shoot(1, 0));
        w.Run(60, new InputSnapshot { AimX = 1 });
        Assert.Equal(0, Active(w));
    }

    [Fact]
    public void Projectile_does_not_pass_through_a_solid_wall_even_at_high_speed()
    {
        var w = Build(
            "..........",
            "..@..#....",
            "##########");
        w.Tick(Shoot(1, 0));
        for (var i = 0; i < 20; i++)
        {
            w.Tick(new InputSnapshot { AimX = 1 });
            foreach (var p in w.Projectiles.Where(p => p.Active))
                Assert.True(p.X < 5 * Tuning.TileSize);
        }
        Assert.Equal(0, Active(w));
    }

    [Fact]
    public void Projectile_passes_through_one_way_platforms()
    {
        var w = Build(
            "....................",
            "....................",
            "..=.................",
            "....................",
            "..@.................",
            "####################");
        w.Tick(Shoot(0, -1));
        var seenAbovePlatform = false;
        for (var i = 0; i < 10; i++)
        {
            w.Tick(new InputSnapshot { AimY = -1 });
            if (w.Projectiles.Any(p => p.Active && p.Y < 2 * Tuning.TileSize)) seenAbovePlatform = true;
        }
        Assert.True(seenAbovePlatform);
    }

    [Fact]
    public void Projectile_travelling_along_a_one_way_platform_row_is_not_stopped()
    {
        var w = Build(
            "....................",
            "..@=================",
            "####################");
        // fire from mid-height of the hunter (row 0 / 1 boundary) straight down-right across the platform top
        w.Tick(Shoot(1, 0.2f));
        w.Run(3, new InputSnapshot { AimX = 1, AimY = 0.2f });
        Assert.Equal(1, Active(w));
    }

    [Fact]
    public void Projectiles_are_pooled_and_reused_instead_of_allocated()
    {
        var w = Build(Corridor);
        var before = w.Projectiles.ToArray();
        w.Run(600, Shoot(0, -1)); // 100 shots, each dying on the ceiling
        Assert.Equal(before.Length, w.Projectiles.Count);
        Assert.True(before.SequenceEqual(w.Projectiles));
        Assert.Equal(100, w.ShotsFired);
    }

    [Fact]
    public void Firing_with_an_exhausted_pool_is_dropped_without_growing_the_pool()
    {
        var w = Build(
            "......................................",
            "..@...................................",
            "######################################");
        var size = w.Projectiles.Count;
        w.Run(Tuning.AssaultRifleFireInterval * (size + 20), Shoot(0, 1)); // aimed into the floor: dies immediately
        Assert.Equal(size, w.Projectiles.Count);
    }

    [Fact]
    public void Firing_flashes_the_muzzle_briefly()
    {
        var w = Build(Corridor);
        Assert.Equal(0, w.MuzzleFlashTicks);
        w.Tick(Shoot(1, 0));
        Assert.Equal(-Tuning.ShotRecoil, w.Hunter.VX, 0.01f);
        Assert.True(w.MuzzleFlashTicks > 0);
        w.Run(Tuning.MuzzleFlashTicks, Idle);
        Assert.Equal(0, w.MuzzleFlashTicks);
        w.Tick(Idle);
        Assert.Equal(0, w.MuzzleFlashTicks);
    }

    [Fact]
    public void Projectile_carries_medium_damage()
    {
        var w = Build(Corridor);
        w.Tick(Shoot(1, 0));
        Assert.Equal(Tuning.AssaultRifleDamage, w.Projectiles.Single(p => p.Active).Damage);
    }

    [Fact]
    public void Projectile_remains_active_below_floor_until_passing_map_bottom()
    {
        var w = Build(
            "..........",
            ".@........",
            "##...#####");
        w.Run(15, Idle);
        // Run right over the pit at col 2..4
        w.Run(15, Right);
        w.Tick(Shoot(0, 1));

        var p = Assert.Single(w.Projectiles, proj => proj.Active);
        Assert.True(p.Y > (w.Map.Height - 1) * Tuning.TileSize);

        // Step until projectile passes (Height + 1) * TileSize
        var sawBelowFloorActive = false;
        for (var i = 0; i < 15 && p.Active; i++)
        {
            if (p.Y > (w.Map.Height - 1) * Tuning.TileSize)
                sawBelowFloorActive = true;
            w.Tick(new InputSnapshot { AimY = 1 });
        }

        Assert.True(sawBelowFloorActive);
        Assert.False(p.Active);
    }

    [Fact]
    public void Projectile_stays_active_at_exact_bottom_boundary_and_deactivates_past_it()
    {
        // Height = 10 => bottom = 11 * 60 = 660.
        // Standing on row 2 (Y = 180), Aim(0.6, 0.8) => muzzleY = 147.8, VY = 1920 (32 px/tick).
        // After 16 ticks: Y = 147.8 + 16 * 32 = 659.8 <= 660 (still active); tick 17 crosses past 660.
        var w = Build(
            "....................",
            "....................",
            ".@..................",
            ".#..................",
            "....................",
            "....................",
            "....................",
            "....................",
            "....................",
            "....................");
        w.Run(20, Idle);
        w.Tick(Shoot(0.6f, 0.8f));
        var p = Assert.Single(w.Projectiles, proj => proj.Active);

        w.Run(16, new InputSnapshot { AimX = 0.6f, AimY = 0.8f });
        var bottom = (w.Map.Height + 1) * Tuning.TileSize;
        Assert.InRange(p.Y, bottom - 1f, bottom);
        Assert.True(p.Active);

        w.Tick(new InputSnapshot { AimX = 0.6f, AimY = 0.8f });
        Assert.False(p.Active);
    }

    [Fact]
    public void Projectile_misses_enemy_outside_half_width_and_emits_unit_diagonal_hit_direction()
    {
        var w = Build(Corridor);
        w.Run(20, Idle);
        // Walker at X = hunter.X + 40 (> Width/2=20, < Width*2=80); shooting straight up must miss
        var walker = w.SpawnWalker(w.Hunter.X + 40f, 3 * Tuning.TileSize);
        w.Tick(Shoot(0, -1));
        w.Run(10, new InputSnapshot { AimY = -1 });
        Assert.Equal(walker.MaxHealth, walker.Health);

        // Diagonal shot at a Drone must emit unit-length (dirX, dirY)
        var drone = w.SpawnDrone(w.Hunter.X + 90f, w.Hunter.Y - Tuning.HunterHeight / 2f - 120f + Tuning.DroneHeight / 2f);
        var hits = new List<(float DirX, float DirY)>();
        w.EnemyHit += (_, _, dx, dy) => hits.Add((dx, dy));

        w.Tick(Shoot(0.6f, -0.8f));
        for (var i = 0; i < 15 && hits.Count == 0; i++)
            w.Tick(new InputSnapshot { AimX = 0.6f, AimY = -0.8f });

        Assert.Single(hits);
        Assert.Equal(0.6f, hits[0].DirX, 0.01f);
        Assert.Equal(-0.8f, hits[0].DirY, 0.01f);
        _ = drone;
    }

    [Fact]
    public void Projectile_respects_solid_wall_distance_within_same_tick_for_horizontal_and_vertical_shots()
    {
        // Horizontal: wall at col 4 (X = 240). Hunter at col 1 (X = 90), muzzle at 140 -> hits wall on tick 3 (220 -> 260).
        var hFront = Build(
            "..........",
            "....#.....",
            ".@..#.....",
            "##########");
        hFront.Run(20, Idle);
        var frontWalker = hFront.SpawnWalker(245f, 3 * Tuning.TileSize); // [225..265], front edge 225 < wall 240
        hFront.Tick(Shoot(1, 0));
        hFront.Run(5, new InputSnapshot { AimX = 1 });
        Assert.True(frontWalker.Health < frontWalker.MaxHealth, "enemy in front of wall within same step should be hit");

        var hBehind = Build(
            "..........",
            "....#.....",
            ".@..#.....",
            "##########");
        hBehind.Run(20, Idle);
        var behindWalker = hBehind.SpawnWalker(278f, 3 * Tuning.TileSize); // [258..298], front edge 258 > wall 240
        hBehind.Tick(Shoot(1, 0));
        hBehind.Run(5, new InputSnapshot { AimX = 1 });
        Assert.Equal(behindWalker.MaxHealth, behindWalker.Health);

        // Vertical: wall at row 1 (Y = 60..120). Hunter at col 4 (X = 270, Y = 240, centerY = 200), muzzleY = 150 -> hits wall on tick 1 (150 -> 110).
        var vFront = Build(
            "..........",
            "....#.....",
            "..........",
            "....@.....",
            "##########");
        vFront.Run(20, Idle);
        var frontDrone = vFront.SpawnDrone(vFront.Hunter.X, 148f); // [112..148], bottom 148 > wall 120
        vFront.Tick(Shoot(0, -1));
        vFront.Run(3, new InputSnapshot { AimY = -1 });
        Assert.True(frontDrone.Health < frontDrone.MaxHealth, "enemy in front of ceiling within same step should be hit");

        var vBehind = Build(
            "..........",
            "....#.....",
            "..........",
            "....@.....",
            "##########");
        vBehind.Run(20, Idle);
        var behindDrone = vBehind.SpawnDrone(vBehind.Hunter.X, 114f); // [78..114], bottom 114 < wall 120
        vBehind.Tick(Shoot(0, -1));
        vBehind.Run(3, new InputSnapshot { AimY = -1 });
        Assert.Equal(behindDrone.MaxHealth, behindDrone.Health);
    }

    [Fact]
    public void Projectile_hits_first_enemy_when_two_enemies_share_exact_hit_distance()
    {
        var w = Build(Corridor);
        w.Run(20, Idle);
        var first = w.SpawnWalker(10 * Tuning.TileSize, 3 * Tuning.TileSize);
        var second = w.SpawnWalker(10 * Tuning.TileSize, 3 * Tuning.TileSize);

        w.Tick(Shoot(1, 0));
        w.Run(15, new InputSnapshot { AimX = 1 });

        Assert.True(first.Health < first.MaxHealth);
        Assert.Equal(second.MaxHealth, second.Health);
    }

    [Fact]
    public void Fast_projectile_hitting_solid_wall_does_not_hit_turret_immediately_behind_wall()
    {
        var w = Build(
            "..........",
            "....#.....",
            ".@..#.....",
            "##########");
        w.Run(20, Idle);
        w.Run(2, Right);
        w.Run(10, Idle); // Hunter.X ~ 96.7, muzzleX ~ 146.7
        for (var i = 0; i < 8; i++)
            w.ApplyModifier(ModifierKind.AssaultRifleProjectileSpeed); // 80 px/tick: tick 2 -> ~226.7, tick 3 -> ~306.7 (crosses wall at 240..300)

        var turret = w.SpawnTurret(322f, 3 * Tuning.TileSize); // left edge at 300, right behind wall [240..300]
        w.Tick(Shoot(1, 0));
        w.Run(5, new InputSnapshot { AimX = 1 });

        Assert.Equal(turret.MaxHealth, turret.Health);
    }

    [Fact]
    public void Airborne_firing_applies_ground_recoil_to_vx_and_vy()
    {
        static SimulationWorld JumpAndTick(InputSnapshot nextInput)
        {
            var w = Build(Corridor);
            w.Run(2, Idle);
            w.Tick(Jump);
            w.Tick(nextInput);
            return w;
        }

        var baseline = JumpAndTick(Idle);
        var horiz = JumpAndTick(Shoot(1, 0));
        Assert.Equal(baseline.Hunter.VX - Tuning.ShotRecoil, horiz.Hunter.VX, 0.01f);
        Assert.Equal(baseline.Hunter.VY, horiz.Hunter.VY, 0.01f);

        var vert = JumpAndTick(Shoot(0, 1));
        Assert.Equal(baseline.Hunter.VX, vert.Hunter.VX, 0.01f);
        Assert.Equal(baseline.Hunter.VY - Tuning.ShotRecoil, vert.Hunter.VY, 0.01f);
    }

    [Fact]
    public void Enemy_projectile_pool_exhaustion_drops_extra_shots_without_throwing()
    {
        var w = Build(
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "#..@.........................#",
            "##############################");
        w.Run(10, Idle);

        for (var i = 0; i < Tuning.EnemyProjectilePoolSize + 3; i++)
            w.SpawnTurret(w.Hunter.X + 200f + i * 10f, 5 * Tuning.TileSize);

        w.Run(Tuning.TurretFireInterval / 2 + Tuning.EnemyTelegraphTicks + 5, Idle);

        Assert.Equal(Tuning.EnemyProjectilePoolSize, w.EnemyProjectiles.Count(p => p.Active));
    }

    [Fact]
    public void Shotgun_with_nearly_full_pool_spawns_only_remaining_slots_cleanly()
    {
        var openRow = "." + new string('.', 98) + "#";
        var floorRow = new string('#', 100);
        var spawnRow = "#..@" + new string('.', 95) + "#";
        var w = Build(openRow, openRow, spawnRow, floorRow);
        w.UnlockWeapon(WeaponKind.Shotgun);
        for (var i = 0; i < 80; i++)
            w.ApplyModifier(ModifierKind.AssaultRifleFireRate);

        // Switch to AssaultRifle and fill pool to ProjectilePoolSize - 2
        w.Tick(new InputSnapshot { WeaponSlot = 1, AimX = 1 });
        for (var i = 0; i < Tuning.ProjectilePoolSize - 2; i++)
            w.Tick(Shoot(1, 0));

        Assert.Equal(Tuning.ProjectilePoolSize - 2, Active(w));

        // Switch to Shotgun and fire: only the 2 remaining slots should spawn
        w.Tick(new InputSnapshot { WeaponSlot = 2, Fire = true, AimX = 1 });
        Assert.Equal(Tuning.ProjectilePoolSize, Active(w));
    }

    [Fact]
    public void Enemy_projectile_stops_at_hunter_impact_point_and_solid_wall_hit_point()
    {
        // Hunter impact point
        var w1 = Build(Corridor);
        w1.Run(10, Idle);
        w1.SpawnTurret(w1.Hunter.X + 200f, 3 * Tuning.TileSize);

        Projectile? hitProj = null;
        for (var i = 0; i < 120; i++)
        {
            w1.Tick(Idle);
            hitProj ??= w1.EnemyProjectiles.FirstOrDefault(p => p.Active);
            if (hitProj != null && !hitProj.Active) break;
        }

        Assert.NotNull(hitProj);
        Assert.False(hitProj.Active);
        Assert.True(w1.Hunter.Shield < Tuning.MaxShield);
        Assert.Equal(w1.Hunter.X + Tuning.HunterWidth / 2f, hitProj.X, 0.01f);
        Assert.True(MathF.Abs(hitProj.X - (hitProj.PrevX + hitProj.VX * Tuning.Dt)) > 0.1f);

        // Solid wall hit point (Brutal shot speed > 8 px/tick so SegmentHitsSolid stops before Segment.EndX)
        var wallMap = TileMap.Parse(new[]
        {
            "....................",
            "....................",
            "....................",
            "....................",
            "#..@...............#",
            "####################",
        }, out var wallSpawn);
        var w2 = new SimulationWorld(wallMap, wallSpawn, difficulty: Difficulty.Brutal);
        w2.Run(10, Idle);
        w2.SpawnTurret(w2.Hunter.X + 197.5f, 5 * Tuning.TileSize);

        Projectile? wallProj = null;
        for (var i = 0; i < 160; i++)
        {
            w2.Tick(wallProj != null ? Jump : Idle);
            wallProj ??= w2.EnemyProjectiles.FirstOrDefault(p => p.Active);
            if (wallProj != null && !wallProj.Active) break;
        }

        Assert.NotNull(wallProj);
        Assert.False(wallProj.Active);
        Assert.InRange(wallProj.X, Tuning.TileSize - 8f, Tuning.TileSize);
        Assert.True(MathF.Abs(wallProj.X - (wallProj.PrevX + wallProj.VX * Tuning.Dt)) > 0.1f);
    }

    [Fact]
    public void Enemy_projectile_remains_active_near_top_of_map_above_zero()
    {
        var w = Build(
            "..........",
            "..........",
            "..@.......",
            "..===.....",
            "..........",
            "##########");
        w.Run(10, Idle);
        w.SpawnTurret(w.Hunter.X, 5 * Tuning.TileSize);

        Projectile? proj = null;
        var seenInTopRow = false;
        for (var i = 0; i < 150; i++)
        {
            w.Tick(proj != null ? Right : Idle);
            proj ??= w.EnemyProjectiles.FirstOrDefault(p => p.Active);
            if (proj != null && proj.Active && proj.Y > 0f && proj.Y < Tuning.TileSize)
            {
                seenInTopRow = true;
                break;
            }
        }

        Assert.True(seenInTopRow, "Enemy projectile should remain active while 0 < Y < TileSize");
    }

    [Fact]
    public void Player_projectile_stops_at_solid_hit_point_not_segment_end()
    {
        var w = Build(
            "..........",
            "..@..#....",
            "##########");
        w.Run(10, Idle);
        w.Run(3, Right);
        w.Run(10, Idle);

        w.Tick(Shoot(1, 0));
        var proj = Assert.Single(w.Projectiles, p => p.Active);
        for (var i = 0; i < 10 && proj.Active; i++)
            w.Tick(Idle);

        Assert.False(proj.Active);
        Assert.InRange(proj.X, 5 * Tuning.TileSize, 5 * Tuning.TileSize + 8f);
        Assert.True(proj.X < proj.PrevX + proj.VX * Tuning.Dt - 0.1f);
    }

    [Fact]
    public void Shotgun_pellets_skip_enemy_killed_earlier_in_same_tick()
    {
        var w = Build(Corridor);
        w.Run(10, Idle);
        w.UnlockWeapon(WeaponKind.Shotgun);

        // Walker has 30 HP; each Shotgun pellet deals 7 damage, so pellet 5 kills it and pellet 6 must skip it
        var muzzleX = WeaponSpriteTransform.ComputeForWeapon(
            w.Hunter.X,
            w.Hunter.Y,
            HunterPose.Compute(w.Hunter.Grounded, w.Hunter.VX, w.Hunter.VY, 1f, 0f, 0f),
            WeaponKind.Shotgun,
            HunterSheetMetadata.Default).MuzzleWorldX;
        var walker = w.SpawnWalker(muzzleX + 25f, 3 * Tuning.TileSize);
        var hitCount = 0;
        w.EnemyHit += (_, _, _, _) => hitCount++;

        w.Tick(Shoot(1, 0));
        w.Run(2, Idle);

        Assert.False(walker.Alive);
        Assert.Equal(5, hitCount);
    }

    [Fact]
    public void Diagonal_shot_applies_vertical_knockback_to_drone_but_not_walker()
    {
        // Drone receives vertical knockback on diagonal shot (room tall enough for headroom above Y=0)
        var wDrone = Build(
            "....................",
            "....................",
            "....................",
            "....................",
            "#..@...............#",
            "####################");
        wDrone.Run(10, Idle);
        var drone = wDrone.SpawnDrone(wDrone.Hunter.X + 90f, wDrone.Hunter.Y - Tuning.HunterHeight / 2f - 120f + Tuning.DroneHeight / 2f);

        wDrone.Tick(Shoot(0.6f, -0.8f));
        for (var i = 0; i < 15 && drone.Health == drone.MaxHealth; i++)
            wDrone.Tick(Idle);

        Assert.True(drone.Health < drone.MaxHealth);
        Assert.Equal(-0.8f * Tuning.WalkerHitKnockback + Tuning.DroneAccel * Tuning.Dt, drone.VY, 0.01f);

        // Walker on elevated platform does NOT receive vertical knockback from upward diagonal shot
        var wWalker = Build(
            "....................",
            "....====............",
            "#..@...............#",
            "####################");
        wWalker.Run(10, Idle);
        var walker = wWalker.SpawnWalker(wWalker.Hunter.X + 70f, 1 * Tuning.TileSize);
        wWalker.Run(5, Idle);

        wWalker.Tick(Shoot(0.6f, -0.8f));
        for (var i = 0; i < 15 && walker.Health == walker.MaxHealth; i++)
            wWalker.Tick(Idle);

        Assert.True(walker.Health < walker.MaxHealth);
        Assert.Equal(0f, walker.VY, 0.01f);
    }
}
