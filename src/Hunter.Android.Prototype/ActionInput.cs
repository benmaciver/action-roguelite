using Hunter.Sim;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Hunter.Game;

/// <summary>Polls touch controls + hardware gamepad/keyboard on Android and delegates to <see cref="InputRouter"/>.</summary>
public sealed class ActionInput
{
    readonly InputRouter _router = new();
    readonly TouchControls _touch;

    public ActionInput(TouchControls touch)
    {
        _touch = touch;
    }

    public InputDeviceKind ActiveDevice => _router.ActiveDevice;
    public float RingRadius => _router.RingRadius;

    public InputSnapshot Sample(Vector2 hunterWorldCenter, CanvasViewport view, Camera2D camera)
    {
        var keyboard = Keyboard.GetState();
        var gamepad = GamePad.GetState(PlayerIndex.One);

        var kbMove = 0f;
        if (keyboard.IsKeyDown(Keys.A) || keyboard.IsKeyDown(Keys.Left)) kbMove -= 1f;
        if (keyboard.IsKeyDown(Keys.D) || keyboard.IsKeyDown(Keys.Right)) kbMove += 1f;

        var raw = new RawGameplayInput
        {
            KbMoveX = kbMove,
            KbDown = keyboard.IsKeyDown(Keys.S) || keyboard.IsKeyDown(Keys.Down),
            KbJumpHeld = keyboard.IsKeyDown(Keys.Space) || keyboard.IsKeyDown(Keys.W) || keyboard.IsKeyDown(Keys.Up),
            WeaponSlot = _touch.TappedWeaponSlot != 0 ? _touch.TappedWeaponSlot : SampleWeaponSlot(keyboard),
            PadLeftStickX = _touch.MoveX,
            PadLeftStickY = _touch.Down ? 1f : 0f,
            PadJumpHeld = _touch.JumpHeld,
            PadFireHeld = _touch.FireHeld,
            PadRightStickX = _touch.HasTouchAim ? _touch.AimDeltaX / _router.RingRadius : 0f,
            PadRightStickY = _touch.HasTouchAim ? _touch.AimDeltaY / _router.RingRadius : 0f,
        };

        if (gamepad.IsConnected)
        {
            var leftStick = gamepad.ThumbSticks.Left;
            var rightStick = gamepad.ThumbSticks.Right;
            if (MathF.Abs(leftStick.X) > MathF.Abs(raw.PadLeftStickX))
                raw.PadLeftStickX = leftStick.X;
            if (MathF.Abs(leftStick.Y) > 0.2f)
                raw.PadLeftStickY = -leftStick.Y;
            raw.PadDpadLeft = gamepad.DPad.Left == ButtonState.Pressed;
            raw.PadDpadRight = gamepad.DPad.Right == ButtonState.Pressed;
            raw.PadDpadDown = gamepad.DPad.Down == ButtonState.Pressed;
            raw.PadJumpHeld |= gamepad.Buttons.A == ButtonState.Pressed || gamepad.Buttons.LeftShoulder == ButtonState.Pressed;
            raw.PadFireHeld |= gamepad.Buttons.RightShoulder == ButtonState.Pressed || gamepad.Buttons.X == ButtonState.Pressed;
            raw.PadRightTrigger = gamepad.Triggers.Right;
            raw.PadCycleWeaponHeld = gamepad.Buttons.Y == ButtonState.Pressed;
            if (rightStick.LengthSquared() > 0.04f)
            {
                raw.PadRightStickX = rightStick.X;
                raw.PadRightStickY = -rightStick.Y;
            }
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
