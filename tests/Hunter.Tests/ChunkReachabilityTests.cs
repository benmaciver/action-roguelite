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
}
