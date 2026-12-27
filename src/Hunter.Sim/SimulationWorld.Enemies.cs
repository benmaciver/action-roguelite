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

        var dx = Hunter.X - enemy.X;
        var dir = MathF.Abs(dx) > 4f ? MathF.Sign(dx) : 0f;
        var targetVx = dir * maxSpeed;
        var halfW = enemy.Width / 2f;

        if (enemy.Grounded && dir != 0f && IsLethalDropAhead(enemy, dir, maxSpeed * Tuning.Dt))
        {
            if (CanJumpGapAhead(enemy, dir, maxSpeed))
                enemy.VY = -Tuning.GroundEnemyJumpSpeed;
            else
            {
                targetVx = 0f;
                if (enemy.VX * dir > 0f)
                    enemy.VX = 0f;
            }
        }

        enemy.VX = Approach(enemy.VX, targetVx, accel * Tuning.Dt);
        enemy.VY = Math.Min(enemy.VY + Tuning.Gravity * Tuning.Dt, Tuning.MaxFallSpeed);

        var (nextX, nextVx) = _collision.MoveBodyX(enemy.X, enemy.Y, enemy.VX, halfW, enemy.Height);
        var wasBlockedX = enemy.Grounded && dir != 0f && enemy.VX * dir > 0f && nextVx == 0f;
        enemy.X = nextX;
        enemy.VX = nextVx;
        if (wasBlockedX && CanJumpObstacleAhead(enemy, dir))
            enemy.VY = -Tuning.GroundEnemyJumpSpeed;
        var (nextY, nextVy, grounded) = _collision.MoveBodyY(enemy.X, enemy.Y, enemy.VY, halfW, enemy.Height, allowOneWay: true);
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

    bool CanJumpGapAhead(Enemy enemy, float dir, float maxSpeed)
    {
        var tileSize = Tuning.TileSize;
        var airTime = 2f * Tuning.GroundEnemyJumpSpeed / Tuning.Gravity;
        var maxJumpCols = (int)MathF.Floor(maxSpeed * airTime * 0.75f / tileSize);
        var startCol = (int)Math.Floor((enemy.X + dir * (enemy.Width / 2f + maxSpeed * Tuning.Dt)) / tileSize);
        var floorRow = (int)Math.Floor((enemy.Y + Eps) / tileSize);
        var step = (int)dir;

        for (var offset = 1; offset <= maxJumpCols; offset++)
        {
            var col = startCol + offset * step;
            if (col < 0 || col >= _map.Width) return false;
            for (var row = floorRow; row < _map.Height; row++)
            {
                var tile = _map[col, row];
                if (tile == Tile.Solid || tile == Tile.OneWay)
                    return true;
            }
        }
        return false;
    }

    bool CanJumpObstacleAhead(Enemy enemy, float dir)
    {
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

        var (nextX, nextVx) = _collision.MoveBodyX(enemy.X, enemy.Y, enemy.VX, enemy.Width / 2f, enemy.Height);
        enemy.X = nextX;
        enemy.VX = nextVx;
        var (nextY, nextVy, _) = _collision.MoveBodyY(enemy.X, enemy.Y, enemy.VY, enemy.Width / 2f, enemy.Height, allowOneWay: false);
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

    static float Approach(float current, float target, float step) =>
        current < target ? Math.Min(current + step, target) : Math.Max(current - step, target);
}
