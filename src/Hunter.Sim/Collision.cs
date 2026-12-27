namespace Hunter.Sim;

/// <summary>
/// Resolves solid tile and Air Platform collisions against the active room's <see cref="TileMap"/>.
/// </summary>
internal sealed class Collision
{
    const float Eps = 0.01f;
    const float HalfHunterWidth = Tuning.HunterWidth / 2f;

    TileMap _map;

    public TileMap Map => _map;

    public Collision(TileMap map) => _map = map;

    public void SetMap(TileMap map) => _map = map;

    public void MoveHunterY(HunterState hunter, bool allowOneWay)
    {
        if (hunter.VY < 0)
        {
            var tileSize = Tuning.TileSize;
            var nextYPre = hunter.Y + hunter.VY * Tuning.Dt;
            var row = (int)Math.Floor((nextYPre - Tuning.HunterHeight) / tileSize);
            var colStart = (int)Math.Floor((hunter.X - HalfHunterWidth + Eps) / tileSize);
            var colEnd = (int)Math.Floor((hunter.X + HalfHunterWidth - Eps) / tileSize);
            if (HasFloorInRow(colStart, colEnd, row, allowOneWay: false))
            {
                var correctedX = TryCornerCorrect(hunter.X, hunter.Y, HalfHunterWidth, Tuning.HunterHeight, row);
                if (correctedX.HasValue)
                    hunter.X = correctedX.Value;
            }
        }

        var (nextY, nextVy, grounded) = MoveBodyY(
            hunter.X, hunter.Y, hunter.VY, HalfHunterWidth, Tuning.HunterHeight, allowOneWay);
        hunter.Y = nextY;
        hunter.VY = nextVy;
        hunter.Grounded = grounded;
    }

    public (float X, float VX) MoveBodyX(float x, float y, float vx, float halfWidth, float height)
    {
        var tileSize = Tuning.TileSize;
        var nextX = x + vx * Tuning.Dt;
        var top = (int)Math.Floor((y - height + Eps) / tileSize);
        var bottom = (int)Math.Floor((y - Eps) / tileSize);

        if (vx > 0)
        {
            var col = (int)Math.Floor((nextX + halfWidth) / tileSize);
            if (HasSolidInColumn(col, top, bottom))
                return (col * tileSize - halfWidth, 0);
        }
        else if (vx < 0)
        {
            var col = (int)Math.Floor((nextX - halfWidth) / tileSize);
            if (HasSolidInColumn(col, top, bottom))
                return ((col + 1) * tileSize + halfWidth, 0);
        }

        return (nextX, vx);
    }

    public (float Y, float VY, bool Grounded) MoveBodyY(
        float x, float y, float vy, float halfWidth, float height, bool allowOneWay)
    {
        var tileSize = Tuning.TileSize;
        var nextY = y + vy * Tuning.Dt;
        var colStart = (int)Math.Floor((x - halfWidth + Eps) / tileSize);
        var colEnd = (int)Math.Floor((x + halfWidth - Eps) / tileSize);

        if (vy >= 0)
        {
            var row = (int)Math.Floor(nextY / tileSize);
            var floorY = row * tileSize;
            if (nextY >= floorY && y <= floorY + Eps && HasFloorInRow(colStart, colEnd, row, allowOneWay))
                return (floorY, 0, true);
        }
        else
        {
            var row = (int)Math.Floor((nextY - height) / tileSize);
            if (HasFloorInRow(colStart, colEnd, row, allowOneWay: false))
                return ((row + 1) * tileSize + height, 0, false);
        }

        return (nextY, vy, false);
    }

    public float? TryCornerCorrect(float x, float y, float halfWidth, float height, int ceilingRow)
    {
        var tileSize = Tuning.TileSize;
        var colStart = (int)Math.Floor((x - halfWidth + Eps) / tileSize);
        var colEnd = (int)Math.Floor((x + halfWidth - Eps) / tileSize);
        var botRow = (int)Math.Floor((y - Eps) / tileSize);

        float? bestX = null;
        var bestDist = Tuning.CornerCorrectionPx + Eps;

        var leftCand = TryNudge(x, halfWidth, ceilingRow, botRow, colStart, colEnd, step: 1, ref bestDist);
        if (leftCand.HasValue) bestX = leftCand;

        var rightCand = TryNudge(x, halfWidth, ceilingRow, botRow, colEnd, colStart, step: -1, ref bestDist);
        if (rightCand.HasValue) bestX = rightCand;

        return bestX;
    }

    public int TouchingWall(float x, float y, float halfWidth, float height)
    {
        var tileSize = Tuning.TileSize;
        var top = (int)Math.Floor((y - height + Eps) / tileSize);
        var bottom = (int)Math.Floor((y - Eps) / tileSize);
        var leftCol = (int)Math.Floor((x - halfWidth - 1f) / tileSize);
        if (HasSolidInColumn(leftCol, top, bottom)) return -1;
        var rightCol = (int)Math.Floor((x + halfWidth + 1f) / tileSize);
        if (HasSolidInColumn(rightCol, top, bottom)) return 1;
        return 0;
    }

    public bool StandingOnlyOnOneWay(float x, float y, float halfWidth)
    {
        var tileSize = Tuning.TileSize;
        var row = (int)Math.Floor((y + 0.5f) / tileSize);
        var colStart = (int)Math.Floor((x - halfWidth + Eps) / tileSize);
        var colEnd = (int)Math.Floor((x + halfWidth - Eps) / tileSize);
        var oneWay = false;
        for (var col = colStart; col <= colEnd; col++)
        {
            var tile = _map[col, row];
            if (tile == Tile.Solid) return false;
            if (tile == Tile.OneWay) oneWay = true;
        }
        return oneWay;
    }

    float? TryNudge(
        float x, float halfWidth, int ceilingRow, int botRow,
        int startCol, int endCol, int step, ref float bestDist)
    {
        var tileSize = Tuning.TileSize;
        for (var col = startCol; step > 0 ? col <= endCol : col >= endCol; col += step)
        {
            if (_map[col, ceilingRow] != Tile.Solid) continue;
            var candX = step > 0 ? col * tileSize - halfWidth : (col + 1) * tileSize + halfWidth;
            var dist = step > 0 ? x - candX : candX - x;
            if (dist > 0 && dist <= bestDist && SpanClear(candX, halfWidth, ceilingRow, botRow))
            {
                bestDist = dist;
                return candX;
            }
            break;
        }
        return null;
    }

    bool SpanClear(float centerX, float halfWidth, int topRow, int botRow)
    {
        var tileSize = Tuning.TileSize;
        var colStart = (int)Math.Floor((centerX - halfWidth + Eps) / tileSize);
        var colEnd = (int)Math.Floor((centerX + halfWidth - Eps) / tileSize);
        for (var row = topRow; row <= botRow; row++)
            if (HasFloorInRow(colStart, colEnd, row, allowOneWay: false)) return false;
        return true;
    }

    bool HasFloorInRow(int colStart, int colEnd, int row, bool allowOneWay)
    {
        for (var col = colStart; col <= colEnd; col++)
        {
            var tile = _map[col, row];
            if (tile == Tile.Solid || (tile == Tile.OneWay && allowOneWay))
                return true;
        }
        return false;
    }

    bool HasSolidInColumn(int col, int topRow, int bottomRow)
    {
        for (var row = topRow; row <= bottomRow; row++)
            if (_map[col, row] == Tile.Solid) return true;
        return false;
    }
}
