using Hunter.Sim;
using Xunit;

namespace Hunter.Tests;

public class HunterPoseTests
{
    [Theory]
    [InlineData(1f, 0f, 1f, 0f)]
    [InlineData(-1f, 0f, -1f, MathF.PI)]
    [InlineData(0f, -1f, 1f, -MathF.PI / 2f)]
    [InlineData(-1f, 1f, -1f, 3f * MathF.PI / 4f)]
    public void Compute_AimDirection_SetsFacingAnd360AimAngle(
        float aimX,
        float aimY,
        float expectedFacing,
        float expectedAngle)
    {
        var pose = HunterPose.Compute(grounded: true, vx: 0f, vy: 0f, aimX, aimY, stridePhase: 0f);

        Assert.Equal(expectedFacing, pose.Facing);
        Assert.Equal(expectedAngle, pose.AimAngle, precision: 4);
    }

    [Fact]
    public void StepStridePhase_GroundedRunning_AdvancesAndWrapsInTwoPi()
    {
        var phase = 0f;
        for (var i = 0; i < 60; i++)
        {
            var next = HunterPose.StepStridePhase(phase, Tuning.RunSpeed, grounded: true, Tuning.Dt);
            Assert.InRange(next, 0f, MathF.PI * 2f);
            phase = next;
        }

        Assert.NotEqual(0f, phase);
    }

    [Theory]
    [InlineData(0f, true)]
    [InlineData(10f, true)]
    [InlineData(600f, false)]
    public void StepStridePhase_IdleOrAirborne_DoesNotAdvance(float vx, bool grounded)
    {
        const float initial = 1.25f;
        var next = HunterPose.StepStridePhase(initial, vx, grounded, Tuning.Dt);

        Assert.Equal(initial, next, precision: 5);
    }

    [Theory]
    [InlineData(true, 0f, 0f)]
    [InlineData(true, 500f, 0f)]
    [InlineData(false, -Tuning.JumpSpeed, 1f)]
    [InlineData(false, -Tuning.JumpSpeed * 2f, 1f)]
    [InlineData(false, Tuning.JumpSpeed, -1f)]
    [InlineData(false, Tuning.MaxFallSpeed, -1f)]
    public void Compute_JumpFallFactor_TracksAirborneVerticalVelocity(
        bool grounded,
        float vy,
        float expectedFactor)
    {
        var pose = HunterPose.Compute(grounded, vx: 0f, vy, aimX: 1f, aimY: 0f, stridePhase: 0f);

        Assert.Equal(expectedFactor, pose.JumpFallFactor, precision: 4);
    }

    [Fact]
    public void Compute_GroundedRunning_SwingsLegsAndBobsBody()
    {
        var forwardPeak = HunterPose.Compute(grounded: true, vx: Tuning.RunSpeed, vy: 0f, aimX: 1f, aimY: 0f, stridePhase: MathF.PI / 2f);
        var backwardPeak = HunterPose.Compute(grounded: true, vx: Tuning.RunSpeed, vy: 0f, aimX: 1f, aimY: 0f, stridePhase: 3f * MathF.PI / 2f);
        var idle = HunterPose.Compute(grounded: true, vx: 0f, vy: 0f, aimX: 1f, aimY: 0f, stridePhase: MathF.PI / 2f);

        Assert.Equal(1f, forwardPeak.StrideStrength);
        Assert.True(forwardPeak.LegSwingRad > 0f);
        Assert.Equal(-forwardPeak.LegSwingRad, backwardPeak.LegSwingRad, precision: 4);
        Assert.True(forwardPeak.BodyBobY < 0f);

        Assert.Equal(0f, idle.StrideStrength);
        Assert.Equal(0f, idle.LegSwingRad);
        Assert.Equal(0f, idle.BodyBobY);
    }

    [Fact]
    public void Compute_Airborne_ZerosStrideStrength()
    {
        var pose = HunterPose.Compute(grounded: false, vx: Tuning.RunSpeed, vy: -400f, aimX: 1f, aimY: 0f, stridePhase: MathF.PI / 2f);

        Assert.Equal(0f, pose.StrideStrength);
        Assert.Equal(0f, pose.LegSwingRad);
    }
}
