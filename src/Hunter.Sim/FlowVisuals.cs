namespace Hunter.Sim;

/// <summary>Recorded Hunter position and active body sprite selection for a Flow trail afterimage.</summary>
public readonly record struct HunterTrailSample(float X, float Y, HunterSpriteSelection Selection);

/// <summary>Color and alpha for a single stepped Flow trail silhouette afterimage.</summary>
public readonly record struct TrailStepStyle(byte R, byte G, byte B, float Alpha);

/// <summary>Silhouette aura parameters behind the Hunter when Flow is active.</summary>
public readonly record struct FlowAuraStyle(bool Visible, float SpreadWorldUnits, float Alpha);

/// <summary>Pure visual parameter math for Flow rainbow trail afterimages and pulsing Flow silhouette aura.</summary>
public static class FlowVisuals
{
    public const float AuraFlowThreshold = 0.02f;
    const float MaxTrailAlpha = 0.55f;
    const float NormalAuraPulseSpeed = 0.2f;
    const float NormalAuraPulseAmp = 0.12f;
    const float MaxFlowPulseSpeed = 0.35f;
    const float MaxFlowPulseAmp = 0.25f;

    static readonly (byte R, byte G, byte B)[] SpectralStops =
    [
        (0, 240, 255),   // Cyan
        (110, 255, 90),  // Lime
        (255, 230, 80),  // Yellow
        (255, 70, 220),  // Magenta
    ];

    public static FlowAuraStyle ComputeAura(float flow, bool isMaxFlow, long tickCount)
    {
        if (flow <= AuraFlowThreshold)
            return new FlowAuraStyle(false, 0f, 0f);

        var clampedFlow = Math.Clamp(flow, 0f, 1f);
        var pulseSpeed = isMaxFlow ? MaxFlowPulseSpeed : NormalAuraPulseSpeed;
        var pulseAmp = isMaxFlow ? MaxFlowPulseAmp : NormalAuraPulseAmp;
        var pulse = 1f + pulseAmp * MathF.Sin(tickCount * pulseSpeed);
        var baseSpread = isMaxFlow ? 4.5f : 2.5f;
        var spread = (baseSpread + 3.5f * clampedFlow) * pulse;
        var baseAlpha = isMaxFlow ? 0.52f : 0.32f;
        var alpha = Math.Clamp(baseAlpha * clampedFlow * pulse, 0f, 0.85f);
        return new FlowAuraStyle(true, spread, alpha);
    }

    public static int ComputeVisibleTrailCount(float flow, int trailCount, int maxTrail)
    {
        if (trailCount <= 0 || maxTrail <= 0) return 0;
        var desired = (int)MathF.Round(Math.Clamp(flow, 0f, 1f) * maxTrail);
        return Math.Clamp(desired, 0, trailCount);
    }

    public static TrailStepStyle ComputeTrailStep(int indexInVisible, int visibleCount, float flow)
    {
        var clampedFlow = Math.Clamp(flow, 0f, 1f);
        var ageT = visibleCount <= 1 ? 0f : 1f - (float)indexInVisible / (visibleCount - 1);
        var (r, g, b) = EvaluateSpectralColor(ageT);
        var ageFrac = visibleCount <= 0 ? 0f : (float)(indexInVisible + 1) / (visibleCount + 1);
        return new TrailStepStyle(r, g, b, MaxTrailAlpha * ageFrac * clampedFlow);
    }

    public static (byte R, byte G, byte B) EvaluateSpectralColor(float t)
    {
        var clamped = Math.Clamp(t, 0f, 1f);
        var scaled = clamped * (SpectralStops.Length - 1);
        var idx = Math.Min((int)scaled, SpectralStops.Length - 2);
        var localT = scaled - idx;

        var a = SpectralStops[idx];
        var b = SpectralStops[idx + 1];
        return (
            LerpByte(a.R, b.R, localT),
            LerpByte(a.G, b.G, localT),
            LerpByte(a.B, b.B, localT));
    }

    static byte LerpByte(byte a, byte b, float t) =>
        (byte)Math.Clamp((int)MathF.Round(a + (b - a) * t), 0, 255);
}
