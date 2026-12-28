using Hunter.Sim;
using Xunit;

namespace Hunter.Tests;

public class FlowVisualsTests
{
    [Theory]
    [InlineData(0f, 0, 240, 255)]
    [InlineData(1f / 3f, 110, 255, 90)]
    [InlineData(2f / 3f, 255, 230, 80)]
    [InlineData(1f, 255, 70, 220)]
    [InlineData(-0.5f, 0, 240, 255)]
    [InlineData(1.5f, 255, 70, 220)]
    [InlineData(1f / 6f, 55, 248, 173)]
    public void EvaluateSpectralColor_InterpolatesCyanLimeYellowMagenta(
        float t,
        byte expectedR,
        byte expectedG,
        byte expectedB)
    {
        var (r, g, b) = FlowVisuals.EvaluateSpectralColor(t);

        Assert.InRange(r, (byte)Math.Max(0, expectedR - 1), (byte)Math.Min(255, expectedR + 1));
        Assert.InRange(g, (byte)Math.Max(0, expectedG - 1), (byte)Math.Min(255, expectedG + 1));
        Assert.InRange(b, (byte)Math.Max(0, expectedB - 1), (byte)Math.Min(255, expectedB + 1));
    }

    [Theory]
    [InlineData(0f, 12, 12, 0)]
    [InlineData(0.02f, 12, 12, 0)]
    [InlineData(0.5f, 12, 12, 6)]
    [InlineData(1f, 12, 12, 12)]
    [InlineData(1f, 4, 12, 4)]
    public void ComputeVisibleTrailCount_ScalesWithFlowAndClampsToAvailable(
        float flow,
        int trailCount,
        int maxTrail,
        int expectedVisible)
    {
        var visible = FlowVisuals.ComputeVisibleTrailCount(flow, trailCount, maxTrail);

        Assert.Equal(expectedVisible, visible);
    }

    [Fact]
    public void ComputeTrailStep_FadesAlphaWithAgeAndFlowAlongSpectralGradient()
    {
        var oldest = FlowVisuals.ComputeTrailStep(indexInVisible: 0, visibleCount: 4, flow: 1f);
        var newest = FlowVisuals.ComputeTrailStep(indexInVisible: 3, visibleCount: 4, flow: 1f);
        var halfFlowNewest = FlowVisuals.ComputeTrailStep(indexInVisible: 3, visibleCount: 4, flow: 0.5f);

        Assert.Equal((255, 70, 220), (oldest.R, oldest.G, oldest.B));
        Assert.Equal((0, 240, 255), (newest.R, newest.G, newest.B));
        Assert.True(newest.Alpha > oldest.Alpha);
        Assert.True(newest.Alpha > halfFlowNewest.Alpha);
        Assert.Equal(newest.Alpha * 0.5f, halfFlowNewest.Alpha, precision: 3);
    }

    [Theory]
    [InlineData(0f, false)]
    [InlineData(0.02f, false)]
    [InlineData(0.02f, true)]
    public void ComputeAura_BelowOrAtThreshold_IsNotVisible(float flow, bool isMaxFlow)
    {
        var aura = FlowVisuals.ComputeAura(flow, isMaxFlow, tickCount: 10);

        Assert.False(aura.Visible);
    }

    [Fact]
    public void ComputeAura_AboveThreshold_PulsesAndAmplifiesAtMaxFlow()
    {
        var normal = FlowVisuals.ComputeAura(flow: 1f, isMaxFlow: false, tickCount: 5);
        var maxFlow = FlowVisuals.ComputeAura(flow: 1f, isMaxFlow: true, tickCount: 5);

        Assert.True(normal.Visible);
        Assert.True(maxFlow.Visible);
        Assert.True(maxFlow.SpreadWorldUnits > normal.SpreadWorldUnits);
        Assert.True(maxFlow.Alpha > normal.Alpha);
    }
}
