namespace Hunter.Sim;

/// <summary>
/// Smooth-damped horizontal-scrolling camera with velocity/aim look-ahead and speed/Flow zoom-out.
/// No screen shake or hitstop.
/// </summary>
public sealed class Camera2D
{
    const float PosSmoothTime = 0.16f;
    const float ZoomSmoothTime = 0.35f;
    const float MinZoom = 0.86f;
    const float VelocityLookAheadSec = 0.22f;
    const float MaxVelocityLookAhead = 180f;
    const float MaxAimLookAhead = 120f;
    const float AimNormalizeRange = 400f;

    readonly float _worldWidth;
    readonly float _worldHeight;
    float _velX;
    float _velZoom;

    public float X { get; private set; }
    public float Y { get; private set; }
    public float Zoom { get; private set; } = 1.0f;

    public Camera2D(float worldWidth, float worldHeight)
    {
        _worldWidth = worldWidth;
        _worldHeight = worldHeight;
        Zoom = 1.0f;
        Y = _worldHeight / 2f;
        X = ClampX(_worldWidth / 2f);
    }

    public void Snap(float x, float y)
    {
        Zoom = 1.0f;
        _velX = 0f;
        _velZoom = 0f;
        Y = _worldHeight / 2f;
        X = ClampX(x);
    }

    public void Update(float hunterX, float hunterVX, float aimX, float flow, float dt)
    {
        if (dt <= 0f) return;

        var speedFactor = Math.Clamp(MathF.Abs(hunterVX) / (Tuning.RunSpeed * 1.2f), 0f, 1f);
        var zoomFactor = Math.Max(Math.Clamp(flow, 0f, 1f), speedFactor);
        var targetZoom = 1.0f - (1.0f - MinZoom) * zoomFactor;
        Zoom = Math.Clamp(SmoothDamp(Zoom, targetZoom, ref _velZoom, ZoomSmoothTime, dt), MinZoom, 1.0f);

        var velAhead = Math.Clamp(hunterVX * VelocityLookAheadSec, -MaxVelocityLookAhead, MaxVelocityLookAhead);
        var aimAhead = Math.Clamp(aimX / AimNormalizeRange, -1f, 1f) * MaxAimLookAhead;
        var targetX = ClampX(hunterX + velAhead + aimAhead);
        X = ClampX(SmoothDamp(X, targetX, ref _velX, PosSmoothTime, dt));
        Y = _worldHeight / 2f;
    }

    public (float X, float Y) WorldToScreen(float wx, float wy) => (
        (wx - X) * Zoom + CanvasViewport.CanvasWidth / 2f,
        (wy - Y) * Zoom + CanvasViewport.CanvasHeight / 2f);

    public (float X, float Y) ScreenToWorld(float sx, float sy) => (
        (sx - CanvasViewport.CanvasWidth / 2f) / Zoom + X,
        (sy - CanvasViewport.CanvasHeight / 2f) / Zoom + Y);

    float ClampX(float x)
    {
        var halfView = CanvasViewport.CanvasWidth / (2f * Zoom);
        if (_worldWidth <= halfView * 2f) return _worldWidth / 2f;
        return Math.Clamp(x, halfView, _worldWidth - halfView);
    }

    static float SmoothDamp(float current, float target, ref float velocity, float smoothTime, float dt)
    {
        var omega = 2f / Math.Max(0.0001f, smoothTime);
        var x = omega * dt;
        var exp = 1f / (1f + x + 0.48f * x * x + 0.235f * x * x * x);
        var change = current - target;
        var temp = (velocity + omega * change) * dt;
        velocity = (velocity - omega * temp) * exp;
        return target + (change + temp) * exp;
    }
}
