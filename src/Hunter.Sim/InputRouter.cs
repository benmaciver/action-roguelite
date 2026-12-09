namespace Hunter.Sim;

public enum InputDeviceKind
{
    KeyboardMouse,
    Gamepad,
}

/// <summary>
/// Tracks last-used input device and resolves aim vector (mouse world delta vs. gamepad ring reticle).
/// </summary>
public sealed class InputRouter
{
    public const float DefaultRingRadius = 140f;
    public const float StickDeadzone = 0.2f;

    public InputDeviceKind ActiveDevice { get; private set; } = InputDeviceKind.KeyboardMouse;
    public float GamepadAimAngle { get; private set; }
    public float RingRadius { get; }

    public InputRouter(float ringRadius = DefaultRingRadius)
    {
        RingRadius = ringRadius;
    }

    public void UpdateDevice(bool kbMouseActive, bool gamepadActive)
    {
        if (gamepadActive && !kbMouseActive)
            ActiveDevice = InputDeviceKind.Gamepad;
        else if (kbMouseActive)
            ActiveDevice = InputDeviceKind.KeyboardMouse;
    }

    public (float AimX, float AimY) Update(
        bool kbMouseActive,
        bool gamepadActive,
        float mouseDeltaX,
        float mouseDeltaY,
        float stickAimX,
        float stickAimY)
    {
        UpdateDevice(kbMouseActive, gamepadActive);

        if (stickAimX * stickAimX + stickAimY * stickAimY >= StickDeadzone * StickDeadzone)
            GamepadAimAngle = MathF.Atan2(stickAimY, stickAimX);

        if (ActiveDevice == InputDeviceKind.Gamepad)
            return (MathF.Cos(GamepadAimAngle) * RingRadius, MathF.Sin(GamepadAimAngle) * RingRadius);

        return (mouseDeltaX, mouseDeltaY);
    }
}
