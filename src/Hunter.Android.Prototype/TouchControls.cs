using Hunter.Sim;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input.Touch;

namespace Hunter.Game;

/// <summary>
/// Dual-thumb virtual sticks, JUMP button, and direct tap hitboxes for HUD/overlays on Android.
/// All coordinates live in the 1920x1080 virtual canvas space.
/// </summary>
public sealed class TouchControls
{
    static readonly Vector2 MoveCenter = new(260f, 830f);
    static readonly Vector2 AimCenter = new(1610f, 830f);
    static readonly Vector2 JumpCenter = new(1740f, 560f);

    const float StickRadius = 120f;
    const float StickDeadzone = 18f;
    const float JumpRadius = 92f;
    const float DropThresholdY = 65f;

    int? _moveTouchId;
    int? _aimTouchId;
    int? _jumpTouchId;

    Vector2 _moveNub = MoveCenter;
    Vector2 _aimNub = AimCenter;

    public float MoveX { get; private set; }
    public bool Down { get; private set; }
    public bool JumpHeld { get; private set; }
    public bool FireHeld { get; private set; }
    public bool HasTouchAim { get; private set; }
    public float AimDeltaX { get; private set; } = InputRouter.DefaultRingRadius;
    public float AimDeltaY { get; private set; }

    public int TappedWeaponSlot { get; private set; }
    public bool ToggleSettingsTapped { get; private set; }
    public int? TappedDraftCard { get; private set; }
    public bool RestartTapped { get; private set; }
    public int? TappedSettingsRow { get; private set; }
    public bool TappedSettingsRightSide { get; private set; }
    public bool ConfirmCancelTapped { get; private set; }
    public bool ConfirmYesTapped { get; private set; }

    public void Update(CanvasViewport view, ActiveOverlay activeOverlay, bool isNewRunConfirmOpen)
    {
        TappedWeaponSlot = 0;
        ToggleSettingsTapped = false;
        TappedDraftCard = null;
        RestartTapped = false;
        TappedSettingsRow = null;
        TappedSettingsRightSide = false;
        ConfirmCancelTapped = false;
        ConfirmYesTapped = false;

        var touches = TouchPanel.GetState();

        if (activeOverlay != ActiveOverlay.None)
        {
            ResetSticks();
            HandleOverlayTouches(touches, view, activeOverlay, isNewRunConfirmOpen);
            return;
        }

        HandleGameplayTouches(touches, view);
    }

    void ResetSticks()
    {
        _moveTouchId = null;
        _aimTouchId = null;
        _jumpTouchId = null;
        _moveNub = MoveCenter;
        _aimNub = AimCenter;
        MoveX = 0f;
        Down = false;
        JumpHeld = false;
        FireHeld = false;
        HasTouchAim = false;
    }

    void HandleOverlayTouches(
        TouchCollection touches,
        CanvasViewport view,
        ActiveOverlay activeOverlay,
        bool isNewRunConfirmOpen)
    {
        foreach (var touch in touches)
        {
            if (touch.State != TouchLocationState.Pressed)
                continue;

            var pos = ToCanvas(touch.Position, view);

            if (IsInSettingsButton(pos))
            {
                ToggleSettingsTapped = true;
                return;
            }

            switch (activeOverlay)
            {
                case ActiveOverlay.UpgradeDraft:
                    for (var i = 0; i < 3; i++)
                    {
                        var cardX = 250 + i * 490;
                        if (pos.X >= cardX && pos.X <= cardX + 440 && pos.Y >= 340 && pos.Y <= 660)
                        {
                            TappedDraftCard = i;
                            return;
                        }
                    }
                    break;

                case ActiveOverlay.RunOver:
                    if (pos.Y >= 640)
                    {
                        RestartTapped = true;
                        return;
                    }
                    break;

                case ActiveOverlay.Settings:
                    if (isNewRunConfirmOpen && pos.Y >= 735 && pos.Y <= 810)
                    {
                        if (pos.X >= 980 && pos.X <= 1190)
                        {
                            ConfirmCancelTapped = true;
                            return;
                        }
                        if (pos.X >= 1200 && pos.X <= 1480)
                        {
                            ConfirmYesTapped = true;
                            return;
                        }
                    }

                    for (var i = 0; i < OverlayController.SettingsRowCount; i++)
                    {
                        var rowTop = 272 + i * 58;
                        if (pos.X >= 560 && pos.X <= 1380 && pos.Y >= rowTop && pos.Y <= rowTop + 52)
                        {
                            TappedSettingsRow = i;
                            TappedSettingsRightSide = pos.X >= 960;
                            return;
                        }
                    }

                    if (pos.Y > 820 || pos.Y < 160)
                    {
                        ToggleSettingsTapped = true;
                        return;
                    }
                    break;
            }
        }
    }

    void HandleGameplayTouches(TouchCollection touches, CanvasViewport view)
    {
        var moveFound = false;
        var aimFound = false;
        var jumpFound = false;

        foreach (var touch in touches)
        {
            var pos = ToCanvas(touch.Position, view);

            if (touch.State == TouchLocationState.Pressed)
            {
                if (IsInSettingsButton(pos))
                {
                    ToggleSettingsTapped = true;
                    continue;
                }

                var slot = HitTestWeaponSlot(pos);
                if (slot != 0)
                {
                    TappedWeaponSlot = slot;
                    continue;
                }

                if (_jumpTouchId == null && Vector2.Distance(pos, JumpCenter) <= JumpRadius + 24f)
                {
                    _jumpTouchId = touch.Id;
                }
                else if (_moveTouchId == null && pos.X < CanvasViewport.CanvasWidth * 0.45f && pos.Y > 320f)
                {
                    _moveTouchId = touch.Id;
                }
                else if (_aimTouchId == null && pos.X >= CanvasViewport.CanvasWidth * 0.45f && pos.Y > 320f)
                {
                    _aimTouchId = touch.Id;
                }
            }

            if (touch.State is TouchLocationState.Released or TouchLocationState.Invalid)
                continue;

            if (touch.Id == _moveTouchId)
            {
                moveFound = true;
                var delta = pos - MoveCenter;
                var clamped = ClampStick(delta, StickRadius);
                _moveNub = MoveCenter + clamped;
                MoveX = MathF.Abs(delta.X) < StickDeadzone ? 0f : Math.Clamp(delta.X / (StickRadius * 0.75f), -1f, 1f);
                Down = delta.Y > DropThresholdY;
            }
            else if (touch.Id == _aimTouchId)
            {
                aimFound = true;
                var delta = pos - AimCenter;
                var clamped = ClampStick(delta, StickRadius);
                _aimNub = AimCenter + clamped;
                FireHeld = true;

                if (delta.LengthSquared() >= StickDeadzone * StickDeadzone)
                {
                    var dir = Vector2.Normalize(delta);
                    AimDeltaX = dir.X * InputRouter.DefaultRingRadius;
                    AimDeltaY = dir.Y * InputRouter.DefaultRingRadius;
                    HasTouchAim = true;
                }
            }
            else if (touch.Id == _jumpTouchId)
            {
                jumpFound = true;
            }
        }

        if (!moveFound)
        {
            _moveTouchId = null;
            _moveNub = MoveCenter;
            MoveX = 0f;
            Down = false;
        }

        if (!aimFound)
        {
            _aimTouchId = null;
            _aimNub = AimCenter;
            FireHeld = false;
        }

        if (!jumpFound)
        {
            _jumpTouchId = null;
            JumpHeld = false;
        }
        else
        {
            JumpHeld = true;
        }
    }

    public void Draw(SpriteBatch batch, Texture2D pixel, ActiveOverlay activeOverlay)
    {
        if (activeOverlay == ActiveOverlay.RunOver)
        {
            PixelFont.DrawCentered(batch, pixel, "TAP HERE TO RESTART", CanvasViewport.CanvasWidth / 2, 810, 4, new Color(110, 230, 255));
            return;
        }

        if (activeOverlay == ActiveOverlay.UpgradeDraft)
        {
            PixelFont.DrawCentered(batch, pixel, "TAP A CARD TO SELECT", CanvasViewport.CanvasWidth / 2, 790, 3, new Color(110, 230, 255) * 0.85f);
            return;
        }

        if (activeOverlay == ActiveOverlay.Settings)
        {
            PixelFont.DrawCentered(batch, pixel, "TAP ROW TO ADJUST  |  TAP OUTSIDE TO CLOSE", CanvasViewport.CanvasWidth / 2, 890, 3, new Color(110, 230, 255) * 0.85f);
            return;
        }

        DrawStick(batch, pixel, MoveCenter, _moveNub, StickRadius, _moveTouchId.HasValue, new Color(110, 230, 255), "MOVE");
        DrawStick(batch, pixel, AimCenter, _aimNub, StickRadius, _aimTouchId.HasValue, new Color(255, 160, 90), "AIM / FIRE");
        DrawButton(batch, pixel, JumpCenter, JumpRadius, JumpHeld, new Color(120, 240, 160), "JUMP");
    }

    static void DrawStick(
        SpriteBatch batch,
        Texture2D pixel,
        Vector2 center,
        Vector2 nub,
        float radius,
        bool active,
        Color accent,
        string label)
    {
        var baseAlpha = active ? 0.35f : 0.16f;
        var borderAlpha = active ? 0.75f : 0.35f;
        var r = (int)radius;
        var baseRect = new Rectangle((int)center.X - r, (int)center.Y - r, r * 2, r * 2);
        DrawBox(batch, pixel, baseRect, accent * baseAlpha, accent * borderAlpha, 3);

        const int nubRadius = 38;
        var nubRect = new Rectangle((int)nub.X - nubRadius, (int)nub.Y - nubRadius, nubRadius * 2, nubRadius * 2);
        DrawBox(batch, pixel, nubRect, accent * (active ? 0.65f : 0.35f), Color.White * (active ? 0.8f : 0.4f), 2);

        PixelFont.DrawCentered(batch, pixel, label, (int)center.X, (int)center.Y + r + 14, 2, Color.White * 0.55f);
    }

    static void DrawButton(
        SpriteBatch batch,
        Texture2D pixel,
        Vector2 center,
        float radius,
        bool active,
        Color accent,
        string label)
    {
        var r = (int)radius;
        var rect = new Rectangle((int)center.X - r, (int)center.Y - r, r * 2, r * 2);
        DrawBox(batch, pixel, rect, accent * (active ? 0.55f : 0.2f), accent * (active ? 0.95f : 0.45f), 3);
        PixelFont.DrawCentered(batch, pixel, label, (int)center.X, (int)center.Y - 10, 3, Color.White * (active ? 1f : 0.8f));
    }

    static void DrawBox(SpriteBatch batch, Texture2D pixel, Rectangle rect, Color fill, Color border, int thickness)
    {
        batch.Draw(pixel, rect, fill);
        batch.Draw(pixel, new Rectangle(rect.X, rect.Y, rect.Width, thickness), border);
        batch.Draw(pixel, new Rectangle(rect.X, rect.Bottom - thickness, rect.Width, thickness), border);
        batch.Draw(pixel, new Rectangle(rect.X, rect.Y, thickness, rect.Height), border);
        batch.Draw(pixel, new Rectangle(rect.Right - thickness, rect.Y, thickness, rect.Height), border);
    }

    static Vector2 ClampStick(Vector2 delta, float maxRadius)
    {
        var len = delta.Length();
        return len > maxRadius && len > 0.001f ? delta * (maxRadius / len) : delta;
    }

    static Vector2 ToCanvas(Vector2 screenPos, CanvasViewport view)
    {
        var (cx, cy) = view.WindowToCanvas(screenPos.X, screenPos.Y);
        return new Vector2((float)cx, (float)cy);
    }

    static bool IsInSettingsButton(Vector2 canvasPos) =>
        canvasPos.X >= 1560f && canvasPos.X <= 1900f && canvasPos.Y >= 16f && canvasPos.Y <= 110f;

    static int HitTestWeaponSlot(Vector2 canvasPos)
    {
        if (canvasPos.Y < 140f || canvasPos.Y > 210f)
            return 0;

        for (var i = 0; i < 4; i++)
        {
            var x = 40 + i * 76;
            if (canvasPos.X >= x - 6 && canvasPos.X <= x + 72)
                return i + 1;
        }
        return 0;
    }
}
