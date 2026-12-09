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
        Assert.Equal(0, walker.HitFlashTicks);
        w.Tick(Idle);
        Assert.Equal(0, walker.HitFlashTicks);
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
        Assert.Equal(walker.Y - walker.Height / 2f, kills[0].Y, 0.01f);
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
        w.SpawnWalker(7.5f * Tuning.TileSize, 3 * Tuning.TileSize);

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

    [Fact]
    public void Walker_falls_with_gravity_and_approaches_wall_up_to_half_width()
    {
        var w = Build(
            "................",
            "..@.............",
            "#####.#.........",
            "#####.#.........",
            "#####.##########");
        w.Run(20, Idle);
        // Wall at col 6 spans [360, 420]. Spawn walker at X = 420 + 35 = 455 (gap = 35px > Width/2=20, < Width*2=80)
        // and airborne at Y = 2 * TileSize so it falls with gravity on tick 1.
        var startX = 7 * Tuning.TileSize + 35f;
        var walker = w.SpawnWalker(startX, 2 * Tuning.TileSize);

        w.Tick(Idle);

        Assert.Equal(Tuning.Gravity * Tuning.Dt, walker.VY, 0.01f);
        w.Run(15, Idle);
        Assert.True(walker.X < startX, "walker should approach wall within Width*2f");
    }

    [Fact]
    public void Walker_remains_alive_at_exact_bottom_boundary_and_dies_past_it()
    {
        // Height = 8 => bottom = 9 * 60 = 540. Falling from Y = 120 hits Y == 540.0f at tick 35.
        var w = Build(
            "..........",
            "..@.......",
            "###.......",
            "..........",
            "..........",
            "..........",
            "..........",
            "..........");
        w.Run(20, Idle);
        var walker = w.SpawnWalker(6 * Tuning.TileSize, 2 * Tuning.TileSize);

        w.Run(35, Idle);
        Assert.Equal((w.Map.Height + 1) * Tuning.TileSize, walker.Y);
        Assert.True(walker.Alive);
        Assert.Single(w.Enemies);

        w.Tick(Idle);
        Assert.False(walker.Alive);
        Assert.Empty(w.Enemies);
    }

    [Fact]
    public void Walker_stops_at_lethal_cliff_edge()
    {
        var w = Build(
            "................",
            "................",
            "..@.............",
            "..........######");
        w.Run(20, Idle);
        var walker = w.SpawnWalker(12 * Tuning.TileSize, 3 * Tuning.TileSize);

        w.Run(180, Idle);

        Assert.True(walker.Alive);
        Assert.True(walker.Grounded);
        Assert.True(walker.X >= 10 * Tuning.TileSize, $"walker should stop at cliff edge (col 10 = {10 * Tuning.TileSize}), got X={walker.X}");
        Assert.Equal(3 * Tuning.TileSize, walker.Y, 0.01);
    }

    [Fact]
    public void Walker_steps_off_safe_ledge_with_floor_below()
    {
        var w = Build(
            "................",
            "................",
            "..........######",
            "................",
            "..@.............",
            "#####=====######");
        w.Run(20, Idle);
        var walker = w.SpawnWalker(12 * Tuning.TileSize, 2 * Tuning.TileSize);

        w.Run(180, Idle);

        Assert.True(walker.Alive);
        Assert.True(walker.Grounded);
        Assert.True(walker.X < 10 * Tuning.TileSize, $"walker should step off safe ledge onto one-way/solid floor below, got X={walker.X}");
        Assert.Equal(5 * Tuning.TileSize, walker.Y, 0.01);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Walker_jumps_over_one_and_two_tile_obstacles_with_headroom(int obstacleTiles)
    {
        var row3 = obstacleTiles == 2 ? "........#......." : "................";
        var w = Build(
            "................",
            "................",
            "................",
            row3,
            "..@.....#.......",
            "################");
        w.Run(20, Idle);
        var walker = w.SpawnWalker(12 * Tuning.TileSize, 5 * Tuning.TileSize);

        w.Run(180, Idle);

        Assert.True(walker.X < 8 * Tuning.TileSize, $"walker should jump over {obstacleTiles}-tile obstacle at col 8, got X={walker.X}");
    }

    [Fact]
    public void Walker_does_not_jump_against_wall_taller_than_two_tiles()
    {
        var w = Build(
            "................",
            "................",
            "........#.......",
            "........#.......",
            "..@.....#.......",
            "################");
        w.Run(20, Idle);
        var walker = w.SpawnWalker(10 * Tuning.TileSize, 5 * Tuning.TileSize);

        for (var i = 0; i < 120; i++)
        {
            w.Tick(Idle);
            Assert.Equal(0f, walker.VY);
            Assert.True(walker.Grounded);
        }
        Assert.True(walker.X > 9 * Tuning.TileSize);
    }

    [Fact]
    public void Walker_does_not_jump_against_obstacle_without_headroom()
    {
        var w = Build(
            "................",
            "................",
            ".......###......",
            "................",
            "..@.....#.......",
            "################");
        w.Run(20, Idle);
        var walker = w.SpawnWalker(10 * Tuning.TileSize, 5 * Tuning.TileSize);

        for (var i = 0; i < 120; i++)
        {
            w.Tick(Idle);
            Assert.Equal(0f, walker.VY);
            Assert.True(walker.Grounded);
        }
        Assert.True(walker.X > 9 * Tuning.TileSize);
    }

    [Fact]
    public void Walker_accelerates_while_airborne_over_a_gap()
    {
        var w = Build(
            "................",
            "................",
            "..@.............",
            "#####.....######");
        w.Run(20, Idle);
        var walker = w.SpawnWalker(7.5f * Tuning.TileSize, 2 * Tuning.TileSize);

        w.Tick(Idle);

        Assert.False(walker.Grounded);
        Assert.True(walker.VX < 0f, $"airborne walker over gap should still accelerate toward hunter, got VX={walker.VX}");
    }

    [Fact]
    public void Walker_approaching_lethal_cliff_at_full_speed_zeroes_velocity_immediately_and_stops_at_edge()
    {
        var w = Build(
            "................",
            "................",
            "..@.............",
            "..........######");
        w.Run(20, Idle);
        var walker = w.SpawnWalker(12 * Tuning.TileSize, 3 * Tuning.TileSize);

        var reachedFullSpeed = false;
        var zeroedImmediately = false;
        for (var i = 0; i < 180; i++)
        {
            var prevVx = walker.VX;
            w.Tick(Idle);
            if (walker.VX == -Tuning.WalkerSpeed)
                reachedFullSpeed = true;
            else if (reachedFullSpeed && prevVx == -Tuning.WalkerSpeed)
            {
                Assert.Equal(0f, walker.VX);
                zeroedImmediately = true;
                break;
            }
        }

        Assert.True(reachedFullSpeed, "walker should reach full speed before the cliff");
        Assert.True(zeroedImmediately, "walker should zero VX immediately on the tick it detects the lethal drop");
        Assert.True(walker.X >= 10 * Tuning.TileSize + Tuning.WalkerWidth / 2f,
            $"walker leading edge should stop before cliff (X >= {10 * Tuning.TileSize + Tuning.WalkerWidth / 2f}), got X={walker.X}");
        Assert.True(walker.X <= 10 * Tuning.TileSize + Tuning.WalkerWidth,
            $"walker should approach within halfW + stepPx of cliff, got X={walker.X}");
    }

    [Fact]
    public void Airborne_walker_hitting_obstacle_does_not_jump_mid_air()
    {
        var w = Build(
            "................",
            "................",
            "..@.....#.......",
            "################");
        w.Run(20, Idle);
        // Spawn airborne 2px right of col 8 obstacle, near top of row 2 so it hits wall while airborne
        var walker = w.SpawnWalker(9 * Tuning.TileSize + Tuning.WalkerWidth / 2f + 2f, 2.05f * Tuning.TileSize);

        var hitWallAirborne = false;
        for (var i = 0; i < 5; i++)
        {
            w.Tick(Idle);
            Assert.False(walker.Grounded);
            Assert.True(walker.VY > 0f, $"airborne walker must not jump mid-air, got VY={walker.VY}");
            if (walker.VX == 0f)
                hitWallAirborne = true;
        }

        Assert.True(hitWallAirborne, "airborne walker should have collided horizontally with the obstacle before landing");
    }

    [Fact]
    public void Grounded_walker_with_zero_velocity_against_obstacle_does_not_jump()
    {
        var w = Build(
            "................",
            "................",
            "......#........@",
            "################");
        w.Run(1, Idle); // ground hunter so GroundAccel applies from tick 1
        w.Run(50, Left);
        // Hunter is at X=455 moving left at -600; on tick 1 UpdateHunter moves it to 445 (dx = +5 > 4)
        var walker = w.SpawnWalker(7 * Tuning.TileSize + Tuning.WalkerWidth / 2f, 3 * Tuning.TileSize);

        // Tick 1: hunter is slightly right of walker (dx > 4), so walker accelerates right (+30)
        w.Tick(Left);
        Assert.True(walker.VX > 0f);
        Assert.Equal(0f, walker.VY);

        // Tick 2: hunter is now left of walker (dir = -1), so Approach(+30, -240, 30) yields VX == 0
        w.Tick(Left);
        Assert.Equal(0f, walker.VX);
        Assert.Equal(0f, walker.VY);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Walker_jumps_obstacles_above_multi_row_solid_floor(int obstacleTiles)
    {
        var row3 = obstacleTiles == 2 ? "........#......." : "................";
        var w = Build(
            "................",
            "................",
            "................",
            row3,
            "..@.....#.......",
            "################",
            "################");
        w.Run(20, Idle);
        var walker = w.SpawnWalker(10 * Tuning.TileSize, 5 * Tuning.TileSize);

        var sawJump = false;
        for (var i = 0; i < 180; i++)
        {
            w.Tick(Idle);
            if (walker.VY < 0f) sawJump = true;
        }

        Assert.True(sawJump, $"walker should jump over {obstacleTiles}-tile obstacle above thick floor");
        Assert.True(walker.X < 8 * Tuning.TileSize);
    }

    [Fact]
    public void Brute_with_exact_tile_multiple_height_jumps_with_exact_headroom()
    {
        var w = Build(
            "................",
            "################",
            "................",
            "................",
            "..@.....#.......",
            "################");
        w.Run(20, Idle);
        var brute = w.SpawnBrute(10 * Tuning.TileSize, 5 * Tuning.TileSize);
        brute.Height = 2 * Tuning.TileSize;

        var sawJump = false;
        for (var i = 0; i < 180; i++)
        {
            w.Tick(Idle);
            if (brute.VY < 0f)
            {
                sawJump = true;
                break;
            }
        }

        Assert.True(sawJump, "brute with height = 2 * TileSize should jump when 2 rows of headroom are clear");
    }

    [Fact]
    public void Walker_does_not_jump_when_ceiling_blocks_current_column_only_moving_right()
    {
        var w = Build(
            "................",
            "................",
            ".........#......",
            "..........#.....",
            "..........#....@",
            "################");
        w.Run(20, Idle);
        var walker = w.SpawnWalker(7.5f * Tuning.TileSize, 5 * Tuning.TileSize);

        for (var i = 0; i < 120; i++)
        {
            w.Tick(Idle);
            Assert.Equal(0f, walker.VY);
            Assert.True(walker.Grounded);
        }
        Assert.True(walker.X < 10 * Tuning.TileSize);
    }

    [Fact]
    public void Walker_does_not_jump_when_ceiling_blocks_current_column_only_moving_left()
    {
        var w = Build(
            "................",
            "................",
            ".........#......",
            "........#.......",
            "..@.....#.......",
            "################");
        w.Run(20, Idle);
        var walker = w.SpawnWalker(12 * Tuning.TileSize, 5 * Tuning.TileSize);

        for (var i = 0; i < 120; i++)
        {
            w.Tick(Idle);
            Assert.Equal(0f, walker.VY);
            Assert.True(walker.Grounded);
        }
        Assert.True(walker.X > 9 * Tuning.TileSize);
    }

    [Fact]
    public void Obstacle_jump_ignores_solid_tile_behind_tile_aligned_left_edge()
    {
        var w = Build(
            "................",
            "................",
            "........#.......",
            "................",
            "..........#....@",
            "################");
        w.Run(20, Idle);
        var walker = w.SpawnWalker(9.5f * Tuning.TileSize - 2f, 5 * Tuning.TileSize);
        walker.Width = Tuning.TileSize;

        var sawJump = false;
        for (var i = 0; i < 60; i++)
        {
            w.Tick(Idle);
            if (walker.VY < 0f)
            {
                sawJump = true;
                break;
            }
        }

        Assert.True(sawJump, "walker with left edge aligned to col 9 boundary should not be blocked by col 8");
    }

    [Fact]
    public void Obstacle_jump_ignores_solid_tile_behind_tile_aligned_right_edge()
    {
        var w = Build(
            "................",
            "................",
            "..........#.....",
            "................",
            "..@.....#.......",
            "################");
        w.Run(20, Idle);
        var walker = w.SpawnWalker(9.5f * Tuning.TileSize + 2f, 5 * Tuning.TileSize);
        walker.Width = Tuning.TileSize;

        var sawJump = false;
        for (var i = 0; i < 60; i++)
        {
            w.Tick(Idle);
            if (walker.VY < 0f)
            {
                sawJump = true;
                break;
            }
        }

        Assert.True(sawJump, "walker with right edge aligned to col 10 boundary should not be blocked by col 10");
    }

    [Fact]
    public void Walker_jump_reaches_expected_height()
    {
        var w = Build(
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "..@.....#.......",
            "################");
        w.Run(20, Idle);
        var floorY = 11f * Tuning.TileSize;
        var walker = w.SpawnWalker(10 * Tuning.TileSize, floorY);

        var minY = floorY;
        for (var i = 0; i < 120; i++)
        {
            w.Tick(Idle);
            if (walker.Y < minY) minY = walker.Y;
        }

        var jumpHeight = floorY - minY;
        Assert.InRange(jumpHeight, 70f, 100f);
    }

    [Fact]
    public void Walker_jumps_onto_floating_solid_platform_blocking_head()
    {
        var w = Build(
            "................",
            "................",
            "......@.........",
            ".....####.......",
            "................",
            "################");
        w.Run(20, Idle);
        var floorY = 5f * Tuning.TileSize;
        var walker = w.SpawnWalker(11 * Tuning.TileSize, floorY);

        var landedOnPlatform = false;
        for (var i = 0; i < 180; i++)
        {
            w.Tick(Idle);
            if (walker.Grounded && walker.Y <= 3f * Tuning.TileSize + 0.01f)
            {
                landedOnPlatform = true;
                break;
            }
        }

        Assert.True(landedOnPlatform, $"walker should jump onto floating solid platform; ended at ({walker.X}, {walker.Y}), grounded={walker.Grounded}");
    }

    [Fact]
    public void Walker_jumps_across_short_floor_gap_toward_hunter()
    {
        var w = Build(
            "................",
            "................",
            "................",
            "................",
            "..@.............",
            "######..########");
        w.Run(20, Idle);
        var floorY = 5f * Tuning.TileSize;
        var walker = w.SpawnWalker(11 * Tuning.TileSize, floorY);

        w.Run(120, Idle);

        Assert.True(walker.Alive);
        Assert.True(walker.X < 6f * Tuning.TileSize, $"walker should jump across the 2-tile gap; ended at X={walker.X}");
    }

    [Fact]
    public void Walker_jumps_across_five_tile_floor_gap_toward_hunter()
    {
        var w = Build(
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "..@.............",
            "#####.....######");
        w.Run(20, Idle);
        var floorY = 11f * Tuning.TileSize;
        var walker = w.SpawnWalker(12 * Tuning.TileSize, floorY);

        w.Run(180, Idle);

        Assert.True(walker.Alive);
        Assert.True(walker.X < 5f * Tuning.TileSize, $"walker should jump across 5-tile gap; ended at X={walker.X}");
    }

    [Fact]
    public void Brute_jumps_across_one_tile_and_two_tile_gaps()
    {
        var wShort = Build(
            "................",
            "................",
            "................",
            "................",
            "..@.............",
            "######.#########");
        wShort.Run(20, Idle);
        var floorY = 5f * Tuning.TileSize;
        var bruteShort = wShort.SpawnBrute(10 * Tuning.TileSize, floorY);

        wShort.Run(180, Idle);

        Assert.True(bruteShort.Alive);
        Assert.True(bruteShort.X < 6f * Tuning.TileSize, $"brute should jump across 1-tile gap; ended at X={bruteShort.X}");

        var wWide = Build(
            "................",
            "................",
            "................",
            "................",
            "..@.............",
            "######..########");
        wWide.Run(20, Idle);
        var bruteWide = wWide.SpawnBrute(10 * Tuning.TileSize, floorY);

        wWide.Run(180, Idle);

        Assert.True(bruteWide.Alive);
        Assert.True(bruteWide.X < 6f * Tuning.TileSize, $"brute should jump across 2-tile gap; ended at X={bruteWide.X}");
    }

    [Fact]
    public void Walker_jumps_multiple_wide_gaps_one_at_a_time_from_each_edge()
    {
        var w = Build(
            "............................",
            "............................",
            "............................",
            "............................",
            "............................",
            "............................",
            "............................",
            "............................",
            "............................",
            "............................",
            "..@.........................",
            "#####.....######.....#######");
        w.Run(20, Idle);
        var floorY = 11f * Tuning.TileSize;
        var walker = w.SpawnWalker(24 * Tuning.TileSize, floorY);

        var landedOnMiddleIsland = false;
        for (var i = 0; i < 360; i++)
        {
            w.Tick(Idle);
            if (walker.Grounded && walker.X >= 10f * Tuning.TileSize && walker.X <= 16f * Tuning.TileSize)
                landedOnMiddleIsland = true;
        }

        Assert.True(walker.Alive, $"walker died at ({walker.X}, {walker.Y}), landedMiddle={landedOnMiddleIsland}");
        Assert.True(landedOnMiddleIsland, "walker should land on middle island instead of skipping both gaps");
        Assert.True(walker.X < 5f * Tuning.TileSize, $"walker should cross both gaps to reach hunter, got X={walker.X}");
    }

    [Fact]
    public void Ground_enemies_ascend_air_platform_staircase_one_level_at_a_time()
    {
        var w = Build(
            "........................",
            ".............@..........",
            "............====........",
            "........................",
            "........====............",
            "........................",
            "....====................",
            "........................",
            "########################");
        w.Run(20, Idle);
        var walker = w.SpawnWalker(20 * Tuning.TileSize, 8 * Tuning.TileSize);

        var hitLevel1 = false;
        var hitLevel2 = false;
        var hitLevel3 = false;
        for (var i = 0; i < 420; i++)
        {
            w.Tick(Idle);
            if (walker.Grounded)
            {
                if (MathF.Abs(walker.Y - 6 * Tuning.TileSize) < 1f) hitLevel1 = true;
                if (MathF.Abs(walker.Y - 4 * Tuning.TileSize) < 1f) hitLevel2 = true;
                if (MathF.Abs(walker.Y - 2 * Tuning.TileSize) < 1f) hitLevel3 = true;
            }
        }

        Assert.True(hitLevel1, "walker should land on level 1 Air Platform first");
        Assert.True(hitLevel2, "walker should land on level 2 Air Platform second");
        Assert.True(hitLevel3, "walker should reach level 3 Air Platform where Hunter stands");
    }

    [Fact]
    public void Walker_ascends_onto_solid_platform_two_tiles_above_floor()
    {
        var w = Build(
            "................",
            ".......@........",
            "......====......",
            "................",
            "................",
            "................",
            "......####......",
            "................",
            "################");
        w.Run(20, Idle);
        var walker = w.SpawnWalker(2 * Tuning.TileSize, 8 * Tuning.TileSize);

        w.Run(240, Idle);

        Assert.True(walker.Alive);
        Assert.True(walker.X >= 6 * Tuning.TileSize && walker.X <= 10 * Tuning.TileSize && walker.Y <= 6 * Tuning.TileSize + 1f,
            $"walker should ascend onto solid platform, got ({walker.X}, {walker.Y})");
    }

    [Fact]
    public void Walker_reaches_hunter_under_full_width_ceiling()
    {
        var w = Build(
            "................",
            "################",
            "................",
            ".......@........",
            "......====......",
            "................",
            "################");
        w.Run(20, Idle);
        var walker = w.SpawnWalker(2 * Tuning.TileSize, 6 * Tuning.TileSize);

        w.Run(240, Idle);

        Assert.True(walker.Alive);
        Assert.True(walker.Y <= 4 * Tuning.TileSize + 1f,
            $"walker should ascend to hunter's platform under full-width ceiling, got Y={walker.Y}");
        Assert.True(MathF.Abs(walker.X - w.Hunter.X) < 2 * Tuning.TileSize,
            $"walker should reach hunter under full-width ceiling, got X={walker.X}, HunterX={w.Hunter.X}");
    }

    [Fact]
    public void Walker_does_not_jump_into_pit_under_low_ceiling()
    {
        var w = Build(
            "................",
            "################",
            "................",
            "..@.............",
            "#####...########");
        w.Run(20, Idle);
        var floorY = 4f * Tuning.TileSize;
        var walker = w.SpawnWalker(11 * Tuning.TileSize, floorY);

        w.Run(180, Idle);

        Assert.True(walker.Alive, $"walker should not jump into ceiling and fall into pit; ended at ({walker.X}, {walker.Y})");
        Assert.True(walker.Grounded);
    }

    [Fact]
    public void Grounded_walker_with_zero_velocity_against_obstacle_with_hunter_left_does_not_wall_jump()
    {
        var w = Build(
            "................",
            "................",
            "......#.........",
            "################",
            "................",
            "...............@",
            "################");
        w.Run(1, Idle); // ground hunter so GroundAccel applies
        w.Run(50, Left); // hunter is at X=455 moving left at -600
        var walker = w.SpawnWalker(7 * Tuning.TileSize + Tuning.WalkerWidth / 2f, 3 * Tuning.TileSize);

        // Tick 1: hunter is right of walker (dx > 4), so walker accelerates right (+30) and grounds
        w.Tick(Left);
        Assert.True(walker.VX > 0f);
        Assert.Equal(0f, walker.VY);
        Assert.True(walker.Grounded);

        // Tick 2: hunter is clearly left of walker (dir == -1), so Approach(+30, -240, 30) yields VX == 0
        w.Tick(Left);
        Assert.True(w.Hunter.X < walker.X - 4f, $"expected hunter left of walker (dir == -1), got Hunter.X={w.Hunter.X}, walker.X={walker.X}");
        Assert.Equal(0f, walker.VX);
        Assert.Equal(0f, walker.VY);
        Assert.True(walker.Grounded);
    }

    [Fact]
    public void Walker_wall_jump_sets_horizontal_jump_speed_on_trigger_tick()
    {
        var w = Build(
            "................",
            "................",
            "................",
            "................",
            "..@.....#.......",
            "################");
        w.Run(20, Idle);
        var walker = w.SpawnWalker(10 * Tuning.TileSize, 5 * Tuning.TileSize);

        var jumped = false;
        for (var i = 0; i < 60; i++)
        {
            w.Tick(Idle);
            if (walker.VY < 0f)
            {
                Assert.Equal(-Tuning.GroundEnemyJumpHorizontalSpeed, walker.VX);
                jumped = true;
                break;
            }
        }

        Assert.True(jumped, "walker should trigger wall-jump over 1-tile obstacle");
    }
}
