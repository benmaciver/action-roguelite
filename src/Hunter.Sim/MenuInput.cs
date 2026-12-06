namespace Hunter.Sim;

/// <summary>Raw held state of menu-relevant inputs (keyboard and gamepad combined).</summary>
public readonly record struct MenuRawInput(
    bool ToggleSettings,
    bool Up,
    bool Down,
    bool Left,
    bool Right,
    bool Activate,
    bool Cancel);

/// <summary>Edge-triggered menu commands for a single frame.</summary>
public readonly record struct MenuCommands(
    bool ToggleSettings,
    bool Up,
    bool Down,
    int Delta,
    bool Activate,
    bool Cancel);

/// <summary>Resolves edge-triggered menu commands from current and previous raw menu input states.</summary>
public static class MenuInput
{
    public static MenuCommands Resolve(MenuRawInput current, MenuRawInput previous)
    {
        static bool JustPressed(bool cur, bool prev) => cur && !prev;

        var left = JustPressed(current.Left, previous.Left);
        var right = JustPressed(current.Right, previous.Right);
        var delta = (left ? -1 : 0) + (right ? 1 : 0);

        return new MenuCommands(
            ToggleSettings: JustPressed(current.ToggleSettings, previous.ToggleSettings),
            Up: JustPressed(current.Up, previous.Up),
            Down: JustPressed(current.Down, previous.Down),
            Delta: delta,
            Activate: JustPressed(current.Activate, previous.Activate),
            Cancel: JustPressed(current.Cancel, previous.Cancel));
    }
}
