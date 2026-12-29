namespace Hunter.Sim;

/// <summary>Modifier stack counts that affect firing the active Weapon.</summary>
public readonly record struct WeaponModifierStacks(
    int MaxFlowStacks,
    int FireRateStacks,
    int ProjectileSpeedStacks,
    int DamageStacks);

/// <summary>Parameters for spawning one player projectile from a fired shot.</summary>
public readonly record struct ProjectileSpawnRequest(
    float X,
    float Y,
    float DirX,
    float DirY,
    float Speed,
    float Damage,
    WeaponKind WeaponKind);

/// <summary>Outcome of a single Weapon update tick.</summary>
public readonly record struct WeaponFireResult(
    bool ShotFired,
    float Pitch,
    float Volume,
    IReadOnlyList<ProjectileSpawnRequest> Projectiles)
{
    public static readonly WeaponFireResult None = new(false, 0f, 0f, Array.Empty<ProjectileSpawnRequest>());
}

/// <summary>Tracks Weapon unlocks, active selection, cooldown, muzzle flash, and firing calculations.</summary>
public sealed class Weapons
{
    readonly record struct WeaponFireStats(int CooldownTicks, float ProjectileSpeed, float ProjectileDamage);

    readonly HunterSpriteSheetMetadata _spriteMetadata;
    readonly bool[] _unlockedWeapons = new bool[WeaponCatalog.All.Length];
    readonly WeaponSlotState[] _weaponSlots = new WeaponSlotState[WeaponCatalog.All.Length];
    int _fireCooldown;
    int _prevWeaponSlot;
    bool _prevCycleWeaponHeld;

    /// <summary>Total number of shots fired during this Run.</summary>
    public int ShotsFired { get; private set; }
    /// <summary>Currently equipped Weapon.</summary>
    public WeaponKind ActiveWeapon { get; private set; } = WeaponKind.AssaultRifle;
    /// <summary>Display name of the currently equipped Weapon.</summary>
    public string ActiveWeaponName => WeaponCatalog.GetName(ActiveWeapon);
    /// <summary>Ordered 1..4 Weapon slot states for HUD rendering.</summary>
    public IReadOnlyList<WeaponSlotState> WeaponSlots => _weaponSlots;
    /// <summary>Unlock flags indexed by <see cref="WeaponKind"/>.</summary>
    public IReadOnlyList<bool> UnlockedWeapons => _unlockedWeapons;
    /// <summary>Ticks of muzzle flash remaining; MuzzleX/MuzzleY is where it is drawn.</summary>
    public int MuzzleFlashTicks { get; private set; }
    public float MuzzleX { get; private set; }
    public float MuzzleY { get; private set; }

    public Weapons(HunterSpriteSheetMetadata? spriteMetadata = null)
    {
        _spriteMetadata = spriteMetadata ?? HunterSheetMetadata.Default;
        _unlockedWeapons[(int)WeaponKind.AssaultRifle] = true;
        RefreshWeaponSlots();
    }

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

    /// <summary>Applies slot press, scroll, and cycle-button Weapon selection inputs.</summary>
    public void UpdateSelection(InputSnapshot input)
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

    /// <summary>Updates cooldown, muzzle flash, recoil, and projectile spawn requests for one tick.</summary>
    public WeaponFireResult UpdateWeapon(
        InputSnapshot input,
        HunterState hunter,
        (float X, float Y) aim,
        TileMap map,
        WeaponModifierStacks modifiers)
    {
        if (MuzzleFlashTicks > 0) MuzzleFlashTicks--;
        if (_fireCooldown > 0) _fireCooldown--;
        if (!input.Fire || _fireCooldown > 0) return WeaponFireResult.None;

        var flow = hunter.Flow;
        var stats = ComputeWeaponFireStats(ActiveWeapon, hunter, modifiers);
        _fireCooldown = stats.CooldownTicks;
        ShotsFired++;
        var pitch = -0.15f + 0.65f * flow;
        var volume = 0.45f + 0.55f * flow;

        if (!hunter.Grounded)
        {
            hunter.VX -= aim.X * Tuning.ShotRecoil;
            hunter.VY = Math.Min(hunter.VY - aim.Y * Tuning.ShotRecoil, Tuning.MaxFallSpeed);
        }

        var pose = HunterPose.Compute(hunter.Grounded, hunter.VX, hunter.VY, aim.X, aim.Y, 0f);
        var (shoulderX, shoulderY) = WeaponSpriteTransform.ComputeShoulderWorldPosition(
            hunter.X, hunter.Y, pose.Facing, _spriteMetadata);
        var weaponTransform = WeaponSpriteTransform.ComputeForWeapon(
            hunter.X, hunter.Y, pose, ActiveWeapon, _spriteMetadata);
        var muzzleX = weaponTransform.MuzzleWorldX;
        var muzzleY = weaponTransform.MuzzleWorldY;
        MuzzleX = muzzleX;
        MuzzleY = muzzleY;
        MuzzleFlashTicks = Tuning.MuzzleFlashTicks;

        if (Geometry2D.SegmentHitsSolid(map, new Segment(shoulderX, shoulderY, muzzleX, muzzleY), out _, out _))
            return new WeaponFireResult(true, pitch, volume, Array.Empty<ProjectileSpawnRequest>());

        var projectiles = BuildProjectileRequests(ActiveWeapon, muzzleX, muzzleY, aim, stats.ProjectileSpeed, stats.ProjectileDamage);
        return new WeaponFireResult(true, pitch, volume, projectiles);
    }

    static ProjectileSpawnRequest[] BuildProjectileRequests(
        WeaponKind weapon,
        float muzzleX,
        float muzzleY,
        (float X, float Y) aim,
        float projSpeed,
        float projDamage)
    {
        var spec = WeaponCatalog.GetSpec(weapon);
        var count = spec.PelletCount;
        var requests = new ProjectileSpawnRequest[count];
        for (var i = 0; i < count; i++)
        {
            var t = count > 1 ? (float)i / (count - 1) - 0.5f : 0f;
            var angleOffset = t * spec.SpreadRad;
            var cos = MathF.Cos(angleOffset);
            var sin = MathF.Sin(angleOffset);
            var dirX = aim.X * cos - aim.Y * sin;
            var dirY = aim.X * sin + aim.Y * cos;
            requests[i] = new ProjectileSpawnRequest(muzzleX, muzzleY, dirX, dirY, projSpeed, projDamage, weapon);
        }
        return requests;
    }

    static WeaponFireStats ComputeWeaponFireStats(WeaponKind weapon, HunterState hunter, WeaponModifierStacks modifiers)
    {
        var spec = WeaponCatalog.GetSpec(weapon);
        var flow = hunter.Flow;
        var maxFlowStacks = hunter.IsMaxFlow ? modifiers.MaxFlowStacks : 0;
        var reloadMult = (1f + Tuning.FlowReloadBonus * flow + maxFlowStacks * Tuning.FlowMaxReloadBonusPerStack)
            * (1f + modifiers.FireRateStacks * Tuning.WeaponFireRatePerStack);
        var speedMult = 1f + modifiers.ProjectileSpeedStacks * Tuning.WeaponProjectileSpeedPerStack;
        var dmgMult = (1f + Tuning.FlowDamageBonus * flow + maxFlowStacks * Tuning.FlowMaxDamageBonusPerStack)
            * (1f + modifiers.DamageStacks * Tuning.WeaponDamagePerStack);

        return new WeaponFireStats(
            Math.Max(1, (int)MathF.Round(spec.FireInterval / reloadMult)),
            spec.ProjectileSpeed * speedMult,
            spec.Damage * dmgMult);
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
}
