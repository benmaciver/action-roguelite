using Hunter.Sim;
using static Hunter.Tests.TestRoom;

namespace Hunter.Tests;

public class DronePathfindingTests
{
    [Fact]
    public void Drone_navigates_around_solid_wall_to_reach_hunter()
    {
        var w = Build(
            "................",
            ".......#........",
            ".......#........",
            ".......#........",
            "..@....#........",
            "################");
        w.Run(20, Idle);
        // Drone on right side of wall (col 11, row 3); wall spans rows 1..4 at col 7, open at row 0.
        var drone = w.SpawnDrone(11.5f * Tuning.TileSize, 3.5f * Tuning.TileSize);

        w.Run(300, Idle);

        Assert.True(drone.X < 7 * Tuning.TileSize, $"drone should navigate around the wall to the left side, got X={drone.X}");
    }

    [Fact]
    public void Drone_does_not_cut_diagonal_corners_between_solid_tiles()
    {
        var w = Build(
            "##########",
            "#..#.....#",
            "#...#....#",
            "#@..#....#",
            "##########");
        w.Run(20, Idle);
        var startX = 6.5f * Tuning.TileSize;
        var drone = w.SpawnDrone(startX, 2.5f * Tuning.TileSize);

        w.Run(120, Idle);

        Assert.Equal(startX, drone.X, 0.01f);
        Assert.Equal(0f, drone.VX, 0.01f);
        Assert.Equal(0f, drone.VY, 0.01f);
    }

    [Fact]
    public void Drone_pathfinds_through_one_way_platforms_around_solid_wall()
    {
        var w = Build(
            ".....=====......",
            ".......#........",
            ".......#........",
            ".......#........",
            "..@....#........",
            "################");
        w.Run(20, Idle);
        var drone = w.SpawnDrone(11.5f * Tuning.TileSize, 3.5f * Tuning.TileSize);

        w.Run(300, Idle);

        Assert.True(drone.X < 7 * Tuning.TileSize, $"drone should fly through Air Platform around wall, got X={drone.X}");
    }

    [Fact]
    public void Drone_keeps_moving_along_path_even_within_preferred_range_when_wall_blocks_los()
    {
        var w = Build(
            "............",
            ".....#......",
            ".....#......",
            ".....#......",
            "...#.#......",
            "..@..#......",
            "############");
        w.Run(20, Idle);
        // Hunter at X=150, Drone at X=390 -> distance 240 < DronePreferredRange (260),
        // but solid wall at col 5 blocks line of sight.
        var drone = w.SpawnDrone(6.5f * Tuning.TileSize, 4.5f * Tuning.TileSize);

        w.Run(300, Idle);

        Assert.True(drone.X < 5 * Tuning.TileSize, $"drone should move around wall despite starting within preferred range, got X={drone.X}");
    }

    [Fact]
    public void Drone_steers_around_l_shaped_corner_without_clipping()
    {
        var w = Build(
            "................",
            "....######......",
            "....#...........",
            "....#...........",
            "..@.#...........",
            "################");
        w.Run(20, Idle);
        var drone = w.SpawnDrone(7.5f * Tuning.TileSize, 3.5f * Tuning.TileSize);

        w.Run(420, Idle);

        Assert.True(drone.X < 4 * Tuning.TileSize, $"drone should round both corners to reach hunter, got X={drone.X}");
    }

    [Fact]
    public void Drone_repaths_when_hunter_moves_and_resumes_hover_when_los_opens()
    {
        var w = Build(
            "................",
            ".......#........",
            ".......#........",
            "................",
            "..@.............",
            "################");
        w.Run(20, Idle);
        var drone = w.SpawnDrone(10.5f * Tuning.TileSize, 2.5f * Tuning.TileSize);

        // Let drone start pathfinding left over the wall
        w.Run(30, Idle);
        Assert.True(drone.VX < 0f, "drone should initially fly left toward hunter");

        // Hunter runs right underneath the wall to the right side of the arena
        w.Run(90, Right);
        Assert.True(w.Hunter.X > 9 * Tuning.TileSize, "hunter should have crossed to the right side");

        // Drone re-computes path (~15 ticks), turns around, and settles at preferred range with clear LOS
        w.Run(180, Idle);
        Assert.True(drone.X > 7 * Tuning.TileSize, $"drone should re-path to follow hunter to the right side, got X={drone.X}");

        var dx = w.Hunter.X - drone.X;
        var dy = (w.Hunter.Y - Tuning.HunterHeight * 1.3f) - (drone.Y - drone.Height / 2f);
        var dist = MathF.Sqrt(dx * dx + dy * dy);
        Assert.True(dist <= Tuning.DronePreferredRange + 15f, $"drone should settle near preferred range, got dist={dist}");
    }

    [Fact]
    public void Drone_hovers_in_place_when_no_path_to_hunter_exists()
    {
        var w = Build(
            ".....#..........",
            ".....#..........",
            ".....#..........",
            ".....#..........",
            ".@...#..........",
            "################");
        w.Run(20, Idle);
        var startX = 8f * Tuning.TileSize;
        var startY = 3f * Tuning.TileSize;
        var drone = w.SpawnDrone(startX, startY);

        w.Run(90, Idle);

        Assert.Equal(startX, drone.X, 0.01f);
        Assert.Equal(startY, drone.Y, 0.01f);
        Assert.Equal(0f, drone.VX, 0.01f);
        Assert.Equal(0f, drone.VY, 0.01f);
    }

    [Fact]
    public void Drone_hovers_at_preferred_range_when_hunter_is_under_low_ceiling()
    {
        var w = Build(
            "################",
            "................",
            "..@.............",
            "################");
        w.Run(20, Idle);
        var drone = w.SpawnDrone(11.5f * Tuning.TileSize, 2.5f * Tuning.TileSize);

        w.Run(180, Idle);

        var dx = w.Hunter.X - drone.X;
        var dy = (w.Hunter.Y - Tuning.HunterHeight / 2f) - (drone.Y - drone.Height / 2f);
        var dist = MathF.Sqrt(dx * dx + dy * dy);
        Assert.Null(drone.Path);
        Assert.InRange(dist, Tuning.DronePreferredRange - 30f, Tuning.DronePreferredRange + 15f);
    }

    [Fact]
    public void Drone_repaths_every_drone_repath_interval_ticks()
    {
        var w = Build(
            "................",
            ".......#........",
            ".......#........",
            ".......#........",
            "..@....#........",
            "################");
        w.Run(20, Idle);
        var drone = w.SpawnDrone(11.5f * Tuning.TileSize, 3.5f * Tuning.TileSize);

        // Tick 0 computes initial path.
        w.Tick(Idle);
        var initialPath = drone.Path;
        Assert.NotNull(initialPath);

        // Next DroneRepathInterval - 1 ticks should reuse the existing path.
        w.Run(Tuning.DroneRepathInterval - 1, Idle);
        Assert.Same(initialPath, drone.Path);

        // Tick DroneRepathInterval should recompute the path.
        w.Tick(Idle);
        Assert.NotSame(initialPath, drone.Path);
    }
}
