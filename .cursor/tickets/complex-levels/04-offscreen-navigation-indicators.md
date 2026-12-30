# 04: Off-screen navigation arrows for Portal and last enemies

**Type:** grilling
**Status:** resolved
**Blocked by:** None

## Question

How should HUD directional arrows guide the **Hunter** across larger vertical **Level**s?

Standing requirement: show an arrow pointing to the **Portal** when a **Wave** clears, and arrows pointing to each remaining enemy when 3 or fewer enemies remain.

Resolve:
- Exact trigger conditions (only when off-screen vs always visible; whether pending telegraphed spawns count toward the 3-enemy threshold).
- Screen-edge positioning, clamping margins, rotation, and behavior when multiple arrows overlap.
- Visual distinction between **Portal** arrows and enemy arrows (and whether enemy types or distance are indicated).
- Where pure projection math lives (`src/Hunter.Sim/`) vs rendering (`src/Hunter.Game/`).

## Answer

- **Trigger conditions**:
  - **Portal arrow**: Shown when `world.IsPortalOpen` is true and the **Portal** center `(PortalPosition.X, PortalPosition.Y - Tuning.PortalHeight / 2)` is outside the visible camera viewport.
  - **Last-enemies arrows**: Shown **only after all sub-waves have finished spawning** (`subWavesRemaining == 0 && PendingSpawns.Count == 0`, i.e. the final sub-wave has materialized with zero pending telegraphs) and `1 <= alive <= 3` enemies remain; each alive enemy whose vertical center `(enemy.X, enemy.Y - enemy.Height / 2)` is outside the visible camera viewport is tracked independently.
  - **Mutual exclusivity & modal suppression**: Because `SimulationWorld` only opens the **Portal** once `0` enemies remain, **Portal** and enemy arrows are strictly mutually exclusive. All navigation arrows are hidden whenever a modal overlay (`UpgradeDraft`, `RunOver`, or `Settings`) is open.
- **Off-screen-only visibility & Portal banner**:
  - Arrows display **only while the target's vertical center lies outside the visible `1920 × 1080` camera viewport** (disappearing as soon as the target comes on screen).
  - Replace the hardcoded `"EXIT PORTAL OPEN - HEAD RIGHT"` top-center banner in `GameOverlays` with direction-neutral `"EXIT PORTAL OPEN"` (since the **Portal** is no longer fixed to the right edge per [Vertical topology and Chunk architecture](./01-vertical-topology-and-chunk-architecture.md)).
- **Screen-edge projection, rotation & HUD safe-zone avoidance**:
  - Cast a ray from viewport center (`(960, 540)` on the `1920 × 1080` virtual canvas) toward each off-screen target's projected screen center (`Camera2D.WorldToScreen`) and intersect it against an inset screen perimeter (~`56px` edge margin).
  - Rotate each arrow continuously along the ray (`atan2(dy, dx)`) to point straight at its target.
  - **HUD avoidance**: When a ray's perimeter point falls inside the top-left HUD exclusion rect (Health/Shield/Flow bars using live modifier-scaled bar widths, Wave/Time readout, and Weapon slots) or the top-right settings hint rect, **step the arrow inward along the same ray** to the inner border of that HUD exclusion rect so the arrow stays on the true bearing without covering HUD bars or text.
- **Overlapping enemy arrows (post-projection UI merge)**:
  - Each off-screen enemy is tracked and projected independently first.
  - As a UI decluttering pass on the projected off-screen enemy arrows, merge any arrows whose clamped edge positions fall within ~`64px` (transitively across the up-to-3 enemies) into a single arrow projected along the ray to the **centroid** (average world center) of the clustered enemies.
  - Draw a crisp `"X2"` / `"X3"` count badge in `PixelFont` offset slightly **inward** (toward viewport center so it never clips off the canvas edge) only when a merged arrow represents `2+` enemies; single-enemy arrows and the **Portal** arrow carry no text label.
- **Visual distinction**:
  - **Portal arrow**: Slightly larger, gently pulsing **Portal** cyan chevron (`(70, 220, 255)` outer + `(210, 250, 255)` core, matching `DrawPortal`).
  - **Enemy arrows**: Uniform bright threat-red geometric chevrons (no enemy-type color-coding and no numeric distance readout) for instant peripheral recognition against any **Archetype** palette.
- **`Hunter.Sim` vs `Hunter.Game` split**:
  - Expose sub-wave spawn completion state (e.g. `AllSubWavesSpawned` / `SubWavesRemaining`) from `WaveDirector` through `SimulationWorld`.
  - Place all eligibility checks, off-screen culling, ray-to-perimeter clamping, HUD exclusion-rect stepping, and overlap clustering/merging in a pure, stateless, unit-testable projector in `src/Hunter.Sim/` (alongside `Camera2D` and `OverlayViewProjection`).
  - Keep `src/Hunter.Game/` (`GameOverlays`) strictly responsible for drawing the resulting screen-space chevron descriptors and count badges (and hiding them when a modal overlay is active).
