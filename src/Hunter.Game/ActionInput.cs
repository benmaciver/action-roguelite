using Hunter.Sim;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;

namespace Hunter.Game;

/// <summary>Polls MonoGame input devices, maps mouse coordinates to world space, and delegates translation to <see cref="InputRouter"/>.</summary>
public sealed class ActionInput
{
    readonly InputRouter _router = new();
    readonly VirtualTouchController _touchController = new();

    public InputDeviceKind ActiveDevice => _router.ActiveDevice;
    public float RingRadius => _router.RingRadius;
    public VirtualTouchState TouchState { get; private set; }

    public InputSnapshot Sample(
        Vector2 hunterWorldCenter,
        CanvasViewport view,
        Camera2D camera,
        VirtualTouchLayout? touchLayout = null)
    {
        var raw = new RawGameplayInput();
        if (!OperatingSystem.IsAndroid())
        {
            var keyboard = Keyboard.GetState();
            var mouse = Mouse.GetState();

            var kbMove = 0f;
            if (keyboard.IsKeyDown(Keys.A) || keyboard.IsKeyDown(Keys.Left)) kbMove -= 1f;
            if (keyboard.IsKeyDown(Keys.D) || keyboard.IsKeyDown(Keys.Right)) kbMove += 1f;

            var (canvasX, canvasY) = view.WindowToCanvas(mouse.X, mouse.Y);
            var (worldMouseX, worldMouseY) = camera.ScreenToWorld((float)canvasX, (float)canvasY);

            raw.KbMoveX = kbMove;
            raw.KbDown = keyboard.IsKeyDown(Keys.S) || keyboard.IsKeyDown(Keys.Down);
            raw.KbJumpHeld = keyboard.IsKeyDown(Keys.Space) || keyboard.IsKeyDown(Keys.W) || keyboard.IsKeyDown(Keys.Up);
            raw.MouseFireHeld = mouse.LeftButton == ButtonState.Pressed;
            raw.MouseSecondaryHeld = mouse.RightButton == ButtonState.Pressed;
            raw.MouseScreenX = mouse.X;
            raw.MouseScreenY = mouse.Y;
            raw.MouseScrollWheel = mouse.ScrollWheelValue;
            raw.MouseWorldDeltaX = worldMouseX - hunterWorldCenter.X;
            raw.MouseWorldDeltaY = worldMouseY - hunterWorldCenter.Y;
            raw.WeaponSlot = SampleWeaponSlot(keyboard);
        }

        var gamepad = GamePad.GetState(PlayerIndex.One);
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

        if (OperatingSystem.IsAndroid() && touchLayout.HasValue)
        {
            Span<TouchPoint> points = stackalloc TouchPoint[16];
            var count = 0;
            foreach (var touch in TouchPanel.GetState())
            {
                if (count >= points.Length)
                    break;
                if (touch.State is TouchLocationState.Pressed or TouchLocationState.Moved)
                    points[count++] = new TouchPoint(touch.Id, touch.Position.X, touch.Position.Y);
            }

            var touchState = _touchController.Update(points[..count], touchLayout.Value);
            TouchState = touchState;
            raw.TouchLeftStickX = touchState.LeftStickX;
            raw.TouchLeftStickY = touchState.LeftStickY;
            raw.TouchRightStickX = touchState.RightStickX;
            raw.TouchRightStickY = touchState.RightStickY;
            raw.TouchJumpHeld = touchState.JumpHeld;
            raw.TouchCycleWeaponHeld = touchState.CycleWeaponHeld;
            raw.TouchAnyActive = count > 0;
        }
        else
        {
            TouchState = default;
        }

        return _router.Update(raw);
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
