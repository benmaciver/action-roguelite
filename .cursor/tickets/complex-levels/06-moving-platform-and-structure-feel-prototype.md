# 06: Moving platform and kinetic structure feel

**Type:** prototype
**Status:** claimed
**Blocked by:** 03

## Question

How should moving platforms and the other v1 kinetic structures chosen in [Complex Level structure catalog](./03-complex-structure-catalog.md) feel under [`HunterMovement`](../../../src/Hunter.Sim/HunterMovement.cs) and [`Collision`](../../../src/Hunter.Sim/Collision.cs)?

Prototype and lock:
- Rider carry stability while standing, running, and firing on horizontal and vertical one-way **Moving Platform**s (including endpoint pauses).
- Kinetic jump momentum inheritance (horizontal transfer + upward-only vertical boost, downward velocity clamped to `0`).
- Drop-through (`Down + Jump`), coyote time, and jump buffering on **Moving Platform**s and **Crumble Platform**s.
- Feel and exact tuning values for **Launch Pad** impulses (vertical ~`10–12` tile reach, ~45° diagonal ~`10–14 × 6–8` reach, **Flow** burst/cooldown), **Crumble Platform** telegraph/reform durations, **Spike Strip** upward recoil pop, and **Pulse Beam** cycle timing.
