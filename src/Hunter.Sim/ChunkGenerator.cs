namespace Hunter.Sim;

public enum ChunkKind
{
    Arena,
    Traversal,
}

public enum ChunkVariant
{
    // Arena variants
    Tiered,
    FloatingPlatforms,
    CoverBunker,
    TwinBridges,

    // Traversal variants
    WallKickShaft,
    PlatformChain,
    PitHops,
}

public sealed record GeneratedChunk(
    TileMap Map,
    ChunkKind Kind,
    ChunkVariant Variant,
    int AnchorRow,
    int SeedUsed);

/// <summary>
/// Seeded, path-first generator for 32x18 arena and traversal chunks.
/// Every chunk is validated by <see cref="ChunkReachability"/> and regenerated on failure.
/// </summary>
public static class ChunkGenerator
{
    public const int ChunkWidth = 32;
    public const int ChunkHeight = 18;
    public const int DefaultAnchorRow = 16;
    public const int MaxRegenAttempts = 32;

    public static readonly ChunkVariant[] ArenaVariants =
    {
        ChunkVariant.Tiered,
        ChunkVariant.FloatingPlatforms,
        ChunkVariant.CoverBunker,
        ChunkVariant.TwinBridges,
    };

    public static readonly ChunkVariant[] TraversalVariants =
    {
        ChunkVariant.WallKickShaft,
        ChunkVariant.PlatformChain,
        ChunkVariant.PitHops,
    };

    public static GeneratedChunk Generate(
        int seed,
        ChunkKind kind,
        ChunkVariant variant,
        int anchorRow = DefaultAnchorRow,
        Func<TileMap, int, bool>? validator = null)
    {
        validator ??= (m, r) => ChunkReachability.IsReachable(m, r);

        for (var attempt = 0; attempt < MaxRegenAttempts; attempt++)
        {
            var attemptSeed = unchecked(seed + attempt);
            var map = BuildChunk(attemptSeed, kind, variant, anchorRow);
            if (validator(map, anchorRow))
                return new GeneratedChunk(map, kind, variant, anchorRow, attemptSeed);
        }

        throw new InvalidOperationException(
            $"Failed to generate reachable chunk ({kind}/{variant}) after {MaxRegenAttempts} attempts from seed {seed}.");
    }

    static TileMap BuildChunk(int seed, ChunkKind kind, ChunkVariant variant, int anchorRow)
    {
        var rng = new Random(seed);
        var map = new TileMap(ChunkWidth, ChunkHeight);

        // 1. Place left and right anchors at the exact same floor height.
        FillSolid(map, 0, anchorRow, 3, 1);
        FillSolid(map, ChunkWidth - 3, anchorRow, 3, 1);

        // 2. Path-first generation by variant, then secondary features.
        switch (variant)
        {
            case ChunkVariant.Tiered:
                BuildTieredArena(map, rng, anchorRow);
                break;
            case ChunkVariant.FloatingPlatforms:
                BuildFloatingPlatformsArena(map, rng, anchorRow);
                break;
            case ChunkVariant.CoverBunker:
                BuildCoverBunkerArena(map, rng, anchorRow);
                break;
            case ChunkVariant.TwinBridges:
                BuildTwinBridgesArena(map, rng, anchorRow);
                break;
            case ChunkVariant.WallKickShaft:
                BuildWallKickShaftTraversal(map, rng, anchorRow);
                break;
            case ChunkVariant.PlatformChain:
                BuildPlatformChainTraversal(map, rng, anchorRow);
                break;
            case ChunkVariant.PitHops:
                BuildPitHopsTraversal(map, rng, anchorRow);
                break;
            default:
                FillSolid(map, 0, anchorRow, ChunkWidth, 1);
                break;
        }

        // Guarantee anchor floor and 3-tile headroom at both chunk edges.
        EnsureAnchors(map, anchorRow);
        return map;
    }

    static void EnsureAnchors(TileMap map, int anchorRow)
    {
        for (var c = 0; c < 3; c++)
        {
            map[c, anchorRow] = Tile.Solid;
            ClearColumnAbove(map, c, anchorRow, 3);
        }
        for (var c = ChunkWidth - 3; c < ChunkWidth; c++)
        {
            map[c, anchorRow] = Tile.Solid;
            ClearColumnAbove(map, c, anchorRow, 3);
        }
    }

    static void ClearColumnAbove(TileMap map, int col, int floorRow, int height)
    {
        for (var r = Math.Max(0, floorRow - height); r < floorRow; r++)
            map[col, r] = Tile.Empty;
    }

    static void BuildTieredArena(TileMap map, Random rng, int anchorRow)
    {
        // Base floor across the arena
        FillSolid(map, 0, anchorRow, ChunkWidth, 1);

        // Raised center tier (step-up of 2 tiles)
        var tierStart = rng.Next(8, 11);
        var tierWidth = rng.Next(10, 14);
        var tierRow = anchorRow - 2;
        FillSolid(map, tierStart, tierRow, tierWidth, 2);

        // One-way entry steps on both sides of the tier
        FillOneWay(map, tierStart - 3, anchorRow - 1, 3);
        FillOneWay(map, tierStart + tierWidth, anchorRow - 1, 3);

        // High floating one-way platforms for aerial flow
        FillOneWay(map, tierStart + 2, tierRow - 3, Math.Max(4, tierWidth - 4));
        FillOneWay(map, 4, anchorRow - 4, 4);
        FillOneWay(map, ChunkWidth - 8, anchorRow - 4, 4);
    }

    static void BuildFloatingPlatformsArena(TileMap map, Random rng, int anchorRow)
    {
        // Floor with a small central pit bridged by a one-way platform
        var pitStart = rng.Next(13, 15);
        var pitWidth = rng.Next(3, 5);
        FillSolid(map, 0, anchorRow, pitStart, 1);
        FillSolid(map, pitStart + pitWidth, anchorRow, ChunkWidth - (pitStart + pitWidth), 1);
        FillOneWay(map, pitStart - 1, anchorRow - 1, pitWidth + 2);

        // Layered floating one-way platforms
        var p1Row = anchorRow - rng.Next(3, 5);
        var p2Row = anchorRow - rng.Next(6, 8);
        FillOneWay(map, 5, p1Row, 6);
        FillOneWay(map, ChunkWidth - 11, p1Row, 6);
        FillOneWay(map, 12, p2Row, 8);
    }

    static void BuildCoverBunkerArena(TileMap map, Random rng, int anchorRow)
    {
        FillSolid(map, 0, anchorRow, ChunkWidth, 1);

        // Two or three low solid cover blocks (1-2 tiles tall, easily jumpable)
        var c1 = rng.Next(7, 10);
        var c2 = rng.Next(15, 18);
        var c3 = rng.Next(22, 25);
        FillSolid(map, c1, anchorRow - 2, 2, 2);
        FillSolid(map, c2, anchorRow - 1, 2, 1);
        FillSolid(map, c3, anchorRow - 2, 2, 2);

        // Overhead one-way catwalks
        FillOneWay(map, c1 - 1, anchorRow - 4, 7);
        FillOneWay(map, c2 + 2, anchorRow - 5, 7);
    }

    static void BuildTwinBridgesArena(TileMap map, Random rng, int anchorRow)
    {
        FillSolid(map, 0, anchorRow, ChunkWidth, 1);

        var leftBridgeCol = rng.Next(5, 7);
        var bridgeLen = rng.Next(7, 9);
        var rightBridgeCol = ChunkWidth - leftBridgeCol - bridgeLen;
        var bridgeRow = anchorRow - 3;

        FillOneWay(map, leftBridgeCol, bridgeRow, bridgeLen);
        FillOneWay(map, rightBridgeCol, bridgeRow, bridgeLen);

        // Central raised platform connecting the two bridges
        FillSolid(map, 14, anchorRow - 2, 4, 1);
        FillOneWay(map, 12, bridgeRow - 3, 8);
    }

    static void BuildWallKickShaftTraversal(TileMap map, Random rng, int anchorRow)
    {
        // Left approach and right landing
        var shaftLeft = rng.Next(11, 13);
        var shaftWidth = rng.Next(4, 6);
        var shaftRight = shaftLeft + shaftWidth;

        FillSolid(map, 0, anchorRow, shaftRight + 1, 1);
        FillSolid(map, shaftRight, anchorRow, ChunkWidth - shaftRight, 1);

        // Two vertical walls forming a wall-kick chimney; hunter climbs up and drops over the right wall
        var wallHeight = rng.Next(6, 8);
        var leftWallBottom = anchorRow - 3;
        var leftWallTop = Math.Max(4, leftWallBottom - wallHeight);
        FillSolid(map, shaftLeft, leftWallTop, 1, leftWallBottom - leftWallTop + 1);

        var rightWallTop = Math.Max(5, anchorRow - wallHeight);
        FillSolid(map, shaftRight, rightWallTop, 1, anchorRow - rightWallTop);

        // One-way safety platform on the right side for smooth descent
        FillOneWay(map, shaftRight + 2, anchorRow - 3, 4);
    }

    static void BuildPlatformChainTraversal(TileMap map, Random rng, int anchorRow)
    {
        // Wide pit crossed by staggered one-way platforms
        var pitStart = 5;
        var pitEnd = ChunkWidth - 5;
        FillSolid(map, 0, anchorRow, pitStart, 1);
        FillSolid(map, pitEnd, anchorRow, ChunkWidth - pitEnd, 1);

        var col = pitStart + 2;
        var row = anchorRow - 2;
        while (col < pitEnd - 2)
        {
            var len = rng.Next(3, 5);
            FillOneWay(map, col, row, Math.Min(len, pitEnd - col));
            col += len + rng.Next(2, 4);
            var delta = rng.Next(-2, 3);
            row = Math.Clamp(row + delta, anchorRow - 6, anchorRow - 1);
        }
    }

    static void BuildPitHopsTraversal(TileMap map, Random rng, int anchorRow)
    {
        // Three solid segments separated by two jumpable pits + optional high one-way shortcuts
        var pit1Start = rng.Next(6, 8);
        var pit1Width = rng.Next(3, 5);
        var islandStart = pit1Start + pit1Width;
        var islandWidth = rng.Next(5, 7);
        var pit2Start = islandStart + islandWidth;
        var pit2Width = rng.Next(3, 5);
        var rightStart = pit2Start + pit2Width;

        FillSolid(map, 0, anchorRow, pit1Start, 1);
        FillSolid(map, islandStart, anchorRow, islandWidth, 1);
        FillSolid(map, rightStart, anchorRow, ChunkWidth - rightStart, 1);

        // High one-way shortcut platforms above the pits
        FillOneWay(map, pit1Start, anchorRow - 3, pit1Width + 1);
        FillOneWay(map, pit2Start - 1, anchorRow - 4, pit2Width + 1);
    }

    static void FillSolid(TileMap map, int col, int row, int width, int height)
    {
        for (var r = row; r < row + height; r++)
            for (var c = col; c < col + width; c++)
                if (c >= 0 && c < map.Width && r >= 0 && r < map.Height)
                    map[c, r] = Tile.Solid;
    }

    static void FillOneWay(TileMap map, int col, int row, int width)
    {
        if (row < 0 || row >= map.Height) return;
        for (var c = col; c < col + width; c++)
            if (c >= 0 && c < map.Width)
                map[c, row] = Tile.OneWay;
    }
}
