using Hunter.Sim;

namespace Hunter.Tests;

public class HudBarMathTests
{
    [Fact]
    public void ScaledWidth_returns_baseWidth_when_capacity_is_unchanged()
    {
        Assert.Equal(300, HudBarMath.ScaledWidth(300, 50f, 50f, 1840));
    }

    [Fact]
    public void ScaledWidth_grows_proportionally_with_capacity_increases()
    {
        Assert.Equal(450, HudBarMath.ScaledWidth(300, 75f, 50f, 1840));
        Assert.Equal(600, HudBarMath.ScaledWidth(300, 100f, 50f, 1840));
    }

    [Fact]
    public void ScaledWidth_clamps_to_maxWidth_and_handles_zero_base()
    {
        Assert.Equal(1840, HudBarMath.ScaledWidth(300, 500f, 50f, 1840));
        Assert.Equal(0, HudBarMath.ScaledWidth(300, 50f, 0f, 1840));
        Assert.Equal(0, HudBarMath.ScaledWidth(300, 0f, 50f, 1840));
    }
}
