using Hunter.Sim;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Hunter.Game;

/// <summary>Maps keyboard/mouse and gamepad to abstract actions with automatic last-used device switching.</summary>
public sealed class ActionInput
{
    const float TriggerThreshold = 0.25f;

    readonly InputRouter _router = new();
    int _prevMouseX;
    int _prevMouseY;
    int _prevScrollWheel;
    bool _hasMouseSample;

    public InputDeviceKind ActiveDevice => _router.ActiveDevice;
    public float RingRadius => _router.RingRadius;

    public void ObserveMenuInput(KeyboardState keyboard, MouseState mouse, GamePadState gamepad)
    {
        var (mouseMoved, _) = SampleMouseDelta(mouse);
        var kbMouseActive = keyboard.GetPressedKeyCount() > 0 ||
            mouseMoved ||
            mouse.LeftButton == ButtonState.Pressed ||
            mouse.RightButton == ButtonState.Pressed;
        var gamepadActive = IsGamepadMenuActive(gamepad);
        _router.UpdateDevice(kbMouseActive, gamepadActive);
    }

    public InputSnapshot Sample(Vector2 hunterWorldCenter, CanvasViewport view, Camera2D camera)
    {
        var keyboard = Keyboard.GetState();
        var mouse = Mouse.GetState();
        var gamepad = GamePad.GetState(PlayerIndex.One);

        var (mouseMoved, weaponScroll) = SampleMouseDelta(mouse);

        var kbMove = 0f;
        if (keyboard.IsKeyDown(Keys.A) || keyboard.IsKeyDown(Keys.Left)) kbMove -= 1f;
        if (keyboard.IsKeyDown(Keys.D) || keyboard.IsKeyDown(Keys.Right)) kbMove += 1f;
        var kbDown = keyboard.IsKeyDown(Keys.S) || keyboard.IsKeyDown(Keys.Down);
        var kbJump = keyboard.IsKeyDown(Keys.Space) || keyboard.IsKeyDown(Keys.W) || keyboard.IsKeyDown(Keys.Up);
        var kbFire = mouse.LeftButton == ButtonState.Pressed;
        var weaponSlot = SampleWeaponSlot(keyboard);
        var kbMouseActive = kbMove != 0f || kbDown || kbJump || kbFire || mouseMoved ||
            mouse.RightButton == ButtonState.Pressed || weaponSlot != 0 || weaponScroll != 0;

        var padMove = 0f;
        var padDown = false;
        var padJump = false;
        var padFire = false;
        var padCycleWeapon = false;
        var stickAimX = 0f;
        var stickAimY = 0f;
        var gamepadActive = false;

        if (gamepad.IsConnected)
        {
            var leftStick = gamepad.ThumbSticks.Left;
            var rightStick = gamepad.ThumbSticks.Right;
            if (MathF.Abs(leftStick.X) >= InputRouter.StickDeadzone) padMove = leftStick.X;
            if (gamepad.DPad.Left == ButtonState.Pressed) padMove -= 1f;
            if (gamepad.DPad.Right == ButtonState.Pressed) padMove += 1f;

            padDown = leftStick.Y < -0.5f || gamepad.DPad.Down == ButtonState.Pressed;
            padJump = gamepad.Buttons.A == ButtonState.Pressed || gamepad.Buttons.LeftShoulder == ButtonState.Pressed;
            padFire = gamepad.Triggers.Right > TriggerThreshold || gamepad.Buttons.RightShoulder == ButtonState.Pressed || gamepad.Buttons.X == ButtonState.Pressed;
            padCycleWeapon = gamepad.Buttons.Y == ButtonState.Pressed;

            stickAimX = rightStick.X;
            stickAimY = -rightStick.Y; // MonoGame ThumbSticks.Y is +up; world/screen Y is +down.

            gamepadActive = padMove != 0f || padDown || padJump || padFire || padCycleWeapon || IsStickActive(rightStick);
        }

        var (canvasX, canvasY) = view.WindowToCanvas(mouse.X, mouse.Y);
        var (worldMouseX, worldMouseY) = camera.ScreenToWorld((float)canvasX, (float)canvasY);
        var (aimX, aimY) = _router.Update(
            kbMouseActive,
            gamepadActive,
            worldMouseX - hunterWorldCenter.X,
            worldMouseY - hunterWorldCenter.Y,
            stickAimX,
            stickAimY);

        return new InputSnapshot
        {
            MoveX = Math.Clamp(kbMove + padMove, -1f, 1f),
            Down = kbDown || padDown,
            JumpHeld = kbJump || padJump,
            Fire = kbFire || padFire,
            AimX = aimX,
            AimY = aimY,
            WeaponSlot = weaponSlot,
            WeaponScrollDelta = weaponScroll,
            CycleWeaponHeld = padCycleWeapon,
        };
    }

    (bool MouseMoved, int WeaponScroll) SampleMouseDelta(MouseState mouse)
    {
        var mouseMoved = _hasMouseSample && (mouse.X != _prevMouseX || mouse.Y != _prevMouseY);
        var scrollDelta = _hasMouseSample ? mouse.ScrollWheelValue - _prevScrollWheel : 0;
        var weaponScroll = scrollDelta < 0 ? 1 : scrollDelta > 0 ? -1 : 0;
        _prevMouseX = mouse.X;
        _prevMouseY = mouse.Y;
        _prevScrollWheel = mouse.ScrollWheelValue;
        _hasMouseSample = true;
        return (mouseMoved, weaponScroll);
    }

    static bool IsStickActive(Vector2 stick) =>
        stick.X * stick.X + stick.Y * stick.Y >= InputRouter.StickDeadzone * InputRouter.StickDeadzone;

    static bool IsGamepadMenuActive(GamePadState gamepad)
    {
        if (!gamepad.IsConnected) return false;
        return gamepad.Buttons != default ||
            gamepad.DPad != default ||
            IsStickActive(gamepad.ThumbSticks.Left) ||
            IsStickActive(gamepad.ThumbSticks.Right) ||
            gamepad.Triggers.Left > TriggerThreshold ||
            gamepad.Triggers.Right > TriggerThreshold;
    }

    static int SampleWeaponSlot(KeyboardState keyboard)
    {
        if (keyboard.IsKeyDown(Keys.D1) || keyboard.IsKeyDown(Keys.NumPad1)) return 1;
        if (keyboard.IsKeyDown(Keys.D2) || keyboard.IsKeyDown(Keys.NumPad2)) return 2;
        if (keyboard.IsKeyDown(Keys.D3) || keyboard.IsKeyDown(Keys.NumPad3)) return 3;
        if (keyboard.IsKeyDown(Keys.D4) || keyboard.IsKeyDown(Keys.NumPad4)) return 4;
        return 0;
    }
}
