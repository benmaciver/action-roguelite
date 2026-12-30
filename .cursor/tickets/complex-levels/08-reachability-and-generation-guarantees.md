# 08: Reachability and generation validation guarantees

**Type:** grilling
**Status:** open
**Blocked by:** 01, 02, 03

## Question

How should deterministic **Level** generation and [`ChunkReachability`](../../../src/Hunter.Sim/ChunkReachability.cs) guarantee traversability once vertical layouts from [Vertical topology and Chunk architecture](./01-vertical-topology-and-chunk-architecture.md), macro variety from [Level archetypes and Wave progression](./02-level-archetypes-and-wave-progression.md), and dynamic structures from [Complex Level structure catalog](./03-complex-structure-catalog.md) exist?

Resolve:
- Scope of validation: per-**Chunk**, cross-seam whole-**Level**, spawn-to-**Portal**, and combat-zone return paths (no soft-lock pits).
- How reachability accounts for moving platforms, launch pads, crumbling surfaces, and hazards (static-path fallback vs time-aware or graph-based validation).
- Retry limits, fallback behavior, and generation-time budget so **Level** transitions stay instant and seeded determinism holds.
