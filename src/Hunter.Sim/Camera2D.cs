namespace Hunter.Sim;

/// <summary>
/// Smooth-damped scrolling camera with velocity/aim look-ahead, vertical follow, and speed/Flow zoom-out.
/// No screen shake or hitstop.
/// </summary>
public sealed class Camera2D
{
    public const float MinZoomScale = 0.75f;
    public const float MaxZoomScale = 1.25f;

    const float PosSmoothTime = 0.16f;
    const float ZoomSmoothTime = 0.35f;
    const float BaseZoom = 1.5f;
    const float MinZoom = 1.29f;
    const float VelocityLookAheadSec = 0.22f;
    const float MaxVelocityLookAhead = 180f;
    const float MaxAimLookAhead = 120f;
    const float AimNormalizeRange = 400f;

    readonly float _worldWidth;
    readonly float _worldHeight;
    float _zoomScale;
    float _velX;
    float _velY;
    float _velZoom;

    public float X { get; private set; }
    public float Y { get; private set; }
    public float Zoom { get; private set; } = BaseZoom;

    public Camera2D(float worldWidth, float worldHeight, float zoomScale = 1f)
    {
        _worldWidth = worldWidth;
        _worldHeight = worldHeight;
        _zoomScale = ClampZoomScale(zoomScale);
        Zoom = BaseZoom * _zoomScale;
        X = ClampX(_worldWidth / 2f);
        Y = ClampY(_worldHeight / 2f);
    }

    public void SetZoomScale(float zoomScale)
    {
        var nextScale = ClampZoomScale(zoomScale);
        var ratio = nextScale / _zoomScale;
        _zoomScale = nextScale;
        Zoom = Math.Clamp(Zoom * ratio, MinZoom * _zoomScale, BaseZoom * _zoomScale);
        X = ClampX(X);
        Y = ClampY(Y);
    }

    public void Snap(float x, float y)
    {
        Zoom = BaseZoom * _zoomScale;
        _velX = 0f;
        _velY = 0f;
        _velZoom = 0f;
        X = ClampX(x);
        Y = ClampY(y);
    }

    public void Update(float hunterX, float hunterY, float hunterVX, float aimX, float flow, float dt)
    {
        if (dt <= 0f) return;

        var baseZoom = BaseZoom * _zoomScale;
        var minZoom = MinZoom * _zoomScale;
        var speedFactor = Math.Clamp(MathF.Abs(hunterVX) / (Tuning.RunSpeed * 1.2f), 0f, 1f);
        var zoomFactor = Math.Max(Math.Clamp(flow, 0f, 1f), speedFactor);
        var targetZoom = baseZoom - (baseZoom - minZoom) * zoomFactor;
        Zoom = Math.Clamp(SmoothDamp(Zoom, targetZoom, ref _velZoom, ZoomSmoothTime, dt), minZoom, baseZoom);

        var velAhead = Math.Clamp(hunterVX * VelocityLookAheadSec, -MaxVelocityLookAhead, MaxVelocityLookAhead);
        var aimAhead = Math.Clamp(aimX / AimNormalizeRange, -1f, 1f) * MaxAimLookAhead;
        var targetX = ClampX(hunterX + velAhead + aimAhead);
        X = ClampX(SmoothDamp(X, targetX, ref _velX, PosSmoothTime, dt));

        var targetY = ClampY(hunterY);
        Y = ClampY(SmoothDamp(Y, targetY, ref _velY, PosSmoothTime, dt));
    }

    public (float X, float Y) WorldToScreen(float wx, float wy) => (
        (wx - X) * Zoom + CanvasViewport.CanvasWidth / 2f,
        (wy - Y) * Zoom + CanvasViewport.CanvasHeight / 2f);

    public (float X, float Y) ScreenToWorld(float sx, float sy) => (
        (sx - CanvasViewport.CanvasWidth / 2f) / Zoom + X,
        (sy - CanvasViewport.CanvasHeight / 2f) / Zoom + Y);

    float ClampX(float x) => ClampAxis(x, _worldWidth, CanvasViewport.CanvasWidth);

    float ClampY(float y) => ClampAxis(y, _worldHeight, CanvasViewport.CanvasHeight);

    float ClampAxis(float pos, float worldSize, float viewportSize)
    {
        var halfView = viewportSize / (2f * Zoom);
        if (worldSize <= halfView * 2f) return worldSize / 2f;
        return Math.Clamp(pos, halfView, worldSize - halfView);
    }

    static float ClampZoomScale(float zoomScale)
        => Math.Clamp(zoomScale, MinZoomScale, MaxZoomScale);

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
