using Hunter.Sim;

namespace Hunter.Tests;

public class InputRouterTests
{
    [Fact]
    public void Defaults_to_keyboard_mouse_and_uses_mouse_world_delta()
    {
        var router = new InputRouter();
        Assert.Equal(InputDeviceKind.KeyboardMouse, router.ActiveDevice);

        var snap = router.Update(new RawGameplayInput
        {
            MouseFireHeld = true,
            MouseWorldDeltaX = 250f,
            MouseWorldDeltaY = -100f,
        });

        Assert.Equal(InputDeviceKind.KeyboardMouse, router.ActiveDevice);
        Assert.True(snap.Fire);
        Assert.Equal(250f, snap.AimX, 2);
        Assert.Equal(-100f, snap.AimY, 2);
    }

    [Fact]
    public void Switches_automatically_between_gamepad_and_keyboard_mouse()
    {
        var router = new InputRouter();

        router.Update(new RawGameplayInput { PadRightStickX = 1f });
        Assert.Equal(InputDeviceKind.Gamepad, router.ActiveDevice);

        router.Update(new RawGameplayInput
        {
            KbMoveX = 1f,
            MouseWorldDeltaX = 100f,
            MouseWorldDeltaY = 50f,
        });
        Assert.Equal(InputDeviceKind.KeyboardMouse, router.ActiveDevice);
    }

    [Fact]
    public void Keyboard_mouse_wins_when_both_devices_are_active_on_same_tick()
    {
        var router = new InputRouter();

        router.Update(new RawGameplayInput { PadRightStickX = 1f });
        Assert.Equal(InputDeviceKind.Gamepad, router.ActiveDevice);

        var snap = router.Update(new RawGameplayInput
        {
            KbJumpHeld = true,
            PadJumpHeld = true,
            MouseWorldDeltaX = 40f,
            MouseWorldDeltaY = -20f,
            PadRightStickX = 0f,
            PadRightStickY = 1f,
        });

        Assert.Equal(InputDeviceKind.KeyboardMouse, router.ActiveDevice);
        Assert.Equal(40f, snap.AimX, 2);
        Assert.Equal(-20f, snap.AimY, 2);
    }

    [Fact]
    public void Gamepad_right_stick_places_aim_on_ring_reticle_and_retains_last_angle()
    {
        var router = new InputRouter(ringRadius: 140f);

        // Aim straight down (+Y in world space)
        var snap1 = router.Update(new RawGameplayInput { PadRightStickY = 0.9f });

        Assert.Equal(0f, snap1.AimX, 1);
        Assert.Equal(140f, snap1.AimY, 1);

        // Release stick (inside deadzone) -> retains last angle on ring
        var snap2 = router.Update(new RawGameplayInput { PadRightStickX = 0.05f, PadRightStickY = 0.05f });

        Assert.Equal(0f, snap2.AimX, 1);
        Assert.Equal(140f, snap2.AimY, 1);
    }

    [Fact]
    public void Idle_frame_with_no_active_input_keeps_keyboard_mouse_active()
    {
        var router = new InputRouter();
        router.Update(new RawGameplayInput());

        Assert.Equal(InputDeviceKind.KeyboardMouse, router.ActiveDevice);
    }

    [Fact]
    public void Stick_exactly_at_deadzone_boundary_updates_gamepad_aim_angle()
    {
        var router = new InputRouter(ringRadius: 140f);
        var snap0 = router.Update(new RawGameplayInput { PadRightStickX = 1f });

        Assert.Equal(140f, snap0.AimX, 1);
        Assert.Equal(0f, snap0.AimY, 1);

        var snap1 = router.Update(new RawGameplayInput { PadRightStickY = InputRouter.StickDeadzone });

        Assert.Equal(0f, snap1.AimX, 1);
        Assert.Equal(140f, snap1.AimY, 1);
    }

    [Fact]
    public void Left_stick_deadzone_ignores_small_deflection_and_clamps_combined_move_axis()
    {
        var router = new InputRouter();

        var deadzoneSnap = router.Update(new RawGameplayInput { PadLeftStickX = InputRouter.StickDeadzone - 0.05f });
        Assert.Equal(0f, deadzoneSnap.MoveX);
        Assert.Equal(InputDeviceKind.KeyboardMouse, router.ActiveDevice);

        var activeSnap = router.Update(new RawGameplayInput { PadLeftStickX = InputRouter.StickDeadzone });
        Assert.Equal(InputRouter.StickDeadzone, activeSnap.MoveX, 3);
        Assert.Equal(InputDeviceKind.Gamepad, router.ActiveDevice);

        var clampedSnap = router.Update(new RawGameplayInput
        {
            KbMoveX = 1f,
            PadLeftStickX = 0.8f,
            PadDpadRight = true,
        });
        Assert.Equal(1f, clampedSnap.MoveX);
    }

    [Fact]
    public void Left_stick_down_and_right_trigger_thresholds_drive_actions_and_gamepad_activity()
    {
        var router = new InputRouter();

        var belowThresholds = router.Update(new RawGameplayInput
        {
            PadLeftStickY = InputRouter.DownStickThreshold,
            PadRightTrigger = InputRouter.TriggerThreshold,
        });
        Assert.False(belowThresholds.Down);
        Assert.False(belowThresholds.Fire);
        Assert.Equal(InputDeviceKind.KeyboardMouse, router.ActiveDevice);

        var aboveThresholds = router.Update(new RawGameplayInput
        {
            PadLeftStickY = InputRouter.DownStickThreshold + 0.01f,
            PadRightTrigger = InputRouter.TriggerThreshold + 0.01f,
        });
        Assert.True(aboveThresholds.Down);
        Assert.True(aboveThresholds.Fire);
        Assert.Equal(InputDeviceKind.Gamepad, router.ActiveDevice);
    }

    [Fact]
    public void Mouse_screen_move_and_scroll_wheel_deltas_ignore_initial_sample_and_switch_device()
    {
        var router = new InputRouter();

        // First sample establishes baseline mouse position and scroll wheel without triggering mouseMoved/scroll
        var first = router.Update(new RawGameplayInput
        {
            MouseScreenX = 500,
            MouseScreenY = 300,
            MouseScrollWheel = 120,
            PadRightStickX = 1f,
        });
        Assert.Equal(0, first.WeaponScrollDelta);
        Assert.Equal(InputDeviceKind.Gamepad, router.ActiveDevice);

        // Moving mouse on screen switches back to KeyboardMouse
        var moved = router.Update(new RawGameplayInput
        {
            MouseScreenX = 504,
            MouseScreenY = 300,
            MouseScrollWheel = 120,
        });
        Assert.Equal(InputDeviceKind.KeyboardMouse, router.ActiveDevice);
        Assert.Equal(0, moved.WeaponScrollDelta);

        // Switch to gamepad, then scroll wheel down (negative delta -> +1 next weapon)
        router.Update(new RawGameplayInput
        {
            MouseScreenX = 504,
            MouseScreenY = 300,
            MouseScrollWheel = 120,
            PadRightStickX = 1f,
        });
        Assert.Equal(InputDeviceKind.Gamepad, router.ActiveDevice);

        var scrollDown = router.Update(new RawGameplayInput
        {
            MouseScreenX = 504,
            MouseScreenY = 300,
            MouseScrollWheel = 0,
        });
        Assert.Equal(1, scrollDown.WeaponScrollDelta);
        Assert.Equal(InputDeviceKind.KeyboardMouse, router.ActiveDevice);

        var scrollUp = router.Update(new RawGameplayInput
        {
            MouseScreenX = 504,
            MouseScreenY = 300,
            MouseScrollWheel = 120,
        });
        Assert.Equal(-1, scrollUp.WeaponScrollDelta);
    }

    [Fact]
    public void Touch_activates_and_switches_automatically_with_gamepad_and_keyboard_mouse()
    {
        var router = new InputRouter();

        router.Update(new RawGameplayInput { TouchLeftStickX = 0.5f });
        Assert.Equal(InputDeviceKind.Touch, router.ActiveDevice);

        router.Update(new RawGameplayInput { PadLeftStickX = 0.5f });
        Assert.Equal(InputDeviceKind.Gamepad, router.ActiveDevice);

        router.Update(new RawGameplayInput { TouchJumpHeld = true });
        Assert.Equal(InputDeviceKind.Touch, router.ActiveDevice);

        router.Update(new RawGameplayInput { KbMoveX = 1f });
        Assert.Equal(InputDeviceKind.KeyboardMouse, router.ActiveDevice);
    }

    [Fact]
    public void Touch_left_stick_deadzone_movement_and_downward_drop_through()
    {
        var router = new InputRouter();

        // Inside deadzone and below drop-through threshold -> ignored, stays KeyboardMouse
        var deadzoneSnap = router.Update(new RawGameplayInput
        {
            TouchLeftStickX = InputRouter.StickDeadzone - 0.05f,
            TouchLeftStickY = InputRouter.DownStickThreshold,
        });
        Assert.Equal(0f, deadzoneSnap.MoveX);
        Assert.False(deadzoneSnap.Down);
        Assert.Equal(InputDeviceKind.KeyboardMouse, router.ActiveDevice);

        // At horizontal deadzone boundary -> activates Touch and moves
        var moveSnap = router.Update(new RawGameplayInput { TouchLeftStickX = InputRouter.StickDeadzone });
        Assert.Equal(InputRouter.StickDeadzone, moveSnap.MoveX, 3);
        Assert.Equal(InputDeviceKind.Touch, router.ActiveDevice);

        // Past downward drop-through threshold -> triggers Down
        var downSnap = router.Update(new RawGameplayInput
        {
            TouchLeftStickY = InputRouter.DownStickThreshold + 0.01f,
        });
        Assert.True(downSnap.Down);
        Assert.Equal(InputDeviceKind.Touch, router.ActiveDevice);

        // Clamped when combined with other move sources
        var clampedSnap = router.Update(new RawGameplayInput
        {
            TouchLeftStickX = 0.8f,
            PadLeftStickX = 0.8f,
        });
        Assert.Equal(1f, clampedSnap.MoveX);
    }

    [Fact]
    public void Touch_right_stick_aims_on_ring_fires_past_deadzone_and_retains_last_angle()
    {
        var router = new InputRouter(ringRadius: 140f);

        // Inside deadzone -> does not activate Touch or fire
        var belowDeadzone = router.Update(new RawGameplayInput
        {
            TouchRightStickX = 0.1f,
            TouchRightStickY = 0.1f,
        });
        Assert.False(belowDeadzone.Fire);
        Assert.Equal(InputDeviceKind.KeyboardMouse, router.ActiveDevice);

        // At deadzone boundary straight down (+Y) -> activates Touch, aims on ring, and fires
        var atDeadzone = router.Update(new RawGameplayInput
        {
            TouchRightStickY = InputRouter.StickDeadzone,
        });
        Assert.Equal(InputDeviceKind.Touch, router.ActiveDevice);
        Assert.True(atDeadzone.Fire);
        Assert.Equal(0f, atDeadzone.AimX, 1);
        Assert.Equal(140f, atDeadzone.AimY, 1);

        // Release right stick (inside deadzone) -> retains last angle on ring and stops firing
        var released = router.Update(new RawGameplayInput
        {
            TouchRightStickX = 0.05f,
            TouchRightStickY = 0.05f,
        });
        Assert.Equal(InputDeviceKind.Touch, router.ActiveDevice);
        Assert.False(released.Fire);
        Assert.Equal(0f, released.AimX, 1);
        Assert.Equal(140f, released.AimY, 1);
    }

    [Fact]
    public void Touch_jump_and_weapon_cycle_pass_through_to_snapshot()
    {
        var router = new InputRouter();

        var jumpSnap = router.Update(new RawGameplayInput { TouchJumpHeld = true });
        Assert.True(jumpSnap.JumpHeld);
        Assert.False(jumpSnap.CycleWeaponHeld);
        Assert.Equal(InputDeviceKind.Touch, router.ActiveDevice);

        // Switch to gamepad so we can verify TouchCycleWeaponHeld also activates Touch
        router.Update(new RawGameplayInput { PadLeftStickX = 1f });
        Assert.Equal(InputDeviceKind.Gamepad, router.ActiveDevice);

        var cycleSnap = router.Update(new RawGameplayInput { TouchCycleWeaponHeld = true });
        Assert.False(cycleSnap.JumpHeld);
        Assert.True(cycleSnap.CycleWeaponHeld);
        Assert.Equal(InputDeviceKind.Touch, router.ActiveDevice);
    }

    [Fact]
    public void Touch_any_active_switches_from_gamepad_to_touch_even_without_stick_or_button_activation()
    {
        var router = new InputRouter();

        router.Update(new RawGameplayInput { PadLeftStickX = 0.8f });
        Assert.Equal(InputDeviceKind.Gamepad, router.ActiveDevice);

        router.Update(new RawGameplayInput { TouchAnyActive = true });
        Assert.Equal(InputDeviceKind.Touch, router.ActiveDevice);
    }
}
