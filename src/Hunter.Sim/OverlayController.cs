namespace Hunter.Sim;

/// <summary>
/// Owns modal overlay precedence, simulation pause gating, edge-triggered input,
/// Upgrade Draft navigation, Run-over restart, Settings editing, New-Run confirmation, and row projection.
/// </summary>
public sealed class OverlayController
{
    public const int SettingsRowCount = 8;
    public const float VolumeStep = 0.05f;

    readonly OverlaySettings _settings;
    OverlayRawInput _prevInput;
    bool _wasDraftOpen;

    public OverlayController(bool supportsDisplaySettings = true)
    {
        _settings = new OverlaySettings(supportsDisplaySettings);
    }

    public bool IsSettingsOpen => _settings.IsOpen;
    public int SettingsIndex => _settings.Index;
    public bool IsNewRunConfirmOpen => _settings.IsNewRunConfirmOpen;
    public bool IsNewRunConfirmSelected => _settings.IsNewRunConfirmSelected;
    public int DraftIndex { get; private set; }

    public ActiveOverlay GetActiveOverlay(bool isDraftOpen, bool isRunOver)
    {
        if (_settings.IsOpen) return ActiveOverlay.Settings;
        if (isDraftOpen) return ActiveOverlay.UpgradeDraft;
        if (isRunOver) return ActiveOverlay.RunOver;
        return ActiveOverlay.None;
    }

    public bool IsSimulationPaused(bool isDraftOpen, bool isRunOver)
        => GetActiveOverlay(isDraftOpen, isRunOver) != ActiveOverlay.None;

    public void ResetForNewRun()
    {
        _settings.Reset();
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
        var touchJustPressed = JustPressed(input.TouchDown, _prevInput.TouchDown);
        _prevInput = input;

        var delta = (left ? -1 : 0) + (right ? 1 : 0);

        if (toggleSettings)
            _settings.Toggle();

        var active = GetActiveOverlay(isDraftOpen, isRunOver);
        return active switch
        {
            ActiveOverlay.Settings => _settings.Handle(
                active, settings, isDraftOpen, isRunOver, GetActiveOverlay,
                up, down, delta, activate, cancel,
                input.TouchDown, touchJustPressed, input.TouchCanvasX, input.TouchCanvasY),
            ActiveOverlay.UpgradeDraft => HandleDraft(active, draftChoiceCount, delta, draftSelect),
            ActiveOverlay.RunOver => HandleRunOver(active, restart, touchJustPressed, input.TouchCanvasX, input.TouchCanvasY),
            _ => NoEffect(active),
        };
    }

    public SettingsOverlayView GetSettingsView(GameSettings settings) =>
        OverlayViewProjection.BuildSettingsView(
            settings,
            _settings.VisibleRows,
            _settings.Index,
            _settings.IsNewRunConfirmOpen,
            _settings.IsNewRunConfirmSelected);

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

    OverlayStepResult HandleRunOver(
        ActiveOverlay active,
        bool restart,
        bool touchJustPressed,
        float touchCanvasX,
        float touchCanvasY)
    {
        if (touchJustPressed)
        {
            if (OverlayLayout.RunOverSettingsRect.Contains(touchCanvasX, touchCanvasY))
            {
                _settings.Toggle();
                return NoEffect(ActiveOverlay.Settings);
            }

            if (OverlayLayout.RunOverRestartRect.Contains(touchCanvasX, touchCanvasY))
                restart = true;
        }

        return new OverlayStepResult(
            ActiveOverlay: active,
            IsSimulationPaused: true,
            SelectedDraftIndex: null,
            ApplyAudio: false,
            ApplyDisplay: false,
            SaveSettings: false,
            StartNewRun: restart);
    }

    internal static OverlayStepResult NoEffect(ActiveOverlay active) => new(
        ActiveOverlay: active,
        IsSimulationPaused: active != ActiveOverlay.None,
        SelectedDraftIndex: null,
        ApplyAudio: false,
        ApplyDisplay: false,
        SaveSettings: false,
        StartNewRun: false);

    static bool JustPressed(bool current, bool previous) => current && !previous;
}
