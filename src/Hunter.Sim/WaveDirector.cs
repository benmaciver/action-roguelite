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
internal sealed partial class WaveDirector
{
    TileMap _map;
    readonly Random _rng;
    readonly Difficulty _difficulty;
    readonly List<PendingSpawn> _pending = new();
    int _subWavesRemaining;
    int _subWaveTimer;
    int _survivalTicks;

    public IReadOnlyList<PendingSpawn> PendingSpawns => _pending;
    public int WaveNumber { get; private set; }
    public bool IsWaveActive { get; private set; }
    public bool IsWaveCleared { get; private set; }
    public float SurvivalTimeSeconds => _survivalTicks * Tuning.Dt;

    public WaveDirector(TileMap map, int seed, Difficulty difficulty = Difficulty.Normal)
    {
        _map = map;
        _rng = new Random(seed);
        _difficulty = Enum.IsDefined(difficulty) ? difficulty : Difficulty.Normal;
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
            var pending = _pending[i];
            pending.TicksRemaining--;
            if (pending.TicksRemaining <= 0)
            {
                _pending.RemoveAt(i);
                spawnEnemy(pending.Kind, pending.X, pending.Y);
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
            if (TryFindSpawnPoint(kind, hunterX, hunterY, out var spawnX, out var spawnY))
            {
                _pending.Add(new PendingSpawn
                {
                    Kind = kind,
                    X = spawnX,
                    Y = spawnY,
                    TicksRemaining = Tuning.SpawnTelegraphTicks,
                });
            }
        }
    }

    static int GetSubWaveIntervalTicks(float survivalSeconds)
    {
        var timeRatio = Math.Clamp(survivalSeconds / 120f, 0f, 1f);
        return (int)MathF.Round(
            Tuning.BaseSubWaveIntervalTicks +
            (Tuning.MinSubWaveIntervalTicks - Tuning.BaseSubWaveIntervalTicks) * timeRatio);
    }

    int GetSubWaveEnemyCount(float survivalSeconds)
    {
        var baseCount = 2 + Math.Min(4, (int)(survivalSeconds / 30f));
        return (int)MathF.Ceiling(baseCount * Tuning.EnemySpawnCountMultiplier(_difficulty));
    }

    EnemyKind RollEnemyKind(float survivalSeconds)
    {
        // Continuous tier weights based on survival time (in seconds):
        // Early (0s): mostly Walker, small Drone chance.
        // Mid-late (60-120s+): Drone, Turret, and Brute weights ramp up continuously.
        var timeRatio = Math.Clamp(survivalSeconds / 120f, 0f, 1f);
        var walkerWeight = MathF.Max(15f, 80f - 60f * timeRatio);
        var droneWeight = 15f + 25f * timeRatio;
        var turretWeight = 5f + 25f * timeRatio;
        var bruteWeight = MathF.Max(0f, -5f + 35f * timeRatio);

        var total = walkerWeight + droneWeight + turretWeight + bruteWeight;
        var roll = (float)_rng.NextDouble() * total;
        if (roll < walkerWeight) return EnemyKind.Walker;
        roll -= walkerWeight;
        if (roll < droneWeight) return EnemyKind.Drone;
        roll -= droneWeight;
        if (roll < turretWeight) return EnemyKind.Turret;
        return EnemyKind.Brute;
    }
}
