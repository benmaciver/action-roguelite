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
        Assert.True(lateCounts.GetValueOrDefault(EnemyKind.Drone) > 0, "expected Drones to spawn at 120s survival time");
        Assert.True(lateCounts.GetValueOrDefault(EnemyKind.Turret) > 0, "expected Turrets to spawn at 120s survival time");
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

    [Fact]
    public void SubWave_timer_schedules_next_subwave_on_exact_interval_tick()
    {
        var rows = new string[12];
        for (var r = 0; r < 12; r++)
        {
            if (r == 0 || r == 11)
                rows[r] = new string('#', 20);
            else if (r == 7)
                rows[r] = "#####...............";
            else if (r == 9)
                rows[r] = ".@..#...............";
            else if (r is >= 8 and <= 10)
                rows[r] = "....#...............";
            else
                rows[r] = "....................";
        }
        var map = TileMap.Parse(rows, out var spawn);
        var w = new SimulationWorld(map, spawn, seed: 10);

        w.StartWave();
        Assert.NotEmpty(w.PendingSpawns);

        // First sub-wave materializes at SpawnTelegraphTicks; enemies stay alive in outer room
        w.Run(Tuning.BaseSubWaveIntervalTicks - 1, Idle);
        Assert.NotEmpty(w.Enemies);
        Assert.Empty(w.PendingSpawns);

        // Next sub-wave must be scheduled on exact BaseSubWaveIntervalTicks tick
        w.Tick(Idle);
        Assert.NotEmpty(w.PendingSpawns);
    }

    [Fact]
    public void Too_narrow_map_spawns_nothing_while_single_interior_column_map_spawns_via_last_resort()
    {
        var tooNarrow = TileMap.Parse(new[]
        {
            "##",
            "@.",
            "..",
            "##",
        }, out var narrowSpawn);
        var wNarrow = new SimulationWorld(tooNarrow, narrowSpawn, seed: 1);
        wNarrow.StartWave();
        Assert.Empty(wNarrow.PendingSpawns);

        var singleInterior = TileMap.Parse(new[]
        {
            "#.#",
            "#@#",
            "#.#",
            "###",
        }, out var singleSpawn);
        var wSingle = new SimulationWorld(singleInterior, singleSpawn, seed: 1);
        wSingle.StartWave();
        Assert.NotEmpty(wSingle.PendingSpawns);
        foreach (var p in wSingle.PendingSpawns)
            Assert.InRange(p.X, Tuning.TileSize, 2f * Tuning.TileSize);
    }

    [Fact]
    public void Void_map_too_shallow_for_drones_spawns_no_enemies_across_tiers()
    {
        var voidMap = TileMap.Parse(new[]
        {
            "..........",
            "..........",
            "..........",
            "@.........",
        }, out var spawn);

        for (var seed = 1; seed <= 10; seed++)
        {
            var early = new SimulationWorld(voidMap, spawn, seed);
            early.StartWave();
            Assert.Empty(early.PendingSpawns);

            var late = new SimulationWorld(voidMap, spawn, seed);
            late.StartWave();
            late.Run(120 * Tuning.TickRate, Idle);
            late.StartWave(waveNumber: 2);
            Assert.Empty(late.PendingSpawns);
        }
    }

    [Fact]
    public void Walker_spawns_on_thick_floor_with_two_tiles_of_empty_headroom()
    {
        var map = TileMap.Parse(new[]
        {
            "..........",
            "..........",
            "@.........",
            "##########",
            "##########",
        }, out var spawn);

        var walkerSpawns = 0;
        for (var seed = 1; seed <= 5; seed++)
        {
            var w = new SimulationWorld(map, spawn, seed);
            w.StartWave();
            foreach (var p in w.PendingSpawns)
            {
                if (p.Kind == EnemyKind.Walker)
                {
                    walkerSpawns++;
                    Assert.Equal(3 * Tuning.TileSize, p.Y);
                }
            }
        }
        Assert.True(walkerSpawns > 0);
    }

    [Fact]
    public void Drone_spawns_only_in_two_tile_empty_space_at_expected_height()
    {
        // Only row 2 and row 3 are empty in interior cols; row 1 and row 4 are solid,
        // so only chosenRow == 3 is valid (row 2 has solid at row - 1 == 1).
        var map = TileMap.Parse(new[]
        {
            "............",
            ".##########.",
            "@...........",
            "............",
            ".##########.",
            "............",
        }, out var spawn);

        var droneSpawns = 0;
        for (var seed = 1; seed <= 20; seed++)
        {
            var w = new SimulationWorld(map, spawn, seed);
            w.StartWave();
            foreach (var p in w.PendingSpawns)
            {
                if (p.Kind != EnemyKind.Drone) continue;
                droneSpawns++;
                var col = (int)MathF.Floor(p.X / Tuning.TileSize);
                var chosenRow = (int)MathF.Round(p.Y / Tuning.TileSize) - 1;
                Assert.Equal(3, chosenRow);
                Assert.Equal(4 * Tuning.TileSize, p.Y);
                Assert.Equal(Tile.Empty, map[col, chosenRow]);
                Assert.Equal(Tile.Empty, map[col, chosenRow - 1]);
            }
        }
        Assert.True(droneSpawns > 0, "Expected at least one Drone spawn");
    }

    [Fact]
    public void Turret_spawns_against_left_and_right_walls_and_skips_bottom_row()
    {
        // Vertical pillar at col 4 (rows 1..2) gives col 3 a right wall and col 5 a left wall,
        // with no ceiling above empty tiles in col 4.
        var wallMap = TileMap.Parse(new[]
        {
            "..........",
            "@...#.....",
            "....#.....",
            "..........",
        }, out var wallSpawn);

        var leftWallCount = 0;
        var rightWallCount = 0;
        for (var seed = 1; seed <= 40; seed++)
        {
            var w = new SimulationWorld(wallMap, wallSpawn, seed);
            w.StartWave();
            w.Run(120 * Tuning.TickRate, Idle);
            w.StartWave(waveNumber: 2);
            foreach (var p in w.PendingSpawns)
            {
                if (p.Kind != EnemyKind.Turret) continue;
                var col = (int)MathF.Floor(p.X / Tuning.TileSize);
                if (col == 5)
                {
                    leftWallCount++;
                    Assert.Equal(5 * Tuning.TileSize + Tuning.TurretWidth / 2f, p.X);
                }
                else
                {
                    Assert.Equal(3, col);
                    rightWallCount++;
                    Assert.Equal(4 * Tuning.TileSize - Tuning.TurretWidth / 2f, p.X);
                    var expectedYs = new[]
                    {
                        1.5f * Tuning.TileSize + Tuning.TurretHeight / 2f,
                        2.5f * Tuning.TileSize + Tuning.TurretHeight / 2f,
                    };
                    Assert.Contains(p.Y, expectedYs);
                }
            }
        }
        Assert.True(leftWallCount > 0, "Expected at least one Turret on left wall");
        Assert.True(rightWallCount > 0, "Expected at least one Turret on right wall");

        // Wall only at bottom row (row == Height - 1 == 3); rows 1..2 have no adjacent solid tiles
        var bottomWallOnlyMap = TileMap.Parse(new[]
        {
            "..........",
            "@.........",
            "..........",
            "....#.....",
        }, out var bottomSpawn);

        for (var seed = 1; seed <= 20; seed++)
        {
            var w = new SimulationWorld(bottomWallOnlyMap, bottomSpawn, seed);
            w.StartWave();
            w.Run(120 * Tuning.TickRate, Idle);
            w.StartWave(waveNumber: 2);
            Assert.DoesNotContain(w.PendingSpawns, p => p.Kind == EnemyKind.Turret);
        }
    }

    [Fact]
    public void Fallback_placement_uses_far_column_at_maxCol_and_respects_exact_min_distance_boundary()
    {
        // Hunter at col 0 (x = 30); Pass 1 maxOffset = 14 only reaches col 14.
        // Col 2 is valid but < MinSpawnDistanceFromHunter (last resort only).
        // Cols 3..17 are solid; only col 18 (maxCol) is valid beyond MinSpawnDistanceFromHunter.
        var farMap = TileMap.Parse(new[]
        {
            "....................",
            "@.################..",
            "#.################..",
            "#.##################",
        }, out var farSpawn);

        var maxColHits = 0;
        for (var seed = 1; seed <= 15; seed++)
        {
            var w = new SimulationWorld(farMap, farSpawn, seed);
            w.StartWave();
            Assert.NotEmpty(w.PendingSpawns);
            foreach (var p in w.PendingSpawns)
            {
                if (p.X == 18.5f * Tuning.TileSize)
                    maxColHits++;
            }
        }
        Assert.True(maxColHits > 0, "Expected fallback pass to reach maxCol (col 18)");

        // Hunter at col 1 (x = 90); col 4 center is 270 -> exact distance 180 == MinSpawnDistanceFromHunter.
        // Col 2 is valid (< 180, last resort only); cols 1, 3, 5, 6 are solid.
        var boundaryMap = TileMap.Parse(new[]
        {
            "........",
            "##.#.###",
            "#@.#.###",
            "########",
        }, out var boundarySpawn);

        // Across seeds 1..10, Pass 1 misses col 4 on some seeds and Pass 2 must still accept col 4
        for (var seed = 1; seed <= 10; seed++)
        {
            var w = new SimulationWorld(boundaryMap, boundarySpawn, seed);
            w.StartWave();
            Assert.All(w.PendingSpawns, p => Assert.Equal(4, (int)MathF.Floor(p.X / Tuning.TileSize)));
        }
    }

    [Fact]
    public void Fallback_pass_exhaustion_is_deterministic_for_pass1_and_pass2()
    {
        // Pass 1 fails all 32 attempts (cols 1..17 solid); Pass 2 picks among cols 18..25
        var pass1FailMap = TileMap.Parse(new[]
        {
            "...........................",
            "@################..........",
            "#################..........",
            "###########################",
        }, out var pass1Spawn);

        var w1 = new SimulationWorld(pass1FailMap, pass1Spawn, seed: 2);
        w1.StartWave();
        Assert.Equal(2, w1.PendingSpawns.Count);
        var w1Snapshot = w1.PendingSpawns.Select(p => (p.Kind, p.X, p.Y)).ToList();
        Assert.Equal((EnemyKind.Walker, 1290f, 180f), w1Snapshot[1]);

        var w1Repeat = new SimulationWorld(pass1FailMap, pass1Spawn, seed: 2);
        w1Repeat.StartWave();
        Assert.Equal(w1Snapshot, w1Repeat.PendingSpawns.Select(p => (p.Kind, p.X, p.Y)).ToList());

        // Pass 1 and Pass 2 both fail all 32 attempts; Pass 3 places at col 2 (two valid floors)
        var pass2FailMap = TileMap.Parse(new[]
        {
            "........",
            "#.######",
            "#.######",
            "#.=#####",
            "#.######",
            "#.######",
            "########",
        }, out var pass2Spawn);
        // Place hunter at col 1 (x = 90)
        var w2 = new SimulationWorld(pass2FailMap, (1.5f * Tuning.TileSize, 2 * Tuning.TileSize), seed: 1);
        w2.StartWave();
        Assert.Equal(2, w2.PendingSpawns.Count);
        var w2Snapshot = w2.PendingSpawns.Select(p => (p.Kind, p.X, p.Y)).ToList();
        Assert.Equal((EnemyKind.Walker, 90f, 360f), w2Snapshot[0]);

        var w2Repeat = new SimulationWorld(pass2FailMap, (1.5f * Tuning.TileSize, 2 * Tuning.TileSize), seed: 1);
        w2Repeat.StartWave();
        Assert.Equal(w2Snapshot, w2Repeat.PendingSpawns.Select(p => (p.Kind, p.X, p.Y)).ToList());
    }

    [Fact]
    public void SubWave_interval_scales_gradually_at_intermediate_survival_time()
    {
        var rows = new string[12];
        for (var r = 0; r < 12; r++)
        {
            if (r == 0 || r == 11)
                rows[r] = new string('#', 20);
            else if (r == 7)
                rows[r] = "#####...............";
            else if (r == 9)
                rows[r] = ".@..#...............";
            else if (r is >= 8 and <= 10)
                rows[r] = "....#...............";
            else
                rows[r] = "....................";
        }
        var map = TileMap.Parse(rows, out var spawn);
        var w = new SimulationWorld(map, spawn, seed: 10);

        w.StartWave();
        w.Run(10 * Tuning.TickRate, Idle);
        w.StartWave(waveNumber: 2);

        var seen = new HashSet<PendingSpawn>(w.PendingSpawns);
        var secondSubWaveTick = 0;
        for (var tick = 1; tick <= Tuning.BaseSubWaveIntervalTicks; tick++)
        {
            w.Tick(Idle);
            foreach (var p in w.PendingSpawns)
            {
                if (seen.Add(p) && secondSubWaveTick == 0)
                    secondSubWaveTick = tick;
            }
        }

        Assert.InRange(secondSubWaveTick, Tuning.MinSubWaveIntervalTicks + 1, Tuning.BaseSubWaveIntervalTicks - 1);
    }

    [Fact]
    public void Room_wide_placement_accepts_exact_min_distance_column_and_samples_far_columns()
    {
        // Hunter at col 1 (x = 90); col 4 center is 270 -> exact distance 180 == MinSpawnDistanceFromHunter.
        // Cols 18..27 are valid far columns; room-wide sampling should hit both col 4 and far columns.
        var map = TileMap.Parse(new[]
        {
            "..............................",
            "##.#.#############............",
            "#@.#.#############............",
            "##############################",
        }, out var spawn);

        var col4Hits = 0;
        var farColHits = 0;
        for (var seed = 1; seed <= 30; seed++)
        {
            var w = new SimulationWorld(map, spawn, seed);
            w.StartWave();
            foreach (var p in w.PendingSpawns)
            {
                var col = (int)MathF.Floor(p.X / Tuning.TileSize);
                if (col == 4)
                    col4Hits++;
                else if (col >= 18)
                    farColHits++;
            }
        }
        Assert.True(col4Hits > 0, $"Expected exact MinSpawnDistanceFromHunter column (col 4) to be accepted, got {col4Hits}");
        Assert.True(farColHits > col4Hits, $"Expected room-wide sampling to place more spawns in 10 far columns than 1 near column, got far={farColHits}, col4={col4Hits}");
    }

    [Fact]
    public void Walker_requires_two_tiles_of_empty_headroom_above_floor()
    {
        // Floor at row 3 has only 1 tile of empty headroom (row 2 is empty, row 1 is solid),
        // while row 5 (row + 2) is empty. Walkers must not spawn on row 3.
        var map = TileMap.Parse(new[]
        {
            "..........",
            "##########",
            "@.........",
            "##########",
            "..........",
            "..........",
        }, out var spawn);

        for (var seed = 1; seed <= 10; seed++)
        {
            var w = new SimulationWorld(map, spawn, seed);
            w.StartWave();
            Assert.DoesNotContain(w.PendingSpawns, p => p.Kind is EnemyKind.Walker or EnemyKind.Brute);
        }
    }

    [Fact]
    public void Ceiling_turret_spawns_centered_in_column_and_hanging_from_ceiling()
    {
        // Alternating ceiling tiles at row 0 (cols 4, 6, 8) so a 1-tile shift left lands under Empty.
        var map = TileMap.Parse(new[]
        {
            "....#.#.#.",
            "@.........",
            "..........",
            "..........",
        }, out var spawn);

        var ceilingTurrets = 0;
        for (var seed = 1; seed <= 20; seed++)
        {
            var w = new SimulationWorld(map, spawn, seed);
            w.StartWave();
            w.Run(120 * Tuning.TickRate, Idle);
            w.StartWave(waveNumber: 2);
            foreach (var p in w.PendingSpawns)
            {
                if (p.Kind != EnemyKind.Turret) continue;
                ceilingTurrets++;
                var col = (int)MathF.Floor(p.X / Tuning.TileSize);
                Assert.Equal(Tile.Solid, map[col, 0]);
                Assert.Equal((col + 0.5f) * Tuning.TileSize, p.X);
                Assert.Equal(1 * Tuning.TileSize + Tuning.TurretHeight, p.Y);
            }
        }
        Assert.True(ceilingTurrets > 0, "Expected at least one ceiling Turret spawn");
    }

    [Fact]
    public void Right_wall_turret_spawns_flush_against_right_wall_and_centered_vertically()
    {
        // Only col 9, row 2 is Solid so turrets can only attach on the right wall at (col 8, row 2).
        var map = TileMap.Parse(new[]
        {
            "..........",
            "..........",
            "@........#",
            "..........",
        }, out var spawn);

        var wallTurrets = 0;
        for (var seed = 1; seed <= 20; seed++)
        {
            var w = new SimulationWorld(map, spawn, seed);
            w.StartWave();
            w.Run(120 * Tuning.TickRate, Idle);
            w.StartWave(waveNumber: 2);
            foreach (var p in w.PendingSpawns)
            {
                if (p.Kind != EnemyKind.Turret) continue;
                wallTurrets++;
                Assert.Equal(9 * Tuning.TileSize - Tuning.TurretWidth / 2f, p.X);
                Assert.Equal(2.5f * Tuning.TileSize + Tuning.TurretHeight / 2f, p.Y);
            }
        }
        Assert.True(wallTurrets > 0, "Expected at least one right-wall Turret spawn");
    }

    [Fact]
    public void Turrets_never_spawn_below_bottom_floor()
    {
        // Floor at row 2 with empty abyss at rows 3..4 (mirrors anchorRow=15 in an 18-row room).
        var map = TileMap.Parse(new[]
        {
            "..........",
            "@.........",
            "##########",
            "..........",
            "..........",
        }, out var spawn);

        for (var seed = 1; seed <= 20; seed++)
        {
            var w = new SimulationWorld(map, spawn, seed);
            w.StartWave();
            w.Run(120 * Tuning.TickRate, Idle);
            w.StartWave(waveNumber: 2);
            Assert.DoesNotContain(w.PendingSpawns, p => p.Kind == EnemyKind.Turret);
        }

        // Generated rooms with anchorRow == 15 must never place any enemy below the anchor floor.
        var checkedAnchor15Room = false;
        for (var seed = 1; seed <= 30; seed++)
        {
            var room = RoomGenerator.Generate(seed);
            var anchorRow = room.Chunks[0].AnchorRow;
            if (anchorRow >= room.Map.Height - 2) continue;

            checkedAnchor15Room = true;
            var w = new SimulationWorld(room.Map, room.Spawn, seed);
            w.StartWave();
            w.Run(120 * Tuning.TickRate, Idle);
            w.StartWave(waveNumber: 2);
            for (var tick = 0; tick < 300; tick++)
            {
                foreach (var p in w.PendingSpawns)
                {
                    if (p.Kind != EnemyKind.Turret) continue;
                    var row = (int)MathF.Floor((p.Y - Tuning.TurretHeight / 2f) / Tuning.TileSize);
                    Assert.True(row <= anchorRow, $"Turret spawned below floor at row {row} > anchorRow {anchorRow} (seed {seed})");
                }
                w.Tick(Idle);
            }
        }
        Assert.True(checkedAnchor15Room, "Expected at least one generated room with anchorRow < Height - 2");
    }

    [Fact]
    public void StartWave_distributes_spawns_across_all_three_chunks_while_respecting_min_distance()
    {
        var chunkCounts = new int[RoomGenerator.ChunksPerRoom];
        var chunkWidthPx = ChunkGenerator.ChunkWidth * Tuning.TileSize;

        for (var seed = 1; seed <= 20; seed++)
        {
            var room = RoomGenerator.Generate(seed);
            var w = new SimulationWorld(room.Map, room.Spawn, seed);
            w.StartWave();

            foreach (var p in w.PendingSpawns)
            {
                Assert.True(
                    MathF.Abs(p.X - w.Hunter.X) >= Tuning.MinSpawnDistanceFromHunter - 1f,
                    $"spawn at {p.X} is too close to hunter at {w.Hunter.X} (seed {seed})");

                var chunkIndex = Math.Clamp((int)(p.X / chunkWidthPx), 0, RoomGenerator.ChunksPerRoom - 1);
                chunkCounts[chunkIndex]++;
            }
        }

        for (var i = 0; i < RoomGenerator.ChunksPerRoom; i++)
        {
            Assert.True(chunkCounts[i] > 0, $"Expected spawns in chunk {i}, got counts [{string.Join(", ", chunkCounts)}]");
        }
    }

    [Fact]
    public void Enemy_damage_scales_by_1_02_per_wave_for_contact_and_projectiles()
    {
        var w = Build(
            "........................",
            "........................",
            "..@.....................",
            "########################");
        w.Run(20, Idle);

        // Wave 1: 1.00x
        w.StartWave(1);
        w.SpawnWalker(w.Hunter.X, 3 * Tuning.TileSize);
        w.Tick(Idle);
        Assert.Equal(Tuning.MaxShield - Tuning.WalkerContactDamage, w.Hunter.Shield, 0.001f);

        // Wave 10: 1.02^9x for Walker contact and Turret shot
        var w10 = Build(
            "........................",
            "........................",
            "..@.....................",
            "########################");
        w10.Run(20, Idle);
        w10.StartWave(10);
        w10.SpawnWalker(w10.Hunter.X, 3 * Tuning.TileSize);
        w10.Tick(Idle);
        var expectedScale = MathF.Pow(1.02f, 9);
        Assert.Equal(Tuning.MaxShield - Tuning.WalkerContactDamage * expectedScale, w10.Hunter.Shield, 0.01f);

        // Wave 10 Turret projectile damage
        var wTurret = Build(
            "########################",
            "........................",
            "..@.....................",
            "########################");
        wTurret.Run(20, Idle);
        wTurret.StartWave(10);
        wTurret.SpawnTurret(8 * Tuning.TileSize, 1 * Tuning.TileSize + Tuning.TurretHeight);
        Projectile? shot = null;
        for (var i = 0; i < 240 && shot == null; i++)
        {
            wTurret.Tick(Idle);
            shot = wTurret.EnemyProjectiles.FirstOrDefault(p => p.Active);
        }
        Assert.NotNull(shot);
        Assert.Equal(Tuning.TurretShotDamage * expectedScale, shot!.Damage, 0.01f);
    }
}
