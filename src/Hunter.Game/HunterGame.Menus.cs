using Hunter.Sim;
using Microsoft.Xna.Framework.Input;

namespace Hunter.Game;

public sealed partial class HunterGame
{
    bool HandleMenus(KeyboardState keys, GamePadState pad)
    {
        var result = _overlay.Update(
            SampleOverlayInput(keys, pad),
            _settings,
            _world.IsDraftOpen,
            _world.DraftChoices.Count,
            _world.IsRunOver);

        if (result.SelectedDraftIndex.HasValue)
            _world.SelectDraftChoice(result.SelectedDraftIndex.Value);

        if (result.StartNewRun) StartNewRun();
        if (result.ApplyAudio) ApplyAudioSettings();
        if (result.ApplyDisplay) ApplyDisplaySettings(applyChanges: true);
        if (result.ApplyCamera) _camera.SetZoomScale(_settings.CameraZoom);
        if (result.SaveSettings) UserDataStore.SaveSettings(_settings);

        return result.IsSimulationPaused;
    }

    static OverlayRawInput SampleOverlayInput(KeyboardState keys, GamePadState pad)
    {
        return new OverlayRawInput(
            ToggleSettings: AnyKeyDown(keys, Keys.Tab, Keys.F1) || AnyPadDown(pad, Buttons.Start),
            Up: AnyKeyDown(keys, Keys.Up, Keys.W) || AnyPadDown(pad, Buttons.DPadUp, Buttons.LeftThumbstickUp),
            Down: AnyKeyDown(keys, Keys.Down, Keys.S) || AnyPadDown(pad, Buttons.DPadDown, Buttons.LeftThumbstickDown),
            Left: AnyKeyDown(keys, Keys.Left, Keys.A) || AnyPadDown(pad, Buttons.DPadLeft, Buttons.LeftThumbstickLeft),
            Right: AnyKeyDown(keys, Keys.Right, Keys.D) || AnyPadDown(pad, Buttons.DPadRight, Buttons.LeftThumbstickRight),
            Activate: AnyKeyDown(keys, Keys.Enter, Keys.Space) || AnyPadDown(pad, Buttons.A),
            Cancel: AnyKeyDown(keys, Keys.Escape) || AnyPadDown(pad, Buttons.B),
            DraftSelect: AnyKeyDown(keys, Keys.Enter) || AnyPadDown(pad, Buttons.X),
            Restart: AnyKeyDown(keys, Keys.R, Keys.Enter) || AnyPadDown(pad, Buttons.A));
    }

    static bool AnyKeyDown(KeyboardState keys, params Keys[] candidates)
    {
        foreach (var key in candidates)
        {
            if (keys.IsKeyDown(key))
                return true;
        }
        return false;
    }

    static bool AnyPadDown(GamePadState pad, params Buttons[] candidates)
    {
        if (!pad.IsConnected)
            return false;

        foreach (var button in candidates)
        {
            if (pad.IsButtonDown(button))
                return true;
        }
        return false;
    }
}
