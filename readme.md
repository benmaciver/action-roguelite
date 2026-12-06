# GameFromScratch

A commercial solo PC 2D action-roguelite platforming shooter built from scratch on a thin rendering and input library (C# / .NET 8 / MonoGame `DesktopGL`), with custom simulation, physics, and collision—no full game engines.

## Intent

The first milestone is a playable vertical slice targeting Windows and Linux/Steam Deck to validate the core gameplay hook before full-game content production:

- **Kinetic movement & Flow:** Fast ground/air movement, wall-kicks, double jumps, and 360° aiming feed a 0%–100% **Flow** meter that increases weapon damage and reload speed.
- **Endless Run loop:** Each **Wave** takes place in a procedurally stitched 3-**Chunk** room, followed by a paused 3-choice **Upgrade Draft** and an exit portal until **Health** reaches zero.

## Current Contents

- [RUNBOOK.md](RUNBOOK.md): Quick-start guide for building, testing, publishing, and playing the game (controls & prerequisites).
- `GLOSSARY.md`: Shared domain terminology (**Run**, **Flow**, **Wave**, **Upgrade Draft**, **Shield**, **Health**, **Chunk**).
- `.cursor/`: Project direction decisions and vertical slice specification.
