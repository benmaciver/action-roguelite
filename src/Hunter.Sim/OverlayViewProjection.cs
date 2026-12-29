namespace Hunter.Sim;

/// <summary>Projects <see cref="GameSettings"/>, <see cref="OverlaySettings"/>, and HUD prompt state into display text.</summary>
public static class OverlayViewProjection
{
    public static SettingsOverlayView BuildSettingsView(
        GameSettings settings,
        int settingsIndex,
        bool isNewRunConfirmOpen,
        bool isNewRunConfirmSelected,
        InputDeviceKind activeDevice = InputDeviceKind.KeyboardMouse)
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

        var hint = GetSettingsHint(isNewRunConfirmOpen, activeDevice);

        return new SettingsOverlayView(rows, confirm, hint);
    }

    public static string GetSettingsHint(bool isNewRunConfirmOpen, InputDeviceKind activeDevice) =>
        (isNewRunConfirmOpen, activeDevice) switch
        {
            (true, InputDeviceKind.Gamepad) => "[DPAD/STICK] CHOOSE   [A] CONFIRM   [B] BACK",
            (true, _) => "[LEFT/RIGHT] CHOOSE   [ENTER/SPACE] CONFIRM   [ESC] BACK",
            (false, InputDeviceKind.Gamepad) => "[DPAD/STICK] SELECT/ADJUST   [A] ACTIVATE   [B/START] CLOSE",
            (false, _) => "[UP/DOWN] SELECT   [LEFT/RIGHT] ADJUST   [ENTER] ACTIVATE   [TAB] CLOSE",
        };

    public static string GetHudSettingsHint(InputDeviceKind activeDevice) =>
        activeDevice == InputDeviceKind.Gamepad ? "[START] SETTINGS" : "[TAB] SETTINGS";

    public static string GetWeaponSlotLabel(int slotNumber, InputDeviceKind activeDevice) =>
        activeDevice == InputDeviceKind.Gamepad ? slotNumber.ToString() : $"[{slotNumber}]";

    public static string? GetWeaponCycleHint(InputDeviceKind activeDevice) =>
        activeDevice == InputDeviceKind.Gamepad ? "[Y] CYCLE" : null;

    public static string GetUpgradeDraftHint(InputDeviceKind activeDevice) =>
        activeDevice == InputDeviceKind.Gamepad
            ? "[DPAD/STICK] CHOOSE   [X] SELECT"
            : "[LEFT/RIGHT] CHOOSE   [ENTER] SELECT";

    public static string GetRunOverHint(InputDeviceKind activeDevice) =>
        activeDevice == InputDeviceKind.Gamepad
            ? "[A] RESTART    [START] SETTINGS"
            : "[R / ENTER] RESTART    [TAB] SETTINGS";
}
