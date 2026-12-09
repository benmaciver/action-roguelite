namespace Hunter.Sim;

public sealed partial class SimulationWorld
{
    readonly record struct ProjectileStep(Segment Segment, bool HitSolid, float HitX, float HitY, float MaxT);
    readonly List<(Enemy Enemy, float HitT)> _pierceHits = new();

    void UpdateBlastEffects()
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

    void SpawnEnemyProjectile(float x, float y, float dirX, float dirY, float damage)
    {
        var slot = Array.Find(_enemyProjectiles, proj => !proj.Active);
        if (slot == null) return;
        slot.Active = true;
        slot.X = slot.PrevX = x;
        slot.Y = slot.PrevY = y;
        var speed = Tuning.EnemyShotSpeed * Tuning.EnemyShotSpeedMultiplier(Difficulty);
        slot.VX = dirX * speed;
        slot.VY = dirY * speed;
        slot.Damage = damage;
    }

    bool SpawnPlayerProjectile(float x, float y, float dirX, float dirY, float speed, float damage, WeaponKind weaponKind)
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

    ProjectileStep AdvanceProjectileSegment(Projectile proj)
    {
        proj.PrevX = proj.X;
        proj.PrevY = proj.Y;
        if (proj.WeaponKind == WeaponKind.GrenadeLauncher)
            proj.VY += Tuning.GrenadeGravity * Tuning.Dt;
        var segment = new Segment(proj.X, proj.Y, proj.X + proj.VX * Tuning.Dt, proj.Y + proj.VY * Tuning.Dt);
        var hitSolid = Geometry2D.SegmentHitsTile(_map, segment, includeOneWay: proj.WeaponKind == WeaponKind.GrenadeLauncher, out var hitX, out var hitY);
        var segLen = segment.Length;
        var maxT = hitSolid && segLen > 0.0001f
            ? MathF.Sqrt((hitX - proj.X) * (hitX - proj.X) + (hitY - proj.Y) * (hitY - proj.Y)) / segLen
            : 1f;
        return new ProjectileStep(segment, hitSolid, hitX, hitY, maxT);
    }

    void UpdateEnemyProjectiles()
    {
        var tileSize = Tuning.TileSize;
        var bottom = (_map.Height + 1) * tileSize;
        var rightBound = (_map.Width + 1) * tileSize;
        var hunterBox = Aabb.FromBottomCenter(Hunter.X, Hunter.Y, HalfWidth, Tuning.HunterHeight);

        foreach (var proj in _enemyProjectiles)
        {
            if (!proj.Active) continue;
            var step = AdvanceProjectileSegment(proj);

            if (Geometry2D.SegmentHitsBox(step.Segment, hunterBox, out var hitT) && hitT < step.MaxT)
            {
                (proj.X, proj.Y) = step.Segment.PointAt(hitT);
                proj.Active = false;
                DamageHunter(proj.Damage);
                continue;
            }

            if (step.HitSolid)
            {
                proj.X = step.HitX;
                proj.Y = step.HitY;
                proj.Active = false;
                continue;
            }

            proj.X = step.Segment.EndX;
            proj.Y = step.Segment.EndY;
            if (proj.Y > bottom || proj.X < -tileSize || proj.X > rightBound || proj.Y < -tileSize)
                proj.Active = false;
        }
    }

    void UpdateProjectiles()
    {
        var bottom = (_map.Height + 1) * Tuning.TileSize;
        foreach (var proj in _projectiles)
        {
            if (!proj.Active) continue;
            var step = AdvanceProjectileSegment(proj);

            CollectEnemyHits(proj, step);
            if (proj.IsPiercing)
            {
                ApplyPiercingHits(proj, step);
            }
            else if (_pierceHits.Count > 0)
            {
                var (hitEnemy, hitT) = _pierceHits[0];
                ResolveSingleEnemyHit(proj, step, hitEnemy, hitT);
                continue;
            }

            if (step.HitSolid)
            {
                ResolveSolidHit(proj, step);
                continue;
            }

            proj.X = step.Segment.EndX;
            proj.Y = step.Segment.EndY;
            if (proj.Y > bottom) proj.Active = false;
        }
    }

    void CollectEnemyHits(Projectile proj, ProjectileStep step)
    {
        _pierceHits.Clear();
        foreach (var enemy in _enemies)
        {
            if (!enemy.Alive || (proj.IsPiercing && proj.HasHit(enemy))) continue;
            var enemyBox = Aabb.FromBottomCenter(enemy.X, enemy.Y, enemy.Width / 2f, enemy.Height);
            if (Geometry2D.SegmentHitsBox(step.Segment, enemyBox, out var hitT) && hitT < step.MaxT)
                _pierceHits.Add((enemy, hitT));
        }

        if (_pierceHits.Count > 1)
            _pierceHits.Sort((a, b) => a.HitT.CompareTo(b.HitT));
    }

    void ApplyPiercingHits(Projectile proj, ProjectileStep step)
    {
        foreach (var (enemy, hitT) in _pierceHits)
        {
            proj.MarkHit(enemy);
            var (hitX, hitY) = step.Segment.PointAt(hitT);
            ApplyEnemyHit(proj, enemy, hitX, hitY);
        }
    }

    void ResolveSingleEnemyHit(Projectile proj, ProjectileStep step, Enemy hitEnemy, float hitT)
    {
        var (hitX, hitY) = step.Segment.PointAt(hitT);
        if (proj.WeaponKind == WeaponKind.GrenadeLauncher)
        {
            DetonateGrenade(proj, hitX, hitY);
            return;
        }

        proj.X = hitX;
        proj.Y = hitY;
        proj.Active = false;
        ApplyEnemyHit(proj, hitEnemy, hitX, hitY);
    }

    void ResolveSolidHit(Projectile proj, ProjectileStep step)
    {
        if (proj.WeaponKind == WeaponKind.GrenadeLauncher)
        {
            DetonateGrenade(proj, step.HitX, step.HitY);
            return;
        }

        proj.X = step.HitX;
        proj.Y = step.HitY;
        proj.Active = false;
    }

    void ApplyEnemyHit(Projectile proj, Enemy hitEnemy, float hitX, float hitY)
    {
        var speed = MathF.Sqrt(proj.VX * proj.VX + proj.VY * proj.VY);
        var dirX = speed > 0.0001f ? proj.VX / speed : 1f;
        var dirY = speed > 0.0001f ? proj.VY / speed : 0f;
        DamageEnemy(hitEnemy, proj.Damage, dirX, dirY, proj.X, proj.Y);
    }

    void DetonateGrenade(Projectile proj, float detX, float detY)
    {
        proj.X = detX;
        proj.Y = detY;
        proj.Active = false;
        _blastEffects.Add(new BlastEffect(
            detX,
            detY,
            Tuning.GrenadeBlastVisualRadius,
            Tuning.GrenadeBlastVisualTicks,
            Tuning.GrenadeBlastVisualTicks));

        var radiusSq = Tuning.GrenadeBlastRadius * Tuning.GrenadeBlastRadius;
        foreach (var enemy in _enemies)
        {
            if (!enemy.Alive) continue;
            var box = Aabb.FromBottomCenter(enemy.X, enemy.Y, enemy.Width / 2f, enemy.Height);
            var closestX = Math.Clamp(detX, box.MinX, box.MaxX);
            var closestY = Math.Clamp(detY, box.MinY, box.MaxY);
            var dx = closestX - detX;
            var dy = closestY - detY;
            if (dx * dx + dy * dy > radiusSq) continue;

            var centerX = enemy.X;
            var centerY = enemy.Y - enemy.Height / 2f;
            var kdx = centerX - detX;
            var kdy = centerY - detY;
            var kLen = MathF.Sqrt(kdx * kdx + kdy * kdy);
            var dirX = kLen > 0.0001f ? kdx / kLen : 0f;
            var dirY = kLen > 0.0001f ? kdy / kLen : -1f;
            DamageEnemy(enemy, proj.Damage, dirX, dirY, centerX, centerY);
        }
    }

    void DamageEnemy(Enemy enemy, float damage, float dirX, float dirY, float hitX, float hitY)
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
        EnemyHit?.Invoke(hitX, hitY, dirX, dirY);
        if (enemy.Health <= 0)
        {
            enemy.Alive = false;
            EnemyKilled?.Invoke(enemy.X, enemy.Y - enemy.Height / 2f, dirX, dirY);
        }
    }

    static Projectile[] CreatePool()
    {
        var pool = new Projectile[Tuning.ProjectilePoolSize];
        for (var i = 0; i < pool.Length; i++) pool[i] = new Projectile();
        return pool;
    }
}
