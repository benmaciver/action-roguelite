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
    bool ApplyCamera,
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
