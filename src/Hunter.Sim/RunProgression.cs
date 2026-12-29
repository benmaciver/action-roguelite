namespace Hunter.Sim;

/// <summary>Result of applying damage to the Hunter.</summary>
public readonly record struct DamageResult(bool Hit, bool RunEnded);

/// <summary>Result of updating Hunter vitals for one tick.</summary>
public readonly record struct VitalsUpdateResult(bool Hit, bool RunEnded, bool RespawnedFromPit);

/// <summary>Result of resolving an Upgrade Draft choice: any unlocked weapon and the next room to load.</summary>
public readonly record struct DraftSelectionResult(WeaponKind? UnlockedWeapon, GeneratedRoom NextRoom);

/// <summary>
/// Owns Run progression state: Health, Shield, Flow, invulnerability, pit safety/respawn,
/// Modifier stacks, Upgrade Draft generation/selection, Wave clear tracking, and Portal transitions.
/// </summary>
public sealed class RunProgression
{
    const float HalfWidth = Tuning.HunterWidth / 2f;

    readonly Dictionary<ModifierKind, int> _modifiers = new();
    readonly List<ModifierKind> _draftChoices = new(3);
    readonly Random _rng;
    int _sinceHit = int.MaxValue / 2;
    int _invuln;
    (float X, float Y) _safe;

    public int WavesCleared { get; private set; }
    public bool IsRunOver { get; private set; }
    /// <summary>When true, Flow is held constant (used during Upgrade Draft and room transitions).</summary>
    public bool FlowFrozen { get; set; }
    /// <summary>True while the simulation is paused for an Upgrade Draft.</summary>
    public bool IsDraftOpen { get; private set; }
    /// <summary>True when the exit portal is open at <see cref="PortalPosition"/>.</summary>
    public bool IsPortalOpen { get; private set; }
    public (float X, float Y) PortalPosition { get; private set; }
    /// <summary>The 3 non-duplicate modifier choices currently offered (empty when draft is closed).</summary>
    public IReadOnlyList<ModifierKind> DraftChoices => _draftChoices;

    public float MaxHealth => Tuning.MaxHealth + GetModifierStacks(ModifierKind.HealthCapacity) * Tuning.HealthCapacityPerStack;
    public float MaxShield => Tuning.MaxShield + GetModifierStacks(ModifierKind.ShieldCapacity) * Tuning.ShieldCapacityPerStack;
    public float MaxFlow => Tuning.MaxFlow;

    public RunProgression(int seed, (float X, float Y) safeSpawn, (float X, float Y) portalPosition)
    {
        _rng = new Random(seed);
        _safe = safeSpawn;
        PortalPosition = portalPosition;
    }

    /// <summary>Returns the number of stacks of a modifier currently held by the hunter.</summary>
    public int GetModifierStacks(ModifierKind kind) =>
        _modifiers.TryGetValue(kind, out var count) ? count : 0;

    /// <summary>Damages the hunter: Shield absorbs first, overflow hits Health. Ignored while invulnerable unless forced.</summary>
    public DamageResult DamageHunter(HunterState hunter, float amount, bool ignoreInvulnerability = false)
    {
        if (IsRunOver || amount <= 0f) return default;
        if (_invuln > 0 && !ignoreInvulnerability) return default;

        var absorbed = Math.Min(hunter.Shield, amount);
        hunter.Shield -= absorbed;
        hunter.Health = Math.Max(0f, hunter.Health - (amount - absorbed));
        if (!FlowFrozen)
            hunter.Flow = Math.Max(0f, hunter.Flow - Tuning.FlowHitLoss);
        _sinceHit = 0;
        _invuln = Tuning.InvulnerabilityTicks;
        hunter.Invulnerable = true;

        var runEnded = hunter.Health <= 0f;
        if (runEnded)
            IsRunOver = true;
        return new DamageResult(Hit: true, RunEnded: runEnded);
    }

    /// <summary>Applies a stack of the given modifier to the hunter and returns an unlocked weapon if any.</summary>
    public WeaponKind? ApplyModifier(HunterState hunter, ModifierKind kind)
    {
        _modifiers[kind] = GetModifierStacks(kind) + 1;
        if (kind == ModifierKind.ShieldCapacity)
        {
            hunter.Shield = Math.Min(MaxShield, hunter.Shield + Tuning.ShieldCapacityPerStack);
            return null;
        }
        if (kind == ModifierKind.HealthCapacity)
        {
            hunter.Health = Math.Min(MaxHealth, hunter.Health + Tuning.HealthCapacityPerStack);
            return null;
        }
        return ModifierCatalog.TryGetUnlockWeapon(kind, out var weapon) ? weapon : null;
    }

    /// <summary>Selects one of the 3 offered Upgrade Draft choices, closes the draft and portal, unfreezes Flow, and generates the next room.</summary>
    public DraftSelectionResult SelectDraftChoice(HunterState hunter, int index)
    {
        if (!IsDraftOpen)
            throw new InvalidOperationException("Upgrade Draft is not open.");
        if ((uint)index >= (uint)_draftChoices.Count)
            throw new ArgumentOutOfRangeException(nameof(index));

        var chosen = _draftChoices[index];
        var unlocked = ApplyModifier(hunter, chosen);
        _draftChoices.Clear();
        IsDraftOpen = false;
        IsPortalOpen = false;
        FlowFrozen = false;

        var nextRoom = LoadNextRoom(hunter);
        ApplyLevelLoadModifiers(hunter);

        return new DraftSelectionResult(unlocked, nextRoom);
    }

    /// <summary>Updates invulnerability, Shield recharge, safe ground tracking, and pit respawn.</summary>
    public VitalsUpdateResult UpdateVitals(HunterState hunter, TileMap map)
    {
        if (_invuln > 0) _invuln--;
        hunter.Invulnerable = _invuln > 0;
        if (_sinceHit < int.MaxValue / 2) _sinceHit++;
        if (_sinceHit > Tuning.ShieldRechargeDelayTicks)
        {
            var rechargeMult = 1f + GetModifierStacks(ModifierKind.ShieldRecharge) * Tuning.ShieldRechargePerStack;
            hunter.Shield = Math.Min(MaxShield, hunter.Shield + Tuning.ShieldRechargePerSecond * rechargeMult * Tuning.Dt);
        }

        return UpdateSafeGroundOrPitRespawn(hunter, map);
    }

    /// <summary>Updates Flow gain from movement/airtime or decay when stationary.</summary>
    public void UpdateFlow(HunterState hunter)
    {
        if (FlowFrozen) return;
        var gainMult = 1f + GetModifierStacks(ModifierKind.FlowGainRate) * Tuning.FlowGainRatePerStack;
        var speed = MathF.Abs(hunter.VX);
        var gain = 0f;
        if (speed >= Tuning.FlowMinMoveSpeed)
        {
            var ratio = Math.Min(speed / Tuning.RunSpeed, 1.5f);
            gain += ratio * Tuning.FlowSpeedGainPerSecond * gainMult;
        }
        if (!hunter.Grounded)
            gain += Tuning.FlowAirGainPerSecond * gainMult;

        if (gain > 0f)
        {
            hunter.Flow = Math.Min(Tuning.MaxFlow, hunter.Flow + gain * Tuning.Dt);
            return;
        }

        var decayMult = MathF.Pow(Tuning.FlowDecayFactorPerStack, GetModifierStacks(ModifierKind.FlowDecayReduction));
        hunter.Flow = Math.Max(0f, hunter.Flow - Tuning.FlowDecayPerSecond * decayMult * Tuning.Dt);
    }

    /// <summary>Grants the immediate wall-kick Flow bonus unless Flow is frozen.</summary>
    public void ApplyWallKickFlowBonus(HunterState hunter)
    {
        if (FlowFrozen) return;
        var gainMult = 1f + GetModifierStacks(ModifierKind.FlowGainRate) * Tuning.FlowGainRatePerStack;
        hunter.Flow = Math.Min(Tuning.MaxFlow, hunter.Flow + Tuning.FlowWallKickBonus * gainMult);
    }

    /// <summary>Records a cleared wave.</summary>
    public void RecordWaveCleared()
    {
        WavesCleared++;
    }

    /// <summary>Opens the exit portal at <see cref="PortalPosition"/> and freezes Flow for the room transition.</summary>
    public void OpenPortal()
    {
        IsPortalOpen = true;
        FlowFrozen = true;
    }

    /// <summary>Opens a filtered 3-choice Upgrade Draft and freezes Flow.</summary>
    public IReadOnlyList<ModifierKind> OpenDraft(IReadOnlyList<bool> unlockedWeapons)
    {
        _draftChoices.Clear();
        var pool = ModifierCatalog.All.Where(kind => IsModifierAvailableInDraft(kind, unlockedWeapons)).ToArray();
        var count = Math.Min(3, pool.Length);
        for (var i = 0; i < count; i++)
        {
            var swap = _rng.Next(i, pool.Length);
            (pool[i], pool[swap]) = (pool[swap], pool[i]);
            _draftChoices.Add(pool[i]);
        }
        IsDraftOpen = true;
        FlowFrozen = true;
        return _draftChoices;
    }

    /// <summary>If the exit portal is open and the hunter is inside it, opens an Upgrade Draft while keeping the portal open.</summary>
    public bool TryEnterPortal(HunterState hunter, IReadOnlyList<bool> unlockedWeapons)
    {
        if (!IsPortalOpen || IsDraftOpen || !IsHunterInPortal(hunter))
            return false;

        OpenDraft(unlockedWeapons);
        return true;
    }

    VitalsUpdateResult UpdateSafeGroundOrPitRespawn(HunterState hunter, TileMap map)
    {
        var tileSize = Tuning.TileSize;
        if (hunter.Grounded)
        {
            var col = (int)Math.Floor(hunter.X / tileSize);
            var row = (int)Math.Floor((hunter.Y + 0.5f) / tileSize);
            if (map[col, row] != Tile.Empty) _safe = ((col + 0.5f) * tileSize, hunter.Y);
            return default;
        }

        if (hunter.Y <= (map.Height + 1) * tileSize)
            return default;

        var dmg = DamageHunter(hunter, Tuning.PitDamage, ignoreInvulnerability: true);
        hunter.X = hunter.PrevX = _safe.X;
        hunter.Y = hunter.PrevY = _safe.Y;
        hunter.VX = hunter.VY = 0f;
        hunter.Grounded = true;
        return new VitalsUpdateResult(dmg.Hit, dmg.RunEnded, RespawnedFromPit: true);
    }

    static bool IsModifierAvailableInDraft(ModifierKind kind, IReadOnlyList<bool> unlockedWeapons)
    {
        if (ModifierCatalog.TryGetWeaponTarget(kind, out var weapon))
            return IsWeaponUnlocked(unlockedWeapons, weapon);
        if (ModifierCatalog.TryGetUnlockWeapon(kind, out var unlockWeapon))
            return !IsWeaponUnlocked(unlockedWeapons, unlockWeapon);
        return true;
    }

    static bool IsWeaponUnlocked(IReadOnlyList<bool> unlockedWeapons, WeaponKind weapon)
    {
        var index = (int)weapon;
        return (uint)index < (uint)unlockedWeapons.Count && unlockedWeapons[index];
    }

    GeneratedRoom LoadNextRoom(HunterState hunter)
    {
        var nextRoom = RoomGenerator.Generate(_rng.Next());
        PortalPosition = nextRoom.Portal;
        hunter.X = hunter.PrevX = nextRoom.Spawn.X;
        hunter.Y = hunter.PrevY = nextRoom.Spawn.Y;
        hunter.VX = hunter.VY = 0f;
        hunter.Grounded = false;
        _safe = nextRoom.Spawn;
        return nextRoom;
    }

    void ApplyLevelLoadModifiers(HunterState hunter)
    {
        var healStacks = GetModifierStacks(ModifierKind.HealthRestoreOnWaveClear);
        if (healStacks > 0)
            hunter.Health = Math.Min(MaxHealth, hunter.Health + healStacks * Tuning.HealthRestorePerStack);
    }

    bool IsHunterInPortal(HunterState hunter) =>
        MathF.Abs(hunter.X - PortalPosition.X) <= Tuning.PortalRadius + HalfWidth &&
        HunterInVerticalPortalBounds(hunter);

    bool HunterInVerticalPortalBounds(HunterState hunter) =>
        hunter.Y >= PortalPosition.Y - Tuning.PortalHeight &&
        hunter.Y - Tuning.HunterHeight <= PortalPosition.Y;
}
