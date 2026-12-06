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
public static partial class ChunkGenerator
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
        validator ??= (map, row) => ChunkReachability.IsReachable(map, row);

        for (var attempt = 0; attempt < MaxRegenAttempts; attempt++)
        {
            var attemptSeed = unchecked(seed + attempt);
            var map = BuildChunk(attemptSeed, variant, anchorRow);
            if (validator(map, anchorRow))
                return new GeneratedChunk(map, kind, variant, anchorRow, attemptSeed);
        }

        throw new InvalidOperationException(
            $"Failed to generate reachable chunk ({kind}/{variant}) after {MaxRegenAttempts} attempts from seed {seed}.");
    }

    static TileMap BuildChunk(int seed, ChunkVariant variant, int anchorRow)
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
        for (var col = 0; col < 3; col++)
        {
            map[col, anchorRow] = Tile.Solid;
            ClearColumnAbove(map, col, anchorRow, 3);
        }
        for (var col = ChunkWidth - 3; col < ChunkWidth; col++)
        {
            map[col, anchorRow] = Tile.Solid;
            ClearColumnAbove(map, col, anchorRow, 3);
        }
    }

    static void ClearColumnAbove(TileMap map, int col, int floorRow, int height)
    {
        for (var row = Math.Max(0, floorRow - height); row < floorRow; row++)
            map[col, row] = Tile.Empty;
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
