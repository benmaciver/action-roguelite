namespace Hunter.Sim;

/// <summary>End-of-run stats displayed on the end screen and compared against the best run.</summary>
public readonly record struct RunSummary(float SurvivalTimeSeconds, int WavesCleared, int Seed);

/// <summary>Headless, deterministic simulation driven by one <see cref="InputSnapshot"/> per tick.</summary>
public sealed class SimulationWorld
{
    const float Eps = 0.01f;
    const float Half = Tuning.HunterWidth / 2;
    const int T = Tuning.TileSize;

    TileMap _map;
    readonly WaveDirector _waveDirector;
    readonly Random _rng;
    readonly Dictionary<ModifierKind, int> _modifiers = new();
    readonly List<ModifierKind> _draftChoices = new(3);
    int _coyote, _buffer, _wallGrace, _wallDir, _dropTimer, _fireCooldown;
    readonly Projectile[] _projectiles = CreatePool();
    readonly Projectile[] _enemyProjectiles = CreatePool();
    readonly List<Enemy> _enemies = new();
    bool _prevJumpHeld;
    int _sinceHit = int.MaxValue / 2, _invuln;
    (float X, float Y) _safe;

    public HunterState Hunter { get; } = new();
    public IReadOnlyList<Enemy> Enemies => _enemies;
    public IReadOnlyList<PendingSpawn> PendingSpawns => _waveDirector.PendingSpawns;
    public int Seed { get; }
    public int WaveNumber => _waveDirector.WaveNumber;
    public int WavesCleared { get; private set; }
    public bool IsWaveActive => _waveDirector.IsWaveActive;
    public bool IsWaveCleared => _waveDirector.IsWaveCleared;
    public float SurvivalTimeSeconds => _waveDirector.SurvivalTimeSeconds;
    public long TickCount { get; private set; }
    public TileMap Map => _map;
    public bool IsRunOver { get; private set; }
    /// <summary>When true, Flow is held constant (used during Upgrade Draft and room transitions).</summary>
    public bool FlowFrozen { get; set; }
    /// <summary>True while the simulation is paused for an Upgrade Draft.</summary>
    public bool IsDraftOpen { get; private set; }
    /// <summary>True when the exit portal is open at <see cref="PortalPosition"/>.</summary>
    public bool IsPortalOpen { get; private set; }
    /// <summary>The 3 non-duplicate modifier choices currently offered (empty when draft is closed).</summary>
    public IReadOnlyList<ModifierKind> DraftChoices => _draftChoices;

    public RunSummary GetRunSummary() => new(SurvivalTimeSeconds, WavesCleared, Seed);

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

    /// <summary>Damages the hunter: Shield absorbs first, overflow hits Health. Ignored while invulnerable.</summary>
    public void DamageHunter(float amount) => ApplyDamage(amount, false);

    void ApplyDamage(float amount, bool ignoreInvulnerability)
    {
        if (IsRunOver || amount <= 0) return;
        if (_invuln > 0 && !ignoreInvulnerability) return;
        var h = Hunter;
        var absorbed = Math.Min(h.Shield, amount);
        h.Shield -= absorbed;
        h.Health = Math.Max(0, h.Health - (amount - absorbed));
        if (!FlowFrozen)
            h.Flow = Math.Max(0f, h.Flow - Tuning.FlowHitLoss);
        _sinceHit = 0;
        _invuln = Tuning.InvulnerabilityTicks;
        h.Invulnerable = true;
        HunterHit?.Invoke();
        if (h.Health <= 0)
        {
            IsRunOver = true;
            RunEnded?.Invoke();
        }
    }

    void UpdateVitals()
    {
        var h = Hunter;
        if (_invuln > 0) _invuln--;
        h.Invulnerable = _invuln > 0;
        if (_sinceHit < int.MaxValue / 2) _sinceHit++;
        if (_sinceHit > Tuning.ShieldRechargeDelayTicks)
        {
            var rechargeMult = 1f + GetModifierStacks(ModifierKind.ShieldRecharge) * Tuning.ShieldRechargePerStack;
            h.Shield = Math.Min(MaxShield, h.Shield + Tuning.ShieldRechargePerSecond * rechargeMult * Tuning.Dt);
        }

        if (h.Grounded)
        {
            var col = (int)Math.Floor(h.X / T);
            var row = (int)Math.Floor((h.Y + 0.5f) / T);
            if (_map[col, row] != Tile.Empty) _safe = ((col + 0.5f) * T, h.Y);
        }
        else if (h.Y > (_map.Height + 1) * T)
        {
            ApplyDamage(Tuning.PitDamage, true);
            h.X = h.PrevX = _safe.X; h.Y = h.PrevY = _safe.Y;
            h.VX = h.VY = 0;
            h.Grounded = true;
            _coyote = Tuning.CoyoteTicks;
        }
    }

    void UpdateFlow()
    {
        if (FlowFrozen) return;
        var h = Hunter;
        var gainMult = 1f + GetModifierStacks(ModifierKind.FlowGainRate) * Tuning.FlowGainRatePerStack;
        var speed = MathF.Abs(h.VX);
        var gain = 0f;
        if (speed >= Tuning.FlowMinMoveSpeed)
        {
            var ratio = Math.Min(speed / Tuning.RunSpeed, 1.5f);
            gain += ratio * Tuning.FlowSpeedGainPerSecond * gainMult;
        }
        if (!h.Grounded)
            gain += Tuning.FlowAirGainPerSecond * gainMult;

        if (gain > 0f)
            h.Flow = Math.Min(Tuning.MaxFlow, h.Flow + gain * Tuning.Dt);
        else
        {
            var decayMult = MathF.Pow(Tuning.FlowDecayFactorPerStack, GetModifierStacks(ModifierKind.FlowDecayReduction));
            h.Flow = Math.Max(0f, h.Flow - Tuning.FlowDecayPerSecond * decayMult * Tuning.Dt);
        }
    }

    /// <summary>The fixed projectile pool (active and free slots).</summary>
    public IReadOnlyList<Projectile> Projectiles => _projectiles;
    /// <summary>The fixed enemy projectile pool (active and free slots).</summary>
    public IReadOnlyList<Projectile> EnemyProjectiles => _enemyProjectiles;
    public int ShotsFired { get; private set; }
    /// <summary>Ticks of muzzle flash remaining; MuzzleX/MuzzleY is where it is drawn.</summary>
    public int MuzzleFlashTicks { get; private set; }
    public float MuzzleX { get; private set; }
    public float MuzzleY { get; private set; }

    /// <summary>Unit aim direction from the hunter; keeps the last aim when input is unaimed.</summary>
    public (float X, float Y) Aim { get; private set; } = (1, 0);

    public (float X, float Y) PortalPosition { get; private set; }

    public SimulationWorld(TileMap map, (float X, float Y) spawn, int seed = 0, (float X, float Y)? portal = null)
    {
        _map = map;
        Seed = seed;
        _rng = new Random(seed);
        _waveDirector = new WaveDirector(map, seed);
        Hunter.Shield = Tuning.MaxShield;
        Hunter.Health = Tuning.MaxHealth;
        _safe = spawn;
        PortalPosition = portal ?? ((map.Width - 1.5f) * Tuning.TileSize, spawn.Y);
        Hunter.X = Hunter.PrevX = spawn.X;
        Hunter.Y = Hunter.PrevY = spawn.Y;
    }

    /// <summary>Returns the number of stacks of a modifier currently held by the hunter.</summary>
    public int GetModifierStacks(ModifierKind kind) =>
        _modifiers.TryGetValue(kind, out var count) ? count : 0;

    /// <summary>Applies a stack of the given modifier to the hunter.</summary>
    public void ApplyModifier(ModifierKind kind)
    {
        _modifiers[kind] = GetModifierStacks(kind) + 1;
        if (kind == ModifierKind.ShieldCapacity)
            Hunter.Shield = Math.Min(MaxShield, Hunter.Shield + Tuning.ShieldCapacityPerStack);
    }

    public float MaxShield => Tuning.MaxShield + GetModifierStacks(ModifierKind.ShieldCapacity) * Tuning.ShieldCapacityPerStack;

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

    void OpenDraft()
    {
        _draftChoices.Clear();
        var pool = ModifierCatalog.All.ToArray();
        for (var i = 0; i < 3; i++)
        {
            var swap = _rng.Next(i, pool.Length);
            (pool[i], pool[swap]) = (pool[swap], pool[i]);
            _draftChoices.Add(pool[i]);
        }
        IsDraftOpen = true;
        FlowFrozen = true;
        DraftOpened?.Invoke(_draftChoices);
    }

    /// <summary>Starts a wave (or the next wave when <paramref name="waveNumber"/> is omitted).</summary>
    public void StartWave(int? waveNumber = null) =>
        _waveDirector.StartWave(waveNumber, Hunter.X, Hunter.Y);

    internal SimulationWorld CloneForReachability()
    {
        var copy = new SimulationWorld(_map, _safe)
        {
            _coyote = _coyote,
            _buffer = _buffer,
            _wallGrace = _wallGrace,
            _wallDir = _wallDir,
            _dropTimer = _dropTimer,
            _prevJumpHeld = _prevJumpHeld,
            _sinceHit = _sinceHit,
            _invuln = _invuln,
            TickCount = TickCount,
            IsRunOver = IsRunOver,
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
        var e = new Enemy
        {
            Kind = kind,
            X = x, PrevX = x,
            Y = y, PrevY = y,
            Width = width,
            Height = height,
            Health = health,
            MaxHealth = health,
            Alive = true,
            FireCooldown = initialCooldown,
        };
        _enemies.Add(e);
        return e;
    }

    public void Tick(InputSnapshot input)
    {
        var h = Hunter;
        h.PrevX = h.X; h.PrevY = h.Y;
        if (IsRunOver || IsDraftOpen) return;
        TickCount++;

        var jumpPressed = input.JumpHeld && !_prevJumpHeld;
        _prevJumpHeld = input.JumpHeld;

        if (jumpPressed)
        {
            if (input.Down && h.Grounded && StandingOnlyOnOneWay())
            {
                _dropTimer = Tuning.DropThroughTicks;
                h.VY = Tuning.DropThroughKick;
                h.Grounded = false;
                _coyote = 0;
            }
            else if (!input.Down) _buffer = Tuning.JumpBufferTicks;
        }

        if (_buffer > 0 && _coyote > 0)
        {
            h.VY = -Tuning.JumpSpeed;
            _buffer = 0; _coyote = 0;
            h.Grounded = false;
        }
        else if (_buffer > 0 && !h.Grounded && _wallGrace > 0)
        {
            h.VX = -_wallDir * Tuning.WallKickSpeedX;
            h.VY = -Tuning.WallKickSpeedY;
            h.CanDoubleJump = true;
            _buffer = 0; _wallGrace = 0;
            if (!FlowFrozen)
            {
                var gainMult = 1f + GetModifierStacks(ModifierKind.FlowGainRate) * Tuning.FlowGainRatePerStack;
                h.Flow = Math.Min(Tuning.MaxFlow, h.Flow + Tuning.FlowWallKickBonus * gainMult);
            }
        }
        else if (_buffer > 0 && !h.Grounded && h.CanDoubleJump)
        {
            h.VY = -Tuning.DoubleJumpSpeed * (1f + GetModifierStacks(ModifierKind.DoubleJumpHeight) * Tuning.DoubleJumpSpeedPerStack);
            h.CanDoubleJump = false;
            _buffer = 0;
        }
        else if (_buffer > 0) _buffer--;

        if (!input.JumpHeld && h.VY < -Tuning.JumpCutSpeed) h.VY = -Tuning.JumpCutSpeed;

        UpdateAim(input);
        HorizontalVelocity(input.MoveX);
        h.VY = Math.Min(h.VY + Tuning.Gravity * Tuning.Dt, Tuning.MaxFallSpeed);
        if (_dropTimer > 0) _dropTimer--;

        MoveX();
        MoveY();

        _coyote = h.Grounded ? Tuning.CoyoteTicks : Math.Max(0, _coyote - 1);
        if (h.Grounded)
        {
            h.CanDoubleJump = true;
            _wallGrace = 0;
            _wallDir = 0;
        }
        else
        {
            var wall = TouchingWall();
            if (wall != 0)
            {
                _wallDir = wall;
                _wallGrace = Tuning.WallKickGraceTicks + GetModifierStacks(ModifierKind.WallKickResetWindow) * Tuning.WallKickGraceTicksPerStack;
            }
            else if (_wallGrace > 0) _wallGrace--;
        }
        UpdateVitals();
        UpdateFlow();

        UpdateProjectiles();
        UpdateEnemyProjectiles();
        UpdateWeapon(input);
        UpdateEnemies();
        if (!IsRunOver && _waveDirector.Update(Hunter.X, Hunter.Y, _enemies.Count, SpawnByKind))
        {
            WavesCleared++;
            var healStacks = GetModifierStacks(ModifierKind.HealthRestoreOnWaveClear);
            if (healStacks > 0)
                Hunter.Health = Math.Min(Tuning.MaxHealth, Hunter.Health + healStacks * Tuning.HealthRestorePerStack);
            WaveCleared?.Invoke(_waveDirector.WaveNumber);
            OpenDraft();
        }
        if (IsPortalOpen && IsHunterInPortal())
            EnterPortal();
    }

    bool IsHunterInPortal() =>
        MathF.Abs(Hunter.X - PortalPosition.X) <= Tuning.PortalRadius + Half &&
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
        foreach (var p in _projectiles) p.Active = false;
        foreach (var p in _enemyProjectiles) p.Active = false;

        _waveDirector.StartWave(null, Hunter.X, Hunter.Y);
        RoomTransitioned?.Invoke(_waveDirector.WaveNumber);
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
        var bottom = (_map.Height + 1) * T;
        for (var i = _enemies.Count - 1; i >= 0; i--)
        {
            var e = _enemies[i];
            if (!e.Alive) { _enemies.RemoveAt(i); continue; }
            e.PrevX = e.X; e.PrevY = e.Y;
            if (e.HitFlashTicks > 0) e.HitFlashTicks--;

            if (e.Kind == EnemyKind.Drone)
            {
                UpdateDrone(e);
                continue;
            }
            if (e.Kind == EnemyKind.Turret)
            {
                UpdateEnemyRangedAttack(e, Tuning.TurretRange, Tuning.TurretFireInterval, Tuning.TurretShotDamage);
                continue;
            }

            var isBrute = e.Kind == EnemyKind.Brute;
            var maxSpeed = isBrute ? Tuning.BruteSpeed : Tuning.WalkerSpeed;
            var accel = isBrute ? Tuning.BruteAccel : Tuning.WalkerAccel;
            var contactDamage = isBrute ? Tuning.BruteContactDamage : Tuning.WalkerContactDamage;

            var dx = Hunter.X - e.X;
            var targetVx = MathF.Abs(dx) > 4f ? MathF.Sign(dx) * maxSpeed : 0f;
            e.VX = Approach(e.VX, targetVx, accel * Tuning.Dt);
            e.VY = Math.Min(e.VY + Tuning.Gravity * Tuning.Dt, Tuning.MaxFallSpeed);

            var (nx, nvx) = MoveBodyX(e.X, e.Y, e.VX, e.Width / 2, e.Height);
            e.X = nx; e.VX = nvx;
            var (ny, nvy, grounded) = MoveBodyY(e.X, e.Y, e.VY, e.Width / 2, e.Height, allowOneWay: true);
            e.Y = ny; e.VY = nvy; e.Grounded = grounded;

            if (e.Y > bottom)
            {
                e.Alive = false;
                _enemies.RemoveAt(i);
                continue;
            }

            if (BoxesOverlap(Hunter.X - Half, Hunter.Y - Tuning.HunterHeight, Hunter.X + Half, Hunter.Y,
                e.X - e.Width / 2, e.Y - e.Height, e.X + e.Width / 2, e.Y))
            {
                DamageHunter(contactDamage);
            }
        }
    }

    void UpdateDrone(Enemy e)
    {
        var targetX = Hunter.X;
        var targetY = Hunter.Y - Tuning.HunterHeight * 1.3f;
        var dx = targetX - e.X;
        var dy = targetY - (e.Y - e.Height / 2f);
        var dist = MathF.Sqrt(dx * dx + dy * dy);
        var targetVx = 0f;
        var targetVy = 0f;
        if (dist > Tuning.DronePreferredRange && dist > 1f)
        {
            targetVx = dx / dist * Tuning.DroneSpeed;
            targetVy = dy / dist * Tuning.DroneSpeed;
        }
        var step = Tuning.DroneAccel * Tuning.Dt;
        e.VX = Approach(e.VX, targetVx, step);
        e.VY = Approach(e.VY, targetVy, step);

        var (nx, nvx) = MoveBodyX(e.X, e.Y, e.VX, e.Width / 2, e.Height);
        e.X = nx; e.VX = nvx;
        var (ny, nvy, _) = MoveBodyY(e.X, e.Y, e.VY, e.Width / 2, e.Height, allowOneWay: false);
        e.Y = ny; e.VY = nvy;
        e.Grounded = false;

        if (BoxesOverlap(Hunter.X - Half, Hunter.Y - Tuning.HunterHeight, Hunter.X + Half, Hunter.Y,
            e.X - e.Width / 2, e.Y - e.Height, e.X + e.Width / 2, e.Y))
        {
            DamageHunter(Tuning.DroneContactDamage);
        }

        UpdateEnemyRangedAttack(e, Tuning.DroneFireRange, Tuning.DroneFireInterval, Tuning.DroneShotDamage);
    }

    void UpdateEnemyRangedAttack(Enemy e, float range, int fireInterval, float damage)
    {
        if (e.TelegraphTicks > 0)
        {
            e.TelegraphTicks--;
            if (e.TelegraphTicks == 0)
            {
                SpawnEnemyProjectile(e.X, e.Y - e.Height / 2f, e.AimX, e.AimY, damage);
                e.FireCooldown = fireInterval;
            }
            return;
        }

        if (e.FireCooldown > 0) { e.FireCooldown--; return; }

        var ex = e.X;
        var ey = e.Y - e.Height / 2f;
        var hx = Hunter.X;
        var hy = Hunter.Y - Tuning.HunterHeight / 2f;
        var dx = hx - ex;
        var dy = hy - ey;
        var dist = MathF.Sqrt(dx * dx + dy * dy);
        if (dist > range || dist < 1f) return;
        if (SegmentHitsSolid(ex, ey, hx, hy, out _, out _)) return;

        e.AimX = dx / dist;
        e.AimY = dy / dist;
        e.TelegraphTicks = Tuning.EnemyTelegraphTicks;
    }

    void SpawnEnemyProjectile(float x, float y, float dirX, float dirY, float damage)
    {
        var slot = Array.Find(_enemyProjectiles, p => !p.Active);
        if (slot == null) return;
        slot.Active = true;
        slot.X = slot.PrevX = x;
        slot.Y = slot.PrevY = y;
        slot.VX = dirX * Tuning.EnemyShotSpeed;
        slot.VY = dirY * Tuning.EnemyShotSpeed;
        slot.Damage = damage;
    }

    void UpdateEnemyProjectiles()
    {
        var bottom = _map.Height * T + T;
        var hMinX = Hunter.X - Half;
        var hMaxX = Hunter.X + Half;
        var hMinY = Hunter.Y - Tuning.HunterHeight;
        var hMaxY = Hunter.Y;

        foreach (var p in _enemyProjectiles)
        {
            if (!p.Active) continue;
            p.PrevX = p.X; p.PrevY = p.Y;
            var nx = p.X + p.VX * Tuning.Dt;
            var ny = p.Y + p.VY * Tuning.Dt;
            var dx = nx - p.X; var dy = ny - p.Y;
            var segLen = MathF.Sqrt(dx * dx + dy * dy);
            var hitSolid = SegmentHitsSolid(p.X, p.Y, nx, ny, out var hx, out var hy);
            var maxT = hitSolid && segLen > 0.0001f
                ? MathF.Sqrt((hx - p.X) * (hx - p.X) + (hy - p.Y) * (hy - p.Y)) / segLen
                : 1f;

            if (SegmentHitsBox(p.X, p.Y, nx, ny, hMinX, hMinY, hMaxX, hMaxY, out var hitT) && hitT < maxT)
            {
                p.X += dx * hitT;
                p.Y += dy * hitT;
                p.Active = false;
                DamageHunter(p.Damage);
                continue;
            }

            if (hitSolid)
            {
                p.X = hx; p.Y = hy;
                p.Active = false;
                continue;
            }

            p.X = nx; p.Y = ny;
            if (ny > bottom || nx < -T || nx > (_map.Width + 1) * T || ny < -T) p.Active = false;
        }
    }

    static float Approach(float current, float target, float step) =>
        current < target ? Math.Min(current + step, target) : Math.Max(current - step, target);

    static bool BoxesOverlap(float ax0, float ay0, float ax1, float ay1, float bx0, float by0, float bx1, float by1) =>
        ax0 < bx1 && ax1 > bx0 && ay0 < by1 && ay1 > by0;

    static Projectile[] CreatePool()
    {
        var pool = new Projectile[Tuning.ProjectilePoolSize];
        for (var i = 0; i < pool.Length; i++) pool[i] = new Projectile();
        return pool;
    }

    void UpdateWeapon(InputSnapshot input)
    {
        if (MuzzleFlashTicks > 0) MuzzleFlashTicks--;
        if (_fireCooldown > 0) _fireCooldown--;
        if (!input.Fire || _fireCooldown > 0) return;
        var flow = Hunter.Flow;
        var maxFlowStacks = Hunter.IsMaxFlow ? GetModifierStacks(ModifierKind.FlowMaxBonus) : 0;
        var reloadMult = (1f + Tuning.FlowReloadBonus * flow + maxFlowStacks * Tuning.FlowMaxReloadBonusPerStack)
            * (1f + GetModifierStacks(ModifierKind.WeaponFireRate) * Tuning.WeaponFireRatePerStack);
        _fireCooldown = Math.Max(1, (int)MathF.Round(Tuning.PulseFireInterval / reloadMult));
        ShotsFired++;
        ShotFired?.Invoke(-0.15f + 0.65f * flow, 0.45f + 0.55f * flow);
        if (Hunter.Grounded)
        {
            Hunter.VX -= Aim.X * Tuning.GroundRecoil;
        }
        else
        {
            var recoil = Tuning.AirRecoil * (1f + GetModifierStacks(ModifierKind.AirRecoilStrength) * Tuning.AirRecoilPerStack);
            Hunter.VX -= Aim.X * recoil;
            Hunter.VY = Math.Min(Hunter.VY - Aim.Y * recoil, Tuning.MaxFallSpeed);
        }

        var cx = Hunter.X;
        var cy = Hunter.Y - Tuning.HunterHeight / 2;
        var mx = cx + Aim.X * Tuning.MuzzleDistance;
        var my = cy + Aim.Y * Tuning.MuzzleDistance;
        MuzzleX = mx; MuzzleY = my;
        MuzzleFlashTicks = Tuning.MuzzleFlashTicks;

        var slot = Array.Find(_projectiles, p => !p.Active);
        if (slot == null) return; // pool exhausted: shot is dropped
        if (SegmentHitsSolid(cx, cy, mx, my, out _, out _)) return; // muzzle is inside a wall
        slot.Active = true;
        slot.X = slot.PrevX = mx;
        slot.Y = slot.PrevY = my;
        var projSpeed = Tuning.PulseSpeed * (1f + GetModifierStacks(ModifierKind.WeaponProjectileSpeed) * Tuning.WeaponProjectileSpeedPerStack);
        slot.VX = Aim.X * projSpeed;
        slot.VY = Aim.Y * projSpeed;
        var dmgMult = (1f + Tuning.FlowDamageBonus * flow + maxFlowStacks * Tuning.FlowMaxDamageBonusPerStack)
            * (1f + GetModifierStacks(ModifierKind.WeaponDamage) * Tuning.WeaponDamagePerStack);
        slot.Damage = Tuning.PulseDamage * dmgMult;
    }

    void UpdateProjectiles()
    {
        var bottom = _map.Height * T + T;
        foreach (var p in _projectiles)
        {
            if (!p.Active) continue;
            p.PrevX = p.X; p.PrevY = p.Y;
            var nx = p.X + p.VX * Tuning.Dt;
            var ny = p.Y + p.VY * Tuning.Dt;
            var dx = nx - p.X; var dy = ny - p.Y;
            var segLen = MathF.Sqrt(dx * dx + dy * dy);
            var hitSolid = SegmentHitsSolid(p.X, p.Y, nx, ny, out var hx, out var hy);
            var maxT = hitSolid && segLen > 0.0001f
                ? MathF.Sqrt((hx - p.X) * (hx - p.X) + (hy - p.Y) * (hy - p.Y)) / segLen
                : 1f;

            Enemy? hitEnemy = null;
            var bestT = maxT;
            foreach (var e in _enemies)
            {
                if (!e.Alive) continue;
                if (SegmentHitsBox(p.X, p.Y, nx, ny,
                    e.X - e.Width / 2, e.Y - e.Height, e.X + e.Width / 2, e.Y, out var t) && t < bestT)
                {
                    bestT = t;
                    hitEnemy = e;
                }
            }

            if (hitEnemy != null)
            {
                p.X += dx * bestT;
                p.Y += dy * bestT;
                p.Active = false;
                var speed = MathF.Sqrt(p.VX * p.VX + p.VY * p.VY);
                var dirX = speed > 0.0001f ? p.VX / speed : 1f;
                var dirY = speed > 0.0001f ? p.VY / speed : 0f;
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
                hitEnemy.Health = Math.Max(0, hitEnemy.Health - p.Damage);
                EnemyHit?.Invoke(p.X, p.Y, dirX, dirY);
                if (hitEnemy.Health <= 0)
                {
                    hitEnemy.Alive = false;
                    EnemyKilled?.Invoke(hitEnemy.X, hitEnemy.Y - hitEnemy.Height / 2f, dirX, dirY);
                }
                continue;
            }

            if (hitSolid)
            {
                p.X = hx; p.Y = hy;
                p.Active = false;
                continue;
            }
            p.X = nx; p.Y = ny;
            if (ny > bottom) p.Active = false;
        }
    }

    static bool SegmentHitsBox(float x0, float y0, float x1, float y1,
        float minX, float minY, float maxX, float maxY, out float tEnter)
    {
        tEnter = 0f;
        var tExit = 1f;
        if (!ClipAxis(x0, x1 - x0, minX, maxX, ref tEnter, ref tExit)) return false;
        if (!ClipAxis(y0, y1 - y0, minY, maxY, ref tEnter, ref tExit)) return false;
        return tEnter <= tExit;
    }

    static bool ClipAxis(float p0, float d, float min, float max, ref float tEnter, ref float tExit)
    {
        if (MathF.Abs(d) < 1e-6f) return p0 >= min && p0 <= max;
        var inv = 1f / d;
        var t0 = (min - p0) * inv;
        var t1 = (max - p0) * inv;
        if (t0 > t1) (t0, t1) = (t1, t0);
        if (t0 > tEnter) tEnter = t0;
        if (t1 < tExit) tExit = t1;
        return tEnter <= tExit;
    }

    /// <summary>Samples the segment finely (finer than a tile); only solid tiles block, one-way platforms never do.</summary>
    bool SegmentHitsSolid(float x0, float y0, float x1, float y1, out float hitX, out float hitY)
    {
        var dx = x1 - x0; var dy = y1 - y0;
        var steps = Math.Max(1, (int)MathF.Ceiling(MathF.Sqrt(dx * dx + dy * dy) / 8f));
        for (var i = 1; i <= steps; i++)
        {
            var f = (float)i / steps;
            var x = x0 + dx * f; var y = y0 + dy * f;
            if (_map[(int)Math.Floor(x / T), (int)Math.Floor(y / T)] == Tile.Solid)
            {
                hitX = x; hitY = y;
                return true;
            }
        }
        hitX = x1; hitY = y1;
        return false;
    }

    void UpdateAim(InputSnapshot input)
    {
        var len = MathF.Sqrt(input.AimX * input.AimX + input.AimY * input.AimY);
        if (len > 0.0001f) Aim = (input.AimX / len, input.AimY / len);
    }

    void HorizontalVelocity(float moveX)
    {
        var h = Hunter;
        var target = Math.Clamp(moveX, -1f, 1f) * Tuning.RunSpeed;
        float accel;
        if (h.Grounded)
        {
            if (target == 0) accel = Tuning.GroundDecel;
            else accel = Math.Sign(target) != Math.Sign(h.VX) && h.VX != 0 ? Tuning.GroundTurnAccel : Tuning.GroundAccel;
        }
        else
        {
            var overspeedSameDir = target != 0 && Math.Sign(h.VX) == Math.Sign(target) && Math.Abs(h.VX) > Math.Abs(target);
            accel = target == 0 || overspeedSameDir ? Tuning.AirDrag : Tuning.AirAccel;
        }
        var step = accel * Tuning.Dt;
        h.VX = h.VX < target ? Math.Min(h.VX + step, target) : Math.Max(h.VX - step, target);
    }

    void MoveX()
    {
        var h = Hunter;
        var (nx, nvx) = MoveBodyX(h.X, h.Y, h.VX, Half, Tuning.HunterHeight);
        h.X = nx; h.VX = nvx;
    }

    void MoveY()
    {
        var h = Hunter;
        if (h.VY < 0)
        {
            var nyPre = h.Y + h.VY * Tuning.Dt;
            var row = (int)Math.Floor((nyPre - Tuning.HunterHeight) / T);
            var c0 = (int)Math.Floor((h.X - Half + Eps) / T);
            var c1 = (int)Math.Floor((h.X + Half - Eps) / T);
            for (var c = c0; c <= c1; c++)
                if (_map[c, row] == Tile.Solid)
                {
                    TryCornerCorrect(row, nyPre);
                    break;
                }
        }
        var (ny, nvy, grounded) = MoveBodyY(h.X, h.Y, h.VY, Half, Tuning.HunterHeight, _dropTimer == 0);
        h.Y = ny; h.VY = nvy; h.Grounded = grounded;
    }

    (float X, float VX) MoveBodyX(float x, float y, float vx, float halfW, float height)
    {
        var nx = x + vx * Tuning.Dt;
        var top = (int)Math.Floor((y - height + Eps) / T);
        var bottom = (int)Math.Floor((y - Eps) / T);
        if (vx > 0)
        {
            var col = (int)Math.Floor((nx + halfW) / T);
            for (var r = top; r <= bottom; r++)
                if (_map[col, r] == Tile.Solid) { nx = col * T - halfW; vx = 0; break; }
        }
        else if (vx < 0)
        {
            var col = (int)Math.Floor((nx - halfW) / T);
            for (var r = top; r <= bottom; r++)
                if (_map[col, r] == Tile.Solid) { nx = (col + 1) * T + halfW; vx = 0; break; }
        }
        return (nx, vx);
    }

    (float Y, float VY, bool Grounded) MoveBodyY(float x, float y, float vy, float halfW, float height, bool allowOneWay)
    {
        var ny = y + vy * Tuning.Dt;
        var c0 = (int)Math.Floor((x - halfW + Eps) / T);
        var c1 = (int)Math.Floor((x + halfW - Eps) / T);
        var grounded = false;

        if (vy >= 0)
        {
            var row = (int)Math.Floor(ny / T);
            var floorY = row * T;
            if (ny >= floorY && y <= floorY + Eps)
                for (var c = c0; c <= c1; c++)
                {
                    var tile = _map[c, row];
                    if (tile == Tile.Solid || (tile == Tile.OneWay && allowOneWay))
                    {
                        ny = floorY; vy = 0; grounded = true; break;
                    }
                }
        }
        else
        {
            var row = (int)Math.Floor((ny - height) / T);
            for (var c = c0; c <= c1; c++)
                if (_map[c, row] == Tile.Solid)
                {
                    ny = (row + 1) * T + height; vy = 0; break;
                }
        }
        return (ny, vy, grounded);
    }

    bool TryCornerCorrect(int ceilingRow, float ny)
    {
        var h = Hunter;
        var c0 = (int)Math.Floor((h.X - Half + Eps) / T);
        var c1 = (int)Math.Floor((h.X + Half - Eps) / T);
        var topRow = ceilingRow;
        var botRow = (int)Math.Floor((h.Y - Eps) / T);

        float? bestX = null;
        var bestDist = Tuning.CornerCorrectionPx + Eps;

        // Try nudging left past the leftmost blocking tile in ceilingRow
        for (var c = c0; c <= c1; c++)
        {
            if (_map[c, ceilingRow] != Tile.Solid) continue;
            var candX = c * T - Half;
            var dist = h.X - candX;
            if (dist > 0 && dist <= bestDist && SpanClear(candX, topRow, botRow))
            {
                bestX = candX;
                bestDist = dist;
            }
            break;
        }

        // Try nudging right past the rightmost blocking tile in ceilingRow
        for (var c = c1; c >= c0; c--)
        {
            if (_map[c, ceilingRow] != Tile.Solid) continue;
            var candX = (c + 1) * T + Half;
            var dist = candX - h.X;
            if (dist > 0 && dist <= bestDist && SpanClear(candX, topRow, botRow))
            {
                bestX = candX;
                bestDist = dist;
            }
            break;
        }

        if (!bestX.HasValue) return false;
        h.X = bestX.Value;
        return true;
    }

    bool SpanClear(float centerX, int topRow, int botRow)
    {
        var c0 = (int)Math.Floor((centerX - Half + Eps) / T);
        var c1 = (int)Math.Floor((centerX + Half - Eps) / T);
        for (var r = topRow; r <= botRow; r++)
            for (var c = c0; c <= c1; c++)
                if (_map[c, r] == Tile.Solid) return false;
        return true;
    }

    int TouchingWall()
    {
        var h = Hunter;
        var top = (int)Math.Floor((h.Y - Tuning.HunterHeight + Eps) / T);
        var bottom = (int)Math.Floor((h.Y - Eps) / T);
        var leftCol = (int)Math.Floor((h.X - Half - 1f) / T);
        for (var r = top; r <= bottom; r++)
            if (_map[leftCol, r] == Tile.Solid) return -1;
        var rightCol = (int)Math.Floor((h.X + Half + 1f) / T);
        for (var r = top; r <= bottom; r++)
            if (_map[rightCol, r] == Tile.Solid) return 1;
        return 0;
    }

    bool StandingOnlyOnOneWay()
    {
        var h = Hunter;
        var row = (int)Math.Floor((h.Y + 0.5f) / T);
        var c0 = (int)Math.Floor((h.X - Half + Eps) / T);
        var c1 = (int)Math.Floor((h.X + Half - Eps) / T);
        var oneWay = false;
        for (var c = c0; c <= c1; c++)
        {
            var t = _map[c, row];
            if (t == Tile.Solid) return false;
            if (t == Tile.OneWay) oneWay = true;
        }
        return oneWay;
    }
}
