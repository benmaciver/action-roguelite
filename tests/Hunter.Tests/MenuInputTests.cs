using Hunter.Sim;
using Xunit;

namespace Hunter.Tests;

public sealed class MenuInputTests
{
    [Fact]
    public void Resolve_fires_edge_triggered_commands_on_press_and_ignores_held_inputs()
    {
        var prev = default(MenuRawInput);
        var held = new MenuRawInput(
            ToggleSettings: true,
            Up: true,
            Down: false,
            Left: false,
            Right: true,
            Activate: true,
            Cancel: false);

        var firstFrame = MenuInput.Resolve(held, prev);
        Assert.True(firstFrame.ToggleSettings);
        Assert.True(firstFrame.Up);
        Assert.False(firstFrame.Down);
        Assert.Equal(1, firstFrame.Delta);
        Assert.True(firstFrame.Activate);
        Assert.False(firstFrame.Cancel);

        // Holding the same inputs on the next frame must not re-trigger.
        var secondFrame = MenuInput.Resolve(held, held);
        Assert.Equal(default(MenuCommands), secondFrame);
    }

    [Fact]
    public void Resolve_produces_negative_delta_on_left_and_zero_when_both_pressed()
    {
        var prev = default(MenuRawInput);

        var leftOnly = MenuInput.Resolve(prev with { Left = true }, prev);
        Assert.Equal(-1, leftOnly.Delta);

        var both = MenuInput.Resolve(prev with { Left = true, Right = true }, prev);
        Assert.Equal(0, both.Delta);
    }

    [Fact]
    public void Resolve_re_triggers_after_release_and_press()
    {
        var pressed = new MenuRawInput(false, false, true, false, false, false, false);
        var released = default(MenuRawInput);

        var heldFrame = MenuInput.Resolve(pressed, pressed);
        Assert.False(heldFrame.Down);

        var releaseFrame = MenuInput.Resolve(released, pressed);
        Assert.False(releaseFrame.Down);

        var rePressFrame = MenuInput.Resolve(pressed, released);
        Assert.True(rePressFrame.Down);
    }

    [Fact]
    public void Settings_menu_navigates_adjusts_and_cancels_from_resolved_commands()
    {
        var settings = new GameSettings { MasterVolume = 0.50f };
        var state = SettingsMenuState.Initial;
        var prev = default(MenuRawInput);

        // Move down to SfxVolume, then right to increase, then cancel to close.
        var downInput = prev with { Down = true };
        var downCmd = MenuInput.Resolve(downInput, prev);
        (state, _) = state.HandleInput(settings, downCmd.Up, downCmd.Down, downCmd.Delta, downCmd.Activate, downCmd.Cancel);
        Assert.Equal((int)SettingsRow.SfxVolume, state.SelectedIndex);

        var rightInput = prev with { Right = true };
        var rightCmd = MenuInput.Resolve(rightInput, downInput);
        SettingsMenuEffects effects;
        (state, effects) = state.HandleInput(settings, rightCmd.Up, rightCmd.Down, rightCmd.Delta, rightCmd.Activate, rightCmd.Cancel);
        Assert.True(effects.ApplyAudio);
        Assert.True(effects.SaveSettings);

        var cancelInput = prev with { Cancel = true };
        var cancelCmd = MenuInput.Resolve(cancelInput, rightInput);
        (_, effects) = state.HandleInput(settings, cancelCmd.Up, cancelCmd.Down, cancelCmd.Delta, cancelCmd.Activate, cancelCmd.Cancel);
        Assert.True(effects.CloseSettings);
    }
}
