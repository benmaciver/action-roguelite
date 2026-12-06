using Hunter.Sim;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Hunter.Game;

public sealed partial class HunterGame
{
    void HandleMenus(KeyboardState keys, MouseState mouse, GamePadState pad)
    {
        var menuCmd = MenuInput.Resolve(SampleMenuInput(keys, pad), SampleMenuInput(_prevKeys, _prevPad));

        if (menuCmd.ToggleSettings)
        {
            _showSettings = !_showSettings;
            _settingsMenu = _settingsMenu with { NewRunConfirm = NewRunConfirmState.Closed };
        }

        if (_showSettings)
        {
            HandleSettingsInput(menuCmd);
            return;
        }

        if (_world.IsDraftOpen)
        {
            HandleDraftInput(keys, mouse, pad);
            return;
        }

        if (_world.IsRunOver)
        {
            if (JustPressed(keys, _prevKeys, Keys.R) || JustPressed(keys, _prevKeys, Keys.Enter) ||
                JustPressed(pad, _prevPad, Buttons.A))
            {
                StartNewRun();
            }
        }
    }

    static MenuRawInput SampleMenuInput(KeyboardState keys, GamePadState pad)
    {
        var padConnected = pad.IsConnected;
        return new MenuRawInput(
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
                    (padConnected && pad.IsButtonDown(Buttons.B)));
    }

    void HandleSettingsInput(MenuCommands cmd)
    {
        var (next, effects) = _settingsMenu.HandleInput(_settings, cmd.Up, cmd.Down, cmd.Delta, cmd.Activate, cmd.Cancel);
        _settingsMenu = next;

        if (effects.CloseSettings) _showSettings = false;
        if (effects.StartNewRun) StartNewRun();
        if (effects.ApplyAudio) ApplyAudioSettings();
        if (effects.ApplyDisplay) ApplyDisplaySettings(applyChanges: true);
        if (effects.SaveSettings) UserDataStore.SaveSettings(_settings);
    }

    void HandleDraftInput(KeyboardState keys, MouseState mouse, GamePadState pad)
    {
        var choiceCount = _world.DraftChoices.Count;
        if (choiceCount == 0) return;

        if (JustPressed(keys, _prevKeys, Keys.D1) || JustPressed(keys, _prevKeys, Keys.NumPad1))
        {
            _world.SelectDraftChoice(0);
            return;
        }
        if ((JustPressed(keys, _prevKeys, Keys.D2) || JustPressed(keys, _prevKeys, Keys.NumPad2)) && choiceCount > 1)
        {
            _world.SelectDraftChoice(1);
            return;
        }
        if ((JustPressed(keys, _prevKeys, Keys.D3) || JustPressed(keys, _prevKeys, Keys.NumPad3)) && choiceCount > 2)
        {
            _world.SelectDraftChoice(2);
            return;
        }

        if (JustPressed(keys, _prevKeys, Keys.Left) || JustPressed(keys, _prevKeys, Keys.A) ||
            JustPressed(pad, _prevPad, Buttons.DPadLeft) || JustPressed(pad, _prevPad, Buttons.LeftThumbstickLeft))
        {
            _draftIndex = (_draftIndex + choiceCount - 1) % choiceCount;
        }
        if (JustPressed(keys, _prevKeys, Keys.Right) || JustPressed(keys, _prevKeys, Keys.D) ||
            JustPressed(pad, _prevPad, Buttons.DPadRight) || JustPressed(pad, _prevPad, Buttons.LeftThumbstickRight))
        {
            _draftIndex = (_draftIndex + 1) % choiceCount;
        }

        if (JustPressed(keys, _prevKeys, Keys.Enter) || JustPressed(keys, _prevKeys, Keys.Space) ||
            JustPressed(pad, _prevPad, Buttons.A))
        {
            _world.SelectDraftChoice(_draftIndex);
            return;
        }

        var (canvasX, canvasY) = View.WindowToCanvas(mouse.X, mouse.Y);
        var point = new Point((int)canvasX, (int)canvasY);
        var clicked = mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released;
        for (var i = 0; i < choiceCount; i++)
        {
            if (!GameOverlays.GetDraftCardRect(i).Contains(point)) continue;
            _draftIndex = i;
            if (clicked)
            {
                _world.SelectDraftChoice(i);
                return;
            }
        }
    }
}
