using Hunter.Sim;
using static Hunter.Tests.TestRoom;

namespace Hunter.Tests;

public class FlowTests
{
    static readonly string[] Flat =
    {
        "........................................",
        "........................................",
        "..@.....................................",
        "########################################",
    };

    [Fact]
    public void Flow_starts_at_zero_and_rises_with_movement_speed()
    {
        var w = Build(Flat);
        w.Run(10, Idle);
        Assert.Equal(0f, w.Hunter.Flow);

        w.Tick(Right); // VX reaches ~FlowMinMoveSpeed (100 px/s) on tick 1
        Assert.True(w.Hunter.Flow > 0f, "moving at minimum Flow speed should build Flow");

        // Exact FlowMinMoveSpeed (100f) via MoveX = 100f / RunSpeed
        var wExact = Build(Flat);
        wExact.Run(10, Idle);
        wExact.Tick(new InputSnapshot { MoveX = Tuning.FlowMinMoveSpeed / Tuning.RunSpeed });
        Assert.Equal(Tuning.FlowMinMoveSpeed, wExact.Hunter.VX);
        Assert.True(wExact.Hunter.Flow > 0f, "exact FlowMinMoveSpeed should build Flow");

        w.Run(59, Right);
        Assert.True(w.Hunter.Flow > 0f, "running should build Flow");
        Assert.True(w.Hunter.Flow <= 1f, "Flow must not exceed 100%");
    }

    [Fact]
    public void Flow_decays_when_still_and_rises_with_airtime()
    {
        var w = Build(Flat);
        w.Run(60, Right);
        var afterRun = w.Hunter.Flow;

        w.Run(60, Idle);
        Assert.True(w.Hunter.Flow < afterRun, "standing still should decay Flow");
        var afterDecay = w.Hunter.Flow;

        // Jump straight up with no horizontal input: airtime alone should raise Flow
        w.Tick(Jump);
        w.Run(20, new InputSnapshot { JumpHeld = true });
        Assert.True(w.Hunter.Flow > afterDecay, "airtime should build Flow even without horizontal speed");
    }

    [Fact]
    public void Wall_kick_grants_an_immediate_flow_boost()
    {
        var shaft = new[]
        {
            "#........#",
            "#........#",
            "#........#",
            "#........#",
            "#...@....#",
            "##########",
        };
        var w = Build(shaft);
        w.Run(5, Idle);
        // Jump and move left to touch the left wall
        w.Tick(Jump);
        var moveLeftHeld = new InputSnapshot { MoveX = -1, JumpHeld = true };
        for (var i = 0; i < 40 && w.Hunter.X > 60 + Tuning.HunterWidth / 2 + 0.5f; i++)
            w.Tick(moveLeftHeld);
        w.Tick(Left); // release jump so next Jump is a fresh press

        var beforeKick = w.Hunter.Flow;
        w.Tick(Jump); // wall-kick off the left wall
        var gainOnKick = w.Hunter.Flow - beforeKick;
        Assert.True(gainOnKick >= Tuning.FlowWallKickBonus * 0.9f,
            $"expected immediate wall-kick Flow boost, got {gainOnKick}");
    }

    [Fact]
    public void Higher_flow_increases_weapon_damage_and_reload_speed()
    {
        var w = Build(Flat);
        w.Run(180, Right);
        Assert.True(w.Hunter.Flow > 0.5f);

        var runAndShoot = new InputSnapshot { MoveX = 1, Fire = true, AimX = 1 };
        w.Tick(runAndShoot);
        var proj = Assert.Single(w.Projectiles, p => p.Active);
        Assert.True(proj.Damage > Tuning.AssaultRifleDamage, "high Flow should scale projectile damage");

        var startShots = w.ShotsFired;
        w.Run(Tuning.AssaultRifleFireInterval * 6, runAndShoot);
        Assert.True(w.ShotsFired - startShots > 6, "high Flow should increase fire/reload rate");
    }

    [Fact]
    public void Taking_a_hit_causes_a_small_flow_loss()
    {
        var w = Build(Flat);
        w.Run(180, Right);
        var beforeHit = w.Hunter.Flow;
        Assert.True(beforeHit > 0.3f);

        w.DamageHunter(10);
        Assert.True(w.Hunter.Flow < beforeHit, "hit should reduce Flow");
        Assert.True(w.Hunter.Flow > 0f, "hit should cause only a small Flow loss, not a full reset");

        var afterHit = w.Hunter.Flow;
        w.DamageHunter(10); // blocked by invulnerability
        Assert.Equal(afterHit, w.Hunter.Flow);
    }

    [Fact]
    public void Flow_freeze_hook_holds_flow_constant()
    {
        var w = Build(Flat);
        w.Run(120, Right);
        var frozenFlow = w.Hunter.Flow;
        Assert.True(frozenFlow > 0f);

        w.FlowFrozen = true;
        w.Run(60, Idle);
        Assert.Equal(frozenFlow, w.Hunter.Flow);

        w.Run(60, Right);
        Assert.Equal(frozenFlow, w.Hunter.Flow);

        w.DamageHunter(10);
        Assert.Equal(frozenFlow, w.Hunter.Flow);

        w.FlowFrozen = false;
        w.Run(60, Idle);
        Assert.True(w.Hunter.Flow < frozenFlow, "unfreezing should resume normal decay");
    }

    [Fact]
    public void Shot_pitch_and_volume_scale_with_flow_and_caps_at_max_flow()
    {
        var w = Build(Flat);
        var shots = new List<(float Pitch, float Volume)>();
        w.ShotFired += (p, v) => shots.Add((p, v));

        w.Tick(new InputSnapshot { Fire = true, AimX = 1 });
        Assert.Single(shots);
        Assert.False(w.Hunter.IsMaxFlow);

        for (var i = 0; i < 4; i++)
        {
            w.Run(120, Right);
            w.Run(120, Left);
        }
        Assert.Equal(1f, w.Hunter.Flow);
        Assert.True(w.Hunter.IsMaxFlow);

        w.Tick(new InputSnapshot { MoveX = 1, Fire = true, AimX = 1 });
        Assert.Equal(2, shots.Count);
        Assert.True(shots[1].Pitch > shots[0].Pitch, "shot pitch should increase with Flow");
        Assert.True(shots[1].Volume > shots[0].Volume, "shot volume should increase with Flow");
        Assert.InRange(shots[1].Pitch, -1f, 1f);
        Assert.InRange(shots[1].Volume, 0f, 1f);
    }

    [Fact]
    public void Flow_decays_by_0_40_per_second_when_stationary()
    {
        var w = Build(Flat);
        w.Run(180, Right);
        w.Run(30, Idle); // let VX settle to 0
        var before = w.Hunter.Flow;
        Assert.True(before > 0.5f);

        w.Run(60, Idle); // 1 second at 60 Hz
        Assert.Equal(0.40f, before - w.Hunter.Flow, 0.01f);
    }

    [Fact]
    public void Taking_a_hit_reduces_flow_by_0_30()
    {
        var w = Build(Flat);
        w.Run(180, Right);
        var before = w.Hunter.Flow;
        Assert.True(before > 0.5f);

        w.DamageHunter(10);
        Assert.Equal(0.30f, before - w.Hunter.Flow, 0.001f);
    }
}
