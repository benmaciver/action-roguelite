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
        var (mouseMoved, weaponScroll) = UpdateMouseDeltas(raw.MouseScreenX, raw.MouseScreenY, raw.MouseScrollWheel);
        var kbMouseActive = IsKeyboardMouseActive(raw, mouseMoved, weaponScroll);
        var pad = ReadGamepadInput(raw);

        ResolveActiveDevice(kbMouseActive, pad.AnyActive);
        var (aimX, aimY) = ResolveAim(raw, pad.RightStickActive);

        return new InputSnapshot
        {
            MoveX = Math.Clamp(raw.KbMoveX + pad.MoveX, -1f, 1f),
            Down = raw.KbDown || pad.Down,
            JumpHeld = raw.KbJumpHeld || raw.PadJumpHeld,
            Fire = raw.MouseFireHeld || pad.Fire,
            AimX = aimX,
            AimY = aimY,
            WeaponSlot = raw.WeaponSlot,
            WeaponScrollDelta = weaponScroll,
            CycleWeaponHeld = raw.PadCycleWeaponHeld,
        };
    }

    public bool HasMouseMovedOrScrolled(int mouseScreenX, int mouseScreenY, int mouseScrollWheel) =>
        _hasMouseSample && (mouseScreenX != _prevMouseX || mouseScreenY != _prevMouseY || mouseScrollWheel != _prevScrollWheel);

    public void UpdateMenuDevice(
        bool anyKeyDown,
        bool anyMouseButtonDown,
        int mouseScreenX,
        int mouseScreenY,
        int mouseScrollWheel,
        bool anyGamepadActive)
    {
        var (mouseMoved, weaponScroll) = UpdateMouseDeltas(mouseScreenX, mouseScreenY, mouseScrollWheel);
        var kbMouseActive = anyKeyDown || anyMouseButtonDown || mouseMoved || weaponScroll != 0;
        ResolveActiveDevice(kbMouseActive, anyGamepadActive);
    }

    (bool MouseMoved, int WeaponScroll) UpdateMouseDeltas(int mouseScreenX, int mouseScreenY, int mouseScrollWheel)
    {
        var mouseMoved = _hasMouseSample && (mouseScreenX != _prevMouseX || mouseScreenY != _prevMouseY);
        var scrollDelta = _hasMouseSample ? mouseScrollWheel - _prevScrollWheel : 0;
        var weaponScroll = scrollDelta < 0 ? 1 : scrollDelta > 0 ? -1 : 0;
        _prevMouseX = mouseScreenX;
        _prevMouseY = mouseScreenY;
        _prevScrollWheel = mouseScrollWheel;
        _hasMouseSample = true;
        return (mouseMoved, weaponScroll);
    }

    static bool IsKeyboardMouseActive(in RawGameplayInput raw, bool mouseMoved, int weaponScroll) =>
        raw.KbMoveX != 0f || raw.KbDown || raw.KbJumpHeld || raw.MouseFireHeld ||
        raw.MouseSecondaryHeld || mouseMoved || raw.WeaponSlot != 0 || weaponScroll != 0;

    static (float MoveX, bool Down, bool Fire, bool RightStickActive, bool AnyActive) ReadGamepadInput(in RawGameplayInput raw)
    {
        var moveX = MathF.Abs(raw.PadLeftStickX) >= StickDeadzone ? raw.PadLeftStickX : 0f;
        if (raw.PadDpadLeft) moveX -= 1f;
        if (raw.PadDpadRight) moveX += 1f;

        var down = raw.PadLeftStickY > DownStickThreshold || raw.PadDpadDown;
        var fire = raw.PadRightTrigger > TriggerThreshold || raw.PadFireHeld;
        var rightStickActive = raw.PadRightStickX * raw.PadRightStickX + raw.PadRightStickY * raw.PadRightStickY >=
            StickDeadzone * StickDeadzone;
        var anyActive = moveX != 0f || down || raw.PadJumpHeld || fire || raw.PadCycleWeaponHeld || rightStickActive;
        return (moveX, down, fire, rightStickActive, anyActive);
    }

    public void ResolveActiveDevice(bool kbMouseActive, bool gamepadActive)
    {
        if (gamepadActive && !kbMouseActive)
            ActiveDevice = InputDeviceKind.Gamepad;
        else if (kbMouseActive)
            ActiveDevice = InputDeviceKind.KeyboardMouse;
    }

    (float AimX, float AimY) ResolveAim(in RawGameplayInput raw, bool rightStickActive)
    {
        if (rightStickActive)
            GamepadAimAngle = MathF.Atan2(raw.PadRightStickY, raw.PadRightStickX);

        return ActiveDevice == InputDeviceKind.Gamepad
            ? (MathF.Cos(GamepadAimAngle) * RingRadius, MathF.Sin(GamepadAimAngle) * RingRadius)
            : (raw.MouseWorldDeltaX, raw.MouseWorldDeltaY);
    }
}
