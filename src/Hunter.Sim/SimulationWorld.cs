namespace Hunter.Sim;

/// <summary>Headless, deterministic simulation driven by one <see cref="InputSnapshot"/> per tick.</summary>
public sealed class SimulationWorld
{
    const float Eps = 0.01f;
    const float Half = Tuning.HunterWidth / 2;
    const int T = Tuning.TileSize;

    readonly TileMap _map;
    int _coyote, _buffer, _wallGrace, _wallDir, _dropTimer, _fireCooldown;
    readonly Projectile[] _projectiles = CreatePool();
    readonly List<Enemy> _enemies = new();
    bool _prevJumpHeld;
    int _sinceHit = int.MaxValue / 2, _invuln;
    (float X, float Y) _safe;

    public HunterState Hunter { get; } = new();
    public IReadOnlyList<Enemy> Enemies => _enemies;
    public long TickCount { get; private set; }
    public TileMap Map => _map;
    public bool IsRunOver { get; private set; }
    /// <summary>When true, Flow is held constant (used during Upgrade Draft and room transitions).</summary>
    public bool FlowFrozen { get; set; }

    /// <summary>Raised when the hunter takes a hit (drives vignette, flash, blink, sound).</summary>
    public event Action? HunterHit;
    /// <summary>Raised once when Health reaches zero.</summary>
    public event Action? RunEnded;
    /// <summary>Raised when a projectile hits an enemy: (hitX, hitY, dirX, dirY).</summary>
    public event Action<float, float, float, float>? EnemyHit;
    /// <summary>Raised when an enemy is killed: (centerX, centerY, dirX, dirY).</summary>
    public event Action<float, float, float, float>? EnemyKilled;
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
            h.Shield = Math.Min(Tuning.MaxShield, h.Shield + Tuning.ShieldRechargePerSecond * Tuning.Dt);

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
        var speed = MathF.Abs(h.VX);
        var gain = 0f;
        if (speed >= Tuning.FlowMinMoveSpeed)
        {
            var ratio = Math.Min(speed / Tuning.RunSpeed, 1.5f);
            gain += ratio * Tuning.FlowSpeedGainPerSecond;
        }
        if (!h.Grounded)
            gain += Tuning.FlowAirGainPerSecond;

        if (gain > 0f)
            h.Flow = Math.Min(Tuning.MaxFlow, h.Flow + gain * Tuning.Dt);
        else
            h.Flow = Math.Max(0f, h.Flow - Tuning.FlowDecayPerSecond * Tuning.Dt);
    }

    /// <summary>The fixed projectile pool (active and free slots).</summary>
    public IReadOnlyList<Projectile> Projectiles => _projectiles;
    public int ShotsFired { get; private set; }
    /// <summary>Ticks of muzzle flash remaining; MuzzleX/MuzzleY is where it is drawn.</summary>
    public int MuzzleFlashTicks { get; private set; }
    public float MuzzleX { get; private set; }
    public float MuzzleY { get; private set; }

    /// <summary>Unit aim direction from the hunter; keeps the last aim when input is unaimed.</summary>
    public (float X, float Y) Aim { get; private set; } = (1, 0);

    public SimulationWorld(TileMap map, (float X, float Y) spawn)
    {
        _map = map;
        Hunter.Shield = Tuning.MaxShield;
        Hunter.Health = Tuning.MaxHealth;
        _safe = spawn;
        Hunter.X = Hunter.PrevX = spawn.X;
        Hunter.Y = Hunter.PrevY = spawn.Y;
    }

    /// <summary>Spawns a Walker enemy with horizontal center X and feet at Y.</summary>
    public Enemy SpawnWalker(float x, float y)
    {
        var e = new Enemy
        {
            Kind = EnemyKind.Walker,
            X = x, PrevX = x,
            Y = y, PrevY = y,
            Width = Tuning.WalkerWidth,
            Height = Tuning.WalkerHeight,
            Health = Tuning.WalkerHealth,
            MaxHealth = Tuning.WalkerHealth,
            Alive = true,
        };
        _enemies.Add(e);
        return e;
    }

    public void Tick(InputSnapshot input)
    {
        var h = Hunter;
        h.PrevX = h.X; h.PrevY = h.Y;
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
                h.Flow = Math.Min(Tuning.MaxFlow, h.Flow + Tuning.FlowWallKickBonus);
        }
        else if (_buffer > 0 && !h.Grounded && h.CanDoubleJump)
        {
            h.VY = -Tuning.DoubleJumpSpeed;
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
                _wallGrace = Tuning.WallKickGraceTicks;
            }
            else if (_wallGrace > 0) _wallGrace--;
        }
        UpdateVitals();
        UpdateFlow();

        UpdateProjectiles();
        UpdateWeapon(input);
        UpdateEnemies();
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

            var dx = Hunter.X - e.X;
            var targetVx = MathF.Abs(dx) > 4f ? MathF.Sign(dx) * Tuning.WalkerSpeed : 0f;
            var step = Tuning.WalkerAccel * Tuning.Dt;
            e.VX = e.VX < targetVx ? Math.Min(e.VX + step, targetVx) : Math.Max(e.VX - step, targetVx);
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
                DamageHunter(Tuning.WalkerContactDamage);
            }
        }
    }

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
        _fireCooldown = Math.Max(1, (int)MathF.Round(Tuning.PulseFireInterval / (1f + Tuning.FlowReloadBonus * flow)));
        ShotsFired++;
        ShotFired?.Invoke(-0.15f + 0.65f * flow, 0.45f + 0.55f * flow);
        if (Hunter.Grounded)
        {
            Hunter.VX -= Aim.X * Tuning.GroundRecoil;
        }
        else
        {
            Hunter.VX -= Aim.X * Tuning.AirRecoil;
            Hunter.VY = Math.Min(Hunter.VY - Aim.Y * Tuning.AirRecoil, Tuning.MaxFallSpeed);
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
        slot.VX = Aim.X * Tuning.PulseSpeed;
        slot.VY = Aim.Y * Tuning.PulseSpeed;
        slot.Damage = Tuning.PulseDamage * (1f + Tuning.FlowDamageBonus * flow);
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
                hitEnemy.VX += dirX * Tuning.WalkerHitKnockback;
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
