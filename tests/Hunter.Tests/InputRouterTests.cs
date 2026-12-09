using Hunter.Sim;

namespace Hunter.Tests;

public class InputRouterTests
{
    [Fact]
    public void Defaults_to_keyboard_mouse_and_uses_mouse_delta()
    {
        var router = new InputRouter();
        Assert.Equal(InputDeviceKind.KeyboardMouse, router.ActiveDevice);

        var (ax, ay) = router.Update(
            kbMouseActive: true, gamepadActive: false,
            mouseDeltaX: 250f, mouseDeltaY: -100f,
            stickAimX: 0f, stickAimY: 0f);

        Assert.Equal(InputDeviceKind.KeyboardMouse, router.ActiveDevice);
        Assert.Equal(250f, ax, 2);
        Assert.Equal(-100f, ay, 2);
    }

    [Fact]
    public void Switches_automatically_between_gamepad_and_keyboard_mouse()
    {
        var router = new InputRouter();

        router.Update(kbMouseActive: false, gamepadActive: true, 0f, 0f, 1f, 0f);
        Assert.Equal(InputDeviceKind.Gamepad, router.ActiveDevice);

        router.Update(kbMouseActive: true, gamepadActive: false, 100f, 50f, 0f, 0f);
        Assert.Equal(InputDeviceKind.KeyboardMouse, router.ActiveDevice);
    }

    [Fact]
    public void Gamepad_right_stick_places_aim_on_ring_reticle_and_retains_last_angle()
    {
        var router = new InputRouter(ringRadius: 140f);

        // Aim straight down (+Y in world space)
        var (ax1, ay1) = router.Update(
            kbMouseActive: false, gamepadActive: true,
            mouseDeltaX: 0f, mouseDeltaY: 0f,
            stickAimX: 0f, stickAimY: 0.9f);

        Assert.Equal(0f, ax1, 1);
        Assert.Equal(140f, ay1, 1);

        // Release stick (inside deadzone) -> retains last angle on ring
        var (ax2, ay2) = router.Update(
            kbMouseActive: false, gamepadActive: false,
            mouseDeltaX: 0f, mouseDeltaY: 0f,
            stickAimX: 0.05f, stickAimY: 0.05f);

        Assert.Equal(0f, ax2, 1);
        Assert.Equal(140f, ay2, 1);
    }

    [Fact]
    public void Idle_frame_with_no_active_input_keeps_keyboard_mouse_active()
    {
        var router = new InputRouter();
        router.Update(
            kbMouseActive: false, gamepadActive: false,
            mouseDeltaX: 0f, mouseDeltaY: 0f,
            stickAimX: 0f, stickAimY: 0f);

        Assert.Equal(InputDeviceKind.KeyboardMouse, router.ActiveDevice);
    }

    [Fact]
    public void Stick_exactly_at_deadzone_boundary_updates_gamepad_aim_angle()
    {
        var router = new InputRouter(ringRadius: 140f);
        var (ax0, ay0) = router.Update(
            kbMouseActive: false, gamepadActive: true,
            mouseDeltaX: 0f, mouseDeltaY: 0f,
            stickAimX: 1f, stickAimY: 0f);

        Assert.Equal(140f, ax0, 1);
        Assert.Equal(0f, ay0, 1);

        var (ax, ay) = router.Update(
            kbMouseActive: false, gamepadActive: true,
            mouseDeltaX: 0f, mouseDeltaY: 0f,
            stickAimX: 0f, stickAimY: InputRouter.StickDeadzone);

        Assert.Equal(0f, ax, 1);
        Assert.Equal(140f, ay, 1);
    }

    [Fact]
    public void UpdateDevice_switches_active_device_without_aim_input()
    {
        var router = new InputRouter();
        router.UpdateDevice(kbMouseActive: false, gamepadActive: true);
        Assert.Equal(InputDeviceKind.Gamepad, router.ActiveDevice);

        router.UpdateDevice(kbMouseActive: false, gamepadActive: false);
        Assert.Equal(InputDeviceKind.Gamepad, router.ActiveDevice);

        router.UpdateDevice(kbMouseActive: true, gamepadActive: false);
        Assert.Equal(InputDeviceKind.KeyboardMouse, router.ActiveDevice);
    }
}
