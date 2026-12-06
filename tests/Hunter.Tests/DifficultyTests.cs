using Hunter.Sim;

namespace Hunter.Tests;

public class DifficultyTests
{
    static TileMap CreateArenaMap()
    {
        var map = new TileMap(24, 14);
        for (var x = 0; x < map.Width; x++)
        {
            map[x, 0] = Tile.Solid;
            map[x, map.Height - 1] = Tile.Solid;
        }
        for (var y = 0; y < map.Height; y++)
        {
            map[0, y] = Tile.Solid;
            map[map.Width - 1, y] = Tile.Solid;
        }
        return map;
    }

    [Theory]
    [InlineData(Difficulty.Normal, 1.0f)]
    [InlineData(Difficulty.Hard, 1.35f)]
    [InlineData(Difficulty.Brutal, 1.7f)]
    public void Enemy_projectile_speed_scales_with_difficulty(Difficulty difficulty, float expectedMultiplier)
    {
        var map = CreateArenaMap();
        var floorY = (map.Height - 1) * Tuning.TileSize;
        var world = new SimulationWorld(map, (4f * Tuning.TileSize, floorY), seed: 1, difficulty: difficulty);
        world.SpawnTurret(8f * Tuning.TileSize, floorY);

        Projectile? shot = null;
        for (var i = 0; i < 180 && shot == null; i++)
        {
            world.Tick(default);
            shot = world.EnemyProjectiles.FirstOrDefault(p => p.Active);
        }

        Assert.NotNull(shot);
        var speed = MathF.Sqrt(shot!.VX * shot.VX + shot.VY * shot.VY);
        Assert.Equal(Tuning.EnemyShotSpeed * expectedMultiplier, speed, precision: 2);
    }

    [Theory]
    [InlineData(Difficulty.Normal, 2, 3)]
    [InlineData(Difficulty.Hard, 3, 5)]
    [InlineData(Difficulty.Brutal, 4, 6)]
    public void Subwave_enemy_count_scales_with_difficulty_and_ceiling_rounding(
        Difficulty difficulty,
        int expectedEarlyCount,
        int expectedMidCount)
    {
        var map = CreateArenaMap();
        // Enclose hunter in a small alcove on the left so 30s of survival ticks run without hunter death.
        for (var y = 10; y <= 12; y++)
            map[5, y] = Tile.Solid;
        for (var x = 1; x <= 5; x++)
            map[x, 10] = Tile.Solid;

        var floorY = (map.Height - 1) * Tuning.TileSize;
        var world = new SimulationWorld(map, (2.5f * Tuning.TileSize, floorY), seed: 1, difficulty: difficulty);

        world.StartWave();
        Assert.Equal(expectedEarlyCount, world.PendingSpawns.Count);

        world.Run(30 * Tuning.TickRate, default);
        Assert.False(world.IsRunOver);
        Assert.True(world.SurvivalTimeSeconds >= 30f);

        world.StartWave(waveNumber: 2);
        Assert.Equal(expectedMidCount, world.PendingSpawns.Count);
    }

    [Fact]
    public void SimulationWorld_locks_difficulty_at_run_start_despite_external_settings_changes()
    {
        var settings = new GameSettings { Difficulty = Difficulty.Hard };
        var map = CreateArenaMap();
        var floorY = (map.Height - 1) * Tuning.TileSize;
        var world = new SimulationWorld(map, (4f * Tuning.TileSize, floorY), seed: 1, difficulty: settings.Difficulty);

        settings.Difficulty = Difficulty.Brutal;

        Assert.Equal(Difficulty.Hard, world.Difficulty);
        world.StartWave();
        Assert.Equal(3, world.PendingSpawns.Count);

        world.SpawnTurret(8f * Tuning.TileSize, floorY);
        Projectile? shot = null;
        for (var i = 0; i < 180 && shot == null; i++)
        {
            world.Tick(default);
            shot = world.EnemyProjectiles.FirstOrDefault(p => p.Active);
        }

        Assert.NotNull(shot);
        var speed = MathF.Sqrt(shot!.VX * shot.VX + shot.VY * shot.VY);
        Assert.Equal(Tuning.EnemyShotSpeed * 1.35f, speed, precision: 2);
    }
}
