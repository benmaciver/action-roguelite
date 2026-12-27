# Stateful simulation subsystems coordinated by SimulationWorld

`SimulationWorld` grew into 7 partial files (1,349 lines) sharing private mutable fields, letting movement, physics, combat, **Wave** spawning, and **Run** progression couple directly to one another's internal state. We split it into six stateful OOP subsystems matching the existing `WaveDirector` pattern—`HunterMovement`, `Collision`, `Weapons`, `Projectiles`, `Enemies`, and `RunProgression`—coordinated by a thin `SimulationWorld` whose public API stays unchanged.

To enforce boundaries without introducing framework overhead, we apply three structural rules:

- **No sibling references.** Subsystems never hold references to one another. `SimulationWorld` passes shared inputs (such as the room `TileMap`, **Hunter** state, **Air Platform** geometry, **Flow**, or active **Modifier** counts) explicitly as method arguments.
- **Explicit result values instead of callbacks.** When a subsystem triggers an effect owned elsewhere (such as a **Walker**, **Drone**, **Turret**, or **Brute** damaging the **Hunter**, a projectile eliminating an enemy, or a **Weapon** firing), it returns an explicit result value or list instead of invoking `Action` callbacks or raising events directly.
- **Centralized event emission and reachability cloning.** `SimulationWorld` retains all eight public events (`HunterHit`, `RunEnded`, `EnemyHit`, `EnemyKilled`, `WaveCleared`, `DraftOpened`, `RoomTransitioned`, `ShotFired`) and raises them from subsystem results. `CloneForReachability()` delegates cloning of movement and **Health**/**Shield** state to `internal Clone()` methods on `HunterMovement` and `RunProgression` so **Chunk** reachability checks stay fast without exposing private fields.

## Considered Options

- **Stateless ECS-style systems.** Separating all data into external component stores and pure systems would remove hidden mutable state, but it diverges sharply from `WaveDirector` and the rest of `Hunter.Sim`, requires rewriting `Hunter.Game` consumers and tests, and adds architectural complexity unwarranted for this simulation's scale.
- **Keeping partial classes.** Splitting `SimulationWorld` across partial files keeps navigation tidy, but every file still shares the same private fields. Boundaries remain purely conventional, cross-subsystem coupling stays effortless, and no responsibility can be unit-tested without constructing a full `SimulationWorld`.

## Consequences

- Cross-subsystem effects now incur small coordinator boilerplate in `SimulationWorld` (passing inputs, defining result types, and handling return values). The payoff is a single, explicit tick order where every interaction between **Hunter** movement, **Weapon** firing, projectiles, enemies, **Upgrade Draft** choices, and **Portal** transitions is visible in one place.
- Adding a new cross-subsystem side effect requires extending a subsystem's return value and handling it in `SimulationWorld` rather than mutating a sibling's field directly.
- Each subsystem can be unit-tested directly without instantiating `SimulationWorld`, while `SimulationWorld` and `CloneForReachability()` remain the end-to-end regression seam for **Run** behavior and **Chunk** reachability.
- `Hunter.Game` rendering, audio, and input code require no changes because `SimulationWorld`'s public contract is preserved, and `GLOSSARY.md` remains focused on domain language rather than internal implementation classes.
- Any new state affecting **Hunter** movement, **Health**, or **Shield** during reachability simulation must be added to `HunterMovement.Clone()` or `RunProgression.Clone()` to keep **Chunk** reachability checks accurate.
