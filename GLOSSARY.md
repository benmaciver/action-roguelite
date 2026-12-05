# Kinetic Roguelite Platforming Shooter

Domain terms for a commercial PC 2D action-roguelite platforming shooter built on a thin rendering and input library.

## Language

**Run**:
A single endless survival attempt from spawn until **Health** reaches zero.
_Avoid_: Match, session, level

**Flow**:
A continuous 0%–100% momentum meter filled by movement speed, wall-kicks, and airtime that decays when stopping and boosts weapon damage and reload speed.
_Avoid_: Combo, momentum stack, overdrive, charge

**Wave**:
A discrete set of enemies spawned during a **Run** whose defeat triggers an **Upgrade Draft**.
_Avoid_: Stage, round, encounter

**Upgrade Draft**:
A paused 3-choice upgrade selection presented immediately after clearing a **Wave**.
_Avoid_: Shop, terminal, drop menu

**Shield**:
A regenerating protective buffer over **Health** that absorbs incoming damage after a brief hit-free delay.
_Avoid_: Armor, barrier

**Health**:
The permanent hit-point pool beneath **Shield** whose depletion ends the **Run**.
_Avoid_: HP, life, vitality

**Chunk**:
A 32×18-tile procedurally generated block of level, either an arena chunk or a traversal chunk. Three chunks stitched left to right form the room for one **Wave**.
_Avoid_: Tile, screen, segment
