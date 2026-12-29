namespace Hunter.Sim;

internal sealed partial class OverlaySettings
{
    OverlayStepResult? HandleTouch(
        ActiveOverlay active,
        GameSettings settings,
        bool isDraftOpen,
        bool isRunOver,
        Func<bool, bool, ActiveOverlay> getActiveOverlay,
        OverlayTouchInput touch)
    {
        if (IsNewRunConfirmOpen)
            return HandleNewRunConfirmTouch(active, touch);

        if (_activeSliderRow.HasValue)
            return ApplySliderTouch(active, _activeSliderRow.Value, settings, touch.CanvasX);

        if (!touch.JustPressed)
            return null;

        if (OverlayLayout.SettingsCloseRect.Contains(touch.CanvasX, touch.CanvasY))
        {
            IsOpen = false;
            return OverlayController.NoEffect(getActiveOverlay(isDraftOpen, isRunOver));
        }

        return HandleRowTap(active, settings, touch);
    }

    OverlayStepResult? HandleNewRunConfirmTouch(ActiveOverlay active, OverlayTouchInput touch)
    {
        if (!touch.JustPressed)
            return null;

        if (OverlayLayout.NewRunCancelRect.Contains(touch.CanvasX, touch.CanvasY))
        {
            IsNewRunConfirmOpen = false;
            IsNewRunConfirmSelected = false;
            return OverlayController.NoEffect(active);
        }

        if (OverlayLayout.NewRunConfirmRect.Contains(touch.CanvasX, touch.CanvasY))
        {
            IsNewRunConfirmOpen = false;
            IsNewRunConfirmSelected = false;
            return new OverlayStepResult(
                ActiveOverlay: active,
                IsSimulationPaused: true,
                SelectedDraftIndex: null,
                ApplyAudio: false,
                ApplyDisplay: false,
                SaveSettings: false,
                StartNewRun: true);
        }

        return null;
    }

    OverlayStepResult? HandleRowTap(ActiveOverlay active, GameSettings settings, OverlayTouchInput touch)
    {
        for (var i = 0; i < VisibleRows.Count; i++)
        {
            if (!OverlayLayout.SettingsRowRect(i).Contains(touch.CanvasX, touch.CanvasY))
                continue;

            Index = i;
            var row = VisibleRows[i];

            if (IsVolumeRow(row))
            {
                if (!OverlayLayout.SettingsSliderRect(i).Contains(touch.CanvasX, touch.CanvasY))
                    return OverlayController.NoEffect(active);

                _activeSliderRow = row;
                return ApplySliderTouch(active, row, settings, touch.CanvasX);
            }

            if (row == SettingsRow.StartNewRun)
            {
                IsNewRunConfirmOpen = true;
                IsNewRunConfirmSelected = false;
                return OverlayController.NoEffect(active);
            }

            var toggled = TryToggleSetting(row, settings, 1, out var displayChanged);
            return new OverlayStepResult(
                ActiveOverlay: active,
                IsSimulationPaused: true,
                SelectedDraftIndex: null,
                ApplyAudio: toggled,
                ApplyDisplay: displayChanged,
                SaveSettings: toggled,
                StartNewRun: false);
        }

        return null;
    }

    static OverlayStepResult ApplySliderTouch(ActiveOverlay active, SettingsRow row, GameSettings settings, float canvasX)
    {
        SetVolume(row, settings, OverlayLayout.SliderValue(canvasX));
        return new OverlayStepResult(
            ActiveOverlay: active,
            IsSimulationPaused: true,
            SelectedDraftIndex: null,
            ApplyAudio: true,
            ApplyDisplay: false,
            SaveSettings: true,
            StartNewRun: false);
    }

    static bool IsVolumeRow(SettingsRow row) =>
        row is SettingsRow.MasterVolume or SettingsRow.SfxVolume or SettingsRow.MusicVolume;

    static void SetVolume(SettingsRow row, GameSettings settings, float value)
    {
        var clamped = Math.Clamp(value, 0f, 1f);
        switch (row)
        {
            case SettingsRow.MasterVolume:
                settings.MasterVolume = clamped;
                break;
            case SettingsRow.SfxVolume:
                settings.SfxVolume = clamped;
                break;
            case SettingsRow.MusicVolume:
                settings.MusicVolume = clamped;
                break;
        }
    }
}
