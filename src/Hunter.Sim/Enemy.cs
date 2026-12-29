namespace Hunter.Sim;

public enum EnemyKind : byte { Walker, Drone, Turret, Brute }

/// <summary>An active enemy in the simulation. X is horizontal center, Y is the feet.</summary>
public sealed class Enemy
{
    public EnemyKind Kind { get; internal set; }
    public float X { get; internal set; }
    public float Y { get; internal set; }
    public float PrevX { get; internal set; }
    public float PrevY { get; internal set; }
    public float VX { get; internal set; }
    public float VY { get; internal set; }
    public float Width { get; internal set; }
    public float Height { get; internal set; }
    public float Health { get; internal set; }
    public float MaxHealth { get; internal set; }
    public bool Grounded { get; internal set; }
    public bool Alive { get; internal set; }
    public int HitFlashTicks { get; internal set; }
    public int TelegraphTicks { get; internal set; }
    public float AimX { get; internal set; }
    public float AimY { get; internal set; }
    internal int FireCooldown { get; set; }
    internal List<(float X, float Y)>? Path { get; set; }
    internal int RepathCooldown { get; set; }
}
