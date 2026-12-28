namespace Hunter.Sim;

/// <summary>Outcome of a projectile hit against an enemy, preserving hit/kill interleaving order.</summary>
public readonly record struct EnemyHitOutcome(
    float HitX,
    float HitY,
    float DirX,
    float DirY,
    bool Killed,
    float KillCenterX,
    float KillCenterY);

/// <summary>Stateful subsystem owning player and enemy projectile pools and transient blast effects.</summary>
public sealed class Projectiles
{
    readonly record struct ProjectileStep(Segment Segment, bool HitSolid, float HitX, float HitY, float MaxT);

    const float HalfWidth = Tuning.HunterWidth / 2f;

    readonly Projectile[] _projectiles = CreatePool(Tuning.ProjectilePoolSize);
    readonly Projectile[] _enemyProjectiles = CreatePool(Tuning.EnemyProjectilePoolSize);
    readonly List<BlastEffect> _blastEffects = new();
    readonly List<(Enemy Enemy, float HitT)> _hitCandidates = new();
    readonly Difficulty _difficulty;

    public Projectiles(Difficulty difficulty)
    {
        _difficulty = Tuning.NormalizeDifficulty(difficulty);
    }

    /// <summary>The fixed player projectile pool (active and free slots).</summary>
    public IReadOnlyList<Projectile> PlayerItems => _projectiles;
    /// <summary>The fixed enemy projectile pool (active and free slots).</summary>
    public IReadOnlyList<Projectile> EnemyItems => _enemyProjectiles;
    /// <summary>Active transient explosive blast effects for rendering.</summary>
    public IReadOnlyList<BlastEffect> BlastEffects => _blastEffects;

    public bool SpawnPlayerProjectile(
        float x,
        float y,
        float dirX,
        float dirY,
        float speed,
        float damage,
        WeaponKind weaponKind)
    {
        var slot = Array.Find(_projectiles, proj => !proj.Active);
        if (slot == null) return false;
        slot.Active = true;
        slot.WeaponKind = weaponKind;
        slot.ResetHitEnemies();
        slot.X = slot.PrevX = x;
        slot.Y = slot.PrevY = y;
        slot.VX = dirX * speed;
        slot.VY = dirY * speed;
        slot.Damage = damage;
        return true;
    }

    public void SpawnEnemyProjectile(float x, float y, float dirX, float dirY, float damage)
    {
        var slot = Array.Find(_enemyProjectiles, proj => !proj.Active);
        if (slot == null) return;
        slot.Active = true;
        slot.X = slot.PrevX = x;
        slot.Y = slot.PrevY = y;
        var speed = Tuning.EnemyShotSpeed * Tuning.EnemyShotSpeedMultiplier(_difficulty);
        slot.VX = dirX * speed;
        slot.VY = dirY * speed;
        slot.Damage = damage;
    }

    public void Clear()
    {
        _blastEffects.Clear();
        foreach (var proj in _projectiles) proj.Active = false;
        foreach (var proj in _enemyProjectiles) proj.Active = false;
    }

    public void UpdateBlastEffects()
    {
        for (var i = _blastEffects.Count - 1; i >= 0; i--)
        {
            var blast = _blastEffects[i];
            if (blast.TicksRemaining <= 1)
                _blastEffects.RemoveAt(i);
            else
                _blastEffects[i] = blast with { TicksRemaining = blast.TicksRemaining - 1 };
        }
    }

    public IReadOnlyList<EnemyHitOutcome> UpdatePlayerProjectiles(TileMap map, IReadOnlyList<Enemy> enemies)
    {
        var bottom = (map.Height + 1) * Tuning.TileSize;
        List<EnemyHitOutcome>? outcomes = null;

        foreach (var proj in _projectiles)
        {
            if (!proj.Active) continue;
            StepPlayerProjectile(map, enemies, proj, bottom, ref outcomes);
        }

        return outcomes ?? (IReadOnlyList<EnemyHitOutcome>)Array.Empty<EnemyHitOutcome>();
    }

    public IReadOnlyList<float> UpdateEnemyProjectiles(TileMap map, HunterState hunter)
    {
        var tileSize = Tuning.TileSize;
        var bottom = (map.Height + 1) * tileSize;
        var rightBound = (map.Width + 1) * tileSize;
        var hunterBox = Aabb.FromBottomCenter(hunter.X, hunter.Y, HalfWidth, Tuning.HunterHeight);
        List<float>? damages = null;

        foreach (var proj in _enemyProjectiles)
        {
            if (!proj.Active) continue;
            if (StepEnemyProjectile(map, proj, hunterBox, tileSize, bottom, rightBound))
            {
                damages ??= new List<float>();
                damages.Add(proj.Damage);
            }
        }

        return damages ?? (IReadOnlyList<float>)Array.Empty<float>();
    }

    void StepPlayerProjectile(
        TileMap map,
        IReadOnlyList<Enemy> enemies,
        Projectile proj,
        float bottom,
        ref List<EnemyHitOutcome>? outcomes)
    {
        var step = AdvanceProjectileSegment(map, proj);
        CollectEnemyHits(proj, step, enemies);

        if (proj.IsPiercing)
        {
            ApplyPiercingHits(proj, ref outcomes);
        }
        else if (_hitCandidates.Count > 0)
        {
            var (hitEnemy, hitT) = _hitCandidates[0];
            ResolveSingleEnemyHit(proj, step, enemies, hitEnemy, hitT, ref outcomes);
            return;
        }

        if (step.HitSolid)
        {
            ResolveSolidHit(proj, step, enemies, ref outcomes);
            return;
        }

        proj.X = step.Segment.EndX;
        proj.Y = step.Segment.EndY;
        if (proj.Y > bottom) proj.Active = false;
    }

    static bool StepEnemyProjectile(
        TileMap map,
        Projectile proj,
        Aabb hunterBox,
        int tileSize,
        int bottom,
        int rightBound)
    {
        var step = AdvanceProjectileSegment(map, proj);

        if (Geometry2D.SegmentHitsBox(step.Segment, hunterBox, out var hitT) && hitT < step.MaxT)
        {
            (proj.X, proj.Y) = step.Segment.PointAt(hitT);
            proj.Active = false;
            return true;
        }

        if (step.HitSolid)
        {
            proj.X = step.HitX;
            proj.Y = step.HitY;
            proj.Active = false;
            return false;
        }

        proj.X = step.Segment.EndX;
        proj.Y = step.Segment.EndY;
        if (IsEnemyProjectileOutOfBounds(proj, tileSize, bottom, rightBound))
            proj.Active = false;
        return false;
    }

    static bool IsEnemyProjectileOutOfBounds(Projectile proj, int tileSize, int bottom, int rightBound) =>
        proj.Y > bottom || proj.X < -tileSize || proj.X > rightBound || proj.Y < -tileSize;

    static ProjectileStep AdvanceProjectileSegment(TileMap map, Projectile proj)
    {
        proj.PrevX = proj.X;
        proj.PrevY = proj.Y;
        var spec = proj.Spec;
        if (spec.ProjectileGravity != 0f)
            proj.VY += spec.ProjectileGravity * Tuning.Dt;
        var segment = new Segment(proj.X, proj.Y, proj.X + proj.VX * Tuning.Dt, proj.Y + proj.VY * Tuning.Dt);
        var hitSolid = Geometry2D.SegmentHitsTile(map, segment, includeOneWay: spec.CollidesWithOneWayPlatforms, out var hitX, out var hitY);
        var segLen = segment.Length;
        var maxT = hitSolid && segLen > 0.0001f
            ? MathF.Sqrt((hitX - proj.X) * (hitX - proj.X) + (hitY - proj.Y) * (hitY - proj.Y)) / segLen
            : 1f;
        return new ProjectileStep(segment, hitSolid, hitX, hitY, maxT);
    }

    void CollectEnemyHits(Projectile proj, ProjectileStep step, IReadOnlyList<Enemy> enemies)
    {
        _hitCandidates.Clear();
        foreach (var enemy in enemies)
        {
            if (!enemy.Alive || (proj.IsPiercing && proj.HasHit(enemy))) continue;
            var enemyBox = Aabb.FromBottomCenter(enemy.X, enemy.Y, enemy.Width / 2f, enemy.Height);
            if (Geometry2D.SegmentHitsBox(step.Segment, enemyBox, out var hitT) && hitT < step.MaxT)
                _hitCandidates.Add((enemy, hitT));
        }

        if (_hitCandidates.Count > 1)
            _hitCandidates.Sort((a, b) => a.HitT.CompareTo(b.HitT));
    }

    void ApplyPiercingHits(Projectile proj, ref List<EnemyHitOutcome>? outcomes)
    {
        foreach (var (enemy, _) in _hitCandidates)
        {
            proj.MarkHit(enemy);
            ApplyEnemyHit(proj, enemy, ref outcomes);
        }
    }

    void ResolveSingleEnemyHit(
        Projectile proj,
        ProjectileStep step,
        IReadOnlyList<Enemy> enemies,
        Enemy hitEnemy,
        float hitT,
        ref List<EnemyHitOutcome>? outcomes)
    {
        var (hitX, hitY) = step.Segment.PointAt(hitT);
        if (TryDetonateBlast(proj, enemies, hitX, hitY, ref outcomes))
            return;

        proj.X = hitX;
        proj.Y = hitY;
        proj.Active = false;
        ApplyEnemyHit(proj, hitEnemy, ref outcomes);
    }

    void ResolveSolidHit(
        Projectile proj,
        ProjectileStep step,
        IReadOnlyList<Enemy> enemies,
        ref List<EnemyHitOutcome>? outcomes)
    {
        if (TryDetonateBlast(proj, enemies, step.HitX, step.HitY, ref outcomes))
            return;

        proj.X = step.HitX;
        proj.Y = step.HitY;
        proj.Active = false;
    }

    bool TryDetonateBlast(
        Projectile proj,
        IReadOnlyList<Enemy> enemies,
        float detX,
        float detY,
        ref List<EnemyHitOutcome>? outcomes)
    {
        if (proj.Spec.BlastRadius <= 0f)
            return false;

        DetonateBlast(proj, enemies, detX, detY, ref outcomes);
        return true;
    }

    static void ApplyEnemyHit(Projectile proj, Enemy hitEnemy, ref List<EnemyHitOutcome>? outcomes)
    {
        var speed = MathF.Sqrt(proj.VX * proj.VX + proj.VY * proj.VY);
        var dirX = speed > 0.0001f ? proj.VX / speed : 1f;
        var dirY = speed > 0.0001f ? proj.VY / speed : 0f;
        DamageEnemy(hitEnemy, proj.Damage, dirX, dirY, proj.X, proj.Y, ref outcomes);
    }

    void DetonateBlast(
        Projectile proj,
        IReadOnlyList<Enemy> enemies,
        float detX,
        float detY,
        ref List<EnemyHitOutcome>? outcomes)
    {
        var spec = proj.Spec;
        proj.X = detX;
        proj.Y = detY;
        proj.Active = false;
        _blastEffects.Add(new BlastEffect(
            detX,
            detY,
            spec.BlastVisualRadius,
            spec.BlastVisualTicks,
            spec.BlastVisualTicks));

        var radiusSq = spec.BlastRadius * spec.BlastRadius;
        foreach (var enemy in enemies)
        {
            if (!enemy.Alive || !IsWithinBlastRadius(enemy, detX, detY, radiusSq)) continue;
            var centerX = enemy.X;
            var centerY = enemy.Y - enemy.Height / 2f;
            var (dirX, dirY) = NormalizeBlastDirection(centerX - detX, centerY - detY);
            DamageEnemy(enemy, proj.Damage, dirX, dirY, centerX, centerY, ref outcomes);
        }
    }

    static bool IsWithinBlastRadius(Enemy enemy, float detX, float detY, float radiusSq)
    {
        var box = Aabb.FromBottomCenter(enemy.X, enemy.Y, enemy.Width / 2f, enemy.Height);
        var closestX = Math.Clamp(detX, box.MinX, box.MaxX);
        var closestY = Math.Clamp(detY, box.MinY, box.MaxY);
        var dx = closestX - detX;
        var dy = closestY - detY;
        return dx * dx + dy * dy <= radiusSq;
    }

    static (float DirX, float DirY) NormalizeBlastDirection(float kdx, float kdy)
    {
        var kLen = MathF.Sqrt(kdx * kdx + kdy * kdy);
        return kLen > 0.0001f ? (kdx / kLen, kdy / kLen) : (0f, -1f);
    }

    static void DamageEnemy(
        Enemy enemy,
        float damage,
        float dirX,
        float dirY,
        float hitX,
        float hitY,
        ref List<EnemyHitOutcome>? outcomes)
    {
        var kbScale = enemy.Kind switch
        {
            EnemyKind.Turret => 0f,
            EnemyKind.Brute => Tuning.BruteKnockbackMultiplier,
            _ => 1f,
        };
        enemy.VX += dirX * Tuning.WalkerHitKnockback * kbScale;
        if (enemy.Kind == EnemyKind.Drone)
            enemy.VY += dirY * Tuning.WalkerHitKnockback * kbScale;
        enemy.HitFlashTicks = Tuning.EnemyHitFlashTicks;
        enemy.Health = Math.Max(0, enemy.Health - damage);
        var killed = enemy.Health <= 0;
        if (killed)
            enemy.Alive = false;
        outcomes ??= new List<EnemyHitOutcome>();
        outcomes.Add(new EnemyHitOutcome(
            hitX,
            hitY,
            dirX,
            dirY,
            killed,
            killed ? enemy.X : 0f,
            killed ? enemy.Y - enemy.Height / 2f : 0f));
    }

    static Projectile[] CreatePool(int size)
    {
        var pool = new Projectile[size];
        for (var i = 0; i < pool.Length; i++) pool[i] = new Projectile();
        return pool;
    }
}
