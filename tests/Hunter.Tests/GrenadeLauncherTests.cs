using Hunter.Sim;
using static Hunter.Tests.TestRoom;

namespace Hunter.Tests;

public class GrenadeLauncherTests
{
    static void ClearActiveWave(SimulationWorld w)
    {
        for (var i = 0; i < 10; i++)
            w.ApplyModifier(ModifierKind.ShieldCapacity);

        for (var tick = 0; tick < 3600 && !w.IsWaveCleared; tick++)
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
                        MoveX = MathF.Abs(dx) > 120f ? MathF.Sign(dx) : 0f,
                        JumpHeld = target.Y < w.Hunter.Y - 60f && tick % 20 == 0,
                        AimX = dx / len,
                        AimY = dy / len,
                        Fire = true,
                    };
                }
            }
            w.Tick(input);
        }
        for (var tick = 0; tick < 3600 && !w.IsDraftOpen; tick++)
        {
            w.Tick(new InputSnapshot
            {
                MoveX = w.Hunter.X < w.PortalPosition.X ? 1 : -1,
                JumpHeld = tick % 16 < 8,
            });
        }
    }

    [Fact]
    public void UnlockGrenadeLauncher_is_offered_while_locked_auto_equips_and_is_excluded_once_unlocked()
    {
        Assert.Equal(ModifierGroup.Weapon, ModifierCatalog.GetGroup(ModifierKind.UnlockGrenadeLauncher));

        var offeredWhileLocked = false;
        for (var seed = 1; seed <= 30; seed++)
        {
            var w = Build(
                "....................",
                "....................",
                "#..@...............#",
                "####################");
            var seededWorld = new SimulationWorld(w.Map, (w.Hunter.X, w.Hunter.Y), seed: seed);
            seededWorld.StartWave(1);
            ClearActiveWave(seededWorld);
            Assert.True(seededWorld.IsDraftOpen, $"Draft did not open for seed {seed}");

            if (seededWorld.DraftChoices.Contains(ModifierKind.UnlockGrenadeLauncher))
            {
                offeredWhileLocked = true;
                var index = seededWorld.DraftChoices.ToList().IndexOf(ModifierKind.UnlockGrenadeLauncher);
                seededWorld.SelectDraftChoice(index);

                Assert.True(seededWorld.IsWeaponUnlocked(WeaponKind.GrenadeLauncher));
                Assert.Equal(WeaponKind.GrenadeLauncher, seededWorld.ActiveWeapon);
                break;
            }
        }
        Assert.True(offeredWhileLocked, "UnlockGrenadeLauncher should be offered in Upgrade Draft while locked");

        for (var seed = 1; seed <= 30; seed++)
        {
            var w = Build(
                "....................",
                "....................",
                "#..@...............#",
                "####################");
            var seededWorld = new SimulationWorld(w.Map, (w.Hunter.X, w.Hunter.Y), seed: seed);
            seededWorld.UnlockWeapon(WeaponKind.GrenadeLauncher);
            seededWorld.StartWave(1);
            ClearActiveWave(seededWorld);
            Assert.True(seededWorld.IsDraftOpen, $"Draft did not open for seed {seed}");

            Assert.DoesNotContain(ModifierKind.UnlockGrenadeLauncher, seededWorld.DraftChoices);
        }
    }

    [Fact]
    public void Firing_grenade_launcher_detonates_on_enemy_impact_and_damages_clustered_enemies_within_blast_radius()
    {
        var w = Build(
            "....................",
            "....................",
            "#..@...............#",
            "####################");
        w.UnlockWeapon(WeaponKind.GrenadeLauncher);

        var floorY = 3 * Tuning.TileSize;
        var directTarget = w.SpawnWalker(420, floorY);
        var nearbyEnemy = w.SpawnWalker(490, floorY);
        var farEnemy = w.SpawnWalker(800, floorY);

        w.Tick(new InputSnapshot { Fire = true, AimX = 1, AimY = 0 });
        var proj = Assert.Single(w.Projectiles, p => p.Active);
        Assert.Equal(WeaponKind.GrenadeLauncher, proj.WeaponKind);
        Assert.Equal(1, w.ShotsFired);

        w.Run(60, new InputSnapshot { AimX = 1, AimY = 0 });

        Assert.Empty(w.Projectiles.Where(p => p.Active));
        Assert.False(directTarget.Alive);
        Assert.False(nearbyEnemy.Alive);
        Assert.True(farEnemy.Alive);
        Assert.Equal(Tuning.WalkerHealth, farEnemy.Health);
    }

    [Fact]
    public void Grenade_detonates_on_solid_impact_and_damages_nearby_enemies()
    {
        var w = Build(
            "....................",
            "....................",
            "#..@....#..........#",
            "####################");
        w.UnlockWeapon(WeaponKind.GrenadeLauncher);

        var floorY = 3 * Tuning.TileSize;
        // Enemy stands on the far side of the 1-tile wall (col 8 is 480..540), within blast radius of wall impact at x=480
        var enemyBehindWall = w.SpawnWalker(560, floorY);

        w.Tick(new InputSnapshot { Fire = true, AimX = 1, AimY = 0 });
        for (var i = 0; i < 60 && w.Projectiles.Any(p => p.Active); i++)
            w.Tick(new InputSnapshot { AimX = 1, AimY = 0 });

        Assert.Empty(w.Projectiles.Where(p => p.Active));
        Assert.True(enemyBehindWall.Health < Tuning.WalkerHealth);
        Assert.Single(w.BlastEffects);

        w.Run(Tuning.GrenadeBlastVisualTicks, Idle);
        Assert.Empty(w.BlastEffects);
    }

    [Fact]
    public void Grenade_launcher_uses_its_own_fire_interval_and_gravity_arc()
    {
        var w = Build(
            "....................",
            "....................",
            "#..@...............#",
            "####################");
        w.UnlockWeapon(WeaponKind.GrenadeLauncher);

        w.Run(Tuning.GrenadeFireInterval * 2, new InputSnapshot { Fire = true, AimX = 1, AimY = 0 });
        Assert.Equal(2, w.ShotsFired);

        w.Tick(new InputSnapshot { Fire = true, AimX = 1, AimY = 0 });
        w.Run(5, Idle);
        var active = Assert.Single(w.Projectiles, p => p.Active);
        Assert.True(active.VY > 0f, "grenade should arc downward under gravity");
    }

    [Fact]
    public void Blast_effect_decrements_each_tick_and_is_removed_at_zero()
    {
        var w = Build(
            "....................",
            "....................",
            "#..@....#..........#",
            "####################");
        w.UnlockWeapon(WeaponKind.GrenadeLauncher);

        w.Tick(new InputSnapshot { Fire = true, AimX = 1, AimY = 0 });
        for (var i = 0; i < 60 && w.BlastEffects.Count == 0; i++)
            w.Tick(Idle);

        var initial = Assert.Single(w.BlastEffects);
        Assert.Equal(Tuning.GrenadeBlastVisualTicks, initial.TicksRemaining);

        for (var tick = 1; tick < Tuning.GrenadeBlastVisualTicks; tick++)
        {
            w.Tick(Idle);
            var current = Assert.Single(w.BlastEffects);
            Assert.Equal(Tuning.GrenadeBlastVisualTicks - tick, current.TicksRemaining);
        }

        w.Tick(Idle);
        Assert.Empty(w.BlastEffects);
    }

    [Fact]
    public void Grenade_hitting_enemy_in_front_of_wall_detonates_once_at_enemy_hit_point()
    {
        var w = Build(
            "....................",
            "....................",
            "#..@....#..........#",
            "####################");
        w.UnlockWeapon(WeaponKind.GrenadeLauncher);

        var wallX = 8 * Tuning.TileSize; // 480
        // Enemy stands right in front of the wall so its front edge (455) is hit in the same step as the wall (480)
        var enemy = w.SpawnBrute(wallX - 2f, 3 * Tuning.TileSize); // [445..501] -> front edge 445 < 480

        w.Tick(new InputSnapshot { Fire = true, AimX = 1, AimY = 0 });
        var proj = Assert.Single(w.Projectiles, p => p.Active);
        var expectedHitX = 0f;
        for (var i = 0; i < 60 && proj.Active; i++)
        {
            expectedHitX = enemy.X - enemy.Width / 2f;
            w.Tick(Idle);
        }

        Assert.False(proj.Active);
        var blast = Assert.Single(w.BlastEffects);
        Assert.Equal(expectedHitX, proj.X, 0.01f);
        Assert.Equal(expectedHitX, blast.X, 0.01f);
        Assert.Equal(Tuning.BruteHealth - Tuning.GrenadeDamage, enemy.Health, 0.01f);
    }

    [Fact]
    public void Grenade_direct_hit_damages_enemy_once_not_twice()
    {
        var w = Build(
            "....................",
            "....................",
            "#..@...............#",
            "####################");
        w.UnlockWeapon(WeaponKind.GrenadeLauncher);

        var brute = w.SpawnBrute(6 * Tuning.TileSize, 3 * Tuning.TileSize);
        var hitCount = 0;
        w.EnemyHit += (_, _, _, _) => hitCount++;

        w.Tick(new InputSnapshot { Fire = true, AimX = 1, AimY = 0 });
        w.Run(30, Idle);

        Assert.Equal(1, hitCount);
        Assert.Equal(Tuning.BruteHealth - Tuning.GrenadeDamage, brute.Health, 0.01f);
    }

    [Fact]
    public void Grenade_detonation_ignores_already_dead_enemy_in_same_tick()
    {
        var w = Build(
            ".............#......",
            ".............#......",
            ".............#......",
            ".............#......",
            ".............#......",
            ".............#......",
            ".............#......",
            ".............#......",
            ".............#......",
            "..@..........#......",
            "..===........#......",
            "####################");
        w.Run(10, Idle);
        w.UnlockWeapon(WeaponKind.GrenadeLauncher);
        for (var i = 0; i < 4; i++)
            w.ApplyModifier(ModifierKind.GrenadeLauncherFireRate);

        var deadTarget = w.SpawnTurret(730f, 11 * Tuning.TileSize);
        // Pre-damage deadTarget to 10 HP with three AssaultRifle shots (TurretHealth=40, AssaultRifleDamage=10)
        w.Tick(new InputSnapshot { WeaponSlot = 1, AimX = 1, AimY = 0 }); // switch to AssaultRifle
        for (var i = 0; i < 3; i++)
        {
            var dx = deadTarget.X - w.Hunter.X;
            var dy = (deadTarget.Y - deadTarget.Height / 2f) - (w.Hunter.Y - Tuning.HunterHeight / 2f);
            var len = MathF.Sqrt(dx * dx + dy * dy);
            w.Tick(new InputSnapshot { Fire = true, AimX = dx / len, AimY = dy / len });
            w.Run(Tuning.AssaultRifleFireInterval - 1, Idle);
        }
        w.Run(25, Idle); // let shots clear
        Assert.Equal(Tuning.TurretHealth - 3 * Tuning.AssaultRifleDamage, deadTarget.Health, 0.01f);

        var hits = 0;
        w.EnemyHit += (_, _, _, _) => hits++;

        // Tick 0: fire AssaultRifle into wall (slot 0, clears before tick 26)
        w.Tick(new InputSnapshot { Fire = true, AimX = 0.8f, AimY = -0.6f });
        w.Run(Tuning.AssaultRifleFireInterval - 1, Idle);

        // Tick 6: switch to GrenadeLauncher (slot 4) and fire right towards wall at col 13 (X=780) -> slot 1
        w.Tick(new InputSnapshot { WeaponSlot = 4, Fire = true, AimX = 0.98f, AimY = -0.2f });
        w.Run(22, Idle); // now at tick 29; slot 0 is free and grenade cooldown is 0

        // Tick 29: switch to AssaultRifle and shoot deadTarget so it dies on the same tick (t=42) grenade detonates
        var tdx = deadTarget.X - w.Hunter.X;
        var tdy = (deadTarget.Y - deadTarget.Height / 2f) - (w.Hunter.Y - Tuning.HunterHeight / 2f);
        var tlen = MathF.Sqrt(tdx * tdx + tdy * tdy);
        w.Tick(new InputSnapshot { WeaponSlot = 1, Fire = true, AimX = tdx / tlen, AimY = tdy / tlen });
        for (var i = 0; i < 40 && w.BlastEffects.Count == 0; i++)
            w.Tick(Idle);

        Assert.False(deadTarget.Alive);
        Assert.Single(w.BlastEffects);
        Assert.Equal(1, hits);
    }

    [Fact]
    public void Grenade_blast_respects_enemy_half_width_and_vertical_radius_bounds()
    {
        var w = Build(
            "....................",
            "....................",
            "....................",
            "#..@....#..........#",
            "####################");
        w.UnlockWeapon(WeaponKind.GrenadeLauncher);

        var wallX = 8 * Tuning.TileSize; // 480
        var floorY = 4 * Tuning.TileSize; // 240
        // Horizontally just outside GrenadeBlastRadius (130) + TurretWidth/2 (22) = 152, but inside Width*2 (88)
        var horizOutside = w.SpawnTurret(wallX + Tuning.GrenadeBlastRadius + Tuning.TurretWidth / 2f + 10f, floorY);
        // Vertically outside GrenadeBlastRadius at same X as wall impact
        var vertOutside = w.SpawnDrone(wallX, -150f);

        w.Tick(new InputSnapshot { Fire = true, AimX = 1, AimY = 0 });
        for (var i = 0; i < 40 && w.BlastEffects.Count == 0; i++)
            w.Tick(Idle);

        Assert.Single(w.BlastEffects);
        Assert.Equal(Tuning.TurretHealth, horizOutside.Health, 0.01f);
        Assert.Equal(Tuning.DroneHealth, vertOutside.Health, 0.01f);
    }

    [Fact]
    public void Grenade_detonation_at_exact_enemy_center_applies_upward_knockback_and_hit_direction()
    {
        var w = Build(
            "....................",
            "....................",
            "#..@...............#",
            "####################");
        w.UnlockWeapon(WeaponKind.GrenadeLauncher);

        w.Tick(new InputSnapshot { Fire = true, AimX = 1, AimY = 0 });
        var proj = Assert.Single(w.Projectiles, p => p.Active);

        // Place Drone centered at exact grenade position so next tick starts inside box (hitT = 0 -> kLen = 0)
        var drone = w.SpawnDrone(proj.X, proj.Y + Tuning.DroneHeight / 2f);
        var hits = new List<(float X, float Y, float DirX, float DirY)>();
        w.EnemyHit += (x, y, dx, dy) => hits.Add((x, y, dx, dy));

        w.Tick(Idle);

        Assert.Single(hits);
        Assert.Equal(drone.X, hits[0].X, 0.01f);
        Assert.Equal(drone.Y - drone.Height / 2f, hits[0].Y, 0.01f);
        Assert.Equal(0f, hits[0].DirX, 0.01f);
        Assert.Equal(-1f, hits[0].DirY, 0.01f);
        Assert.True(drone.VY < -300f, $"Expected strong upward knockback, got VY={drone.VY}");
    }

    [Fact]
    public void Grenade_off_center_diagonal_detonation_applies_exact_hit_coordinates_and_knockback()
    {
        var w = Build(
            "....................",
            "....................",
            "....................",
            "#..@....#..........#",
            "####################");
        w.UnlockWeapon(WeaponKind.GrenadeLauncher);

        var wallX = 8 * Tuning.TileSize; // 480
        // Drone diagonally up-right from wall impact; Walker diagonally down-right from wall impact (clear of wall [480..540])
        var drone = w.SpawnDrone(wallX + 60f, 3 * Tuning.TileSize + 10f);
        var walker = w.SpawnWalker(580f, 4 * Tuning.TileSize);

        var hits = new List<(float X, float Y, float DirX, float DirY)>();
        w.EnemyHit += (x, y, dx, dy) => hits.Add((x, y, dx, dy));

        w.Tick(new InputSnapshot { Fire = true, AimX = 1, AimY = 0 });
        float dCenterX = 0, dCenterY = 0, wCenterX = 0, wCenterY = 0, wPrevVx = 0;
        for (var i = 0; i < 40 && w.BlastEffects.Count == 0; i++)
        {
            dCenterX = drone.X;
            dCenterY = drone.Y - drone.Height / 2f;
            wCenterX = walker.X;
            wCenterY = walker.Y - walker.Height / 2f;
            wPrevVx = walker.VX;
            w.Tick(Idle);
        }

        var blast = Assert.Single(w.BlastEffects);
        Assert.Equal(2, hits.Count);

        var dkdx = dCenterX - blast.X;
        var dkdy = dCenterY - blast.Y;
        var dkLen = MathF.Sqrt(dkdx * dkdx + dkdy * dkdy);
        Assert.Equal(dCenterX, hits[0].X, 0.01f);
        Assert.Equal(dCenterY, hits[0].Y, 0.01f);
        Assert.Equal(dkdx / dkLen, hits[0].DirX, 0.01f);
        Assert.Equal(dkdy / dkLen, hits[0].DirY, 0.01f);
        Assert.True(drone.VX > 100f);
        Assert.True(drone.VY < -100f);

        var wkdx = wCenterX - blast.X;
        var wkdy = wCenterY - blast.Y;
        var wkLen = MathF.Sqrt(wkdx * wkdx + wkdy * wkdy);
        Assert.Equal(wCenterX, hits[1].X, 0.01f);
        Assert.Equal(wCenterY, hits[1].Y, 0.01f);
        Assert.Equal(wkdx / wkLen, hits[1].DirX, 0.01f);
        Assert.Equal(wkdy / wkLen, hits[1].DirY, 0.01f);
        Assert.Equal(wPrevVx + wkdx / wkLen * Tuning.WalkerHitKnockback, walker.VX, 0.01f);
    }

    [Fact]
    public void Grenade_detonates_on_air_platform_impact_and_damages_nearby_enemies()
    {
        var w = Build(
            "....................",
            "....................",
            "........====........",
            "#..@...............#",
            "####################");
        w.UnlockWeapon(WeaponKind.GrenadeLauncher);

        var platformY = 2 * Tuning.TileSize;
        var enemyOnPlatform = w.SpawnWalker(11.5f * Tuning.TileSize, platformY);

        // Aim upward into the left end of the Air Platform from below (away from the enemy)
        w.Tick(new InputSnapshot { Fire = true, AimX = 0.96f, AimY = -0.28f });
        for (var i = 0; i < 60 && w.Projectiles.Any(p => p.Active); i++)
            w.Tick(Idle);

        Assert.Empty(w.Projectiles.Where(p => p.Active));
        var blast = Assert.Single(w.BlastEffects);
        Assert.True(blast.X < 10f * Tuning.TileSize, $"Expected detonation on left side of platform, got X={blast.X}");
        Assert.True(enemyOnPlatform.Health < Tuning.WalkerHealth);
    }

    [Fact]
    public void Grenade_blast_uses_2_5x_damage_radius_and_1_5x_visual_radius()
    {
        var w = Build(
            "....................",
            "....................",
            "....................",
            "#..@....#..........#",
            "####################");
        w.UnlockWeapon(WeaponKind.GrenadeLauncher);

        var wallX = 8 * Tuning.TileSize; // 480
        var floorY = 4 * Tuning.TileSize; // 240
        // Inside 325 (2.5x * 130) but outside 130: wallX + 300 = 780
        var insideNewRadius = w.SpawnTurret(wallX + 300f, floorY);
        // Outside 325 + TurretWidth/2 (22) = 347
        var outsideNewRadius = w.SpawnTurret(wallX + 360f, floorY);

        w.Tick(new InputSnapshot { Fire = true, AimX = 1, AimY = 0 });
        for (var i = 0; i < 40 && w.BlastEffects.Count == 0; i++)
            w.Tick(Idle);

        var blast = Assert.Single(w.BlastEffects);
        Assert.Equal(195f, blast.Radius, 0.01f);
        Assert.True(insideNewRadius.Health < Tuning.TurretHealth);
        Assert.Equal(Tuning.TurretHealth, outsideNewRadius.Health, 0.01f);
    }
}
