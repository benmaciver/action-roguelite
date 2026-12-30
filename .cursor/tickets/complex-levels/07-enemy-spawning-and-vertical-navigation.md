# 07: Enemy spawning and vertical navigation in tall Levels

**Type:** grilling
**Status:** open
**Blocked by:** 01, 03

## Question

How should [`WaveDirector`](../../../src/Hunter.Sim/WaveDirector.cs) place enemies and how should **Walker**s, **Brute**s, **Drone**s, and **Turret**s navigate across the taller layouts from [Vertical topology and Chunk architecture](./01-vertical-topology-and-chunk-architecture.md) and the dynamic structures from [Complex Level structure catalog](./03-complex-structure-catalog.md)?

Resolve:
- Vertical spawn distribution rules relative to the **Hunter** (preventing unfair off-screen sniper spawns or overly distant ground enemies).
- Ground enemy (**Walker**, **Brute**) vertical behavior: tier-bound patrolling vs dropping down, climbing, and passive handling when standing on **Moving Platform**s or intact **Crumble Platform**s (**Launch Pad**s and hazards are **Hunter**-only per [Complex Level structure catalog](./03-complex-structure-catalog.md)).
- **Drone** pathfinding ([`DronePathfinder`](../../../src/Hunter.Sim/DronePathfinder.cs)) and **Turret** mounting rules around tall **Level**s and v1 structures (**Moving Platform**s, **Crumble Platform**s, **Spike Strip**s, **Pulse Beam**s).
- Safeguards so no enemy spawns or gets trapped in unreachable pockets.
