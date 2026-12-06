using Hunter.Sim;
using static Hunter.Tests.TestRoom;

namespace Hunter.Tests;

public class GrenadeLauncherTests
{
    static void ClearActiveWave(SimulationWorld w)
    {
        for (var i = 0; i < 10; i++)
            w.ApplyModifier(ModifierKind.ShieldCapacity);

        for (var tick = 0; tick < 3600 && !w.IsDraftOpen; tick++)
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
}
