# 07: Procedural run structure for the vertical slice

**Type:** grilling
**Status:** resolved
**Blocked by:** [01: Distinctive core hook and player fantasy](./01-distinctive-core-hook.md), [02: Movement feel, aiming model, and PC input](./02-movement-aiming-input.md)

## Question

How will procedural level generation (room-template stitching vs. cellular automata vs. grid chunks) and roguelite run progression (upgrades, enemy pacing, win/loss state) work within the first playable vertical slice?

## Answer

- **Arena generation:** Generate one bounded multi-screen room per **Wave** from the **Run** seed by stitching procedurally generated tile chunks (wall-kick shafts, one-way platforms, jump gaps; see [10](./10-vertical-slice-scope.md)), avoiding continuous mid-combat generation while keeping traversal spacing and safe-ground pit recovery reliable.
- **Wave pacing and scaling:** Spawn enemies in telegraphed sub-waves around the hunter, with spawn rate and enemy tier weights scaling continuously with elapsed survival time.
- **Room transition and Flow:** Clearing a **Wave** triggers the paused 3-choice **Upgrade Draft**, then opens an exit portal to the next chunk-stitched room; **Flow** freezes during the **Upgrade Draft** and transition and resumes decay when the hunter moves in the new room.
- **Upgrade Draft pool:** Draw 3 non-duplicate, stackable modifiers per **Upgrade Draft** from one shared pool covering weapon stats, **Flow** rates, **Shield** recharge, and air recoil.
- **Run start and end:** Start every **Run** with one fixed primary weapon and zero upgrades; end the **Run** only when **Health** reaches zero, showing survival time, cleared **Wave** count, and seed with instant restart.
