using Hunter.Sim;
using static Hunter.Tests.TestRoom;

namespace Hunter.Tests;

public class MovementKitTests
{
    static readonly string[] Flat =
    {
        "....................",
        "....................",
        "....................",
        "....................",
        "....................",
        "....................",
        "..@.................",
        "####################",
    };

    static SimulationWorld Landed(params string[] rows)
    {
        var w = Build(rows);
        w.Run(30, Idle);
        Assert.True(w.Hunter.Grounded);
        return w;
    }

    [Fact]
    public void Double_jump_launches_upward_in_midair_and_resets_on_landing()
    {
        var w = Landed(Flat);
        Assert.True(w.Hunter.CanDoubleJump);

        // First jump from ground
        w.Run(1, Jump);
        w.Run(Tuning.CoyoteTicks + 2, Idle);
        Assert.False(w.Hunter.Grounded);
        Assert.True(w.Hunter.CanDoubleJump);

        // Second jump in mid-air
        w.Tick(Jump);
        Assert.True(w.Hunter.VY < -500, $"expected upward double jump, got VY={w.Hunter.VY}");
        Assert.False(w.Hunter.CanDoubleJump);

        // Third jump attempt in mid-air does nothing
        w.Run(2, Idle);
        var vyBefore = w.Hunter.VY;
        w.Tick(Jump);
        Assert.True(w.Hunter.VY > vyBefore, "gravity should continue pulling down; no triple jump");

        // Landing resets double jump
        w.Run(100, Idle);
        Assert.True(w.Hunter.Grounded);
        Assert.True(w.Hunter.CanDoubleJump);
    }

    [Fact]
    public void Wall_kick_launches_away_from_wall_and_resets_double_jump()
    {
        var w = Landed(
            "#.........",
            "#.........",
            "#.........",
            "#.........",
            "#.........",
            "#.@.......",
            "##########");

        // Jump and move left toward the wall, then spend double jump in mid-air
        w.Run(1, new InputSnapshot { MoveX = -1, JumpHeld = true });
        w.Run(Tuning.CoyoteTicks + 1, Left);
        w.Run(1, new InputSnapshot { MoveX = -1, JumpHeld = true });
        Assert.False(w.Hunter.CanDoubleJump);

        // Ensure hunter is against the left wall while still airborne
        w.Run(12, Left);
        Assert.False(w.Hunter.Grounded);

        // Wall-kick off the left wall
        w.Tick(Jump);
        Assert.True(w.Hunter.VX > 300, $"expected kick right away from left wall, got VX={w.Hunter.VX}");
        Assert.True(w.Hunter.VY < -500, $"expected upward kick, got VY={w.Hunter.VY}");
        Assert.True(w.Hunter.CanDoubleJump, "wall-kick should reset double jump");
    }

    [Fact]
    public void Hunter_can_climb_a_vertical_shaft_by_wall_kicking()
    {
        var shaft = new[]
        {
            "#...#",
            "#...#",
            "#...#",
            "#...#",
            "#...#",
            "#...#",
            "#...#",
            "#...#",
            "#...#",
            "#...#",
            "#...#",
            "#...#",
            "#...#",
            "#...#",
            "#.@.#",
            "#####",
        };
        var w = Landed(shaft);
        var startY = w.Hunter.Y;

        // Jump up and alternate moving toward left/right wall and wall-kicking
        w.Run(10, Jump);
        var dir = -1;
        var minY = startY;
        var jumpTicks = 0;
        for (var i = 0; i < 180; i++)
        {
            var holdJump = jumpTicks > 0;
            w.Tick(new InputSnapshot { MoveX = dir, JumpHeld = holdJump });
            if (w.Hunter.Y < minY) minY = w.Hunter.Y;
            if (jumpTicks > 0) jumpTicks--;
            // Switch target wall when we kicked off a wall
            if (dir < 0 && w.Hunter.VX > 200) dir = 1;
            else if (dir > 0 && w.Hunter.VX < -200) dir = -1;
            // Re-arm jump when approaching a wall (or periodically)
            if (jumpTicks == 0 && i % 10 == 0) jumpTicks = 8;
        }

        // Single jump + double jump from floor (~350px) cannot reach 10+ tiles (600px+) up
        Assert.True(minY < startY - 600, $"expected to climb shaft by wall-kicking, startY={startY}, minY={minY}");
    }

    [Fact]
    public void Wall_kick_grace_window_allows_kick_shortly_after_leaving_wall()
    {
        var w = Landed(
            "#.........",
            "#.........",
            "#.........",
            "#.........",
            "#.........",
            "#.........",
            "#.........",
            "#.........",
            "#.@.......",
            "##########");

        w.Run(1, new InputSnapshot { MoveX = -1, JumpHeld = true });
        w.Run(Tuning.CoyoteTicks + 1, Left);
        w.Run(1, new InputSnapshot { MoveX = -1, JumpHeld = true }); // spend double jump
        w.Run(12, Left); // flush against left wall, airborne
        Assert.False(w.Hunter.CanDoubleJump);

        // Move away from wall for less than grace window
        w.Run(Tuning.WallKickGraceTicks - 2, Right);
        Assert.False(w.Hunter.Grounded);
        w.Tick(Jump);
        Assert.True(w.Hunter.VX > 300, $"expected grace wall-kick right, got VX={w.Hunter.VX}");
        Assert.True(w.Hunter.VY < -500, $"expected upward kick, got VY={w.Hunter.VY}");
        Assert.True(w.Hunter.CanDoubleJump);
    }

    [Fact]
    public void Wall_kick_after_grace_window_does_not_trigger()
    {
        var w = Landed(
            "#.........",
            "#.........",
            "#.........",
            "#.........",
            "#.........",
            "#.........",
            "#.........",
            "#.@.......",
            "##########");

        w.Run(1, new InputSnapshot { MoveX = -1, JumpHeld = true });
        w.Run(Tuning.CoyoteTicks + 1, Left);
        w.Run(1, new InputSnapshot { MoveX = -1, JumpHeld = true }); // spend double jump
        w.Run(10, Left); // flush against left wall, airborne
        Assert.False(w.Hunter.CanDoubleJump);

        // Move away from wall past grace window
        w.Run(Tuning.WallKickGraceTicks + 2, Right);
        Assert.False(w.Hunter.Grounded);
        var vyBefore = w.Hunter.VY;
        w.Tick(Jump);
        Assert.True(w.Hunter.VY > vyBefore, "no wall-kick after grace window expired");
        Assert.False(w.Hunter.CanDoubleJump);
    }

    [Fact]
    public void Upward_corner_correction_nudges_hunter_past_small_ceiling_overhang()
    {
        var w = Landed(
            "..........",
            "..........",
            "....#.....",
            "..........",
            "..........",
            "...@......",
            "##########");

        // Move slightly right so hunter's right edge overlaps col 4 (x=240) by ~6 px (X ~ 226)
        while (w.Hunter.X < 218) w.Tick(Right);
        w.Run(15, Idle);
        Assert.InRange(w.Hunter.X, 221, 231);

        // Jump straight up; head would clip col 4 bottom (y=180) at hunter Y=260
        var cleared = false;
        for (var i = 0; i < 30; i++)
        {
            w.Tick(Jump);
            if (w.Hunter.Y < 3 * Tuning.TileSize + Tuning.HunterHeight - 5)
            {
                cleared = true;
                break;
            }
        }
        Assert.True(cleared, $"expected corner correction to slip past overhang, final Y={w.Hunter.Y}, X={w.Hunter.X}");
    }

    [Fact]
    public void Large_ceiling_overlap_is_not_corner_corrected_and_stops_upward_motion()
    {
        var w = Landed(
            "..........",
            "..........",
            "....#.....",
            "..........",
            "..........",
            "....@.....",
            "##########");

        var bonked = false;
        for (var i = 0; i < 30; i++)
        {
            w.Tick(Jump);
            if (w.Hunter.VY == 0 && w.Hunter.Y <= 3 * Tuning.TileSize + Tuning.HunterHeight + 0.01f)
            {
                Assert.Equal(3 * Tuning.TileSize + Tuning.HunterHeight, w.Hunter.Y, 0.01f);
                bonked = true;
                break;
            }
        }
        Assert.True(bonked, "centered under ceiling tile should bonk without corner correction");
    }

    [Fact]
    public void Upward_corner_correction_nudges_right_past_left_ceiling_overhang()
    {
        var w = Landed(
            "..........",
            "..........",
            "....#.....",
            "..........",
            "..........",
            ".....@....",
            "##########");

        // Move slightly left so hunter's left edge overlaps col 4 right edge (x=300) by ~6 px (X ~ 308)
        while (w.Hunter.X > 310) w.Tick(new InputSnapshot { MoveX = -0.2f });
        w.Run(15, Idle);
        Assert.InRange(w.Hunter.X, 306, 312);

        var cleared = false;
        for (var i = 0; i < 30; i++)
        {
            w.Tick(Jump);
            if (w.Hunter.Y < 3 * Tuning.TileSize + Tuning.HunterHeight - 5)
            {
                cleared = true;
                break;
            }
        }
        Assert.True(cleared, $"expected corner correction to slip right past overhang, final Y={w.Hunter.Y}, X={w.Hunter.X}");
    }

    [Fact]
    public void Upward_corner_correction_does_not_nudge_into_adjacent_ceiling_tile()
    {
        var w = Landed(
            "..........",
            "..........",
            "....##....",
            "..........",
            "..........",
            ".....@....",
            "##########");
        // Move left so hunter's left edge overlaps col 4 (240..300) while under col 5 (300..360);
        // nudging right to 300+14=314 is still under col 5 solid, so SpanClear must return false.
        while (w.Hunter.X > 310) w.Tick(new InputSnapshot { MoveX = -0.2f });
        w.Run(15, Idle);
        Assert.InRange(w.Hunter.X, 306, 312);
        var xBefore = w.Hunter.X;

        var bonked = false;
        for (var i = 0; i < 30; i++)
        {
            w.Tick(Jump);
            if (w.Hunter.VY == 0 && MathF.Abs(w.Hunter.Y - (3 * Tuning.TileSize + Tuning.HunterHeight)) < 0.01f)
            {
                bonked = true;
                break;
            }
        }
        Assert.True(bonked, "should bonk when nudged position is blocked by adjacent ceiling tile");
        Assert.Equal(xBefore, w.Hunter.X, 0.01f);
    }

    [Fact]
    public void Wall_kick_works_against_single_tile_left_and_right_walls()
    {
        var w = Landed(
            "..........",
            "..........",
            "..........",
            ".#......#.",
            "....@.....",
            "##########");

        // Jump left toward single-tile wall at col 1, row 3, with double jump spent
        w.Run(1, Jump);
        w.Run(Tuning.CoyoteTicks + 1, Idle);
        w.Hunter.CanDoubleJump = false;
        while (w.Hunter.VY < 0)
            w.Tick(Idle);
        while ((w.Hunter.Y < 3 * Tuning.TileSize + 10f || w.Hunter.X > 2 * Tuning.TileSize + Tuning.HunterWidth / 2f + 1f) && !w.Hunter.Grounded)
            w.Tick(Left);
        w.Run(3, Left);
        Assert.False(w.Hunter.Grounded);
        w.Tick(Jump);
        Assert.True(w.Hunter.VX > 300, $"expected wall-kick right off single-tile left wall, got VX={w.Hunter.VX}");

        // Now test single-tile right wall at col 8, row 3
        w.Run(120, Idle);
        Assert.True(w.Hunter.Grounded);
        w.Run(1, Jump);
        w.Run(Tuning.CoyoteTicks + 1, Idle);
        w.Hunter.CanDoubleJump = false;
        while (w.Hunter.VY < 0)
            w.Tick(Idle);
        while ((w.Hunter.Y < 3 * Tuning.TileSize + 10f || w.Hunter.X < 8 * Tuning.TileSize - Tuning.HunterWidth / 2f - 1f) && !w.Hunter.Grounded)
            w.Tick(Right);
        w.Run(3, Right);
        Assert.False(w.Hunter.Grounded);
        w.Tick(Jump);
        Assert.True(w.Hunter.VX < -300, $"expected wall-kick left off single-tile right wall, got VX={w.Hunter.VX}");
    }

    [Fact]
    public void Mid_air_shot_pushes_hunter_opposite_to_aim()
    {
        var w = Landed(
            "....................",
            "....................",
            "....................",
            "....................",
            "....................",
            "....................",
            ".....@..............",
            "####################");

        // Jump up into mid-air
        w.Run(1, Jump);
        w.Run(5, Idle);
        Assert.False(w.Hunter.Grounded);
        Assert.Equal(0, w.Hunter.VX, 0.01);

        // Shoot right -> push left matching shot recoil
        w.Tick(new InputSnapshot { Fire = true, AimX = 1, AimY = 0 });
        Assert.Equal(-Tuning.ShotRecoil, w.Hunter.VX, 0.01);

        // Wait for fire cooldown, then shoot down -> upward push (lower VY than gravity-only)
        w.Run(Tuning.AssaultRifleFireInterval, Idle);
        var vyBefore = w.Hunter.VY;
        w.Tick(new InputSnapshot { Fire = true, AimX = 0, AimY = 1 });
        var expectedVy = vyBefore - Tuning.ShotRecoil + Tuning.Gravity * Tuning.Dt;
        Assert.Equal(expectedVy, w.Hunter.VY, 0.01);
    }

    [Fact]
    public void Ground_shot_gives_only_minimal_push_and_does_not_lift_hunter()
    {
        var w = Landed(Flat);
        w.Tick(new InputSnapshot { Fire = true, AimX = 1, AimY = 0 });
        Assert.True(w.Hunter.VX < 0 && w.Hunter.VX > -50, $"expected minimal ground push, got VX={w.Hunter.VX}");

        w.Run(Tuning.AssaultRifleFireInterval + 5, Idle);
        w.Tick(new InputSnapshot { Fire = true, AimX = 0, AimY = 1 });
        Assert.True(w.Hunter.Grounded);
        Assert.Equal(0, w.Hunter.VY, 0.01);
    }

    [Fact]
    public void Wall_kick_flow_bonus_scales_with_flow_gain_rate_modifier()
    {
        var w = Landed(
            "#.........",
            "#.........",
            "#.........",
            "#.........",
            "#.........",
            "#.@.......",
            "##########");
        w.ApplyModifier(ModifierKind.FlowGainRate);

        w.Run(1, new InputSnapshot { MoveX = -1, JumpHeld = true });
        w.Run(Tuning.CoyoteTicks + 1, Left);
        w.Run(1, new InputSnapshot { MoveX = -1, JumpHeld = true }); // spend double jump
        w.Run(12, Left); // flush against left wall
        var flowBefore = w.Hunter.Flow;

        w.Tick(Jump);
        var gain = w.Hunter.Flow - flowBefore;
        var expectedKickBonus = Tuning.FlowWallKickBonus * (1f + Tuning.FlowGainRatePerStack);
        Assert.InRange(gain, expectedKickBonus - 0.005f, expectedKickBonus + 0.03f);
    }

    [Fact]
    public void Touching_wall_does_not_detect_wall_above_head_when_head_is_flush_with_tile_bottom()
    {
        // Ceiling at row 2 (cols 2..4); wall at row 2 col 1 (above head after bonk at Y=260, top=180).
        // After bonking ceiling at row 2, Y == 260 (Y - 80 == 180 = 3*60), so row 2 must NOT count as wall.
        var w = Landed(
            "..........",
            "..........",
            ".####.....",
            "..........",
            "..........",
            "..@.......",
            "##########");
        while (w.Hunter.X > 141) w.Tick(new InputSnapshot { MoveX = -0.2f });
        w.Run(15, Idle);
        Assert.InRange(w.Hunter.X, 138, 143);

        // Jump up, spend double jump mid-air, and hold JumpHeld while rising to bonk row 2 (Y = 260)
        w.Run(1, Jump);
        w.Run(1, Idle);
        var bonked = false;
        for (var i = 0; i < 20; i++)
        {
            w.Tick(new InputSnapshot { MoveX = -1, JumpHeld = true });
            if (w.Hunter.VY == 0 && MathF.Abs(w.Hunter.Y - (3 * Tuning.TileSize + Tuning.HunterHeight)) < 0.01f)
            {
                bonked = true;
                break;
            }
        }
        Assert.True(bonked, $"expected ceiling bonk at Y=260, got Y={w.Hunter.Y}");
        Assert.False(w.Hunter.CanDoubleJump);

        w.Tick(Idle);
        var vyBefore = w.Hunter.VY;
        w.Tick(Jump);
        Assert.True(w.Hunter.VY > vyBefore, $"should not wall-kick off tile above head, VY={w.Hunter.VY}");
    }

    [Fact]
    public void Touching_wall_does_not_detect_wall_below_feet_when_feet_are_at_tile_top()
    {
        // Single tile at [col 1, row 4] (y=240..300). Jump from Y=360 (row 6):
        // Approach col 1 from X=170 so hunter only becomes flush (X <= 141) on tick 9 when Y == 240.
        var w = Landed(
            "..........",
            "..........",
            "..........",
            "..........",
            ".#........",
            "...@......",
            "##########");
        // Spawn at col 3 (X = 210); move left 40px to X = 170
        w.Run(40, new InputSnapshot { MoveX = -0.1f });
        w.Run(10, Idle);
        Assert.Equal(170f, w.Hunter.X, 0.01f);

        // Jump and hold Left for 9 ticks: at tick 9, Y == 240 and X == 140
        w.Run(9, new InputSnapshot { MoveX = -1, JumpHeld = true });
        Assert.Equal(4 * Tuning.TileSize, w.Hunter.Y, 0.01f);
        Assert.InRange(w.Hunter.X, 139f, 141.5f);

        // Release jump on tick 10, then press jump on tick 11:
        // Original double-jumps (VX < 0, no wall-kick); mutant wall-kicks (VX == +600).
        w.Tick(Idle);
        w.Tick(Jump);
        Assert.True(w.Hunter.VX < 0f, $"should not wall-kick off tile below feet, got VX={w.Hunter.VX}");
    }

    [Fact]
    public void Wall_kick_works_when_single_tile_left_wall_touches_only_hunter_feet_row()
    {
        // Single-tile left wall at [col 1, row 4] (y=240..300); rows 0..3 empty.
        var w = Landed(
            "..........",
            "..........",
            "..........",
            "..........",
            ".#........",
            "...@......",
            "##########");

        w.Run(1, new InputSnapshot { MoveX = -1, JumpHeld = true });
        w.Run(Tuning.CoyoteTicks + 1, Left);
        w.Hunter.CanDoubleJump = false;
        while ((w.Hunter.Y < 4 * Tuning.TileSize + 10f || w.Hunter.X > 2 * Tuning.TileSize + Tuning.HunterWidth / 2f + 0.5f) && !w.Hunter.Grounded)
            w.Tick(Left);
        w.Run(3, Left);
        Assert.False(w.Hunter.Grounded);
        Assert.InRange(w.Hunter.Y, 245f, 299f); // feet in row 4, head in row 2..3 (empty)

        w.Tick(Jump);
        Assert.True(w.Hunter.VX > 300, $"expected wall-kick right off feet-row left wall, got VX={w.Hunter.VX}");
    }
}
