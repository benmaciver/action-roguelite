namespace Hunter.Sim;

public sealed record GeneratedRoom(
    TileMap Map,
    IReadOnlyList<GeneratedChunk> Chunks,
    (float X, float Y) Spawn,
    (float X, float Y) Portal);

/// <summary>
/// Generates a 96x18 bounded room from three 32x18 chunks stitched left to right.
/// Guarantees at least one arena chunk, no adjacent arena chunks sharing a variant,
/// matching anchor heights, and a deterministic layout per seed.
/// </summary>
public static class RoomGenerator
{
    public const int ChunksPerRoom = 3;
    public const int RoomWidth = ChunkGenerator.ChunkWidth * ChunksPerRoom;
    public const int RoomHeight = ChunkGenerator.ChunkHeight;

    public static GeneratedRoom Generate(int seed)
    {
        var rng = new Random(seed);
        var anchorRow = rng.Next(15, 17); // 15 or 16, shared by all 3 chunks in the room

        var kinds = new ChunkKind[ChunksPerRoom];
        var hasArena = false;
        for (var i = 0; i < ChunksPerRoom; i++)
        {
            kinds[i] = rng.Next(2) == 0 ? ChunkKind.Arena : ChunkKind.Traversal;
            if (kinds[i] == ChunkKind.Arena) hasArena = true;
        }
        if (!hasArena)
            kinds[rng.Next(ChunksPerRoom)] = ChunkKind.Arena;

        var chunks = new GeneratedChunk[ChunksPerRoom];
        for (var i = 0; i < ChunksPerRoom; i++)
        {
            var kind = kinds[i];
            var variant = PickVariant(rng, kind, i > 0 ? chunks[i - 1] : null);
            var chunkSeed = rng.Next();
            chunks[i] = ChunkGenerator.Generate(chunkSeed, kind, variant, anchorRow);
        }

        var roomMap = new TileMap(RoomWidth, RoomHeight);
        for (var i = 0; i < ChunksPerRoom; i++)
        {
            var offsetX = i * ChunkGenerator.ChunkWidth;
            var src = chunks[i].Map;
            for (var r = 0; r < RoomHeight; r++)
                for (var c = 0; c < ChunkGenerator.ChunkWidth; c++)
                    roomMap[offsetX + c, r] = src[c, r];
        }

        var spawn = (1.5f * Tuning.TileSize, anchorRow * (float)Tuning.TileSize);
        var portal = ((RoomWidth - 1.5f) * Tuning.TileSize, anchorRow * (float)Tuning.TileSize);
        return new GeneratedRoom(roomMap, chunks, spawn, portal);
    }

    static ChunkVariant PickVariant(Random rng, ChunkKind kind, GeneratedChunk? previous)
    {
        if (kind == ChunkKind.Traversal)
        {
            var pool = ChunkGenerator.TraversalVariants;
            return pool[rng.Next(pool.Length)];
        }

        var arenaPool = ChunkGenerator.ArenaVariants;
        if (previous is { Kind: ChunkKind.Arena } prev)
        {
            var filtered = arenaPool.Where(v => v != prev.Variant).ToArray();
            return filtered[rng.Next(filtered.Length)];
        }
        return arenaPool[rng.Next(arenaPool.Length)];
    }
}
