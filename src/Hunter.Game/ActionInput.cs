using Hunter.Sim;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Hunter.Game;

/// <summary>Maps keyboard/mouse devices to abstract actions (no remapping).</summary>
public sealed class ActionInput
{
    public InputSnapshot Sample(Vector2 hunterCanvasPos, CanvasViewport view)
    {
        var k = Keyboard.GetState();
        var m = Mouse.GetState();
        float move = 0;
        if (k.IsKeyDown(Keys.A) || k.IsKeyDown(Keys.Left)) move -= 1;
        if (k.IsKeyDown(Keys.D) || k.IsKeyDown(Keys.Right)) move += 1;
        var (mx, my) = view.WindowToCanvas(m.X, m.Y);
        return new InputSnapshot
        {
            MoveX = move,
            Down = k.IsKeyDown(Keys.S) || k.IsKeyDown(Keys.Down),
            JumpHeld = k.IsKeyDown(Keys.Space) || k.IsKeyDown(Keys.W) || k.IsKeyDown(Keys.Up),
            Fire = m.LeftButton == ButtonState.Pressed,
            AimX = (float)mx - hunterCanvasPos.X,
            AimY = (float)my - hunterCanvasPos.Y,
        };
    }

    public bool ExitRequested => Keyboard.GetState().IsKeyDown(Keys.Escape);
}
