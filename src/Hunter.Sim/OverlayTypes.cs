namespace Hunter.Sim;

/// <summary>Active modal overlay in precedence order (Settings &gt; UpgradeDraft &gt; RunOver &gt; None).</summary>
public enum ActiveOverlay
{
    None,
    Settings,
    UpgradeDraft,
    RunOver,
}

/// <summary>Ordered rows in the settings menu.</summary>
public enum SettingsRow
{
    MasterVolume = 0,
    SfxVolume = 1,
    MusicVolume = 2,
    MusicEnabled = 3,
    WindowMode = 4,
    VSync = 5,
    CameraZoom = 6,
    Difficulty = 7,
    StartNewRun = 8,
}

/// <summary>Raw held state of overlay-relevant inputs (keyboard, gamepad, and touch combined).</summary>
public readonly record struct OverlayRawInput(
    bool ToggleSettings,
    bool Up,
    bool Down,
    bool Left,
    bool Right,
    bool Activate,
    bool Cancel,
    bool DraftSelect,
    bool Restart,
    bool TouchDown = false,
    float TouchCanvasX = 0f,
    float TouchCanvasY = 0f);

/// <summary>Axis-aligned rectangle in 1920x1080 canvas coordinates for overlay hit-testing and rendering.</summary>
public readonly record struct OverlayRect(float X, float Y, float Width, float Height)
{
    public bool Contains(float x, float y) =>
        x >= X && x <= X + Width && y >= Y && y <= Y + Height;
}

/// <summary>Canvas-space layout geometry shared between overlay hit-testing and rendering.</summary>
public static class OverlayLayout
{
    public static OverlayRect SettingsRowRect(int visibleRowIndex) =>
        new(560f, 266f + visibleRowIndex * 58f, 800f, 56f);

    public static OverlayRect SettingsSliderRect(int visibleRowIndex) =>
        new(1150f, 276f + visibleRowIndex * 58f, 200f, 36f);

    public static float SliderValue(float canvasX) =>
        Math.Clamp((canvasX - 1150f) / 200f, 0f, 1f);

    public static OverlayRect SettingsCloseRect { get; } = new(1210f, 176f, 150f, 48f);
    public static OverlayRect NewRunCancelRect { get; } = new(1012f, 742f, 204f, 56f);
    public static OverlayRect NewRunConfirmRect { get; } = new(1228f, 742f, 232f, 56f);
    public static OverlayRect RunOverRestartRect { get; } = new(640f, 720f, 280f, 64f);
    public static OverlayRect RunOverSettingsRect { get; } = new(1000f, 720f, 280f, 64f);
    public static OverlayRect DraftConfirmRect { get; } = new(800f, 720f, 320f, 64f);

    public static OverlayRect DraftCardRect(int index)
    {
        const float cardWidth = 440f;
        const float cardHeight = 320f;
        const float cardGap = 50f;
        const float cardTopY = 340f;
        const float totalWidth = cardWidth * 3f + cardGap * 2f;
        const float startX = (CanvasViewport.CanvasWidth - totalWidth) / 2f;
        return new OverlayRect(startX + index * (cardWidth + cardGap), cardTopY, cardWidth, cardHeight);
    }
}

/// <summary>Side-effect flags and modal state emitted by a single <see cref="OverlayController"/> step.</summary>
public readonly record struct OverlayStepResult(
    ActiveOverlay ActiveOverlay,
    bool IsSimulationPaused,
    int? SelectedDraftIndex,
    bool ApplyAudio,
    bool ApplyDisplay,
    bool ApplyCamera,
    bool SaveSettings,
    bool StartNewRun);

/// <summary>Touch state for one overlay update step in 1920x1080 canvas coordinates.</summary>
internal readonly record struct OverlayTouchInput(bool IsDown, bool JustPressed, float CanvasX, float CanvasY);

/// <summary>Projected row in the Settings overlay.</summary>
public readonly record struct SettingsRowView(string Text, bool IsCursor, bool IsHighlighted, float? SliderValue = null);

/// <summary>Projected inline Start New Run confirmation prompt.</summary>
public readonly record struct NewRunConfirmView(
    bool IsOpen,
    bool IsCancelSelected,
    bool IsConfirmSelected,
    string CancelText,
    string ConfirmText);

/// <summary>Projected display data for the Settings overlay.</summary>
public readonly record struct SettingsOverlayView(
    IReadOnlyList<SettingsRowView> Rows,
    NewRunConfirmView NewRunConfirm,
    string HintText);
