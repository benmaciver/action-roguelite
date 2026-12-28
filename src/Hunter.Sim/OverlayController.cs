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
    Difficulty = 6,
    StartNewRun = 7,
}

/// <summary>Raw held state of overlay-relevant inputs (keyboard and gamepad combined).</summary>
public readonly record struct OverlayRawInput(
    bool ToggleSettings,
    bool Up,
    bool Down,
    bool Left,
    bool Right,
    bool Activate,
    bool Cancel,
    bool DraftSelect,
    bool Restart);

/// <summary>Side-effect flags and modal state emitted by a single <see cref="OverlayController"/> step.</summary>
public readonly record struct OverlayStepResult(
    ActiveOverlay ActiveOverlay,
    bool IsSimulationPaused,
    int? SelectedDraftIndex,
    bool ApplyAudio,
    bool ApplyDisplay,
    bool SaveSettings,
    bool StartNewRun);

/// <summary>Projected row in the Settings overlay.</summary>
public readonly record struct SettingsRowView(string Text, bool IsCursor, bool IsHighlighted);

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

/// <summary>
/// Owns modal overlay precedence, simulation pause gating, edge-triggered input,
/// Upgrade Draft navigation, Run-over restart, Settings editing, New-Run confirmation, and row projection.
/// </summary>
public sealed class OverlayController
{
    public const int SettingsRowCount = 8;
    public const float VolumeStep = 0.05f;

    OverlayRawInput _prevInput;
    bool _wasDraftOpen;

    public bool IsSettingsOpen { get; private set; }
    public int SettingsIndex { get; private set; }
    public bool IsNewRunConfirmOpen { get; private set; }
    public bool IsNewRunConfirmSelected { get; private set; }
    public int DraftIndex { get; private set; }

    public ActiveOverlay GetActiveOverlay(bool isDraftOpen, bool isRunOver)
    {
        if (IsSettingsOpen) return ActiveOverlay.Settings;
        if (isDraftOpen) return ActiveOverlay.UpgradeDraft;
        if (isRunOver) return ActiveOverlay.RunOver;
        return ActiveOverlay.None;
    }

    public bool IsSimulationPaused(bool isDraftOpen, bool isRunOver)
        => GetActiveOverlay(isDraftOpen, isRunOver) != ActiveOverlay.None;

    public void ResetForNewRun()
    {
        IsSettingsOpen = false;
        IsNewRunConfirmOpen = false;
        IsNewRunConfirmSelected = false;
        DraftIndex = 0;
        _wasDraftOpen = false;
    }

    public OverlayStepResult Update(
        OverlayRawInput input,
        GameSettings settings,
        bool isDraftOpen,
        int draftChoiceCount,
        bool isRunOver)
    {
        if (isDraftOpen && !_wasDraftOpen)
            DraftIndex = 0;
        _wasDraftOpen = isDraftOpen;

        var toggleSettings = JustPressed(input.ToggleSettings, _prevInput.ToggleSettings);
        var up = JustPressed(input.Up, _prevInput.Up);
        var down = JustPressed(input.Down, _prevInput.Down);
        var left = JustPressed(input.Left, _prevInput.Left);
        var right = JustPressed(input.Right, _prevInput.Right);
        var activate = JustPressed(input.Activate, _prevInput.Activate);
        var cancel = JustPressed(input.Cancel, _prevInput.Cancel);
        var draftSelect = JustPressed(input.DraftSelect, _prevInput.DraftSelect);
        var restart = JustPressed(input.Restart, _prevInput.Restart);
        _prevInput = input;

        var delta = (left ? -1 : 0) + (right ? 1 : 0);

        if (toggleSettings)
        {
            IsSettingsOpen = !IsSettingsOpen;
            IsNewRunConfirmOpen = false;
            IsNewRunConfirmSelected = false;
        }

        var active = GetActiveOverlay(isDraftOpen, isRunOver);
        return active switch
        {
            ActiveOverlay.Settings => HandleSettings(active, settings, isDraftOpen, isRunOver, up, down, delta, activate, cancel),
            ActiveOverlay.UpgradeDraft => HandleDraft(active, draftChoiceCount, delta, draftSelect),
            ActiveOverlay.RunOver => HandleRunOver(active, restart),
            _ => NoEffect(active),
        };
    }

    public SettingsOverlayView GetSettingsView(GameSettings settings)
    {
        string[] labels =
        {
            $"MASTER VOLUME: {(int)MathF.Round(settings.MasterVolume * 100)}%",
            $"SFX VOLUME:    {(int)MathF.Round(settings.SfxVolume * 100)}%",
            $"MUSIC VOLUME:  {(int)MathF.Round(settings.MusicVolume * 100)}%",
            $"MUSIC:         {(settings.MusicEnabled ? "ON" : "OFF")}",
            $"DISPLAY:       {(settings.WindowMode == WindowMode.BorderlessFullscreen ? "BORDERLESS" : "WINDOWED")}",
            $"VSYNC:         {(settings.VSync ? "ON" : "OFF")}",
            $"DIFFICULTY:    {settings.Difficulty.ToString().ToUpperInvariant()}",
            "START NEW RUN",
        };

        var rows = new SettingsRowView[labels.Length];
        for (var i = 0; i < labels.Length; i++)
        {
            var isCursor = i == SettingsIndex;
            var prefix = isCursor ? "> " : "  ";
            rows[i] = new SettingsRowView(
                Text: prefix + labels[i],
                IsCursor: isCursor,
                IsHighlighted: isCursor && !IsNewRunConfirmOpen);
        }

        var cancelSelected = !IsNewRunConfirmSelected;
        var confirm = new NewRunConfirmView(
            IsOpen: IsNewRunConfirmOpen,
            IsCancelSelected: cancelSelected,
            IsConfirmSelected: IsNewRunConfirmSelected,
            CancelText: cancelSelected ? "> CANCEL" : "  CANCEL",
            ConfirmText: IsNewRunConfirmSelected ? "> CONFIRM" : "  CONFIRM");

        var hint = IsNewRunConfirmOpen
            ? "[LEFT/RIGHT] CHOOSE   [ENTER/SPACE] CONFIRM   [ESC] BACK"
            : "[UP/DOWN] SELECT   [LEFT/RIGHT] ADJUST   [ENTER] ACTIVATE   [TAB] CLOSE";

        return new SettingsOverlayView(rows, confirm, hint);
    }

    OverlayStepResult HandleSettings(
        ActiveOverlay active,
        GameSettings settings,
        bool isDraftOpen,
        bool isRunOver,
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
            IsSettingsOpen = false;
            return NoEffect(GetActiveOverlay(isDraftOpen, isRunOver));
        }

        var index = ((SettingsIndex % SettingsRowCount) + SettingsRowCount) % SettingsRowCount;
        if (up)
            index = (index + SettingsRowCount - 1) % SettingsRowCount;
        if (down)
            index = (index + 1) % SettingsRowCount;
        SettingsIndex = index;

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
                return NoEffect(active);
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
            return NoEffect(active);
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

        return NoEffect(active);
    }

    OverlayStepResult HandleDraft(ActiveOverlay active, int choiceCount, int delta, bool draftSelect)
    {
        if (choiceCount <= 0)
            return NoEffect(active);

        if (DraftIndex < 0 || DraftIndex >= choiceCount)
            DraftIndex = 0;

        if (delta < 0)
            DraftIndex = (DraftIndex + choiceCount - 1) % choiceCount;
        else if (delta > 0)
            DraftIndex = (DraftIndex + 1) % choiceCount;

        return new OverlayStepResult(
            ActiveOverlay: active,
            IsSimulationPaused: true,
            SelectedDraftIndex: draftSelect ? DraftIndex : null,
            ApplyAudio: false,
            ApplyDisplay: false,
            SaveSettings: false,
            StartNewRun: false);
    }

    static OverlayStepResult HandleRunOver(ActiveOverlay active, bool restart) => new(
        ActiveOverlay: active,
        IsSimulationPaused: true,
        SelectedDraftIndex: null,
        ApplyAudio: false,
        ApplyDisplay: false,
        SaveSettings: false,
        StartNewRun: restart);

    static OverlayStepResult NoEffect(ActiveOverlay active) => new(
        ActiveOverlay: active,
        IsSimulationPaused: active != ActiveOverlay.None,
        SelectedDraftIndex: null,
        ApplyAudio: false,
        ApplyDisplay: false,
        SaveSettings: false,
        StartNewRun: false);

    static float AdjustVolume(float current, int delta)
        => Math.Clamp(current + delta * VolumeStep, 0f, 1f);

    static bool JustPressed(bool current, bool previous) => current && !previous;
}
