using Hunter.Sim;
using Xunit;

namespace Hunter.Tests;

public class HunterSpritePoseTests
{
    [Theory]
    [InlineData(-1f, 0L, "jump", 0)]
    [InlineData(-350f, 6L, "jump", 1)]
    [InlineData(-100f, 23L, "jump", 3)]
    [InlineData(-100f, 24L, "jump", 0)]
    [InlineData(0f, 0L, "fall", 0)]
    [InlineData(240f, 6L, "fall", 1)]
    [InlineData(240f, 12L, "fall", 2)]
    [InlineData(240f, 18L, "fall", 0)]
    public void Select_Airborne_ReturnsJumpOrFall(float vy, long tickCount, string expectedTag, int expectedFrame)
    {
        var selection = HunterSpritePose.Select(
            grounded: false,
            vx: 150f,
            vy: vy,
            stridePhase: 1.2f,
            tickCount: tickCount,
            facing: 1f);

        Assert.Equal(expectedTag, selection.AnimationTag);
        Assert.Equal(expectedFrame, selection.FrameIndex);
    }

    [Theory]
    [InlineData(21f, 0f, 0)]
    [InlineData(-21f, MathF.PI / 5f + 0.01f, 1)]
    [InlineData(200f, 2f * MathF.PI / 5f + 0.01f, 2)]
    [InlineData(300f, MathF.PI + 0.01f, 5)]
    [InlineData(-300f, 8f * MathF.PI / 5f + 0.01f, 8)]
    [InlineData(400f, 9f * MathF.PI / 5f + 0.01f, 9)]
    [InlineData(400f, 2f * MathF.PI, 0)]
    [InlineData(400f, -MathF.PI / 10f, 9)]
    public void Select_GroundedRunning_MapsStridePhaseAcrossTenFrames(
        float vx,
        float stridePhase,
        int expectedFrame)
    {
        var selection = HunterSpritePose.Select(
            grounded: true,
            vx: vx,
            vy: 0f,
            stridePhase: stridePhase,
            tickCount: 0,
            facing: 1f);

        Assert.Equal("run", selection.AnimationTag);
        Assert.Equal(expectedFrame, selection.FrameIndex);
    }

    [Theory]
    [InlineData(0f, 0L, 0)]
    [InlineData(20f, 9L, 0)]
    [InlineData(-20f, 10L, 1)]
    [InlineData(0f, 70L, 7)]
    [InlineData(10f, 79L, 7)]
    [InlineData(-5f, 80L, 0)]
    public void Select_GroundedIdle_CyclesEightFramesEveryTenTicks(
        float vx,
        long tickCount,
        int expectedFrame)
    {
        var selection = HunterSpritePose.Select(
            grounded: true,
            vx: vx,
            vy: 0f,
            stridePhase: 1.5f,
            tickCount: tickCount,
            facing: 1f);

        Assert.Equal("idle", selection.AnimationTag);
        Assert.Equal(expectedFrame, selection.FrameIndex);
    }

    [Theory]
    [InlineData(1f, false)]
    [InlineData(0f, false)]
    [InlineData(-1f, true)]
    public void Select_Facing_MirrorsHorizontallyWhenNegative(float facing, bool expectedMirror)
    {
        var selection = HunterSpritePose.Select(
            grounded: true,
            vx: 0f,
            vy: 0f,
            stridePhase: 0f,
            tickCount: 0L,
            facing: facing);

        Assert.Equal(expectedMirror, selection.MirrorHorizontally);
    }
}
