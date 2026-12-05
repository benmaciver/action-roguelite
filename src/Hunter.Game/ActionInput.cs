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
        var k = Keyboard.GetState();
        var m = Mouse.GetState();
        var g = GamePad.GetState(PlayerIndex.One);

        var mouseMoved = _hasMouseSample && (m.X != _prevMouseX || m.Y != _prevMouseY);
        _prevMouseX = m.X;
        _prevMouseY = m.Y;
        _hasMouseSample = true;

        var kbMove = 0f;
        if (k.IsKeyDown(Keys.A) || k.IsKeyDown(Keys.Left)) kbMove -= 1f;
        if (k.IsKeyDown(Keys.D) || k.IsKeyDown(Keys.Right)) kbMove += 1f;
        var kbDown = k.IsKeyDown(Keys.S) || k.IsKeyDown(Keys.Down);
        var kbJump = k.IsKeyDown(Keys.Space) || k.IsKeyDown(Keys.W) || k.IsKeyDown(Keys.Up);
        var kbFire = m.LeftButton == ButtonState.Pressed;
        var kbMouseActive = kbMove != 0f || kbDown || kbJump || kbFire || mouseMoved || m.RightButton == ButtonState.Pressed;

        var padMove = 0f;
        var padDown = false;
        var padJump = false;
        var padFire = false;
        var stickAimX = 0f;
        var stickAimY = 0f;
        var gamepadActive = false;

        if (g.IsConnected)
        {
            var ls = g.ThumbSticks.Left;
            var rs = g.ThumbSticks.Right;
            if (MathF.Abs(ls.X) >= InputRouter.StickDeadzone) padMove = ls.X;
            if (g.DPad.Left == ButtonState.Pressed) padMove -= 1f;
            if (g.DPad.Right == ButtonState.Pressed) padMove += 1f;

            padDown = ls.Y < -0.5f || g.DPad.Down == ButtonState.Pressed;
            padJump = g.Buttons.A == ButtonState.Pressed || g.Buttons.LeftShoulder == ButtonState.Pressed;
            padFire = g.Triggers.Right > 0.25f || g.Buttons.RightShoulder == ButtonState.Pressed || g.Buttons.X == ButtonState.Pressed;

            stickAimX = rs.X;
            stickAimY = -rs.Y; // MonoGame ThumbSticks.Y is +up; world/screen Y is +down.

            var rsActive = rs.X * rs.X + rs.Y * rs.Y >= InputRouter.StickDeadzone * InputRouter.StickDeadzone;
            gamepadActive = padMove != 0f || padDown || padJump || padFire || rsActive;
        }

        var (mx, my) = view.WindowToCanvas(m.X, m.Y);
        var (worldMx, worldMy) = camera.ScreenToWorld((float)mx, (float)my);
        var (aimX, aimY) = _router.Update(
            kbMouseActive,
            gamepadActive,
            worldMx - hunterWorldCenter.X,
            worldMy - hunterWorldCenter.Y,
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
