namespace Hunter.Sim;

/// <summary>8-directional A* grid pathfinding for Drones around <see cref="Tile.Solid"/> obstacles.</summary>
internal static class DronePathfinder
{
    const float DiagonalCost = 1.4142135f;

    static readonly (int Dc, int Dr, float Cost)[] Neighbors =
    {
        (-1, 0, 1f),
        (1, 0, 1f),
        (0, -1, 1f),
        (0, 1, 1f),
        (-1, -1, DiagonalCost),
        (1, -1, DiagonalCost),
        (-1, 1, DiagonalCost),
        (1, 1, DiagonalCost),
    };

    public static List<(float X, float Y)>? FindPath(
        TileMap map, float startX, float startY, float goalX, float goalY)
    {
        var width = map.Width;
        var height = map.Height;
        if (width <= 0 || height <= 0) return null;

        var startCol = Math.Clamp((int)Math.Floor(startX / Tuning.TileSize), 0, width - 1);
        var startRow = Math.Clamp((int)Math.Floor(startY / Tuning.TileSize), 0, height - 1);
        var goalCol = Math.Clamp((int)Math.Floor(goalX / Tuning.TileSize), 0, width - 1);
        var goalRow = Math.Clamp((int)Math.Floor(goalY / Tuning.TileSize), 0, height - 1);

        if (map[startCol, startRow] == Tile.Solid || map[goalCol, goalRow] == Tile.Solid)
            return null;

        if (startCol == goalCol && startRow == goalRow)
            return new List<(float X, float Y)> { (TileCenter(goalCol), TileCenter(goalRow)) };

        var total = width * height;
        var gScore = new float[total];
        Array.Fill(gScore, float.PositiveInfinity);
        var parent = new int[total];
        Array.Fill(parent, -1);

        var startIdx = startRow * width + startCol;
        var goalIdx = goalRow * width + goalCol;
        gScore[startIdx] = 0f;

        var open = new PriorityQueue<int, float>();
        open.Enqueue(startIdx, Heuristic(startCol, startRow, goalCol, goalRow));

        while (open.Count > 0)
        {
            var current = open.Dequeue();
            if (current == goalIdx)
                return ReconstructPath(parent, startIdx, goalIdx, width);

            var col = current % width;
            var row = current / width;
            var currentG = gScore[current];

            foreach (var (dc, dr, stepCost) in Neighbors)
            {
                var nextCol = col + dc;
                var nextRow = row + dr;
                if (nextCol < 0 || nextCol >= width || nextRow < 0 || nextRow >= height)
                    continue;
                if (map[nextCol, nextRow] == Tile.Solid)
                    continue;
                if (dc != 0 && dr != 0 && (map[col + dc, row] == Tile.Solid || map[col, row + dr] == Tile.Solid))
                    continue;

                var nextIdx = nextRow * width + nextCol;
                var tentativeG = currentG + stepCost;
                if (tentativeG >= gScore[nextIdx])
                    continue;

                gScore[nextIdx] = tentativeG;
                parent[nextIdx] = current;
                open.Enqueue(nextIdx, tentativeG + Heuristic(nextCol, nextRow, goalCol, goalRow));
            }
        }

        return null;
    }

    public static bool HasClearFlightPath(
        TileMap map, float fromX, float fromY, float toX, float toY, float halfW, float halfH)
    {
        if (Geometry2D.SegmentHitsSolid(map, new Segment(fromX, fromY, toX, toY), out _, out _))
            return false;

        var insetW = Math.Max(0f, halfW - 2f);
        var insetH = Math.Max(0f, halfH - 2f);
        return !Geometry2D.SegmentHitsSolid(map, new Segment(fromX - insetW, fromY - insetH, toX - insetW, toY - insetH), out _, out _)
            && !Geometry2D.SegmentHitsSolid(map, new Segment(fromX + insetW, fromY - insetH, toX + insetW, toY - insetH), out _, out _)
            && !Geometry2D.SegmentHitsSolid(map, new Segment(fromX - insetW, fromY + insetH, toX - insetW, toY + insetH), out _, out _)
            && !Geometry2D.SegmentHitsSolid(map, new Segment(fromX + insetW, fromY + insetH, toX + insetW, toY + insetH), out _, out _);
    }

    public static (float X, float Y) PickWaypoint(
        TileMap map, float fromX, float fromY, List<(float X, float Y)> path, float halfW, float halfH)
    {
        for (var i = path.Count - 1; i >= 0; i--)
        {
            if (HasClearFlightPath(map, fromX, fromY, path[i].X, path[i].Y, halfW, halfH))
                return path[i];
        }

        for (var i = path.Count - 1; i >= 0; i--)
        {
            if (!Geometry2D.SegmentHitsSolid(map, new Segment(fromX, fromY, path[i].X, path[i].Y), out _, out _))
                return path[i];
        }

        return path[0];
    }

    static float Heuristic(int col, int row, int goalCol, int goalRow)
    {
        var dx = Math.Abs(col - goalCol);
        var dy = Math.Abs(row - goalRow);
        return Math.Max(dx, dy) + (DiagonalCost - 1f) * Math.Min(dx, dy);
    }

    static List<(float X, float Y)> ReconstructPath(int[] parent, int startIdx, int goalIdx, int width)
    {
        var path = new List<(float X, float Y)>();
        for (var idx = goalIdx; idx != startIdx && idx >= 0; idx = parent[idx])
            path.Add((TileCenter(idx % width), TileCenter(idx / width)));
        path.Reverse();
        return path;
    }

    static float TileCenter(int index) => (index + 0.5f) * Tuning.TileSize;
}
