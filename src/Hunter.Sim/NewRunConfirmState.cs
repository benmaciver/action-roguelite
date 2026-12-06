namespace Hunter.Sim;

/// <summary>Outcome produced by a settings new-run confirmation input step.</summary>
public enum NewRunConfirmAction
{
    None,
    Opened,
    SelectionChanged,
    Canceled,
    Confirmed,
}

/// <summary>Pure state machine for the Start New Run inline confirmation prompt.</summary>
public readonly record struct NewRunConfirmState(bool IsOpen, bool IsConfirmSelected)
{
    public static NewRunConfirmState Closed => new(false, false);

    public (NewRunConfirmState Next, NewRunConfirmAction Action) HandleInput(bool moveSelection, bool activate, bool cancel)
    {
        if (!IsOpen)
        {
            return activate
                ? (new NewRunConfirmState(true, false), NewRunConfirmAction.Opened)
                : (this, NewRunConfirmAction.None);
        }

        if (cancel)
            return (Closed, NewRunConfirmAction.Canceled);

        var next = moveSelection ? this with { IsConfirmSelected = !IsConfirmSelected } : this;
        if (activate)
        {
            var action = next.IsConfirmSelected ? NewRunConfirmAction.Confirmed : NewRunConfirmAction.Canceled;
            return (Closed, action);
        }

        return moveSelection
            ? (next, NewRunConfirmAction.SelectionChanged)
            : (this, NewRunConfirmAction.None);
    }

    public static Difficulty CycleDifficulty(Difficulty current, int delta)
    {
        const int count = 3;
        var normalized = Enum.IsDefined(current) ? (int)current : 0;
        var next = ((normalized + delta) % count + count) % count;
        return (Difficulty)next;
    }
}
