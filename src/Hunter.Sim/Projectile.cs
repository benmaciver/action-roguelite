namespace Hunter.Sim;

/// <summary>A pooled projectile. Inactive instances are free slots and are reused.</summary>
public sealed class Projectile
{
    public bool Active { get; internal set; }
    public float X { get; internal set; }
    public float Y { get; internal set; }
    public float PrevX { get; internal set; }
    public float PrevY { get; internal set; }
    public float VX { get; internal set; }
    public float VY { get; internal set; }
    public float Damage { get; internal set; }
    public WeaponKind Weapon { get; internal set; }
}

/// <summary>Transient explosive blast visual state exposed to the renderer.</summary>
public readonly record struct BlastEffect(float X, float Y, float Radius, int TicksRemaining, int MaxTicks);
