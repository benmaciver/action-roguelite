using Hunter.Sim;

namespace Hunter.Tests;

public class CameraTests
{
    [Fact]
    public void Stationary_hunter_at_zero_flow_centers_camera_at_unit_zoom()
    {
        var cam = new Camera2D(worldWidth: 5760f, worldHeight: 1080f);
        cam.Snap(x: 2000f, y: 540f);

        for (var i = 0; i < 60; i++)
            cam.Update(hunterX: 2000f, hunterVX: 0f, aimX: 0f, flow: 0f, dt: Tuning.Dt);

        Assert.Equal(2000f, cam.X, 1);
        Assert.Equal(540f, cam.Y, 1);
        Assert.Equal(1.0f, cam.Zoom, 3);
    }

    [Fact]
    public void Velocity_and_aim_shift_camera_ahead_smoothly()
    {
        var cam = new Camera2D(worldWidth: 5760f, worldHeight: 1080f);
        cam.Snap(x: 2000f, y: 540f);

        // One tick should move only partway (smooth-damped, not instant snap)
        cam.Update(hunterX: 2000f, hunterVX: 600f, aimX: 400f, flow: 0f, dt: Tuning.Dt);
        Assert.True(cam.X > 2000f);
        Assert.True(cam.X < 2100f);

        // After settling, camera leads ahead of hunterX
        for (var i = 0; i < 120; i++)
            cam.Update(hunterX: 2000f, hunterVX: 600f, aimX: 400f, flow: 0f, dt: Tuning.Dt);

        Assert.True(cam.X > 2050f);
    }

    [Fact]
    public void Camera_clamps_horizontally_within_world_bounds()
    {
        var cam = new Camera2D(worldWidth: 5760f, worldHeight: 1080f);
        cam.Snap(x: 100f, y: 540f);

        for (var i = 0; i < 120; i++)
            cam.Update(hunterX: 50f, hunterVX: 0f, aimX: -300f, flow: 0f, dt: Tuning.Dt);

        Assert.Equal(CanvasViewport.CanvasWidth / 2f, cam.X, 1);

        cam.Snap(x: 5700f, y: 540f);
        for (var i = 0; i < 120; i++)
            cam.Update(hunterX: 5700f, hunterVX: 0f, aimX: 300f, flow: 0f, dt: Tuning.Dt);

        Assert.Equal(5760f - CanvasViewport.CanvasWidth / 2f, cam.X, 1);
    }

    [Fact]
    public void High_speed_or_flow_zooms_camera_out_smoothly()
    {
        var cam = new Camera2D(worldWidth: 5760f, worldHeight: 1080f);
        cam.Snap(x: 2880f, y: 540f);

        for (var i = 0; i < 120; i++)
            cam.Update(hunterX: 2880f, hunterVX: 0f, aimX: 0f, flow: 1.0f, dt: Tuning.Dt);

        Assert.InRange(cam.Zoom, 0.80f, 0.94f);
    }

    [Fact]
    public void Screen_to_world_and_world_to_screen_are_inverses()
    {
        var cam = new Camera2D(worldWidth: 5760f, worldHeight: 1080f);
        cam.Snap(x: 2400f, y: 540f);
        for (var i = 0; i < 60; i++)
            cam.Update(hunterX: 2400f, hunterVX: 0f, aimX: 0f, flow: 0.8f, dt: Tuning.Dt);

        var (sx, sy) = cam.WorldToScreen(2600f, 400f);
        var (wx, wy) = cam.ScreenToWorld(sx, sy);

        Assert.Equal(2600f, wx, 2);
        Assert.Equal(400f, wy, 2);
    }
}
