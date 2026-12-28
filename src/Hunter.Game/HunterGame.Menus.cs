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
        if (result.SaveSettings) UserDataStore.SaveSettings(_settings);

        return result.IsSimulationPaused;
    }

    static OverlayRawInput SampleOverlayInput(KeyboardState keys, GamePadState pad)
    {
        var padConnected = pad.IsConnected;
        return new OverlayRawInput(
            ToggleSettings: keys.IsKeyDown(Keys.Tab) || keys.IsKeyDown(Keys.F1) ||
                            (padConnected && pad.IsButtonDown(Buttons.Start)),
            Up: keys.IsKeyDown(Keys.Up) || keys.IsKeyDown(Keys.W) ||
                (padConnected && (pad.IsButtonDown(Buttons.DPadUp) || pad.IsButtonDown(Buttons.LeftThumbstickUp))),
            Down: keys.IsKeyDown(Keys.Down) || keys.IsKeyDown(Keys.S) ||
                  (padConnected && (pad.IsButtonDown(Buttons.DPadDown) || pad.IsButtonDown(Buttons.LeftThumbstickDown))),
            Left: keys.IsKeyDown(Keys.Left) || keys.IsKeyDown(Keys.A) ||
                  (padConnected && (pad.IsButtonDown(Buttons.DPadLeft) || pad.IsButtonDown(Buttons.LeftThumbstickLeft))),
            Right: keys.IsKeyDown(Keys.Right) || keys.IsKeyDown(Keys.D) ||
                   (padConnected && (pad.IsButtonDown(Buttons.DPadRight) || pad.IsButtonDown(Buttons.LeftThumbstickRight))),
            Activate: keys.IsKeyDown(Keys.Enter) || keys.IsKeyDown(Keys.Space) ||
                      (padConnected && pad.IsButtonDown(Buttons.A)),
            Cancel: keys.IsKeyDown(Keys.Escape) ||
                    (padConnected && pad.IsButtonDown(Buttons.B)),
            DraftSelect: keys.IsKeyDown(Keys.Enter) ||
                         (padConnected && pad.IsButtonDown(Buttons.X)),
            Restart: keys.IsKeyDown(Keys.R) || keys.IsKeyDown(Keys.Enter) ||
                     (padConnected && pad.IsButtonDown(Buttons.A)));
    }
}
