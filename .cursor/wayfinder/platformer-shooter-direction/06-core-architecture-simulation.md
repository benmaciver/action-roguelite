# 06: Core architecture and simulation model

**Type:** grilling
**Status:** resolved
**Blocked by:** [02: Movement feel, aiming model, and PC input](./02-movement-aiming-input.md), [05: Tech stack and language selection](./05-tech-stack-selection.md)

## Question

How will the custom game loop, fixed-timestep simulation, 2D platformer collision/physics (tilemap vs. arbitrary shapes, slopes, one-way platforms, swept vs. AABB), and entity architecture (ECS vs. composition/OOP) be structured in the chosen stack?

## Answer

- **Game loop and timestep:** Disable MonoGame `IsFixedTimeStep` and run a custom 60 Hz fixed-timestep accumulator with clamped delta time and render state interpolation.
- **Simulation separation:** Isolate a pure C# `SimulationWorld` (driven by input snapshots, with no `GraphicsDevice` dependency) from a read-only MonoGame renderer to support fast headless unit tests.
- **World geometry and collision:** Axis-aligned tile grid with solid tiles and one-way platforms (`Down + Jump` drop-through; projectiles pass through one-way platforms), resolved via axis-separated swept AABB for bodies and segment raycasts for fast projectiles.
- **Platformer feel helpers:** Include coyote time, jump buffering, wall-kick grace window, and upward corner correction in the movement solver.
- **Entity architecture:** Explicit typed pools and lists inside `SimulationWorld` using composition for shared traits (`Shield`, `Health`, velocity, hitbox), avoiding third-party ECS frameworks and deep inheritance trees.
- **Tick execution and RNG:** Execute each 60 Hz tick in an explicit phase order (`Input` -> `Hunter & Flow` -> `Weapons & Projectiles` -> `Enemies` -> `Damage` -> `Wave / Upgrade Draft` -> `Cleanup`) using one seeded RNG per `Run`.
