using Hunter.Sim;
using static Hunter.Tests.TestRoom;

namespace Hunter.Tests;

public class AimTests
{
    static readonly string[] Open =
    {
        "....................",
        "..@.................",
        "####################",
    };

    [Theory]
    [InlineData(100, 0, 1, 0)]
    [InlineData(-5, 0, -1, 0)]
    [InlineData(0, -30, 0, -1)]
    [InlineData(0, 2, 0, 1)]
    [InlineData(300, -400, 0.6, -0.8)]
    [InlineData(-3, 4, -0.6, 0.8)]
    public void Aim_vector_is_unit_length_toward_the_mouse_in_every_direction(float ax, float ay, double ex, double ey)
    {
        var w = Build(Open);
        w.Tick(new InputSnapshot { AimX = ax, AimY = ay });
        Assert.Equal(ex, w.Aim.X, 0.001);
        Assert.Equal(ey, w.Aim.Y, 0.001);
    }

    [Fact]
    public void Unaimed_input_keeps_the_previous_aim()
    {
        var w = Build(Open);
        w.Tick(new InputSnapshot { AimX = -1, AimY = 0 });
        w.Tick(Idle);
        Assert.Equal(-1, w.Aim.X, 0.001);
    }
}
