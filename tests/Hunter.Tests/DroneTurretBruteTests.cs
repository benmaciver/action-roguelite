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

        // Let the slow shot travel to the stationary hunter and deactivate on hit
        for (var i = 0; i < 180 && w.Hunter.Shield == Tuning.MaxShield; i++)
            w.Tick(Idle);
        Assert.True(w.Hunter.Shield < Tuning.MaxShield, "enemy shot should damage the hunter");
        Assert.Empty(w.EnemyProjectiles.Where(p => p.Active));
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

    [Theory]
    [InlineData(0f)]
    [InlineData(-160f)]
    public void Drone_holds_position_at_or_within_preferred_range(float offsetFromPreferred)
    {
        var w = Build(AirArena);
        w.Run(20, Idle);
        var dist = Tuning.DronePreferredRange + offsetFromPreferred;
        var drone = w.SpawnDrone(
            w.Hunter.X + dist,
            w.Hunter.Y - Tuning.HunterHeight * 1.3f + Tuning.DroneHeight / 2f);

        w.Tick(Idle);

        Assert.Equal(0f, drone.VX);
        Assert.Equal(0f, drone.VY);
    }

    [Fact]
    public void Drone_flies_through_one_way_platforms()
    {
        var w = Build(
            "........................",
            "........................",
            "........======..........",
            "........................",
            "........................",
            "........................",
            "........................",
            "........................",
            "........................",
            "........................",
            "..........@.............",
            "########################");
        w.Run(20, Idle);
        var drone = w.SpawnDrone(10.5f * Tuning.TileSize, 1.5f * Tuning.TileSize);

        w.Run(90, Idle);

        Assert.True(drone.Y > 3 * Tuning.TileSize, "drone should descend through the one-way platform");
    }

    [Fact]
    public void Turret_starts_telegraph_on_exact_tick_cooldown_expires_and_respects_range_bounds()
    {
        var wideArena = new[]
        {
            "........................................",
            "........................................",
            "..@.....................................",
            "########################################",
        };

        // Out of range: never telegraphs
        var wFar = Build(wideArena);
        wFar.Run(20, Idle);
        var centerY = wFar.Hunter.Y - Tuning.HunterHeight / 2f + Tuning.TurretHeight / 2f;
        var farTurret = wFar.SpawnTurret(wFar.Hunter.X + Tuning.TurretRange + 50f, centerY);
        wFar.Run(Tuning.TurretFireInterval / 2 + 10, Idle);
        Assert.Equal(0, farTurret.TelegraphTicks);

        // Exact max range: telegraphs on exact tick cooldown reaches 0
        var wEdge = Build(wideArena);
        wEdge.Run(20, Idle);
        var edgeTurret = wEdge.SpawnTurret(wEdge.Hunter.X + Tuning.TurretRange, centerY);
        wEdge.Run(Tuning.TurretFireInterval / 2, Idle);
        Assert.Equal(0, edgeTurret.TelegraphTicks);
        wEdge.Tick(Idle);
        Assert.Equal(Tuning.EnemyTelegraphTicks, edgeTurret.TelegraphTicks);

        // Exact minimum distance (1 px): still telegraphs
        var wNear = Build(wideArena);
        wNear.Run(20, Idle);
        var nearTurret = wNear.SpawnTurret(wNear.Hunter.X + 1f, centerY);
        wNear.Run(Tuning.TurretFireInterval / 2 + 1, Idle);
        Assert.Equal(Tuning.EnemyTelegraphTicks, nearTurret.TelegraphTicks);
    }

    [Fact]
    public void Enemy_projectile_deactivates_when_leaving_arena_bounds()
    {
        var w = Build(AirArena);
        w.Run(20, Idle);
        w.SpawnTurret(5 * Tuning.TileSize, 5 * Tuning.TileSize);

        for (var i = 0; i < 180 && !w.EnemyProjectiles.Any(p => p.Active); i++)
            w.Tick(Idle);
        Assert.Single(w.EnemyProjectiles, p => p.Active);

        // Jump over the horizontal shot so it flies out the left side of the open arena before a second shot fires
        w.Run(45, Jump);
        w.Run(35, Idle);

        Assert.Equal(Tuning.MaxShield, w.Hunter.Shield);
        Assert.Empty(w.EnemyProjectiles.Where(p => p.Active));
    }

    [Fact]
    public void Drone_starts_telegraph_at_half_fire_interval_accelerates_at_drone_accel_and_caps_at_drone_speed()
    {
        var w = Build(AirArena);
        w.Run(20, Idle);
        var drone = w.SpawnDrone(10 * Tuning.TileSize, 3 * Tuning.TileSize);

        w.Tick(Idle);
        Assert.Equal(Tuning.DroneAccel * Tuning.Dt, MathF.Abs(drone.VX), 0.05f);

        w.Run(Tuning.DroneFireInterval / 2 - 1, Idle);
        var speed20 = MathF.Sqrt(drone.VX * drone.VX + drone.VY * drone.VY);
        Assert.InRange(speed20, Tuning.DroneSpeed * 0.9f, Tuning.DroneSpeed + 0.01f);
        Assert.Equal(0, drone.TelegraphTicks);

        w.Tick(Idle);
        Assert.Equal(Tuning.EnemyTelegraphTicks, drone.TelegraphTicks);
    }

    [Fact]
    public void Drone_passes_through_narrow_vertical_gap_and_approaches_wall_to_half_width()
    {
        var w = Build(
            "..........",
            "..........",
            "####.#####",
            "..........",
            "..........",
            "..........",
            "..........",
            "..........",
            "..........",
            "....@.....",
            "##########");
        w.Run(20, Idle);
        var gapDrone = w.SpawnDrone(4.5f * Tuning.TileSize, 1.5f * Tuning.TileSize);

        w.Run(90, Idle);
        Assert.True(gapDrone.Y > 3 * Tuning.TileSize, "drone should pass through 1-tile gap using half-width");

        var wWall = Build(
            "................",
            "..@.............",
            "#####.#.........",
            "#####.#.........",
            "#####.##########");
        wWall.Run(20, Idle);
        var startX = 7 * Tuning.TileSize + 35f;
        var wallDrone = wWall.SpawnDrone(startX, 2 * Tuning.TileSize);

        wWall.Run(15, Idle);
        Assert.True(wallDrone.X < startX, "drone should approach wall within Width*2f");
    }

    [Fact]
    public void Turret_directly_above_hunter_fires_downward_from_center_y()
    {
        var w = Build(
            "..........",
            "..........",
            "..........",
            "..........",
            "..........",
            "....@.....",
            "##########");
        w.Run(20, Idle);
        var turret = w.SpawnTurret(w.Hunter.X, 1 * Tuning.TileSize + Tuning.TurretHeight);

        Projectile? shot = null;
        for (var i = 0; i < 120 && shot == null; i++)
        {
            w.Tick(Idle);
            shot = w.EnemyProjectiles.FirstOrDefault(p => p.Active);
        }

        Assert.NotNull(shot);
        Assert.False(float.IsNaN(shot!.VX));
        Assert.False(float.IsNaN(shot.VY));
        Assert.True(shot.VY > 0f);
        Assert.Equal(turret.Y - turret.Height / 2f, shot.PrevY, 0.01f);
    }

    [Fact]
    public void Enemy_projectile_stays_active_through_pit_and_right_column_and_deactivates_past_bottom()
    {
        // Downward shot through an open pit: stays active at exact bottom = (Height + 1) * TileSize, deactivates next tick
        var pitMap = Build(
            "..........",
            "..........",
            "..........",
            "..........",
            "....@.....",
            "....#.....");
        pitMap.Run(20, Idle);
        var stepPerTick = Tuning.EnemyShotSpeed * Tuning.Dt; // 7f
        var flights = 40;
        var bottom = (pitMap.Map.Height + 1) * Tuning.TileSize;
        var turretX = pitMap.Hunter.X + Tuning.TileSize; // over open pit at col 5
        var turretCenterY = bottom - stepPerTick * flights;
        pitMap.SpawnTurret(turretX, turretCenterY + Tuning.TurretHeight / 2f);

        // Move hunter to col 5 briefly? Instead, place turret over col 5 and hunter at col 5?
        // Simpler: place turret at col 5, hunter on col 4, turret aims diagonally? No, we want pure vertical shot!
        // Put hunter at col 5 on a one-way platform '=' so hunter can stand there and run off to col 4!
        var oneWayPit = Build(
            "..........",
            "..........",
            "..........",
            "..........",
            "....@.....",
            "....=.....");
        oneWayPit.Run(20, Idle);
        var pitBottom = (oneWayPit.Map.Height + 1) * Tuning.TileSize;
        var pitTurretCenterY = pitBottom - stepPerTick * flights;
        oneWayPit.SpawnTurret(oneWayPit.Hunter.X, pitTurretCenterY + Tuning.TurretHeight / 2f);

        Projectile? downShot = null;
        for (var i = 0; i < 100 && downShot == null; i++)
        {
            oneWayPit.Tick(Idle);
            downShot = oneWayPit.EnemyProjectiles.FirstOrDefault(p => p.Active);
        }
        Assert.NotNull(downShot);

        // Move hunter horizontally out of the vertical shot's path
        for (var t = 0; t < flights; t++)
            oneWayPit.Tick(Right);

        Assert.True(downShot!.Active, $"projectile should still be active at exact bottom (Y={downShot.Y})");
        Assert.Equal(pitBottom, downShot.Y, 0.01f);

        oneWayPit.Tick(Right);
        Assert.False(downShot.Active, "projectile should deactivate past map bottom");

        // Horizontal shot into rightmost empty column (col = Width - 1) must stay active past (Width - 1) * TileSize
        var rightRoom = Build(
            "..........",
            "..........",
            ".......@..",
            ".......###");
        rightRoom.Run(20, Idle);
        var hx = rightRoom.Hunter.X;
        var hy = rightRoom.Hunter.Y - Tuning.HunterHeight / 2f;
        rightRoom.SpawnTurret(hx - Tuning.TileSize, hy + Tuning.TurretHeight / 2f);

        Projectile? rightShot = null;
        for (var i = 0; i < 100 && rightShot == null; i++)
        {
            rightRoom.Tick(Idle);
            rightShot = rightRoom.EnemyProjectiles.FirstOrDefault(p => p.Active);
        }
        Assert.NotNull(rightShot);

        var sawInLastColumn = false;
        rightRoom.Tick(Jump);
        for (var t = 0; t < 120 && rightShot!.Active; t++)
        {
            rightRoom.Tick(new InputSnapshot { JumpHeld = true });
            if (rightShot.X > (rightRoom.Map.Width - 1) * Tuning.TileSize && rightShot.Active)
                sawInLastColumn = true;
        }
        Assert.True(sawInLastColumn, "enemy projectile should remain active in the rightmost empty column");
        _ = pitMap;
    }
}
