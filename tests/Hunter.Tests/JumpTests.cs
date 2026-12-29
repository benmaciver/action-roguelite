using Hunter.Sim;
using static Hunter.Tests.TestRoom;

namespace Hunter.Tests;

public class JumpTests
{
    static readonly string[] Tall =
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

    static SimulationWorld Landed()
    {
        var w = Build(Tall);
        w.Run(30, Idle);
        Assert.True(w.Hunter.Grounded);
        return w;
    }

    [Fact]
    public void Pressing_jump_on_ground_launches_upward()
    {
        var w = Landed();
        var y0 = w.Hunter.Y;
        w.Run(1, Jump);
        Assert.False(w.Hunter.Grounded);
        Assert.True(w.Hunter.VY < 0);
        w.Run(10, Jump);
        Assert.True(w.Hunter.Y < y0 - 50);
    }

    [Fact]
    public void Holding_jump_does_not_rejump_after_landing()
    {
        var w = Landed();
        w.Run(200, Jump); // held the whole time
        // exactly one jump: afterwards hunter rests on ground, not bouncing
        Assert.True(w.Hunter.Grounded);
        w.Run(5, Jump);
        Assert.True(w.Hunter.Grounded);
    }

    [Fact]
    public void Coyote_time_allows_jump_shortly_after_walking_off_a_ledge()
    {
        var w = Build(
            "....................",
            "....................",
            "....................",
            "....@...............",
            "######..............");
        w.Run(20, Idle);
        Assert.True(w.Hunter.Grounded);
        // walk off the right edge of the ledge
        while (w.Hunter.Grounded) w.Tick(Right);
        w.Run(Tuning.CoyoteTicks - 2, Right);
        w.Tick(new InputSnapshot { MoveX = 1, JumpHeld = true });
        Assert.True(w.Hunter.VY < 0, "should have jumped within coyote window");
    }

    [Fact]
    public void Jump_after_coyote_window_does_nothing()
    {
        var w = Build(
            "....................",
            "....................",
            "....................",
            "....@...............",
            "######..............");
        w.Run(20, Idle);
        while (w.Hunter.Grounded) w.Tick(Right);
        w.Run(Tuning.CoyoteTicks + 3, Right);
        w.Tick(new InputSnapshot { MoveX = 1, JumpHeld = true });
        // coyote expired, so this consumes the air double-jump rather than a coyote jump
        Assert.False(w.Hunter.CanDoubleJump, "coyote expired so double-jump should be consumed");
        w.Tick(Right);
        while (w.Hunter.VY < 0) w.Tick(Right);
        w.Tick(new InputSnapshot { MoveX = 1, JumpHeld = true });
        Assert.True(w.Hunter.VY > 0, "no further jump after coyote and double-jump are spent");
    }

    [Fact]
    public void Jump_buffering_triggers_jump_on_landing_if_pressed_just_before()
    {
        var w = Landed();
        w.Run(1, Jump);
        w.Run(2, Idle);
        // fall until just before landing, press jump a few ticks early
        while (w.Hunter.Y < 7 * 60 - 20 || w.Hunter.VY < 0) w.Tick(Idle);
        var buffered = false;
        w.Tick(Jump);
        for (var i = 0; i < Tuning.JumpBufferTicks + 4; i++)
        {
            w.Tick(Idle);
            if (w.Hunter.VY < 0) buffered = true;
        }
        Assert.True(buffered, "buffered jump should fire on landing");
    }

    [Fact]
    public void Jump_pressed_too_early_before_landing_is_dropped()
    {
        var w = Landed();
        w.Run(1, Jump);
        w.Run(2, Idle);
        // press at apex: far from ground, buffer expires well before landing
        while (w.Hunter.VY < 0) w.Tick(Idle);
        w.Tick(Jump);
        w.Run(100, Idle);
        Assert.True(w.Hunter.Grounded);
        Assert.Equal(0, w.Hunter.VY, 0.01);
    }

    [Fact]
    public void Tapping_jump_once_reaches_same_max_height_as_holding_jump()
    {
        var held = Landed();
        var tapped = Landed();

        held.Run(1, Jump);
        tapped.Run(1, Jump);

        var minHeldY = held.Hunter.Y;
        var minTappedY = tapped.Hunter.Y;
        for (var i = 0; i < 40; i++)
        {
            held.Tick(Jump);
            tapped.Tick(Idle);
            minHeldY = Math.Min(minHeldY, held.Hunter.Y);
            minTappedY = Math.Min(minTappedY, tapped.Hunter.Y);
        }

        Assert.Equal(minHeldY, minTappedY, 0.01f);
    }

    [Fact]
    public void Double_jump_before_apex_replaces_initial_jump_and_tapping_reaches_full_height()
    {
        var tappedDouble = Landed();
        var heldDouble = Landed();

        // Initial jump tap
        tappedDouble.Run(1, Jump);
        heldDouble.Run(1, Jump);

        // Release for a few ticks while still rising well below apex
        tappedDouble.Run(5, Idle);
        heldDouble.Run(5, Idle);
        Assert.True(tappedDouble.Hunter.VY < -Tuning.DoubleJumpSpeed * 0.5f);

        // Trigger double jump before max jump height is reached: one tap vs held
        tappedDouble.Tick(Jump);
        heldDouble.Tick(Jump);
        Assert.False(tappedDouble.Hunter.CanDoubleJump);
        Assert.Equal(-Tuning.DoubleJumpSpeed + Tuning.Gravity * Tuning.Dt, tappedDouble.Hunter.VY, 0.01f);

        var minTappedY = tappedDouble.Hunter.Y;
        var minHeldY = heldDouble.Hunter.Y;
        for (var i = 0; i < 40; i++)
        {
            tappedDouble.Tick(Idle);
            heldDouble.Tick(Jump);
            minTappedY = Math.Min(minTappedY, tappedDouble.Hunter.Y);
            minHeldY = Math.Min(minHeldY, heldDouble.Hunter.Y);
        }

        Assert.Equal(minHeldY, minTappedY, 0.01f);
    }

    [Fact]
    public void Jumping_from_ground_uses_air_acceleration_on_the_jump_tick()
    {
        var w = Landed();
        w.Tick(new InputSnapshot { MoveX = 1, JumpHeld = true });
        Assert.Equal(Tuning.AirAccel * Tuning.Dt, w.Hunter.VX, 0.01);
    }

    [Fact]
    public void Apex_tick_with_zero_vertical_velocity_does_not_corner_correct()
    {
        var w = Build(
            "..........",
            "..........",
            "....#.....",
            "..........",
            "..........",
            "..........",
            "....@.....",
            "##########");
        w.Run(30, Idle);
        w.Hunter.Grounded = false;
        w.Hunter.CanDoubleJump = false;
        w.Hunter.X = 219.8f;
        w.Hunter.Y = 259.995f;
        w.Hunter.VX = 60f;
        w.Hunter.VY = -Tuning.Gravity * Tuning.Dt;

        // Nudge right so X crosses 220 into col 4 overhang while VY == 0 and Y in [259.99, 260)
        w.Tick(Right);
        Assert.Equal(0f, w.Hunter.VY);
        Assert.InRange(w.Hunter.Y, 259.99f, 259.9999f);
        Assert.InRange(w.Hunter.X, 220.2f, 232.0f);
    }

    [Fact]
    public void Landing_on_one_way_platform_at_exact_apex_grounds_hunter()
    {
        var w = Build(
            "..........",
            "..........",
            "..........",
            "..........",
            "==========",
            "...@......",
            "##########");
        w.Run(30, Idle);
        Assert.Equal(6 * 60f, w.Hunter.Y, 0.01f);

        // Reach exact apex VY == 0 at Y == 240
        w.Hunter.Grounded = false;
        w.Hunter.CanDoubleJump = false;
        w.Hunter.Y = 4 * 60f;
        w.Hunter.VY = -Tuning.Gravity * Tuning.Dt;
        w.Tick(Idle);

        Assert.True(w.Hunter.Grounded, $"expected hunter to land at apex on one-way platform, Y={w.Hunter.Y}, VY={w.Hunter.VY}");
        Assert.Equal(4 * 60f, w.Hunter.Y, 0.01f);
        Assert.Equal(0f, w.Hunter.VY);
    }

    [Fact]
    public void Landing_with_nextY_exactly_equal_to_one_way_platform_top_grounds_hunter()
    {
        var w = Build(
            "..........",
            "..........",
            "..........",
            "..........",
            "==========",
            "..........",
            "...@......",
            "##########");
        w.Run(30, Idle);
        // Normal jump from Y=420: at tick 40, y=230, vy=600, nextY=240 == floorY
        w.Run(40, Jump);
        Assert.True(w.Hunter.Grounded, $"expected landing at exact floorY, Y={w.Hunter.Y}");
        Assert.Equal(4 * 60f, w.Hunter.Y, 0.01f);
    }

    [Fact]
    public void Landing_with_y_at_floorY_plus_eps_still_catches_one_way_platform()
    {
        var w = Build(
            "..........",
            "..........",
            "..........",
            "..........",
            "==========",
            "...@......",
            "##########");
        w.Run(30, Idle);

        // Start at Y == 240.01f (floorY + Eps) with VY == 0 so next tick descends through floorY
        w.Hunter.Grounded = false;
        w.Hunter.CanDoubleJump = false;
        w.Hunter.Y = 240.01f;
        w.Hunter.VY = 0f;

        w.Tick(Idle);
        Assert.True(w.Hunter.Grounded, $"expected hunter at floorY+Eps to land on one-way platform, Y={w.Hunter.Y}");
        Assert.Equal(4 * 60f, w.Hunter.Y, 0.01f);
    }

    [Fact]
    public void Landing_with_exact_float32_nextY_equal_to_floorY_grounds_hunter()
    {
        var w = Build(
            "..........",
            "..........",
            "..........",
            "..........",
            "==========",
            "...@......",
            "##########");
        w.Run(30, Idle);

        // Start at Y == 240f with VY == -Gravity*Dt so next tick lands at exact floorY with VY == 0
        w.Hunter.Grounded = false;
        w.Hunter.CanDoubleJump = false;
        w.Hunter.Y = 4 * 60f;
        w.Hunter.VY = -Tuning.Gravity * Tuning.Dt;
        w.Tick(Idle);

        Assert.True(w.Hunter.Grounded, $"expected hunter with exact nextY==floorY to ground, Y={w.Hunter.Y}, VY={w.Hunter.VY}");
        Assert.Equal(4 * 60f, w.Hunter.Y);
        Assert.Equal(0f, w.Hunter.VY);
    }
}
