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
        w.Run(Tuning.ShieldRechargeDelayTicks - 1, Idle);
        Assert.Equal(Tuning.MaxShield - 30, w.Hunter.Shield, 0.001);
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
}
