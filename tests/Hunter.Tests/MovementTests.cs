using Hunter.Sim;
using static Hunter.Tests.TestRoom;

namespace Hunter.Tests;

public class MovementTests
{
    static readonly string[] Flat =
    {
        "....................",
        "....................",
        "....................",
        "..@.................",
        "####################",
    };

    [Fact]
    public void Hunter_spawned_in_air_falls_and_lands_on_floor()
    {
        var w = Build(Flat);
        w.Run(120, Idle);
        Assert.True(w.Hunter.Grounded);
        Assert.Equal(4 * 60, w.Hunter.Y, 0.01); // feet rest on floor top
        Assert.Equal(0, w.Hunter.VY, 0.01);
    }

    [Fact]
    public void Holding_right_accelerates_snappily_to_top_speed_and_moves_right()
    {
        var w = Build(Flat);
        w.Run(60, Idle);
        var x0 = w.Hunter.X;
        w.Run(6, Right); // 0.1 s
        Assert.True(w.Hunter.VX > 300, $"expected snappy acceleration, got {w.Hunter.VX}");
        w.Run(30, Right);
        Assert.Equal(Tuning.RunSpeed, w.Hunter.VX, 0.01);
        Assert.True(w.Hunter.X > x0 + 100);
    }

    [Fact]
    public void Releasing_input_on_ground_stops_quickly()
    {
        var w = Build(Flat);
        w.Run(90, Right);
        w.Run(12, Idle);
        Assert.Equal(0, w.Hunter.VX, 0.01);
    }

    [Fact]
    public void Reversing_on_ground_turns_sharply()
    {
        var w = Build(Flat);
        w.Run(90, Right);
        w.Run(8, Left);
        Assert.True(w.Hunter.VX < 0);
    }

    [Fact]
    public void Hunter_is_stopped_by_walls()
    {
        var w = Build(
            "..........",
            "..........",
            "..@....#..",
            "##########");
        w.Run(180, Right);
        Assert.True(w.Hunter.X + Tuning.HunterWidth / 2 <= 7 * 60 + 0.01);
        Assert.Equal(0, w.Hunter.VX, 0.01);
    }

    [Fact]
    public void Air_drag_is_low_so_speed_is_kept_in_the_air_without_input()
    {
        var w = Build(
            "....................",
            "....................",
            "....................",
            "....................",
            "....................",
            "..@.................",
            "####################");
        w.Run(60, Right);          // up to speed, grounded
        w.Run(1, new InputSnapshot { MoveX = 1, JumpHeld = true });
        var vx = w.Hunter.VX;
        w.Run(20, new InputSnapshot { JumpHeld = true });
        Assert.False(w.Hunter.Grounded);
        Assert.True(w.Hunter.VX > vx * 0.9, $"{w.Hunter.VX} vs {vx}");
    }

    [Fact]
    public void Same_inputs_produce_identical_state()
    {
        static (float, float, float, float) Play()
        {
            var w = Build(
                "....................",
                "....................",
                "..@.................",
                "####================");
            for (var i = 0; i < 600; i++)
                w.Tick(new InputSnapshot
                {
                    MoveX = (i / 40 % 2 == 0) ? 1 : -0.5f,
                    JumpHeld = i % 70 < 20,
                    Down = i % 150 > 120,
                });
            return (w.Hunter.X, w.Hunter.Y, w.Hunter.VX, w.Hunter.VY);
        }
        Assert.Equal(Play(), Play());
    }
}
