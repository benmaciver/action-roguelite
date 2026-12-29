using Hunter.Sim;

namespace Hunter.Tests;

public class VirtualTouchControlsTests
{
    [Fact]
    public void Layout_places_sticks_in_wide_screen_letterbox_margins_respecting_safe_area()
    {
        var viewport = CanvasViewport.Fit(2400, 1080);
        var safeArea = new ScreenSafeArea(Left: 80f, Top: 10f, Right: 40f, Bottom: 24f);

        var layout = VirtualTouchLayout.Compute(2400, 1080, safeArea);

        // Left stick center sits inside left letterbox space (< viewport.OffsetX) and respects left safe area
        Assert.True(layout.LeftStick.CenterX - layout.LeftStick.Radius >= safeArea.Left);
        Assert.True(layout.LeftStick.CenterX < viewport.OffsetX);

        // Right stick center sits inside right letterbox space (> viewport.OffsetX + canvasWidth) and respects right safe area
        var canvasRight = viewport.OffsetX + CanvasViewport.CanvasWidth * viewport.Scale;
        Assert.True(layout.RightStick.CenterX + layout.RightStick.Radius <= 2400f - safeArea.Right);
        Assert.True(layout.RightStick.CenterX > canvasRight);

        // All controls stay within vertical safe area and do not overlap each other
        TouchCircle[] controls = [layout.LeftStick, layout.RightStick, layout.JumpButton, layout.CycleWeaponButton, layout.PauseButton];
        Assert.True(layout.PauseButton.CenterX > layout.LeftStick.CenterX);
        Assert.True(layout.PauseButton.CenterY < layout.RightStick.CenterY);
        foreach (var c in controls)
        {
            Assert.True(c.CenterY - c.Radius >= safeArea.Top);
            Assert.True(c.CenterY + c.Radius <= 1080f - safeArea.Bottom);
            Assert.True(c.CenterX - c.Radius >= safeArea.Left);
            Assert.True(c.CenterX + c.Radius <= 2400f - safeArea.Right);
        }

        for (var i = 0; i < controls.Length; i++)
        {
            for (var j = i + 1; j < controls.Length; j++)
            {
                var dx = controls[i].CenterX - controls[j].CenterX;
                var dy = controls[i].CenterY - controls[j].CenterY;
                var dist = MathF.Sqrt(dx * dx + dy * dy);
                Assert.True(dist > controls[i].Radius + controls[j].Radius,
                    $"Control {i} and {j} overlap: dist={dist}, sumRadii={controls[i].Radius + controls[j].Radius}");
            }
        }
    }

    [Fact]
    public void Multi_touch_tracks_left_stick_right_stick_jump_and_cycle_independently()
    {
        var layout = VirtualTouchLayout.Compute(2400, 1080);
        var controller = new VirtualTouchController();

        var state = controller.Update(
            [
                new TouchPoint(1, layout.LeftStick.CenterX + layout.LeftStick.Radius * 0.6f, layout.LeftStick.CenterY),
                new TouchPoint(2, layout.RightStick.CenterX, layout.RightStick.CenterY - layout.RightStick.Radius * 0.8f),
                new TouchPoint(3, layout.JumpButton.CenterX, layout.JumpButton.CenterY),
                new TouchPoint(4, layout.CycleWeaponButton.CenterX, layout.CycleWeaponButton.CenterY),
            ],
            layout);

        Assert.True(state.LeftStickHeld);
        Assert.Equal(0.6f, state.LeftStickX, 2);
        Assert.Equal(0f, state.LeftStickY, 2);

        Assert.True(state.RightStickHeld);
        Assert.Equal(0f, state.RightStickX, 2);
        Assert.Equal(-0.8f, state.RightStickY, 2);

        Assert.True(state.JumpHeld);
        Assert.True(state.CycleWeaponHeld);

        // Release jump (3) and left stick (1); right stick (2) and cycle (4) remain active
        var next = controller.Update(
            [
                new TouchPoint(2, layout.RightStick.CenterX + layout.RightStick.Radius * 0.5f, layout.RightStick.CenterY),
                new TouchPoint(4, layout.CycleWeaponButton.CenterX, layout.CycleWeaponButton.CenterY),
            ],
            layout);

        Assert.False(next.LeftStickHeld);
        Assert.Equal(0f, next.LeftStickX);
        Assert.False(next.JumpHeld);
        Assert.True(next.RightStickHeld);
        Assert.Equal(0.5f, next.RightStickX, 2);
        Assert.True(next.CycleWeaponHeld);
    }

    [Fact]
    public void Dragging_captured_stick_pointer_outside_radius_clamps_and_does_not_trigger_buttons()
    {
        var layout = VirtualTouchLayout.Compute(2400, 1080);
        var controller = new VirtualTouchController();

        // Capture pointer 10 on RightStick
        controller.Update([new TouchPoint(10, layout.RightStick.CenterX, layout.RightStick.CenterY)], layout);

        // Drag pointer 10 directly onto JumpButton (far outside RightStick)
        var dragged = controller.Update([new TouchPoint(10, layout.JumpButton.CenterX, layout.JumpButton.CenterY)], layout);

        Assert.True(dragged.RightStickHeld);
        Assert.False(dragged.JumpHeld);
        var mag = MathF.Sqrt(dragged.RightStickX * dragged.RightStickX + dragged.RightStickY * dragged.RightStickY);
        Assert.Equal(1f, mag, 3);
    }

    [Fact]
    public void Stick_deadzone_zeros_small_displacement_and_preserves_held_state()
    {
        var layout = VirtualTouchLayout.Compute(1920, 1080);
        var controller = new VirtualTouchController(deadzone: 0.25f);

        var inside = controller.Update(
            [
                new TouchPoint(1, layout.LeftStick.CenterX + layout.LeftStick.Radius * 0.2f, layout.LeftStick.CenterY),
                new TouchPoint(2, layout.RightStick.CenterX, layout.RightStick.CenterY + layout.RightStick.Radius * 0.2f),
            ],
            layout);

        Assert.True(inside.LeftStickHeld);
        Assert.Equal(0f, inside.LeftStickX);
        Assert.Equal(0f, inside.LeftStickY);
        Assert.True(inside.RightStickHeld);
        Assert.Equal(0f, inside.RightStickX);
        Assert.Equal(0f, inside.RightStickY);

        var outside = controller.Update(
            [
                new TouchPoint(1, layout.LeftStick.CenterX, layout.LeftStick.CenterY + layout.LeftStick.Radius * 0.8f),
                new TouchPoint(2, layout.RightStick.CenterX + layout.RightStick.Radius * 0.6f, layout.RightStick.CenterY),
            ],
            layout);

        Assert.Equal(0f, outside.LeftStickX, 2);
        Assert.Equal(0.8f, outside.LeftStickY, 2);
        Assert.Equal(0.6f, outside.RightStickX, 2);
        Assert.Equal(0f, outside.RightStickY, 2);
    }
}
