namespace Hunter.Sim;

/// <summary>Projects <see cref="GameSettings"/> and <see cref="OverlaySettings"/> state into display rows.</summary>
internal static class OverlayViewProjection
{
    public static SettingsOverlayView BuildSettingsView(
        GameSettings settings,
        int settingsIndex,
        bool isNewRunConfirmOpen,
        bool isNewRunConfirmSelected)
    {
        string[] labels =
        {
            $"MASTER VOLUME: {(int)MathF.Round(settings.MasterVolume * 100)}%",
            $"SFX VOLUME:    {(int)MathF.Round(settings.SfxVolume * 100)}%",
            $"MUSIC VOLUME:  {(int)MathF.Round(settings.MusicVolume * 100)}%",
            $"MUSIC:         {(settings.MusicEnabled ? "ON" : "OFF")}",
            $"DISPLAY:       {(settings.WindowMode == WindowMode.BorderlessFullscreen ? "BORDERLESS" : "WINDOWED")}",
            $"VSYNC:         {(settings.VSync ? "ON" : "OFF")}",
            $"CAMERA ZOOM:   {(int)MathF.Round(settings.CameraZoom * 100)}%",
            $"DIFFICULTY:    {settings.Difficulty.ToString().ToUpperInvariant()}",
            "START NEW RUN",
        };

        var rows = new SettingsRowView[labels.Length];
        for (var i = 0; i < labels.Length; i++)
        {
            var isCursor = i == settingsIndex;
            var prefix = isCursor ? "> " : "  ";
            rows[i] = new SettingsRowView(
                Text: prefix + labels[i],
                IsCursor: isCursor,
                IsHighlighted: isCursor && !isNewRunConfirmOpen);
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
}
