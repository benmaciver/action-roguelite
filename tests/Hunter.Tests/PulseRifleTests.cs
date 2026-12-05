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
        Assert.True(w.MuzzleFlashTicks > 0);
        w.Run(Tuning.MuzzleFlashTicks, Idle);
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
}
