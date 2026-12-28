using Hunter.Sim;

namespace Hunter.Tests;

public class ChunkReachabilityTests
{
    [Fact]
    public void Returns_false_when_start_anchor_has_no_floor()
    {
        var map = new TileMap(16, 18);
        for (var c = 4; c < 16; c++)
            map[c, 16] = Tile.Solid;

        Assert.False(ChunkReachability.IsReachable(map, anchorRow: 16));
    }

    [Fact]
    public void Traverses_one_way_bridge_and_jumps_from_one_way_ledge_without_dropping()
    {
        // One-way bridge over a pit, followed by a jumpable gap from the one-way bridge
        var map = new TileMap(16, 18);
        for (var c = 0; c < 3; c++) map[c, 16] = Tile.Solid;
        for (var c = 3; c < 8; c++) map[c, 16] = Tile.OneWay;
        for (var c = 11; c < 16; c++) map[c, 16] = Tile.Solid;

        Assert.True(ChunkReachability.IsReachable(map, anchorRow: 16));
    }

    [Fact]
    public void Requires_held_jump_to_clear_tall_wall()
    {
        // 4-tile-tall wall (240px) requires held jumps rather than 1-tick tap jumps
        var map = new TileMap(16, 18);
        for (var c = 0; c < 16; c++) map[c, 16] = Tile.Solid;
        for (var r = 12; r <= 15; r++) map[7, r] = Tile.Solid;

        Assert.True(ChunkReachability.IsReachable(map, anchorRow: 16));
    }

    [Fact]
    public void Requires_held_wall_kick_to_scale_tall_shaft()
    {
        var map = new TileMap(20, 18);
        for (var c = 0; c < 20; c++) map[c, 16] = Tile.Solid;
        for (var r = 4; r <= 13; r++) map[6, r] = Tile.Solid;
        for (var r = 6; r <= 15; r++) map[10, r] = Tile.Solid;

        Assert.True(ChunkReachability.IsReachable(map, anchorRow: 16));
    }

    [Fact]
    public void Requires_dropping_through_one_way_platform_to_bypass_upper_wall()
    {
        // Start on OneWay at row 12; solid wall at col 6 blocks upper path, forcing drop-through to row 15
        var map = new TileMap(16, 18);
        for (var c = 0; c <= 5; c++) map[c, 12] = Tile.OneWay;
        for (var r = 0; r <= 12; r++) map[6, r] = Tile.Solid;
        for (var c = 2; c < 16; c++) map[c, 15] = Tile.Solid;
        for (var c = 11; c < 16; c++) map[c, 12] = Tile.Solid;

        Assert.True(ChunkReachability.IsReachable(map, anchorRow: 12));
    }

    [Fact]
    public void Requires_running_left_on_one_way_platform_to_clear_overhang()
    {
        // Start at col 6 under a solid overhang; must run left on OneWay platform without dropping, then climb over
        var map = new TileMap(16, 18);
        for (var c = 2; c <= 8; c++) map[c, 16] = Tile.OneWay;
        for (var c = 5; c <= 8; c++) map[c, 13] = Tile.Solid;
        for (var r = 13; r <= 16; r++) map[9, r] = Tile.Solid;
        for (var c = 10; c < 16; c++) map[c, 16] = Tile.Solid;

        Assert.True(ChunkReachability.IsReachable(map, anchorRow: 16, startCol: 6));
    }

    [Fact]
    public void Requires_vertical_jump_in_narrow_shaft()
    {
        // 1-tile-wide shaft at col 1: must jump straight up onto OneWay platforms before moving right over col 2
        var map = new TileMap(16, 18);
        for (var c = 0; c <= 3; c++) map[c, 16] = Tile.Solid;
        for (var r = 0; r <= 16; r++) map[0, r] = Tile.Solid;
        for (var r = 11; r <= 16; r++) map[2, r] = Tile.Solid;
        map[1, 13] = Tile.OneWay;
        map[1, 10] = Tile.OneWay;
        for (var c = 7; c < 16; c++) map[c, 16] = Tile.Solid;

        Assert.True(ChunkReachability.IsReachable(map, anchorRow: 16, startCol: 1));
    }

    [Fact]
    public void Requires_grounded_run_right_before_jumping_wide_pit()
    {
        // Floor cols 0..3 with 2-tile-high ceiling at row 13; 6-tile pit cols 4..9; landing cols 10..15.
        // Jumping early at startCol=1 hits ceiling / wastes ground jump before reaching the pit edge at col 3.
        var map = new TileMap(16, 18);
        for (var c = 0; c <= 3; c++)
        {
            map[c, 16] = Tile.Solid;
            map[c, 13] = Tile.Solid;
        }
        for (var c = 10; c < 16; c++) map[c, 16] = Tile.Solid;

        Assert.True(ChunkReachability.IsReachable(map, anchorRow: 16, startCol: 1));
    }

    [Fact]
    public void Requires_jump_right_from_one_way_platform_without_dropping_or_tapping()
    {
        // OneWay ledge at cols 1..2 over a pit, followed by a 5-tile pit to a higher landing at row 14.
        // Must jump+right with held jump and Down=false directly from the OneWay ledge.
        var map = new TileMap(16, 18);
        for (var c = 1; c <= 2; c++) map[c, 16] = Tile.OneWay;
        for (var c = 8; c < 16; c++) map[c, 14] = Tile.Solid;
        for (var c = 13; c < 16; c++) map[c, 16] = Tile.Solid;

        Assert.True(ChunkReachability.IsReachable(map, anchorRow: 16, startCol: 1));
    }

    [Fact]
    public void Requires_vertical_jump_straight_up_from_narrow_one_way_pillar()
    {
        // 1-tile-wide OneWay pillar at col 5, row 16 over a pit; must jump straight up (HoldJump=true, Down=false)
        // to land on OneWay at col 5, row 13, then jump right to cols 8..15, row 16.
        var map = new TileMap(16, 18);
        map[5, 16] = Tile.OneWay;
        map[5, 13] = Tile.OneWay;
        for (var c = 8; c < 16; c++) map[c, 16] = Tile.Solid;

        Assert.True(ChunkReachability.IsReachable(map, anchorRow: 16, startCol: 5));
    }

    [Fact]
    public void Requires_preserving_double_jump_after_dropping_through_one_way_platform()
    {
        // Start on OneWay at row 10; solid wall at col 6 blocks upper path.
        // No floor below row 10 at cols 0..7; must drop through OneWay + right and save double-jump to reach cols 9..15 at row 16.
        var map = new TileMap(16, 18);
        for (var c = 0; c <= 5; c++) map[c, 10] = Tile.OneWay;
        for (var r = 0; r <= 10; r++) map[6, r] = Tile.Solid;
        for (var c = 9; c < 16; c++) map[c, 16] = Tile.Solid;
        for (var c = 13; c < 16; c++) map[c, 10] = Tile.Solid;

        Assert.True(ChunkReachability.IsReachable(map, anchorRow: 10, startCol: 1));
    }

    [Fact]
    public void Requires_running_left_to_edge_before_jumping_left_and_climbing_over()
    {
        // Start at col 6 on OneWay (cols 4..8, row 16) under a ceiling (cols 3..8, row 13) with a wall at col 9.
        // Pit at cols 2..3; landing at cols 0..1 (row 16) with OneWay ladder up to row 10 bridge over col 9.
        var map = new TileMap(16, 18);
        for (var c = 4; c <= 8; c++) map[c, 16] = Tile.OneWay;
        for (var c = 3; c <= 8; c++) map[c, 13] = Tile.Solid;
        for (var r = 13; r <= 16; r++) map[9, r] = Tile.Solid;
        for (var c = 0; c <= 1; c++) map[c, 16] = Tile.Solid;
        map[0, 13] = Tile.OneWay;
        map[0, 10] = Tile.OneWay;
        for (var c = 3; c < 16; c++) map[c, 10] = Tile.OneWay;
        for (var c = 13; c < 16; c++) map[c, 16] = Tile.Solid;

        Assert.True(ChunkReachability.IsReachable(map, anchorRow: 16, startCol: 6));
    }

    [Fact]
    public void Uses_exact_start_and_target_column_centers()
    {
        // startCol=1 has floor, col 0 is a pit: shifting spawn left by 1 tile would fail the grounded check
        var startEdgeMap = new TileMap(16, 18);
        for (var c = 1; c < 16; c++) startEdgeMap[c, 16] = Tile.Solid;
        Assert.True(ChunkReachability.IsReachable(startEdgeMap, anchorRow: 16, startCol: 1));

        // targetCol=10 is blocked by a solid wall at col 10; col 9 is reachable, col 10 is not.
        // Shifting goalX left by 1 tile (to 9.5 * T) would falsely return true.
        var blockedGoalMap = new TileMap(16, 18);
        for (var c = 0; c < 10; c++) blockedGoalMap[c, 16] = Tile.Solid;
        for (var r = 0; r <= 16; r++) blockedGoalMap[10, r] = Tile.Solid;
        Assert.False(ChunkReachability.IsReachable(blockedGoalMap, anchorRow: 16, startCol: 1, targetCol: 10));
    }

    [Fact]
    public void Requires_airborne_drift_right_without_burning_double_jump()
    {
        // Start at col 1, row 10; ceiling at cols 1..6, row 8 and overhang wall at col 6, rows 9..13.
        // Must walk/drift right under col 6 without jumping, then double-jump up to cols 8..15, row 10.
        var map = new TileMap(16, 18);
        map[1, 10] = Tile.Solid;
        for (var c = 1; c <= 6; c++) map[c, 8] = Tile.Solid;
        for (var r = 9; r <= 13; r++) map[6, r] = Tile.Solid;
        for (var c = 8; c < 16; c++) map[c, 10] = Tile.Solid;

        Assert.True(ChunkReachability.IsReachable(map, anchorRow: 10, startCol: 1));
    }

    [Fact]
    public void Requires_airborne_drift_left_without_burning_double_jump()
    {
        // Mirror of drift-right: start at col 10, row 10; wall at col 11 blocks going right until row 6 bridge.
        // Ceiling at cols 5..10, row 8 and overhang at col 5, rows 9..13.
        // Must drift left under col 5 without jumping, then double-jump left onto cols 0..3, row 10 and cross row 6 bridge.
        var map = new TileMap(16, 18);
        map[10, 10] = Tile.Solid;
        for (var r = 7; r <= 17; r++) map[11, r] = Tile.Solid;
        for (var c = 5; c <= 10; c++) map[c, 8] = Tile.Solid;
        for (var r = 9; r <= 13; r++) map[5, r] = Tile.Solid;
        for (var c = 0; c <= 3; c++) map[c, 10] = Tile.Solid;
        map[0, 7] = Tile.OneWay;
        for (var c = 2; c < 16; c++) map[c, 6] = Tile.OneWay;
        for (var c = 12; c < 16; c++) map[c, 10] = Tile.Solid;

        Assert.True(ChunkReachability.IsReachable(map, anchorRow: 10, startCol: 10));
    }

    [Fact]
    public void Requires_immediate_held_jump_right_from_single_one_way_tile()
    {
        // Single OneWay tile at (1, 16) over an 18-tile pit to col 20 (exact max jump+double-jump reach).
        // Must jump+right immediately (JumpFirstTick=true, HoldJump=true, Down=false).
        var map = new TileMap(24, 18);
        map[1, 16] = Tile.OneWay;
        for (var c = 20; c < 24; c++) map[c, 16] = Tile.Solid;

        Assert.True(ChunkReachability.IsReachable(map, anchorRow: 16, startCol: 1));
    }

    [Fact]
    public void Requires_immediate_held_jump_left_from_single_one_way_tile()
    {
        // Mirrored 18-tile pit to the left: single OneWay tile at (20, 16), landing at cols 0..1, row 16,
        // with OneWay ladder up to row 9 bridge over col 21 wall.
        var map = new TileMap(26, 18);
        map[20, 16] = Tile.OneWay;
        for (var r = 10; r <= 17; r++) map[21, r] = Tile.Solid;
        for (var c = 0; c <= 1; c++) map[c, 16] = Tile.Solid;
        map[0, 13] = Tile.OneWay;
        map[0, 10] = Tile.OneWay;
        for (var c = 2; c < 26; c++) map[c, 9] = Tile.OneWay;
        for (var c = 23; c < 26; c++) map[c, 16] = Tile.Solid;

        Assert.True(ChunkReachability.IsReachable(map, anchorRow: 16, startCol: 20));
    }

    [Fact]
    public void Requires_straight_up_held_jump_four_tiles_from_one_way_shaft()
    {
        // Open 1-tile OneWay pillar at (5, 16) and (5, 12) (4 tiles up), then high landing at cols 8..15, row 9.
        // Moving left/right on takeoff misses (5, 12); tap jump or Down=true fails to reach (5, 12).
        var map = new TileMap(16, 18);
        map[5, 16] = Tile.OneWay;
        map[5, 12] = Tile.OneWay;
        for (var c = 8; c < 16; c++) map[c, 9] = Tile.Solid;
        for (var c = 13; c < 16; c++) map[c, 16] = Tile.Solid;

        Assert.True(ChunkReachability.IsReachable(map, anchorRow: 16, startCol: 5));
    }

    [Fact]
    public void Requires_releasing_jump_after_one_way_drop_for_immediate_double_jump()
    {
        // OneWay floor cols 0..3 at row 10; col 2 wall (rows 0..8) blocks walking right (head 520 < 540).
        // Must drop through OneWay+right (Y=634 clears col 2) and immediately double-jump on tick 8 to reach row 8 (480px).
        // Waiting an extra 8 ticks to reset JumpHeld drops to Y=712, where double-jump peaks at 524px > 480px.
        var map = new TileMap(16, 18);
        for (var c = 0; c <= 3; c++) map[c, 10] = Tile.OneWay;
        for (var r = 0; r <= 8; r++) map[2, r] = Tile.Solid;
        for (var c = 4; c < 16; c++) map[c, 8] = Tile.OneWay;

        Assert.True(ChunkReachability.IsReachable(map, anchorRow: 10, startCol: 1));
    }

    [Fact]
    public void Distinguishes_leftward_and_rightward_velocity_in_state_key()
    {
        // Start at col 16, row 16; wall at col 15 (rows 14..17) and ceiling at cols 15..17, row 12 block jumping left.
        // Must jump right onto OneWay at cols 19..22, row 13 (visiting col 19 with vxDir=+1),
        // run right to col 22, then run left back across col 19 (requiring vxDir=-1 != +1) to build
        // full leftward speed and clear the 18-tile gap to col 1, row 13, then cross row 9 bridge over col 23 wall.
        var map = new TileMap(27, 18);
        for (var c = 16; c <= 17; c++) map[c, 16] = Tile.Solid;
        for (var r = 14; r <= 17; r++) map[15, r] = Tile.Solid;
        for (var c = 15; c <= 17; c++) map[c, 12] = Tile.Solid;
        for (var c = 19; c <= 22; c++) map[c, 13] = Tile.OneWay;
        for (var r = 10; r <= 17; r++) map[23, r] = Tile.Solid;
        map[1, 13] = Tile.Solid;
        map[0, 13] = Tile.Solid;
        map[0, 10] = Tile.OneWay;
        for (var c = 2; c < 27; c++) map[c, 9] = Tile.OneWay;
        for (var c = 24; c < 27; c++) map[c, 16] = Tile.Solid;

        Assert.True(ChunkReachability.IsReachable(map, anchorRow: 16, startCol: 16));
    }

    [Fact]
    public void Returns_false_when_goal_is_reached_on_2501st_dequeued_state()
    {
        const int wallCol = 52;
        const int width = 138;
        var map = new TileMap(width, 18);
        for (var c = 0; c < width; c++) map[c, 16] = Tile.Solid;
        for (var c = 3; c <= wallCol; c++) map[c, 5] = Tile.Solid;
        for (var r = 5; r <= 15; r++) map[wallCol, r] = Tile.Solid;
        for (var c = 6; c < wallCol; c++)
        {
            map[c, 13] = Tile.OneWay;
            map[c, 10] = Tile.OneWay;
            map[c, 7] = Tile.OneWay;
        }
        // Ladder at col 1
        map[1, 13] = Tile.OneWay;
        map[1, 10] = Tile.OneWay;
        map[1, 7] = Tile.OneWay;
        // Top bridge at row 4
        for (var c = 1; c <= wallCol + 1; c++) map[c, 4] = Tile.OneWay;

        Assert.False(ChunkReachability.IsReachable(map, anchorRow: 16, startCol: 6));
    }

    [Fact]
    public void Returns_false_when_only_path_dips_below_room_pit_threshold()
    {
        // Floor at row 9 (Y=540) in a 10-row map (pit threshold Y=(10+1)*60=660).
        // Wall at col 4 blocks rows 0..9 (down to Y=600), so dipping under it exceeds pitY
        // and must be rejected even though double-jump could otherwise recover to row 9.
        var map = new TileMap(12, 10);
        for (var c = 0; c <= 2; c++) map[c, 9] = Tile.Solid;
        for (var r = 0; r <= 9; r++) map[4, r] = Tile.Solid;
        for (var c = 7; c < 12; c++) map[c, 9] = Tile.Solid;

        Assert.False(ChunkReachability.IsReachable(map, anchorRow: 9, startCol: 1));
    }
}
