namespace Hunter.Sim;

/// <summary>
/// Headless reachability check that drives <see cref="HunterMovement"/> against a shared
/// <see cref="Collision"/> instance to prove a chunk or room can be traversed from its left anchor to its right anchor.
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
    readonly record struct SearchNode(HunterMovement Movement, HunterState Hunter);

    public static bool IsReachable(TileMap map, int anchorRow, int startCol = 1, int? targetCol = null)
    {
        var goalCol = targetCol ?? (map.Width - 2);
        var spawnX = (startCol + 0.5f) * T;
        var spawnY = anchorRow * (float)T;
        var goalX = (goalCol + 0.5f) * T;
        var goalMaxY = anchorRow * (float)T + 2f;
        var pitY = (map.Height + 1) * T;

        var collision = new Collision(map);
        var startMovement = new HunterMovement();
        var startHunter = new HunterState { X = spawnX, Y = spawnY, PrevX = spawnX, PrevY = spawnY };
        // Settle onto anchor floor
        for (var i = 0; i < 4; i++)
            startMovement.Step(startHunter, default, collision, 0, 0);

        if (!startHunter.Grounded)
            return false;

        var visited = new HashSet<StateKey>();
        var queue = new PriorityQueue<SearchNode, float>();
        var startNode = new SearchNode(startMovement, startHunter);

        visited.Add(KeyOf(startHunter));
        queue.Enqueue(startNode, Priority(startHunter, goalX));

        var expanded = 0;
        while (queue.Count > 0 && expanded < MaxVisitedStates)
        {
            var current = queue.Dequeue();
            expanded++;

            foreach (var action in Actions)
            {
                var nextMovement = current.Movement.Clone();
                var nextHunter = CloneHunter(current.Hunter);
                var hitPit = false;

                for (var t = 0; t < MacroTicks; t++)
                {
                    var jumpHeld = t == 0 ? action.JumpFirstTick : action.HoldJump;
                    nextMovement.Step(
                        nextHunter,
                        new InputSnapshot
                        {
                            MoveX = action.MoveX,
                            JumpHeld = jumpHeld,
                            Down = action.Down && t == 0,
                        },
                        collision,
                        doubleJumpHeightStacks: 0,
                        wallKickResetStacks: 0);

                    if (nextHunter.Y > pitY)
                    {
                        hitPit = true;
                        break;
                    }

                    if (nextHunter.X >= goalX && nextHunter.Grounded && nextHunter.Y <= goalMaxY)
                        return true;
                }

                if (hitPit) continue;

                var key = KeyOf(nextHunter);
                if (visited.Add(key))
                    queue.Enqueue(new SearchNode(nextMovement, nextHunter), Priority(nextHunter, goalX));
            }
        }

        return false;
    }

    static HunterState CloneHunter(HunterState h) => new()
    {
        X = h.X,
        Y = h.Y,
        PrevX = h.PrevX,
        PrevY = h.PrevY,
        VX = h.VX,
        VY = h.VY,
        Grounded = h.Grounded,
        CanDoubleJump = h.CanDoubleJump,
    };

    static StateKey KeyOf(HunterState h)
    {
        var col = (int)Math.Floor(h.X / T);
        var row = (int)Math.Floor((h.Y - 1f) / T);
        var vxDir = h.VX > 40 ? 1 : (h.VX < -40 ? -1 : 0);
        return new StateKey(col, row, h.Grounded, h.CanDoubleJump, vxDir);
    }

    static float Priority(HunterState h, float goalX) =>
        Math.Max(0f, goalX - h.X) / T;
}
