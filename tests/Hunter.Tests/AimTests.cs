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

    [Fact]
    public void SimulationWorld_Aim_defaults_right_and_stays_consistent_across_router_device_switches()
    {
        var w = Build(Open);
        var router = new InputRouter();

        Assert.Equal(1f, w.Aim.X, 0.001);
        Assert.Equal(0f, w.Aim.Y, 0.001);

        // Aim up-left with mouse
        w.Tick(router.Update(new RawGameplayInput
        {
            MouseScreenX = 100,
            MouseScreenY = 100,
            MouseWorldDeltaX = -30f,
            MouseWorldDeltaY = -40f,
        }));
        Assert.Equal(-0.6f, w.Aim.X, 0.001);
        Assert.Equal(-0.8f, w.Aim.Y, 0.001);

        // Switch to gamepad aiming straight down
        w.Tick(router.Update(new RawGameplayInput
        {
            MouseScreenX = 100,
            MouseScreenY = 100,
            PadRightStickY = 0.8f,
        }));
        Assert.Equal(0f, w.Aim.X, 0.001);
        Assert.Equal(1f, w.Aim.Y, 0.001);

        // Switch back to mouse with zero world delta -> SimulationWorld.Aim retains last aim
        w.Tick(router.Update(new RawGameplayInput
        {
            MouseScreenX = 101,
            MouseScreenY = 100,
            MouseWorldDeltaX = 0f,
            MouseWorldDeltaY = 0f,
        }));
        Assert.Equal(0f, w.Aim.X, 0.001);
        Assert.Equal(1f, w.Aim.Y, 0.001);
    }
}
