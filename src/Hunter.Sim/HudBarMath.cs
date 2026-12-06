namespace Hunter.Sim;

/// <summary>Computes HUD bar widths scaled by current capacity.</summary>
public static class HudBarMath
{
    public static int ScaledWidth(int baseWidth, float currentMax, float baseMax, int maxWidth)
    {
        if (baseMax <= 0f || currentMax <= 0f || baseWidth <= 0 || maxWidth <= 0)
            return 0;
        var scaled = (int)MathF.Round(baseWidth * (currentMax / baseMax));
        return Math.Clamp(scaled, 0, maxWidth);
    }
}
