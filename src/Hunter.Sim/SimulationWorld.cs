namespace Hunter.Sim;

/// <summary>End-of-run stats displayed on the end screen and compared against the best run.</summary>
public readonly record struct RunSummary(
    float SurvivalTimeSeconds,
    int WavesCleared,
    int Seed,
    Difficulty Difficulty = Difficulty.Normal);

/// <summary>Headless, deterministic simulation driven by one <see cref="InputSnapshot"/> per tick.</summary>
public sealed class SimulationWorld
{
    TileMap _map;
    readonly Collision _collision;
    readonly HunterMovement _movement;
    readonly WaveDirector _waveDirector;
    readonly RunProgression _progression;
    readonly Projectiles _projectiles;
    readonly Weapons _weapons = new();
    readonly Enemies _enemies = new();

    public HunterState Hunter { get; } = new();
    public IReadOnlyList<Enemy> Enemies => _enemies.Items;
    public IReadOnlyList<PendingSpawn> PendingSpawns => _waveDirector.PendingSpawns;
    public int Seed { get; }
    public Difficulty Difficulty { get; }
    public int WaveNumber => _waveDirector.WaveNumber;
    public int WavesCleared => _progression.WavesCleared;
    public bool IsWaveActive => _waveDirector.IsWaveActive;
    public bool IsWaveCleared => _waveDirector.IsWaveCleared;
    public float SurvivalTimeSeconds => _waveDirector.SurvivalTimeSeconds;
    public long TickCount { get; private set; }
    public TileMap Map => _map;
    public bool IsRunOver => _progression.IsRunOver;
    /// <summary>When true, Flow is held constant (used during Upgrade Draft and room transitions).</summary>
    public bool FlowFrozen
    {
        get => _progression.FlowFrozen;
        set => _progression.FlowFrozen = value;
    }
    /// <summary>True while the simulation is paused for an Upgrade Draft.</summary>
    public bool IsDraftOpen => _progression.IsDraftOpen;
    /// <summary>True when the exit portal is open at <see cref="PortalPosition"/>.</summary>
    public bool IsPortalOpen => _progression.IsPortalOpen;
    /// <summary>The 3 non-duplicate modifier choices currently offered (empty when draft is closed).</summary>
    public IReadOnlyList<ModifierKind> DraftChoices => _progression.DraftChoices;
    public float MaxHealth => _progression.MaxHealth;
    public float MaxShield => _progression.MaxShield;
    public float MaxFlow => _progression.MaxFlow;

    /// <summary>The fixed projectile pool (active and free slots).</summary>
    public IReadOnlyList<Projectile> Projectiles => _projectiles.PlayerItems;
    /// <summary>The fixed enemy projectile pool (active and free slots).</summary>
    public IReadOnlyList<Projectile> EnemyProjectiles => _projectiles.EnemyItems;
    /// <summary>Active transient explosive blast effects for rendering.</summary>
    public IReadOnlyList<BlastEffect> BlastEffects => _projectiles.BlastEffects;
    public int ShotsFired => _weapons.ShotsFired;
    /// <summary>Currently equipped Weapon.</summary>
    public WeaponKind ActiveWeapon => _weapons.ActiveWeapon;
    /// <summary>Display name of the currently equipped Weapon.</summary>
    public string ActiveWeaponName => _weapons.ActiveWeaponName;
    /// <summary>Ordered 1..4 Weapon slot states for HUD rendering.</summary>
    public IReadOnlyList<WeaponSlotState> WeaponSlots => _weapons.WeaponSlots;
    /// <summary>Ticks of muzzle flash remaining; MuzzleX/MuzzleY is where it is drawn.</summary>
    public int MuzzleFlashTicks => _weapons.MuzzleFlashTicks;
    public float MuzzleX => _weapons.MuzzleX;
    public float MuzzleY => _weapons.MuzzleY;

    /// <summary>Unit aim direction from the hunter; keeps the last aim when input is unaimed.</summary>
    public (float X, float Y) Aim => _movement.Aim;
    public (float X, float Y) PortalPosition => _progression.PortalPosition;

    /// <summary>Raised when the hunter takes a hit (drives vignette, flash, blink, sound).</summary>
    public event Action? HunterHit;
    /// <summary>Raised once when Health reaches zero.</summary>
    public event Action? RunEnded;
    /// <summary>Raised when a projectile hits an enemy: (hitX, hitY, dirX, dirY).</summary>
    public event Action<float, float, float, float>? EnemyHit;
    /// <summary>Raised when an enemy is killed: (centerX, centerY, dirX, dirY).</summary>
    public event Action<float, float, float, float>? EnemyKilled;
    /// <summary>Raised when all enemies in the active wave are defeated.</summary>
    public event Action<int>? WaveCleared;
    /// <summary>Raised when an Upgrade Draft opens with 3 distinct modifier choices.</summary>
    public event Action<IReadOnlyList<ModifierKind>>? DraftOpened;
    /// <summary>Raised when the hunter enters the exit portal and loads the next Wave room.</summary>
    public event Action<int>? RoomTransitioned;
    /// <summary>Raised when the hunter fires: (pitch in [-1, 1], volume in [0, 1]), scaling with Flow.</summary>
    public event Action<float, float>? ShotFired;

    public SimulationWorld(
        TileMap map,
        (float X, float Y) spawn,
        int seed = 0,
        (float X, float Y)? portal = null,
        Difficulty difficulty = Difficulty.Normal)
    {
        _map = map;
        _collision = new Collision(map);
        _movement = new HunterMovement();
        Seed = seed;
        Difficulty = Tuning.NormalizeDifficulty(difficulty);
        _projectiles = new Projectiles(Difficulty);
        _waveDirector = new WaveDirector(map, seed, Difficulty);
        _progression = new RunProgression(seed, spawn, portal ?? ((map.Width - 1.5f) * Tuning.TileSize, spawn.Y));
        Hunter.Shield = Tuning.MaxShield;
        Hunter.Health = Tuning.MaxHealth;
        Hunter.X = Hunter.PrevX = spawn.X;
        Hunter.Y = Hunter.PrevY = spawn.Y;
    }

    /// <summary>Spawns a Walker enemy with horizontal center X and feet at Y.</summary>
    public Enemy SpawnWalker(float x, float y) => _enemies.SpawnWalker(x, y);

    /// <summary>Spawns a flying Drone enemy with horizontal center X and bottom at Y.</summary>
    public Enemy SpawnDrone(float x, float y) => _enemies.SpawnDrone(x, y);

    /// <summary>Spawns a stationary Turret enemy with horizontal center X and bottom at Y.</summary>
    public Enemy SpawnTurret(float x, float y) => _enemies.SpawnTurret(x, y);

    /// <summary>Spawns a heavy, slow Brute enemy with horizontal center X and feet at Y.</summary>
    public Enemy SpawnBrute(float x, float y) => _enemies.SpawnBrute(x, y);

    SimulationWorld(TileMap map, HunterMovement movement, RunProgression progression)
    {
        _map = map;
        _collision = new Collision(map);
        _movement = movement;
        Difficulty = Tuning.NormalizeDifficulty(Difficulty.Normal);
        _projectiles = new Projectiles(Difficulty);
        _waveDirector = new WaveDirector(map, 0, Difficulty);
        _progression = progression;
    }

    /// <summary>Returns true when the given Weapon has been unlocked in this Run.</summary>
    public bool IsWeaponUnlocked(WeaponKind kind) => _weapons.IsWeaponUnlocked(kind);

    /// <summary>Unlocks the given Weapon and equips it immediately if it was newly unlocked.</summary>
    public bool UnlockWeapon(WeaponKind kind) => _weapons.UnlockWeapon(kind);

    public RunSummary GetRunSummary() => new(SurvivalTimeSeconds, WavesCleared, Seed, Difficulty);

    /// <summary>Damages the hunter: Shield absorbs first, overflow hits Health. Ignored while invulnerable.</summary>
    public void DamageHunter(float amount)
    {
        var result = _progression.DamageHunter(Hunter, amount);
        RaiseDamageEvents(result.Hit, result.RunEnded);
    }

    /// <summary>Returns the number of stacks of a modifier currently held by the hunter.</summary>
    public int GetModifierStacks(ModifierKind kind) => _progression.GetModifierStacks(kind);

    /// <summary>Applies a stack of the given modifier to the hunter.</summary>
    public void ApplyModifier(ModifierKind kind)
    {
        if (_progression.ApplyModifier(Hunter, kind) is { } weapon)
            UnlockWeapon(weapon);
    }

    /// <summary>Selects one of the 3 offered Upgrade Draft choices and closes the draft.</summary>
    public void SelectDraftChoice(int index)
    {
        if (_progression.SelectDraftChoice(Hunter, index) is { } weapon)
            UnlockWeapon(weapon);
    }

    /// <summary>Starts a wave (or the next wave when <paramref name="waveNumber"/> is omitted).</summary>
    public void StartWave(int? waveNumber = null) =>
        _waveDirector.StartWave(waveNumber, Hunter.X, Hunter.Y);

    void UpdateCombat(InputSnapshot input)
    {
        _weapons.UpdateSelection(input);
        _projectiles.UpdateBlastEffects();
        var playerProjectileResult = _projectiles.UpdatePlayerProjectiles(_map, _enemies.Items);
        foreach (var hit in playerProjectileResult.Hits)
            EnemyHit?.Invoke(hit.HitX, hit.HitY, hit.DirX, hit.DirY);
        foreach (var kill in playerProjectileResult.Kills)
            EnemyKilled?.Invoke(kill.CenterX, kill.CenterY, kill.DirX, kill.DirY);
        foreach (var damage in _projectiles.UpdateEnemyProjectiles(_map, Hunter))
            DamageHunter(damage);
        FireActiveWeapon(input);
        var enemiesResult = _enemies.Update(_map, _collision, Hunter, WaveNumber);
        foreach (var damage in enemiesResult.HunterDamages)
            DamageHunter(damage);
        foreach (var shot in enemiesResult.Shots)
            SpawnEnemyProjectile(shot.X, shot.Y, shot.DirX, shot.DirY, shot.Damage);
    }

    void FireActiveWeapon(InputSnapshot input)
    {
        var spec = WeaponCatalog.GetSpec(_weapons.ActiveWeapon);
        var modifiers = new WeaponModifierStacks(
            GetModifierStacks(ModifierKind.FlowMaxBonus),
            GetModifierStacks(spec.FireRateModifier),
            GetModifierStacks(spec.ProjectileSpeedModifier),
            GetModifierStacks(spec.DamageModifier));
        var result = _weapons.UpdateWeapon(input, Hunter, Aim, _map, modifiers);
        if (!result.ShotFired) return;

        ShotFired?.Invoke(result.Pitch, result.Volume);
        for (var i = 0; i < result.Projectiles.Count; i++)
        {
            var request = result.Projectiles[i];
            if (!SpawnPlayerProjectile(request.X, request.Y, request.DirX, request.DirY, request.Speed, request.Damage, request.WeaponKind))
                break;
        }
    }
    public void Tick(InputSnapshot input)
    {
        var hunter = Hunter;
        hunter.PrevX = hunter.X;
        hunter.PrevY = hunter.Y;
        if (IsRunOver || IsDraftOpen) return;
        TickCount++;

        var movementResult = _movement.Step(
            hunter,
            input,
            _collision,
            GetModifierStacks(ModifierKind.DoubleJumpHeight),
            GetModifierStacks(ModifierKind.WallKickResetWindow));
        if (movementResult.WallKicked)
            _progression.ApplyWallKickFlowBonus(hunter);
        UpdateVitals();
        _progression.UpdateFlow(hunter);
        UpdateCombat(input);
        UpdateWaveAndPortal();
    }

    void UpdateVitals()
    {
        var result = _progression.UpdateVitals(Hunter, _map);
        if (result.RespawnedFromPit)
            _movement.ResetCoyote();
        RaiseDamageEvents(result.Hit, result.RunEnded);
    }

    void RaiseDamageEvents(bool hit, bool runEnded)
    {
        if (hit) HunterHit?.Invoke();
        if (runEnded) RunEnded?.Invoke();
    }

    void UpdateWaveAndPortal()
    {
        if (!IsRunOver && _waveDirector.Update(Hunter.X, Hunter.Y, _enemies.Items.Count, _enemies.SpawnByKind))
        {
            var choices = _progression.OnWaveCleared(Hunter, _weapons.WeaponSlots);
            WaveCleared?.Invoke(_waveDirector.WaveNumber);
            DraftOpened?.Invoke(choices);
        }

        if (_progression.TryEnterPortal(Hunter) is { } nextRoom)
            TransitionToRoom(nextRoom);
    }

    void TransitionToRoom(GeneratedRoom nextRoom)
    {
        _map = nextRoom.Map;
        _collision.SetMap(_map);
        _waveDirector.SetMap(_map);
        _enemies.Clear();
        _projectiles.Clear();
        _waveDirector.StartWave(null, Hunter.X, Hunter.Y);
        RoomTransitioned?.Invoke(_waveDirector.WaveNumber);
    }

    void SpawnEnemyProjectile(float x, float y, float dirX, float dirY, float damage) =>
        _projectiles.SpawnEnemyProjectile(x, y, dirX, dirY, damage);

    bool SpawnPlayerProjectile(float x, float y, float dirX, float dirY, float speed, float damage, WeaponKind weaponKind) =>
        _projectiles.SpawnPlayerProjectile(x, y, dirX, dirY, speed, damage, weaponKind);

    internal SimulationWorld CloneForReachability()
    {
        var copy = new SimulationWorld(_map, _movement.Clone(), _progression.Clone())
        {
            TickCount = TickCount,
        };
        copy.Hunter.X = Hunter.X;
        copy.Hunter.Y = Hunter.Y;
        copy.Hunter.PrevX = Hunter.PrevX;
        copy.Hunter.PrevY = Hunter.PrevY;
        copy.Hunter.VX = Hunter.VX;
        copy.Hunter.VY = Hunter.VY;
        copy.Hunter.Grounded = Hunter.Grounded;
        copy.Hunter.CanDoubleJump = Hunter.CanDoubleJump;
        copy.Hunter.Shield = Hunter.Shield;
        copy.Hunter.Health = Hunter.Health;
        copy.Hunter.Invulnerable = Hunter.Invulnerable;
        return copy;
    }
}
