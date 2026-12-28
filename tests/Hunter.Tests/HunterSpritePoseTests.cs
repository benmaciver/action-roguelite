using Hunter.Sim;
using Xunit;

namespace Hunter.Tests;

public class HunterSpritePoseTests
{
    [Theory]
    [InlineData(-1f, "jump", 0)]
    [InlineData(-350f, "jump", 0)]
    [InlineData(0f, "fall", 0)]
    [InlineData(240f, "fall", 0)]
    public void Select_Airborne_ReturnsJumpOrFall(float vy, string expectedTag, int expectedFrame)
    {
        var selection = HunterSpritePose.Select(
            grounded: false,
            vx: 150f,
            vy: vy,
            stridePhase: 1.2f,
            tickCount: 25,
            facing: 1f);

        Assert.Equal(expectedTag, selection.AnimationTag);
        Assert.Equal(expectedFrame, selection.FrameIndex);
    }

    [Theory]
    [InlineData(21f, 0f, 0)]
    [InlineData(-21f, MathF.PI / 3f + 0.01f, 1)]
    [InlineData(200f, 2f * MathF.PI / 3f + 0.01f, 2)]
    [InlineData(300f, MathF.PI + 0.01f, 3)]
    [InlineData(-300f, 4f * MathF.PI / 3f + 0.01f, 4)]
    [InlineData(400f, 5f * MathF.PI / 3f + 0.01f, 5)]
    [InlineData(400f, 2f * MathF.PI, 0)]
    [InlineData(400f, -MathF.PI / 6f, 5)]
    public void Select_GroundedRunning_MapsStridePhaseAcrossSixFrames(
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
    [InlineData(20f, 19L, 0)]
    [InlineData(-20f, 20L, 1)]
    [InlineData(0f, 39L, 1)]
    [InlineData(10f, 40L, 0)]
    [InlineData(-5f, 65L, 1)]
    public void Select_GroundedIdle_CyclesTwoFramesEveryTwentyTicks(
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
