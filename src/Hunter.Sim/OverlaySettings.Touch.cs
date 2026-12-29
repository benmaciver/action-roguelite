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
            return OverlayController.NoEffect(active) with { StartNewRun = true };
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

            if (IsSliderRow(row))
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
            return OverlayController.NoEffect(active) with
            {
                ApplyAudio = toggled && row == SettingsRow.MusicEnabled,
                ApplyDisplay = displayChanged,
                SaveSettings = toggled,
            };
        }

        return null;
    }

    static OverlayStepResult ApplySliderTouch(ActiveOverlay active, SettingsRow row, GameSettings settings, float canvasX)
    {
        var sliderValue = OverlayLayout.SliderValue(canvasX);
        if (row == SettingsRow.CameraZoom)
        {
            settings.CameraZoom = Math.Clamp(
                Camera2D.MinZoomScale + sliderValue * (Camera2D.MaxZoomScale - Camera2D.MinZoomScale),
                Camera2D.MinZoomScale,
                Camera2D.MaxZoomScale);
            return OverlayController.NoEffect(active) with { ApplyCamera = true, SaveSettings = true };
        }

        SetVolume(row, settings, sliderValue);
        return OverlayController.NoEffect(active) with { ApplyAudio = true, SaveSettings = true };
    }

    static bool IsSliderRow(SettingsRow row) =>
        row is SettingsRow.MasterVolume or SettingsRow.SfxVolume or SettingsRow.MusicVolume or SettingsRow.CameraZoom;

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
