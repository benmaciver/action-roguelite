namespace Hunter.Sim;

/// <summary>Owns settings menu cursor, value editing, and Start New Run confirmation state.</summary>
internal sealed partial class OverlaySettings
{
    static readonly SettingsRow[] DesktopRows =
    [
        SettingsRow.MasterVolume, SettingsRow.SfxVolume, SettingsRow.MusicVolume, SettingsRow.MusicEnabled,
        SettingsRow.WindowMode, SettingsRow.VSync, SettingsRow.Difficulty, SettingsRow.StartNewRun,
    ];

    static readonly SettingsRow[] MobileRows =
    [
        SettingsRow.MasterVolume, SettingsRow.SfxVolume, SettingsRow.MusicVolume,
        SettingsRow.MusicEnabled, SettingsRow.Difficulty, SettingsRow.StartNewRun,
    ];

    public IReadOnlyList<SettingsRow> VisibleRows { get; }
    public bool IsOpen { get; private set; }
    public int Index { get; private set; }
    public bool IsNewRunConfirmOpen { get; private set; }
    public bool IsNewRunConfirmSelected { get; private set; }
    SettingsRow? _activeSliderRow;

    public OverlaySettings(bool supportsDisplaySettings = true)
    {
        VisibleRows = supportsDisplaySettings ? DesktopRows : MobileRows;
    }

    public void Toggle()
    {
        IsOpen = !IsOpen;
        IsNewRunConfirmOpen = false;
        IsNewRunConfirmSelected = false;
        _activeSliderRow = null;
    }

    public void Reset()
    {
        IsOpen = false;
        IsNewRunConfirmOpen = false;
        IsNewRunConfirmSelected = false;
        _activeSliderRow = null;
    }

    public OverlayStepResult Handle(
        ActiveOverlay active,
        GameSettings settings,
        bool isDraftOpen,
        bool isRunOver,
        Func<bool, bool, ActiveOverlay> getActiveOverlay,
        bool up,
        bool down,
        int delta,
        bool activate,
        bool cancel,
        OverlayTouchInput touch = default)
    {
        if (!touch.IsDown)
            _activeSliderRow = null;

        if (touch.IsDown)
        {
            var touchResult = HandleTouch(active, settings, isDraftOpen, isRunOver, getActiveOverlay, touch);
            if (touchResult.HasValue)
                return touchResult.Value;
        }

        if (IsNewRunConfirmOpen)
            return HandleNewRunConfirm(active, delta, activate, cancel);

        if (cancel)
        {
            IsOpen = false;
            return OverlayController.NoEffect(getActiveOverlay(isDraftOpen, isRunOver));
        }

        MoveCursor(up, down);

        var row = VisibleRows[Index];
        if (row == SettingsRow.StartNewRun && activate)
        {
            IsNewRunConfirmOpen = true;
            IsNewRunConfirmSelected = false;
            return OverlayController.NoEffect(active);
        }

        var changed = ApplyRowEdit(row, settings, Math.Sign(delta), activate, out var displayChanged);
        return OverlayController.NoEffect(active) with
        {
            ApplyAudio = changed,
            ApplyDisplay = displayChanged,
            SaveSettings = changed,
        };
    }

    void MoveCursor(bool up, bool down)
    {
        var rowCount = VisibleRows.Count;
        var index = ((Index % rowCount) + rowCount) % rowCount;
        if (up)
            index = (index + rowCount - 1) % rowCount;
        if (down)
            index = (index + 1) % rowCount;
        Index = index;
    }

    static bool ApplyRowEdit(
        SettingsRow row,
        GameSettings settings,
        int clampedDelta,
        bool activate,
        out bool displayChanged)
    {
        displayChanged = false;
        if (TryAdjustVolume(row, settings, clampedDelta))
            return true;

        if (clampedDelta != 0 || activate)
            return TryToggleSetting(row, settings, clampedDelta, out displayChanged);

        return false;
    }

    static bool TryAdjustVolume(SettingsRow row, GameSettings settings, int clampedDelta)
    {
        if (clampedDelta == 0)
            return false;

        switch (row)
        {
            case SettingsRow.MasterVolume:
                settings.MasterVolume = AdjustVolume(settings.MasterVolume, clampedDelta);
                return true;
            case SettingsRow.SfxVolume:
                settings.SfxVolume = AdjustVolume(settings.SfxVolume, clampedDelta);
                return true;
            case SettingsRow.MusicVolume:
                settings.MusicVolume = AdjustVolume(settings.MusicVolume, clampedDelta);
                return true;
            default:
                return false;
        }
    }

    static bool TryToggleSetting(
        SettingsRow row,
        GameSettings settings,
        int clampedDelta,
        out bool displayChanged)
    {
        displayChanged = false;
        switch (row)
        {
            case SettingsRow.MusicEnabled:
                settings.MusicEnabled = !settings.MusicEnabled;
                return true;
            case SettingsRow.WindowMode:
                settings.WindowMode = settings.WindowMode == WindowMode.Windowed
                    ? WindowMode.BorderlessFullscreen
                    : WindowMode.Windowed;
                displayChanged = true;
                return true;
            case SettingsRow.VSync:
                settings.VSync = !settings.VSync;
                displayChanged = true;
                return true;
            case SettingsRow.Difficulty:
                settings.Difficulty = Tuning.CycleDifficulty(settings.Difficulty, clampedDelta != 0 ? clampedDelta : 1);
                return true;
            default:
                return false;
        }
    }

    OverlayStepResult HandleNewRunConfirm(ActiveOverlay active, int delta, bool activate, bool cancel)
    {
        if (cancel)
        {
            IsNewRunConfirmOpen = false;
            IsNewRunConfirmSelected = false;
            return OverlayController.NoEffect(active);
        }

        if (delta != 0)
            IsNewRunConfirmSelected = !IsNewRunConfirmSelected;

        if (activate)
        {
            var confirmed = IsNewRunConfirmSelected;
            IsNewRunConfirmOpen = false;
            IsNewRunConfirmSelected = false;
            return OverlayController.NoEffect(active) with { StartNewRun = confirmed };
        }

        return OverlayController.NoEffect(active);
    }

    static float AdjustVolume(float current, int delta)
        => Math.Clamp(current + delta * OverlayController.VolumeStep, 0f, 1f);
}
