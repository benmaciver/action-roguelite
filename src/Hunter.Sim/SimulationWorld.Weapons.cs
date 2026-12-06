namespace Hunter.Sim;

public sealed partial class SimulationWorld
{
    readonly record struct ProjectileStep(Segment Segment, bool HitSolid, float HitX, float HitY, float MaxT);
    readonly List<(Enemy Enemy, float HitT)> _pierceHits = new();

    /// <summary>Returns true when the given Weapon has been unlocked in this Run.</summary>
    public bool IsWeaponUnlocked(WeaponKind kind) =>
        (uint)kind < (uint)_unlockedWeapons.Length && _unlockedWeapons[(int)kind];

    /// <summary>Unlocks the given Weapon and equips it immediately if it was newly unlocked.</summary>
    public bool UnlockWeapon(WeaponKind kind)
    {
        if ((uint)kind >= (uint)_unlockedWeapons.Length || _unlockedWeapons[(int)kind])
            return false;

        _unlockedWeapons[(int)kind] = true;
        ActiveWeapon = kind;
        RefreshWeaponSlots();
        return true;
    }

    void RefreshWeaponSlots()
    {
        for (var i = 0; i < WeaponCatalog.All.Length; i++)
        {
            var kind = WeaponCatalog.All[i];
            _weaponSlots[i] = new WeaponSlotState(
                i + 1,
                kind,
                WeaponCatalog.GetName(kind),
                _unlockedWeapons[i],
                ActiveWeapon == kind);
        }
    }

    void UpdateWeaponSelection(InputSnapshot input)
    {
        if (input.WeaponSlot != 0 && input.WeaponSlot != _prevWeaponSlot)
        {
            var index = input.WeaponSlot - 1;
            if ((uint)index < (uint)WeaponCatalog.All.Length)
                EquipIfUnlocked(WeaponCatalog.All[index]);
        }
        else if (input.WeaponScrollDelta != 0)
        {
            CycleUnlockedWeapon(Math.Sign(input.WeaponScrollDelta));
        }
        else if (input.CycleWeaponHeld && !_prevCycleWeaponHeld)
        {
            CycleUnlockedWeapon(1);
        }

        _prevWeaponSlot = input.WeaponSlot;
        _prevCycleWeaponHeld = input.CycleWeaponHeld;
    }

    void EquipIfUnlocked(WeaponKind target)
    {
        if (!IsWeaponUnlocked(target) || ActiveWeapon == target) return;
        ActiveWeapon = target;
        RefreshWeaponSlots();
    }

    void CycleUnlockedWeapon(int step)
    {
        var count = WeaponCatalog.All.Length;
        var current = (int)ActiveWeapon;
        for (var i = 1; i <= count; i++)
        {
            var next = ((current + i * step) % count + count) % count;
            var candidate = WeaponCatalog.All[next];
            if (IsWeaponUnlocked(candidate))
            {
                EquipIfUnlocked(candidate);
                return;
            }
        }
    }

    void UpdateCombat(InputSnapshot input)
    {
        UpdateWeaponSelection(input);
        UpdateProjectiles();
        UpdateEnemyProjectiles();
        UpdateWeapon(input);
        UpdateEnemies();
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

    ProjectileStep AdvanceProjectileSegment(Projectile proj)
    {
        proj.PrevX = proj.X;
        proj.PrevY = proj.Y;
        var segment = new Segment(proj.X, proj.Y, proj.X + proj.VX * Tuning.Dt, proj.Y + proj.VY * Tuning.Dt);
        var hitSolid = Geometry2D.SegmentHitsSolid(_map, segment, out var hitX, out var hitY);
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

    void UpdateWeapon(InputSnapshot input)
    {
        if (MuzzleFlashTicks > 0) MuzzleFlashTicks--;
        if (_fireCooldown > 0) _fireCooldown--;
        if (!input.Fire || _fireCooldown > 0) return;

        var (baseInterval, baseSpeed, baseDamage) = ActiveWeapon switch
        {
            WeaponKind.Shotgun => (Tuning.ShotgunFireInterval, Tuning.ShotgunPelletSpeed, Tuning.ShotgunPelletDamage),
            WeaponKind.Railgun => (Tuning.RailgunFireInterval, Tuning.RailgunSpeed, Tuning.RailgunDamage),
            _ => (Tuning.PulseFireInterval, Tuning.PulseSpeed, Tuning.PulseDamage),
        };

        var flow = Hunter.Flow;
        var maxFlowStacks = Hunter.IsMaxFlow ? GetModifierStacks(ModifierKind.FlowMaxBonus) : 0;
        var reloadMult = (1f + Tuning.FlowReloadBonus * flow + maxFlowStacks * Tuning.FlowMaxReloadBonusPerStack)
            * (1f + GetModifierStacks(ModifierKind.WeaponFireRate) * Tuning.WeaponFireRatePerStack);
        _fireCooldown = Math.Max(1, (int)MathF.Round(baseInterval / reloadMult));
        ShotsFired++;
        ShotFired?.Invoke(-0.15f + 0.65f * flow, 0.45f + 0.55f * flow);

        Hunter.VX -= Aim.X * Tuning.ShotRecoil;
        if (!Hunter.Grounded)
            Hunter.VY = Math.Min(Hunter.VY - Aim.Y * Tuning.ShotRecoil, Tuning.MaxFallSpeed);

        var centerX = Hunter.X;
        var centerY = Hunter.Y - Tuning.HunterHeight / 2f;
        var muzzleX = centerX + Aim.X * Tuning.MuzzleDistance;
        var muzzleY = centerY + Aim.Y * Tuning.MuzzleDistance;
        MuzzleX = muzzleX;
        MuzzleY = muzzleY;
        MuzzleFlashTicks = Tuning.MuzzleFlashTicks;

        if (Geometry2D.SegmentHitsSolid(_map, new Segment(centerX, centerY, muzzleX, muzzleY), out _, out _)) return;

        var speedMult = 1f + GetModifierStacks(ModifierKind.WeaponProjectileSpeed) * Tuning.WeaponProjectileSpeedPerStack;
        var dmgMult = (1f + Tuning.FlowDamageBonus * flow + maxFlowStacks * Tuning.FlowMaxDamageBonusPerStack)
            * (1f + GetModifierStacks(ModifierKind.WeaponDamage) * Tuning.WeaponDamagePerStack);
        var projSpeed = baseSpeed * speedMult;
        var projDamage = baseDamage * dmgMult;

        if (ActiveWeapon == WeaponKind.Shotgun)
        {
            var count = Tuning.ShotgunPelletCount;
            for (var i = 0; i < count; i++)
            {
                var t = count > 1 ? (float)i / (count - 1) - 0.5f : 0f;
                var angleOffset = t * Tuning.ShotgunSpreadRad;
                var cos = MathF.Cos(angleOffset);
                var sin = MathF.Sin(angleOffset);
                var dirX = Aim.X * cos - Aim.Y * sin;
                var dirY = Aim.X * sin + Aim.Y * cos;
                if (!SpawnPlayerProjectile(muzzleX, muzzleY, dirX, dirY, projSpeed, projDamage, WeaponKind.Shotgun))
                    break;
            }
            return;
        }

        SpawnPlayerProjectile(muzzleX, muzzleY, Aim.X, Aim.Y, projSpeed, projDamage, ActiveWeapon);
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

    void UpdateProjectiles()
    {
        var bottom = (_map.Height + 1) * Tuning.TileSize;
        foreach (var proj in _projectiles)
        {
            if (!proj.Active) continue;
            var step = AdvanceProjectileSegment(proj);

            if (proj.IsPiercing)
            {
                ApplyPiercingHits(proj, step);
            }
            else
            {
                Enemy? hitEnemy = null;
                var bestT = step.MaxT;
                foreach (var enemy in _enemies)
                {
                    if (!enemy.Alive) continue;
                    var enemyBox = Aabb.FromBottomCenter(enemy.X, enemy.Y, enemy.Width / 2f, enemy.Height);
                    if (Geometry2D.SegmentHitsBox(step.Segment, enemyBox, out var hitT) && hitT < bestT)
                    {
                        bestT = hitT;
                        hitEnemy = enemy;
                    }
                }

                if (hitEnemy != null)
                {
                    (proj.X, proj.Y) = step.Segment.PointAt(bestT);
                    proj.Active = false;
                    ApplyEnemyHit(proj, hitEnemy, proj.X, proj.Y);
                    continue;
                }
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
            if (proj.Y > bottom) proj.Active = false;
        }
    }

    void ApplyPiercingHits(Projectile proj, ProjectileStep step)
    {
        _pierceHits.Clear();
        foreach (var enemy in _enemies)
        {
            if (!enemy.Alive || proj.HasHit(enemy)) continue;
            var enemyBox = Aabb.FromBottomCenter(enemy.X, enemy.Y, enemy.Width / 2f, enemy.Height);
            if (Geometry2D.SegmentHitsBox(step.Segment, enemyBox, out var hitT) && hitT < step.MaxT)
                _pierceHits.Add((enemy, hitT));
        }

        if (_pierceHits.Count > 1)
            _pierceHits.Sort((a, b) => a.HitT.CompareTo(b.HitT));

        foreach (var (enemy, hitT) in _pierceHits)
        {
            proj.MarkHit(enemy);
            var (hitX, hitY) = step.Segment.PointAt(hitT);
            ApplyEnemyHit(proj, enemy, hitX, hitY);
        }
    }

    void ApplyEnemyHit(Projectile proj, Enemy hitEnemy, float hitX, float hitY)
    {
        var speed = MathF.Sqrt(proj.VX * proj.VX + proj.VY * proj.VY);
        var dirX = speed > 0.0001f ? proj.VX / speed : 1f;
        var dirY = speed > 0.0001f ? proj.VY / speed : 0f;
        var kbScale = hitEnemy.Kind switch
        {
            EnemyKind.Turret => 0f,
            EnemyKind.Brute => Tuning.BruteKnockbackMultiplier,
            _ => 1f,
        };
        hitEnemy.VX += dirX * Tuning.WalkerHitKnockback * kbScale;
        if (hitEnemy.Kind == EnemyKind.Drone)
            hitEnemy.VY += dirY * Tuning.WalkerHitKnockback * kbScale;
        hitEnemy.HitFlashTicks = Tuning.EnemyHitFlashTicks;
        hitEnemy.Health = Math.Max(0, hitEnemy.Health - proj.Damage);
        EnemyHit?.Invoke(hitX, hitY, dirX, dirY);
        if (hitEnemy.Health <= 0)
        {
            hitEnemy.Alive = false;
            EnemyKilled?.Invoke(hitEnemy.X, hitEnemy.Y - hitEnemy.Height / 2f, dirX, dirY);
        }
    }

    static Projectile[] CreatePool()
    {
        var pool = new Projectile[Tuning.ProjectilePoolSize];
        for (var i = 0; i < pool.Length; i++) pool[i] = new Projectile();
        return pool;
    }
}
