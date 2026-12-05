using Hunter.Sim;
using static Hunter.Tests.TestRoom;

namespace Hunter.Tests;

public class OneWayPlatformTests
{
    static readonly string[] Room =
    {
        "....................",
        "....................",
        "....................",
        "....................",
        "..@.................",
        "====================",
        "....................",
        "....................",
        "####################",
    };

    [Fact]
    public void One_way_platform_supports_hunter_from_above()
    {
        var w = Build(Room);
        w.Run(60, Idle);
        Assert.True(w.Hunter.Grounded);
        Assert.Equal(5 * 60, w.Hunter.Y, 0.01);
    }

    [Fact]
    public void Jumping_up_passes_through_one_way_platform_and_lands_on_top()
    {
        var w = Build(
            "....................",
            "....................",
            "..=.................",
            "....................",
            "..@.................",
            "####################");
        w.Run(30, Idle);
        w.Run(1, Jump);
        w.Run(80, Jump);
        Assert.True(w.Hunter.Grounded);
        Assert.Equal(3 * 60 - 60, w.Hunter.Y, 0.01); // top of platform row 2
    }

    [Fact]
    public void Down_plus_jump_drops_through_one_way_platform()
    {
        var w = Build(Room);
        w.Run(30, Idle);
        w.Run(1, new InputSnapshot { Down = true, JumpHeld = true });
        w.Run(60, Idle);
        Assert.True(w.Hunter.Grounded);
        Assert.Equal(8 * 60, w.Hunter.Y, 0.01); // landed on the solid floor below
    }

    [Fact]
    public void Down_plus_jump_on_solid_ground_does_not_jump()
    {
        var w = Build(
            "....................",
            "..@.................",
            "####################");
        w.Run(30, Idle);
        w.Run(1, new InputSnapshot { Down = true, JumpHeld = true });
        Assert.True(w.Hunter.Grounded);
        Assert.Equal(0, w.Hunter.VY, 0.01);
    }

    [Fact]
    public void Down_alone_does_not_drop_through()
    {
        var w = Build(Room);
        w.Run(30, Idle);
        w.Run(30, new InputSnapshot { Down = true });
        Assert.Equal(5 * 60, w.Hunter.Y, 0.01);
    }

    [Fact]
    public void Down_plus_jump_while_straddling_solid_and_one_way_does_not_drop()
    {
        var w = Build(
            "..........",
            "..........",
            "....@.....",
            "#####=====",
            "..........",
            "##########");
        w.Run(30, Idle);
        // Move slightly right so hunter feet straddle col 4 (#) and col 5 (=)
        w.Run(2, Right);
        w.Run(30, Idle);
        var yBefore = w.Hunter.Y;

        w.Run(1, new InputSnapshot { Down = true, JumpHeld = true });
        w.Run(10, Idle);
        Assert.True(w.Hunter.Grounded);
        Assert.Equal(yBefore, w.Hunter.Y, 0.01);
    }

    [Fact]
    public void Dropping_through_one_way_platform_uses_air_acceleration_immediately()
    {
        var w = Build(Room);
        w.Run(30, Idle);
        w.Tick(new InputSnapshot { MoveX = 1, Down = true, JumpHeld = true });
        Assert.Equal(Tuning.AirAccel * Tuning.Dt, w.Hunter.VX, 0.01);
    }

    [Fact]
    public void Down_plus_jump_while_straddling_solid_left_and_one_way_right_keeps_ground_acceleration()
    {
        var w = Build(
            "..........",
            "..........",
            "....@.....",
            "#####=====",
            "..........",
            "##########");
        w.Run(30, Idle);
        w.Run(2, Right);
        w.Run(30, Idle);

        w.Tick(new InputSnapshot { MoveX = 1, Down = true, JumpHeld = true });
        Assert.True(w.Hunter.Grounded);
        Assert.Equal(Tuning.GroundAccel * Tuning.Dt, w.Hunter.VX, 0.01f);
    }

    [Fact]
    public void Down_plus_jump_while_straddling_one_way_left_and_solid_right_keeps_ground_acceleration()
    {
        var w = Build(
            "..........",
            "..........",
            ".....@....",
            "=====#####",
            "..........",
            "##########");
        w.Run(30, Idle);
        w.Run(2, Left);
        w.Run(30, Idle);

        w.Tick(new InputSnapshot { MoveX = -1, Down = true, JumpHeld = true });
        Assert.True(w.Hunter.Grounded);
        Assert.Equal(-Tuning.GroundAccel * Tuning.Dt, w.Hunter.VX, 0.01f);
    }

    [Fact]
    public void Down_plus_jump_on_one_way_flush_with_left_solid_edge_drops_through()
    {
        var w = Build(
            "..........",
            "..........",
            "....@.....",
            "####======",
            "..........",
            "##########");
        w.Run(30, Idle);
        // Spawn at col 4 center = 270; move left 10px to X = 260 (left edge 240 flush with col 4)
        w.Run(10, new InputSnapshot { MoveX = -0.1f });
        w.Run(10, Idle);
        Assert.Equal(260f, w.Hunter.X, 0.01f);

        w.Tick(new InputSnapshot { Down = true, JumpHeld = true });
        Assert.False(w.Hunter.Grounded);
        Assert.True(w.Hunter.VY > 0);
    }

    [Fact]
    public void Down_plus_jump_on_one_way_flush_with_right_solid_edge_drops_through()
    {
        var w = Build(
            "..........",
            "..........",
            "....@.....",
            "=====#####",
            "..........",
            "##########");
        w.Run(30, Idle);
        // Spawn at col 4 center = 270; move right 10px to X = 280 (right edge 300 flush with col 4)
        w.Run(10, new InputSnapshot { MoveX = 0.1f });
        w.Run(10, Idle);
        Assert.Equal(280f, w.Hunter.X, 0.01f);

        w.Tick(new InputSnapshot { Down = true, JumpHeld = true });
        Assert.False(w.Hunter.Grounded);
        Assert.True(w.Hunter.VY > 0);
    }
}
