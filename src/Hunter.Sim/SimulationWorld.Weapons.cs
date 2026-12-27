namespace Hunter.Sim;

public sealed partial class SimulationWorld
{
    readonly record struct WeaponFireStats(int CooldownTicks, float ProjectileSpeed, float ProjectileDamage);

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
        _projectiles.UpdateBlastEffects();
        var playerProjectileResult = _projectiles.UpdatePlayerProjectiles(_map, _enemies);
        foreach (var hit in playerProjectileResult.Hits)
            EnemyHit?.Invoke(hit.HitX, hit.HitY, hit.DirX, hit.DirY);
        foreach (var kill in playerProjectileResult.Kills)
            EnemyKilled?.Invoke(kill.CenterX, kill.CenterY, kill.DirX, kill.DirY);
        foreach (var damage in _projectiles.UpdateEnemyProjectiles(_map, Hunter))
            DamageHunter(damage);
        UpdateWeapon(input);
        UpdateEnemies();
    }

    void UpdateWeapon(InputSnapshot input)
    {
        if (MuzzleFlashTicks > 0) MuzzleFlashTicks--;
        if (_fireCooldown > 0) _fireCooldown--;
        if (!input.Fire || _fireCooldown > 0) return;

        var flow = Hunter.Flow;
        var stats = ComputeWeaponFireStats(ActiveWeapon, flow);
        _fireCooldown = stats.CooldownTicks;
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

        FireWeaponProjectiles(ActiveWeapon, muzzleX, muzzleY, stats.ProjectileSpeed, stats.ProjectileDamage);
    }

    WeaponFireStats ComputeWeaponFireStats(WeaponKind weapon, float flow)
    {
        var spec = WeaponCatalog.GetSpec(weapon);
        var maxFlowStacks = Hunter.IsMaxFlow ? GetModifierStacks(ModifierKind.FlowMaxBonus) : 0;
        var reloadMult = (1f + Tuning.FlowReloadBonus * flow + maxFlowStacks * Tuning.FlowMaxReloadBonusPerStack)
            * (1f + GetModifierStacks(spec.FireRateModifier) * Tuning.WeaponFireRatePerStack);
        var speedMult = 1f + GetModifierStacks(spec.ProjectileSpeedModifier) * Tuning.WeaponProjectileSpeedPerStack;
        var dmgMult = (1f + Tuning.FlowDamageBonus * flow + maxFlowStacks * Tuning.FlowMaxDamageBonusPerStack)
            * (1f + GetModifierStacks(spec.DamageModifier) * Tuning.WeaponDamagePerStack);

        return new WeaponFireStats(
            Math.Max(1, (int)MathF.Round(spec.FireInterval / reloadMult)),
            spec.ProjectileSpeed * speedMult,
            spec.Damage * dmgMult);
    }

    void FireWeaponProjectiles(WeaponKind weapon, float muzzleX, float muzzleY, float projSpeed, float projDamage)
    {
        if (weapon == WeaponKind.Shotgun)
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

        SpawnPlayerProjectile(muzzleX, muzzleY, Aim.X, Aim.Y, projSpeed, projDamage, weapon);
    }
}
