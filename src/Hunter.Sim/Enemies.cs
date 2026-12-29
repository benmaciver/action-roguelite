namespace Hunter.Sim;

/// <summary>Request to spawn an enemy projectile fired during an <see cref="Enemies.Update"/> tick.</summary>
public readonly record struct EnemyShotRequest(float X, float Y, float DirX, float DirY, float Damage);

/// <summary>Explicit side effects produced while updating all active enemies for one tick.</summary>
public readonly record struct EnemiesUpdateResult(
    IReadOnlyList<float> HunterDamages,
    IReadOnlyList<EnemyShotRequest> Shots);

/// <summary>Stateful subsystem owning active enemies, spawning, and enemy AI.</summary>
public sealed class Enemies
{
    const float Eps = 0.01f;
    const float HalfHunterWidth = Tuning.HunterWidth / 2f;

    readonly List<Enemy> _enemies = new();

    /// <summary>Active enemies in the current room.</summary>
    public IReadOnlyList<Enemy> Items => _enemies;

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

    /// <summary>Spawns an enemy matching the given <see cref="EnemyKind"/>.</summary>
    public void SpawnByKind(EnemyKind kind, float x, float y)
    {
        switch (kind)
        {
            case EnemyKind.Walker: SpawnWalker(x, y); break;
            case EnemyKind.Drone: SpawnDrone(x, y); break;
            case EnemyKind.Turret: SpawnTurret(x, y); break;
            case EnemyKind.Brute: SpawnBrute(x, y); break;
        }
    }

    /// <summary>Removes all active enemies (used on Portal room transitions).</summary>
    public void Clear() => _enemies.Clear();

    internal EnemiesUpdateResult Update(TileMap map, Collision collision, HunterState hunter, int waveNumber)
    {
        var bottom = (map.Height + 1) * Tuning.TileSize;
        var damageScale = Tuning.EnemyDamageMultiplier(waveNumber);
        List<float>? hunterDamages = null;
        List<EnemyShotRequest>? shots = null;

        for (var i = _enemies.Count - 1; i >= 0; i--)
        {
            var enemy = _enemies[i];
            if (!enemy.Alive)
            {
                _enemies.RemoveAt(i);
                continue;
            }
            enemy.PrevX = enemy.X;
            enemy.PrevY = enemy.Y;
            if (enemy.HitFlashTicks > 0) enemy.HitFlashTicks--;

            switch (enemy.Kind)
            {
                case EnemyKind.Drone:
                    UpdateDrone(map, collision, hunter, enemy, damageScale, ref hunterDamages, ref shots);
                    break;
                case EnemyKind.Turret:
                    UpdateEnemyRangedAttack(map, hunter, enemy, Tuning.TurretRange, Tuning.TurretFireInterval, Tuning.TurretShotDamage * damageScale, ref shots);
                    break;
                default:
                    if (!UpdateGroundEnemy(map, collision, hunter, enemy, bottom, damageScale, ref hunterDamages))
                        _enemies.RemoveAt(i);
                    break;
            }
        }

        return new EnemiesUpdateResult(
            hunterDamages ?? (IReadOnlyList<float>)Array.Empty<float>(),
            shots ?? (IReadOnlyList<EnemyShotRequest>)Array.Empty<EnemyShotRequest>());
    }

    static bool UpdateGroundEnemy(
        TileMap map,
        Collision collision,
        HunterState hunter,
        Enemy enemy,
        float bottom,
        float damageScale,
        ref List<float>? hunterDamages)
    {
        var (maxSpeed, accel, baseContactDamage) = GetGroundStats(enemy.Kind);
        var contactDamage = baseContactDamage * damageScale;
        var dx = hunter.X - enemy.X;
        var dir = MathF.Abs(dx) > 4f ? MathF.Sign(dx) : 0f;
        var targetVx = ResolveGroundTargetVx(map, enemy, dir, maxSpeed);
        var halfW = enemy.Width / 2f;

        enemy.VX = Approach(enemy.VX, targetVx, accel * Tuning.Dt);
        enemy.VY = Math.Min(enemy.VY + Tuning.Gravity * Tuning.Dt, Tuning.MaxFallSpeed);

        var (nextX, nextVx) = collision.MoveBodyX(enemy.X, enemy.Y, enemy.VX, halfW, enemy.Height);
        var wasBlockedX = enemy.Grounded && dir != 0f && enemy.VX * dir > 0f && nextVx == 0f;
        enemy.X = nextX;
        enemy.VX = nextVx;
        if (wasBlockedX && CanJumpObstacleAhead(map, enemy, dir))
            enemy.VY = -Tuning.GroundEnemyJumpSpeed;

        var (nextY, nextVy, grounded) = collision.MoveBodyY(enemy.X, enemy.Y, enemy.VY, halfW, enemy.Height, allowOneWay: true);
        enemy.Y = nextY;
        enemy.VY = nextVy;
        enemy.Grounded = grounded;

        if (enemy.Y > bottom)
        {
            enemy.Alive = false;
            return false;
        }

        CheckHunterContactDamage(enemy, hunter, contactDamage, ref hunterDamages);
        return true;
    }

    static (float MaxSpeed, float Accel, float ContactDamage) GetGroundStats(EnemyKind kind) =>
        kind == EnemyKind.Brute
            ? (Tuning.BruteSpeed, Tuning.BruteAccel, Tuning.BruteContactDamage)
            : (Tuning.WalkerSpeed, Tuning.WalkerAccel, Tuning.WalkerContactDamage);

    static float ResolveGroundTargetVx(TileMap map, Enemy enemy, float dir, float maxSpeed)
    {
        if (!enemy.Grounded || dir == 0f) return dir * maxSpeed;
        if (!IsLethalDropAhead(map, enemy, dir, maxSpeed * Tuning.Dt)) return dir * maxSpeed;

        if (CanJumpGapAhead(map, enemy, dir, maxSpeed))
        {
            enemy.VY = -Tuning.GroundEnemyJumpSpeed;
            return dir * maxSpeed;
        }

        if (enemy.VX * dir > 0f)
            enemy.VX = 0f;
        return 0f;
    }

    static bool IsLethalDropAhead(TileMap map, Enemy enemy, float dir, float stepPx)
    {
        var tileSize = Tuning.TileSize;
        var leadX = enemy.X + dir * (enemy.Width / 2f + stepPx);
        var col = (int)Math.Floor(leadX / tileSize);
        var floorRow = (int)Math.Floor((enemy.Y + Eps) / tileSize);
        return !HasFloorBelow(map, col, floorRow);
    }

    static bool CanJumpGapAhead(TileMap map, Enemy enemy, float dir, float maxSpeed)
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
            if (col < 0 || col >= map.Width) return false;
            if (HasFloorBelow(map, col, floorRow)) return true;
        }
        return false;
    }

    static bool HasFloorBelow(TileMap map, int col, int floorRow)
    {
        for (var row = floorRow; row < map.Height; row++)
        {
            var tile = map[col, row];
            if (tile == Tile.Solid || tile == Tile.OneWay)
                return true;
        }
        return false;
    }

    static bool CanJumpObstacleAhead(TileMap map, Enemy enemy, float dir)
    {
        var tileSize = Tuning.TileSize;
        var halfW = enemy.Width / 2f;
        var aheadCol = (int)Math.Floor((enemy.X + dir * (halfW + 1f)) / tileSize);
        var footRow = (int)Math.Floor((enemy.Y - Eps) / tileSize);
        var enemyRows = (int)Math.Ceiling((enemy.Height - Eps) / tileSize);

        var obstacleTop = 0;
        while (obstacleTop < enemyRows && map[aheadCol, footRow - obstacleTop] != Tile.Solid)
            obstacleTop++;
        if (obstacleTop >= enemyRows)
            return false;

        while (obstacleTop <= 2 && map[aheadCol, footRow - obstacleTop] == Tile.Solid)
            obstacleTop++;
        if (obstacleTop > 2)
            return false;

        var topClearStart = footRow - obstacleTop;
        var topClearEnd = topClearStart - enemyRows + 1;
        var curColStart = (int)Math.Floor((enemy.X - halfW + Eps) / tileSize);
        var curColEnd = (int)Math.Floor((enemy.X + halfW - Eps) / tileSize);
        return IsObstacleTopClear(map, aheadCol, curColStart, curColEnd, topClearStart, topClearEnd);
    }

    static bool IsObstacleTopClear(
        TileMap map, int aheadCol, int curColStart, int curColEnd, int topClearStart, int topClearEnd)
    {
        for (var row = topClearEnd; row <= topClearStart; row++)
        {
            if (map[aheadCol, row] == Tile.Solid)
                return false;
            for (var col = curColStart; col <= curColEnd; col++)
            {
                if (map[col, row] == Tile.Solid)
                    return false;
            }
        }
        return true;
    }

    static void UpdateDrone(
        TileMap map,
        Collision collision,
        HunterState hunter,
        Enemy enemy,
        float damageScale,
        ref List<float>? hunterDamages,
        ref List<EnemyShotRequest>? shots)
    {
        var droneCenterX = enemy.X;
        var droneCenterY = enemy.Y - enemy.Height / 2f;
        var hoverX = hunter.X;
        var hoverY = hunter.Y - Tuning.HunterHeight * 1.3f;
        var hunterCenterX = hunter.X;
        var hunterCenterY = hunter.Y - Tuning.HunterHeight / 2f;
        var halfW = enemy.Width / 2f;
        var halfH = enemy.Height / 2f;

        var hasDirectLos =
            DronePathfinder.HasClearFlightPath(map, droneCenterX, droneCenterY, hoverX, hoverY, halfW, halfH) &&
            !Geometry2D.SegmentHitsSolid(map, new Segment(droneCenterX, droneCenterY, hunterCenterX, hunterCenterY), out _, out _);

        var targetVx = 0f;
        var targetVy = 0f;
        if (hasDirectLos)
        {
            enemy.Path = null;
            enemy.RepathCooldown = 0;

            var dx = hoverX - droneCenterX;
            var dy = hoverY - droneCenterY;
            var dist = MathF.Sqrt(dx * dx + dy * dy);
            if (dist > Tuning.DronePreferredRange && dist > 1f)
            {
                targetVx = dx / dist * Tuning.DroneSpeed;
                targetVy = dy / dist * Tuning.DroneSpeed;
            }
        }
        else
        {
            if (enemy.RepathCooldown <= 0)
            {
                enemy.Path = DronePathfinder.FindPath(map, droneCenterX, droneCenterY, hunterCenterX, hunterCenterY);
                enemy.RepathCooldown = Tuning.DroneRepathInterval;
            }
            else
            {
                enemy.RepathCooldown--;
            }

            if (enemy.Path is { Count: > 0 })
            {
                var (wpX, wpY) = DronePathfinder.PickWaypoint(map, droneCenterX, droneCenterY, enemy.Path, halfW, halfH);
                var dx = wpX - droneCenterX;
                var dy = wpY - droneCenterY;
                var dist = MathF.Sqrt(dx * dx + dy * dy);
                if (dist > 1f)
                {
                    targetVx = dx / dist * Tuning.DroneSpeed;
                    targetVy = dy / dist * Tuning.DroneSpeed;
                }
            }
        }

        var step = Tuning.DroneAccel * Tuning.Dt;
        enemy.VX = Approach(enemy.VX, targetVx, step);
        enemy.VY = Approach(enemy.VY, targetVy, step);

        var (nextX, nextVx) = collision.MoveBodyX(enemy.X, enemy.Y, enemy.VX, enemy.Width / 2f, enemy.Height);
        enemy.X = nextX;
        enemy.VX = nextVx;
        var (nextY, nextVy, _) = collision.MoveBodyY(enemy.X, enemy.Y, enemy.VY, enemy.Width / 2f, enemy.Height, allowOneWay: false);
        enemy.Y = nextY;
        enemy.VY = nextVy;
        enemy.Grounded = false;

        CheckHunterContactDamage(enemy, hunter, Tuning.DroneContactDamage * damageScale, ref hunterDamages);
        UpdateEnemyRangedAttack(map, hunter, enemy, Tuning.DroneFireRange, Tuning.DroneFireInterval, Tuning.DroneShotDamage * damageScale, ref shots);
    }

    static void UpdateEnemyRangedAttack(
        TileMap map,
        HunterState hunter,
        Enemy enemy,
        float range,
        int fireInterval,
        float damage,
        ref List<EnemyShotRequest>? shots)
    {
        if (enemy.TelegraphTicks > 0)
        {
            enemy.TelegraphTicks--;
            if (enemy.TelegraphTicks == 0)
            {
                shots ??= new List<EnemyShotRequest>();
                shots.Add(new EnemyShotRequest(enemy.X, enemy.Y - enemy.Height / 2f, enemy.AimX, enemy.AimY, damage));
                enemy.FireCooldown = fireInterval;
            }
            return;
        }

        if (enemy.FireCooldown > 0)
        {
            enemy.FireCooldown--;
            return;
        }

        var enemyCenterX = enemy.X;
        var enemyCenterY = enemy.Y - enemy.Height / 2f;
        var hunterCenterX = hunter.X;
        var hunterCenterY = hunter.Y - Tuning.HunterHeight / 2f;
        var dx = hunterCenterX - enemyCenterX;
        var dy = hunterCenterY - enemyCenterY;
        var dist = MathF.Sqrt(dx * dx + dy * dy);
        if (dist > range || dist < 1f) return;
        var lineOfSight = new Segment(enemyCenterX, enemyCenterY, hunterCenterX, hunterCenterY);
        if (Geometry2D.SegmentHitsSolid(map, lineOfSight, out _, out _)) return;

        enemy.AimX = dx / dist;
        enemy.AimY = dy / dist;
        enemy.TelegraphTicks = Tuning.EnemyTelegraphTicks;
    }

    static void CheckHunterContactDamage(
        Enemy enemy, HunterState hunter, float contactDamage, ref List<float>? hunterDamages)
    {
        var hunterBox = Aabb.FromBottomCenter(hunter.X, hunter.Y, HalfHunterWidth, Tuning.HunterHeight);
        var enemyBox = Aabb.FromBottomCenter(enemy.X, enemy.Y, enemy.Width / 2f, enemy.Height);
        if (!Geometry2D.BoxesOverlap(hunterBox, enemyBox)) return;
        hunterDamages ??= new List<float>();
        hunterDamages.Add(contactDamage);
    }

    static float Approach(float current, float target, float step) =>
        current < target ? Math.Min(current + step, target) : Math.Max(current - step, target);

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
}
