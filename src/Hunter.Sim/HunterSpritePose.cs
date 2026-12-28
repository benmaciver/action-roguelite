namespace Hunter.Sim;

/// <summary>Selected sprite animation frame and horizontal mirror flag for the Hunter.</summary>
public readonly record struct HunterSpriteSelection(
    string AnimationTag,
    int FrameIndex,
    bool MirrorHorizontally);

/// <summary>Pure mapping from Hunter movement and aim state to baked sprite animation frames.</summary>
public static class HunterSpritePose
{
    public const float RunSpeedThreshold = 20f;
    public const int IdleFrameTicks = 20;
    public const int IdleFrameCount = 2;
    public const int RunFrameCount = 6;

    const float TwoPi = MathF.PI * 2f;

    public static HunterSpriteSelection Select(
        bool grounded,
        float vx,
        float vy,
        float stridePhase,
        long tickCount,
        float facing)
    {
        var mirror = facing < 0f;

        if (!grounded)
        {
            return new HunterSpriteSelection(
                vy < 0f ? "jump" : "fall",
                0,
                mirror);
        }

        if (MathF.Abs(vx) > RunSpeedThreshold)
        {
            var wrapped = stridePhase % TwoPi;
            if (wrapped < 0f) wrapped += TwoPi;
            var frameIndex = Math.Clamp((int)(wrapped / TwoPi * RunFrameCount), 0, RunFrameCount - 1);
            return new HunterSpriteSelection("run", frameIndex, mirror);
        }

        var safeTicks = Math.Max(0L, tickCount);
        var idleFrame = (int)((safeTicks / IdleFrameTicks) % IdleFrameCount);
        return new HunterSpriteSelection("idle", idleFrame, mirror);
    }
}
