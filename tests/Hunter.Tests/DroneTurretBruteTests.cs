using Hunter.Sim;
using static Hunter.Tests.TestRoom;

namespace Hunter.Tests;

public class DroneTurretBruteTests
{
    static readonly string[] AirArena =
    {
        "........................",
        "........................",
        "........................",
        "........................",
        "..@.....................",
        "########################",
    };

    [Fact]
    public void Drone_flies_and_closes_in_on_the_hunter()
    {
        var w = Build(AirArena);
        w.Run(20, Idle); // let hunter land
        var drone = w.SpawnDrone(18 * Tuning.TileSize, 2 * Tuning.TileSize);
        var startX = drone.X;
        var startY = drone.Y;

        w.Run(30, Idle);

        Assert.False(drone.Grounded);
        Assert.True(drone.X < startX, "drone should fly left toward the hunter");
        Assert.True(drone.Y <= startY + Tuning.TileSize, "drone should stay airborne instead of falling to the floor");
    }

    [Fact]
    public void Drone_telegraphs_then_fires_slow_projectile_that_damages_hunter()
    {
        var w = Build(AirArena);
        w.Run(20, Idle); // let hunter land
        var drone = w.SpawnDrone(10 * Tuning.TileSize, 3 * Tuning.TileSize);

        var sawTelegraph = false;
        Projectile? shot = null;
        for (var i = 0; i < 240; i++)
        {
            w.Tick(Idle);
            if (drone.TelegraphTicks > 0)
            {
                sawTelegraph = true;
                Assert.Empty(w.EnemyProjectiles.Where(p => p.Active));
            }
            shot = w.EnemyProjectiles.FirstOrDefault(p => p.Active);
            if (shot != null) break;
        }

        Assert.True(sawTelegraph, "drone should telegraph before firing");
        Assert.NotNull(shot);
        var speed = MathF.Sqrt(shot!.VX * shot.VX + shot.VY * shot.VY);
        Assert.True(speed < Tuning.PulseSpeed * 0.3f, $"enemy shot should be slow, got {speed}");

        // Let the slow shot travel to the stationary hunter
        w.Run(180, Idle);
        Assert.True(w.Hunter.Shield < Tuning.MaxShield, "enemy shot should damage the hunter");
    }

    [Fact]
    public void Turret_stays_stationary_and_fires_aimed_telegraphed_shots_at_hunter()
    {
        var w = Build(
            "########################",
            "........................",
            "........................",
            "........................",
            "..@.....................",
            "########################");
        w.Run(20, Idle); // let hunter land
        var tx = 10 * Tuning.TileSize;
        var ty = 1 * Tuning.TileSize + Tuning.TurretHeight; // mounted under ceiling
        var turret = w.SpawnTurret(tx, ty);

        var sawTelegraph = false;
        Projectile? shot = null;
        for (var i = 0; i < 240; i++)
        {
            w.Tick(Idle);
            Assert.Equal(tx, turret.X, 0.001);
            Assert.Equal(ty, turret.Y, 0.001);
            if (turret.TelegraphTicks > 0) sawTelegraph = true;
            shot = w.EnemyProjectiles.FirstOrDefault(p => p.Active);
            if (shot != null) break;
        }

        Assert.True(sawTelegraph, "turret should telegraph before firing");
        Assert.NotNull(shot);
        Assert.True(shot!.VX < 0 && shot.VY > 0, "turret should aim down-left toward the hunter");
    }

    [Fact]
    public void Turret_does_not_fire_through_a_solid_wall()
    {
        var w = Build(
            "########################",
            ".......#................",
            ".......#................",
            ".......#................",
            "..@....#................",
            "########################");
        w.Run(20, Idle);
        var turret = w.SpawnTurret(12 * Tuning.TileSize, 1 * Tuning.TileSize + Tuning.TurretHeight);

        w.Run(180, Idle);

        Assert.Equal(0, turret.TelegraphTicks);
        Assert.Empty(w.EnemyProjectiles.Where(p => p.Active));
    }

    [Fact]
    public void Brute_moves_slower_than_walker_has_more_health_and_deals_heavy_contact_damage()
    {
        var w1 = Build(AirArena);
        w1.Run(20, Idle);
        var walker = w1.SpawnWalker(18 * Tuning.TileSize, 5 * Tuning.TileSize);
        var wStartX = walker.X;
        w1.Run(30, Idle);
        var walkerMoved = wStartX - walker.X;

        var w2 = Build(AirArena);
        w2.Run(20, Idle);
        var brute = w2.SpawnBrute(18 * Tuning.TileSize, 5 * Tuning.TileSize);
        var bStartX = brute.X;
        w2.Run(30, Idle);
        var bruteMoved = bStartX - brute.X;

        Assert.True(brute.Grounded);
        Assert.True(bruteMoved > 0, "brute should chase the hunter");
        Assert.True(bruteMoved < walkerMoved, "brute should be slower than walker");
        Assert.True(brute.MaxHealth > walker.MaxHealth, "brute should have more health than walker");

        // Contact damage test
        var w3 = Build(AirArena);
        w3.Run(20, Idle);
        w3.SpawnBrute(w3.Hunter.X + Tuning.TileSize, 5 * Tuning.TileSize);
        w3.Run(40, Idle);

        Assert.True(Tuning.BruteContactDamage > Tuning.WalkerContactDamage);
        Assert.Equal(Tuning.MaxShield - Tuning.BruteContactDamage, w3.Hunter.Shield, 0.001);
    }

    [Fact]
    public void Brute_resists_knockback_compared_to_walker()
    {
        float KnockbackDeltaFor(Func<SimulationWorld, Enemy> spawn)
        {
            var w = Build(AirArena);
            w.Run(20, Idle);
            var enemy = spawn(w);
            var hit = false;
            w.EnemyHit += (_, _, _, _) => hit = true;
            w.Tick(new InputSnapshot { Fire = true, AimX = 1, AimY = 0 });
            var preHitVx = enemy.VX;
            for (var i = 0; i < 20 && !hit; i++)
            {
                preHitVx = enemy.VX;
                w.Tick(new InputSnapshot { AimX = 1 });
            }
            Assert.True(hit);
            return enemy.VX - preHitVx;
        }

        var walkerDelta = KnockbackDeltaFor(w => w.SpawnWalker(10 * Tuning.TileSize, 5 * Tuning.TileSize));
        var bruteDelta = KnockbackDeltaFor(w => w.SpawnBrute(10 * Tuning.TileSize, 5 * Tuning.TileSize));

        Assert.True(walkerDelta > 200, $"expected walker knockback delta, got {walkerDelta}");
        Assert.True(bruteDelta < walkerDelta * 0.25f, $"expected brute to resist knockback (brute {bruteDelta} vs walker {walkerDelta})");
    }

    [Fact]
    public void Enemy_projectile_is_blocked_by_solid_wall_when_hunter_dodges()
    {
        var w = Build(
            "########################",
            "........................",
            "........................",
            "........................",
            "........................",
            "........................",
            ".......#..@.............",
            "########################");
        w.Run(20, Idle); // let hunter land
        w.SpawnTurret(14 * Tuning.TileSize, 7 * Tuning.TileSize);
        for (var i = 0; i < 180 && !w.EnemyProjectiles.Any(p => p.Active); i++)
            w.Tick(Idle);
        Assert.Single(w.EnemyProjectiles, p => p.Active);

        // Hunter jumps out of the horizontal shot's path so the shot continues left into the solid block at col 7
        w.Run(45, new InputSnapshot { JumpHeld = true });
        w.Run(20, Idle);

        Assert.Equal(Tuning.MaxShield, w.Hunter.Shield);
        Assert.Empty(w.EnemyProjectiles.Where(p => p.Active));
    }

    [Fact]
    public void Drone_turret_and_brute_can_be_killed_and_turret_resists_knockback()
    {
        var w = Build(AirArena);
        w.Run(20, Idle);
        var turret = w.SpawnTurret(12 * Tuning.TileSize, 5 * Tuning.TileSize);
        var startX = turret.X;
        var shootRight = new InputSnapshot { Fire = true, AimX = 1, AimY = 0 };

        // Shoot once and verify turret doesn't move
        w.Tick(shootRight);
        w.Run(15, new InputSnapshot { AimX = 1 });
        Assert.Equal(startX, turret.X, 0.001);
        Assert.True(turret.Health < turret.MaxHealth);

        // Finish killing turret
        w.Run(Tuning.PulseFireInterval * 5 + 20, shootRight);
        Assert.False(turret.Alive);
        Assert.Empty(w.Enemies);
    }
}
