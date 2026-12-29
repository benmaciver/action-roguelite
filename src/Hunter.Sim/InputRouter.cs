namespace Hunter.Sim;

public enum InputDeviceKind
{
    KeyboardMouse,
    Gamepad,
    Touch,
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

    public float TouchLeftStickX;
    /// <summary>Left stick Y in world/screen space (+Y is down).</summary>
    public float TouchLeftStickY;
    public bool TouchJumpHeld;
    public bool TouchCycleWeaponHeld;
    public bool TouchAnyActive;
    public float TouchRightStickX;
    /// <summary>Right stick Y in world/screen space (+Y is down).</summary>
    public float TouchRightStickY;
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
    public float TouchAimAngle { get; private set; }
    public float RingRadius { get; }

    public InputRouter(float ringRadius = DefaultRingRadius)
    {
        RingRadius = ringRadius;
    }

    public InputSnapshot Update(RawGameplayInput raw)
    {
        var (mouseMoved, weaponScroll) = UpdateMouseDeltas(raw);
        var kbMouseActive = IsKeyboardMouseActive(raw, mouseMoved, weaponScroll);
        var pad = ReadGamepadInput(raw);
        var touch = ReadTouchInput(raw);

        ResolveActiveDevice(kbMouseActive, pad.AnyActive, touch.AnyActive);
        var (aimX, aimY) = ResolveAim(raw, pad.RightStickActive, touch.RightStickActive);

        return new InputSnapshot
        {
            MoveX = Math.Clamp(raw.KbMoveX + pad.MoveX + touch.MoveX, -1f, 1f),
            Down = raw.KbDown || pad.Down || touch.Down,
            JumpHeld = raw.KbJumpHeld || raw.PadJumpHeld || raw.TouchJumpHeld,
            Fire = raw.MouseFireHeld || pad.Fire || touch.Fire,
            AimX = aimX,
            AimY = aimY,
            WeaponSlot = raw.WeaponSlot,
            WeaponScrollDelta = weaponScroll,
            CycleWeaponHeld = raw.PadCycleWeaponHeld || raw.TouchCycleWeaponHeld,
        };
    }

    (bool MouseMoved, int WeaponScroll) UpdateMouseDeltas(in RawGameplayInput raw)
    {
        var mouseMoved = _hasMouseSample && (raw.MouseScreenX != _prevMouseX || raw.MouseScreenY != _prevMouseY);
        var scrollDelta = _hasMouseSample ? raw.MouseScrollWheel - _prevScrollWheel : 0;
        var weaponScroll = scrollDelta < 0 ? 1 : scrollDelta > 0 ? -1 : 0;
        _prevMouseX = raw.MouseScreenX;
        _prevMouseY = raw.MouseScreenY;
        _prevScrollWheel = raw.MouseScrollWheel;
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
        var rightStickActive = IsStickActive(raw.PadRightStickX, raw.PadRightStickY);
        var anyActive = moveX != 0f || down || raw.PadJumpHeld || fire || raw.PadCycleWeaponHeld || rightStickActive;
        return (moveX, down, fire, rightStickActive, anyActive);
    }

    static (float MoveX, bool Down, bool Fire, bool RightStickActive, bool AnyActive) ReadTouchInput(in RawGameplayInput raw)
    {
        var moveX = MathF.Abs(raw.TouchLeftStickX) >= StickDeadzone ? raw.TouchLeftStickX : 0f;
        var down = raw.TouchLeftStickY > DownStickThreshold;
        var rightStickActive = IsStickActive(raw.TouchRightStickX, raw.TouchRightStickY);
        var anyActive = raw.TouchAnyActive || moveX != 0f || down || raw.TouchJumpHeld || raw.TouchCycleWeaponHeld || rightStickActive;
        return (moveX, down, rightStickActive, rightStickActive, anyActive);
    }

    static bool IsStickActive(float x, float y) =>
        x * x + y * y >= StickDeadzone * StickDeadzone;

    void ResolveActiveDevice(bool kbMouseActive, bool gamepadActive, bool touchActive)
    {
        if (kbMouseActive)
            ActiveDevice = InputDeviceKind.KeyboardMouse;
        else if (gamepadActive)
            ActiveDevice = InputDeviceKind.Gamepad;
        else if (touchActive)
            ActiveDevice = InputDeviceKind.Touch;
    }

    (float AimX, float AimY) ResolveAim(in RawGameplayInput raw, bool padRightStickActive, bool touchRightStickActive)
    {
        if (padRightStickActive)
            GamepadAimAngle = MathF.Atan2(raw.PadRightStickY, raw.PadRightStickX);
        if (touchRightStickActive)
            TouchAimAngle = MathF.Atan2(raw.TouchRightStickY, raw.TouchRightStickX);

        return ActiveDevice switch
        {
            InputDeviceKind.Gamepad => AimOnRing(GamepadAimAngle),
            InputDeviceKind.Touch => AimOnRing(TouchAimAngle),
            _ => (raw.MouseWorldDeltaX, raw.MouseWorldDeltaY),
        };
    }

    (float AimX, float AimY) AimOnRing(float angle) =>
        (MathF.Cos(angle) * RingRadius, MathF.Sin(angle) * RingRadius);
}
