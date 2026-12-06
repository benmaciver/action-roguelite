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
            _newRunConfirm = NewRunConfirmState.Closed;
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
        if (_newRunConfirm.IsOpen)
        {
            var moveSelection = JustPressed(keys, _prevKeys, Keys.Left) || JustPressed(keys, _prevKeys, Keys.A) ||
                                JustPressed(keys, _prevKeys, Keys.Right) || JustPressed(keys, _prevKeys, Keys.D);
            var activate = JustPressed(keys, _prevKeys, Keys.Enter) || JustPressed(keys, _prevKeys, Keys.Space);
            var cancel = JustPressed(keys, _prevKeys, Keys.Escape);

            var (next, action) = _newRunConfirm.HandleInput(moveSelection, activate, cancel);
            _newRunConfirm = next;
            if (action == NewRunConfirmAction.Confirmed)
                StartNewRun();
            return;
        }

        if (JustPressed(keys, _prevKeys, Keys.Up) || JustPressed(keys, _prevKeys, Keys.W))
            _settingsIndex = (_settingsIndex + SettingsRowCount - 1) % SettingsRowCount;
        if (JustPressed(keys, _prevKeys, Keys.Down) || JustPressed(keys, _prevKeys, Keys.S))
            _settingsIndex = (_settingsIndex + 1) % SettingsRowCount;

        var delta = 0;
        if (JustPressed(keys, _prevKeys, Keys.Left) || JustPressed(keys, _prevKeys, Keys.A)) delta = -1;
        if (JustPressed(keys, _prevKeys, Keys.Right) || JustPressed(keys, _prevKeys, Keys.D)) delta = 1;
        var toggle = delta != 0 || JustPressed(keys, _prevKeys, Keys.Enter) || JustPressed(keys, _prevKeys, Keys.Space);

        var changed = false;
        var displayChanged = false;
        switch (_settingsIndex)
        {
            case 0 when delta != 0:
                _settings.MasterVolume = Math.Clamp(_settings.MasterVolume + delta * VolumeStep, 0f, 1f);
                changed = true;
                break;
            case 1 when delta != 0:
                _settings.SfxVolume = Math.Clamp(_settings.SfxVolume + delta * VolumeStep, 0f, 1f);
                changed = true;
                break;
            case 2 when delta != 0:
                _settings.MusicVolume = Math.Clamp(_settings.MusicVolume + delta * VolumeStep, 0f, 1f);
                changed = true;
                break;
            case 3 when toggle:
                _settings.MusicEnabled = !_settings.MusicEnabled;
                changed = true;
                break;
            case 4 when toggle:
                _settings.WindowMode = _settings.WindowMode == WindowMode.Windowed
                    ? WindowMode.BorderlessFullscreen
                    : WindowMode.Windowed;
                changed = true;
                displayChanged = true;
                break;
            case 5 when toggle:
                _settings.VSync = !_settings.VSync;
                changed = true;
                displayChanged = true;
                break;
            case 6 when toggle:
                _settings.Difficulty = NewRunConfirmState.CycleDifficulty(_settings.Difficulty, delta != 0 ? delta : 1);
                changed = true;
                break;
            case 7 when JustPressed(keys, _prevKeys, Keys.Enter) || JustPressed(keys, _prevKeys, Keys.Space):
                (_newRunConfirm, _) = _newRunConfirm.HandleInput(moveSelection: false, activate: true, cancel: false);
                return;
        }

        if (!changed) return;
        ApplyAudioSettings();
        if (displayChanged) ApplyDisplaySettings(applyChanges: true);
        UserDataStore.SaveSettings(_settings);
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
