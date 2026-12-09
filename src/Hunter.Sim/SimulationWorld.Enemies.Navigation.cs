namespace Hunter.Sim;

public sealed partial class SimulationWorld
{
    bool TryStartAscentJump(Enemy enemy, float maxSpeed, out float targetX)
    {
        targetX = Hunter.X;
        if (!enemy.Grounded || Hunter.Y >= enemy.Y - 4f ||
            !TryFindNextAscentTarget(enemy, out var jumpSpotX, out var landX, out var platY, out var isSolid))
            return false;

        targetX = jumpSpotX;
        if (MathF.Abs(enemy.X - jumpSpotX) > maxSpeed * Tuning.Dt + 4f)
            return false;

        enemy.VY = -ComputeJumpSpeed(MathF.Abs(landX - enemy.X), enemy.Y - platY);
        if (isSolid)
        {
            enemy.VX = 0f;
            enemy.AscentLandX = landX;
            enemy.AscentPlatY = platY;
        }
        else
        {
            var jumpDir = MathF.Abs(landX - enemy.X) > 2f ? MathF.Sign(landX - enemy.X) : 0f;
            enemy.VX = jumpDir * Tuning.GroundEnemyJumpHorizontalSpeed;
        }
        return true;
    }

    void SteerGroundEnemyVx(Enemy enemy, float dir, float maxSpeed, float accel)
    {
        if (!enemy.Grounded && enemy.AscentPlatY > 0f)
        {
            if (enemy.Y <= enemy.AscentPlatY)
            {
                var dxLand = enemy.AscentLandX - enemy.X;
                enemy.VX = MathF.Abs(dxLand) > 2f ? MathF.Sign(dxLand) * Tuning.GroundEnemyJumpHorizontalSpeed : 0f;
            }
            else
            {
                enemy.VX = 0f;
            }
            return;
        }

        var targetVx = enemy.Grounded
            ? dir * maxSpeed
            : (enemy.VX != 0f ? enemy.VX : (Hunter.Y >= enemy.Y - 4f ? dir * maxSpeed : 0f));

        if (enemy.Grounded && dir != 0f && IsLethalDropAhead(enemy, dir, maxSpeed * Tuning.Dt))
        {
            if (TryComputeGapJump(enemy, dir, maxSpeed, out var jumpVx, out var jumpVy))
            {
                enemy.VY = jumpVy;
                enemy.VX = jumpVx;
                targetVx = jumpVx;
            }
            else
            {
                targetVx = 0f;
                if (enemy.VX * dir > 0f)
                    enemy.VX = 0f;
            }
        }

        enemy.VX = Approach(enemy.VX, targetVx, accel * Tuning.Dt);
    }

    static float ComputeJumpSpeed(float distX, float deltaY)
    {
        var minHeight = MathF.Max(0f, deltaY) + Tuning.GroundEnemyMinJumpClearancePx;
        var vy = MathF.Sqrt(2f * Tuning.Gravity * minHeight);
        if (distX > 1f)
        {
            var t = distX / Tuning.GroundEnemyJumpHorizontalSpeed;
            var gapVy = (deltaY + Tuning.GroundEnemyMinJumpClearancePx) / t + 0.5f * Tuning.Gravity * t;
            vy = MathF.Max(vy, gapVy);
        }
        return vy + 0.5f * Tuning.Gravity * Tuning.Dt;
    }

    bool HasHeadroom(float x, float halfW, int bottomRowInclusive, int topRowInclusive)
    {
        var tileSize = Tuning.TileSize;
        var colStart = (int)Math.Floor((x - halfW + Eps) / tileSize);
        var colEnd = (int)Math.Floor((x + halfW - Eps) / tileSize);
        for (var row = topRowInclusive; row <= bottomRowInclusive; row++)
        {
            for (var col = colStart; col <= colEnd; col++)
            {
                if (_map[col, row] == Tile.Solid)
                    return false;
            }
        }
        return true;
    }

    bool TryFindNextAscentTarget(Enemy enemy, out float jumpSpotX, out float landX, out float platY, out bool isSolid)
    {
        jumpSpotX = enemy.X;
        landX = enemy.X;
        platY = enemy.Y;
        isSolid = false;

        var tileSize = Tuning.TileSize;
        var footRow = (int)Math.Floor((enemy.Y - Eps) / tileSize);
        var enemyRows = (int)Math.Ceiling((enemy.Height - Eps) / tileSize);
        var minPlatRow = Math.Max(1, (int)Math.Floor((Hunter.Y - Eps) / tileSize));

        for (var row = footRow - 1; row >= minPlatRow; row--)
        {
            if (TryPickRowAscentCandidate(enemy, row, footRow, enemyRows, out jumpSpotX, out landX, out isSolid))
            {
                platY = row * tileSize;
                return true;
            }
        }

        return false;
    }

    bool TryPickRowAscentCandidate(
        Enemy enemy, int row, int footRow, int enemyRows,
        out float jumpSpotX, out float landX, out bool isSolid)
    {
        jumpSpotX = enemy.X;
        landX = enemy.X;
        isSolid = false;

        var bestDist = float.MaxValue;
        var found = false;

        for (var col = 0; col < _map.Width;)
        {
            if (!IsStandablePlatformTile(col, row, enemyRows))
            {
                col++;
                continue;
            }

            var spanStart = col;
            var allOneWay = true;
            while (col < _map.Width && IsStandablePlatformTile(col, row, enemyRows))
            {
                if (_map[col, row] != Tile.OneWay)
                    allOneWay = false;
                col++;
            }
            var spanEnd = col - 1;

            if (!TryBuildSpanCandidate(enemy, row, footRow, enemyRows, spanStart, spanEnd, allOneWay, out var candJumpX, out var candLandX))
                continue;

            var dist = MathF.Abs(candJumpX - enemy.X);
            if (dist < bestDist)
            {
                bestDist = dist;
                jumpSpotX = candJumpX;
                landX = candLandX;
                isSolid = !allOneWay;
                found = true;
            }
        }

        return found;
    }

    bool TryBuildSpanCandidate(
        Enemy enemy, int row, int footRow, int enemyRows,
        int spanStart, int spanEnd, bool allOneWay,
        out float candJumpX, out float candLandX)
    {
        var tileSize = Tuning.TileSize;
        var halfW = enemy.Width / 2f;
        var minX = spanStart * tileSize;
        var maxX = (spanEnd + 1) * tileSize;

        if (allOneWay)
        {
            candJumpX = Math.Clamp(enemy.X, minX + halfW, maxX - halfW);
            candLandX = candJumpX;
            if (!HasFloorSupport(candJumpX, halfW, footRow + 1))
                (candJumpX, candLandX) = PickSideJumpSpot(enemy.X, minX, maxX, halfW);
        }
        else
        {
            (candJumpX, candLandX) = PickSideJumpSpot(enemy.X, minX, maxX, halfW);
        }

        if (candJumpX - halfW < 0f || candJumpX + halfW > _map.Width * tileSize)
            return false;

        var topClearRow = row - enemyRows;
        return HasHeadroom(candJumpX, halfW, footRow, topClearRow) &&
               HasFloorSupport(candJumpX, halfW, footRow + 1);
    }

    static (float JumpX, float LandX) PickSideJumpSpot(float enemyX, float minX, float maxX, float halfW) =>
        enemyX <= (minX + maxX) * 0.5f
            ? (minX - halfW - 2f, minX + halfW)
            : (maxX + halfW + 2f, maxX - halfW);

    bool IsStandablePlatformTile(int col, int row, int enemyRows)
    {
        var tile = _map[col, row];
        return (tile == Tile.OneWay || tile == Tile.Solid) && IsPlatformTileStandable(col, row, enemyRows);
    }

    bool HasFloorSupport(float x, float halfW, int footRow)
    {
        var tileSize = Tuning.TileSize;
        var colStart = (int)Math.Floor((x - halfW + Eps) / tileSize);
        var colEnd = (int)Math.Floor((x + halfW - Eps) / tileSize);
        for (var col = colStart; col <= colEnd; col++)
        {
            var tile = _map[col, footRow];
            if (tile == Tile.Solid || tile == Tile.OneWay)
                return true;
        }
        return false;
    }

    bool IsPlatformTileStandable(int col, int row, int enemyRows)
    {
        for (var r = row - enemyRows; r < row; r++)
        {
            if (_map[col, r] == Tile.Solid)
                return false;
        }
        return true;
    }

    bool IsLethalDropAhead(Enemy enemy, float dir, float stepPx)
    {
        var tileSize = Tuning.TileSize;
        var halfW = enemy.Width / 2f;
        var leadX = enemy.X + dir * (halfW + stepPx);
        var col = (int)Math.Floor(leadX / tileSize);
        var floorRow = (int)Math.Floor((enemy.Y + Eps) / tileSize);
        for (var row = floorRow; row < _map.Height; row++)
        {
            var tile = _map[col, row];
            if (tile == Tile.Solid || tile == Tile.OneWay)
                return false;
        }
        return true;
    }

    bool TryComputeGapJump(Enemy enemy, float dir, float maxSpeed, out float jumpVx, out float jumpVy)
    {
        jumpVx = 0f;
        jumpVy = 0f;
        var tileSize = Tuning.TileSize;
        var halfW = enemy.Width / 2f;
        var startCol = (int)Math.Floor((enemy.X + dir * (halfW + maxSpeed * Tuning.Dt)) / tileSize);
        var floorRow = (int)Math.Floor((enemy.Y + Eps) / tileSize);
        var enemyRows = (int)Math.Ceiling((enemy.Height - Eps) / tileSize);
        var step = (int)dir;

        for (var offset = 1; offset < _map.Width; offset++)
        {
            var col = startCol + offset * step;
            if (col < 0 || col >= _map.Width) return false;
            var minLandRow = Math.Max(1, floorRow - 4);
            for (var row = minLandRow; row < _map.Height; row++)
            {
                var tile = _map[col, row];
                if ((tile == Tile.Solid || tile == Tile.OneWay) && IsPlatformTileStandable(col, row, enemyRows))
                {
                    var landEdgeX = dir > 0 ? col * tileSize : (col + 1) * tileSize;
                    var landTargetX = landEdgeX + dir * halfW;
                    var distX = MathF.Abs(landTargetX - enemy.X);
                    var deltaY = enemy.Y - row * tileSize;
                    var jumpSpeed = ComputeJumpSpeed(distX, deltaY);
                    var peakHeight = jumpSpeed * jumpSpeed / (2f * Tuning.Gravity);
                    var topClearRow = (int)Math.Floor((enemy.Y - enemy.Height - peakHeight + Eps) / tileSize);
                    if (!HasHeadroom(enemy.X, halfW, floorRow - enemyRows, topClearRow))
                        return false;
                    jumpVy = -jumpSpeed;
                    jumpVx = dir * Tuning.GroundEnemyJumpHorizontalSpeed;
                    return true;
                }
            }
        }
        return false;
    }

    bool TryComputeWallJump(Enemy enemy, float dir, out float wallJumpVy)
    {
        wallJumpVy = 0f;
        var tileSize = Tuning.TileSize;
        var halfW = enemy.Width / 2f;
        var aheadCol = (int)Math.Floor((enemy.X + dir * (halfW + 1f)) / tileSize);
        var footRow = (int)Math.Floor((enemy.Y - Eps) / tileSize);
        var enemyRows = (int)Math.Ceiling((enemy.Height - Eps) / tileSize);

        var obstacleTop = 0;
        while (obstacleTop < enemyRows && _map[aheadCol, footRow - obstacleTop] != Tile.Solid)
            obstacleTop++;
        if (obstacleTop >= enemyRows)
            return false;

        while (obstacleTop <= 2 && _map[aheadCol, footRow - obstacleTop] == Tile.Solid)
            obstacleTop++;
        if (obstacleTop > 2)
            return false;

        var topClearStart = footRow - obstacleTop;
        var topClearEnd = topClearStart - enemyRows + 1;
        var curColStart = (int)Math.Floor((enemy.X - halfW + Eps) / tileSize);
        var curColEnd = (int)Math.Floor((enemy.X + halfW - Eps) / tileSize);

        for (var row = topClearEnd; row <= topClearStart; row++)
        {
            if (_map[aheadCol, row] == Tile.Solid)
                return false;
            for (var col = curColStart; col <= curColEnd; col++)
            {
                if (_map[col, row] == Tile.Solid)
                    return false;
            }
        }

        wallJumpVy = -ComputeJumpSpeed(0f, obstacleTop * tileSize);
        return true;
    }
}
