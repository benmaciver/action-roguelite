# 03: Complex Level structure catalog

**Type:** grilling
**Status:** resolved
**Blocked by:** None

## Question

Which specific kinetic movement structures and simple hazards belong in v1, what are their canonical domain names in [GLOSSARY.md](../../../GLOSSARY.md), and what behavior rules govern each?

Resolve across the four in-scope categories:
- Moving platforms (path types such as horizontal/vertical/loop, solid vs **Air Platform** one-way behavior, rider carry and jump momentum rules, enemy interaction).
- Launch or bounce pads (directional vs upward-only, **Flow** interaction, trigger/cooldown rules).
- Temporary or crumbling surfaces (trigger condition, telegraph duration, break and respawn timing).
- Simple environmental hazards (e.g. spikes, timed beams: telegraphing, damage, **Shield**/invulnerability interaction, enemy interaction).
- Final v1 cut: which structures ship in v1 and which stay deferred.

## Answer

- **Final v1 cut and canonical domain names** (`5` structures shipped in v1, added to [GLOSSARY.md](../../../GLOSSARY.md)):
  1. **Moving Platform** (`_Avoid_: Elevator, slider, hover platform, shuttle`)
  2. **Launch Pad** (`_Avoid_: Bounce pad, spring, jump pad, booster`)
  3. **Crumble Platform** (`_Avoid_: Breakable tile, fragile ledge, temporary surface, phase platform`)
  4. **Spike Strip** (`_Avoid_: Spikes, thorns, floor trap`)
  5. **Pulse Beam** (`_Avoid_: Laser, beam trap, emitter, timed beam`)
  - **Deferred**: solid moving blocks, diagonal/loop moving tracks, wall/ceiling spikes, conveyor belts, swinging hazards, destructible/shoot-to-break walls, teleporters.
- **Moving Platform**:
  - **Collision & projectiles**: One-way surface matching **Air Platform** rules (jump up through from below, `Down + Jump` drop-through, `GrenadeLauncher` collides/detonates, all other player and enemy projectiles pass through; zero crushing/pinning).
  - **Motion paths**: Straight horizontal or vertical linear shuttles with brief endpoint pauses, running continuously on deterministic periodic loops from **Level** start strictly through clear space (never overlapping `Tile.Solid`).
  - **Jump momentum inheritance**: Kinetic transfer on jump—adds horizontal platform velocity (naturally preserved above `RunSpeed` by low `AirDrag`) and adds **upward-only** vertical velocity (downward platform velocity clamped to `0` so descending platforms never dampen jumps). Carry stability, coyote time, and jump buffering are prototyped in [Moving platform and kinetic structure feel](./06-moving-platform-and-structure-feel-prototype.md).
  - **Enemy interaction**: Ground enemies (**Walker**, **Brute**) may passively stand/ride if they land on one without intentionally pathing onto them.
- **Launch Pad**:
  - **Mounting & directions**: Mounted on static `Tile.Solid` floors only (never on **Moving Platform**s, **Crumble Platform**s, or **Air Platform**s). Supports straight-up vertical pads (target ~`10–12` tiles base vertical reach, spanning a full `18`-tile **Chunk** height with restored double jump) and fixed ~45° angled diagonal pads (target ~`10–14` tiles horizontal × `6–8` tiles vertical). Exact impulses tuned in [Moving platform and kinetic structure feel](./06-moving-platform-and-structure-feel-prototype.md).
  - **Trigger, air reset & cooldown**: Instant automatic trigger on contact (landing or running over) with a short ~`0.25s` per-pad re-trigger cooldown to prevent double-firing. Sets/replaces `VY` to the launch impulse (so falling onto a pad still hits full height), restores `CanDoubleJump`, and preserves full air control.
  - **Flow interaction**: Grants a small instant **Flow** burst (~`+10–15%`, analogous to wall-kick) gated by a ~`2–3s` per-pad anti-farm cooldown so bouncing in place cannot farm `100%` **Flow**.
  - **Enemy interaction**: **Hunter**-only (enemies ignore).
- **Crumble Platform**:
  - **Collision & trigger**: One-way while intact (matching **Air Platform** traversal and `GrenadeLauncher`-only projectile parity; upward jump pass-through never triggers). Triggered **only** when the **Hunter** lands/stands on top; **commits on touch** (jumping off early does not reset the countdown).
  - **Timing & reform**: Ballpark targets of ~`0.55s` telegraph → breaks (non-solid) → ~`3.5s` broken → automatically reforms so long **Wave**s never soft-lock looped routes (exact durations tuned in [Moving platform and kinetic structure feel](./06-moving-platform-and-structure-feel-prototype.md)).
  - **Enemy interaction**: Ground enemies can passively stand on intact **Crumble Platform**s without triggering them and fall through once broken by the **Hunter**.
- **Simple environmental hazards (shared rules)**:
  - **Damage, Shield, Flow & i-frames**: Uses the standard `DamageHunter` pipeline (**Shield** absorbs first, applies standard `30%` `FlowHitLoss`, respects and grants standard `1.0s` / `60`-tick invulnerability frames, no teleport). Flat damage values (no **Wave** or **Difficulty** scaling).
  - **Enemy interaction**: **Hunter**-only (hazards do not damage enemies, preventing unintended off-screen enemy suicides in tall `96 × 90` **Level**s).
  - **Spike Strip**: Always-on surface hazard mounted on static `Tile.Solid` floors only (no wall/ceiling spikes in v1); flat `15` damage + light upward recoil pop (~half a jump, keeping full air control).
  - **Pulse Beam**: Emitted horizontally or vertically from a `Tile.Solid` anchor block across open space until hitting opposing `Tile.Solid` (passes cleanly through **Air Platform**s, **Moving Platform**s, and **Crumble Platform**s); 3-state cycle **Dormant (~`1.8s`) → Telegraph (~`0.75s`) → Active (~`1.0s`)** with staggered phase offsets allowed across beams in a **Chunk**; flat `20` damage, no knockback.
- **Pit safe-ground exclusion**: Extending [Vertical topology and Chunk architecture](./01-vertical-topology-and-chunk-architecture.md)'s static-solid-only respawn rule, `UpdateSafeGroundOrPitRespawn` must also exclude any static `Tile.Solid` tile occupied by a **Spike Strip**, **Launch Pad**, or **Pulse Beam** emitter/path so pit respawns never drop the **Hunter** onto a hazard or launch pad.

**Related assets**:
- Added **Moving Platform**, **Launch Pad**, **Crumble Platform**, **Spike Strip**, and **Pulse Beam** to [GLOSSARY.md](../../../GLOSSARY.md).
