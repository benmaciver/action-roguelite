namespace Hunter.Sim;

/// <summary>A telegraphed enemy spawn that will materialize when <see cref="TicksRemaining"/> reaches zero.</summary>
public sealed class PendingSpawn
{
    public EnemyKind Kind { get; internal set; }
    public float X { get; internal set; }
    public float Y { get; internal set; }
    public int TicksRemaining { get; internal set; }
}

/// <summary>
/// Controls telegraphed sub-wave spawns around the hunter, scaling spawn rate and enemy tier
/// weights with survival time, and detecting wave clear.
/// </summary>
internal sealed class WaveDirector
{
    TileMap _map;
    readonly Random _rng;
    readonly List<PendingSpawn> _pending = new();
    int _subWavesRemaining;
    int _subWaveTimer;
    int _survivalTicks;

    public IReadOnlyList<PendingSpawn> PendingSpawns => _pending;
    public int WaveNumber { get; private set; }
    public bool IsWaveActive { get; private set; }
    public bool IsWaveCleared { get; private set; }
    public float SurvivalTimeSeconds => _survivalTicks * Tuning.Dt;

    public WaveDirector(TileMap map, int seed)
    {
        _map = map;
        _rng = new Random(seed);
    }

    public void SetMap(TileMap map) => _map = map;

    public void StartWave(int? waveNumber, float hunterX, float hunterY)
    {
        WaveNumber = waveNumber ?? (WaveNumber + 1);
        IsWaveActive = true;
        IsWaveCleared = false;
        _pending.Clear();
        _subWavesRemaining = Tuning.SubWavesPerWave;
        ScheduleNextSubWave(hunterX, hunterY);
    }

    public bool Update(
        float hunterX,
        float hunterY,
        int aliveEnemyCount,
        Action<EnemyKind, float, float> spawnEnemy)
    {
        if (!IsWaveActive) return false;

        _survivalTicks++;

        for (var i = _pending.Count - 1; i >= 0; i--)
        {
            var p = _pending[i];
            p.TicksRemaining--;
            if (p.TicksRemaining <= 0)
            {
                _pending.RemoveAt(i);
                spawnEnemy(p.Kind, p.X, p.Y);
                aliveEnemyCount++;
            }
        }

        if (_subWavesRemaining > 0)
        {
            if (aliveEnemyCount == 0 && _pending.Count == 0)
            {
                ScheduleNextSubWave(hunterX, hunterY);
            }
            else
            {
                _subWaveTimer--;
                if (_subWaveTimer <= 0)
                    ScheduleNextSubWave(hunterX, hunterY);
            }
        }
        else if (_pending.Count == 0 && aliveEnemyCount == 0)
        {
            IsWaveActive = false;
            IsWaveCleared = true;
            return true;
        }

        return false;
    }

    void ScheduleNextSubWave(float hunterX, float hunterY)
    {
        _subWavesRemaining--;
        _subWaveTimer = GetSubWaveIntervalTicks(SurvivalTimeSeconds);

        var count = GetSubWaveEnemyCount(SurvivalTimeSeconds);
        for (var i = 0; i < count; i++)
        {
            var kind = RollEnemyKind(SurvivalTimeSeconds);
            if (TryFindSpawnPoint(kind, hunterX, hunterY, out var sx, out var sy))
            {
                _pending.Add(new PendingSpawn
                {
                    Kind = kind,
                    X = sx,
                    Y = sy,
                    TicksRemaining = Tuning.SpawnTelegraphTicks,
                });
            }
        }
    }

    static int GetSubWaveIntervalTicks(float survivalSeconds)
    {
        var t = Math.Clamp(survivalSeconds / 120f, 0f, 1f);
        return (int)MathF.Round(Tuning.BaseSubWaveIntervalTicks + (Tuning.MinSubWaveIntervalTicks - Tuning.BaseSubWaveIntervalTicks) * t);
    }

    static int GetSubWaveEnemyCount(float survivalSeconds)
    {
        return 2 + Math.Min(4, (int)(survivalSeconds / 30f));
    }

    EnemyKind RollEnemyKind(float survivalSeconds)
    {
        // Continuous tier weights based on survival time (in seconds):
        // Early (0s): mostly Walker, small Drone chance.
        // Mid-late (60-120s+): Drone, Turret, and Brute weights ramp up continuously.
        var t = Math.Clamp(survivalSeconds / 120f, 0f, 1f);
        var walkerWeight = MathF.Max(15f, 80f - 60f * t);
        var droneWeight = 15f + 25f * t;
        var turretWeight = 5f + 25f * t;
        var bruteWeight = MathF.Max(0f, -5f + 35f * t);

        var total = walkerWeight + droneWeight + turretWeight + bruteWeight;
        var roll = (float)_rng.NextDouble() * total;
        if (roll < walkerWeight) return EnemyKind.Walker;
        roll -= walkerWeight;
        if (roll < droneWeight) return EnemyKind.Drone;
        roll -= droneWeight;
        if (roll < turretWeight) return EnemyKind.Turret;
        return EnemyKind.Brute;
    }

    bool TryFindSpawnPoint(EnemyKind kind, float hunterX, float hunterY, out float x, out float y)
    {
        const int T = Tuning.TileSize;
        var minCol = 1;
        var maxCol = _map.Width - 2;
        if (maxCol < minCol)
        {
            x = hunterX; y = hunterY;
            return false;
        }

        var hunterCol = (int)MathF.Floor(hunterX / T);
        var minOffset = (int)MathF.Ceiling(Tuning.MinSpawnDistanceFromHunter / T);
        var maxOffset = (int)MathF.Floor(Tuning.MaxSpawnDistanceFromHunter / T);

        // First pass: sample around the hunter within [minOffset, maxOffset]
        for (var attempt = 0; attempt < 32; attempt++)
        {
            var dir = _rng.Next(2) == 0 ? -1 : 1;
            var dist = _rng.Next(minOffset, maxOffset + 1);
            var col = Math.Clamp(hunterCol + dir * dist, minCol, maxCol);
            if (MathF.Abs((col + 0.5f) * T - hunterX) < Tuning.MinSpawnDistanceFromHunter)
                continue;
            if (TryPlaceAtColumn(kind, col, out x, out y))
                return true;
        }

        // Fallback pass: scan columns at least MinSpawnDistanceFromHunter away
        for (var attempt = 0; attempt < 32; attempt++)
        {
            var col = _rng.Next(minCol, maxCol + 1);
            if (MathF.Abs((col + 0.5f) * T - hunterX) < Tuning.MinSpawnDistanceFromHunter)
                continue;
            if (TryPlaceAtColumn(kind, col, out x, out y))
                return true;
        }

        // Last resort: any valid column in the room
        for (var col = minCol; col <= maxCol; col++)
        {
            if (TryPlaceAtColumn(kind, col, out x, out y))
                return true;
        }

        x = 0; y = 0;
        return false;
    }

    bool TryPlaceAtColumn(EnemyKind kind, int col, out float x, out float y)
    {
        const int T = Tuning.TileSize;
        x = (col + 0.5f) * T;

        if (kind == EnemyKind.Drone)
        {
            var candidates = new List<int>();
            for (var r = 2; r < _map.Height - 2; r++)
            {
                if (_map[col, r] == Tile.Empty && _map[col, r - 1] == Tile.Empty)
                    candidates.Add(r);
            }
            if (candidates.Count == 0) { y = 0; return false; }
            var row = candidates[_rng.Next(candidates.Count)];
            y = (row + 1) * T;
            return true;
        }

        if (kind == EnemyKind.Turret)
        {
            var candidates = new List<float>();
            for (var r = 1; r < _map.Height - 1; r++)
            {
                if (_map[col, r] != Tile.Empty) continue;
                if (_map[col, r + 1] == Tile.Solid)
                    candidates.Add((r + 1) * T);
                else if (_map[col, r - 1] == Tile.Solid)
                    candidates.Add(r * T + Tuning.TurretHeight);
            }
            if (candidates.Count == 0) { y = 0; return false; }
            y = candidates[_rng.Next(candidates.Count)];
            return true;
        }

        // Walker or Brute: needs solid/one-way floor and 2 tiles of empty headroom
        var floorCandidates = new List<int>();
        for (var r = 2; r < _map.Height; r++)
        {
            if (_map[col, r] != Tile.Empty &&
                _map[col, r - 1] == Tile.Empty &&
                _map[col, r - 2] == Tile.Empty)
            {
                floorCandidates.Add(r);
            }
        }
        if (floorCandidates.Count == 0) { y = 0; return false; }
        var floorRow = floorCandidates[_rng.Next(floorCandidates.Count)];
        y = floorRow * T;
        return true;
    }
}
