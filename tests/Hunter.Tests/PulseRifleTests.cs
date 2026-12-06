using Hunter.Sim;
using static Hunter.Tests.TestRoom;

namespace Hunter.Tests;

public class PulseRifleTests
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
        Assert.Equal(-Tuning.PulseSpeed, p.VY, 0.01);
        Assert.True(Tuning.PulseSpeed >= 1500, "pulse projectiles are fast");
        Assert.True(p.Y < w.Hunter.Y - Tuning.HunterHeight / 2, "spawned above the hunter's center, at the muzzle");
        Assert.Equal(w.Hunter.X, p.X, 0.01);
    }

    [Fact]
    public void Holding_fire_shoots_rapidly_at_the_fire_interval_and_releasing_stops_it()
    {
        var w = Build(Corridor);
        w.Run(Tuning.PulseFireInterval * 5, Shoot(1, 0));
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
        w.Run(Tuning.PulseFireInterval * (size + 20), Shoot(0, 1)); // aimed into the floor: dies immediately
        Assert.Equal(size, w.Projectiles.Count);
    }

    [Fact]
    public void Firing_flashes_the_muzzle_briefly()
    {
        var w = Build(Corridor);
        Assert.Equal(0, w.MuzzleFlashTicks);
        w.Tick(Shoot(1, 0));
        Assert.Equal(-Tuning.GroundRecoil, w.Hunter.VX, 0.01f);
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
        Assert.Equal(Tuning.PulseDamage, w.Projectiles.Single(p => p.Active).Damage);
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
        // Standing on row 2 (Y = 180, centerY = 140), Aim(0.6, 0.8) => muzzleY = 180, VY = 1920 (32 px/tick).
        // After 15 ticks: Y = 180 + 15 * 32 = 660 == bottom.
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

        w.Run(15, new InputSnapshot { AimX = 0.6f, AimY = 0.8f });
        Assert.Equal((w.Map.Height + 1) * Tuning.TileSize, p.Y, 0.01f);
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
        for (var i = 0; i < 4; i++)
            w.ApplyModifier(ModifierKind.WeaponProjectileSpeed); // 80 px/tick: tick 2 -> ~226.7, tick 3 -> ~306.7 (crosses wall at 240..300)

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
        Assert.Equal(baseline.Hunter.VX - Tuning.GroundRecoil, horiz.Hunter.VX, 0.01f);
        Assert.Equal(baseline.Hunter.VY, horiz.Hunter.VY, 0.01f);

        var vert = JumpAndTick(Shoot(0, 1));
        Assert.Equal(baseline.Hunter.VX, vert.Hunter.VX, 0.01f);
        Assert.Equal(baseline.Hunter.VY - Tuning.GroundRecoil, vert.Hunter.VY, 0.01f);
    }
}
