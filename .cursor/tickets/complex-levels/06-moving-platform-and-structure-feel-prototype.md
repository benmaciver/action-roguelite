# 06: Moving platform and kinetic structure feel

**Type:** prototype
**Status:** resolved
**Blocked by:** 03

## Question

How should moving platforms and the other v1 kinetic structures chosen in [Complex Level structure catalog](./03-complex-structure-catalog.md) feel under [`HunterMovement`](../../../src/Hunter.Sim/HunterMovement.cs) and [`Collision`](../../../src/Hunter.Sim/Collision.cs)?

Prototype and lock:
- Rider carry stability while standing, running, and firing on horizontal and vertical one-way **Moving Platform**s (including endpoint pauses).
- Kinetic jump momentum inheritance (horizontal transfer + upward-only vertical boost, downward velocity clamped to `0`).
- Drop-through (`Down + Jump`), coyote time, and jump buffering on **Moving Platform**s and **Crumble Platform**s.
- Feel and exact tuning values for **Launch Pad** impulses (vertical ~`10–12` tile reach, ~45° diagonal ~`10–14 × 6–8` reach, **Flow** burst/cooldown), **Crumble Platform** telegraph/reform durations, **Spike Strip** upward recoil pop, and **Pulse Beam** cycle timing.

## Answer

Validated via playable mobile/desktop prototype (`src/Hunter.Sim/KineticStructures.prototype.html`, also on `prototype/kinetic-structure-feel`) with `hPlatSpeed` tuned up to `300 px/s`:

- **Moving Platform**:
  - **Rider carry & feel**: Carry displacement (`dx`, `dy`) applied before jump/gravity keeps the **Hunter** grounded across horizontal and vertical motion and endpoint pauses (`0` carry drops). `CoyoteTicks = 6`, `JumpBufferTicks = 6`, and `Down + Jump` drop-through (`DropThroughTicks = 10`, `DropThroughKick = 100`) match **Air Platform** feel.
  - **Speeds & pauses**: Horizontal `300 px/s` with `0.6 s` endpoint pause; vertical `110 px/s` with `0.6 s` endpoint pause.
  - **Jump momentum inheritance**: Full horizontal velocity transfer (`inheritX = 1.0`, preserved above `RunSpeed` by `AirDrag`) and upward-only vertical transfer (`inheritY = 1.0`, downward platform `vy` clamped to `0`).
- **Launch Pad**:
  - **Impulses**: Vertical pad reaches `11` tiles (`vy = -sqrt(2 * Gravity * 11 * TileSize)`); ~45° diagonal pad reaches `12 × 7` tiles (`vy = -sqrt(2 * Gravity * 7 * TileSize)`, `vx` matched to flight time).
  - **Cooldowns & Flow**: `0.25 s` per-pad re-trigger cooldown; `+12%` (`0.12`) **Flow** burst gated by a `2.5 s` per-pad anti-farm cooldown.
- **Crumble Platform**:
  - **Timing**: `0.55 s` commit-on-touch telegraph → breaks (non-solid) → `3.5 s` broken → automatically reforms.
- **Spike Strip & Pulse Beam**:
  - **Spike Strip**: `15` flat damage + `520 px/s` upward recoil pop.
  - **Pulse Beam**: `1.8 s` Dormant → `0.75 s` Telegraph → `1.0 s` Active, `20` flat damage.
