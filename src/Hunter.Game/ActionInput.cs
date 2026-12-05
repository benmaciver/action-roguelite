using Hunter.Sim;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Hunter.Game;

/// <summary>Maps keyboard/mouse and gamepad to abstract actions with automatic last-used device switching.</summary>
public sealed class ActionInput
{
    readonly InputRouter _router = new();
    int _prevMouseX;
    int _prevMouseY;
    bool _hasMouseSample;

    public InputDeviceKind ActiveDevice => _router.ActiveDevice;
    public float RingRadius => _router.RingRadius;

    public InputSnapshot Sample(Vector2 hunterWorldCenter, CanvasViewport view, Camera2D camera)
    {
        var keyboard = Keyboard.GetState();
        var mouse = Mouse.GetState();
        var gamepad = GamePad.GetState(PlayerIndex.One);

        var mouseMoved = _hasMouseSample && (mouse.X != _prevMouseX || mouse.Y != _prevMouseY);
        _prevMouseX = mouse.X;
        _prevMouseY = mouse.Y;
        _hasMouseSample = true;

        var kbMove = 0f;
        if (keyboard.IsKeyDown(Keys.A) || keyboard.IsKeyDown(Keys.Left)) kbMove -= 1f;
        if (keyboard.IsKeyDown(Keys.D) || keyboard.IsKeyDown(Keys.Right)) kbMove += 1f;
        var kbDown = keyboard.IsKeyDown(Keys.S) || keyboard.IsKeyDown(Keys.Down);
        var kbJump = keyboard.IsKeyDown(Keys.Space) || keyboard.IsKeyDown(Keys.W) || keyboard.IsKeyDown(Keys.Up);
        var kbFire = mouse.LeftButton == ButtonState.Pressed;
        var kbMouseActive = kbMove != 0f || kbDown || kbJump || kbFire || mouseMoved || mouse.RightButton == ButtonState.Pressed;

        var padMove = 0f;
        var padDown = false;
        var padJump = false;
        var padFire = false;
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
            padFire = gamepad.Triggers.Right > 0.25f || gamepad.Buttons.RightShoulder == ButtonState.Pressed || gamepad.Buttons.X == ButtonState.Pressed;

            stickAimX = rightStick.X;
            stickAimY = -rightStick.Y; // MonoGame ThumbSticks.Y is +up; world/screen Y is +down.

            var rightStickActive = rightStick.X * rightStick.X + rightStick.Y * rightStick.Y >= InputRouter.StickDeadzone * InputRouter.StickDeadzone;
            gamepadActive = padMove != 0f || padDown || padJump || padFire || rightStickActive;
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
        };
    }

    public bool ExitRequested => Keyboard.GetState().IsKeyDown(Keys.Escape);
}
