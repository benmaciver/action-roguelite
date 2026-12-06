# 10: Vertical slice content scope

**Type:** grilling
**Status:** resolved
**Blocked by:** [07: Procedural run structure for the vertical slice](./07-procedural-run-structure.md), [08: Combat feel and juice](./08-combat-feel-juice.md)

## Question

What is the exact vertical slice content roster—starting weapon, enemy types, **Upgrade Draft** modifier pool, tile-chunk count, and room bounds—to hand off for implementation?

## Answer

- **Starting weapon:** Rapid-fire pulse rifle: fast projectiles, medium damage, small recoil. Fixed for every **Run**.
- **Enemy roster (4):** **Walker** (ground melee chaser), **Drone** (flying, slow telegraphed shots), **Turret** (static on wall or ceiling, aimed telegraphed shots), **Brute** (heavy, resists knockback, slow). Spawn weights scale with survival time (ticket 07).
- **Upgrade Draft pool (12 stackable modifiers, 4 groups of 3):**
  - Weapon: damage +, fire rate +, projectile speed +.
  - **Flow**: gain rate +, decay −, max-**Flow** bonus effect +.
  - Survival: **Shield** recharge +, **Shield** capacity +, **Health** restore on **Wave** clear.
  - Air recoil: recoil strength +, wall-kick reset window +, double-jump height +.
- **Chunk kinds:** Two kinds, each 32×18 tiles (one 1920×1080 screen at 60 px tiles).
  - **Arena chunk:** wide open fight space: tiered floors, floating platforms, cover blocks, many enemy spawn points.
  - **Traversal chunk:** movement puzzle: wall-kick shafts, pits, one-way platform chains, few spawn points (mostly **Turrets** and **Drones**).
- **Chunk source: procedural, not hand-authored.** Parameterized recipes per chunk kind place tiles from seeded random values, tuned to the jump, double-jump, and wall-kick reach from ticket 02.
- **Playability guarantee:** The generator first places a path from the left anchor to the right anchor using only reachable moves. A headless check in `SimulationWorld` confirms the path. A failed chunk is regenerated with the next seed value.
- **Anchors:** Every chunk has left and right entry/exit anchors at the same floor height, so any chunk can follow any other.
- **Room bounds:** One **Wave** room is 3 chunks stitched horizontally (96×18 tiles). The camera scrolls horizontally only. The exit portal is at the right end of the last chunk. Every room has at least one arena chunk; the other two chunks mix arena and traversal; adjacent arena chunks never use the same recipe variant.
- **Seed:** One **Run** seed drives chunk order, chunk generation, and spawn placement. The same seed gives the same **Run**. The seed shows on the **Run** end screen (ticket 07).
