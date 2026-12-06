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
    public void Releasing_jump_early_cuts_the_jump_short()
    {
        var a = Landed(); var b = Landed();
        a.Run(1, Jump); a.Run(40, Jump);
        b.Run(1, Jump); b.Run(40, Idle);
        Assert.True(a.Hunter.Y < b.Hunter.Y, "held jump goes higher");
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
        // Move slightly right from X=270 so after leftward recoil from shot 1 we are just left of 220 on tick 21,
        // then rightward recoil from shot 2 + MoveX crosses 220 into (220.2, 232) on tick 22
        w.Run(2, Right);
        w.Run(3, new InputSnapshot { MoveX = 0.2f });
        w.Run(15, Idle);

        var aimY1 = -0.4499565f;
        var aimX1 = MathF.Sqrt(1f - aimY1 * aimY1);
        var aimY2 = -0.050043453f;
        var aimX2 = -MathF.Sqrt(1f - aimY2 * aimY2);

        // Tick 1: jump + fire (recoil pushes left); ticks 2..20: coast; tick 21: fire; tick 22: VY == 0, Y in [259.99, 260)
        w.Tick(new InputSnapshot { JumpHeld = true, Fire = true, AimX = aimX1, AimY = aimY1 });
        w.Run(19, Jump);
        w.Tick(new InputSnapshot { JumpHeld = true, Fire = true, AimX = aimX2, AimY = aimY2 });

        // Nudge right on tick 22 so X crosses 220 into col 4 overhang while VY == 0 and Y in [259.99, 260)
        w.Tick(new InputSnapshot { MoveX = 1, JumpHeld = true });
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

        // Fire twice with exact upward-aimed recoil so VY == 0 at Y == 240 on tick 18
        var aimY1 = -11f / 18f;
        var aimX1 = MathF.Sqrt(1f - aimY1 * aimY1);
        var aimY2 = -(400f / 3f - 1.5258789E-05f) / Tuning.AirRecoil;
        var aimX2 = MathF.Sqrt(1f - aimY2 * aimY2);

        w.Tick(new InputSnapshot { JumpHeld = true, Fire = true, AimX = aimX1, AimY = aimY1 });
        w.Run(5, Jump);
        w.Tick(new InputSnapshot { JumpHeld = true, Fire = true, AimX = aimX2, AimY = aimY2 });
        w.Run(11, Jump);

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

        // Two upward-aimed shots so at tick 18 VY == -30 (< 0, so no landing yet) and Y == 240.01f (floorY + Eps)
        var r1 = 1210.6f / 6f;
        var r2 = 250f - r1;
        var aimY1 = -r1 / Tuning.AirRecoil;
        var aimX1 = MathF.Sqrt(1f - aimY1 * aimY1);
        var aimY2 = -r2 / Tuning.AirRecoil;
        var aimX2 = MathF.Sqrt(1f - aimY2 * aimY2);

        w.Tick(new InputSnapshot { JumpHeld = true, Fire = true, AimX = aimX1, AimY = aimY1 });
        w.Run(5, Jump);
        w.Tick(new InputSnapshot { JumpHeld = true, Fire = true, AimX = aimX2, AimY = aimY2 });
        w.Run(11, Jump);
        Assert.True(w.Hunter.VY < 0, $"expected VY < 0 at tick 18, got {w.Hunter.VY}");
        Assert.False(w.Hunter.Grounded);
        Assert.InRange(w.Hunter.Y, 240.0099f, 240.01001f);

        w.Tick(Jump);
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

        // Exact float32 upward-aimed recoil values so on tick 18: y == 240f, vy >= 0, and nextY == 240f == floorY
        var aimY1 = -0.611111f;
        var aimX1 = MathF.Sqrt(1f - aimY1 * aimY1);
        var aimY2 = -0.55555636f;
        var aimX2 = MathF.Sqrt(1f - aimY2 * aimY2);

        w.Tick(new InputSnapshot { JumpHeld = true, Fire = true, AimX = aimX1, AimY = aimY1 });
        w.Run(5, Jump);
        w.Tick(new InputSnapshot { JumpHeld = true, Fire = true, AimX = aimX2, AimY = aimY2 });
        w.Run(11, Jump);

        Assert.True(w.Hunter.Grounded, $"expected hunter with exact nextY==floorY to ground, Y={w.Hunter.Y}, VY={w.Hunter.VY}");
        Assert.Equal(4 * 60f, w.Hunter.Y);
        Assert.Equal(0f, w.Hunter.VY);
    }
}
