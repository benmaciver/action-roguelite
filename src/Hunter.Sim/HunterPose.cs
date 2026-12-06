namespace Hunter.Sim;

/// <summary>Pure animation pose state for the articulated hunter model.</summary>
public readonly record struct HunterPose(
    float Facing,
    float AimAngle,
    float StridePhase,
    float StrideStrength,
    float JumpFallFactor,
    float LegSwingRad,
    float BodyBobY)
{
    const float TwoPi = MathF.PI * 2f;
    const float StrideCyclesPerSecondAtRunSpeed = 2.6f;
    const float MinStrideSpeed = 15f;
    const float MaxLegSwingRad = 0.46f;
    const float StrideBobAmplitudePx = 2.5f;
    const float AirLiftPx = 2f;

    /// <summary>Advances the running stride phase in [0, 2π) based on grounded horizontal speed.</summary>
    public static float StepStridePhase(float currentPhase, float vx, bool grounded, float dt)
    {
        if (!grounded || MathF.Abs(vx) <= MinStrideSpeed || dt <= 0f)
            return WrapAngle(currentPhase);

        var speedRatio = Math.Clamp(MathF.Abs(vx) / Tuning.RunSpeed, 0f, 1.5f);
        var next = currentPhase + speedRatio * StrideCyclesPerSecondAtRunSpeed * TwoPi * dt;
        return WrapAngle(next);
    }

    /// <summary>Computes the hunter pose from movement, aim, and accumulated stride phase.</summary>
    public static HunterPose Compute(bool grounded, float vx, float vy, float aimX, float aimY, float stridePhase)
    {
        var facing = aimX >= 0f ? 1f : -1f;
        var aimAngle = MathF.Atan2(aimY, aimX);
        var wrappedPhase = WrapAngle(stridePhase);
        var strideStrength = grounded ? Math.Clamp(MathF.Abs(vx) / Tuning.RunSpeed, 0f, 1f) : 0f;
        var jumpFallFactor = grounded ? 0f : Math.Clamp(-vy / Tuning.JumpSpeed, -1f, 1f);
        var legSwingRad = MathF.Sin(wrappedPhase) * MaxLegSwingRad * strideStrength;
        var bodyBobY = grounded
            ? -MathF.Abs(MathF.Sin(wrappedPhase)) * StrideBobAmplitudePx * strideStrength
            : -jumpFallFactor * AirLiftPx;

        return new HunterPose(
            facing,
            aimAngle,
            wrappedPhase,
            strideStrength,
            jumpFallFactor,
            legSwingRad,
            bodyBobY);
    }

    static float WrapAngle(float angle)
    {
        var wrapped = angle % TwoPi;
        return wrapped < 0f ? wrapped + TwoPi : wrapped;
    }
}
