using Hunter.Sim;
using Xunit;

namespace Hunter.Tests;

public sealed class SettingsMenuTests
{
    [Fact]
    public void Navigation_wraps_across_all_eight_rows()
    {
        var settings = new GameSettings();
        var state = SettingsMenuState.Initial;

        var (wrappedUp, effectsUp) = state.HandleInput(settings, up: true, down: false, delta: 0, activate: false, cancel: false);
        Assert.Equal((int)SettingsRow.StartNewRun, wrappedUp.SelectedIndex);
        Assert.Equal(SettingsMenuEffects.None, effectsUp);

        var (wrappedDown, effectsDown) = wrappedUp.HandleInput(settings, up: false, down: true, delta: 0, activate: false, cancel: false);
        Assert.Equal((int)SettingsRow.MasterVolume, wrappedDown.SelectedIndex);
        Assert.Equal(SettingsMenuEffects.None, effectsDown);
    }

    [Theory]
    [InlineData(SettingsRow.MasterVolume)]
    [InlineData(SettingsRow.SfxVolume)]
    [InlineData(SettingsRow.MusicVolume)]
    public void Volume_rows_adjust_and_clamp_with_audio_and_save_effects(SettingsRow row)
    {
        var settings = new GameSettings
        {
            MasterVolume = 0.98f,
            SfxVolume = 0.02f,
            MusicVolume = 0.50f,
        };
        var state = new SettingsMenuState((int)row, NewRunConfirmState.Closed);

        var delta = row == SettingsRow.SfxVolume ? -1 : 1;
        var (_, effects) = state.HandleInput(settings, up: false, down: false, delta: delta, activate: false, cancel: false);

        Assert.True(effects.ApplyAudio);
        Assert.False(effects.ApplyDisplay);
        Assert.True(effects.SaveSettings);
        Assert.False(effects.StartNewRun);
        Assert.False(effects.CloseSettings);

        switch (row)
        {
            case SettingsRow.MasterVolume:
                Assert.Equal(1f, settings.MasterVolume, precision: 3);
                break;
            case SettingsRow.SfxVolume:
                Assert.Equal(0f, settings.SfxVolume, precision: 3);
                break;
            case SettingsRow.MusicVolume:
                Assert.Equal(0.55f, settings.MusicVolume, precision: 3);
                break;
        }
    }

    [Theory]
    [InlineData(SettingsRow.MasterVolume)]
    [InlineData(SettingsRow.SfxVolume)]
    [InlineData(SettingsRow.MusicVolume)]
    public void Volume_rows_ignore_activate_without_delta(SettingsRow row)
    {
        var settings = new GameSettings { MasterVolume = 0.5f, SfxVolume = 0.5f, MusicVolume = 0.5f };
        var state = new SettingsMenuState((int)row, NewRunConfirmState.Closed);

        var (_, effects) = state.HandleInput(settings, up: false, down: false, delta: 0, activate: true, cancel: false);

        Assert.Equal(SettingsMenuEffects.None, effects);
        Assert.Equal(0.5f, settings.MasterVolume, precision: 3);
        Assert.Equal(0.5f, settings.SfxVolume, precision: 3);
        Assert.Equal(0.5f, settings.MusicVolume, precision: 3);
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    public void Music_row_toggles_on_delta_or_activate(int delta, bool activate)
    {
        var settings = new GameSettings { MusicEnabled = true };
        var state = new SettingsMenuState((int)SettingsRow.MusicEnabled, NewRunConfirmState.Closed);

        var (_, effects) = state.HandleInput(settings, up: false, down: false, delta: delta, activate: activate, cancel: false);

        Assert.False(settings.MusicEnabled);
        Assert.Equal(new SettingsMenuEffects(ApplyAudio: true, ApplyDisplay: false, SaveSettings: true, StartNewRun: false, CloseSettings: false), effects);
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(0, true)]
    public void Window_mode_and_vsync_rows_update_display_and_save(int delta, bool activate)
    {
        var settings = new GameSettings { WindowMode = WindowMode.Windowed, VSync = true };
        var windowState = new SettingsMenuState((int)SettingsRow.WindowMode, NewRunConfirmState.Closed);
        var vsyncState = new SettingsMenuState((int)SettingsRow.VSync, NewRunConfirmState.Closed);

        var (_, windowEffects) = windowState.HandleInput(settings, up: false, down: false, delta: delta, activate: activate, cancel: false);
        Assert.Equal(WindowMode.BorderlessFullscreen, settings.WindowMode);
        Assert.Equal(new SettingsMenuEffects(ApplyAudio: true, ApplyDisplay: true, SaveSettings: true, StartNewRun: false, CloseSettings: false), windowEffects);

        var (_, vsyncEffects) = vsyncState.HandleInput(settings, up: false, down: false, delta: delta, activate: activate, cancel: false);
        Assert.False(settings.VSync);
        Assert.Equal(new SettingsMenuEffects(ApplyAudio: true, ApplyDisplay: true, SaveSettings: true, StartNewRun: false, CloseSettings: false), vsyncEffects);
    }

    [Theory]
    [InlineData(Difficulty.Normal, 1, false, Difficulty.Hard)]
    [InlineData(Difficulty.Normal, -1, false, Difficulty.Brutal)]
    [InlineData(Difficulty.Hard, 0, true, Difficulty.Brutal)]
    public void Difficulty_row_cycles_on_delta_or_activate(Difficulty initial, int delta, bool activate, Difficulty expected)
    {
        var settings = new GameSettings { Difficulty = initial };
        var state = new SettingsMenuState((int)SettingsRow.Difficulty, NewRunConfirmState.Closed);

        var (_, effects) = state.HandleInput(settings, up: false, down: false, delta: delta, activate: activate, cancel: false);

        Assert.Equal(expected, settings.Difficulty);
        Assert.Equal(new SettingsMenuEffects(ApplyAudio: true, ApplyDisplay: false, SaveSettings: true, StartNewRun: false, CloseSettings: false), effects);
    }

    [Fact]
    public void Start_new_run_row_opens_confirm_prompt_and_delegates_confirmation()
    {
        var settings = new GameSettings();
        var state = new SettingsMenuState((int)SettingsRow.StartNewRun, NewRunConfirmState.Closed);

        var (ignoredDelta, effectsDelta) = state.HandleInput(settings, up: false, down: false, delta: 1, activate: false, cancel: false);
        Assert.False(ignoredDelta.NewRunConfirm.IsOpen);
        Assert.Equal(SettingsMenuEffects.None, effectsDelta);

        var (opened, effectsOpen) = state.HandleInput(settings, up: false, down: false, delta: 0, activate: true, cancel: false);
        Assert.True(opened.NewRunConfirm.IsOpen);
        Assert.False(opened.NewRunConfirm.IsConfirmSelected);
        Assert.Equal(SettingsMenuEffects.None, effectsOpen);

        var (selectedConfirm, effectsMove) = opened.HandleInput(settings, up: true, down: false, delta: 1, activate: false, cancel: false);
        Assert.Equal((int)SettingsRow.StartNewRun, selectedConfirm.SelectedIndex);
        Assert.True(selectedConfirm.NewRunConfirm.IsOpen);
        Assert.True(selectedConfirm.NewRunConfirm.IsConfirmSelected);
        Assert.Equal(SettingsMenuEffects.None, effectsMove);

        var (confirmed, effectsConfirm) = selectedConfirm.HandleInput(settings, up: false, down: false, delta: 0, activate: true, cancel: false);
        Assert.False(confirmed.NewRunConfirm.IsOpen);
        Assert.Equal(new SettingsMenuEffects(ApplyAudio: false, ApplyDisplay: false, SaveSettings: false, StartNewRun: true, CloseSettings: false), effectsConfirm);
    }

    [Fact]
    public void Cancel_closes_confirm_prompt_first_and_closes_settings_when_prompt_is_closed()
    {
        var settings = new GameSettings();
        var promptOpen = new SettingsMenuState((int)SettingsRow.StartNewRun, new NewRunConfirmState(IsOpen: true, IsConfirmSelected: true));

        var (promptClosed, promptEffects) = promptOpen.HandleInput(settings, up: false, down: false, delta: 0, activate: false, cancel: true);
        Assert.False(promptClosed.NewRunConfirm.IsOpen);
        Assert.Equal(SettingsMenuEffects.None, promptEffects);

        var (afterClose, closeEffects) = promptClosed.HandleInput(settings, up: false, down: false, delta: 0, activate: false, cancel: true);
        Assert.False(afterClose.NewRunConfirm.IsOpen);
        Assert.Equal(new SettingsMenuEffects(ApplyAudio: false, ApplyDisplay: false, SaveSettings: false, StartNewRun: false, CloseSettings: true), closeEffects);
    }
}
