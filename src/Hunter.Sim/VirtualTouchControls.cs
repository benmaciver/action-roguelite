namespace Hunter.Sim;

public readonly record struct ScreenSafeArea(float Left, float Top, float Right, float Bottom);

public readonly record struct TouchCircle(float CenterX, float CenterY, float Radius)
{
    public bool Contains(float x, float y)
    {
        var dx = x - CenterX;
        var dy = y - CenterY;
        return dx * dx + dy * dy <= Radius * Radius;
    }
}

public readonly record struct VirtualTouchLayout(
    TouchCircle LeftStick,
    TouchCircle RightStick,
    TouchCircle JumpButton,
    TouchCircle CycleWeaponButton,
    TouchCircle PauseButton)
{
    public static VirtualTouchLayout Compute(int screenWidth, int screenHeight, ScreenSafeArea safeArea = default)
    {
        var width = Math.Max(1f, screenWidth);
        var height = Math.Max(1f, screenHeight);
        var scale = Math.Clamp(height / CanvasViewport.CanvasHeight, 0.5f, 2f);

        var stickRadius = 110f * scale;
        var jumpRadius = 64f * scale;
        var cycleRadius = 48f * scale;
        var pauseRadius = 40f * scale;
        var margin = 36f * scale;

        var usableLeft = Math.Clamp(safeArea.Left, 0f, width * 0.4f);
        var usableRight = width - Math.Clamp(safeArea.Right, 0f, width * 0.4f);
        var usableTop = Math.Clamp(safeArea.Top, 0f, height * 0.4f);
        var usableBottom = height - Math.Clamp(safeArea.Bottom, 0f, height * 0.4f);

        var leftStick = new TouchCircle(
            usableLeft + margin + stickRadius,
            Math.Max(usableTop + stickRadius, usableBottom - margin - stickRadius),
            stickRadius);

        var rightStick = new TouchCircle(
            usableRight - margin - stickRadius,
            Math.Max(usableTop + stickRadius, usableBottom - margin - stickRadius),
            stickRadius);

        var jumpButton = new TouchCircle(
            rightStick.CenterX - stickRadius * 1.35f,
            Math.Max(usableTop + jumpRadius, rightStick.CenterY - stickRadius * 1.05f),
            jumpRadius);

        var cycleButton = new TouchCircle(
            Math.Min(usableRight - cycleRadius, rightStick.CenterX + stickRadius * 0.1f),
            Math.Max(usableTop + cycleRadius, rightStick.CenterY - stickRadius * 1.75f),
            cycleRadius);

        var pauseButton = new TouchCircle(
            usableRight - margin - pauseRadius,
            usableTop + margin + pauseRadius,
            pauseRadius);

        return new VirtualTouchLayout(leftStick, rightStick, jumpButton, cycleButton, pauseButton);
    }
}

public readonly record struct TouchPoint(int Id, float X, float Y);

public readonly record struct VirtualTouchState(
    float LeftStickX,
    float LeftStickY,
    float RightStickX,
    float RightStickY,
    bool JumpHeld,
    bool CycleWeaponHeld,
    bool LeftStickHeld,
    bool RightStickHeld);

public sealed class VirtualTouchController
{
    int? _leftStickPointerId;
    int? _rightStickPointerId;
    int? _jumpPointerId;
    int? _cyclePointerId;

    public float Deadzone { get; }

    public VirtualTouchController(float deadzone = InputRouter.StickDeadzone)
    {
        Deadzone = deadzone;
    }

    public VirtualTouchState Update(ReadOnlySpan<TouchPoint> touches, VirtualTouchLayout layout)
    {
        ClearReleasedPointers(touches);
        AssignUnclaimedPointers(touches, layout);

        var (leftX, leftY, leftHeld) = SampleStick(touches, _leftStickPointerId, layout.LeftStick);
        var (rightX, rightY, rightHeld) = SampleStick(touches, _rightStickPointerId, layout.RightStick);

        return new VirtualTouchState(
            LeftStickX: leftX,
            LeftStickY: leftY,
            RightStickX: rightX,
            RightStickY: rightY,
            JumpHeld: _jumpPointerId.HasValue,
            CycleWeaponHeld: _cyclePointerId.HasValue,
            LeftStickHeld: leftHeld,
            RightStickHeld: rightHeld);
    }

    void ClearReleasedPointers(ReadOnlySpan<TouchPoint> touches)
    {
        if (_leftStickPointerId.HasValue && !ContainsPointer(touches, _leftStickPointerId.Value))
            _leftStickPointerId = null;
        if (_rightStickPointerId.HasValue && !ContainsPointer(touches, _rightStickPointerId.Value))
            _rightStickPointerId = null;
        if (_jumpPointerId.HasValue && !ContainsPointer(touches, _jumpPointerId.Value))
            _jumpPointerId = null;
        if (_cyclePointerId.HasValue && !ContainsPointer(touches, _cyclePointerId.Value))
            _cyclePointerId = null;
    }

    void AssignUnclaimedPointers(ReadOnlySpan<TouchPoint> touches, VirtualTouchLayout layout)
    {
        foreach (var touch in touches)
        {
            if (IsAssigned(touch.Id))
                continue;

            if (!_leftStickPointerId.HasValue && layout.LeftStick.Contains(touch.X, touch.Y))
                _leftStickPointerId = touch.Id;
            else if (!_rightStickPointerId.HasValue && layout.RightStick.Contains(touch.X, touch.Y))
                _rightStickPointerId = touch.Id;
            else if (!_jumpPointerId.HasValue && layout.JumpButton.Contains(touch.X, touch.Y))
                _jumpPointerId = touch.Id;
            else if (!_cyclePointerId.HasValue && layout.CycleWeaponButton.Contains(touch.X, touch.Y))
                _cyclePointerId = touch.Id;
        }
    }

    bool IsAssigned(int id) =>
        _leftStickPointerId == id ||
        _rightStickPointerId == id ||
        _jumpPointerId == id ||
        _cyclePointerId == id;

    static bool ContainsPointer(ReadOnlySpan<TouchPoint> touches, int id)
    {
        foreach (var touch in touches)
        {
            if (touch.Id == id)
                return true;
        }
        return false;
    }

    (float X, float Y, bool Held) SampleStick(ReadOnlySpan<TouchPoint> touches, int? pointerId, TouchCircle stick)
    {
        if (!pointerId.HasValue)
            return (0f, 0f, false);

        foreach (var touch in touches)
        {
            if (touch.Id != pointerId.Value)
                continue;

            var nx = (touch.X - stick.CenterX) / stick.Radius;
            var ny = (touch.Y - stick.CenterY) / stick.Radius;
            var mag = MathF.Sqrt(nx * nx + ny * ny);
            if (mag < Deadzone)
                return (0f, 0f, true);

            if (mag > 1f)
            {
                nx /= mag;
                ny /= mag;
            }
            return (nx, ny, true);
        }

        return (0f, 0f, false);
    }
}
