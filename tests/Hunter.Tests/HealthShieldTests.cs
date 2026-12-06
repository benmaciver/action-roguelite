using Hunter.Sim;
using static Hunter.Tests.TestRoom;

namespace Hunter.Tests;

public class HealthShieldTests
{
    static readonly string[] Flat =
    {
        "....................",
        "..@.................",
        "####################",
    };

    static SimulationWorld Landed()
    {
        var w = Build(Flat);
        w.Run(30, Idle);
        return w;
    }

    [Fact]
    public void Hunter_starts_with_full_shield_and_health()
    {
        var w = Landed();
        Assert.Equal(Tuning.MaxShield, w.Hunter.Shield);
        Assert.Equal(Tuning.MaxHealth, w.Hunter.Health);
    }

    [Fact]
    public void Damage_is_absorbed_by_shield_before_health()
    {
        var w = Landed();
        w.DamageHunter(20);
        Assert.Equal(Tuning.MaxShield - 20, w.Hunter.Shield, 0.001);
        Assert.Equal(Tuning.MaxHealth, w.Hunter.Health);
    }

    [Fact]
    public void Damage_beyond_shield_spills_into_health()
    {
        var w = Landed();
        w.DamageHunter(Tuning.MaxShield + 15);
        Assert.Equal(0, w.Hunter.Shield, 0.001);
        Assert.Equal(Tuning.MaxHealth - 15, w.Hunter.Health, 0.001);
    }

    [Fact]
    public void Shield_does_not_recharge_during_the_hit_free_delay()
    {
        var w = Landed();
        w.DamageHunter(30);
        w.Run(Tuning.ShieldRechargeDelayTicks, Idle);
        Assert.Equal(Tuning.MaxShield - 30, w.Hunter.Shield, 0.001);
        w.Tick(Idle);
        Assert.True(w.Hunter.Shield > Tuning.MaxShield - 30);
    }

    [Fact]
    public void Shield_recharges_after_the_delay_up_to_max()
    {
        var w = Landed();
        w.DamageHunter(30);
        w.Run(Tuning.ShieldRechargeDelayTicks + 60, Idle);
        Assert.True(w.Hunter.Shield > Tuning.MaxShield - 30);
        w.Run(60 * 10, Idle);
        Assert.Equal(Tuning.MaxShield, w.Hunter.Shield, 0.001);
    }

    [Fact]
    public void A_new_hit_restarts_the_recharge_delay()
    {
        var w = Landed();
        w.DamageHunter(10);
        w.Run(Tuning.ShieldRechargeDelayTicks - 5, Idle);
        w.Run(Tuning.InvulnerabilityTicks, Idle);
        w.DamageHunter(10);
        var s = w.Hunter.Shield;
        w.Run(Tuning.ShieldRechargeDelayTicks - 1, Idle);
        Assert.Equal(s, w.Hunter.Shield, 0.001);
    }

    [Fact]
    public void Hit_makes_hunter_briefly_invulnerable()
    {
        var w = Landed();
        w.DamageHunter(10);
        Assert.True(w.Hunter.Invulnerable);
        w.DamageHunter(10);
        Assert.Equal(Tuning.MaxShield - 10, w.Hunter.Shield, 0.001);
        w.Run(Tuning.InvulnerabilityTicks, Idle);
        Assert.False(w.Hunter.Invulnerable);
        w.DamageHunter(10);
        Assert.True(w.Hunter.Shield < Tuning.MaxShield - 10);
    }

    [Fact]
    public void Hit_event_is_emitted_for_feedback()
    {
        var w = Landed();
        var hits = 0;
        w.HunterHit += () => hits++;
        w.DamageHunter(10);
        w.DamageHunter(10); // blocked by invulnerability
        Assert.Equal(1, hits);
    }

    [Fact]
    public void Health_reaching_zero_ends_the_run_once()
    {
        var w = Landed();
        var ends = 0;
        w.RunEnded += () => ends++;
        w.DamageHunter(Tuning.MaxShield + Tuning.MaxHealth);
        Assert.Equal(0, w.Hunter.Health);
        Assert.True(w.IsRunOver);
        w.Run(Tuning.InvulnerabilityTicks + 5, Idle);
        w.DamageHunter(10);
        Assert.Equal(1, ends);
    }

    static readonly string[] Pit =
    {
        "....................",
        "....................",
        "..@.................",
        "#####.....##########",
    };

    [Fact]
    public void Falling_into_a_pit_deals_minor_damage_and_returns_hunter_to_safe_ground()
    {
        var w = Build(Pit);
        w.Run(30, Idle);
        var safeX = w.Hunter.X;
        w.Run(25, Right); // run off the ledge at col 4
        w.Run(180, Idle); // fall and get respawned
        Assert.Equal(Tuning.MaxShield - Tuning.PitDamage, w.Hunter.Shield, 0.001);
        Assert.False(w.IsRunOver);
        Assert.True(w.Hunter.X < 5 * 60 && w.Hunter.X >= safeX - 1);
        Assert.True(w.Hunter.Y <= 3 * 60 + 0.01);
        w.Run(60, Idle);
        Assert.True(w.Hunter.Grounded);
    }

    [Fact]
    public void Pit_fall_is_not_lethal_when_it_would_exceed_health_only_by_damage_rules()
    {
        var w = Build(Pit);
        w.Run(30, Idle);
        w.DamageHunter(Tuning.MaxShield + Tuning.MaxHealth - 1);
        w.Run(Tuning.InvulnerabilityTicks, Idle);
        w.Run(25, Right); // run off the ledge at col 4
        w.Run(120, Idle);
        Assert.True(w.IsRunOver); // minor damage still counts
    }

    [Fact]
    public void Zero_damage_does_not_trigger_hit_or_invulnerability()
    {
        var w = Landed();
        var hits = 0;
        w.HunterHit += () => hits++;
        w.DamageHunter(0);
        Assert.Equal(0, hits);
        Assert.False(w.Hunter.Invulnerable);
        Assert.Equal(Tuning.MaxShield, w.Hunter.Shield);
    }

    [Fact]
    public void Falling_into_a_pit_deals_damage_while_invulnerable_and_respawns_grounded()
    {
        var w = Build(Pit);
        w.Run(30, Idle);
        w.Run(22, Right); // near the ledge
        w.DamageHunter(10); // invulnerable for 60 ticks
        Assert.True(w.Hunter.Invulnerable);

        w.Run(10, Right); // walk off the ledge while still invulnerable
        var respawned = false;
        for (var i = 0; i < 60; i++)
        {
            var prevY = w.Hunter.Y;
            w.Tick(Idle);
            if (prevY > 4 * Tuning.TileSize && w.Hunter.Y <= 3 * Tuning.TileSize + 0.01f)
            {
                respawned = true;
                Assert.True(w.Hunter.Grounded, "hunter should be grounded immediately on pit respawn");
                break;
            }
        }

        Assert.True(respawned, "hunter should have fallen into the pit and respawned");
        Assert.True(w.Hunter.Invulnerable);
        Assert.Equal(Tuning.MaxShield - 10 - Tuning.PitDamage, w.Hunter.Shield, 0.001);
    }

    [Fact]
    public void Pit_damage_does_not_trigger_at_exact_bottom_boundary()
    {
        // Height = 8 => bottom = 9 * 60 = 540. Falling from row 1 (Y = 120) hits Y == 540.0f at tick 35.
        var w = Build(
            "..........",
            "..@.......",
            "..........",
            "..........",
            "..........",
            "..........",
            "..........",
            "..........");
        w.Run(35, Idle);
        Assert.Equal((w.Map.Height + 1) * Tuning.TileSize, w.Hunter.Y);
        Assert.Equal(Tuning.MaxShield, w.Hunter.Shield);
        w.Tick(Idle);
        Assert.Equal(Tuning.MaxShield - Tuning.PitDamage, w.Hunter.Shield, 0.001);
    }
}
