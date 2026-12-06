namespace Hunter.Sim;

internal sealed partial class WaveDirector
{
    bool TryFindSpawnPoint(EnemyKind kind, float hunterX, float hunterY, out float x, out float y)
    {
        var tileSize = Tuning.TileSize;
        var minCol = 1;
        var maxCol = _map.Width - 2;
        if (maxCol < minCol)
        {
            x = hunterX;
            y = hunterY;
            return false;
        }

        var hunterCol = (int)MathF.Floor(hunterX / tileSize);
        var minOffset = (int)MathF.Ceiling(Tuning.MinSpawnDistanceFromHunter / tileSize);
        var maxOffset = (int)MathF.Floor(Tuning.MaxSpawnDistanceFromHunter / tileSize);

        // First pass: sample around the hunter within [minOffset, maxOffset]
        for (var attempt = 0; attempt < 32; attempt++)
        {
            var dir = _rng.Next(2) == 0 ? -1 : 1;
            var dist = _rng.Next(minOffset, maxOffset + 1);
            var col = Math.Clamp(hunterCol + dir * dist, minCol, maxCol);
            if (MathF.Abs((col + 0.5f) * tileSize - hunterX) < Tuning.MinSpawnDistanceFromHunter)
                continue;
            if (TryPlaceAtColumn(kind, col, out x, out y))
                return true;
        }

        // Fallback pass: scan columns at least MinSpawnDistanceFromHunter away
        for (var attempt = 0; attempt < 32; attempt++)
        {
            var col = _rng.Next(minCol, maxCol + 1);
            if (MathF.Abs((col + 0.5f) * tileSize - hunterX) < Tuning.MinSpawnDistanceFromHunter)
                continue;
            if (TryPlaceAtColumn(kind, col, out x, out y))
                return true;
        }

        // Last resort: any valid column in the room
        for (var col = minCol; col <= maxCol; col++)
        {
            if (TryPlaceAtColumn(kind, col, out x, out y))
                return true;
        }

        x = 0;
        y = 0;
        return false;
    }

    bool TryPlaceAtColumn(EnemyKind kind, int col, out float x, out float y)
    {
        var tileSize = Tuning.TileSize;
        x = (col + 0.5f) * tileSize;

        if (kind == EnemyKind.Drone)
            return TryPlaceDrone(col, out y);

        if (kind == EnemyKind.Turret)
            return TryPlaceTurret(col, out x, out y);

        // Walker or Brute: needs solid/one-way floor and 2 tiles of empty headroom
        var floorCandidates = new List<int>();
        for (var row = 2; row < _map.Height; row++)
        {
            if (_map[col, row] != Tile.Empty &&
                _map[col, row - 1] == Tile.Empty &&
                _map[col, row - 2] == Tile.Empty)
            {
                floorCandidates.Add(row);
            }
        }
        if (floorCandidates.Count == 0)
        {
            y = 0;
            return false;
        }
        var floorRow = floorCandidates[_rng.Next(floorCandidates.Count)];
        y = floorRow * tileSize;
        return true;
    }

    bool TryPlaceDrone(int col, out float y)
    {
        var candidates = new List<int>();
        for (var row = 2; row < _map.Height - 2; row++)
        {
            if (_map[col, row] == Tile.Empty && _map[col, row - 1] == Tile.Empty)
                candidates.Add(row);
        }
        if (candidates.Count == 0)
        {
            y = 0;
            return false;
        }
        var chosenRow = candidates[_rng.Next(candidates.Count)];
        y = (chosenRow + 1) * Tuning.TileSize;
        return true;
    }

    bool TryPlaceTurret(int col, out float x, out float y)
    {
        var tileSize = Tuning.TileSize;
        var candidates = new List<(float X, float Y)>();
        var centerX = (col + 0.5f) * tileSize;

        for (var row = 1; row < _map.Height - 1; row++)
        {
            if (_map[col, row] != Tile.Empty) continue;

            if (_map[col, row - 1] == Tile.Solid && CanMountCeiling(row))
            {
                candidates.Add((centerX, row * tileSize + Tuning.TurretHeight));
            }
            else if (_map[col - 1, row] == Tile.Solid)
            {
                candidates.Add((
                    col * tileSize + Tuning.TurretWidth / 2f,
                    (row + 0.5f) * tileSize + Tuning.TurretHeight / 2f));
            }
            else if (_map[col + 1, row] == Tile.Solid)
            {
                candidates.Add((
                    (col + 1) * tileSize - Tuning.TurretWidth / 2f,
                    (row + 0.5f) * tileSize + Tuning.TurretHeight / 2f));
            }
        }

        if (candidates.Count == 0)
        {
            x = centerX;
            y = 0;
            return false;
        }

        var chosen = candidates[_rng.Next(candidates.Count)];
        x = chosen.X;
        y = chosen.Y;
        return true;
    }

    bool CanMountCeiling(int row)
    {
        if (row == 1) return true;
        for (var r = row; r < _map.Height; r++)
            for (var c = 0; c < _map.Width; c++)
                if (_map[c, r] == Tile.Solid)
                    return true;
        return false;
    }
}
