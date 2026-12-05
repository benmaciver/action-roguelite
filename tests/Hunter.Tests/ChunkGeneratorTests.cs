using Hunter.Sim;

namespace Hunter.Tests;

public class ChunkGeneratorTests
{
    [Fact]
    public void Reachability_check_passes_walkable_chunk_and_rejects_walled_chunk()
    {
        var walkable = new TileMap(32, 18);
        for (var c = 0; c < 32; c++)
            walkable[c, 16] = Tile.Solid;

        Assert.True(ChunkReachability.IsReachable(walkable, anchorRow: 16));

        var blocked = new TileMap(32, 18);
        for (var c = 0; c < 32; c++)
            blocked[c, 16] = Tile.Solid;
        for (var r = 0; r < 16; r++)
            blocked[16, r] = Tile.Solid;

        Assert.False(ChunkReachability.IsReachable(blocked, anchorRow: 16));
    }

    [Fact]
    public void Reachability_check_handles_pits_one_way_platforms_and_wall_kick_shafts()
    {
        // Jumpable pit with a one-way platform bridge
        var pitAndPlatform = new TileMap(32, 18);
        for (var c = 0; c < 10; c++) pitAndPlatform[c, 16] = Tile.Solid;
        for (var c = 14; c < 18; c++) pitAndPlatform[c, 14] = Tile.OneWay;
        for (var c = 22; c < 32; c++) pitAndPlatform[c, 16] = Tile.Solid;
        Assert.True(ChunkReachability.IsReachable(pitAndPlatform, anchorRow: 16));

        // Wall-kick shaft: tall wall at col 18 requiring wall-kicks between col 14 and col 18
        var shaft = new TileMap(32, 18);
        for (var c = 0; c < 32; c++) shaft[c, 16] = Tile.Solid;
        for (var r = 6; r <= 12; r++) shaft[13, r] = Tile.Solid;
        for (var r = 8; r <= 15; r++) shaft[18, r] = Tile.Solid;
        Assert.True(ChunkReachability.IsReachable(shaft, anchorRow: 16));

        // Unjumpable wide pit (cols 4..27 open)
        var widePit = new TileMap(32, 18);
        for (var c = 0; c < 4; c++) widePit[c, 16] = Tile.Solid;
        for (var c = 28; c < 32; c++) widePit[c, 16] = Tile.Solid;
        Assert.False(ChunkReachability.IsReachable(widePit, anchorRow: 16));
    }

    [Fact]
    public void Chunk_generator_creates_32x18_chunk_with_matching_anchors_and_deterministic_seed()
    {
        var c1 = ChunkGenerator.Generate(seed: 42, ChunkKind.Arena, ChunkVariant.Tiered);
        var c2 = ChunkGenerator.Generate(seed: 42, ChunkKind.Arena, ChunkVariant.Tiered);

        Assert.Equal(32, c1.Map.Width);
        Assert.Equal(18, c1.Map.Height);
        Assert.Equal(c1.AnchorRow, c2.AnchorRow);

        // Left and right anchors have solid floor at AnchorRow with clear headroom above
        for (var col = 0; col < 3; col++)
        {
            Assert.Equal(Tile.Solid, c1.Map[col, c1.AnchorRow]);
            Assert.Equal(Tile.Empty, c1.Map[col, c1.AnchorRow - 1]);
            Assert.Equal(Tile.Empty, c1.Map[col, c1.AnchorRow - 2]);
        }
        for (var col = 29; col < 32; col++)
        {
            Assert.Equal(Tile.Solid, c1.Map[col, c1.AnchorRow]);
            Assert.Equal(Tile.Empty, c1.Map[col, c1.AnchorRow - 1]);
            Assert.Equal(Tile.Empty, c1.Map[col, c1.AnchorRow - 2]);
        }

        // Same seed produces identical tile layout
        for (var r = 0; r < 18; r++)
            for (var c = 0; c < 32; c++)
                Assert.Equal(c1.Map[c, r], c2.Map[c, r]);

        Assert.True(ChunkReachability.IsReachable(c1.Map, c1.AnchorRow));
    }

    [Fact]
    public void All_arena_and_traversal_variants_are_reachable_and_distinct()
    {
        var variants = ChunkGenerator.ArenaVariants
            .Select(v => (ChunkKind.Arena, v))
            .Concat(ChunkGenerator.TraversalVariants.Select(v => (ChunkKind.Traversal, v)))
            .ToArray();

        var maps = new List<TileMap>();
        foreach (var (kind, variant) in variants)
        {
            var chunk = ChunkGenerator.Generate(seed: 100, kind, variant);
            Assert.True(ChunkReachability.IsReachable(chunk.Map, chunk.AnchorRow),
                $"Expected {kind}/{variant} to be reachable.");
            maps.Add(chunk.Map);
        }

        // Every variant produces a distinct tile layout
        for (var i = 0; i < maps.Count; i++)
            for (var j = i + 1; j < maps.Count; j++)
                Assert.False(MapsEqual(maps[i], maps[j]),
                    $"Variants {variants[i]} and {variants[j]} produced identical maps.");
    }

    [Fact]
    public void Failed_chunk_regenerates_with_next_seed_value()
    {
        var attempts = 0;
        var seenSeeds = new HashSet<int>();
        var chunk = ChunkGenerator.Generate(seed: 50, ChunkKind.Arena, ChunkVariant.Tiered,
            validator: (map, row) =>
            {
                attempts++;
                return attempts >= 3 && ChunkReachability.IsReachable(map, row);
            });

        Assert.Equal(3, attempts);
        Assert.Equal(52, chunk.SeedUsed);
    }

    [Fact]
    public void Room_generator_stitches_three_chunks_with_arena_and_no_adjacent_duplicate_variants()
    {
        var r1 = RoomGenerator.Generate(seed: 12345);
        var r2 = RoomGenerator.Generate(seed: 12345);

        Assert.Equal(96, r1.Map.Width);
        Assert.Equal(18, r1.Map.Height);
        Assert.Equal(3, r1.Chunks.Count);
        Assert.Contains(r1.Chunks, c => c.Kind == ChunkKind.Arena);

        for (var i = 0; i < r1.Chunks.Count - 1; i++)
        {
            Assert.Equal(r1.Chunks[i].AnchorRow, r1.Chunks[i + 1].AnchorRow);
            if (r1.Chunks[i].Kind == ChunkKind.Arena && r1.Chunks[i + 1].Kind == ChunkKind.Arena)
                Assert.NotEqual(r1.Chunks[i].Variant, r1.Chunks[i + 1].Variant);
        }

        // Portal is at the right end of the last chunk
        Assert.True(r1.Portal.X > (96 - 3) * Tuning.TileSize);
        Assert.Equal(r1.Spawn.Y, r1.Portal.Y);

        // Same seed reproduces identical room
        Assert.True(MapsEqual(r1.Map, r2.Map));
        Assert.Equal(r1.Spawn, r2.Spawn);
        Assert.Equal(r1.Portal, r2.Portal);
        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(r1.Chunks[i].Kind, r2.Chunks[i].Kind);
            Assert.Equal(r1.Chunks[i].Variant, r2.Chunks[i].Variant);
        }
    }

    [Fact]
    public void Generated_room_is_playable_in_SimulationWorld_end_to_end()
    {
        var room = RoomGenerator.Generate(seed: 777);
        var world = new SimulationWorld(room.Map, room.Spawn);
        for (var i = 0; i < 5; i++) world.Tick(default);

        Assert.True(world.Hunter.Grounded);
        Assert.Equal(room.Spawn.X, world.Hunter.X);
        Assert.Equal(room.Spawn.Y, world.Hunter.Y);

        var anchorRow = room.Chunks[0].AnchorRow;
        Assert.True(ChunkReachability.IsReachable(room.Map, anchorRow));
    }

    [Fact]
    public void Many_seed_test_validates_reachability_anchors_arena_count_and_no_adjacent_same_variant()
    {
        for (var seed = 1; seed <= 60; seed++)
        {
            var room = RoomGenerator.Generate(seed);
            var anchorRow = room.Chunks[0].AnchorRow;

            Assert.Equal(96, room.Map.Width);
            Assert.Equal(18, room.Map.Height);
            Assert.Contains(room.Chunks, c => c.Kind == ChunkKind.Arena);

            for (var i = 0; i < room.Chunks.Count; i++)
            {
                Assert.Equal(anchorRow, room.Chunks[i].AnchorRow);
                Assert.True(ChunkReachability.IsReachable(room.Chunks[i].Map, anchorRow),
                    $"Seed {seed} chunk {i} ({room.Chunks[i].Kind}/{room.Chunks[i].Variant}) failed reachability.");

                if (i > 0 && room.Chunks[i - 1].Kind == ChunkKind.Arena && room.Chunks[i].Kind == ChunkKind.Arena)
                    Assert.NotEqual(room.Chunks[i - 1].Variant, room.Chunks[i].Variant);
            }

            Assert.True(ChunkReachability.IsReachable(room.Map, anchorRow),
                $"Seed {seed} full 96x18 room failed end-to-end reachability.");
        }
    }

    static bool MapsEqual(TileMap a, TileMap b)
    {
        if (a.Width != b.Width || a.Height != b.Height) return false;
        for (var r = 0; r < a.Height; r++)
            for (var c = 0; c < a.Width; c++)
                if (a[c, r] != b[c, r]) return false;
        return true;
    }
}
