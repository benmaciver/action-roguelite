using Hunter.Sim;
using static Hunter.Tests.TestRoom;

namespace Hunter.Tests;

public class EnemyNavigationTests
{
    [Fact]
    public void Walker_does_not_ascend_when_hunter_is_within_four_pixels_above()
    {
        var w = Build(
            "................",
            "................",
            "......====......",
            "................",
            ".....###........",
            "................",
            "..@.............",
            "################");
        w.Run(20, Idle);
        // Walker stands on row 4 platform (Y = 240); Hunter stands on row 7 (Y = 420).
        var walker = w.SpawnWalker(6.5f * Tuning.TileSize, 4f * Tuning.TileSize);
        w.Tick(Idle); // settle walker as grounded

        // Hold Jump for 15 ticks then release so Hunter's apex lands in [walker.Y - 4, walker.Y).
        w.Run(15, Jump);
        var testedThreshold = false;
        for (var i = 0; i < 60; i++)
        {
            w.Tick(Idle);
            if (w.Hunter.Y < walker.Y && w.Hunter.Y >= walker.Y - 4f)
            {
                testedThreshold = true;
                Assert.True(walker.Grounded, $"walker should not ascend when Hunter.Y={w.Hunter.Y} is within 4px of walker.Y={walker.Y}");
                Assert.Equal(0f, walker.VY);
            }
        }

        Assert.True(testedThreshold, "expected Hunter to pass through [walker.Y - 4, walker.Y)");
    }

    [Fact]
    public void Walker_does_not_ascend_when_hunter_is_below_with_overhead_platform()
    {
        var w = Build(
            "................",
            "......====......",
            "................",
            "....########....",
            "................",
            "..@.............",
            "################");
        w.Run(20, Idle);
        var walker = w.SpawnWalker(8f * Tuning.TileSize, 3f * Tuning.TileSize);

        w.Run(30, Idle);

        Assert.True(walker.Grounded);
        Assert.Equal(3f * Tuning.TileSize, walker.Y, 0.01f);
        Assert.Equal(0f, walker.VY);
    }

    [Fact]
    public void Walker_does_not_jump_early_when_far_from_ascent_spot()
    {
        var w = Build(
            "................",
            "..........@.....",
            ".........====...",
            "................",
            "################");
        w.Run(20, Idle);
        var walker = w.SpawnWalker(2f * Tuning.TileSize, 4f * Tuning.TileSize);
        w.Tick(Idle); // settle walker as grounded

        w.Tick(Idle);

        Assert.True(walker.Grounded);
        Assert.Equal(0f, walker.VY);
        Assert.True(walker.VX > 0f, "walker should steer toward the ascent jump spot");
    }

    [Fact]
    public void Walker_jumps_with_zero_horizontal_velocity_when_aligned_under_one_way_platform()
    {
        var w = Build(
            "................",
            ".......@........",
            "......====......",
            "................",
            "################");
        w.Run(20, Idle);
        var walker = w.SpawnWalker(8f * Tuning.TileSize, 4f * Tuning.TileSize);
        w.Tick(Idle); // settle walker as grounded

        w.Tick(Idle);

        Assert.False(walker.Grounded);
        Assert.True(walker.VY < 0f);
        Assert.Equal(0f, walker.VX);
    }

    [Fact]
    public void Walker_jumps_left_onto_one_way_platform_when_approaching_from_right()
    {
        var w = Build(
            "................",
            ".....@..........",
            "....====........",
            "................",
            "################");
        w.Run(20, Idle);
        var walker = w.SpawnWalker(10f * Tuning.TileSize, 4f * Tuning.TileSize);

        var jumpedLeft = false;
        for (var i = 0; i < 120; i++)
        {
            w.Tick(Idle);
            if (!walker.Grounded && walker.VY < 0f && walker.VX < 0f)
                jumpedLeft = true;
            if (walker.Grounded && MathF.Abs(walker.Y - 2f * Tuning.TileSize) < 1f)
                break;
        }

        Assert.True(jumpedLeft, "walker should jump left toward one-way platform");
        Assert.True(walker.Grounded);
        Assert.Equal(2f * Tuning.TileSize, walker.Y, 1f);
    }

    [Fact]
    public void Solid_platform_ascent_keeps_vx_zero_below_platform_steers_at_platform_and_zeros_when_aligned()
    {
        var w = Build(
            "................",
            ".......@........",
            "......####......",
            "................",
            "################");
        w.Run(20, Idle);
        var platY = 2f * Tuning.TileSize;
        var walker = w.SpawnWalker(3f * Tuning.TileSize, 4f * Tuning.TileSize);

        var sawBelowPlatVxZero = false;
        var sawAtOrAbovePlatSteer = false;
        var sawAlignedVxZero = false;

        for (var i = 0; i < 180; i++)
        {
            w.Tick(Idle);
            if (!walker.Grounded)
            {
                if (walker.Y > platY)
                {
                    if (walker.VX == 0f) sawBelowPlatVxZero = true;
                }
                else
                {
                    if (walker.VX > 0f) sawAtOrAbovePlatSteer = true;
                    else if (sawAtOrAbovePlatSteer && walker.VX == 0f) sawAlignedVxZero = true;
                }
            }
            if (walker.Grounded && MathF.Abs(walker.Y - platY) < 1f)
                break;
        }

        Assert.True(sawBelowPlatVxZero, "should keep VX == 0 while below solid platform Y");
        Assert.True(sawAtOrAbovePlatSteer, "should steer toward AscentLandX once Y <= AscentPlatY");
        Assert.True(sawAlignedVxZero, "should zero VX once within 2px of AscentLandX");
        Assert.True(walker.Grounded);
        Assert.Equal(platY, walker.Y, 1f);
    }

    [Fact]
    public void Walker_ascends_solid_platform_from_right_edge()
    {
        var w = Build(
            "................",
            ".....@..........",
            "....####........",
            "................",
            "################");
        w.Run(20, Idle);
        var walker = w.SpawnWalker(11f * Tuning.TileSize, 4f * Tuning.TileSize);

        w.Run(180, Idle);

        Assert.True(walker.Grounded);
        Assert.Equal(2f * Tuning.TileSize, walker.Y, 1f);
        Assert.InRange(walker.X, 4f * Tuning.TileSize, 8f * Tuning.TileSize);
    }

    [Fact]
    public void Solid_platform_against_right_map_edge_skips_out_of_bounds_right_jump_spot()
    {
        var w = Build(
            "................",
            ".............@..",
            "............####",
            "................",
            "################");
        w.Run(20, Idle);
        // Spawn on the right half of the platform so PickSideJumpSpot picks maxX + halfW + 2 (out of bounds).
        var walker = w.SpawnWalker(14.5f * Tuning.TileSize, 4f * Tuning.TileSize);

        w.Tick(Idle);

        Assert.True(walker.Grounded);
        Assert.Equal(0f, walker.VY);
    }

    [Fact]
    public void Solid_platform_with_no_floor_support_or_blocked_headroom_is_skipped()
    {
        var noFloor = Build(
            "..@.............",
            "....####........",
            "................",
            "................",
            "................",
            "................",
            "###......#######");
        noFloor.Run(20, Idle);
        var wNoFloor = noFloor.SpawnWalker(11f * Tuning.TileSize, 6f * Tuning.TileSize);
        noFloor.Run(90, Idle);
        Assert.True(wNoFloor.Alive);
        Assert.True(wNoFloor.Grounded);
        Assert.Equal(6f * Tuning.TileSize, wNoFloor.Y, 0.01f);

        var blockedHeadroom = Build(
            "................",
            ".....@..........",
            "....####........",
            "........#.......",
            "################");
        blockedHeadroom.Run(20, Idle);
        var wBlocked = blockedHeadroom.SpawnWalker(10f * Tuning.TileSize, 4f * Tuning.TileSize);
        blockedHeadroom.Tick(Idle);
        Assert.True(wBlocked.Grounded);
        Assert.Equal(0f, wBlocked.VY);
    }

    [Fact]
    public void Walker_chooses_nearer_platform_on_same_row()
    {
        var w = Build(
            "................",
            "........@.......",
            "....========....",
            "..===......===..",
            "................",
            "################");
        w.Run(20, Idle);
        var walker = w.SpawnWalker(10f * Tuning.TileSize, 5f * Tuning.TileSize);
        w.Tick(Idle); // settle walker as grounded

        var jumpedFromRight = false;
        for (var i = 0; i < 60; i++)
        {
            w.Tick(Idle);
            if (!walker.Grounded && walker.VY < 0f)
            {
                jumpedFromRight = walker.X > 10f * Tuning.TileSize;
                break;
            }
        }

        Assert.True(jumpedFromRight, $"walker should jump from nearer right platform, got X={walker.X}");
    }

    [Fact]
    public void Brute_ascends_under_ceiling_with_exact_two_row_clearance()
    {
        var w = Build(
            "################",
            "................",
            ".......@........",
            "......====......",
            "................",
            "################");
        w.Run(20, Idle);
        var brute = w.SpawnBrute(8f * Tuning.TileSize, 5f * Tuning.TileSize);

        w.Run(180, Idle);

        Assert.True(brute.Grounded);
        Assert.Equal(3f * Tuning.TileSize, brute.Y, 1f);
    }

    [Fact]
    public void Walker_ascends_one_way_platform_touching_right_map_edge()
    {
        var w = Build(
            "................",
            "..............@.",
            "............====",
            "................",
            "################");
        w.Run(20, Idle);
        var walker = w.SpawnWalker(14f * Tuning.TileSize, 4f * Tuning.TileSize);

        w.Run(90, Idle);

        Assert.True(walker.Grounded);
        Assert.Equal(2f * Tuning.TileSize, walker.Y, 1f);
    }

    [Fact]
    public void Mixed_solid_and_one_way_span_ascends_from_side_edge()
    {
        var w = Build(
            "................",
            ".......@........",
            "......##==......",
            "................",
            "################");
        w.Run(20, Idle);
        // Directly beneath the '=' portion: mixed span is treated as solid, so walker walks to the right edge first.
        var walker = w.SpawnWalker(9f * Tuning.TileSize, 4f * Tuning.TileSize);
        w.Tick(Idle); // settle walker as grounded

        w.Tick(Idle);
        Assert.True(walker.Grounded, "mixed span should not jump straight up through '=' tiles");
        Assert.True(walker.VX > 0f, "walker should walk toward right side edge of mixed span");

        w.Run(180, Idle);
        Assert.True(walker.Grounded);
        Assert.Equal(2f * Tuning.TileSize, walker.Y, 1f);
    }

    [Fact]
    public void One_way_platform_over_pit_falls_back_to_left_and_right_supported_edges()
    {
        string[] map =
        {
            "................",
            ".......@........",
            "......====......",
            "................",
            "######....######"
        };

        var leftWorld = Build(map);
        leftWorld.Run(20, Idle);
        var leftWalker = leftWorld.SpawnWalker(4f * Tuning.TileSize, 4f * Tuning.TileSize);
        leftWorld.Run(120, Idle);
        Assert.True(leftWalker.Alive);
        Assert.True(leftWalker.Grounded);
        Assert.Equal(2f * Tuning.TileSize, leftWalker.Y, 1f);

        var rightWorld = Build(map);
        rightWorld.Run(20, Idle);
        var rightWalker = rightWorld.SpawnWalker(12f * Tuning.TileSize, 4f * Tuning.TileSize);
        rightWorld.Run(120, Idle);
        Assert.True(rightWalker.Alive);
        Assert.True(rightWalker.Grounded);
        Assert.Equal(2f * Tuning.TileSize, rightWalker.Y, 1f);
    }

    [Fact]
    public void Walker_gap_jumps_left_and_right_across_wide_gaps()
    {
        var rightWorld = Build(
            "................",
            "................",
            "................",
            "................",
            ".............@..",
            "#####...########");
        rightWorld.Run(20, Idle);
        var rightWalker = rightWorld.SpawnWalker(2f * Tuning.TileSize, 5f * Tuning.TileSize);
        rightWorld.Run(150, Idle);
        Assert.True(rightWalker.Alive);
        Assert.True(rightWalker.X >= 8f * Tuning.TileSize, $"should jump gap right, got X={rightWalker.X}");

        var leftWorld = Build(
            "................",
            "................",
            "................",
            "................",
            "..@.............",
            "#####...########");
        leftWorld.Run(20, Idle);
        var leftWalker = leftWorld.SpawnWalker(13f * Tuning.TileSize, 5f * Tuning.TileSize);
        leftWorld.Run(150, Idle);
        Assert.True(leftWalker.Alive);
        Assert.True(leftWalker.X <= 5f * Tuning.TileSize, $"should jump gap left, got X={leftWalker.X}");
    }

    [Fact]
    public void Walker_gap_jumps_onto_platform_four_rows_higher()
    {
        var w = Build(
            "................",
            "................",
            "................",
            "................",
            "..........@.....",
            ".........#####..",
            "................",
            "................",
            "................",
            "#####...........");
        w.Run(20, Idle);
        var walker = w.SpawnWalker(2f * Tuning.TileSize, 9f * Tuning.TileSize);

        w.Run(180, Idle);

        Assert.True(walker.Alive);
        Assert.True(walker.Grounded);
        Assert.Equal(5f * Tuning.TileSize, walker.Y, 1f);
        Assert.True(walker.X >= 9f * Tuning.TileSize);
    }

    [Fact]
    public void Walker_rejects_gap_jump_when_ceiling_blocks_apex()
    {
        var w = Build(
            "................",
            "################",
            "................",
            "................",
            ".............@..",
            "#####...########");
        w.Run(20, Idle);
        var walker = w.SpawnWalker(2f * Tuning.TileSize, 5f * Tuning.TileSize);

        w.Run(120, Idle);

        Assert.True(walker.Alive);
        Assert.True(walker.Grounded);
        Assert.True(walker.X < 5f * Tuning.TileSize, $"should stop at ledge when ceiling blocks apex, got X={walker.X}");
    }

    [Fact]
    public void Walker_does_not_gap_jump_when_no_landing_column_exists_before_map_edge()
    {
        var leftEdgeWorld = Build(
            "@...............",
            "#####...........",
            "................",
            "................",
            "................",
            "................",
            "........########");
        leftEdgeWorld.Run(20, Idle);
        var leftWalker = leftEdgeWorld.SpawnWalker(11f * Tuning.TileSize, 6f * Tuning.TileSize);
        leftEdgeWorld.Run(120, Idle);
        Assert.True(leftWalker.Alive, "should stop at left ledge when no landing column is within 4 rows");
        Assert.True(leftWalker.Grounded);

        var rightEdgeWorld = Build(
            "...............@",
            "...........#####",
            "................",
            "................",
            "................",
            "................",
            "########........");
        rightEdgeWorld.Run(20, Idle);
        var rightWalker = rightEdgeWorld.SpawnWalker(3f * Tuning.TileSize, 6f * Tuning.TileSize);
        rightEdgeWorld.Run(120, Idle);
        Assert.True(rightWalker.Alive, "should stop at right ledge when no landing column is within 4 rows");
        Assert.True(rightWalker.Grounded);
    }

    [Fact]
    public void Walker_does_not_jump_on_flat_floor_and_wall_jumps_one_and_two_tile_walls()
    {
        var flat = Build(
            "................",
            "................",
            ".............@..",
            "################");
        flat.Run(20, Idle);
        var flatWalker = flat.SpawnWalker(2f * Tuning.TileSize, 3f * Tuning.TileSize);
        flat.Run(30, Idle);
        Assert.True(flatWalker.Grounded);
        Assert.Equal(0f, flatWalker.VY);

        var oneTileWall = Build(
            "................",
            "................",
            "......#......@..",
            "################");
        oneTileWall.Run(20, Idle);
        var w1 = oneTileWall.SpawnWalker(3f * Tuning.TileSize, 3f * Tuning.TileSize);
        oneTileWall.Run(120, Idle);
        Assert.True(w1.X > 7f * Tuning.TileSize, $"should wall-jump 1-tile wall, got X={w1.X}");

        var twoTileWall = Build(
            "................",
            "................",
            "......#.........",
            "......#......@..",
            "################");
        twoTileWall.Run(20, Idle);
        var w2 = twoTileWall.SpawnWalker(3f * Tuning.TileSize, 4f * Tuning.TileSize);
        twoTileWall.Run(120, Idle);
        Assert.True(w2.X > 7f * Tuning.TileSize, $"should wall-jump 2-tile wall, got X={w2.X}");
    }

    [Fact]
    public void Walker_rejects_three_tile_wall_and_ceiling_blocked_wall_jumps()
    {
        var threeTileWall = Build(
            "................",
            "......#.........",
            "......#.........",
            "......#......@..",
            "################");
        threeTileWall.Run(20, Idle);
        var w3 = threeTileWall.SpawnWalker(4f * Tuning.TileSize, 4f * Tuning.TileSize);
        threeTileWall.Run(90, Idle);
        Assert.True(w3.Grounded);
        Assert.True(w3.X < 6f * Tuning.TileSize, "should not wall-jump 3-tile wall");

        var aheadCeiling = Build(
            "................",
            "......#.........",
            "................",
            "......#......@..",
            "################");
        aheadCeiling.Run(20, Idle);
        var wAhead = aheadCeiling.SpawnWalker(5f * Tuning.TileSize, 4f * Tuning.TileSize);
        aheadCeiling.Run(90, Idle);
        Assert.True(wAhead.Grounded);
        Assert.True(wAhead.X < 6f * Tuning.TileSize, "should reject wall jump when ceiling blocks aheadCol");

        var curCeiling = Build(
            "................",
            ".....#..........",
            "................",
            "......#......@..",
            "################");
        curCeiling.Run(20, Idle);
        var wCur = curCeiling.SpawnWalker(5f * Tuning.TileSize, 4f * Tuning.TileSize);
        curCeiling.Run(90, Idle);
        Assert.True(wCur.Grounded);
        Assert.True(wCur.X < 6f * Tuning.TileSize, "should reject wall jump when ceiling blocks curCol");
    }
}
