namespace Hunter.Sim;

/// <summary>Owns settings menu cursor, value editing, and Start New Run confirmation state.</summary>
internal sealed class OverlaySettings
{
    public bool IsOpen { get; private set; }
    public int Index { get; private set; }
    public bool IsNewRunConfirmOpen { get; private set; }
    public bool IsNewRunConfirmSelected { get; private set; }

    public void Toggle()
    {
        IsOpen = !IsOpen;
        IsNewRunConfirmOpen = false;
        IsNewRunConfirmSelected = false;
    }

    public void Reset()
    {
        IsOpen = false;
        IsNewRunConfirmOpen = false;
        IsNewRunConfirmSelected = false;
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
        bool cancel)
    {
        if (IsNewRunConfirmOpen)
            return HandleNewRunConfirm(active, delta, activate, cancel);

        if (cancel)
        {
            IsOpen = false;
            return OverlayController.NoEffect(getActiveOverlay(isDraftOpen, isRunOver));
        }

        const int rowCount = OverlayController.SettingsRowCount;
        var index = ((Index % rowCount) + rowCount) % rowCount;
        if (up)
            index = (index + rowCount - 1) % rowCount;
        if (down)
            index = (index + 1) % rowCount;
        Index = index;

        var clampedDelta = Math.Sign(delta);
        var toggle = clampedDelta != 0 || activate;
        var changed = false;
        var displayChanged = false;

        switch ((SettingsRow)index)
        {
            case SettingsRow.MasterVolume when clampedDelta != 0:
                settings.MasterVolume = AdjustVolume(settings.MasterVolume, clampedDelta);
                changed = true;
                break;
            case SettingsRow.SfxVolume when clampedDelta != 0:
                settings.SfxVolume = AdjustVolume(settings.SfxVolume, clampedDelta);
                changed = true;
                break;
            case SettingsRow.MusicVolume when clampedDelta != 0:
                settings.MusicVolume = AdjustVolume(settings.MusicVolume, clampedDelta);
                changed = true;
                break;
            case SettingsRow.MusicEnabled when toggle:
                settings.MusicEnabled = !settings.MusicEnabled;
                changed = true;
                break;
            case SettingsRow.WindowMode when toggle:
                settings.WindowMode = settings.WindowMode == WindowMode.Windowed
                    ? WindowMode.BorderlessFullscreen
                    : WindowMode.Windowed;
                changed = true;
                displayChanged = true;
                break;
            case SettingsRow.VSync when toggle:
                settings.VSync = !settings.VSync;
                changed = true;
                displayChanged = true;
                break;
            case SettingsRow.Difficulty when toggle:
                settings.Difficulty = Tuning.CycleDifficulty(settings.Difficulty, clampedDelta != 0 ? clampedDelta : 1);
                changed = true;
                break;
            case SettingsRow.StartNewRun when activate:
                IsNewRunConfirmOpen = true;
                IsNewRunConfirmSelected = false;
                return OverlayController.NoEffect(active);
        }

        return new OverlayStepResult(
            ActiveOverlay: active,
            IsSimulationPaused: true,
            SelectedDraftIndex: null,
            ApplyAudio: changed,
            ApplyDisplay: displayChanged,
            SaveSettings: changed,
            StartNewRun: false);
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
            return new OverlayStepResult(
                ActiveOverlay: active,
                IsSimulationPaused: true,
                SelectedDraftIndex: null,
                ApplyAudio: false,
                ApplyDisplay: false,
                SaveSettings: false,
                StartNewRun: confirmed);
        }

        return OverlayController.NoEffect(active);
    }

    static float AdjustVolume(float current, int delta)
        => Math.Clamp(current + delta * OverlayController.VolumeStep, 0f, 1f);
}
