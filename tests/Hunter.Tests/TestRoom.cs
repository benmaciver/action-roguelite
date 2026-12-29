using Hunter.Sim;

namespace Hunter.Tests;

/// <summary>Helpers to build a world from an ASCII room and drive it with scripted input.</summary>
internal static class TestRoom
{
    // '#' solid, '=' one-way platform, '.' empty, '@' hunter spawn (feet at bottom of that tile, centered)
    public static SimulationWorld Build(params string[] rows)
    {
        var map = TileMap.Parse(rows, out var spawn);
        return new SimulationWorld(map, spawn);
    }

    public static void Run(this SimulationWorld w, int ticks, InputSnapshot input)
    {
        for (var i = 0; i < ticks; i++) w.Tick(input);
    }

    public static int FindNonHealthDraftChoiceIndex(IReadOnlyList<ModifierKind> choices) =>
        choices
            .Select((choice, index) => (choice, index))
            .First(entry => entry.choice != ModifierKind.HealthRestoreOnWaveClear && entry.choice != ModifierKind.HealthCapacity)
            .index;

    public static readonly InputSnapshot Idle = default;
    public static readonly InputSnapshot Right = new() { MoveX = 1 };
    public static readonly InputSnapshot Left = new() { MoveX = -1 };
    public static readonly InputSnapshot Jump = new() { JumpHeld = true };
}
