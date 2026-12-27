using Hunter.Sim;

namespace Hunter.Tests;

public class CollisionTests
{
    static readonly float TileSize = Tuning.TileSize;
    static readonly float HalfW = Tuning.HunterWidth / 2f;
    static readonly float HunterH = Tuning.HunterHeight;

    static TileMap ParseMap(params string[] rows) => TileMap.Parse(rows, out _);

    [Fact]
    public void Map_and_SetMap_swap_the_active_tile_map()
    {
        var first = ParseMap("...");
        var second = ParseMap("###");
        var collision = new Collision(first);

        Assert.Same(first, collision.Map);

        collision.SetMap(second);

        Assert.Same(second, collision.Map);
    }

    [Fact]
    public void MoveBodyX_stops_flush_against_solid_wall_right_and_left()
    {
        var map = ParseMap(
            "#...#",
            "#...#",
            "#####");
        var collision = new Collision(map);
        var feetY = 2 * TileSize;

        // Move right into wall at col 4 (x = 240)
        var (rightX, rightVx) = collision.MoveBodyX(4 * TileSize - HalfW - 2f, feetY, 300f, HalfW, HunterH);
        Assert.Equal(4 * TileSize - HalfW, rightX, 0.01f);
        Assert.Equal(0f, rightVx);

        // Move left into wall at col 0 (right edge x = 60)
        var (leftX, leftVx) = collision.MoveBodyX(TileSize + HalfW + 2f, feetY, -300f, HalfW, HunterH);
        Assert.Equal(TileSize + HalfW, leftX, 0.01f);
        Assert.Equal(0f, leftVx);
    }

    [Fact]
    public void MoveBodyY_lands_on_solid_floor_and_stops_at_solid_ceiling()
    {
        var map = ParseMap(
            "#####",
            ".....",
            ".....",
            "#####");
        var collision = new Collision(map);
        var centerX = 2.5f * TileSize;

        var (floorY, floorVy, grounded) = collision.MoveBodyY(centerX, 3 * TileSize - 2f, 300f, HalfW, HunterH, allowOneWay: true);
        Assert.Equal(3 * TileSize, floorY, 0.01f);
        Assert.Equal(0f, floorVy);
        Assert.True(grounded);

        var (ceilY, ceilVy, ceilGrounded) = collision.MoveBodyY(centerX, TileSize + HunterH + 2f, -300f, HalfW, HunterH, allowOneWay: true);
        Assert.Equal(TileSize + HunterH, ceilY, 0.01f);
        Assert.Equal(0f, ceilVy);
        Assert.False(ceilGrounded);
    }

    [Fact]
    public void MoveBodyY_handles_air_platform_landing_drop_through_and_jump_through()
    {
        var map = ParseMap(
            ".....",
            ".....",
            "=====",
            ".....",
            "#####");
        var collision = new Collision(map);
        var centerX = 2.5f * TileSize;
        var platformTop = 2 * TileSize;

        // Landing from above with allowOneWay: true
        var (landY, landVy, grounded) = collision.MoveBodyY(centerX, platformTop - 2f, 300f, HalfW, HunterH, allowOneWay: true);
        Assert.Equal(platformTop, landY, 0.01f);
        Assert.Equal(0f, landVy);
        Assert.True(grounded);

        // Drop-through with allowOneWay: false
        var (dropY, dropVy, dropGrounded) = collision.MoveBodyY(centerX, platformTop - 2f, 300f, HalfW, HunterH, allowOneWay: false);
        Assert.Equal(platformTop - 2f + 300f * Tuning.Dt, dropY, 0.01f);
        Assert.Equal(300f, dropVy);
        Assert.False(dropGrounded);

        // Moving downward from already inside platform (below surface) passes through
        var (insideY, insideVy, insideGrounded) = collision.MoveBodyY(centerX, platformTop + 5f, 300f, HalfW, HunterH, allowOneWay: true);
        Assert.Equal(platformTop + 5f + 300f * Tuning.Dt, insideY, 0.01f);
        Assert.Equal(300f, insideVy);
        Assert.False(insideGrounded);

        // Jumping up through Air Platform passes freely
        var (upY, upVy, upGrounded) = collision.MoveBodyY(centerX, platformTop + HunterH + 2f, -300f, HalfW, HunterH, allowOneWay: true);
        Assert.Equal(platformTop + HunterH + 2f - 300f * Tuning.Dt, upY, 0.01f);
        Assert.Equal(-300f, upVy);
        Assert.False(upGrounded);
    }

    [Fact]
    public void TryCornerCorrect_nudges_left_or_right_within_tolerance()
    {
        // Solid overhang at col 2, row 0; open air at cols 1 and 3.
        var map = ParseMap(
            "..#..",
            ".....",
            "#####");
        var collision = new Collision(map);
        var feetY = 2 * TileSize;

        // Right edge overlaps col 2 (x = 120) by 6px -> nudges left to 120 - HalfW = 100
        var leftCorrected = collision.TryCornerCorrect(2 * TileSize - HalfW + 6f, feetY, HalfW, HunterH, ceilingRow: 0);
        Assert.NotNull(leftCorrected);
        Assert.Equal(2 * TileSize - HalfW, leftCorrected.Value, 0.01f);

        // Left edge overlaps col 2 right edge (x = 180) by 6px -> nudges right to 180 + HalfW = 200
        var rightCorrected = collision.TryCornerCorrect(3 * TileSize + HalfW - 6f, feetY, HalfW, HunterH, ceilingRow: 0);
        Assert.NotNull(rightCorrected);
        Assert.Equal(3 * TileSize + HalfW, rightCorrected.Value, 0.01f);
    }

    [Fact]
    public void TryCornerCorrect_returns_null_when_overlap_exceeds_tolerance_or_side_is_blocked()
    {
        var openMap = ParseMap(
            "..#..",
            ".....",
            "#####");
        var openCollision = new Collision(openMap);
        var feetY = 2 * TileSize;

        // Overlap exceeds Tuning.CornerCorrectionPx (12px) by 2px
        var tooFar = openCollision.TryCornerCorrect(
            2 * TileSize - HalfW + Tuning.CornerCorrectionPx + 2f,
            feetY,
            HalfW,
            HunterH,
            ceilingRow: 0);
        Assert.Null(tooFar);

        // Solid wall immediately left blocks nudge destination
        var blockedMap = ParseMap(
            ".##..",
            ".#...",
            "#####");
        var blockedCollision = new Collision(blockedMap);
        var blocked = blockedCollision.TryCornerCorrect(2 * TileSize - HalfW + 6f, feetY, HalfW, HunterH, ceilingRow: 0);
        Assert.Null(blocked);
    }

    [Fact]
    public void MoveHunterY_corner_corrects_and_continues_rising_past_ceiling_edge()
    {
        var map = ParseMap(
            "..#..",
            ".....",
            ".....",
            "#####");
        var collision = new Collision(map);
        var hunter = new HunterState
        {
            X = 2 * TileSize - HalfW + 6f,
            Y = TileSize + HunterH + 2f,
            VY = -300f,
        };

        collision.MoveHunterY(hunter, allowOneWay: true);

        Assert.Equal(2 * TileSize - HalfW, hunter.X, 0.01f);
        Assert.Equal(-300f, hunter.VY);
        Assert.Equal(TileSize + HunterH + 2f - 300f * Tuning.Dt, hunter.Y, 0.01f);
        Assert.False(hunter.Grounded);
    }

    [Fact]
    public void TouchingWall_reports_left_right_none_and_ignores_air_platforms()
    {
        var map = ParseMap(
            "#...#",
            "#...#",
            "#####");
        var collision = new Collision(map);
        var feetY = 2 * TileSize;

        Assert.Equal(-1, collision.TouchingWall(TileSize + HalfW, feetY, HalfW, HunterH));
        Assert.Equal(1, collision.TouchingWall(4 * TileSize - HalfW, feetY, HalfW, HunterH));
        Assert.Equal(0, collision.TouchingWall(2.5f * TileSize, feetY, HalfW, HunterH));

        var oneWayMap = ParseMap(
            "=...=",
            "=...=",
            "#####");
        var oneWayCollision = new Collision(oneWayMap);
        Assert.Equal(0, oneWayCollision.TouchingWall(TileSize + HalfW, feetY, HalfW, HunterH));
        Assert.Equal(0, oneWayCollision.TouchingWall(4 * TileSize - HalfW, feetY, HalfW, HunterH));
    }

    [Fact]
    public void StandingOnlyOnOneWay_handles_one_way_solid_straddling_empty_and_flush_edges()
    {
        var map = ParseMap(
            ".......",
            "##==.#.");
        var collision = new Collision(map);
        var feetY = TileSize;

        // Pure Air Platform (col 2-3)
        Assert.True(collision.StandingOnlyOnOneWay(2.5f * TileSize, feetY, HalfW));
        // Pure solid (col 0-1)
        Assert.False(collision.StandingOnlyOnOneWay(TileSize, feetY, HalfW));
        // Straddling solid (col 1) and Air Platform (col 2)
        Assert.False(collision.StandingOnlyOnOneWay(2 * TileSize, feetY, HalfW));
        // Flush with left solid edge (left edge at col 2 start = 120)
        Assert.True(collision.StandingOnlyOnOneWay(2 * TileSize + HalfW, feetY, HalfW));
        // Empty air (col 4)
        Assert.False(collision.StandingOnlyOnOneWay(4.5f * TileSize, feetY, HalfW));
        // Straddling Air Platform (col 3) and empty air (col 4)
        Assert.True(collision.StandingOnlyOnOneWay(4 * TileSize, feetY, HalfW));
    }
}
