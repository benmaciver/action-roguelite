## Destination

Locked design decisions for complex **Level**s—covering expanded vertical scale (18–90 tiles tall at 96 tiles wide), **Level** variety and **Wave** progression, kinetic structures and simple hazards, off-screen navigation arrows, and directly affected simulation/rendering systems—ready to hand off to `/to-spec` and `/to-tickets`.

## Notes

- **Domain**: 2D kinetic action-roguelite platforming shooter (`src/Hunter.Sim/` pure simulation, `src/Hunter.Game/` MonoGame shell).
- **Vocabulary**: Follow [GLOSSARY.md](../../../GLOSSARY.md). Use **Level** (never `room`) for the playable space of one **Wave**. Update [GLOSSARY.md](../../../GLOSSARY.md) inline when new domain terms (archetypes, structure names) crystallize.
- **Skills**: Every `grilling` ticket uses `grilling` and `domain-modeling`. Every `prototype` ticket uses `prototype` (throwaway feel checks only).
- **Standing user requirements**:
  - Keep horizontal scale at ~96 tiles; vary vertical scale randomly from 18 to 90 tiles (1–5 rows of `32 × 18` **Chunk**s, unrelated to **Wave** number) with multi-story combat and varied spawn/**Portal** positions.
  - Show a HUD arrow pointing to the **Portal** when a **Wave** clears, and arrows pointing to each remaining enemy when 3 or fewer enemies remain.
  - Include three variety axes: macro **Level** archetypes, **Wave** progression across a **Run**, and light palette variations inside `GameRenderer`.
  - Keep moving platforms, launch/bounce pads, temporary/crumbling surfaces, and simple hazards in scope.

## Decisions so far

<!-- the index: one line per closed ticket, enough to judge relevance, then zoom the link for the detail the ticket holds -->

- [Vertical topology and Chunk architecture](./01-vertical-topology-and-chunk-architecture.md): `96 × 18–90` tile **Level**s on a random `3 × 1..5` grid of `32 × 18` **Chunk**s (independent of **Wave**), looped connectivity, 3-slot vertical seams between stacked **Chunk**s (defaulting to **Air Platform** hatches with some open holes; bottom-row floors exempt), Low/Mid/High horizontal doorways with optional walls, unconstrained solid-pad spawn/**Portal**, and static-solid-only pit respawn.
- [Level archetypes and Wave progression](./02-level-archetypes-and-wave-progression.md): 4 spatial-only internal **Archetype**s (`Crucible`, `Gauntlet`, `Bastion` at `1–5` rows; `Spire` at `2–5` rows), height rolled first excluding previous row count, **Archetype** chosen uniformly from height-eligible pool excluding previous (no shuffle-bag, no within-**Level** **Chunk** anti-repetition), 4-band **Wave** ramp (Wave 1 clean **Crucible** onboarding → Waves 2–3 full pool & core structures → Waves 4–6 crumbling/hazards & divider ramp → Wave 7+ ceiling), and combat-only **Difficulty**.
- [Complex Level structure catalog](./03-complex-structure-catalog.md): 5 v1 structures added to [GLOSSARY.md](../../../GLOSSARY.md) — one-way linear H/V **Moving Platform**s (kinetic H + upward-only V jump transfer), static-floor vertical & ~45° **Launch Pad**s (instant trigger, double-jump reset, cooldown-gated **Flow** burst), one-way commit-on-touch **Crumble Platform**s (auto-reforming), floor-only **Spike Strip**s (`15` flat dmg + recoil pop), and H/V **Pulse Beam**s (`20` flat dmg, 3-state cycle); **Hunter**-only triggers/hazards, standard `DamageHunter` pipeline, `GrenadeLauncher` one-way parity, and pit safe-ground exclusion for hazard/**Launch Pad** tiles.
- [Off-screen navigation arrows for Portal and last enemies](./04-offscreen-navigation-indicators.md): Off-screen-only HUD chevrons (hidden during modal overlays) — pulsing cyan **Portal** arrow on wave clear (updating banner to `"EXIT PORTAL OPEN"`) and uniform threat-red enemy arrows once all sub-waves finish spawning (`subWavesRemaining == 0 && PendingSpawns == 0`) with `1–3` alive; viewport-center ray onto `~56px` inset perimeter stepping inward around live top-left/top-right HUD rects, independent per-enemy tracking with `~64px` overlap merge into centroid arrow + inward `"X2"`/`"X3"` badge, pure projection in `src/Hunter.Sim/` and thin rendering in `GameOverlays`.
- [Vertical camera framing and sightline feel](./05-vertical-camera-feel-prototype.md): Two toggleable [`Camera2D`](../../../src/Hunter.Sim/Camera2D.cs) modes via a persisted `GameSettings`/`OverlaySettings` comfort toggle — default **Dynamic Drop-Bias** (asymmetric Y velocity lead `+280px` down / `-80px` up, `+30px` downward center bias, elliptical `120 × 110px` 360° aim look-ahead, faster `0.08s` fall smooth vs `0.16s` rise, no deadzone, 2D speed + **Flow** zoom `1.50 → 1.18`, flush `0`-tile edge clamping) and an opt-in **Reduced Camera Motion** mode preserving exact current baseline behavior (`prototype/vertical-camera-feel`).
- [Moving platform and kinetic structure feel](./06-moving-platform-and-structure-feel-prototype.md): Locked kinetic structure tuning via playable prototype — H **Moving Platform** `300 px/s` / V `110 px/s` (`0.6 s` pauses, `1.0` H + upward-only V jump inheritance, `6`-tick coyote/buffer), **Launch Pad** `11`-tile V / `12 × 7`-tile diagonal (`0.25 s` retrigger, `+12%` **Flow** on `2.5 s` cooldown), **Crumble Platform** `0.55 s` telegraph / `3.5 s` broken, **Spike Strip** `15` dmg + `520 px/s` pop, and **Pulse Beam** `1.8 s / 0.75 s / 1.0 s` cycle (`20` dmg).

## Not yet specified

- **Simulation architecture for dynamic Level structures**: How stateful structures (**Moving Platform**s, **Crumble Platform**s, **Launch Pad**s, **Spike Strip**s, **Pulse Beam**s) integrate with `TileMap`, `Collision`, `Projectiles`, and `SimulationWorld`—including whether an ADR is warranted—depends on [Moving platform and kinetic structure feel](./06-moving-platform-and-structure-feel-prototype.md) prototype findings.
- **Wave pacing and combat tuning in larger Levels**: Whether sub-wave cadence, enemy sight/fire ranges, or **Flow** decay need tuning for taller traversal spaces depends on finalized **Level** dimensions and vertical enemy navigation.
- **Spec handoff slicing**: Once design tickets resolve, decide whether `/to-spec` produces one consolidated spec or incremental vertical-slice specs, and how to sequence them with the separate `Room`-to-`Level` codebase rename.

## Out of scope

- **`Room`-to-`Level` codebase refactor**: Tracked as a separate implementation task outside this design map ([GLOSSARY.md](../../../GLOSSARY.md) is already updated).
- **New enemy types**: Only existing **Walker**, **Drone**, **Turret**, and **Brute** are in scope.
- **New Weapons or Modifiers**: Existing **Weapon** and **Modifier** catalogs remain unchanged.
- **Full art or audio biome overhauls**: Visual variety stays limited to light palette variations and clear geometric cues in `GameRenderer`.
- **Puzzle mechanics**: Switches, keys, locked gates, and puzzle triggers are ruled out.
