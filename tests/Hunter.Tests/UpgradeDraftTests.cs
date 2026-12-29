using Hunter.Sim;
using static Hunter.Tests.TestRoom;

namespace Hunter.Tests;

public class UpgradeDraftTests
{
    static void ClearWaveOnly(SimulationWorld w)
    {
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
        }
    }

    static void WalkToPortalToOpenDraft(SimulationWorld w)
    {
        for (var tick = 0; tick < 3600 && !w.IsDraftOpen; tick++)
        {
            w.Tick(new InputSnapshot
            {
                MoveX = w.Hunter.X < w.PortalPosition.X ? 1 : -1,
                JumpHeld = tick % 16 < 8,
            });
        }
    }

    static void ClearActiveWave(SimulationWorld w)
    {
        ClearWaveOnly(w);
        if (w.IsPortalOpen)
            WalkToPortalToOpenDraft(w);
    }

    [Fact]
    public void Portal_enter_opens_paused_draft_with_three_distinct_choices_and_frozen_flow()
    {
        var room = RoomGenerator.Generate(seed: 202);
        var w = new SimulationWorld(room.Map, room.Spawn, seed: 202, portal: room.Portal);
        IReadOnlyList<ModifierKind>? openedChoices = null;
        w.DraftOpened += choices => openedChoices = choices;

        w.StartWave();
        ClearWaveOnly(w);

        Assert.True(w.IsWaveCleared);
        Assert.True(w.IsPortalOpen);
        Assert.False(w.IsDraftOpen);
        Assert.True(w.FlowFrozen);
        Assert.Null(openedChoices);

        WalkToPortalToOpenDraft(w);

        Assert.True(w.IsPortalOpen);
        Assert.True(w.IsDraftOpen);
        Assert.True(w.FlowFrozen);
        Assert.NotNull(openedChoices);
        Assert.Equal(3, w.DraftChoices.Count);
        Assert.Equal(3, w.DraftChoices.Distinct().Count());
        Assert.Equal(w.DraftChoices, openedChoices);

        // Simulation is paused and Flow is frozen while draft is open
        var pausedTick = w.TickCount;
        var pausedX = w.Hunter.X;
        var pausedY = w.Hunter.Y;
        var pausedFlow = w.Hunter.Flow;
        var pausedShots = w.ShotsFired;
        var pausedSurvival = w.SurvivalTimeSeconds;

        w.Run(30, new InputSnapshot { MoveX = 1, JumpHeld = true, Fire = true, AimX = 1 });

        Assert.Equal(pausedTick, w.TickCount);
        Assert.Equal(pausedX, w.Hunter.X);
        Assert.Equal(pausedY, w.Hunter.Y);
        Assert.Equal(pausedFlow, w.Hunter.Flow);
        Assert.Equal(pausedShots, w.ShotsFired);
        Assert.Equal(pausedSurvival, w.SurvivalTimeSeconds);

        // Selecting a choice closes the draft and records the modifier stack
        var chosen = w.DraftChoices[1];
        w.SelectDraftChoice(1);

        Assert.False(w.IsDraftOpen);
        Assert.False(w.IsPortalOpen);
        Assert.Empty(w.DraftChoices);
        Assert.Equal(1, w.GetModifierStacks(chosen));
    }

    [Fact]
    public void Portal_opens_on_wave_clear_freezes_flow_until_draft_resolved_and_loads_next_wave_room()
    {
        var room1 = RoomGenerator.Generate(seed: 202);
        var w = new SimulationWorld(room1.Map, room1.Spawn, seed: 202, portal: room1.Portal);
        Assert.False(w.IsPortalOpen);

        w.StartWave();
        ClearWaveOnly(w);

        Assert.True(w.IsPortalOpen);
        Assert.False(w.IsDraftOpen);
        Assert.Equal(room1.Portal, w.PortalPosition);
        Assert.True(w.PortalPosition.X > room1.Map.Width * Tuning.TileSize * 0.9f);
        Assert.True(w.FlowFrozen);

        var flowAfterWaveClear = w.Hunter.Flow;
        w.Run(30, Idle);
        Assert.Equal(flowAfterWaveClear, w.Hunter.Flow);

        var transitionedWave = 0;
        w.RoomTransitioned += wave => transitionedWave = wave;

        // Walk/jump right to reach the portal at the right end of the room
        WalkToPortalToOpenDraft(w);

        Assert.True(w.IsPortalOpen);
        Assert.True(w.IsDraftOpen);
        Assert.True(w.FlowFrozen);
        Assert.Equal(0, transitionedWave);
        Assert.Same(room1.Map, w.Map);

        var chosen = w.DraftChoices[0];
        w.SelectDraftChoice(0);

        Assert.False(w.IsDraftOpen);
        Assert.False(w.IsPortalOpen);
        Assert.False(w.FlowFrozen);
        Assert.False(w.Hunter.Grounded);
        Assert.Empty(w.EnemyProjectiles.Where(p => p.Active));
        Assert.Equal(2, w.WaveNumber);
        Assert.Equal(2, transitionedWave);
        Assert.True(w.IsWaveActive);
        Assert.False(w.IsWaveCleared);
        Assert.NotSame(room1.Map, w.Map);
        Assert.True(w.Hunter.X < 4 * Tuning.TileSize, $"hunter should spawn on left of new room, got X={w.Hunter.X}");
        Assert.Equal(1, w.GetModifierStacks(chosen));
    }

    [Fact]
    public void Default_portal_position_is_placed_near_right_edge_of_map()
    {
        var w = Build(
            "........",
            "..@.....",
            "########");
        Assert.Equal((w.Map.Width - 1.5f) * Tuning.TileSize, w.PortalPosition.X);
        Assert.Equal(2 * Tuning.TileSize, w.PortalPosition.Y);
    }

    [Fact]
    public void SelectDraftChoice_validates_state_and_index_bounds()
    {
        var room = RoomGenerator.Generate(seed: 202);
        var w = new SimulationWorld(room.Map, room.Spawn, seed: 202, portal: room.Portal);

        Assert.Throws<InvalidOperationException>(() => w.SelectDraftChoice(0));

        w.StartWave();
        ClearActiveWave(w);

        Assert.Throws<ArgumentOutOfRangeException>(() => w.SelectDraftChoice(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => w.SelectDraftChoice(3));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void Portal_triggers_at_exact_horizontal_and_vertical_boundaries(int boundaryCase)
    {
        var map = TileMap.Parse(new[]
        {
            "#..................#",
            "#..................#",
            "#.@................#",
            "####################",
        }, out var spawn);

        var wallRightEdge = Tuning.TileSize;
        var hunterWallX = wallRightEdge + Tuning.HunterWidth / 2f;
        var floorY = 3 * Tuning.TileSize;
        var portal = boundaryCase switch
        {
            0 => (hunterWallX + Tuning.PortalRadius + Tuning.HunterWidth / 2f, floorY),
            1 => (hunterWallX, floorY + Tuning.PortalHeight),
            _ => (hunterWallX, floorY - Tuning.HunterHeight),
        };

        var w = new SimulationWorld(map, spawn, seed: 7, portal: portal);
        w.StartWave();

        for (var tick = 0; tick < 3600 && !w.IsDraftOpen; tick++)
        {
            var input = Left;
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
                        MoveX = -1,
                        AimX = dx / len,
                        AimY = dy / len,
                        Fire = true,
                    };
                }
            }
            w.Tick(input);
        }

        Assert.True(w.IsDraftOpen);
        Assert.True(w.IsPortalOpen);
        Assert.Equal(hunterWallX, w.Hunter.X, 0.001);
        Assert.Equal(floorY, w.Hunter.Y, 0.001);

        w.SelectDraftChoice(0);
        Assert.False(w.IsDraftOpen);
        Assert.False(w.IsPortalOpen);
        Assert.False(w.Hunter.Grounded);
        Assert.Empty(w.Projectiles.Where(p => p.Active));
        Assert.Empty(w.EnemyProjectiles.Where(p => p.Active));
        Assert.Equal(2, w.WaveNumber);
    }

    [Fact]
    public void UnlockShotgun_modifier_unlocks_and_equips_shotgun()
    {
        var w = Build(
            "....................",
            "..@.................",
            "####################");

        Assert.False(w.IsWeaponUnlocked(WeaponKind.Shotgun));
        Assert.Equal(WeaponKind.AssaultRifle, w.ActiveWeapon);

        w.ApplyModifier(ModifierKind.UnlockShotgun);

        Assert.True(w.IsWeaponUnlocked(WeaponKind.Shotgun));
        Assert.Equal(WeaponKind.Shotgun, w.ActiveWeapon);
    }

    [Fact]
    public void UnlockShotgun_is_offered_when_locked_and_excluded_once_unlocked()
    {
        var map = TileMap.Parse(new[]
        {
            "........................................",
            "........................................",
            "........................................",
            "#...................@..................#",
            "########################################",
        }, out var spawn);

        var sawUnlockWhenLocked = false;
        for (var seed = 1; seed <= 30; seed++)
        {
            var lockedWorld = new SimulationWorld(map, spawn, seed: seed);
            lockedWorld.StartWave();
            ClearActiveWave(lockedWorld);
            Assert.True(lockedWorld.IsDraftOpen);
            if (lockedWorld.DraftChoices.Contains(ModifierKind.UnlockShotgun))
            {
                sawUnlockWhenLocked = true;
                var idx = lockedWorld.DraftChoices.ToList().IndexOf(ModifierKind.UnlockShotgun);
                lockedWorld.SelectDraftChoice(idx);
                Assert.True(lockedWorld.IsWeaponUnlocked(WeaponKind.Shotgun));
                Assert.Equal(WeaponKind.Shotgun, lockedWorld.ActiveWeapon);
            }

            var unlockedWorld = new SimulationWorld(map, spawn, seed: seed);
            unlockedWorld.ApplyModifier(ModifierKind.UnlockShotgun);
            unlockedWorld.Tick(new InputSnapshot { WeaponSlot = 1 });
            unlockedWorld.StartWave();
            ClearActiveWave(unlockedWorld);
            Assert.True(unlockedWorld.IsDraftOpen);
            Assert.DoesNotContain(ModifierKind.UnlockShotgun, unlockedWorld.DraftChoices);
        }

        Assert.True(sawUnlockWhenLocked, "Expected UnlockShotgun to be offered in Upgrade Draft when Shotgun is locked.");
    }

    [Fact]
    public void Per_weapon_modifiers_are_only_offered_for_unlocked_weapons()
    {
        var map = TileMap.Parse(new[]
        {
            "........................................",
            "........................................",
            "........................................",
            "#...................@..................#",
            "########################################",
        }, out var spawn);

        var lockedWeaponStats = new[]
        {
            ModifierKind.ShotgunDamage,
            ModifierKind.ShotgunFireRate,
            ModifierKind.ShotgunProjectileSpeed,
            ModifierKind.SniperRifleDamage,
            ModifierKind.SniperRifleFireRate,
            ModifierKind.SniperRifleProjectileSpeed,
            ModifierKind.GrenadeLauncherDamage,
            ModifierKind.GrenadeLauncherFireRate,
            ModifierKind.GrenadeLauncherProjectileSpeed,
        };

        var sawAssaultStat = false;
        for (var seed = 1; seed <= 40; seed++)
        {
            var w = new SimulationWorld(map, spawn, seed: seed);
            w.StartWave();
            ClearActiveWave(w);
            Assert.True(w.IsDraftOpen);

            foreach (var choice in w.DraftChoices)
            {
                Assert.DoesNotContain(choice, lockedWeaponStats);
                if (choice is ModifierKind.AssaultRifleDamage
                    or ModifierKind.AssaultRifleFireRate
                    or ModifierKind.AssaultRifleProjectileSpeed)
                    sawAssaultStat = true;
            }
        }
        Assert.True(sawAssaultStat, "Expected AssaultRifle stat modifiers to be offered at run start.");

        var sawShotgunStat = false;
        var sawSniperRifleStat = false;
        var sawGrenadeStat = false;
        for (var seed = 1; seed <= 60; seed++)
        {
            var w = new SimulationWorld(map, spawn, seed: seed);
            w.ApplyModifier(ModifierKind.UnlockShotgun);
            w.ApplyModifier(ModifierKind.UnlockSniperRifle);
            w.ApplyModifier(ModifierKind.UnlockGrenadeLauncher);
            w.StartWave();
            ClearActiveWave(w);

            foreach (var choice in w.DraftChoices)
            {
                if (choice is ModifierKind.ShotgunDamage or ModifierKind.ShotgunFireRate or ModifierKind.ShotgunProjectileSpeed)
                    sawShotgunStat = true;
                if (choice is ModifierKind.SniperRifleDamage or ModifierKind.SniperRifleFireRate or ModifierKind.SniperRifleProjectileSpeed)
                    sawSniperRifleStat = true;
                if (choice is ModifierKind.GrenadeLauncherDamage or ModifierKind.GrenadeLauncherFireRate or ModifierKind.GrenadeLauncherProjectileSpeed)
                    sawGrenadeStat = true;
            }
        }

        Assert.True(sawShotgunStat, "Expected Shotgun stat modifiers to be offered once Shotgun is unlocked.");
        Assert.True(sawSniperRifleStat, "Expected SniperRifle stat modifiers to be offered once SniperRifle is unlocked.");
        Assert.True(sawGrenadeStat, "Expected GrenadeLauncher stat modifiers to be offered once GrenadeLauncher is unlocked.");
    }

    [Fact]
    public void OpenDraft_can_offer_non_weapon_modifiers()
    {
        var map = TileMap.Parse(new[]
        {
            "........................................",
            "........................................",
            "........................................",
            "#...................@..................#",
            "########################################",
        }, out var spawn);

        var offeredGroups = new HashSet<ModifierGroup>();
        for (var seed = 1; seed <= 40; seed++)
        {
            var w = new SimulationWorld(map, spawn, seed: seed);
            w.StartWave();
            ClearActiveWave(w);
            Assert.True(w.IsDraftOpen);

            foreach (var choice in w.DraftChoices)
                offeredGroups.Add(ModifierCatalog.GetGroup(choice));
        }

        Assert.Contains(ModifierGroup.Flow, offeredGroups);
        Assert.Contains(ModifierGroup.Survival, offeredGroups);
        Assert.Contains(ModifierGroup.Mobility, offeredGroups);
    }

    [Fact]
    public void Entering_portal_clears_active_blast_effects()
    {
        var map = TileMap.Parse(new[]
        {
            "#..................#",
            "#..................#",
            "#.@................#",
            "####################",
        }, out var spawn);

        var hunterWallX = Tuning.TileSize + Tuning.HunterWidth / 2f;
        var floorY = 3 * Tuning.TileSize;
        var portal = (hunterWallX + Tuning.PortalRadius + Tuning.HunterWidth / 2f + Tuning.TileSize, floorY);
        var w = new SimulationWorld(map, spawn, seed: 7, portal: portal);
        w.StartWave();

        for (var tick = 0; tick < 3600 && !w.IsWaveCleared; tick++)
        {
            var input = Left;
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
                        MoveX = -1,
                        AimX = dx / len,
                        AimY = dy / len,
                        Fire = true,
                    };
                }
            }
            w.Tick(input);
        }

        Assert.True(w.IsPortalOpen);
        Assert.False(w.IsDraftOpen);

        w.UnlockWeapon(WeaponKind.GrenadeLauncher);
        w.Run(Tuning.AssaultRifleFireInterval, Idle);
        w.Tick(new InputSnapshot { Fire = true, AimX = 1f, AimY = 0.5f });
        for (var tick = 0; tick < 30 && w.BlastEffects.Count == 0; tick++)
            w.Tick(Idle);

        Assert.NotEmpty(w.BlastEffects);
        Assert.True(w.BlastEffects[0].TicksRemaining > 5);

        for (var tick = 0; tick < 120 && !w.IsDraftOpen; tick++)
        {
            Assert.NotEmpty(w.BlastEffects);
            w.Tick(Right);
        }

        Assert.True(w.IsPortalOpen);
        Assert.True(w.IsDraftOpen);
        w.SelectDraftChoice(0);
        Assert.False(w.IsPortalOpen);
        Assert.Equal(2, w.WaveNumber);
        Assert.Empty(w.BlastEffects);
    }
}
