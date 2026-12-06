namespace Hunter.Sim;

/// <summary>Abstract-action input for one simulation tick (device-agnostic).</summary>
public struct InputSnapshot
{
    /// <summary>Horizontal move axis, -1 (left) .. 1 (right).</summary>
    public float MoveX;
    public bool Down;
    public bool JumpHeld;
    /// <summary>Aim vector (canvas space, from hunter). Zero means unaimed.</summary>
    public float AimX, AimY;
    public bool Fire;
}
