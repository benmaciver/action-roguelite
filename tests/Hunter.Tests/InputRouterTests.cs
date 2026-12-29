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
    public void UpdateMenuDevice_switches_immediately_on_gamepad_key_mouse_button_or_mouse_move()
    {
        var router = new InputRouter();
        router.UpdateMenuDevice(anyKeyDown: false, anyMouseButtonDown: false, mouseScreenX: 100, mouseScreenY: 100, mouseScrollWheel: 0, anyGamepadActive: false);
        Assert.Equal(InputDeviceKind.KeyboardMouse, router.ActiveDevice);

        // Gamepad input switches to Gamepad immediately
        router.UpdateMenuDevice(anyKeyDown: false, anyMouseButtonDown: false, mouseScreenX: 100, mouseScreenY: 100, mouseScrollWheel: 0, anyGamepadActive: true);
        Assert.Equal(InputDeviceKind.Gamepad, router.ActiveDevice);

        // Idle frame keeps Gamepad
        router.UpdateMenuDevice(anyKeyDown: false, anyMouseButtonDown: false, mouseScreenX: 100, mouseScreenY: 100, mouseScrollWheel: 0, anyGamepadActive: false);
        Assert.Equal(InputDeviceKind.Gamepad, router.ActiveDevice);

        // Mouse move switches back to KeyboardMouse
        router.UpdateMenuDevice(anyKeyDown: false, anyMouseButtonDown: false, mouseScreenX: 105, mouseScreenY: 100, mouseScrollWheel: 0, anyGamepadActive: false);
        Assert.Equal(InputDeviceKind.KeyboardMouse, router.ActiveDevice);

        // Gamepad again, then keyboard key switches back
        router.UpdateMenuDevice(anyKeyDown: false, anyMouseButtonDown: false, mouseScreenX: 105, mouseScreenY: 100, mouseScrollWheel: 0, anyGamepadActive: true);
        Assert.Equal(InputDeviceKind.Gamepad, router.ActiveDevice);
        router.UpdateMenuDevice(anyKeyDown: true, anyMouseButtonDown: false, mouseScreenX: 105, mouseScreenY: 100, mouseScrollWheel: 0, anyGamepadActive: false);
        Assert.Equal(InputDeviceKind.KeyboardMouse, router.ActiveDevice);
    }

    [Fact]
    public void HasMouseMovedOrScrolled_peeks_without_consuming_scroll_delta()
    {
        var router = new InputRouter();

        Assert.False(router.HasMouseMovedOrScrolled(500, 300, 120));

        // Establish initial mouse sample
        router.Update(new RawGameplayInput
        {
            MouseScreenX = 500,
            MouseScreenY = 300,
            MouseScrollWheel = 120,
        });

        Assert.False(router.HasMouseMovedOrScrolled(500, 300, 120));
        Assert.True(router.HasMouseMovedOrScrolled(505, 300, 120));
        Assert.True(router.HasMouseMovedOrScrolled(500, 305, 120));
        Assert.True(router.HasMouseMovedOrScrolled(500, 300, 0));

        // Peeking scroll must not consume the scroll delta for the subsequent Update
        var snap = router.Update(new RawGameplayInput
        {
            MouseScreenX = 500,
            MouseScreenY = 300,
            MouseScrollWheel = 0,
        });
        Assert.Equal(1, snap.WeaponScrollDelta);
    }
}
