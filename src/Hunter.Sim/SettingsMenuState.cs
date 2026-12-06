namespace Hunter.Sim;

/// <summary>Side-effect flags emitted by a settings menu input step.</summary>
public readonly record struct SettingsMenuEffects(
    bool ApplyAudio,
    bool ApplyDisplay,
    bool SaveSettings,
    bool StartNewRun,
    bool CloseSettings)
{
    public static SettingsMenuEffects None => default;
}

/// <summary>Pure state machine for settings menu navigation, value edits, and confirmation delegation.</summary>
public readonly record struct SettingsMenuState(int SelectedIndex, NewRunConfirmState NewRunConfirm)
{
    public const int RowCount = 8;
    public const float VolumeStep = 0.05f;

    public static SettingsMenuState Initial => new(0, NewRunConfirmState.Closed);

    public (SettingsMenuState Next, SettingsMenuEffects Effects) HandleInput(
        GameSettings settings,
        bool up,
        bool down,
        int delta,
        bool activate,
        bool cancel)
    {
        if (NewRunConfirm.IsOpen)
        {
            var (nextConfirm, action) = NewRunConfirm.HandleInput(
                moveSelection: delta != 0,
                activate: activate,
                cancel: cancel);
            return (
                this with { NewRunConfirm = nextConfirm },
                new SettingsMenuEffects(
                    ApplyAudio: false,
                    ApplyDisplay: false,
                    SaveSettings: false,
                    StartNewRun: action == NewRunConfirmAction.Confirmed,
                    CloseSettings: false));
        }

        if (cancel)
        {
            return (
                this,
                new SettingsMenuEffects(
                    ApplyAudio: false,
                    ApplyDisplay: false,
                    SaveSettings: false,
                    StartNewRun: false,
                    CloseSettings: true));
        }

        var index = ((SelectedIndex % RowCount) + RowCount) % RowCount;
        if (up)
            index = (index + RowCount - 1) % RowCount;
        if (down)
            index = (index + 1) % RowCount;

        var clampedDelta = Math.Sign(delta);
        var toggle = clampedDelta != 0 || activate;
        var changed = false;
        var displayChanged = false;
        switch (index)
        {
            case 0 when clampedDelta != 0:
                settings.MasterVolume = Math.Clamp(settings.MasterVolume + clampedDelta * VolumeStep, 0f, 1f);
                changed = true;
                break;
            case 1 when clampedDelta != 0:
                settings.SfxVolume = Math.Clamp(settings.SfxVolume + clampedDelta * VolumeStep, 0f, 1f);
                changed = true;
                break;
            case 2 when clampedDelta != 0:
                settings.MusicVolume = Math.Clamp(settings.MusicVolume + clampedDelta * VolumeStep, 0f, 1f);
                changed = true;
                break;
            case 3 when toggle:
                settings.MusicEnabled = !settings.MusicEnabled;
                changed = true;
                break;
            case 4 when toggle:
                settings.WindowMode = settings.WindowMode == WindowMode.Windowed
                    ? WindowMode.BorderlessFullscreen
                    : WindowMode.Windowed;
                changed = true;
                displayChanged = true;
                break;
            case 5 when toggle:
                settings.VSync = !settings.VSync;
                changed = true;
                displayChanged = true;
                break;
            case 6 when toggle:
                settings.Difficulty = Tuning.CycleDifficulty(settings.Difficulty, clampedDelta != 0 ? clampedDelta : 1);
                changed = true;
                break;
            case 7 when activate:
                var (openedConfirm, _) = NewRunConfirm.HandleInput(moveSelection: false, activate: true, cancel: false);
                return (new SettingsMenuState(index, openedConfirm), SettingsMenuEffects.None);
        }

        var effects = changed
            ? new SettingsMenuEffects(ApplyAudio: true, ApplyDisplay: displayChanged, SaveSettings: true, StartNewRun: false, CloseSettings: false)
            : SettingsMenuEffects.None;
        return (new SettingsMenuState(index, NewRunConfirm), effects);
    }
}
