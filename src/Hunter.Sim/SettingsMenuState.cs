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

/// <summary>Ordered rows in the settings menu.</summary>
public enum SettingsRow
{
    MasterVolume = 0,
    SfxVolume = 1,
    MusicVolume = 2,
    MusicEnabled = 3,
    WindowMode = 4,
    VSync = 5,
    Difficulty = 6,
    StartNewRun = 7,
}

/// <summary>Pure state machine for settings menu navigation, value edits, and confirmation delegation.</summary>
public readonly record struct SettingsMenuState(int SelectedIndex, NewRunConfirmState NewRunConfirm)
{
    public const int RowCount = 8;
    public const float VolumeStep = 0.05f;

    public static SettingsMenuState Initial => new((int)SettingsRow.MasterVolume, NewRunConfirmState.Closed);

    public (SettingsMenuState Next, SettingsMenuEffects Effects) HandleInput(
        GameSettings settings,
        bool up,
        bool down,
        int delta,
        bool activate,
        bool cancel)
    {
        if (NewRunConfirm.IsOpen)
            return HandleConfirmInput(delta, activate, cancel);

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

        return ApplyRowEdit(settings, index, delta, activate);
    }

    private (SettingsMenuState Next, SettingsMenuEffects Effects) HandleConfirmInput(
        int delta,
        bool activate,
        bool cancel)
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

    private (SettingsMenuState Next, SettingsMenuEffects Effects) ApplyRowEdit(
        GameSettings settings,
        int index,
        int delta,
        bool activate)
    {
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
                var (openedConfirm, _) = NewRunConfirm.HandleInput(moveSelection: false, activate: true, cancel: false);
                return (new SettingsMenuState(index, openedConfirm), SettingsMenuEffects.None);
        }

        var effects = changed
            ? new SettingsMenuEffects(ApplyAudio: true, ApplyDisplay: displayChanged, SaveSettings: true, StartNewRun: false, CloseSettings: false)
            : SettingsMenuEffects.None;
        return (new SettingsMenuState(index, NewRunConfirm), effects);
    }

    private static float AdjustVolume(float current, int delta)
        => Math.Clamp(current + delta * VolumeStep, 0f, 1f);
}
