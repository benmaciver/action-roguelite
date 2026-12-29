using Hunter.Sim;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Hunter.Game;

/// <summary>Renders virtual touch sticks, action buttons, and circle primitives.</summary>
internal static class VirtualTouchOverlay
{
    public static void DrawVirtualTouchControls(
        SpriteBatch batch,
        Texture2D pixel,
        VirtualTouchLayout layout,
        VirtualTouchState state)
    {
        DrawVirtualStick(batch, pixel, layout.LeftStick, state.LeftStickX, state.LeftStickY, state.LeftStickHeld, new Color(110, 220, 255));
        DrawVirtualStick(batch, pixel, layout.RightStick, state.RightStickX, state.RightStickY, state.RightStickHeld, new Color(255, 160, 110));
        DrawVirtualButton(batch, pixel, layout.JumpButton, "JUMP", state.JumpHeld, new Color(120, 240, 170));
        DrawVirtualButton(batch, pixel, layout.CycleWeaponButton, "WPN", state.CycleWeaponHeld, new Color(255, 220, 110));
        DrawVirtualButton(batch, pixel, layout.PauseButton, "MENU", false, new Color(180, 210, 255));
    }

    static void DrawVirtualStick(
        SpriteBatch batch,
        Texture2D pixel,
        TouchCircle stick,
        float stickX,
        float stickY,
        bool held,
        Color accent)
    {
        var baseAlpha = held ? 0.22f : 0.12f;
        var ringAlpha = held ? 0.7f : 0.4f;
        DrawFilledCircle(batch, pixel, stick.CenterX, stick.CenterY, stick.Radius, Color.Black * baseAlpha);
        DrawCircleRing(batch, pixel, stick.CenterX, stick.CenterY, stick.Radius, 3f, accent * ringAlpha);

        var knobRadius = stick.Radius * 0.36f;
        var knobX = stick.CenterX + stickX * stick.Radius * 0.6f;
        var knobY = stick.CenterY + stickY * stick.Radius * 0.6f;
        DrawFilledCircle(batch, pixel, knobX, knobY, knobRadius, accent * (held ? 0.65f : 0.32f));
    }

    static void DrawVirtualButton(
        SpriteBatch batch,
        Texture2D pixel,
        TouchCircle button,
        string label,
        bool held,
        Color accent)
    {
        DrawFilledCircle(batch, pixel, button.CenterX, button.CenterY, button.Radius, accent * (held ? 0.42f : 0.16f));
        DrawCircleRing(batch, pixel, button.CenterX, button.CenterY, button.Radius, 3f, accent * (held ? 0.9f : 0.5f));
        var textScale = Math.Clamp((int)MathF.Round(button.Radius / 20f), 2, 4);
        PixelFont.DrawCentered(batch, pixel, label, (int)button.CenterX, (int)(button.CenterY - textScale * 2.5f), textScale,
            Color.White * (held ? 0.95f : 0.75f));
    }

    static void DrawFilledCircle(SpriteBatch batch, Texture2D pixel, float cx, float cy, float radius, Color color)
    {
        var r = (int)MathF.Ceiling(radius);
        for (var dy = -r; dy <= r; dy += 2)
        {
            var halfW = MathF.Sqrt(Math.Max(0f, radius * radius - dy * dy));
            var w = (int)MathF.Round(halfW * 2f);
            if (w <= 0) continue;
            batch.Draw(pixel, new Rectangle((int)MathF.Round(cx - halfW), (int)MathF.Round(cy + dy), w, 2), color);
        }
    }

    static void DrawCircleRing(SpriteBatch batch, Texture2D pixel, float cx, float cy, float radius, float thickness, Color color)
    {
        const int segments = 28;
        var step = MathF.Tau / segments;
        var segLen = MathF.Tau * radius / segments + 1.5f;
        for (var i = 0; i < segments; i++)
        {
            var angle = i * step;
            var px = cx + MathF.Cos(angle) * radius;
            var py = cy + MathF.Sin(angle) * radius;
            batch.Draw(pixel, new Vector2(px, py), null, color, angle + MathF.PI * 0.5f,
                new Vector2(0.5f, 0.5f), new Vector2(segLen, thickness), SpriteEffects.None, 0f);
        }
    }
}
