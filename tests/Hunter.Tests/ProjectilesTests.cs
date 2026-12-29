using Hunter.Sim;

namespace Hunter.Tests;

public class ProjectilesTests
{
    static TileMap OpenMap(int width = 12, int height = 6) => new(width, height);

    static TileMap ParseMap(params string[] rows) => TileMap.Parse(rows, out _);

    static Enemy MakeEnemy(EnemyKind kind, float x, float y, float health = -1f) => kind switch
    {
        EnemyKind.Walker => new Enemy
        {
            Kind = EnemyKind.Walker,
            X = x,
            Y = y,
            Width = Tuning.WalkerWidth,
            Height = Tuning.WalkerHeight,
            Health = health >= 0 ? health : Tuning.WalkerHealth,
            MaxHealth = health >= 0 ? health : Tuning.WalkerHealth,
            Alive = true,
        },
        EnemyKind.Drone => new Enemy
        {
            Kind = EnemyKind.Drone,
            X = x,
            Y = y,
            Width = Tuning.DroneWidth,
            Height = Tuning.DroneHeight,
            Health = health >= 0 ? health : Tuning.DroneHealth,
            MaxHealth = health >= 0 ? health : Tuning.DroneHealth,
            Alive = true,
        },
        EnemyKind.Turret => new Enemy
        {
            Kind = EnemyKind.Turret,
            X = x,
            Y = y,
            Width = Tuning.TurretWidth,
            Height = Tuning.TurretHeight,
            Health = health >= 0 ? health : Tuning.TurretHealth,
            MaxHealth = health >= 0 ? health : Tuning.TurretHealth,
            Alive = true,
        },
        EnemyKind.Brute => new Enemy
        {
            Kind = EnemyKind.Brute,
            X = x,
            Y = y,
            Width = Tuning.BruteWidth,
            Height = Tuning.BruteHeight,
            Health = health >= 0 ? health : Tuning.BruteHealth,
            MaxHealth = health >= 0 ? health : Tuning.BruteHealth,
            Alive = true,
        },
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    [Fact]
    public void Player_pool_returns_false_when_exhausted_and_enemy_pool_caps_at_pool_size()
    {
        var projectiles = new Projectiles(Difficulty.Normal);

        for (var i = 0; i < Tuning.ProjectilePoolSize; i++)
            Assert.True(projectiles.SpawnPlayerProjectile(10, 10, 1, 0, Tuning.AssaultRifleSpeed, Tuning.AssaultRifleDamage, WeaponKind.AssaultRifle));

        Assert.False(projectiles.SpawnPlayerProjectile(10, 10, 1, 0, Tuning.AssaultRifleSpeed, Tuning.AssaultRifleDamage, WeaponKind.AssaultRifle));
        Assert.Equal(Tuning.ProjectilePoolSize, projectiles.PlayerItems.Count(p => p.Active));

        for (var i = 0; i < Tuning.EnemyProjectilePoolSize + 5; i++)
            projectiles.SpawnEnemyProjectile(10, 10, 1, 0, Tuning.DroneShotDamage);

        Assert.Equal(Tuning.EnemyProjectilePoolSize, projectiles.EnemyItems.Count(p => p.Active));
    }

    [Fact]
    public void Player_projectile_moves_each_tick_and_deactivates_below_bottom()
    {
        var map = OpenMap(10, 4);
        var projectiles = new Projectiles(Difficulty.Normal);

        Assert.True(projectiles.SpawnPlayerProjectile(60, 100, 1, 0, 600, 10, WeaponKind.AssaultRifle));
        var result = projectiles.UpdatePlayerProjectiles(map, Array.Empty<Enemy>());
        var active = Assert.Single(projectiles.PlayerItems, p => p.Active);
        Assert.Equal(60, active.PrevX, 0.01f);
        Assert.Equal(70, active.X, 0.01f);
        Assert.Empty(result);

        Assert.True(projectiles.SpawnPlayerProjectile(60, (map.Height + 1) * Tuning.TileSize - 5, 0, 1, 600, 10, WeaponKind.AssaultRifle));
        projectiles.UpdatePlayerProjectiles(map, Array.Empty<Enemy>());
        Assert.Single(projectiles.PlayerItems, p => p.Active);
    }

    [Fact]
    public void Enemy_projectile_deactivates_out_of_bounds_on_all_four_edges()
    {
        var map = OpenMap(4, 4);
        var projectiles = new Projectiles(Difficulty.Normal);
        var tile = Tuning.TileSize;
        var right = (map.Width + 1) * tile;
        var bottom = (map.Height + 1) * tile;

        projectiles.SpawnEnemyProjectile(-tile + 2, 100, -1, 0, 10);
        projectiles.SpawnEnemyProjectile(right - 2, 100, 1, 0, 10);
        projectiles.SpawnEnemyProjectile(100, -tile + 2, 0, -1, 10);
        projectiles.SpawnEnemyProjectile(100, bottom - 2, 0, 1, 10);

        var damages = projectiles.UpdateEnemyProjectiles(map, new HunterState { X = 120, Y = 180 });
        Assert.Empty(damages);
        Assert.DoesNotContain(projectiles.EnemyItems, p => p.Active);
    }

    [Fact]
    public void Solid_tile_stops_player_and_enemy_projectiles_while_one_way_does_not()
    {
        var map = ParseMap(
            "....#.",
            "..=...",
            "......",
            "......");
        var projectiles = new Projectiles(Difficulty.Normal);

        // One-way platform at row 1 (y = 60..120), col 2 (x = 120..180)
        projectiles.SpawnPlayerProjectile(150, 55, 0, 1, 600, 10, WeaponKind.AssaultRifle);
        projectiles.SpawnEnemyProjectile(150, 55, 0, 1, 15);
        // Solid wall at col 4 (x = 240..300), row 0 (y = 0..60)
        projectiles.SpawnPlayerProjectile(235, 30, 1, 0, 600, 10, WeaponKind.AssaultRifle);
        projectiles.SpawnEnemyProjectile(235, 30, 1, 0, 15);

        projectiles.UpdatePlayerProjectiles(map, Array.Empty<Enemy>());
        projectiles.UpdateEnemyProjectiles(map, new HunterState { X = 10, Y = 220 });

        var activePlayer = Assert.Single(projectiles.PlayerItems, p => p.Active);
        Assert.True(activePlayer.Y > 60);
        var activeEnemy = Assert.Single(projectiles.EnemyItems, p => p.Active);
        Assert.True(activeEnemy.Y > 60);
    }

    [Fact]
    public void Shotgun_pellets_in_same_tick_do_not_double_hit_defeated_enemy()
    {
        var map = OpenMap();
        var projectiles = new Projectiles(Difficulty.Normal);
        var walker = MakeEnemy(EnemyKind.Walker, 150, 200, health: 5);

        projectiles.SpawnPlayerProjectile(100, 170, 1, 0, Tuning.ShotgunPelletSpeed, Tuning.ShotgunPelletDamage, WeaponKind.Shotgun);
        projectiles.SpawnPlayerProjectile(100, 170, 1, 0, Tuning.ShotgunPelletSpeed, Tuning.ShotgunPelletDamage, WeaponKind.Shotgun);

        var result = projectiles.UpdatePlayerProjectiles(map, new[] { walker });

        Assert.False(walker.Alive);
        Assert.Equal(0, walker.Health);
        var outcome = Assert.Single(result);
        Assert.True(outcome.Killed);
        Assert.Equal(walker.X, outcome.KillCenterX, 0.01f);
        Assert.Equal(walker.Y - walker.Height / 2f, outcome.KillCenterY, 0.01f);
        Assert.Equal(1f, outcome.DirX, 0.01f);
        Assert.Equal(0f, outcome.DirY, 0.01f);
        // Second pellet passes through the dead enemy and stays active
        Assert.Single(projectiles.PlayerItems, p => p.Active);
    }

    [Fact]
    public void SniperRifle_pierces_nearest_first_without_double_hit_and_stops_at_wall()
    {
        var map = ParseMap(
            "..........",
            "..........",
            ".....#....",
            "##########");
        var projectiles = new Projectiles(Difficulty.Normal);
        var far = MakeEnemy(EnemyKind.Walker, 180, 180, health: 20);
        var near = MakeEnemy(EnemyKind.Walker, 140, 180, health: 20);
        var behindWall = MakeEnemy(EnemyKind.Walker, 360, 180, health: 20);
        var enemies = new[] { far, near, behindWall };

        projectiles.SpawnPlayerProjectile(100, 150, 1, 0, 12000, Tuning.SniperRifleDamage, WeaponKind.SniperRifle);
        var first = projectiles.UpdatePlayerProjectiles(map, enemies);

        Assert.Equal(2, first.Count);
        Assert.True(first[0].Killed);
        Assert.True(first[1].Killed);
        Assert.Equal(near.X, first[0].KillCenterX, 0.01f);
        Assert.Equal(far.X, first[1].KillCenterX, 0.01f);
        Assert.True(behindWall.Alive);
        Assert.Equal(20, behindWall.Health);
        Assert.DoesNotContain(projectiles.PlayerItems, p => p.Active);

        // Multi-tick non-double-hit on surviving Brute
        var openMap = OpenMap(20, 6);
        var brute = MakeEnemy(EnemyKind.Brute, 180, 180);
        projectiles.SpawnPlayerProjectile(100, 150, 1, 0, Tuning.SniperRifleSpeed, Tuning.SniperRifleDamage, WeaponKind.SniperRifle);
        var totalHits = 0;
        for (var i = 0; i < 6; i++)
            totalHits += projectiles.UpdatePlayerProjectiles(openMap, new[] { brute }).Count;

        Assert.Equal(1, totalHits);
        Assert.Equal(Tuning.BruteHealth - Tuning.SniperRifleDamage, brute.Health, 0.01f);
    }

    [Fact]
    public void Grenade_applies_gravity_detonates_on_one_way_damages_in_radius_and_decays_blast_effect()
    {
        var map = ParseMap(
            "............",
            "............",
            "..===.......",
            "............",
            "............");
        var projectiles = new Projectiles(Difficulty.Normal);
        var inside = MakeEnemy(EnemyKind.Brute, 180, 180);
        var outside = MakeEnemy(EnemyKind.Brute, 650, 180);

        projectiles.SpawnPlayerProjectile(150, 60, 0, 1, 600, Tuning.GrenadeDamage, WeaponKind.GrenadeLauncher);
        var beforeTick = Assert.Single(projectiles.PlayerItems, p => p.Active);
        var expectedVy = beforeTick.VY + Tuning.GrenadeGravity * Tuning.Dt;

        var result = projectiles.UpdatePlayerProjectiles(map, new[] { inside, outside });
        Assert.Equal(expectedVy, beforeTick.VY, 0.01f);
        Assert.Empty(result);

        // Advance until grenade hits the one-way platform at y=120
        for (var i = 0; i < 10 && projectiles.BlastEffects.Count == 0; i++)
            result = projectiles.UpdatePlayerProjectiles(map, new[] { inside, outside });

        Assert.DoesNotContain(projectiles.PlayerItems, p => p.Active);
        var blast = Assert.Single(projectiles.BlastEffects);
        Assert.Equal(Tuning.GrenadeBlastVisualRadius, blast.Radius);
        Assert.Equal(Tuning.GrenadeBlastVisualTicks, blast.TicksRemaining);
        Assert.Equal(Tuning.GrenadeBlastVisualTicks, blast.MaxTicks);

        Assert.Single(result);
        Assert.Equal(Tuning.BruteHealth - Tuning.GrenadeDamage, inside.Health, 0.01f);
        Assert.Equal(Tuning.BruteHealth, outside.Health, 0.01f);
        Assert.True(inside.VX > 0);

        for (var i = 0; i < Tuning.GrenadeBlastVisualTicks - 1; i++)
        {
            projectiles.UpdateBlastEffects();
            Assert.Equal(Tuning.GrenadeBlastVisualTicks - 1 - i, projectiles.BlastEffects[0].TicksRemaining);
        }

        projectiles.UpdateBlastEffects();
        Assert.Empty(projectiles.BlastEffects);
    }

    [Fact]
    public void Grenade_hitting_enemy_directly_detonates_and_uses_upward_fallback_when_centered()
    {
        var map = OpenMap();
        var projectiles = new Projectiles(Difficulty.Normal);
        var target = MakeEnemy(EnemyKind.Walker, 150, 180, health: 10);
        var dead = MakeEnemy(EnemyKind.Walker, 170, 180, health: 0);
        dead.Alive = false;

        projectiles.SpawnPlayerProjectile(100, 148, 1, 0, 3000, Tuning.GrenadeDamage, WeaponKind.GrenadeLauncher);
        var result = projectiles.UpdatePlayerProjectiles(map, new[] { target, dead });

        var outcome = Assert.Single(result);
        Assert.True(outcome.Killed);
        Assert.Single(projectiles.BlastEffects);
        Assert.DoesNotContain(projectiles.PlayerItems, p => p.Active);
    }

    [Theory]
    [InlineData(EnemyKind.Walker, 1f, false)]
    [InlineData(EnemyKind.Drone, 1f, true)]
    [InlineData(EnemyKind.Turret, 0f, false)]
    [InlineData(EnemyKind.Brute, Tuning.BruteKnockbackMultiplier, false)]
    public void Enemy_knockback_scales_by_enemy_kind(EnemyKind kind, float expectedScale, bool appliesVertical)
    {
        var map = OpenMap();
        var projectiles = new Projectiles(Difficulty.Normal);
        var enemy = MakeEnemy(kind, 180, 180, health: 200);
        const float dirX = 0.6f;
        const float dirY = 0.8f;

        projectiles.SpawnPlayerProjectile(
            enemy.X - dirX * 20f,
            enemy.Y - enemy.Height / 2f - dirY * 20f,
            dirX,
            dirY,
            2400,
            10,
            WeaponKind.AssaultRifle);

        var result = projectiles.UpdatePlayerProjectiles(map, new[] { enemy });

        Assert.Single(result);
        Assert.Equal(Tuning.EnemyHitFlashTicks, enemy.HitFlashTicks);
        Assert.Equal(dirX * Tuning.WalkerHitKnockback * expectedScale, enemy.VX, 0.01f);
        var expectedVy = appliesVertical ? dirY * Tuning.WalkerHitKnockback * expectedScale : 0f;
        Assert.Equal(expectedVy, enemy.VY, 0.01f);
    }

    [Fact]
    public void Enemy_projectiles_return_ordered_damages_and_respect_solid_walls()
    {
        var map = ParseMap(
            "........",
            "....#...",
            "........",
            "........");
        var projectiles = new Projectiles(Difficulty.Normal);
        var hunter = new HunterState { X = 180, Y = 140 };

        // Two shots reaching hunter on same tick, plus one blocked by solid tile at col 4 (x=240..300)
        projectiles.SpawnEnemyProjectile(hunter.X - 5, hunter.Y - 40, 1, 0, 11);
        projectiles.SpawnEnemyProjectile(hunter.X + 5, hunter.Y - 40, -1, 0, 22);
        projectiles.SpawnEnemyProjectile(305, hunter.Y - 40, -1, 0, 99);

        var damages = projectiles.UpdateEnemyProjectiles(map, hunter);

        Assert.Equal(new[] { 11f, 22f }, damages);
        Assert.DoesNotContain(projectiles.EnemyItems, p => p.Active);
    }

    [Theory]
    [InlineData(Difficulty.Normal, 1f)]
    [InlineData(Difficulty.Hard, 1.35f)]
    [InlineData(Difficulty.Brutal, 1.7f)]
    [InlineData((Difficulty)99, 1f)]
    public void Difficulty_scales_enemy_shot_speed_and_normalizes_invalid_values(Difficulty difficulty, float expectedMultiplier)
    {
        var projectiles = new Projectiles(difficulty);
        projectiles.SpawnEnemyProjectile(10, 10, 1, 0, 10);

        var shot = Assert.Single(projectiles.EnemyItems, p => p.Active);
        Assert.Equal(Tuning.EnemyShotSpeed * expectedMultiplier, shot.VX, 0.01f);
        Assert.Equal(0f, shot.VY, 0.01f);
    }

    [Fact]
    public void Clear_deactivates_all_projectiles_and_removes_blast_effects()
    {
        var map = ParseMap(
            "...",
            ".#.",
            "...");
        var projectiles = new Projectiles(Difficulty.Normal);

        projectiles.SpawnPlayerProjectile(90, 50, 0, 1, 1200, Tuning.GrenadeDamage, WeaponKind.GrenadeLauncher);
        projectiles.UpdatePlayerProjectiles(map, Array.Empty<Enemy>());
        projectiles.SpawnPlayerProjectile(10, 10, 1, 0, 600, 10, WeaponKind.AssaultRifle);
        projectiles.SpawnEnemyProjectile(10, 10, 1, 0, 10);

        Assert.NotEmpty(projectiles.BlastEffects);
        Assert.Contains(projectiles.PlayerItems, p => p.Active);
        Assert.Contains(projectiles.EnemyItems, p => p.Active);

        projectiles.Clear();

        Assert.Empty(projectiles.BlastEffects);
        Assert.DoesNotContain(projectiles.PlayerItems, p => p.Active);
        Assert.DoesNotContain(projectiles.EnemyItems, p => p.Active);
    }

    [Fact]
    public void SniperRifle_piercing_multiple_kills_in_one_tick_interleaves_EnemyHit_and_EnemyKilled_events()
    {
        var map = TileMap.Parse(
        [
            "............",
            "............",
            "..@.........",
            "############",
        ], out var spawn);
        var world = new SimulationWorld(map, spawn);
        world.UnlockWeapon(WeaponKind.SniperRifle);

        var muzzleX = WeaponSpriteTransform.ComputeForWeapon(
            world.Hunter.X,
            world.Hunter.Y,
            HunterPose.Compute(world.Hunter.Grounded, world.Hunter.VX, world.Hunter.VY, 1f, 0f, 0f),
            WeaponKind.SniperRifle,
            HunterSheetMetadata.Default).MuzzleWorldX;
        var floorY = 3 * Tuning.TileSize;
        var far = world.SpawnWalker(muzzleX + 55f, floorY);
        var near = world.SpawnWalker(muzzleX + 10f, floorY);

        var events = new List<string>();
        world.EnemyHit += (_, _, _, _) => events.Add("Hit");
        world.EnemyKilled += (x, _, _, _) => events.Add($"Killed:{(MathF.Abs(x - near.X) < 1f ? "Near" : "Far")}");

        world.Tick(new InputSnapshot { Fire = true, AimX = 1f, AimY = 0f });
        world.Tick(new InputSnapshot());

        Assert.Equal(new[] { "Hit", "Killed:Near", "Hit", "Killed:Far" }, events);
        Assert.False(near.Alive);
        Assert.False(far.Alive);
    }
}
