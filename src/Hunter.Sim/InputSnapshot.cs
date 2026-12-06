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
    /// <summary>Direct weapon slot selection (1..4 when held, 0 when none).</summary>
    public int WeaponSlot;
    /// <summary>Mouse scroll wheel delta for weapon cycling (+1 next, -1 previous, 0 none).</summary>
    public int WeaponScrollDelta;
    /// <summary>True when gamepad weapon-cycle button (Y) is held.</summary>
    public bool CycleWeaponHeld;
}
