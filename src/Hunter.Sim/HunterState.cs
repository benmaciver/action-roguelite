namespace Hunter.Sim;

/// <summary>Read-only view of the hunter. X is horizontal center, Y is the feet.</summary>
public sealed class HunterState
{
    public float X { get; internal set; }
    public float Y { get; internal set; }
    public float PrevX { get; internal set; }
    public float PrevY { get; internal set; }
    public float VX { get; internal set; }
    public float VY { get; internal set; }
    public bool Grounded { get; internal set; }
    public bool CanDoubleJump { get; internal set; } = true;
    public float Shield { get; internal set; }
    public float Health { get; internal set; }
    /// <summary>True during post-hit invulnerability (renderer blinks the hunter).</summary>
    public bool Invulnerable { get; internal set; }
    /// <summary>Momentum meter in [0, 1] (0% to 100%).</summary>
    public float Flow { get; internal set; }
    /// <summary>True when Flow is at 100%.</summary>
    public bool IsMaxFlow => Flow >= Tuning.MaxFlow;

    internal HunterState Clone() => new()
    {
        X = X,
        Y = Y,
        PrevX = PrevX,
        PrevY = PrevY,
        VX = VX,
        VY = VY,
        Grounded = Grounded,
        CanDoubleJump = CanDoubleJump,
        Shield = Shield,
        Health = Health,
        Invulnerable = Invulnerable,
        Flow = Flow,
    };
}
