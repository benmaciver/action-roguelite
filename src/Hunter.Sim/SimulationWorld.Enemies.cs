namespace Hunter.Sim;

public sealed partial class SimulationWorld
{
    /// <summary>Spawns a Walker enemy with horizontal center X and feet at Y.</summary>
    public Enemy SpawnWalker(float x, float y) =>
        AddEnemy(EnemyKind.Walker, x, y, Tuning.WalkerWidth, Tuning.WalkerHeight, Tuning.WalkerHealth);

    /// <summary>Spawns a flying Drone enemy with horizontal center X and bottom at Y.</summary>
    public Enemy SpawnDrone(float x, float y) =>
        AddEnemy(EnemyKind.Drone, x, y, Tuning.DroneWidth, Tuning.DroneHeight, Tuning.DroneHealth, Tuning.DroneFireInterval / 2);

    /// <summary>Spawns a stationary Turret enemy with horizontal center X and bottom at Y.</summary>
    public Enemy SpawnTurret(float x, float y) =>
        AddEnemy(EnemyKind.Turret, x, y, Tuning.TurretWidth, Tuning.TurretHeight, Tuning.TurretHealth, Tuning.TurretFireInterval / 2);

    /// <summary>Spawns a heavy, slow Brute enemy with horizontal center X and feet at Y.</summary>
    public Enemy SpawnBrute(float x, float y) =>
        AddEnemy(EnemyKind.Brute, x, y, Tuning.BruteWidth, Tuning.BruteHeight, Tuning.BruteHealth);

    Enemy AddEnemy(EnemyKind kind, float x, float y, float width, float height, float health, int initialCooldown = 0)
    {
        var enemy = new Enemy
        {
            Kind = kind,
            X = x,
            PrevX = x,
            Y = y,
            PrevY = y,
            Width = width,
            Height = height,
            Health = health,
            MaxHealth = health,
            Alive = true,
            FireCooldown = initialCooldown,
        };
        _enemies.Add(enemy);
        return enemy;
    }

    void SpawnByKind(EnemyKind kind, float x, float y)
    {
        switch (kind)
        {
            case EnemyKind.Walker: SpawnWalker(x, y); break;
            case EnemyKind.Drone: SpawnDrone(x, y); break;
            case EnemyKind.Turret: SpawnTurret(x, y); break;
            case EnemyKind.Brute: SpawnBrute(x, y); break;
        }
    }

    void UpdateEnemies()
    {
        var bottom = (_map.Height + 1) * Tuning.TileSize;
        var damageScale = Tuning.EnemyDamageMultiplier(WaveNumber);
        for (var i = _enemies.Count - 1; i >= 0; i--)
        {
            var enemy = _enemies[i];
            if (!enemy.Alive) { _enemies.RemoveAt(i); continue; }
            enemy.PrevX = enemy.X;
            enemy.PrevY = enemy.Y;
            if (enemy.HitFlashTicks > 0) enemy.HitFlashTicks--;

            switch (enemy.Kind)
            {
                case EnemyKind.Drone:
                    UpdateDrone(enemy, damageScale);
                    break;
                case EnemyKind.Turret:
                    UpdateEnemyRangedAttack(enemy, Tuning.TurretRange, Tuning.TurretFireInterval, Tuning.TurretShotDamage * damageScale);
                    break;
                default:
                    if (!UpdateGroundEnemy(enemy, bottom, damageScale))
                        _enemies.RemoveAt(i);
                    break;
            }
        }
    }

    bool UpdateGroundEnemy(Enemy enemy, float bottom, float damageScale)
    {
        var isBrute = enemy.Kind == EnemyKind.Brute;
        var maxSpeed = isBrute ? Tuning.BruteSpeed : Tuning.WalkerSpeed;
        var accel = isBrute ? Tuning.BruteAccel : Tuning.WalkerAccel;
        var contactDamage = (isBrute ? Tuning.BruteContactDamage : Tuning.WalkerContactDamage) * damageScale;
        var halfW = enemy.Width / 2f;

        var targetX = Hunter.X;
        var jumpedToAscend = false;
        if (enemy.Grounded && Hunter.Y < enemy.Y - 4f &&
            TryFindNextAscentTarget(enemy, out var jumpSpotX, out var landX, out var platY))
        {
            targetX = jumpSpotX;
            if (MathF.Abs(enemy.X - jumpSpotX) <= maxSpeed * Tuning.Dt + 4f)
            {
                var jumpDir = MathF.Abs(landX - enemy.X) > 2f ? MathF.Sign(landX - enemy.X) : 0f;
                enemy.VY = -ComputeJumpSpeed(MathF.Abs(landX - enemy.X), enemy.Y - platY);
                enemy.VX = jumpDir * Tuning.GroundEnemyJumpHorizontalSpeed;
                jumpedToAscend = true;
            }
        }

        var dx = targetX - enemy.X;
        var dir = MathF.Abs(dx) > 4f ? MathF.Sign(dx) : 0f;
        var targetVx = enemy.Grounded
            ? dir * maxSpeed
            : (enemy.VX != 0f ? enemy.VX : (Hunter.Y >= enemy.Y - 4f ? dir * maxSpeed : 0f));

        if (!jumpedToAscend && enemy.Grounded && dir != 0f && IsLethalDropAhead(enemy, dir, maxSpeed * Tuning.Dt))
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

        if (!jumpedToAscend)
            enemy.VX = Approach(enemy.VX, targetVx, accel * Tuning.Dt);
        enemy.VY = Math.Min(enemy.VY + Tuning.Gravity * Tuning.Dt, Tuning.MaxFallSpeed);

        var (nextX, nextVx) = MoveBodyX(enemy.X, enemy.Y, enemy.VX, halfW, enemy.Height);
        var wasBlockedX = enemy.Grounded && !jumpedToAscend && dir != 0f && enemy.VX * dir > 0f && nextVx == 0f;
        enemy.X = nextX;
        enemy.VX = nextVx;
        if (wasBlockedX && TryComputeWallJump(enemy, dir, out var wallJumpVy))
        {
            enemy.VY = wallJumpVy;
            enemy.VX = dir * Tuning.GroundEnemyJumpHorizontalSpeed;
        }
        var (nextY, nextVy, grounded) = MoveBodyY(enemy.X, enemy.Y, enemy.VY, halfW, enemy.Height, allowOneWay: true);
        enemy.Y = nextY;
        enemy.VY = nextVy;
        enemy.Grounded = grounded;

        if (enemy.Y > bottom)
        {
            enemy.Alive = false;
            return false;
        }

        CheckHunterContactDamage(enemy, contactDamage);
        return true;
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

    bool TryFindNextAscentTarget(Enemy enemy, out float jumpSpotX, out float landX, out float platY)
    {
        jumpSpotX = enemy.X;
        landX = enemy.X;
        platY = enemy.Y;

        var tileSize = Tuning.TileSize;
        var halfW = enemy.Width / 2f;
        var footRow = (int)Math.Floor((enemy.Y - Eps) / tileSize);
        var enemyRows = (int)Math.Ceiling((enemy.Height - Eps) / tileSize);
        var minPlatRow = Math.Max(1, (int)Math.Floor((Hunter.Y - Eps) / tileSize));

        var bestDist = float.MaxValue;
        var found = false;

        for (var row = footRow - 1; row >= minPlatRow; row--)
        {
            for (var col = 0; col < _map.Width;)
            {
                var tile = _map[col, row];
                if ((tile != Tile.OneWay && tile != Tile.Solid) || !IsPlatformTileStandable(col, row, enemyRows))
                {
                    col++;
                    continue;
                }

                var spanStart = col;
                var allOneWay = tile == Tile.OneWay;
                while (col < _map.Width)
                {
                    var t = _map[col, row];
                    if ((t != Tile.OneWay && t != Tile.Solid) || !IsPlatformTileStandable(col, row, enemyRows))
                        break;
                    if (t != Tile.OneWay) allOneWay = false;
                    col++;
                }
                var spanEnd = col - 1;

                var minX = spanStart * tileSize;
                var maxX = (spanEnd + 1) * tileSize;
                float candJumpX, candLandX;
                if (allOneWay)
                {
                    candJumpX = Math.Clamp(enemy.X, minX + halfW, maxX - halfW);
                    candLandX = candJumpX;
                }
                else if (enemy.X <= (minX + maxX) * 0.5f)
                {
                    candJumpX = minX - halfW - 2f;
                    candLandX = minX + halfW;
                }
                else
                {
                    candJumpX = maxX + halfW + 2f;
                    candLandX = maxX - halfW;
                }

                var topClearRow = row - enemyRows;
                if (!HasHeadroom(candJumpX, halfW, footRow - enemyRows, topClearRow))
                    continue;

                var dist = MathF.Abs(candJumpX - enemy.X);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    jumpSpotX = candJumpX;
                    landX = candLandX;
                    platY = row * tileSize;
                    found = true;
                }
            }

            if (found) return true;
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
                    jumpVy = -ComputeJumpSpeed(distX, deltaY);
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

    void UpdateDrone(Enemy enemy, float damageScale)
    {
        var targetX = Hunter.X;
        var targetY = Hunter.Y - Tuning.HunterHeight * 1.3f;
        var dx = targetX - enemy.X;
        var dy = targetY - (enemy.Y - enemy.Height / 2f);
        var dist = MathF.Sqrt(dx * dx + dy * dy);
        var targetVx = 0f;
        var targetVy = 0f;
        if (dist > Tuning.DronePreferredRange && dist > 1f)
        {
            targetVx = dx / dist * Tuning.DroneSpeed;
            targetVy = dy / dist * Tuning.DroneSpeed;
        }
        var step = Tuning.DroneAccel * Tuning.Dt;
        enemy.VX = Approach(enemy.VX, targetVx, step);
        enemy.VY = Approach(enemy.VY, targetVy, step);

        var (nextX, nextVx) = MoveBodyX(enemy.X, enemy.Y, enemy.VX, enemy.Width / 2f, enemy.Height);
        enemy.X = nextX;
        enemy.VX = nextVx;
        var (nextY, nextVy, _) = MoveBodyY(enemy.X, enemy.Y, enemy.VY, enemy.Width / 2f, enemy.Height, allowOneWay: false);
        enemy.Y = nextY;
        enemy.VY = nextVy;
        enemy.Grounded = false;

        CheckHunterContactDamage(enemy, Tuning.DroneContactDamage * damageScale);
        UpdateEnemyRangedAttack(enemy, Tuning.DroneFireRange, Tuning.DroneFireInterval, Tuning.DroneShotDamage * damageScale);
    }

    void CheckHunterContactDamage(Enemy enemy, float contactDamage)
    {
        var hunterBox = Aabb.FromBottomCenter(Hunter.X, Hunter.Y, HalfWidth, Tuning.HunterHeight);
        var enemyBox = Aabb.FromBottomCenter(enemy.X, enemy.Y, enemy.Width / 2f, enemy.Height);
        if (Geometry2D.BoxesOverlap(hunterBox, enemyBox))
            DamageHunter(contactDamage);
    }

    void UpdateEnemyRangedAttack(Enemy enemy, float range, int fireInterval, float damage)
    {
        if (enemy.TelegraphTicks > 0)
        {
            enemy.TelegraphTicks--;
            if (enemy.TelegraphTicks == 0)
            {
                SpawnEnemyProjectile(enemy.X, enemy.Y - enemy.Height / 2f, enemy.AimX, enemy.AimY, damage);
                enemy.FireCooldown = fireInterval;
            }
            return;
        }

        if (enemy.FireCooldown > 0) { enemy.FireCooldown--; return; }

        var enemyCenterX = enemy.X;
        var enemyCenterY = enemy.Y - enemy.Height / 2f;
        var hunterCenterX = Hunter.X;
        var hunterCenterY = Hunter.Y - Tuning.HunterHeight / 2f;
        var dx = hunterCenterX - enemyCenterX;
        var dy = hunterCenterY - enemyCenterY;
        var dist = MathF.Sqrt(dx * dx + dy * dy);
        if (dist > range || dist < 1f) return;
        var lineOfSight = new Segment(enemyCenterX, enemyCenterY, hunterCenterX, hunterCenterY);
        if (Geometry2D.SegmentHitsSolid(_map, lineOfSight, out _, out _)) return;

        enemy.AimX = dx / dist;
        enemy.AimY = dy / dist;
        enemy.TelegraphTicks = Tuning.EnemyTelegraphTicks;
    }
}
