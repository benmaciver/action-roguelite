namespace Hunter.Sim;

public enum InputDeviceKind
{
    KeyboardMouse,
    Gamepad,
}

/// <summary>Device-agnostic raw gameplay input sampled from platform devices for one tick.</summary>
public record struct RawGameplayInput
{
    public float KbMoveX;
    public bool KbDown;
    public bool KbJumpHeld;
    public bool MouseFireHeld;
    public bool MouseSecondaryHeld;
    public int MouseScreenX;
    public int MouseScreenY;
    public int MouseScrollWheel;
    public float MouseWorldDeltaX;
    public float MouseWorldDeltaY;
    public int WeaponSlot;

    public float PadLeftStickX;
    /// <summary>Left stick Y in world/screen space (+Y is down).</summary>
    public float PadLeftStickY;
    public bool PadDpadLeft;
    public bool PadDpadRight;
    public bool PadDpadDown;
    public bool PadJumpHeld;
    public bool PadFireHeld;
    public float PadRightTrigger;
    public bool PadCycleWeaponHeld;
    public float PadRightStickX;
    /// <summary>Right stick Y in world/screen space (+Y is down).</summary>
    public float PadRightStickY;
}

/// <summary>
/// Translates raw device inputs into <see cref="InputSnapshot"/>: owns stick deadzones,
/// mouse/scroll delta tracking, axis clamping, and active-device switching.
/// </summary>
public sealed class InputRouter
{
    public const float DefaultRingRadius = 140f;
    public const float StickDeadzone = 0.2f;
    public const float DownStickThreshold = 0.5f;
    public const float TriggerThreshold = 0.25f;

    int _prevMouseX;
    int _prevMouseY;
    int _prevScrollWheel;
    bool _hasMouseSample;

    public InputDeviceKind ActiveDevice { get; private set; } = InputDeviceKind.KeyboardMouse;
    public float GamepadAimAngle { get; private set; }
    public float RingRadius { get; }

    public InputRouter(float ringRadius = DefaultRingRadius)
    {
        RingRadius = ringRadius;
    }

    public InputSnapshot Update(RawGameplayInput raw)
    {
        var mouseMoved = _hasMouseSample && (raw.MouseScreenX != _prevMouseX || raw.MouseScreenY != _prevMouseY);
        var scrollDelta = _hasMouseSample ? raw.MouseScrollWheel - _prevScrollWheel : 0;
        var weaponScroll = scrollDelta < 0 ? 1 : scrollDelta > 0 ? -1 : 0;
        _prevMouseX = raw.MouseScreenX;
        _prevMouseY = raw.MouseScreenY;
        _prevScrollWheel = raw.MouseScrollWheel;
        _hasMouseSample = true;

        var kbMouseActive = raw.KbMoveX != 0f || raw.KbDown || raw.KbJumpHeld || raw.MouseFireHeld ||
            raw.MouseSecondaryHeld || mouseMoved || raw.WeaponSlot != 0 || weaponScroll != 0;

        var padMove = MathF.Abs(raw.PadLeftStickX) >= StickDeadzone ? raw.PadLeftStickX : 0f;
        if (raw.PadDpadLeft) padMove -= 1f;
        if (raw.PadDpadRight) padMove += 1f;

        var padDown = raw.PadLeftStickY > DownStickThreshold || raw.PadDpadDown;
        var padFire = raw.PadRightTrigger > TriggerThreshold || raw.PadFireHeld;
        var rightStickActive = raw.PadRightStickX * raw.PadRightStickX + raw.PadRightStickY * raw.PadRightStickY >=
            StickDeadzone * StickDeadzone;
        var gamepadActive = padMove != 0f || padDown || raw.PadJumpHeld || padFire || raw.PadCycleWeaponHeld || rightStickActive;

        if (gamepadActive && !kbMouseActive)
            ActiveDevice = InputDeviceKind.Gamepad;
        else if (kbMouseActive)
            ActiveDevice = InputDeviceKind.KeyboardMouse;

        if (rightStickActive)
            GamepadAimAngle = MathF.Atan2(raw.PadRightStickY, raw.PadRightStickX);

        var (aimX, aimY) = ActiveDevice == InputDeviceKind.Gamepad
            ? (MathF.Cos(GamepadAimAngle) * RingRadius, MathF.Sin(GamepadAimAngle) * RingRadius)
            : (raw.MouseWorldDeltaX, raw.MouseWorldDeltaY);

        return new InputSnapshot
        {
            MoveX = Math.Clamp(raw.KbMoveX + padMove, -1f, 1f),
            Down = raw.KbDown || padDown,
            JumpHeld = raw.KbJumpHeld || raw.PadJumpHeld,
            Fire = raw.MouseFireHeld || padFire,
            AimX = aimX,
            AimY = aimY,
            WeaponSlot = raw.WeaponSlot,
            WeaponScrollDelta = weaponScroll,
            CycleWeaponHeld = raw.PadCycleWeaponHeld,
        };
    }
}
