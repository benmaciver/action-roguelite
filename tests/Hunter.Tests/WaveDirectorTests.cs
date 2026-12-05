using Hunter.Sim;
using static Hunter.Tests.TestRoom;

namespace Hunter.Tests;

public class WaveDirectorTests
{
    [Fact]
    public void StartWave_queues_telegraphed_spawns_around_hunter_that_materialize_after_telegraph()
    {
        var room = RoomGenerator.Generate(seed: 101);
        var w = new SimulationWorld(room.Map, room.Spawn, seed: 101);

        w.StartWave();

        Assert.True(w.IsWaveActive);
        Assert.False(w.IsWaveCleared);
        Assert.Equal(1, w.WaveNumber);
        Assert.NotEmpty(w.PendingSpawns);
        Assert.Empty(w.Enemies);

        var roomWidthPx = room.Map.Width * Tuning.TileSize;
        var roomHeightPx = room.Map.Height * Tuning.TileSize;
        foreach (var pending in w.PendingSpawns)
        {
            Assert.InRange(pending.X, Tuning.TileSize, roomWidthPx - Tuning.TileSize);
            Assert.InRange(pending.Y, Tuning.TileSize, roomHeightPx);
            Assert.True(pending.TicksRemaining > 0);
            Assert.True(
                MathF.Abs(pending.X - w.Hunter.X) >= Tuning.MinSpawnDistanceFromHunter - 1f,
                $"spawn at {pending.X} is too close to hunter at {w.Hunter.X}");
        }

        var expected = w.PendingSpawns.Select(p => (p.Kind, p.X, p.Y)).ToList();
        var telegraphTicks = w.PendingSpawns.Max(p => p.TicksRemaining);

        w.Run(telegraphTicks - 1, Idle);
        Assert.NotEmpty(w.PendingSpawns);
        Assert.Empty(w.Enemies);

        w.Tick(Idle);
        Assert.Equal(expected.Count, w.Enemies.Count);
        for (var i = 0; i < expected.Count; i++)
        {
            Assert.Equal(expected[i].Kind, w.Enemies[i].Kind);
        }
    }

    [Fact]
    public void Wave_clears_after_all_sub_waves_and_enemies_are_defeated()
    {
        var room = RoomGenerator.Generate(seed: 202);
        var w = new SimulationWorld(room.Map, room.Spawn, seed: 202);
        var clearedWaves = new List<int>();
        var killedCount = 0;
        w.WaveCleared += wave => clearedWaves.Add(wave);
        w.EnemyKilled += (_, _, _, _) => killedCount++;

        w.StartWave();
        var firstSubWaveCount = w.PendingSpawns.Count;
        Assert.True(firstSubWaveCount > 0);

        for (var tick = 0; tick < 3600 && clearedWaves.Count == 0; tick++)
        {
            var input = Idle;
            if (w.Enemies.Count > 0)
            {
                var target = w.Enemies[0];
                var dx = target.X - w.Hunter.X;
                var dy = (target.Y - target.Height / 2f) - (w.Hunter.Y - Tuning.HunterHeight / 2f);
                var len = MathF.Sqrt(dx * dx + dy * dy);
                if (len > 0.001f)
                {
                    input = new InputSnapshot
                    {
                        MoveX = MathF.Abs(dx) > 40f ? MathF.Sign(dx) : 0f,
                        JumpHeld = target.Y < w.Hunter.Y - 60f && tick % 20 == 0,
                        Down = false,
                        AimX = dx / len,
                        AimY = dy / len,
                        Fire = true,
                    };
                }
            }
            w.Tick(input);
            if (w.Enemies.Count > 0 || w.PendingSpawns.Count > 0)
                Assert.Empty(clearedWaves);
        }

        Assert.Single(clearedWaves);
        Assert.Equal(1, clearedWaves[0]);
        Assert.False(w.IsWaveActive);
        Assert.True(w.IsWaveCleared);
        Assert.Empty(w.Enemies);
        Assert.Empty(w.PendingSpawns);
        Assert.True(killedCount > firstSubWaveCount, $"expected multiple sub-waves (> {firstSubWaveCount} kills), got {killedCount}");
    }

    [Fact]
    public void Spawn_rate_and_enemy_tier_scale_with_survival_time()
    {
        // Safe chamber on the left keeps hunter alive while survival time advances to 120s
        var rows = new string[18];
        for (var r = 0; r < 18; r++)
        {
            if (r == 0 || r == 17)
                rows[r] = new string('#', 48);
            else if (r == 11)
                rows[r] = "#####...........................................";
            else if (r == 14)
                rows[r] = ".@..#...........................................";
            else if (r is >= 12 and <= 16)
                rows[r] = "....#...........................................";
            else
                rows[r] = "................................................";
        }
        var map = TileMap.Parse(rows, out var spawn);

        var earlyCounts = new Dictionary<EnemyKind, int>();
        var lateCounts = new Dictionary<EnemyKind, int>();
        var earlyTotal = 0;
        var lateTotal = 0;
        var earlySecondSubWaveTick = 0;
        var lateSecondSubWaveTick = 0;

        for (var seed = 1; seed <= 5; seed++)
        {
            var early = new SimulationWorld(map, spawn, seed);
            early.StartWave();
            var seen = new HashSet<PendingSpawn>(early.PendingSpawns);
            foreach (var p in seen)
                earlyCounts[p.Kind] = earlyCounts.GetValueOrDefault(p.Kind) + 1;

            for (var tick = 1; tick <= 600; tick++)
            {
                early.Tick(Idle);
                foreach (var p in early.PendingSpawns)
                {
                    if (seen.Add(p))
                    {
                        earlyCounts[p.Kind] = earlyCounts.GetValueOrDefault(p.Kind) + 1;
                        if (seed == 1 && earlySecondSubWaveTick == 0)
                            earlySecondSubWaveTick = tick;
                    }
                }
            }
            earlyTotal += seen.Count;

            var late = new SimulationWorld(map, spawn, seed);
            late.StartWave();
            late.Run(120 * Tuning.TickRate, Idle);
            Assert.True(late.SurvivalTimeSeconds >= 120f);

            late.StartWave(waveNumber: 2);
            var lateSeen = new HashSet<PendingSpawn>(late.PendingSpawns);
            foreach (var p in lateSeen)
                lateCounts[p.Kind] = lateCounts.GetValueOrDefault(p.Kind) + 1;

            for (var tick = 1; tick <= 600; tick++)
            {
                late.Tick(Idle);
                foreach (var p in late.PendingSpawns)
                {
                    if (lateSeen.Add(p))
                    {
                        lateCounts[p.Kind] = lateCounts.GetValueOrDefault(p.Kind) + 1;
                        if (seed == 1 && lateSecondSubWaveTick == 0)
                            lateSecondSubWaveTick = tick;
                    }
                }
            }
            lateTotal += lateSeen.Count;
        }

        Assert.True(lateTotal > earlyTotal, $"expected more spawns late ({lateTotal}) than early ({earlyTotal})");
        Assert.True(lateSecondSubWaveTick < earlySecondSubWaveTick,
            $"expected shorter sub-wave interval late ({lateSecondSubWaveTick}) than early ({earlySecondSubWaveTick})");

        var earlyWalkerRatio = earlyCounts.GetValueOrDefault(EnemyKind.Walker) / (float)earlyTotal;
        var lateHigherTierCount = lateCounts.GetValueOrDefault(EnemyKind.Drone)
            + lateCounts.GetValueOrDefault(EnemyKind.Turret)
            + lateCounts.GetValueOrDefault(EnemyKind.Brute);
        var lateHigherTierRatio = lateHigherTierCount / (float)lateTotal;

        Assert.True(earlyWalkerRatio > 0.5f, $"expected Walkers to dominate early, got {earlyWalkerRatio:P1}");
        Assert.True(lateHigherTierRatio > 0.5f, $"expected higher tiers to dominate late, got {lateHigherTierRatio:P1}");
        Assert.True(lateCounts.GetValueOrDefault(EnemyKind.Brute) > 0, "expected Brutes to spawn at 120s survival time");
    }

    [Fact]
    public void Same_seed_and_inputs_produce_identical_spawns_and_different_seeds_differ()
    {
        var roomA1 = RoomGenerator.Generate(seed: 777);
        var roomA2 = RoomGenerator.Generate(seed: 777);
        var roomB = RoomGenerator.Generate(seed: 778);

        var w1 = new SimulationWorld(roomA1.Map, roomA1.Spawn, seed: 777);
        var w2 = new SimulationWorld(roomA2.Map, roomA2.Spawn, seed: 777);
        var w3 = new SimulationWorld(roomB.Map, roomB.Spawn, seed: 778);

        w1.StartWave();
        w2.StartWave();
        w3.StartWave();

        var trace1 = new List<(EnemyKind Kind, float X, float Y)>();
        var trace3 = new List<(EnemyKind Kind, float X, float Y)>();
        var seen1 = new HashSet<PendingSpawn>();
        var seen3 = new HashSet<PendingSpawn>();

        for (var tick = 0; tick < 400; tick++)
        {
            var input = new InputSnapshot
            {
                MoveX = tick % 120 < 60 ? 1f : -0.5f,
                JumpHeld = tick % 45 < 10,
                AimX = 1f,
                AimY = -0.2f,
                Fire = tick % 10 == 0,
            };

            w1.Tick(input);
            w2.Tick(input);
            w3.Tick(input);

            Assert.Equal(w1.PendingSpawns.Count, w2.PendingSpawns.Count);
            for (var i = 0; i < w1.PendingSpawns.Count; i++)
            {
                Assert.Equal(w1.PendingSpawns[i].Kind, w2.PendingSpawns[i].Kind);
                Assert.Equal(w1.PendingSpawns[i].X, w2.PendingSpawns[i].X);
                Assert.Equal(w1.PendingSpawns[i].Y, w2.PendingSpawns[i].Y);
                Assert.Equal(w1.PendingSpawns[i].TicksRemaining, w2.PendingSpawns[i].TicksRemaining);
            }

            Assert.Equal(w1.Enemies.Count, w2.Enemies.Count);
            for (var i = 0; i < w1.Enemies.Count; i++)
            {
                Assert.Equal(w1.Enemies[i].Kind, w2.Enemies[i].Kind);
                Assert.Equal(w1.Enemies[i].X, w2.Enemies[i].X);
                Assert.Equal(w1.Enemies[i].Y, w2.Enemies[i].Y);
            }

            foreach (var p in w1.PendingSpawns)
                if (seen1.Add(p)) trace1.Add((p.Kind, p.X, p.Y));
            foreach (var p in w3.PendingSpawns)
                if (seen3.Add(p)) trace3.Add((p.Kind, p.X, p.Y));
        }

        Assert.NotEmpty(trace1);
        Assert.NotEqual(trace1, trace3);
    }

    [Fact]
    public void Turrets_only_spawn_adjacent_to_wall_or_ceiling_never_on_open_floor()
    {
        var turretSpawns = 0;

        for (var seed = 1; seed <= 12; seed++)
        {
            var room = RoomGenerator.Generate(seed);
            var world = new SimulationWorld(room.Map, room.Spawn, seed);
            world.StartWave();
            world.Run(120 * Tuning.TickRate, Idle);
            world.StartWave(waveNumber: 2);

            var seen = new HashSet<PendingSpawn>();
            for (var tick = 0; tick < 300; tick++)
            {
                foreach (var pending in world.PendingSpawns)
                {
                    if (!seen.Add(pending) || pending.Kind != EnemyKind.Turret)
                        continue;

                    turretSpawns++;
                    var col = (int)MathF.Floor(pending.X / Tuning.TileSize);
                    var row = (int)MathF.Floor((pending.Y - Tuning.TurretHeight / 2f) / Tuning.TileSize);
                    Assert.Equal(Tile.Empty, room.Map[col, row]);

                    var hasCeiling = room.Map[col, row - 1] == Tile.Solid;
                    var hasLeftWall = room.Map[col - 1, row] == Tile.Solid;
                    var hasRightWall = room.Map[col + 1, row] == Tile.Solid;
                    Assert.True(
                        hasCeiling || hasLeftWall || hasRightWall,
                        $"Turret spawned at ({col}, {row}) on open floor without adjacent wall or ceiling (seed {seed})");
                }
                world.Tick(Idle);
            }
        }

        Assert.True(turretSpawns > 0, "Expected at least one Turret spawn across test seeds");
    }
}
