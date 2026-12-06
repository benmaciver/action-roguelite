namespace Hunter.Sim;

public sealed partial class SimulationWorld
{
    public float MaxHealth => Tuning.MaxHealth + GetModifierStacks(ModifierKind.HealthCapacity) * Tuning.HealthCapacityPerStack;
    public float MaxShield => Tuning.MaxShield + GetModifierStacks(ModifierKind.ShieldCapacity) * Tuning.ShieldCapacityPerStack;
    public float MaxFlow => Tuning.MaxFlow;

    /// <summary>Damages the hunter: Shield absorbs first, overflow hits Health. Ignored while invulnerable.</summary>
    public void DamageHunter(float amount) => ApplyDamage(amount, ignoreInvulnerability: false);

    /// <summary>Returns the number of stacks of a modifier currently held by the hunter.</summary>
    public int GetModifierStacks(ModifierKind kind) =>
        _modifiers.TryGetValue(kind, out var count) ? count : 0;

    /// <summary>Applies a stack of the given modifier to the hunter.</summary>
    public void ApplyModifier(ModifierKind kind)
    {
        _modifiers[kind] = GetModifierStacks(kind) + 1;
        if (kind == ModifierKind.ShieldCapacity)
            Hunter.Shield = Math.Min(MaxShield, Hunter.Shield + Tuning.ShieldCapacityPerStack);
        else if (kind == ModifierKind.HealthCapacity)
            Hunter.Health = Math.Min(MaxHealth, Hunter.Health + Tuning.HealthCapacityPerStack);
        else if (kind == ModifierKind.UnlockShotgun)
            UnlockWeapon(WeaponKind.Shotgun);
        else if (kind == ModifierKind.UnlockRailgun)
            UnlockWeapon(WeaponKind.Railgun);
        else if (kind == ModifierKind.UnlockGrenadeLauncher)
            UnlockWeapon(WeaponKind.GrenadeLauncher);
    }

    /// <summary>Selects one of the 3 offered Upgrade Draft choices and closes the draft.</summary>
    public void SelectDraftChoice(int index)
    {
        if (!IsDraftOpen)
            throw new InvalidOperationException("Upgrade Draft is not open.");
        if ((uint)index >= (uint)_draftChoices.Count)
            throw new ArgumentOutOfRangeException(nameof(index));

        var chosen = _draftChoices[index];
        ApplyModifier(chosen);
        _draftChoices.Clear();
        IsDraftOpen = false;
        IsPortalOpen = true;
    }

    /// <summary>Starts a wave (or the next wave when <paramref name="waveNumber"/> is omitted).</summary>
    public void StartWave(int? waveNumber = null) =>
        _waveDirector.StartWave(waveNumber, Hunter.X, Hunter.Y);

    void ApplyDamage(float amount, bool ignoreInvulnerability)
    {
        if (IsRunOver || amount <= 0) return;
        if (_invuln > 0 && !ignoreInvulnerability) return;
        var hunter = Hunter;
        var absorbed = Math.Min(hunter.Shield, amount);
        hunter.Shield -= absorbed;
        hunter.Health = Math.Max(0, hunter.Health - (amount - absorbed));
        if (!FlowFrozen)
            hunter.Flow = Math.Max(0f, hunter.Flow - Tuning.FlowHitLoss);
        _sinceHit = 0;
        _invuln = Tuning.InvulnerabilityTicks;
        hunter.Invulnerable = true;
        HunterHit?.Invoke();
        if (hunter.Health <= 0)
        {
            IsRunOver = true;
            RunEnded?.Invoke();
        }
    }

    void UpdateVitals()
    {
        var hunter = Hunter;
        var tileSize = Tuning.TileSize;
        if (_invuln > 0) _invuln--;
        hunter.Invulnerable = _invuln > 0;
        if (_sinceHit < int.MaxValue / 2) _sinceHit++;
        if (_sinceHit > Tuning.ShieldRechargeDelayTicks)
        {
            var rechargeMult = 1f + GetModifierStacks(ModifierKind.ShieldRecharge) * Tuning.ShieldRechargePerStack;
            hunter.Shield = Math.Min(MaxShield, hunter.Shield + Tuning.ShieldRechargePerSecond * rechargeMult * Tuning.Dt);
        }

        if (hunter.Grounded)
        {
            var col = (int)Math.Floor(hunter.X / tileSize);
            var row = (int)Math.Floor((hunter.Y + 0.5f) / tileSize);
            if (_map[col, row] != Tile.Empty) _safe = ((col + 0.5f) * tileSize, hunter.Y);
        }
        else if (hunter.Y > (_map.Height + 1) * tileSize)
        {
            ApplyDamage(Tuning.PitDamage, ignoreInvulnerability: true);
            hunter.X = hunter.PrevX = _safe.X;
            hunter.Y = hunter.PrevY = _safe.Y;
            hunter.VX = hunter.VY = 0;
            hunter.Grounded = true;
            _coyote = Tuning.CoyoteTicks;
        }
    }

    void UpdateFlow()
    {
        if (FlowFrozen) return;
        var hunter = Hunter;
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
        }
        else
        {
            var decayMult = MathF.Pow(Tuning.FlowDecayFactorPerStack, GetModifierStacks(ModifierKind.FlowDecayReduction));
            hunter.Flow = Math.Max(0f, hunter.Flow - Tuning.FlowDecayPerSecond * decayMult * Tuning.Dt);
        }
    }

    void UpdateWaveAndPortal()
    {
        if (!IsRunOver && _waveDirector.Update(Hunter.X, Hunter.Y, _enemies.Count, SpawnByKind))
        {
            WavesCleared++;
            var healStacks = GetModifierStacks(ModifierKind.HealthRestoreOnWaveClear);
            if (healStacks > 0)
                Hunter.Health = Math.Min(MaxHealth, Hunter.Health + healStacks * Tuning.HealthRestorePerStack);
            WaveCleared?.Invoke(_waveDirector.WaveNumber);
            OpenDraft();
        }
        if (IsPortalOpen && IsHunterInPortal())
            EnterPortal();
    }

    bool IsModifierAvailableInDraft(ModifierKind kind)
    {
        if (ModifierCatalog.TryGetWeaponTarget(kind, out var weapon))
            return IsWeaponUnlocked(weapon);

        return kind switch
        {
            ModifierKind.UnlockShotgun => !IsWeaponUnlocked(WeaponKind.Shotgun),
            ModifierKind.UnlockRailgun => !IsWeaponUnlocked(WeaponKind.Railgun),
            ModifierKind.UnlockGrenadeLauncher => !IsWeaponUnlocked(WeaponKind.GrenadeLauncher),
            _ => true,
        };
    }

    void OpenDraft()
    {
        _draftChoices.Clear();
        var pool = ModifierCatalog.All.Where(IsModifierAvailableInDraft).ToArray();
        var count = Math.Min(3, pool.Length);
        for (var i = 0; i < count; i++)
        {
            var swap = _rng.Next(i, pool.Length);
            (pool[i], pool[swap]) = (pool[swap], pool[i]);
            _draftChoices.Add(pool[i]);
        }
        IsDraftOpen = true;
        FlowFrozen = true;
        DraftOpened?.Invoke(_draftChoices);
    }

    bool IsHunterInPortal() =>
        MathF.Abs(Hunter.X - PortalPosition.X) <= Tuning.PortalRadius + HalfWidth &&
        Hunter.Y >= PortalPosition.Y - Tuning.PortalHeight &&
        Hunter.Y - Tuning.HunterHeight <= PortalPosition.Y;

    void EnterPortal()
    {
        var nextRoom = RoomGenerator.Generate(_rng.Next());
        _map = nextRoom.Map;
        _waveDirector.SetMap(_map);
        PortalPosition = nextRoom.Portal;
        IsPortalOpen = false;
        FlowFrozen = false;

        Hunter.X = Hunter.PrevX = nextRoom.Spawn.X;
        Hunter.Y = Hunter.PrevY = nextRoom.Spawn.Y;
        Hunter.VX = Hunter.VY = 0;
        Hunter.Grounded = false;
        _safe = nextRoom.Spawn;

        _enemies.Clear();
        _blastEffects.Clear();
        foreach (var proj in _projectiles) proj.Active = false;
        foreach (var proj in _enemyProjectiles) proj.Active = false;

        _waveDirector.StartWave(null, Hunter.X, Hunter.Y);
        RoomTransitioned?.Invoke(_waveDirector.WaveNumber);
    }
}
