using Hunter.Sim;

namespace Hunter.Tests;

public class UiPromptsTests
{
    [Fact]
    public void KeyboardMouse_prompts_preserve_existing_strings()
    {
        Assert.Equal("[TAB] SETTINGS", UiPrompts.HudSettings(InputDeviceKind.KeyboardMouse));
        Assert.Equal("[1 / 2 / 3] OR [CLICK] OR [LEFT/RIGHT - ENTER/A] TO SELECT", UiPrompts.UpgradeDraft(InputDeviceKind.KeyboardMouse));
        Assert.Equal("[R / ENTER] RESTART    [TAB] SETTINGS", UiPrompts.EndOfRun(InputDeviceKind.KeyboardMouse));
        Assert.Equal("[UP/DOWN] SELECT   [LEFT/RIGHT] ADJUST   [ENTER] ACTIVATE   [TAB] CLOSE",
            UiPrompts.Settings(InputDeviceKind.KeyboardMouse, confirmOpen: false));
        Assert.Equal("[LEFT/RIGHT] CHOOSE   [ENTER/SPACE] CONFIRM   [ESC] BACK",
            UiPrompts.Settings(InputDeviceKind.KeyboardMouse, confirmOpen: true));
    }

    [Fact]
    public void Gamepad_prompts_use_gamepad_controls()
    {
        Assert.Equal("[START] SETTINGS", UiPrompts.HudSettings(InputDeviceKind.Gamepad));
        Assert.Equal("[LEFT/RIGHT] CHOOSE   [A] SELECT", UiPrompts.UpgradeDraft(InputDeviceKind.Gamepad));
        Assert.Equal("[A] RESTART    [START] SETTINGS", UiPrompts.EndOfRun(InputDeviceKind.Gamepad));
        Assert.Equal("[UP/DOWN] SELECT   [LEFT/RIGHT] ADJUST   [A] ACTIVATE   [B/START] CLOSE",
            UiPrompts.Settings(InputDeviceKind.Gamepad, confirmOpen: false));
        Assert.Equal("[LEFT/RIGHT] CHOOSE   [A] CONFIRM   [B] BACK",
            UiPrompts.Settings(InputDeviceKind.Gamepad, confirmOpen: true));
    }
}
