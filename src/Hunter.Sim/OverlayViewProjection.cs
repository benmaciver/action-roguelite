namespace Hunter.Sim;

/// <summary>Projects <see cref="GameSettings"/> and <see cref="OverlaySettings"/> state into display rows.</summary>
internal static class OverlayViewProjection
{
    public static SettingsOverlayView BuildSettingsView(
        GameSettings settings,
        IReadOnlyList<SettingsRow> visibleRows,
        int settingsIndex,
        bool isNewRunConfirmOpen,
        bool isNewRunConfirmSelected)
    {
        var rows = new SettingsRowView[visibleRows.Count];
        for (var i = 0; i < visibleRows.Count; i++)
        {
            var isCursor = i == settingsIndex;
            var prefix = isCursor ? "> " : "  ";
            rows[i] = new SettingsRowView(
                Text: prefix + FormatRowLabel(visibleRows[i], settings),
                IsCursor: isCursor,
                IsHighlighted: isCursor && !isNewRunConfirmOpen,
                SliderValue: GetSliderValue(visibleRows[i], settings));
        }

        var cancelSelected = !isNewRunConfirmSelected;
        var confirm = new NewRunConfirmView(
            IsOpen: isNewRunConfirmOpen,
            IsCancelSelected: cancelSelected,
            IsConfirmSelected: isNewRunConfirmSelected,
            CancelText: cancelSelected ? "> CANCEL" : "  CANCEL",
            ConfirmText: isNewRunConfirmSelected ? "> CONFIRM" : "  CONFIRM");

        var hint = isNewRunConfirmOpen
            ? "[LEFT/RIGHT] CHOOSE   [ENTER/SPACE] CONFIRM   [ESC] BACK"
            : "[UP/DOWN] SELECT   [LEFT/RIGHT] ADJUST   [ENTER] ACTIVATE   [TAB] CLOSE";

        return new SettingsOverlayView(rows, confirm, hint);
    }

    static string FormatRowLabel(SettingsRow row, GameSettings settings) => row switch
    {
        SettingsRow.MasterVolume => $"MASTER VOLUME: {(int)MathF.Round(settings.MasterVolume * 100)}%",
        SettingsRow.SfxVolume => $"SFX VOLUME:    {(int)MathF.Round(settings.SfxVolume * 100)}%",
        SettingsRow.MusicVolume => $"MUSIC VOLUME:  {(int)MathF.Round(settings.MusicVolume * 100)}%",
        SettingsRow.MusicEnabled => $"MUSIC:         {(settings.MusicEnabled ? "ON" : "OFF")}",
        SettingsRow.WindowMode => $"DISPLAY:       {(settings.WindowMode == WindowMode.BorderlessFullscreen ? "BORDERLESS" : "WINDOWED")}",
        SettingsRow.VSync => $"VSYNC:         {(settings.VSync ? "ON" : "OFF")}",
        SettingsRow.CameraZoom => $"CAMERA ZOOM:   {(int)MathF.Round(settings.CameraZoom * 100)}%",
        SettingsRow.Difficulty => $"DIFFICULTY:    {settings.Difficulty.ToString().ToUpperInvariant()}",
        SettingsRow.StartNewRun => "START NEW RUN",
        _ => string.Empty,
    };

    static float? GetSliderValue(SettingsRow row, GameSettings settings) => row switch
    {
        SettingsRow.MasterVolume => settings.MasterVolume,
        SettingsRow.SfxVolume => settings.SfxVolume,
        SettingsRow.MusicVolume => settings.MusicVolume,
        SettingsRow.CameraZoom => (settings.CameraZoom - Camera2D.MinZoomScale) / (Camera2D.MaxZoomScale - Camera2D.MinZoomScale),
        _ => null,
    };
}
