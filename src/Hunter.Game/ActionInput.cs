using Hunter.Sim;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Hunter.Game;

/// <summary>Polls MonoGame input devices, maps mouse coordinates to world space, and delegates translation to <see cref="InputRouter"/>.</summary>
public sealed class ActionInput
{
    readonly InputRouter _router = new();

    public InputDeviceKind ActiveDevice => _router.ActiveDevice;
    public float RingRadius => _router.RingRadius;

    public InputSnapshot Sample(Vector2 hunterWorldCenter, CanvasViewport view, Camera2D camera)
    {
        var keyboard = Keyboard.GetState();
        var mouse = Mouse.GetState();
        var gamepad = GamePad.GetState(PlayerIndex.One);

        var kbMove = 0f;
        if (keyboard.IsKeyDown(Keys.A) || keyboard.IsKeyDown(Keys.Left)) kbMove -= 1f;
        if (keyboard.IsKeyDown(Keys.D) || keyboard.IsKeyDown(Keys.Right)) kbMove += 1f;

        var (canvasX, canvasY) = view.WindowToCanvas(mouse.X, mouse.Y);
        var (worldMouseX, worldMouseY) = camera.ScreenToWorld((float)canvasX, (float)canvasY);

        var raw = new RawGameplayInput
        {
            KbMoveX = kbMove,
            KbDown = keyboard.IsKeyDown(Keys.S) || keyboard.IsKeyDown(Keys.Down),
            KbJumpHeld = keyboard.IsKeyDown(Keys.Space) || keyboard.IsKeyDown(Keys.W) || keyboard.IsKeyDown(Keys.Up),
            MouseFireHeld = mouse.LeftButton == ButtonState.Pressed,
            MouseSecondaryHeld = mouse.RightButton == ButtonState.Pressed,
            MouseScreenX = mouse.X,
            MouseScreenY = mouse.Y,
            MouseScrollWheel = mouse.ScrollWheelValue,
            MouseWorldDeltaX = worldMouseX - hunterWorldCenter.X,
            MouseWorldDeltaY = worldMouseY - hunterWorldCenter.Y,
            WeaponSlot = SampleWeaponSlot(keyboard),
        };

        if (gamepad.IsConnected)
        {
            var leftStick = gamepad.ThumbSticks.Left;
            var rightStick = gamepad.ThumbSticks.Right;
            raw.PadLeftStickX = leftStick.X;
            // MonoGame ThumbSticks.Y is +up; world/screen Y is +down.
            raw.PadLeftStickY = -leftStick.Y;
            raw.PadDpadLeft = gamepad.DPad.Left == ButtonState.Pressed;
            raw.PadDpadRight = gamepad.DPad.Right == ButtonState.Pressed;
            raw.PadDpadDown = gamepad.DPad.Down == ButtonState.Pressed;
            raw.PadJumpHeld = gamepad.Buttons.A == ButtonState.Pressed || gamepad.Buttons.LeftShoulder == ButtonState.Pressed;
            raw.PadFireHeld = gamepad.Buttons.RightShoulder == ButtonState.Pressed || gamepad.Buttons.X == ButtonState.Pressed;
            raw.PadRightTrigger = gamepad.Triggers.Right;
            raw.PadCycleWeaponHeld = gamepad.Buttons.Y == ButtonState.Pressed;
            raw.PadRightStickX = rightStick.X;
            raw.PadRightStickY = -rightStick.Y;
        }

        return _router.Update(raw);
    }

    public void UpdateMenuDevice(KeyboardState keyboard, MouseState mouse, GamePadState gamepad)
    {
        _router.UpdateMenuDevice(
            keyboard.GetPressedKeyCount() > 0,
            IsAnyMouseButtonDown(mouse),
            mouse.X,
            mouse.Y,
            mouse.ScrollWheelValue,
            IsAnyGamepadActive(gamepad));
    }

    public void UpdateActiveDevice(KeyboardState keyboard, MouseState mouse, GamePadState gamepad)
    {
        var kbMouseActive =
            keyboard.GetPressedKeyCount() > 0 ||
            IsAnyMouseButtonDown(mouse) ||
            _router.HasMouseMovedOrScrolled(mouse.X, mouse.Y, mouse.ScrollWheelValue);
        _router.ResolveActiveDevice(kbMouseActive, IsAnyGamepadActive(gamepad));
    }

    static bool IsAnyMouseButtonDown(MouseState mouse) =>
        mouse.LeftButton == ButtonState.Pressed ||
        mouse.RightButton == ButtonState.Pressed ||
        mouse.MiddleButton == ButtonState.Pressed;

    static bool IsAnyGamepadActive(GamePadState gamepad)
    {
        if (!gamepad.IsConnected)
            return false;

        return gamepad.Buttons.A == ButtonState.Pressed ||
               gamepad.Buttons.B == ButtonState.Pressed ||
               gamepad.Buttons.X == ButtonState.Pressed ||
               gamepad.Buttons.Y == ButtonState.Pressed ||
               gamepad.Buttons.Start == ButtonState.Pressed ||
               gamepad.Buttons.Back == ButtonState.Pressed ||
               gamepad.Buttons.LeftShoulder == ButtonState.Pressed ||
               gamepad.Buttons.RightShoulder == ButtonState.Pressed ||
               gamepad.Buttons.LeftStick == ButtonState.Pressed ||
               gamepad.Buttons.RightStick == ButtonState.Pressed ||
               gamepad.DPad.Up == ButtonState.Pressed ||
               gamepad.DPad.Down == ButtonState.Pressed ||
               gamepad.DPad.Left == ButtonState.Pressed ||
               gamepad.DPad.Right == ButtonState.Pressed ||
               MathF.Abs(gamepad.ThumbSticks.Left.X) >= InputRouter.StickDeadzone ||
               MathF.Abs(gamepad.ThumbSticks.Left.Y) >= InputRouter.StickDeadzone ||
               MathF.Abs(gamepad.ThumbSticks.Right.X) >= InputRouter.StickDeadzone ||
               MathF.Abs(gamepad.ThumbSticks.Right.Y) >= InputRouter.StickDeadzone ||
               gamepad.Triggers.Left > InputRouter.TriggerThreshold ||
               gamepad.Triggers.Right > InputRouter.TriggerThreshold;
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
