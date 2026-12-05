namespace Hunter.Sim;

/// <summary>
/// Headless reachability check that drives <see cref="SimulationWorld"/> with real movement rules
/// to prove a chunk or room can be traversed from its left anchor to its right anchor.
/// </summary>
public static class ChunkReachability
{
    const int T = Tuning.TileSize;
    const int MacroTicks = 8;
    const int MaxVisitedStates = 2500;

    readonly record struct MacroAction(int MoveX, bool JumpFirstTick, bool HoldJump, bool Down);

    static readonly MacroAction[] Actions =
    {
        new(1, false, false, false),  // run right
        new(1, true, true, false),    // jump + right
        new(-1, true, true, false),   // jump + left (wall-kick)
        new(-1, false, false, false), // run left
        new(0, true, true, false),    // jump straight up
        new(1, true, false, true),    // drop through one-way + right
    };

    readonly record struct StateKey(int Col, int Row, bool Grounded, bool CanDoubleJump, int VxDir);

    public static bool IsReachable(TileMap map, int anchorRow, int startCol = 1, int? targetCol = null)
    {
        var goalCol = targetCol ?? (map.Width - 2);
        var spawn = ((startCol + 0.5f) * T, anchorRow * (float)T);
        var goalX = (goalCol + 0.5f) * T;
        var goalMaxY = anchorRow * (float)T + 2f;

        var startWorld = new SimulationWorld(map, spawn);
        // Settle onto anchor floor
        for (var i = 0; i < 4; i++)
            startWorld.Tick(default);

        if (!startWorld.Hunter.Grounded)
            return false;

        var visited = new HashSet<StateKey>();
        var queue = new PriorityQueue<SimulationWorld, float>();

        visited.Add(KeyOf(startWorld));
        queue.Enqueue(startWorld, Priority(startWorld, goalX));

        var expanded = 0;
        while (queue.Count > 0 && expanded < MaxVisitedStates)
        {
            var current = queue.Dequeue();
            expanded++;

            foreach (var action in Actions)
            {
                var next = current.CloneForReachability();
                var hitPit = false;

                for (var t = 0; t < MacroTicks; t++)
                {
                    var jumpHeld = t == 0 ? action.JumpFirstTick : action.HoldJump;
                    next.Tick(new InputSnapshot
                    {
                        MoveX = action.MoveX,
                        JumpHeld = jumpHeld,
                        Down = action.Down && t == 0,
                    });

                    // Pit fall deals damage and teleports back to _safe; reject that path.
                    if (next.Hunter.Shield < Tuning.MaxShield || next.Hunter.Health < Tuning.MaxHealth)
                    {
                        hitPit = true;
                        break;
                    }

                    if (next.Hunter.X >= goalX && next.Hunter.Grounded && next.Hunter.Y <= goalMaxY)
                        return true;
                }

                if (hitPit) continue;

                var key = KeyOf(next);
                if (visited.Add(key))
                    queue.Enqueue(next, Priority(next, goalX));
            }
        }

        return false;
    }

    static StateKey KeyOf(SimulationWorld w)
    {
        var h = w.Hunter;
        var col = (int)Math.Floor(h.X / T);
        var row = (int)Math.Floor((h.Y - 1f) / T);
        var vxDir = h.VX > 40 ? 1 : (h.VX < -40 ? -1 : 0);
        return new StateKey(col, row, h.Grounded, h.CanDoubleJump, vxDir);
    }

    static float Priority(SimulationWorld w, float goalX) =>
        Math.Max(0f, goalX - w.Hunter.X) / T;
}
