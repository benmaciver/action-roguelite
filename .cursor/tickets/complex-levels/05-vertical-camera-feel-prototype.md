# 05: Vertical camera framing and sightline feel

**Type:** prototype
**Status:** resolved
**Blocked by:** 01

## Question

How should [`Camera2D`](../../../src/Hunter.Sim/Camera2D.cs) behave inside the taller **Level** geometry decided in [Vertical topology and Chunk architecture](./01-vertical-topology-and-chunk-architecture.md) so vertical climbing, dropping, and 360-degree aiming feel readable and responsive?

Prototype and lock:
- Vertical velocity look-ahead and downward drop bias so the **Hunter** sees landings and hazards below.
- Vertical aim look-ahead limits paired with horizontal look-ahead.
- Vertical smoothing time, deadzone (if any), and zoom range across tall spaces.
- World-edge clamping behavior at the top and bottom of tall **Level**s.

## Answer

[`Camera2D`](../../../src/Hunter.Sim/Camera2D.cs) supports **two toggleable camera modes** switched via a persisted accessibility toggle in [`GameSettings`](../../../src/Hunter.Sim/UserDataStore.cs) and [`OverlaySettings`](../../../src/Hunter.Sim/OverlaySettings.cs) (live-applied via `ApplyCamera`, with zero impact on simulation determinism):

- **Default mode — Dynamic Drop-Bias (Preset B)**:
  - **Vertical velocity look-ahead & bias**: Anchored to **Hunter** center (`hunterY - Tuning.HunterHeight / 2`) with a `+30 px` downward static bias. Asymmetric vertical velocity lead: downward `0.28 s` up to `+280 px` when falling (`hunterVY > 0`), and lighter upward `0.08 s` up to `-80 px` when rising (`hunterVY < 0`). Horizontal velocity look-ahead stays unchanged (`0.22 s`, max `±180 px`).
  - **360° aim look-ahead**: Horizontal max `120 px`, vertical max `110 px` over `AimNormalizeRange = 400 px`, constrained by an **elliptical radial clamp** (`(aimLeadX / 120)² + (aimLeadY / 110)² <= 1`) so diagonal aiming does not overshoot viewport corners.
  - **Smoothing, deadzone, and zoom range**: No vertical deadzone. Asymmetric vertical smoothing: faster `0.08 s` downward (when target Y is below current camera Y or `hunterVY > 250 px/s`) and `0.16 s` rising/idle (matching horizontal `0.16 s`). Dynamic zoom widens to `BaseZoom = 1.50` → `MinZoom = 1.18` (`ZoomSmoothTime = 0.30 s`, scaled by the user `CameraZoom` setting in `[0.75, 1.25]`), driven by `max(Flow, horizSpeedFactor, vertSpeedFactor)` where `vertSpeedFactor = clamp(|hunterVY| / (MaxFallSpeed * 0.72), 0, 1)`.
  - **World-edge clamping**: Flush hard clamp (`0`-tile overscan margin) at both top (`y = 0`) and bottom (`y = worldHeight`), zeroing `_velY` on clamp contact (and centering at `worldHeight / 2` when the viewport height exceeds world height).
- **Anti-motion-sickness toggle — Reduced Camera Motion (Exact Preset A / Baseline, off by default)**:
  - Preserves exact current [`Camera2D`](../../../src/Hunter.Sim/Camera2D.cs) behavior: zero vertical velocity look-ahead, zero vertical aim look-ahead, feet-anchored vertical follow (`+40 px` below **Hunter** center), symmetric `0.16 s` smoothing, horizontal-only speed + **Flow** zoom (`1.50 → 1.29`, `0.35 s` smooth time), and flush `0`-tile world-edge clamping. Players who want more vertical sightline in this mode can use the existing `Camera Zoom` slider (`0.75–1.25`).

**Related assets**:
- Playable prototype captured as primary source on throwaway branch `prototype/vertical-camera-feel` (commit `38ded44`, `src/Hunter.Sim/Camera2D.prototype.html`, never merged to `main`).

