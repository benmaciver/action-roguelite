using Hunter.Sim;
using static Hunter.Tests.TestRoom;

namespace Hunter.Tests;

public class WalkerTests
{
    static readonly string[] Arena =
    {
        "........................",
        "........................",
        "..@.....................",
        "########################",
    };

    [Fact]
    public void Walker_chases_the_hunter_on_the_ground()
    {
        var w = Build(Arena);
        w.Run(20, Idle); // let hunter land
        var walker = w.SpawnWalker(18 * Tuning.TileSize, 3 * Tuning.TileSize);
        var startX = walker.X;

        w.Run(30, Idle);

        Assert.True(walker.Grounded);
        Assert.True(walker.X < startX, "walker should move left toward the hunter");
        Assert.Equal(3 * Tuning.TileSize, walker.Y, 0.01);
    }

    [Fact]
    public void Walker_damages_hunter_on_contact_and_respects_invulnerability()
    {
        var w = Build(Arena);
        w.Run(20, Idle);
        w.SpawnWalker(w.Hunter.X + Tuning.TileSize, 3 * Tuning.TileSize);

        w.Run(30, Idle);

        Assert.Equal(Tuning.MaxShield - Tuning.WalkerContactDamage, w.Hunter.Shield, 0.001);
        Assert.True(w.Hunter.Invulnerable);
    }

    [Fact]
    public void Walker_takes_damage_from_shots_and_dies_at_zero_health()
    {
        var w = Build(Arena);
        w.Run(20, Idle);
        var walker = w.SpawnWalker(12 * Tuning.TileSize, 3 * Tuning.TileSize);
        var shootRight = new InputSnapshot { Fire = true, AimX = 1, AimY = 0 };

        // Fire one shot and wait for it to hit
        w.Tick(shootRight);
        w.Run(15, new InputSnapshot { AimX = 1 });

        Assert.Equal(Tuning.WalkerHealth - Tuning.PulseDamage, walker.Health, 0.001);
        Assert.True(walker.Alive);
        Assert.Single(w.Enemies);
        Assert.Equal(0, w.Projectiles.Count(p => p.Active));

        // Keep firing until the walker dies
        w.Run(Tuning.PulseFireInterval * 3 + 20, shootRight);

        Assert.False(walker.Alive);
        Assert.Empty(w.Enemies);
    }

    [Fact]
    public void Shots_apply_knockback_and_emit_hit_and_kill_events()
    {
        var w = Build(Arena);
        w.Run(20, Idle);
        var walker = w.SpawnWalker(12 * Tuning.TileSize, 3 * Tuning.TileSize);
        var hits = new List<(float X, float Y, float DirX, float DirY)>();
        var kills = new List<(float X, float Y, float DirX, float DirY)>();
        w.EnemyHit += (x, y, dx, dy) => hits.Add((x, y, dx, dy));
        w.EnemyKilled += (x, y, dx, dy) => kills.Add((x, y, dx, dy));

        var shootRight = new InputSnapshot { Fire = true, AimX = 1, AimY = 0 };
        w.Tick(shootRight);
        // Step until the first shot hits
        for (var i = 0; i < 20 && hits.Count == 0; i++)
            w.Tick(new InputSnapshot { AimX = 1 });

        Assert.Single(hits);
        Assert.Empty(kills);
        Assert.True(hits[0].DirX > 0.9f);
        Assert.True(walker.VX > 0, "hit should knock the walker right (away from shot)");
        Assert.True(walker.HitFlashTicks > 0);

        // Finish killing the walker
        w.Run(Tuning.PulseFireInterval * 3 + 20, shootRight);

        Assert.Equal(3, hits.Count);
        Assert.Single(kills);
        Assert.True(kills[0].DirX > 0.9f);
    }

    [Fact]
    public void Solid_wall_blocks_shots_from_hitting_a_walker_behind_it()
    {
        var w = Build(
            "................",
            "................",
            "..@....#........",
            "################");
        w.Run(20, Idle);
        var walker = w.SpawnWalker(12 * Tuning.TileSize, 3 * Tuning.TileSize);

        w.Run(Tuning.PulseFireInterval * 3, new InputSnapshot { Fire = true, AimX = 1, AimY = 0 });

        Assert.Equal(Tuning.WalkerHealth, walker.Health);
    }

    [Fact]
    public void Walker_falling_into_a_pit_is_removed()
    {
        var w = Build(
            "................",
            "................",
            "..@.............",
            "#####.....######");
        w.Run(20, Idle);
        w.SpawnWalker(12 * Tuning.TileSize, 3 * Tuning.TileSize);

        w.Run(180, Idle);

        Assert.Empty(w.Enemies);
    }

    [Fact]
    public void Walker_remains_active_while_falling_above_bottom_and_is_removed_immediately_past_bottom()
    {
        var w = Build(
            "................",
            "................",
            "..@.............",
            "#####.....######");
        w.Run(20, Idle);
        var walker = w.SpawnWalker(7.5f * Tuning.TileSize, 3 * Tuning.TileSize);

        var sawBelowFloor = false;
        var removedOnDeathTick = false;
        for (var i = 0; i < 120; i++)
        {
            w.Tick(Idle);
            if (walker.Alive)
            {
                if (walker.Y > (w.Map.Height - 1) * Tuning.TileSize)
                    sawBelowFloor = true;
                Assert.Single(w.Enemies);
            }
            else
            {
                Assert.Empty(w.Enemies);
                removedOnDeathTick = true;
                break;
            }
        }

        Assert.True(sawBelowFloor, "walker should remain alive while falling between floor and map bottom");
        Assert.True(removedOnDeathTick, "walker should be removed on the exact tick it crosses map bottom");
    }

    [Fact]
    public void Walker_does_not_accelerate_when_within_four_pixels_horizontally()
    {
        var w = Build(Arena);
        w.Run(20, Idle);
        var walker = w.SpawnWalker(w.Hunter.X - 4f, 3 * Tuning.TileSize);

        w.Tick(Idle);

        Assert.Equal(0f, walker.VX);
    }
}
