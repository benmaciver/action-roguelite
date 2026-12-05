namespace Hunter.Sim;

public sealed partial class SimulationWorld
{
    void MoveX()
    {
        var hunter = Hunter;
        var (nextX, nextVx) = MoveBodyX(hunter.X, hunter.Y, hunter.VX, HalfWidth, Tuning.HunterHeight);
        hunter.X = nextX;
        hunter.VX = nextVx;
    }

    void MoveY()
    {
        var hunter = Hunter;
        var tileSize = Tuning.TileSize;
        if (hunter.VY < 0)
        {
            var nextYPre = hunter.Y + hunter.VY * Tuning.Dt;
            var row = (int)Math.Floor((nextYPre - Tuning.HunterHeight) / tileSize);
            var colStart = (int)Math.Floor((hunter.X - HalfWidth + Eps) / tileSize);
            var colEnd = (int)Math.Floor((hunter.X + HalfWidth - Eps) / tileSize);
            for (var col = colStart; col <= colEnd; col++)
            {
                if (_map[col, row] == Tile.Solid)
                {
                    TryCornerCorrect(row);
                    break;
                }
            }
        }
        var (nextY, nextVy, grounded) = MoveBodyY(hunter.X, hunter.Y, hunter.VY, HalfWidth, Tuning.HunterHeight, _dropTimer == 0);
        hunter.Y = nextY;
        hunter.VY = nextVy;
        hunter.Grounded = grounded;
    }

    (float X, float VX) MoveBodyX(float x, float y, float vx, float halfW, float height)
    {
        var tileSize = Tuning.TileSize;
        var nextX = x + vx * Tuning.Dt;
        var top = (int)Math.Floor((y - height + Eps) / tileSize);
        var bottom = (int)Math.Floor((y - Eps) / tileSize);
        if (vx > 0)
        {
            var col = (int)Math.Floor((nextX + halfW) / tileSize);
            for (var row = top; row <= bottom; row++)
                if (_map[col, row] == Tile.Solid) { nextX = col * tileSize - halfW; vx = 0; break; }
        }
        else if (vx < 0)
        {
            var col = (int)Math.Floor((nextX - halfW) / tileSize);
            for (var row = top; row <= bottom; row++)
                if (_map[col, row] == Tile.Solid) { nextX = (col + 1) * tileSize + halfW; vx = 0; break; }
        }
        return (nextX, vx);
    }

    (float Y, float VY, bool Grounded) MoveBodyY(float x, float y, float vy, float halfW, float height, bool allowOneWay)
    {
        var tileSize = Tuning.TileSize;
        var nextY = y + vy * Tuning.Dt;
        var colStart = (int)Math.Floor((x - halfW + Eps) / tileSize);
        var colEnd = (int)Math.Floor((x + halfW - Eps) / tileSize);
        var grounded = false;

        if (vy >= 0)
        {
            var row = (int)Math.Floor(nextY / tileSize);
            var floorY = row * tileSize;
            if (nextY >= floorY && y <= floorY + Eps)
            {
                for (var col = colStart; col <= colEnd; col++)
                {
                    var tile = _map[col, row];
                    if (tile == Tile.Solid || (tile == Tile.OneWay && allowOneWay))
                    {
                        nextY = floorY;
                        vy = 0;
                        grounded = true;
                        break;
                    }
                }
            }
        }
        else
        {
            var row = (int)Math.Floor((nextY - height) / tileSize);
            for (var col = colStart; col <= colEnd; col++)
            {
                if (_map[col, row] == Tile.Solid)
                {
                    nextY = (row + 1) * tileSize + height;
                    vy = 0;
                    break;
                }
            }
        }
        return (nextY, vy, grounded);
    }

    bool TryCornerCorrect(int ceilingRow)
    {
        var hunter = Hunter;
        var tileSize = Tuning.TileSize;
        var colStart = (int)Math.Floor((hunter.X - HalfWidth + Eps) / tileSize);
        var colEnd = (int)Math.Floor((hunter.X + HalfWidth - Eps) / tileSize);
        var botRow = (int)Math.Floor((hunter.Y - Eps) / tileSize);

        float? bestX = null;
        var bestDist = Tuning.CornerCorrectionPx + Eps;

        for (var col = colStart; col <= colEnd; col++)
        {
            if (_map[col, ceilingRow] != Tile.Solid) continue;
            var candX = col * tileSize - HalfWidth;
            var dist = hunter.X - candX;
            if (dist > 0 && dist <= bestDist && SpanClear(candX, ceilingRow, botRow))
            {
                bestX = candX;
                bestDist = dist;
            }
            break;
        }

        for (var col = colEnd; col >= colStart; col--)
        {
            if (_map[col, ceilingRow] != Tile.Solid) continue;
            var candX = (col + 1) * tileSize + HalfWidth;
            var dist = candX - hunter.X;
            if (dist > 0 && dist <= bestDist && SpanClear(candX, ceilingRow, botRow))
            {
                bestX = candX;
                bestDist = dist;
            }
            break;
        }

        if (!bestX.HasValue) return false;
        hunter.X = bestX.Value;
        return true;
    }

    bool SpanClear(float centerX, int topRow, int botRow)
    {
        var tileSize = Tuning.TileSize;
        var colStart = (int)Math.Floor((centerX - HalfWidth + Eps) / tileSize);
        var colEnd = (int)Math.Floor((centerX + HalfWidth - Eps) / tileSize);
        for (var row = topRow; row <= botRow; row++)
            for (var col = colStart; col <= colEnd; col++)
                if (_map[col, row] == Tile.Solid) return false;
        return true;
    }

    int TouchingWall()
    {
        var hunter = Hunter;
        var tileSize = Tuning.TileSize;
        var top = (int)Math.Floor((hunter.Y - Tuning.HunterHeight + Eps) / tileSize);
        var bottom = (int)Math.Floor((hunter.Y - Eps) / tileSize);
        var leftCol = (int)Math.Floor((hunter.X - HalfWidth - 1f) / tileSize);
        for (var row = top; row <= bottom; row++)
            if (_map[leftCol, row] == Tile.Solid) return -1;
        var rightCol = (int)Math.Floor((hunter.X + HalfWidth + 1f) / tileSize);
        for (var row = top; row <= bottom; row++)
            if (_map[rightCol, row] == Tile.Solid) return 1;
        return 0;
    }

    bool StandingOnlyOnOneWay()
    {
        var hunter = Hunter;
        var tileSize = Tuning.TileSize;
        var row = (int)Math.Floor((hunter.Y + 0.5f) / tileSize);
        var colStart = (int)Math.Floor((hunter.X - HalfWidth + Eps) / tileSize);
        var colEnd = (int)Math.Floor((hunter.X + HalfWidth - Eps) / tileSize);
        var oneWay = false;
        for (var col = colStart; col <= colEnd; col++)
        {
            var tile = _map[col, row];
            if (tile == Tile.Solid) return false;
            if (tile == Tile.OneWay) oneWay = true;
        }
        return oneWay;
    }
}
