using Hunter.Sim;

namespace Hunter.Tests;

public class EnemiesTests
{
    static readonly float TileSize = Tuning.TileSize;

    static TileMap ParseMap(params string[] rows) => TileMap.Parse(rows, out _);

    static HunterState MakeHunter(float x, float y) => new()
    {
        X = x,
        PrevX = x,
        Y = y,
        PrevY = y,
        Health = Tuning.MaxHealth,
        Shield = Tuning.MaxShield,
    };

    [Fact]
    public void Spawn_methods_create_enemies_with_expected_stats_and_initial_cooldowns()
    {
        var enemies = new Enemies();

        var walker = enemies.SpawnWalker(100f, 200f);
        var drone = enemies.SpawnDrone(150f, 120f);
        var turret = enemies.SpawnTurret(200f, 200f);
        var brute = enemies.SpawnBrute(250f, 200f);

        Assert.Equal(4, enemies.Items.Count);
        Assert.Same(walker, enemies.Items[0]);
        Assert.Equal(EnemyKind.Walker, walker.Kind);
        Assert.Equal(Tuning.WalkerWidth, walker.Width);
        Assert.Equal(Tuning.WalkerHeight, walker.Height);
        Assert.Equal(Tuning.WalkerHealth, walker.Health);
        Assert.Equal(Tuning.WalkerHealth, walker.MaxHealth);
        Assert.True(walker.Alive);
        Assert.Equal(0, walker.FireCooldown);

        Assert.Equal(EnemyKind.Drone, drone.Kind);
        Assert.Equal(Tuning.DroneWidth, drone.Width);
        Assert.Equal(Tuning.DroneHeight, drone.Height);
        Assert.Equal(Tuning.DroneHealth, drone.Health);
        Assert.Equal(Tuning.DroneFireInterval / 2, drone.FireCooldown);

        Assert.Equal(EnemyKind.Turret, turret.Kind);
        Assert.Equal(Tuning.TurretWidth, turret.Width);
        Assert.Equal(Tuning.TurretHeight, turret.Height);
        Assert.Equal(Tuning.TurretHealth, turret.Health);
        Assert.Equal(Tuning.TurretFireInterval / 2, turret.FireCooldown);

        Assert.Equal(EnemyKind.Brute, brute.Kind);
        Assert.Equal(Tuning.BruteWidth, brute.Width);
        Assert.Equal(Tuning.BruteHeight, brute.Height);
        Assert.Equal(Tuning.BruteHealth, brute.Health);
        Assert.Equal(0, brute.FireCooldown);
    }

    [Fact]
    public void SpawnByKind_spawns_matching_enemy_and_Clear_removes_all()
    {
        var enemies = new Enemies();

        enemies.SpawnByKind(EnemyKind.Walker, 100f, 180f);
        enemies.SpawnByKind(EnemyKind.Drone, 200f, 120f);
        enemies.SpawnByKind(EnemyKind.Turret, 300f, 180f);
        enemies.SpawnByKind(EnemyKind.Brute, 400f, 180f);

        Assert.Equal(
            new[] { EnemyKind.Walker, EnemyKind.Drone, EnemyKind.Turret, EnemyKind.Brute },
            enemies.Items.Select(e => e.Kind));

        enemies.Clear();

        Assert.Empty(enemies.Items);
    }

    [Fact]
    public void Update_prunes_dead_enemies_and_decrements_hit_flash_ticks()
    {
        var map = ParseMap(
            "..........",
            "..........",
            "##########");
        var collision = new Collision(map);
        var hunter = MakeHunter(8.5f * TileSize, 2 * TileSize);
        var enemies = new Enemies();

        var dead = enemies.SpawnTurret(2.5f * TileSize, 2 * TileSize);
        dead.Alive = false;
        var living = enemies.SpawnTurret(5.5f * TileSize, 2 * TileSize);
        living.HitFlashTicks = 2;

        var result = enemies.Update(map, collision, hunter, waveNumber: 1);

        Assert.Single(enemies.Items);
        Assert.Same(living, enemies.Items[0]);
        Assert.Equal(1, living.HitFlashTicks);
        Assert.Empty(result.HunterDamages);
        Assert.Empty(result.Shots);
    }

    [Fact]
    public void Ground_enemy_pursues_hunter_and_scales_contact_damage_with_wave()
    {
        var map = ParseMap(
            "................",
            "................",
            "################");
        var collision = new Collision(map);
        var floorY = 2 * TileSize;
        var hunter = MakeHunter(10f * TileSize, floorY);
        var enemies = new Enemies();

        var walker = enemies.SpawnWalker(4f * TileSize, floorY);
        var initialX = walker.X;

        enemies.Update(map, collision, hunter, waveNumber: 1);

        Assert.True(walker.X > initialX);
        Assert.True(walker.Grounded);

        // Move hunter into contact with a Brute on wave 5 and verify scaled damage
        var brute = enemies.SpawnBrute(hunter.X, floorY);
        var result = enemies.Update(map, collision, hunter, waveNumber: 5);

        var expectedDamage = Tuning.BruteContactDamage * Tuning.EnemyDamageMultiplier(5);
        Assert.Contains(result.HunterDamages, d => MathF.Abs(d - expectedDamage) < 0.001f);
        Assert.True(brute.Alive);
    }

    [Fact]
    public void Ground_enemy_stops_at_unjumpable_cliff_and_jumps_jumpable_gap()
    {
        // Unjumpable cliff: floor ends at col 4, nothing after
        var cliffMap = ParseMap(
            "............",
            "............",
            "#####.......");
        var cliffCollision = new Collision(cliffMap);
        var floorY = 2 * TileSize;
        var cliffHunter = MakeHunter(11f * TileSize, floorY);
        var cliffEnemies = new Enemies();
        var cliffWalker = cliffEnemies.SpawnWalker(4.5f * TileSize, floorY);

        for (var i = 0; i < 60; i++)
            cliffEnemies.Update(cliffMap, cliffCollision, cliffHunter, waveNumber: 1);

        Assert.True(cliffWalker.Grounded);
        Assert.True(cliffWalker.X < 5f * TileSize);

        // Jumpable gap: 2-tile gap between col 4 and col 7
        var gapMap = ParseMap(
            "............",
            "............",
            "#####..#####");
        var gapCollision = new Collision(gapMap);
        var gapHunter = MakeHunter(10f * TileSize, floorY);
        var gapEnemies = new Enemies();
        var gapWalker = gapEnemies.SpawnWalker(4.2f * TileSize, floorY);

        var jumped = false;
        for (var i = 0; i < 40; i++)
        {
            gapEnemies.Update(gapMap, gapCollision, gapHunter, waveNumber: 1);
            if (gapWalker.VY < 0f)
            {
                jumped = true;
                break;
            }
        }

        Assert.True(jumped);
    }

    [Fact]
    public void Ground_enemy_jumps_one_or_two_tile_obstacle_but_not_taller_wall()
    {
        var floorY = 5 * TileSize;

        // 2-tile obstacle at col 6 (rows 3 and 4)
        var twoTileMap = ParseMap(
            "............",
            "............",
            "............",
            "......#.....",
            "......#.....",
            "############");
        var twoTileCollision = new Collision(twoTileMap);
        var hunter = MakeHunter(10f * TileSize, floorY);
        var twoTileEnemies = new Enemies();
        var walker2 = twoTileEnemies.SpawnWalker(5f * TileSize, floorY);

        var jumpedTwo = false;
        for (var i = 0; i < 60; i++)
        {
            twoTileEnemies.Update(twoTileMap, twoTileCollision, hunter, waveNumber: 1);
            if (walker2.VY < 0f)
            {
                jumpedTwo = true;
                break;
            }
        }
        Assert.True(jumpedTwo);

        // 3-tile tall wall at col 6 (rows 2, 3, 4)
        var wallMap = ParseMap(
            "............",
            "............",
            "......#.....",
            "......#.....",
            "......#.....",
            "############");
        var wallCollision = new Collision(wallMap);
        var wallEnemies = new Enemies();
        var wallWalker = wallEnemies.SpawnWalker(5f * TileSize, floorY);

        var jumpedWall = false;
        for (var i = 0; i < 60; i++)
        {
            wallEnemies.Update(wallMap, wallCollision, hunter, waveNumber: 1);
            if (wallWalker.VY < 0f)
                jumpedWall = true;
        }
        Assert.False(jumpedWall);
    }

    [Fact]
    public void Ground_enemy_falling_below_map_is_marked_dead_and_removed()
    {
        var map = ParseMap(
            "......",
            "......",
            "......");
        var collision = new Collision(map);
        var hunter = MakeHunter(3f * TileSize, TileSize);
        var enemies = new Enemies();
        var walker = enemies.SpawnWalker(3f * TileSize, (map.Height + 1) * TileSize + 1f);

        enemies.Update(map, collision, hunter, waveNumber: 1);

        Assert.False(walker.Alive);
        Assert.Empty(enemies.Items);
    }

    [Fact]
    public void Drone_pursues_hovers_telegraphs_and_returns_shot_and_contact_damage()
    {
        var map = ParseMap(
            "................",
            "................",
            "................",
            "................",
            "################");
        var collision = new Collision(map);
        var floorY = 4 * TileSize;
        var hunter = MakeHunter(10f * TileSize, floorY);
        var enemies = new Enemies();
        var drone = enemies.SpawnDrone(3f * TileSize, 2f * TileSize);
        var startX = drone.X;

        // First tick: moves toward hunter (outside preferred range)
        enemies.Update(map, collision, hunter, waveNumber: 3);
        Assert.True(drone.X > startX);
        Assert.False(drone.Grounded);

        // Advance until shot request is emitted (initial cooldown + telegraph)
        EnemyShotRequest? fired = null;
        var sawTelegraph = false;
        for (var i = 0; i < Tuning.DroneFireInterval + Tuning.EnemyTelegraphTicks; i++)
        {
            var result = enemies.Update(map, collision, hunter, waveNumber: 3);
            if (drone.TelegraphTicks > 0) sawTelegraph = true;
            if (result.Shots.Count > 0)
            {
                fired = result.Shots[0];
                break;
            }
        }

        Assert.True(sawTelegraph);
        Assert.NotNull(fired);
        var expectedShotDamage = Tuning.DroneShotDamage * Tuning.EnemyDamageMultiplier(3);
        Assert.Equal(expectedShotDamage, fired.Value.Damage, 0.001f);
        Assert.True(fired.Value.DirX > 0f);
        Assert.Equal(Tuning.DroneFireInterval, drone.FireCooldown);

        // Contact damage scales with wave number
        var overlapping = MakeHunter(drone.X, drone.Y + 10f);
        var contact = enemies.Update(map, collision, overlapping, waveNumber: 3);
        var expectedContact = Tuning.DroneContactDamage * Tuning.EnemyDamageMultiplier(3);
        Assert.Contains(contact.HunterDamages, d => MathF.Abs(d - expectedContact) < 0.001f);
    }

    [Fact]
    public void Drone_does_not_telegraph_when_line_of_sight_is_blocked()
    {
        var map = ParseMap(
            "....#.....",
            "....#.....",
            "....#.....",
            "####.#####");
        var collision = new Collision(map);
        var hunter = MakeHunter(8f * TileSize, 3 * TileSize);
        var enemies = new Enemies();
        var drone = enemies.SpawnDrone(2f * TileSize, 2f * TileSize);
        drone.FireCooldown = 0;

        var result = enemies.Update(map, collision, hunter, waveNumber: 1);

        Assert.Equal(0, drone.TelegraphTicks);
        Assert.Empty(result.Shots);
    }

    [Fact]
    public void Turret_stays_stationary_respects_range_and_los_and_scales_shot_damage()
    {
        var map = ParseMap(
            "........................",
            "........................",
            "########################");
        var collision = new Collision(map);
        var floorY = 2 * TileSize;
        var enemies = new Enemies();
        var turret = enemies.SpawnTurret(3f * TileSize, floorY);
        turret.FireCooldown = 0;

        // Out of range -> does not telegraph or move
        var farHunter = MakeHunter(3f * TileSize + Tuning.TurretRange + 40f, floorY);
        var farResult = enemies.Update(map, collision, farHunter, waveNumber: 4);
        Assert.Equal(3f * TileSize, turret.X);
        Assert.Equal(floorY, turret.Y);
        Assert.Equal(0, turret.TelegraphTicks);
        Assert.Empty(farResult.Shots);

        // In range -> telegraphs then emits scaled shot request
        var inRangeHunter = MakeHunter(8f * TileSize, floorY);
        var startResult = enemies.Update(map, collision, inRangeHunter, waveNumber: 4);
        Assert.Equal(Tuning.EnemyTelegraphTicks, turret.TelegraphTicks);
        Assert.Empty(startResult.Shots);

        EnemyShotRequest? fired = null;
        for (var i = 0; i < Tuning.EnemyTelegraphTicks; i++)
        {
            var tickResult = enemies.Update(map, collision, inRangeHunter, waveNumber: 4);
            if (tickResult.Shots.Count > 0)
            {
                fired = tickResult.Shots[0];
                break;
            }
        }

        Assert.NotNull(fired);
        Assert.Equal(3f * TileSize, turret.X);
        Assert.Equal(floorY, turret.Y);
        Assert.Equal(Tuning.TurretShotDamage * Tuning.EnemyDamageMultiplier(4), fired.Value.Damage, 0.001f);
        Assert.Equal(Tuning.TurretFireInterval, turret.FireCooldown);

        // Blocked LOS -> does not telegraph once cooldown expires
        var blockedMap = ParseMap(
            ".....#....",
            ".....#....",
            "##########");
        var blockedCollision = new Collision(blockedMap);
        var blockedHunter = MakeHunter(8f * TileSize, floorY);
        turret.FireCooldown = 0;
        var blockedResult = enemies.Update(blockedMap, blockedCollision, blockedHunter, waveNumber: 4);
        Assert.Equal(0, turret.TelegraphTicks);
        Assert.Empty(blockedResult.Shots);
    }
}
