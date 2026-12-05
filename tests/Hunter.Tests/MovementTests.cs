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

    [Fact]
    public void Hunter_is_stopped_by_right_map_boundary()
    {
        var w = Build(
            "....",
            "..@.",
            ".###");
        w.Run(120, Right);
        Assert.Equal(4 * Tuning.TileSize - Tuning.HunterWidth / 2f, w.Hunter.X, 0.01);
        Assert.Equal(0, w.Hunter.VX, 0.01);
    }

    [Fact]
    public void Hunter_is_stopped_by_left_wall_at_foot_level()
    {
        var w = Build(
            "..........",
            "..........",
            ".#..@.....",
            "##########");
        w.Run(120, Left);
        Assert.Equal(2 * Tuning.TileSize + Tuning.HunterWidth / 2f, w.Hunter.X, 0.01);
        Assert.Equal(0, w.Hunter.VX, 0.01);
    }

    [Fact]
    public void Air_overspeed_in_same_direction_as_input_uses_gentle_air_drag()
    {
        var w = Build(
            "....................",
            "....................",
            "....................",
            "....................",
            "....................",
            "..@.................",
            "####################");
        w.Run(60, Right); // at RunSpeed
        w.Run(1, new InputSnapshot { MoveX = 1, JumpHeld = true });
        w.Run(2, new InputSnapshot { MoveX = 1, JumpHeld = true });
        // Shoot left to boost rightward speed above RunSpeed
        w.Tick(new InputSnapshot { MoveX = 1, JumpHeld = true, Fire = true, AimX = -1, AimY = 0 });
        var vxAfterShot = w.Hunter.VX;
        Assert.True(vxAfterShot > Tuning.RunSpeed + 50f, $"Expected overspeed, got {vxAfterShot}");

        // Continue holding right in mid-air: should decay gently via AirDrag, not snap down via AirAccel
        w.Run(10, new InputSnapshot { MoveX = 1, JumpHeld = true });
        var drop = vxAfterShot - w.Hunter.VX;
        Assert.True(drop < Tuning.AirAccel * 10 * Tuning.Dt * 0.5f,
            $"Expected gentle AirDrag decay, dropped by {drop}");
    }

    [Fact]
    public void Tile_map_without_spawn_marker_defaults_spawn_to_half_tile_from_top_left()
    {
        TileMap.Parse(["....", "####"], out var spawn);
        Assert.Equal(30f, spawn.X, 0.01);
        Assert.Equal(0f, spawn.Y, 0.01);
    }

    [Fact]
    public void Hunter_right_edge_never_penetrates_solid_wall_while_pushing_right()
    {
        var w = Build(
            "..........",
            "..........",
            "..@....#..",
            "##########");
        w.Run(20, Idle);
        var wallLeft = 7 * Tuning.TileSize;
        var maxCenterX = wallLeft - Tuning.HunterWidth / 2f;
        for (var i = 0; i < 180; i++)
        {
            w.Tick(Right);
            Assert.True(w.Hunter.X <= maxCenterX + 0.01f,
                $"tick {i}: hunter X={w.Hunter.X} penetrated wall (max {maxCenterX})");
        }
        Assert.Equal(maxCenterX, w.Hunter.X, 0.01f);
        Assert.Equal(0, w.Hunter.VX, 0.01f);
    }

    [Fact]
    public void Moving_horizontally_immediately_after_ceiling_bonk_is_not_blocked_by_ceiling()
    {
        var w = Build(
            "..........",
            "..........",
            "..####....",
            "..........",
            "..........",
            "...@......",
            "##########");
        w.Run(30, Idle);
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
        Assert.True(bonked, "expected hunter to bonk ceiling at row 2");

        var xBefore = w.Hunter.X;
        w.Tick(Right);
        Assert.True(w.Hunter.VX > 0, $"expected horizontal movement under ceiling, got VX={w.Hunter.VX}");
        Assert.True(w.Hunter.X > xBefore, "expected X to advance under ceiling");
    }

    [Fact]
    public void Aim_at_exact_threshold_length_preserves_previous_aim()
    {
        var w = Build(Flat);
        w.Run(20, Idle);
        Assert.Equal((1f, 0f), w.Aim);

        w.Tick(new InputSnapshot { AimX = 0f, AimY = 0.0001f });
        Assert.Equal(1f, w.Aim.X, 0.0001f);
        Assert.Equal(0f, w.Aim.Y, 0.0001f);
    }
}
