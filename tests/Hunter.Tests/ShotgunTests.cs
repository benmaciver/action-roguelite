using Hunter.Sim;
using static Hunter.Tests.TestRoom;

namespace Hunter.Tests;

public class ShotgunTests
{
    static readonly string[] Corridor =
    {
        "........................................",
        "........................................",
        "#..@...................................#",
        "########################################",
    };

    static InputSnapshot Shoot(float ax, float ay) => new() { Fire = true, AimX = ax, AimY = ay };

    [Fact]
    public void Shotgun_fires_multiple_pellets_in_a_tight_spread_cone_tagged_as_shotgun()
    {
        var w = Build(Corridor);
        w.UnlockWeapon(WeaponKind.Shotgun);

        w.Tick(Shoot(1, 0));

        var pellets = w.Projectiles.Where(p => p.Active).ToList();
        Assert.Equal(1, w.ShotsFired);
        Assert.Equal(Tuning.ShotgunPelletCount, pellets.Count);
        Assert.True(pellets.Count >= 4);
        Assert.All(pellets, p =>
        {
            Assert.Equal(WeaponKind.Shotgun, p.WeaponKind);
            Assert.True(p.VX > 0);
            Assert.True(p.Damage < Tuning.AssaultRifleDamage);
            var angle = MathF.Abs(MathF.Atan2(p.VY, p.VX));
            Assert.True(angle <= Tuning.ShotgunSpreadRad / 2f + 0.001f, $"Pellet angle {angle} exceeded spread cone.");
        });

        Assert.Contains(pellets, p => p.VY < -1f);
        Assert.Contains(pellets, p => p.VY > 1f);
        Assert.Equal(pellets.Count, pellets.Select(p => MathF.Round(p.VY, 2)).Distinct().Count());
    }

    [Fact]
    public void Shotgun_outer_pellets_match_half_spread_angle()
    {
        var w = Build(Corridor);
        w.UnlockWeapon(WeaponKind.Shotgun);

        w.Tick(Shoot(1, 0));

        var angles = w.Projectiles
            .Where(p => p.Active)
            .Select(p => MathF.Atan2(p.VY, p.VX))
            .ToList();

        Assert.Equal(-Tuning.ShotgunSpreadRad / 2f, angles.Min(), 0.001f);
        Assert.Equal(Tuning.ShotgunSpreadRad / 2f, angles.Max(), 0.001f);
    }

    [Theory]
    [InlineData(0f, -1f)]
    [InlineData(1f, -1f)]
    public void Shotgun_pellets_spread_symmetrically_around_vertical_and_diagonal_aim(float aimX, float aimY)
    {
        var w = Build(Corridor);
        w.UnlockWeapon(WeaponKind.Shotgun);

        w.Tick(Shoot(aimX, aimY));

        var pellets = w.Projectiles.Where(p => p.Active).ToList();
        Assert.Equal(Tuning.ShotgunPelletCount, pellets.Count);

        var aimAngle = MathF.Atan2(aimY, aimX);
        var angles = pellets.Select(p => MathF.Atan2(p.VY, p.VX)).OrderBy(a => a).ToList();
        Assert.Equal(aimAngle - Tuning.ShotgunSpreadRad / 2f, angles.First(), 0.001f);
        Assert.Equal(aimAngle + Tuning.ShotgunSpreadRad / 2f, angles.Last(), 0.001f);

        Assert.All(pellets, p =>
        {
            Assert.True(p.VY < 0f);
            if (aimX > 0f)
                Assert.True(p.VX > 0f);
            Assert.Equal(Tuning.ShotgunPelletSpeed, MathF.Sqrt(p.VX * p.VX + p.VY * p.VY), 0.1f);
        });

        if (aimX == 0f)
        {
            Assert.Equal(-pellets.Max(p => p.VX), pellets.Min(p => p.VX), 0.01f);
            Assert.True(pellets.Max(p => p.VX) > 1f);
        }
    }

    [Fact]
    public void Shotgun_fires_at_a_slower_interval_than_assault_rifle()
    {
        Assert.True(Tuning.ShotgunFireInterval > Tuning.AssaultRifleFireInterval);

        var w = Build(Corridor);
        w.UnlockWeapon(WeaponKind.Shotgun);

        w.Run(Tuning.AssaultRifleFireInterval * 4, Shoot(1, 0));
        Assert.Equal(1, w.ShotsFired);

        var w2 = Build(Corridor);
        w2.UnlockWeapon(WeaponKind.Shotgun);
        w2.Run(Tuning.ShotgunFireInterval * 2, Shoot(1, 0));
        Assert.Equal(2, w2.ShotsFired);
    }

    [Fact]
    public void Shotgun_pellets_deal_burst_damage_to_a_close_walker()
    {
        var w = Build(Corridor);
        w.UnlockWeapon(WeaponKind.Shotgun);
        var walker = w.SpawnWalker(w.Hunter.X + 120f, w.Hunter.Y);

        w.Tick(Shoot(1, 0));
        w.Run(10, new InputSnapshot { AimX = 1 });

        Assert.False(walker.Alive);
    }
}
