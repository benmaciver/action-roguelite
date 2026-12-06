using Hunter.Sim;
using Xunit;

namespace Hunter.Tests;

public sealed class NewRunConfirmTests
{
    [Fact]
    public void Activating_when_closed_opens_prompt_with_cancel_focused_by_default()
    {
        var state = NewRunConfirmState.Closed;

        var (next, action) = state.HandleInput(moveSelection: false, activate: true, cancel: false);

        Assert.True(next.IsOpen);
        Assert.False(next.IsConfirmSelected);
        Assert.Equal(NewRunConfirmAction.Opened, action);
    }

    [Fact]
    public void Moving_selection_toggles_between_cancel_and_confirm()
    {
        var openCancel = new NewRunConfirmState(IsOpen: true, IsConfirmSelected: false);

        var (openConfirm, action1) = openCancel.HandleInput(moveSelection: true, activate: false, cancel: false);
        Assert.True(openConfirm.IsOpen);
        Assert.True(openConfirm.IsConfirmSelected);
        Assert.Equal(NewRunConfirmAction.SelectionChanged, action1);

        var (backToCancel, action2) = openConfirm.HandleInput(moveSelection: true, activate: false, cancel: false);
        Assert.True(backToCancel.IsOpen);
        Assert.False(backToCancel.IsConfirmSelected);
        Assert.Equal(NewRunConfirmAction.SelectionChanged, action2);
    }

    [Fact]
    public void Activating_on_cancel_closes_prompt_and_returns_canceled()
    {
        var openCancel = new NewRunConfirmState(IsOpen: true, IsConfirmSelected: false);

        var (next, action) = openCancel.HandleInput(moveSelection: false, activate: true, cancel: false);

        Assert.False(next.IsOpen);
        Assert.False(next.IsConfirmSelected);
        Assert.Equal(NewRunConfirmAction.Canceled, action);
    }

    [Fact]
    public void Activating_on_confirm_closes_prompt_and_returns_confirmed()
    {
        var openConfirm = new NewRunConfirmState(IsOpen: true, IsConfirmSelected: true);

        var (next, action) = openConfirm.HandleInput(moveSelection: false, activate: true, cancel: false);

        Assert.False(next.IsOpen);
        Assert.False(next.IsConfirmSelected);
        Assert.Equal(NewRunConfirmAction.Confirmed, action);
    }

    [Fact]
    public void Explicit_cancel_closes_prompt_even_when_confirm_is_focused()
    {
        var openConfirm = new NewRunConfirmState(IsOpen: true, IsConfirmSelected: true);

        var (next, action) = openConfirm.HandleInput(moveSelection: false, activate: false, cancel: true);

        Assert.False(next.IsOpen);
        Assert.False(next.IsConfirmSelected);
        Assert.Equal(NewRunConfirmAction.Canceled, action);
    }

    [Theory]
    [InlineData(Difficulty.Normal, 1, Difficulty.Hard)]
    [InlineData(Difficulty.Hard, 1, Difficulty.Brutal)]
    [InlineData(Difficulty.Brutal, 1, Difficulty.Normal)]
    [InlineData(Difficulty.Normal, -1, Difficulty.Brutal)]
    [InlineData(Difficulty.Brutal, -1, Difficulty.Hard)]
    [InlineData(Difficulty.Hard, -1, Difficulty.Normal)]
    [InlineData((Difficulty)99, 1, Difficulty.Hard)]
    public void CycleDifficulty_wraps_across_presets(Difficulty current, int delta, Difficulty expected)
    {
        Assert.Equal(expected, NewRunConfirmState.CycleDifficulty(current, delta));
    }
}
