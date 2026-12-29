using Hunter.Sim;

namespace Hunter.Tests;

public class CameraTests
{
    [Fact]
    public void Stationary_hunter_at_zero_flow_centers_camera_at_base_zoom()
    {
        var cam = new Camera2D(worldWidth: 5760f, worldHeight: 1080f);
        cam.Snap(x: 2000f, y: 540f);

        for (var i = 0; i < 60; i++)
            cam.Update(hunterX: 2000f, hunterY: 540f, hunterVX: 0f, aimX: 0f, flow: 0f, dt: Tuning.Dt);

        Assert.Equal(2000f, cam.X, 1);
        Assert.Equal(540f, cam.Y, 1);
        Assert.Equal(1.5f, cam.Zoom, 3);
    }

    [Fact]
    public void Velocity_and_aim_shift_camera_ahead_smoothly()
    {
        var cam = new Camera2D(worldWidth: 5760f, worldHeight: 1080f);
        cam.Snap(x: 2000f, y: 540f);

        // One tick should move only partway (smooth-damped, not instant snap)
        cam.Update(hunterX: 2000f, hunterY: 540f, hunterVX: 600f, aimX: 400f, flow: 0f, dt: Tuning.Dt);
        Assert.True(cam.X > 2000f);
        Assert.True(cam.X < 2100f);

        // After settling, camera leads ahead of hunterX
        for (var i = 0; i < 120; i++)
            cam.Update(hunterX: 2000f, hunterY: 540f, hunterVX: 600f, aimX: 400f, flow: 0f, dt: Tuning.Dt);

        Assert.True(cam.X > 2050f);
    }

    [Fact]
    public void Camera_clamps_horizontally_within_world_bounds()
    {
        var cam = new Camera2D(worldWidth: 5760f, worldHeight: 1080f);
        cam.Snap(x: 100f, y: 540f);

        for (var i = 0; i < 120; i++)
            cam.Update(hunterX: 50f, hunterY: 540f, hunterVX: 0f, aimX: -300f, flow: 0f, dt: Tuning.Dt);

        Assert.Equal(CanvasViewport.CanvasWidth / (2f * 1.5f), cam.X, 1);

        cam.Snap(x: 5700f, y: 540f);
        for (var i = 0; i < 120; i++)
            cam.Update(hunterX: 5700f, hunterY: 540f, hunterVX: 0f, aimX: 300f, flow: 0f, dt: Tuning.Dt);

        Assert.Equal(5760f - CanvasViewport.CanvasWidth / (2f * 1.5f), cam.X, 1);
    }

    [Fact]
    public void High_speed_or_flow_zooms_camera_out_smoothly()
    {
        var cam = new Camera2D(worldWidth: 5760f, worldHeight: 1080f);
        cam.Snap(x: 2880f, y: 540f);

        for (var i = 0; i < 120; i++)
            cam.Update(hunterX: 2880f, hunterY: 540f, hunterVX: 0f, aimX: 0f, flow: 1.0f, dt: Tuning.Dt);

        Assert.InRange(cam.Zoom, 1.25f, 1.35f);
    }

    [Fact]
    public void Screen_to_world_and_world_to_screen_are_inverses()
    {
        var cam = new Camera2D(worldWidth: 5760f, worldHeight: 1080f);
        cam.Snap(x: 2400f, y: 540f);
        for (var i = 0; i < 60; i++)
            cam.Update(hunterX: 2400f, hunterY: 540f, hunterVX: 0f, aimX: 0f, flow: 0.8f, dt: Tuning.Dt);

        var (sx, sy) = cam.WorldToScreen(2600f, 400f);
        var (wx, wy) = cam.ScreenToWorld(sx, sy);

        Assert.Equal(2600f, wx, 2);
        Assert.Equal(400f, wy, 2);
    }

    [Fact]
    public void Constructor_and_snap_clamp_to_world_and_center_small_worlds()
    {
        var cam = new Camera2D(worldWidth: 3000f, worldHeight: 1080f);
        Assert.Equal(1500f, cam.X, 1);
        Assert.Equal(540f, cam.Y, 1);
        Assert.Equal(1.5f, cam.Zoom, 3);

        // At 1.5x zoom, halfViewY = 1080 / (2 * 1.5) = 360
        cam.Snap(x: 2000f, y: 100f);
        Assert.Equal(2000f, cam.X, 1);
        Assert.Equal(360f, cam.Y, 1);

        // World smaller than zoomed viewport stays centered at worldWidth / 2 and worldHeight / 2
        var smallCam = new Camera2D(worldWidth: 1200f, worldHeight: 600f);
        smallCam.Snap(x: 100f, y: 100f);
        Assert.Equal(600f, smallCam.X, 1);
        Assert.Equal(300f, smallCam.Y, 1);
    }

    [Fact]
    public void Partial_velocity_and_aim_settle_at_expected_lookahead_and_zoom()
    {
        var cam = new Camera2D(worldWidth: 5760f, worldHeight: 1080f);
        cam.Snap(x: 2000f, y: 540f);

        // Half of RunSpeed*1.2 (360 / 720 = 0.5) -> targetZoom = 1.5 - (1.5 - 1.29) * 0.5 = 1.395
        // velAhead = 360 * 0.22 = 79.2, aimAhead = (200 / 400) * 120 = 60 -> targetX = 2139.2
        for (var i = 0; i < 240; i++)
            cam.Update(hunterX: 2000f, hunterY: 540f, hunterVX: 360f, aimX: 200f, flow: 0f, dt: Tuning.Dt);

        Assert.Equal(1.395f, cam.Zoom, 3);
        Assert.Equal(2139.2f, cam.X, 1);
    }

    [Fact]
    public void Zoomed_out_camera_clamps_to_wider_half_view()
    {
        var cam = new Camera2D(worldWidth: 5760f, worldHeight: 1080f);
        cam.Snap(x: 1200f, y: 540f);

        for (var i = 0; i < 240; i++)
            cam.Update(hunterX: 50f, hunterY: 540f, hunterVX: 0f, aimX: 0f, flow: 1.0f, dt: Tuning.Dt);

        // Zoom = 1.29 -> halfView = 1920 / (2 * 1.29) ≈ 744.19
        Assert.Equal(1920f / (2f * 1.29f), cam.X, 1);
    }

    [Fact]
    public void Smooth_damping_advances_predictably_on_a_large_step()
    {
        var cam = new Camera2D(worldWidth: 5760f, worldHeight: 1080f);
        cam.Snap(x: 2000f, y: 540f);

        // Single step dt = 0.16s (equals PosSmoothTime, x = omega * dt = 2.0):
        // exp = 1 / (1 + 2 + 0.48*4 + 0.235*8) = 1 / 6.8 = 0.14705882
        // targetX = 2120 -> X = 2120 + (-120 - 240) * (1 / 6.8) ≈ 2067.06
        cam.Update(hunterX: 2000f, hunterY: 540f, hunterVX: 0f, aimX: 400f, flow: 0f, dt: 0.16f);
        Assert.Equal(2067.06f, cam.X, 1);
    }

    [Fact]
    public void Camera_follows_hunter_vertically_smoothly_and_clamps_to_world_bounds()
    {
        var cam = new Camera2D(worldWidth: 5760f, worldHeight: 1080f);
        cam.Snap(x: 2000f, y: 540f);

        // One tick moves partway toward hunterY = 700
        cam.Update(hunterX: 2000f, hunterY: 700f, hunterVX: 0f, aimX: 0f, flow: 0f, dt: Tuning.Dt);
        Assert.True(cam.Y > 540f);
        Assert.True(cam.Y < 700f);

        // Near bottom of room -> clamps to 1080 - 360 = 720
        for (var i = 0; i < 120; i++)
            cam.Update(hunterX: 2000f, hunterY: 1050f, hunterVX: 0f, aimX: 0f, flow: 0f, dt: Tuning.Dt);

        Assert.Equal(1080f - CanvasViewport.CanvasHeight / (2f * 1.5f), cam.Y, 1);

        // Near top of room -> clamps to 360
        for (var i = 0; i < 120; i++)
            cam.Update(hunterX: 2000f, hunterY: 30f, hunterVX: 0f, aimX: 0f, flow: 0f, dt: Tuning.Dt);

        Assert.Equal(CanvasViewport.CanvasHeight / (2f * 1.5f), cam.Y, 1);
    }

    [Fact]
    public void Zoomed_out_camera_clamps_vertically_to_taller_half_view()
    {
        var cam = new Camera2D(worldWidth: 5760f, worldHeight: 1080f);
        cam.Snap(x: 2000f, y: 540f);

        for (var i = 0; i < 240; i++)
            cam.Update(hunterX: 2000f, hunterY: 50f, hunterVX: 0f, aimX: 0f, flow: 1.0f, dt: Tuning.Dt);

        // Zoom = 1.29 -> halfViewY = 1080 / (2 * 1.29) ≈ 418.60
        Assert.Equal(CanvasViewport.CanvasHeight / (2f * 1.29f), cam.Y, 1);
    }

    [Fact]
    public void Zoom_scale_scales_base_and_flow_zoom_proportionally()
    {
        var wideCam = new Camera2D(worldWidth: 5760f, worldHeight: 1080f, zoomScale: 0.75f);
        wideCam.Snap(x: 2880f, y: 540f);
        Assert.Equal(1.5f * 0.75f, wideCam.Zoom, 3);

        for (var i = 0; i < 240; i++)
            wideCam.Update(hunterX: 2880f, hunterY: 540f, hunterVX: 0f, aimX: 0f, flow: 1.0f, dt: Tuning.Dt);
        Assert.Equal(1.29f * 0.75f, wideCam.Zoom, 0.001f);

        var tightCam = new Camera2D(worldWidth: 5760f, worldHeight: 1080f, zoomScale: 1.25f);
        tightCam.Snap(x: 2880f, y: 540f);
        Assert.Equal(1.5f * 1.25f, tightCam.Zoom, 3);

        for (var i = 0; i < 240; i++)
            tightCam.Update(hunterX: 2880f, hunterY: 540f, hunterVX: 0f, aimX: 0f, flow: 1.0f, dt: Tuning.Dt);
        Assert.Equal(1.29f * 1.25f, tightCam.Zoom, 0.001f);
    }

    [Fact]
    public void SetZoomScale_updates_zoom_immediately_and_reclamps_position()
    {
        var cam = new Camera2D(worldWidth: 5760f, worldHeight: 1080f, zoomScale: 1.25f);
        // At 1.25x scale (zoom 1.875), min X is 1920 / (2 * 1.875) = 512
        cam.Snap(x: 512f, y: 540f);
        Assert.Equal(512f, cam.X, 1);

        // Live zoom out to 0.75x scale (zoom 1.125) without calling Update()
        cam.SetZoomScale(0.75f);
        Assert.Equal(1.5f * 0.75f, cam.Zoom, 3);
        // halfViewX at 1.125 zoom is 1920 / (2 * 1.125) = 853.33
        Assert.Equal(CanvasViewport.CanvasWidth / (2f * 1.5f * 0.75f), cam.X, 1);
    }
}
