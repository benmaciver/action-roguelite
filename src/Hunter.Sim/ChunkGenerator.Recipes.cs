namespace Hunter.Sim;

public static partial class ChunkGenerator
{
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
        var lowRow = anchorRow - rng.Next(3, 5);
        var highRow = anchorRow - rng.Next(6, 8);
        FillOneWay(map, 5, lowRow, 6);
        FillOneWay(map, ChunkWidth - 11, lowRow, 6);
        FillOneWay(map, 12, highRow, 8);
    }

    static void BuildCoverBunkerArena(TileMap map, Random rng, int anchorRow)
    {
        FillSolid(map, 0, anchorRow, ChunkWidth, 1);

        // Three low solid cover blocks (1-2 tiles tall, easily jumpable)
        var leftCover = rng.Next(7, 10);
        var midCover = rng.Next(15, 18);
        var rightCover = rng.Next(22, 25);
        FillSolid(map, leftCover, anchorRow - 2, 2, 2);
        FillSolid(map, midCover, anchorRow - 1, 2, 1);
        FillSolid(map, rightCover, anchorRow - 2, 2, 2);

        // Overhead one-way catwalks
        FillOneWay(map, leftCover - 1, anchorRow - 4, 7);
        FillOneWay(map, midCover + 2, anchorRow - 5, 7);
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
}
