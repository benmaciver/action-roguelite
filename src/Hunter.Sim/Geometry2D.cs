namespace Hunter.Sim;

internal readonly record struct Aabb(float MinX, float MinY, float MaxX, float MaxY)
{
    public static Aabb FromBottomCenter(float centerX, float bottomY, float halfWidth, float height) =>
        new(centerX - halfWidth, bottomY - height, centerX + halfWidth, bottomY);
}

internal readonly record struct Segment(float StartX, float StartY, float EndX, float EndY)
{
    public float DeltaX => EndX - StartX;
    public float DeltaY => EndY - StartY;
    public float Length => MathF.Sqrt(DeltaX * DeltaX + DeltaY * DeltaY);

    public (float X, float Y) PointAt(float t) => (StartX + DeltaX * t, StartY + DeltaY * t);
}

internal static class Geometry2D
{
    public static bool BoxesOverlap(Aabb a, Aabb b) =>
        a.MinX < b.MaxX && a.MaxX > b.MinX && a.MinY < b.MaxY && a.MaxY > b.MinY;

    public static bool SegmentHitsBox(Segment segment, Aabb box, out float tEnter)
    {
        tEnter = 0f;
        var tExit = 1f;
        if (!ClipAxis(segment.StartX, segment.DeltaX, box.MinX, box.MaxX, ref tEnter, ref tExit)) return false;
        if (!ClipAxis(segment.StartY, segment.DeltaY, box.MinY, box.MaxY, ref tEnter, ref tExit)) return false;
        return tEnter <= tExit;
    }

    /// <summary>Samples the segment finely (finer than a tile); only solid tiles block, one-way platforms never do.</summary>
    public static bool SegmentHitsSolid(TileMap map, Segment segment, out float hitX, out float hitY) =>
        SegmentHitsTile(map, segment, includeOneWay: false, out hitX, out hitY);

    /// <summary>Samples the segment finely; stops on solid tiles and optionally Air Platforms (<see cref="Tile.OneWay"/>).</summary>
    public static bool SegmentHitsTile(TileMap map, Segment segment, bool includeOneWay, out float hitX, out float hitY)
    {
        var dx = segment.DeltaX;
        var dy = segment.DeltaY;
        var steps = Math.Max(1, (int)MathF.Ceiling(segment.Length / 8f));
        for (var step = 1; step <= steps; step++)
        {
            var fraction = (float)step / steps;
            var sampleX = segment.StartX + dx * fraction;
            var sampleY = segment.StartY + dy * fraction;
            var col = (int)Math.Floor(sampleX / Tuning.TileSize);
            var row = (int)Math.Floor(sampleY / Tuning.TileSize);
            var tile = map[col, row];
            if (tile == Tile.Solid || (includeOneWay && tile == Tile.OneWay))
            {
                hitX = sampleX;
                hitY = sampleY;
                return true;
            }
        }
        hitX = segment.EndX;
        hitY = segment.EndY;
        return false;
    }

    static bool ClipAxis(float start, float delta, float min, float max, ref float tEnter, ref float tExit)
    {
        if (MathF.Abs(delta) < 1e-6f) return start >= min && start <= max;
        var inv = 1f / delta;
        var t0 = (min - start) * inv;
        var t1 = (max - start) * inv;
        if (t0 > t1) (t0, t1) = (t1, t0);
        if (t0 > tEnter) tEnter = t0;
        if (t1 < tExit) tExit = t1;
        return tEnter <= tExit;
    }
}
