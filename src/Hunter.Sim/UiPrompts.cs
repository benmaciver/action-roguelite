namespace Hunter.Sim;

/// <summary>Selects keyboard/mouse or gamepad control prompt strings for HUD and menu overlays.</summary>
public static class UiPrompts
{
    public static string HudSettings(InputDeviceKind device) =>
        device == InputDeviceKind.Gamepad ? "[START] SETTINGS" : "[TAB] SETTINGS";

    public static string UpgradeDraft(InputDeviceKind device) =>
        device == InputDeviceKind.Gamepad
            ? "[LEFT/RIGHT] CHOOSE   [A] SELECT"
            : "[1 / 2 / 3] OR [CLICK] OR [LEFT/RIGHT - ENTER/A] TO SELECT";

    public static string EndOfRun(InputDeviceKind device) =>
        device == InputDeviceKind.Gamepad
            ? "[A] RESTART    [START] SETTINGS"
            : "[R / ENTER] RESTART    [TAB] SETTINGS";

    public static string Settings(InputDeviceKind device, bool confirmOpen) =>
        (device, confirmOpen) switch
        {
            (InputDeviceKind.Gamepad, true) => "[LEFT/RIGHT] CHOOSE   [A] CONFIRM   [B] BACK",
            (InputDeviceKind.Gamepad, false) => "[UP/DOWN] SELECT   [LEFT/RIGHT] ADJUST   [A] ACTIVATE   [B/START] CLOSE",
            (_, true) => "[LEFT/RIGHT] CHOOSE   [ENTER/SPACE] CONFIRM   [ESC] BACK",
            (_, false) => "[UP/DOWN] SELECT   [LEFT/RIGHT] ADJUST   [ENTER] ACTIVATE   [TAB] CLOSE",
        };
}
