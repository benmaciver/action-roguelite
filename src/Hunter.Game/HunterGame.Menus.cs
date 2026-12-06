using Hunter.Sim;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Hunter.Game;

public sealed partial class HunterGame
{
    void HandleMenus(KeyboardState keys, MouseState mouse, GamePadState pad)
    {
        if (JustPressed(keys, _prevKeys, Keys.Tab) || JustPressed(keys, _prevKeys, Keys.F1))
        {
            _showSettings = !_showSettings;
            _settingsMenu = _settingsMenu with { NewRunConfirm = NewRunConfirmState.Closed };
        }

        if (_showSettings)
        {
            HandleSettingsInput(keys);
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

    void HandleSettingsInput(KeyboardState keys)
    {
        var up = JustPressed(keys, _prevKeys, Keys.Up) || JustPressed(keys, _prevKeys, Keys.W);
        var down = JustPressed(keys, _prevKeys, Keys.Down) || JustPressed(keys, _prevKeys, Keys.S);
        var delta = 0;
        if (JustPressed(keys, _prevKeys, Keys.Left) || JustPressed(keys, _prevKeys, Keys.A)) delta = -1;
        if (JustPressed(keys, _prevKeys, Keys.Right) || JustPressed(keys, _prevKeys, Keys.D)) delta = 1;
        var activate = JustPressed(keys, _prevKeys, Keys.Enter) || JustPressed(keys, _prevKeys, Keys.Space);
        var cancel = JustPressed(keys, _prevKeys, Keys.Escape);

        var (next, effects) = _settingsMenu.HandleInput(_settings, up, down, delta, activate, cancel);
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
