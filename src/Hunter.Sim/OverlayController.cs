namespace Hunter.Sim;

/// <summary>
/// Owns modal overlay precedence, simulation pause gating, edge-triggered input,
/// Upgrade Draft navigation, Run-over restart, Settings editing, New-Run confirmation, and row projection.
/// </summary>
public sealed class OverlayController
{
    public const int SettingsRowCount = 9;
    public const float VolumeStep = 0.05f;
    public const float DraftTouchLockoutSeconds = 0.4f;
    public const float CameraZoomStep = 0.05f;

    readonly OverlaySettings _settings;
    OverlayRawInput _prevInput;
    bool _wasDraftOpen;
    double _draftTouchLockoutSeconds;

    public OverlayController(bool supportsDisplaySettings = true)
    {
        _settings = new OverlaySettings(supportsDisplaySettings);
    }

    public bool IsSettingsOpen => _settings.IsOpen;
    public int SettingsIndex => _settings.Index;
    public bool IsNewRunConfirmOpen => _settings.IsNewRunConfirmOpen;
    public bool IsNewRunConfirmSelected => _settings.IsNewRunConfirmSelected;
    public int DraftIndex { get; private set; }
    public bool HasDraftTouchSelection { get; private set; }
    public bool IsDraftTouchLocked => _draftTouchLockoutSeconds > 0f;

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
        HasDraftTouchSelection = false;
        _draftTouchLockoutSeconds = 0f;
        _wasDraftOpen = false;
    }

    public OverlayStepResult Update(
        OverlayRawInput input,
        GameSettings settings,
        bool isDraftOpen,
        int draftChoiceCount,
        bool isRunOver,
        float dt = 1f / 60f)
    {
        if (isDraftOpen && !_wasDraftOpen)
        {
            DraftIndex = 0;
            HasDraftTouchSelection = false;
            _draftTouchLockoutSeconds = DraftTouchLockoutSeconds;
        }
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
        var touch = new OverlayTouchInput(
            input.TouchDown,
            JustPressed(input.TouchDown, _prevInput.TouchDown),
            input.TouchCanvasX,
            input.TouchCanvasY);
        _prevInput = input;

        var delta = (left ? -1 : 0) + (right ? 1 : 0);

        if (toggleSettings)
            _settings.Toggle();

        var active = GetActiveOverlay(isDraftOpen, isRunOver);
        return active switch
        {
            ActiveOverlay.Settings => _settings.Handle(
                active, settings, isDraftOpen, isRunOver, GetActiveOverlay,
                up, down, delta, activate, cancel, touch),
            ActiveOverlay.UpgradeDraft => HandleDraft(active, draftChoiceCount, delta, draftSelect, touch, dt),
            ActiveOverlay.RunOver => HandleRunOver(active, restart, touch),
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

    OverlayStepResult HandleDraft(
        ActiveOverlay active,
        int choiceCount,
        int delta,
        bool draftSelect,
        OverlayTouchInput touch,
        float dt)
    {
        if (choiceCount <= 0)
            return NoEffect(active);

        if (DraftIndex < 0 || DraftIndex >= choiceCount)
            DraftIndex = 0;

        ApplyDraftDelta(choiceCount, delta);

        int? selectedDraftIndex = draftSelect ? DraftIndex : null;
        if (!AdvanceDraftTouchLockout(dt) && touch.JustPressed && !selectedDraftIndex.HasValue)
            selectedDraftIndex = TrySelectDraftByTouch(choiceCount, touch);

        return NoEffect(active) with { SelectedDraftIndex = selectedDraftIndex };
    }

    void ApplyDraftDelta(int choiceCount, int delta)
    {
        if (delta == 0)
            return;

        DraftIndex = delta < 0
            ? (DraftIndex + choiceCount - 1) % choiceCount
            : (DraftIndex + 1) % choiceCount;
        HasDraftTouchSelection = false;
    }

    bool AdvanceDraftTouchLockout(float dt)
    {
        if (_draftTouchLockoutSeconds <= 0d)
            return false;

        _draftTouchLockoutSeconds = Math.Max(0d, _draftTouchLockoutSeconds - Math.Max(0d, dt));
        return true;
    }

    int? TrySelectDraftByTouch(int choiceCount, OverlayTouchInput touch)
    {
        if (HasDraftTouchSelection && OverlayLayout.DraftConfirmRect.Contains(touch.CanvasX, touch.CanvasY))
            return DraftIndex;

        for (var i = 0; i < choiceCount; i++)
        {
            if (!OverlayLayout.DraftCardRect(i).Contains(touch.CanvasX, touch.CanvasY))
                continue;

            if (HasDraftTouchSelection && DraftIndex == i)
                return i;

            DraftIndex = i;
            HasDraftTouchSelection = true;
            break;
        }

        return null;
    }

    OverlayStepResult HandleRunOver(ActiveOverlay active, bool restart, OverlayTouchInput touch)
    {
        if (touch.JustPressed)
        {
            if (OverlayLayout.RunOverSettingsRect.Contains(touch.CanvasX, touch.CanvasY))
            {
                _settings.Toggle();
                return NoEffect(ActiveOverlay.Settings);
            }

            if (OverlayLayout.RunOverRestartRect.Contains(touch.CanvasX, touch.CanvasY))
                restart = true;
        }

        return NoEffect(active) with { StartNewRun = restart };
    }

    internal static OverlayStepResult NoEffect(ActiveOverlay active) => new(
        ActiveOverlay: active,
        IsSimulationPaused: active != ActiveOverlay.None,
        SelectedDraftIndex: null,
        ApplyAudio: false,
        ApplyDisplay: false,
        ApplyCamera: false,
        SaveSettings: false,
        StartNewRun: false);

    static bool JustPressed(bool current, bool previous) => current && !previous;
}
