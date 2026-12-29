using Hunter.Sim;
using Xunit;

namespace Hunter.Tests;

public sealed class OverlayControllerTests
{
    [Fact]
    public void Precedence_prefers_settings_over_draft_and_run_over_and_pauses_when_any_modal_is_active()
    {
        var controller = new OverlayController();
        var settings = new GameSettings();

        var none = controller.Update(default, settings, isDraftOpen: false, draftChoiceCount: 0, isRunOver: false);
        Assert.Equal(ActiveOverlay.None, none.ActiveOverlay);
        Assert.False(none.IsSimulationPaused);
        Assert.False(controller.IsSimulationPaused(isDraftOpen: false, isRunOver: false));

        var runOver = controller.Update(default, settings, isDraftOpen: false, draftChoiceCount: 0, isRunOver: true);
        Assert.Equal(ActiveOverlay.RunOver, runOver.ActiveOverlay);
        Assert.True(runOver.IsSimulationPaused);
        Assert.True(controller.IsSimulationPaused(isDraftOpen: false, isRunOver: true));

        var draftOverRunOver = controller.Update(default, settings, isDraftOpen: true, draftChoiceCount: 3, isRunOver: true);
        Assert.Equal(ActiveOverlay.UpgradeDraft, draftOverRunOver.ActiveOverlay);
        Assert.True(draftOverRunOver.IsSimulationPaused);
        Assert.True(controller.IsSimulationPaused(isDraftOpen: true, isRunOver: false));

        var toggleSettings = new OverlayRawInput(ToggleSettings: true, false, false, false, false, false, false, false, false);
        var settingsOverAll = controller.Update(toggleSettings, settings, isDraftOpen: true, draftChoiceCount: 3, isRunOver: true);
        Assert.Equal(ActiveOverlay.Settings, settingsOverAll.ActiveOverlay);
        Assert.True(settingsOverAll.IsSimulationPaused);
        Assert.True(controller.IsSimulationPaused(isDraftOpen: false, isRunOver: false));
    }

    [Fact]
    public void ResetForNewRun_closes_settings_and_confirm_and_resets_draft_edge_state()
    {
        var controller = new OverlayController();
        var settings = new GameSettings();
        var left = new OverlayRawInput(false, false, false, Left: true, false, false, false, false, false);
        var toggle = new OverlayRawInput(ToggleSettings: true, false, false, false, false, false, false, false, false);
        var up = new OverlayRawInput(false, Up: true, false, false, false, false, false, false, false);
        var activate = new OverlayRawInput(false, false, false, false, false, Activate: true, false, false, false);

        // Move draft cursor to 2, then open Settings and New-Run confirmation.
        controller.Update(left, settings, isDraftOpen: true, draftChoiceCount: 3, isRunOver: false);
        Assert.Equal(2, controller.DraftIndex);
        controller.Update(toggle, settings, isDraftOpen: true, draftChoiceCount: 3, isRunOver: false);
        controller.Update(up, settings, isDraftOpen: true, draftChoiceCount: 3, isRunOver: false);
        controller.Update(activate, settings, isDraftOpen: true, draftChoiceCount: 3, isRunOver: false);
        Assert.True(controller.IsSettingsOpen);
        Assert.True(controller.IsNewRunConfirmOpen);

        controller.ResetForNewRun();

        Assert.False(controller.IsSettingsOpen);
        Assert.False(controller.IsNewRunConfirmOpen);
        Assert.False(controller.IsNewRunConfirmSelected);
        Assert.Equal(0, controller.DraftIndex);
        Assert.False(controller.IsSimulationPaused(isDraftOpen: false, isRunOver: false));

        // Draft edge state was reset, so opening draft again starts fresh at index 0.
        controller.Update(default, settings, isDraftOpen: true, draftChoiceCount: 3, isRunOver: false);
        Assert.Equal(0, controller.DraftIndex);
    }

    [Fact]
    public void Upgrade_draft_uses_edge_triggered_navigation_and_selection_and_ignores_input_under_settings()
    {
        var controller = new OverlayController();
        var settings = new GameSettings();
        var left = new OverlayRawInput(false, false, false, Left: true, false, false, false, false, false);
        var right = new OverlayRawInput(false, false, false, false, Right: true, false, false, false, false);
        var select = new OverlayRawInput(false, false, false, false, false, false, false, DraftSelect: true, false);
        var toggleSettings = new OverlayRawInput(ToggleSettings: true, false, false, false, false, false, false, false, false);

        // Opening draft starts at index 0; Left wraps to 2.
        controller.Update(left, settings, isDraftOpen: true, draftChoiceCount: 3, isRunOver: false);
        Assert.Equal(2, controller.DraftIndex);

        // Holding Left on next frame does not move again.
        controller.Update(left, settings, isDraftOpen: true, draftChoiceCount: 3, isRunOver: false);
        Assert.Equal(2, controller.DraftIndex);

        // Right wraps back to 0, then moves to 1.
        controller.Update(right, settings, isDraftOpen: true, draftChoiceCount: 3, isRunOver: false);
        Assert.Equal(0, controller.DraftIndex);
        controller.Update(default, settings, isDraftOpen: true, draftChoiceCount: 3, isRunOver: false);
        controller.Update(right, settings, isDraftOpen: true, draftChoiceCount: 3, isRunOver: false);
        Assert.Equal(1, controller.DraftIndex);

        // Settings open blocks draft selection underneath.
        controller.Update(toggleSettings, settings, isDraftOpen: true, draftChoiceCount: 3, isRunOver: false);
        var blocked = controller.Update(select, settings, isDraftOpen: true, draftChoiceCount: 3, isRunOver: false);
        Assert.Null(blocked.SelectedDraftIndex);

        // Closing settings allows draft selection on fresh press.
        controller.Update(toggleSettings, settings, isDraftOpen: true, draftChoiceCount: 3, isRunOver: false);
        var selected = controller.Update(select, settings, isDraftOpen: true, draftChoiceCount: 3, isRunOver: false);
        Assert.Equal(1, selected.SelectedDraftIndex);

        // Re-opening draft resets DraftIndex to 0.
        controller.Update(default, settings, isDraftOpen: false, draftChoiceCount: 0, isRunOver: false);
        controller.Update(default, settings, isDraftOpen: true, draftChoiceCount: 3, isRunOver: false);
        Assert.Equal(0, controller.DraftIndex);
    }

    [Fact]
    public void Run_over_restart_is_edge_triggered_and_blocked_when_settings_is_open()
    {
        var controller = new OverlayController();
        var settings = new GameSettings();
        var restart = new OverlayRawInput(false, false, false, false, false, false, false, false, Restart: true);
        var toggleSettings = new OverlayRawInput(ToggleSettings: true, false, false, false, false, false, false, false, false);

        // Blocked when Settings is open.
        controller.Update(toggleSettings, settings, isDraftOpen: false, draftChoiceCount: 0, isRunOver: true);
        var blocked = controller.Update(restart, settings, isDraftOpen: false, draftChoiceCount: 0, isRunOver: true);
        Assert.False(blocked.StartNewRun);

        // Close Settings and release Restart, then press Restart.
        controller.Update(toggleSettings, settings, isDraftOpen: false, draftChoiceCount: 0, isRunOver: true);
        var first = controller.Update(restart, settings, isDraftOpen: false, draftChoiceCount: 0, isRunOver: true);
        Assert.True(first.StartNewRun);

        // Holding Restart does not re-trigger.
        var held = controller.Update(restart, settings, isDraftOpen: false, draftChoiceCount: 0, isRunOver: true);
        Assert.False(held.StartNewRun);

        // Releasing and pressing again re-triggers.
        controller.Update(default, settings, isDraftOpen: false, draftChoiceCount: 0, isRunOver: true);
        var second = controller.Update(restart, settings, isDraftOpen: false, draftChoiceCount: 0, isRunOver: true);
        Assert.True(second.StartNewRun);
    }

    [Fact]
    public void Settings_navigation_edits_values_and_cancel_closes_settings()
    {
        var controller = new OverlayController();
        var settings = new GameSettings
        {
            MasterVolume = 0.98f,
            SfxVolume = 0.02f,
            MusicVolume = 0.50f,
            MusicEnabled = true,
            WindowMode = WindowMode.Windowed,
            VSync = true,
            Difficulty = Difficulty.Normal,
        };

        var toggle = new OverlayRawInput(ToggleSettings: true, false, false, false, false, false, false, false, false);
        var up = new OverlayRawInput(false, Up: true, false, false, false, false, false, false, false);
        var down = new OverlayRawInput(false, false, Down: true, false, false, false, false, false, false);
        var left = new OverlayRawInput(false, false, false, Left: true, false, false, false, false, false);
        var right = new OverlayRawInput(false, false, false, false, Right: true, false, false, false, false);
        var activate = new OverlayRawInput(false, false, false, false, false, Activate: true, false, false, false);
        var cancel = new OverlayRawInput(false, false, false, false, false, false, Cancel: true, false, false);

        controller.Update(toggle, settings, false, 0, false);

        // Wrap up from row 0 to StartNewRun (7), then down back to MasterVolume (0).
        controller.Update(up, settings, false, 0, false);
        Assert.Equal((int)SettingsRow.StartNewRun, controller.SettingsIndex);
        controller.Update(down, settings, false, 0, false);
        Assert.Equal((int)SettingsRow.MasterVolume, controller.SettingsIndex);

        // MasterVolume +1 clamps to 1.0.
        var res = controller.Update(right, settings, false, 0, false);
        Assert.Equal(1f, settings.MasterVolume, precision: 3);
        Assert.True(res.ApplyAudio);
        Assert.False(res.ApplyDisplay);
        Assert.True(res.SaveSettings);

        // Activate on volume row does nothing.
        res = controller.Update(activate, settings, false, 0, false);
        Assert.False(res.ApplyAudio);
        Assert.False(res.SaveSettings);

        // SfxVolume -1 clamps to 0.0.
        controller.Update(down, settings, false, 0, false);
        controller.Update(left, settings, false, 0, false);
        Assert.Equal(0f, settings.SfxVolume, precision: 3);

        // MusicVolume +1 -> 0.55.
        controller.Update(down, settings, false, 0, false);
        controller.Update(right, settings, false, 0, false);
        Assert.Equal(0.55f, settings.MusicVolume, precision: 3);

        // MusicEnabled toggles.
        controller.Update(down, settings, false, 0, false);
        controller.Update(activate, settings, false, 0, false);
        Assert.False(settings.MusicEnabled);

        // WindowMode toggles with ApplyDisplay.
        controller.Update(down, settings, false, 0, false);
        res = controller.Update(activate, settings, false, 0, false);
        Assert.Equal(WindowMode.BorderlessFullscreen, settings.WindowMode);
        Assert.True(res.ApplyDisplay);

        // VSync toggles with ApplyDisplay.
        controller.Update(down, settings, false, 0, false);
        res = controller.Update(right, settings, false, 0, false);
        Assert.False(settings.VSync);
        Assert.True(res.ApplyDisplay);

        // CameraZoom adjusts in 5% steps within [0.75, 1.25] and emits ApplyCamera without ApplyDisplay.
        controller.Update(down, settings, false, 0, false);
        res = controller.Update(left, settings, false, 0, false);
        Assert.Equal(0.95f, settings.CameraZoom, precision: 3);
        Assert.False(res.ApplyAudio);
        Assert.True(res.ApplyCamera);
        Assert.False(res.ApplyDisplay);
        Assert.True(res.SaveSettings);

        res = controller.Update(activate, settings, false, 0, false);
        Assert.False(res.ApplyCamera);
        Assert.False(res.SaveSettings);

        for (var i = 0; i < 6; i++)
        {
            controller.Update(default, settings, false, 0, false);
            controller.Update(left, settings, false, 0, false);
        }
        Assert.Equal(Camera2D.MinZoomScale, settings.CameraZoom, precision: 3);

        for (var i = 0; i < 12; i++)
        {
            controller.Update(default, settings, false, 0, false);
            controller.Update(right, settings, false, 0, false);
        }
        Assert.Equal(Camera2D.MaxZoomScale, settings.CameraZoom, precision: 3);

        // Difficulty cycles: Normal -> Hard -> Brutal -> Normal, and Normal -1 -> Brutal.
        controller.Update(down, settings, false, 0, false);
        controller.Update(right, settings, false, 0, false);
        Assert.Equal(Difficulty.Hard, settings.Difficulty);
        controller.Update(default, settings, false, 0, false);
        controller.Update(activate, settings, false, 0, false);
        Assert.Equal(Difficulty.Brutal, settings.Difficulty);
        controller.Update(default, settings, false, 0, false);
        controller.Update(activate, settings, false, 0, false);
        Assert.Equal(Difficulty.Normal, settings.Difficulty);
        controller.Update(left, settings, false, 0, false);
        Assert.Equal(Difficulty.Brutal, settings.Difficulty);

        // Cancel closes settings.
        res = controller.Update(cancel, settings, false, 0, false);
        Assert.False(controller.IsSettingsOpen);
        Assert.Equal(ActiveOverlay.None, res.ActiveOverlay);
    }

    [Fact]
    public void New_run_confirmation_opens_toggles_cancels_and_confirms()
    {
        var controller = new OverlayController();
        var settings = new GameSettings();
        var toggle = new OverlayRawInput(ToggleSettings: true, false, false, false, false, false, false, false, false);
        var up = new OverlayRawInput(false, Up: true, false, false, false, false, false, false, false);
        var right = new OverlayRawInput(false, false, false, false, Right: true, false, false, false, false);
        var activate = new OverlayRawInput(false, false, false, false, false, Activate: true, false, false, false);
        var cancel = new OverlayRawInput(false, false, false, false, false, false, Cancel: true, false, false);

        controller.Update(toggle, settings, false, 0, false);
        controller.Update(up, settings, false, 0, false); // StartNewRun row

        // Open confirm prompt (Cancel focused by default).
        var res = controller.Update(activate, settings, false, 0, false);
        Assert.True(controller.IsNewRunConfirmOpen);
        Assert.False(controller.IsNewRunConfirmSelected);
        Assert.False(res.StartNewRun);

        // Cancel closes prompt, keeping settings open.
        res = controller.Update(cancel, settings, false, 0, false);
        Assert.False(controller.IsNewRunConfirmOpen);
        Assert.True(controller.IsSettingsOpen);
        Assert.False(res.StartNewRun);

        // Re-open, toggle to Confirm, and activate -> emits StartNewRun.
        controller.Update(activate, settings, false, 0, false);
        controller.Update(right, settings, false, 0, false);
        Assert.True(controller.IsNewRunConfirmSelected);
        res = controller.Update(activate, settings, false, 0, false);
        Assert.False(controller.IsNewRunConfirmOpen);
        Assert.True(res.StartNewRun);
    }

    [Fact]
    public void Settings_view_projects_rows_cursor_highlights_and_confirm_prompt()
    {
        var controller = new OverlayController();
        var settings = new GameSettings
        {
            MasterVolume = 0.80f,
            SfxVolume = 0.60f,
            MusicVolume = 0.40f,
            MusicEnabled = false,
            WindowMode = WindowMode.BorderlessFullscreen,
            VSync = false,
            CameraZoom = 1.15f,
            Difficulty = Difficulty.Brutal,
        };
        var toggle = new OverlayRawInput(ToggleSettings: true, false, false, false, false, false, false, false, false);
        var up = new OverlayRawInput(false, Up: true, false, false, false, false, false, false, false);
        var activate = new OverlayRawInput(false, false, false, false, false, Activate: true, false, false, false);

        controller.Update(toggle, settings, false, 0, false);
        var view = controller.GetSettingsView(settings);

        Assert.Equal(9, view.Rows.Count);
        Assert.Equal("> MASTER VOLUME: 80%", view.Rows[0].Text);
        Assert.True(view.Rows[0].IsCursor);
        Assert.True(view.Rows[0].IsHighlighted);
        Assert.Equal("  SFX VOLUME:    60%", view.Rows[1].Text);
        Assert.Equal("  MUSIC VOLUME:  40%", view.Rows[2].Text);
        Assert.Equal("  MUSIC:         OFF", view.Rows[3].Text);
        Assert.Equal("  DISPLAY:       BORDERLESS", view.Rows[4].Text);
        Assert.Equal("  VSYNC:         OFF", view.Rows[5].Text);
        Assert.Equal("  CAMERA ZOOM:   115%", view.Rows[6].Text);
        Assert.Equal("  DIFFICULTY:    BRUTAL", view.Rows[7].Text);
        Assert.Equal("  START NEW RUN", view.Rows[8].Text);
        Assert.False(view.NewRunConfirm.IsOpen);
        Assert.Contains("[UP/DOWN] SELECT", view.HintText);

        // Move to StartNewRun and open confirm: row still has cursor, but IsHighlighted is false.
        controller.Update(up, settings, false, 0, false);
        controller.Update(activate, settings, false, 0, false);
        var confirmView = controller.GetSettingsView(settings);
        Assert.True(confirmView.Rows[8].IsCursor);
        Assert.False(confirmView.Rows[8].IsHighlighted);
        Assert.True(confirmView.NewRunConfirm.IsOpen);
        Assert.True(confirmView.NewRunConfirm.IsCancelSelected);
        Assert.False(confirmView.NewRunConfirm.IsConfirmSelected);
        Assert.Equal("> CANCEL", confirmView.NewRunConfirm.CancelText);
        Assert.Equal("  CONFIRM", confirmView.NewRunConfirm.ConfirmText);
        Assert.Contains("[LEFT/RIGHT] CHOOSE", confirmView.HintText);
    }

    [Fact]
    public void Settings_view_projects_gamepad_hints_when_gamepad_is_active()
    {
        var controller = new OverlayController();
        var settings = new GameSettings();
        var toggle = new OverlayRawInput(ToggleSettings: true, false, false, false, false, false, false, false, false);
        var up = new OverlayRawInput(false, Up: true, false, false, false, false, false, false, false);
        var activate = new OverlayRawInput(false, false, false, false, false, Activate: true, false, false, false);

        controller.Update(toggle, settings, false, 0, false);
        var view = controller.GetSettingsView(settings, InputDeviceKind.Gamepad);
        Assert.Equal("[DPAD/STICK] SELECT/ADJUST   [A] ACTIVATE   [B/START] CLOSE", view.HintText);

        controller.Update(up, settings, false, 0, false);
        controller.Update(activate, settings, false, 0, false);
        var confirmView = controller.GetSettingsView(settings, InputDeviceKind.Gamepad);
        Assert.Equal("[DPAD/STICK] CHOOSE   [A] CONFIRM   [B] BACK", confirmView.HintText);
    }

    [Fact]
    public void Input_prompts_match_active_device_for_hud_draft_and_run_over()
    {
        Assert.Equal("[TAB] SETTINGS", OverlayViewProjection.GetHudSettingsHint(InputDeviceKind.KeyboardMouse));
        Assert.Equal("[START] SETTINGS", OverlayViewProjection.GetHudSettingsHint(InputDeviceKind.Gamepad));

        Assert.Equal("[1]", OverlayViewProjection.GetWeaponSlotLabel(1, InputDeviceKind.KeyboardMouse));
        Assert.Equal("1", OverlayViewProjection.GetWeaponSlotLabel(1, InputDeviceKind.Gamepad));

        Assert.Null(OverlayViewProjection.GetWeaponCycleHint(InputDeviceKind.KeyboardMouse));
        Assert.Equal("[Y] CYCLE", OverlayViewProjection.GetWeaponCycleHint(InputDeviceKind.Gamepad));

        Assert.Equal("[LEFT/RIGHT] CHOOSE   [ENTER] SELECT", OverlayViewProjection.GetUpgradeDraftHint(InputDeviceKind.KeyboardMouse));
        Assert.Equal("[DPAD/STICK] CHOOSE   [X] SELECT", OverlayViewProjection.GetUpgradeDraftHint(InputDeviceKind.Gamepad));

        Assert.Equal("[R / ENTER] RESTART    [TAB] SETTINGS", OverlayViewProjection.GetRunOverHint(InputDeviceKind.KeyboardMouse));
        Assert.Equal("[A] RESTART    [START] SETTINGS", OverlayViewProjection.GetRunOverHint(InputDeviceKind.Gamepad));
    }
}
