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
    public void Exhausting_max_regen_attempts_calls_validator_exact_count_and_throws()
    {
        var attempts = 0;
        var ex = Assert.Throws<InvalidOperationException>(() =>
            ChunkGenerator.Generate(
                seed: 10,
                ChunkKind.Arena,
                ChunkVariant.Tiered,
                validator: (_, _) =>
                {
                    attempts++;
                    return false;
                }));

        Assert.Equal(ChunkGenerator.MaxRegenAttempts, attempts);
        Assert.Contains(ChunkGenerator.MaxRegenAttempts.ToString(), ex.Message);
    }

    [Fact]
    public void Solid_floor_is_single_tile_thick_and_bounds_safe_at_top_edge()
    {
        // Default anchorRow = 16: row 17 below the floor must remain empty.
        var standard = ChunkGenerator.Generate(seed: 42, ChunkKind.Arena, ChunkVariant.Tiered);
        for (var col = 0; col < ChunkGenerator.ChunkWidth; col++)
            Assert.Equal(Tile.Empty, standard.Map[col, standard.AnchorRow + 1]);

        // anchorRow = 4: Tiered places a OneWay platform at row 0 (anchorRow - 4) and clips negative rows (tierRow - 3 = -1).
        var nearTop = ChunkGenerator.Generate(
            seed: 42,
            ChunkKind.Arena,
            ChunkVariant.Tiered,
            anchorRow: 4,
            validator: (_, _) => true);
        Assert.Equal(Tile.OneWay, nearTop.Map[4, 0]);

        // anchorRow = 0: Tiered places Solid floor at row 0 and clips negative rows (tierRow = -2).
        var atTop = ChunkGenerator.Generate(
            seed: 42,
            ChunkKind.Arena,
            ChunkVariant.Tiered,
            anchorRow: 0,
            validator: (_, _) => true);
        for (var col = 0; col < ChunkGenerator.ChunkWidth; col++)
            Assert.Equal(Tile.Solid, atTop.Map[col, 0]);
    }

    [Fact]
    public void Tiered_arena_places_one_way_entry_steps_on_both_sides_of_raised_tier()
    {
        var chunk = ChunkGenerator.Generate(seed: 42, ChunkKind.Arena, ChunkVariant.Tiered);
        var map = chunk.Map;
        var stepRow = chunk.AnchorRow - 1;

        // Find the raised solid tier at stepRow (cols 8..23)
        var tierStart = Enumerable.Range(0, ChunkGenerator.ChunkWidth).First(c => map[c, stepRow] == Tile.Solid);
        var tierEnd = Enumerable.Range(tierStart, ChunkGenerator.ChunkWidth - tierStart)
            .First(c => map[c, stepRow] != Tile.Solid);

        // Both sides have 3-wide OneWay entry steps at AnchorRow - 1
        for (var c = tierStart - 3; c < tierStart; c++)
            Assert.Equal(Tile.OneWay, map[c, stepRow]);
        for (var c = tierEnd; c < tierEnd + 3; c++)
            Assert.Equal(Tile.OneWay, map[c, stepRow]);
    }

    [Fact]
    public void Floating_platforms_arena_bridges_central_pit_with_one_way_at_anchor_minus_one()
    {
        var chunk = ChunkGenerator.Generate(seed: 42, ChunkKind.Arena, ChunkVariant.FloatingPlatforms);
        var map = chunk.Map;
        var anchor = chunk.AnchorRow;

        var pitCols = Enumerable.Range(0, ChunkGenerator.ChunkWidth)
            .Where(c => map[c, anchor] == Tile.Empty)
            .ToArray();

        Assert.NotEmpty(pitCols);
        foreach (var c in pitCols)
            Assert.Equal(Tile.OneWay, map[c, anchor - 1]);
    }

    [Fact]
    public void Cover_bunker_arena_places_mid_cover_block_and_overhanging_left_catwalk()
    {
        var chunk = ChunkGenerator.Generate(seed: 42, ChunkKind.Arena, ChunkVariant.CoverBunker);
        var map = chunk.Map;
        var anchor = chunk.AnchorRow;

        // Left cover is at cols 7..9 (2 tall), mid cover at cols 15..18 (1 tall at anchorRow - 1)
        var leftCover = Enumerable.Range(7, 3).First(c => map[c, anchor - 2] == Tile.Solid);
        Assert.Contains(Enumerable.Range(15, 4), c => map[c, anchor - 1] == Tile.Solid);

        // Overhead catwalk starts 1 tile left of leftCover
        Assert.Equal(Tile.OneWay, map[leftCover - 1, anchor - 4]);
    }

    [Fact]
    public void Wall_kick_shaft_has_continuous_floor_and_left_wall_reaching_anchor_minus_three()
    {
        var chunk = ChunkGenerator.Generate(seed: 42, ChunkKind.Traversal, ChunkVariant.WallKickShaft);
        var map = chunk.Map;
        var anchor = chunk.AnchorRow;

        // Continuous solid floor across the entire chunk (no pit at shaftRight - 1)
        for (var c = 0; c < ChunkGenerator.ChunkWidth; c++)
            Assert.Equal(Tile.Solid, map[c, anchor]);

        // Left chimney wall in cols 11..12 extends down to anchorRow - 3
        var shaftLeft = Enumerable.Range(11, 2).First(c => map[c, anchor - 3] == Tile.Solid);
        Assert.Equal(Tile.Solid, map[shaftLeft, anchor - 4]);
        Assert.Equal(Tile.Empty, map[shaftLeft, anchor - 2]);
    }

    [Fact]
    public void Platform_chain_stays_above_anchor_row_and_stops_before_pit_end_margin()
    {
        // Across seeds, no OneWay platform is clamped to anchorRow or below, and col >= 25 has no platform
        for (var seed = 1; seed <= 30; seed++)
        {
            var chunk = ChunkGenerator.Generate(seed, ChunkKind.Traversal, ChunkVariant.PlatformChain);
            var map = chunk.Map;
            var anchor = chunk.AnchorRow;

            for (var c = 0; c < ChunkGenerator.ChunkWidth; c++)
            {
                Assert.NotEqual(Tile.OneWay, map[c, anchor]);
                Assert.NotEqual(Tile.OneWay, map[c, anchor + 1]);
            }

            // pitEnd is 27; loop stops while col < 25 so a new platform never starts at col 25 after a gap
            var col24HasPlatform = Enumerable.Range(0, ChunkGenerator.ChunkHeight).Any(r => map[24, r] == Tile.OneWay);
            if (!col24HasPlatform)
            {
                for (var r = 0; r < ChunkGenerator.ChunkHeight; r++)
                    Assert.Equal(Tile.Empty, map[25, r]);
            }
        }
    }

    [Fact]
    public void Pit_hops_places_shortcut_platforms_spanning_one_tile_beyond_each_pit()
    {
        var chunk = ChunkGenerator.Generate(seed: 42, ChunkKind.Traversal, ChunkVariant.PitHops);
        var map = chunk.Map;
        var anchor = chunk.AnchorRow;

        var pit1Start = Enumerable.Range(6, 3).First(c => map[c, anchor] == Tile.Empty);
        var pit1End = Enumerable.Range(pit1Start, 6).First(c => map[c, anchor] == Tile.Solid);
        var pit1Width = pit1End - pit1Start;

        // Shortcut 1 at anchor - 3 has width pit1Width + 1
        var shortcut1Width = Enumerable.Range(pit1Start, pit1Width + 2)
            .Count(c => map[c, anchor - 3] == Tile.OneWay);
        Assert.Equal(pit1Width + 1, shortcut1Width);

        var pit2Start = Enumerable.Range(pit1End, ChunkGenerator.ChunkWidth - pit1End)
            .First(c => map[c, anchor] == Tile.Empty);
        var pit2End = Enumerable.Range(pit2Start, 6).First(c => map[c, anchor] == Tile.Solid);
        var pit2Width = pit2End - pit2Start;

        // Shortcut 2 at anchor - 4 starts at pit2Start - 1 and has width pit2Width + 1
        var shortcut2Width = Enumerable.Range(pit2Start - 1, pit2Width + 2)
            .Count(c => map[c, anchor - 4] == Tile.OneWay);
        Assert.Equal(pit2Width + 1, shortcut2Width);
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

        // Spawn is at the left anchor of the first chunk; portal is at the right end of the last chunk
        Assert.Equal(90f, r1.Spawn.X);
        Assert.Equal(r1.Chunks[0].AnchorRow * 60f, r1.Spawn.Y);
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

    [Fact]
    public void Tiered_arena_places_high_floating_platforms_above_tier_and_right_edge()
    {
        var chunk = ChunkGenerator.Generate(seed: 42, ChunkKind.Arena, ChunkVariant.Tiered);
        var map = chunk.Map;
        var anchor = chunk.AnchorRow;
        var stepRow = anchor - 1;
        var tierRow = anchor - 2;

        var tierStart = Enumerable.Range(0, ChunkGenerator.ChunkWidth).First(c => map[c, stepRow] == Tile.Solid);
        var tierEnd = Enumerable.Range(tierStart, ChunkGenerator.ChunkWidth - tierStart)
            .First(c => map[c, stepRow] != Tile.Solid);
        var tierWidth = tierEnd - tierStart;
        var expectedHighWidth = Math.Max(4, tierWidth - 4);

        // Center high platform at [tierStart + 2 .. tierStart + 2 + expectedHighWidth), row = tierRow - 3
        for (var c = tierStart + 2; c < tierStart + 2 + expectedHighWidth; c++)
            Assert.Equal(Tile.OneWay, map[c, tierRow - 3]);
        Assert.Equal(Tile.Empty, map[tierStart + 1, tierRow - 3]);
        Assert.Equal(Tile.Empty, map[tierStart + 2 + expectedHighWidth, tierRow - 3]);

        // Right-edge high platform at [ChunkWidth - 8 .. ChunkWidth - 4), row = anchor - 4
        for (var c = ChunkGenerator.ChunkWidth - 8; c < ChunkGenerator.ChunkWidth - 4; c++)
            Assert.Equal(Tile.OneWay, map[c, anchor - 4]);
    }

    [Fact]
    public void Floating_platforms_arena_places_layered_low_and_high_platforms_above_floor()
    {
        var chunk = ChunkGenerator.Generate(seed: 42, ChunkKind.Arena, ChunkVariant.FloatingPlatforms);
        var map = chunk.Map;
        var anchor = chunk.AnchorRow;

        // Low platforms at cols 5..10 and (ChunkWidth - 11)..(ChunkWidth - 6), row in [anchor - 4, anchor - 3]
        var lowRow = Enumerable.Range(anchor - 4, 2).First(r => map[5, r] == Tile.OneWay);
        for (var c = 5; c < 11; c++)
            Assert.Equal(Tile.OneWay, map[c, lowRow]);
        for (var c = ChunkGenerator.ChunkWidth - 11; c < ChunkGenerator.ChunkWidth - 5; c++)
            Assert.Equal(Tile.OneWay, map[c, lowRow]);

        // High platform at cols 12..19, row in [anchor - 7, anchor - 6]
        var highRow = Enumerable.Range(anchor - 7, 2).First(r => map[12, r] == Tile.OneWay);
        for (var c = 12; c < 20; c++)
            Assert.Equal(Tile.OneWay, map[c, highRow]);
    }

    [Fact]
    public void Cover_bunker_arena_places_right_cover_block_and_right_overhead_catwalk()
    {
        var chunk = ChunkGenerator.Generate(seed: 42, ChunkKind.Arena, ChunkVariant.CoverBunker);
        var map = chunk.Map;
        var anchor = chunk.AnchorRow;

        // Right cover block in cols 22..25 is 2 tiles tall (anchor - 2 and anchor - 1)
        var rightCover = Enumerable.Range(22, 4).First(c => map[c, anchor - 2] == Tile.Solid);
        Assert.Equal(Tile.Solid, map[rightCover + 1, anchor - 2]);
        Assert.Equal(Tile.Solid, map[rightCover, anchor - 1]);

        // Right overhead catwalk starts at midCover + 2 on row anchor - 5
        var midCover = Enumerable.Range(15, 4).First(c => map[c, anchor - 1] == Tile.Solid);
        for (var c = midCover + 2; c < midCover + 9; c++)
            Assert.Equal(Tile.OneWay, map[c, anchor - 5]);
        Assert.Equal(Tile.Empty, map[midCover + 1, anchor - 5]);
    }

    [Fact]
    public void Twin_bridges_arena_places_symmetric_bridges_central_block_and_top_platform()
    {
        var chunk = ChunkGenerator.Generate(seed: 42, ChunkKind.Arena, ChunkVariant.TwinBridges);
        var map = chunk.Map;
        var anchor = chunk.AnchorRow;
        var bridgeRow = anchor - 3;

        var leftBridgeCol = Enumerable.Range(5, 2).First(c => map[c, bridgeRow] == Tile.OneWay);
        var bridgeLen = Enumerable.Range(leftBridgeCol, 10).TakeWhile(c => map[c, bridgeRow] == Tile.OneWay).Count();
        var rightBridgeCol = ChunkGenerator.ChunkWidth - leftBridgeCol - bridgeLen;

        for (var c = rightBridgeCol; c < rightBridgeCol + bridgeLen; c++)
            Assert.Equal(Tile.OneWay, map[c, bridgeRow]);

        // Central raised solid block at cols 14..17, row anchor - 2
        for (var c = 14; c < 18; c++)
            Assert.Equal(Tile.Solid, map[c, anchor - 2]);

        // Top one-way platform at cols 12..19, row bridgeRow - 3
        for (var c = 12; c < 20; c++)
            Assert.Equal(Tile.OneWay, map[c, bridgeRow - 3]);
    }

    [Fact]
    public void Wall_kick_shaft_places_right_wall_down_to_floor_and_exterior_safety_platform()
    {
        var chunk = ChunkGenerator.Generate(seed: 42, ChunkKind.Traversal, ChunkVariant.WallKickShaft);
        var map = chunk.Map;
        var anchor = chunk.AnchorRow;

        var shaftLeft = Enumerable.Range(11, 2).First(c => map[c, anchor - 3] == Tile.Solid);
        var shaftRight = Enumerable.Range(shaftLeft + 4, 2).First(c => map[c, anchor - 1] == Tile.Solid);

        // Right wall extends down to anchor - 1, and row below anchor remains Empty
        Assert.Equal(Tile.Solid, map[shaftRight, anchor - 5]);
        Assert.Equal(Tile.Solid, map[shaftRight, anchor - 1]);
        Assert.Equal(Tile.Empty, map[shaftRight, anchor + 1]);

        // Safety one-way platform is outside the shaft at [shaftRight + 2 .. shaftRight + 5], row anchor - 3
        for (var c = shaftRight + 2; c < shaftRight + 6; c++)
            Assert.Equal(Tile.OneWay, map[c, anchor - 3]);
        Assert.Equal(Tile.Empty, map[shaftRight + 1, anchor - 3]);
    }

    [Fact]
    public void Platform_chain_starts_inside_pit_above_floor_stays_within_pit_and_varies_row()
    {
        var chunk = ChunkGenerator.Generate(seed: 42, ChunkKind.Traversal, ChunkVariant.PlatformChain);
        var map = chunk.Map;
        var anchor = chunk.AnchorRow;
        const int pitStart = 5;
        const int pitEnd = ChunkGenerator.ChunkWidth - 5;

        // First platform starts at pitStart + 2 (col 7) on row anchor - 2; nothing over left/right solid ledges
        Assert.Equal(Tile.OneWay, map[pitStart + 2, anchor - 2]);
        for (var c = 0; c < pitStart; c++)
            for (var r = 0; r < ChunkGenerator.ChunkHeight; r++)
                Assert.NotEqual(Tile.OneWay, map[c, r]);
        for (var c = pitEnd; c < ChunkGenerator.ChunkWidth; c++)
            for (var r = 0; r < ChunkGenerator.ChunkHeight; r++)
                Assert.NotEqual(Tile.OneWay, map[c, r]);

        // Across seeds, verify second platform row matches expected delta direction (+delta, not -delta)
        var secondRows = new List<int>();
        for (var seed = 1; seed <= 10; seed++)
        {
            var cMap = ChunkGenerator.Generate(seed, ChunkKind.Traversal, ChunkVariant.PlatformChain).Map;
            var firstEnd = Enumerable.Range(pitStart + 2, 6).First(c => cMap[c, anchor - 2] != Tile.OneWay);
            var secondStart = Enumerable.Range(firstEnd, pitEnd - firstEnd)
                .First(c => Enumerable.Range(anchor - 6, 6).Any(r => cMap[c, r] == Tile.OneWay));
            var secondRow = Enumerable.Range(anchor - 6, 6).First(r => cMap[secondStart, r] == Tile.OneWay);
            secondRows.Add(secondRow);
        }
        // For seed 2, delta is -2 so secondRow is anchor - 4 (12), whereas row - delta would clamp to anchor - 1 (15)
        Assert.Equal(anchor - 4, secondRows[1]);

        // Across seeds, no OneWay platform may extend onto or past pitEnd (col >= 27)
        for (var seed = 1; seed <= 50; seed++)
        {
            var cMap = ChunkGenerator.Generate(seed, ChunkKind.Traversal, ChunkVariant.PlatformChain).Map;
            for (var c = pitEnd; c < ChunkGenerator.ChunkWidth; c++)
                for (var r = 0; r < ChunkGenerator.ChunkHeight; r++)
                    Assert.NotEqual(Tile.OneWay, cMap[c, r]);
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
