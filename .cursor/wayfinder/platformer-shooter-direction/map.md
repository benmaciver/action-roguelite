## Destination

A written project direction spec (game identity, chosen thin-library tech stack, and high-level architecture) for a commercial solo PC 2D action-roguelite platforming shooter, scoped first to one playable vertical slice.

## Notes

- **Domain:** Commercial solo PC 2D action-roguelite platforming shooter, built from scratch on a thin rendering/input library (custom game loop, physics, and collision; no full game engines).
- **Primary skills:** `grilling`, `domain-modeling`, `clear-response`.
- **Standing constraints:** PC only; solo developer (code + minimal/procedural art); no full engines (Godot/Unity/GameMaker excluded); first milestone is one playable vertical slice.
- **Language rule:** All responses use concise ASD-STE100 Simplified Technical English (`clear-response`).
- **Grilling preference:** Label option suggestions with letters (`a`, `b`, `c`).

## Decisions so far

<!-- the index: one line per closed ticket, enough to judge relevance, then zoom the link for the detail the ticket holds -->
- [01: Distinctive core hook and player fantasy](./01-distinctive-core-hook.md): Kinetic sci-fi hunter with a continuous Flow meter (0%–100%) from movement that boosts weapon damage/reload, light recoil mobility, Shield+Health survivability, and a completely endless wave-draft survival loop.
- [02: Movement feel, aiming model, and PC input](./02-movement-aiming-input.md): 360-degree free aiming, keyboard-plus-mouse primary with twin-stick ring-reticle gamepad support, hybrid snappy-momentum physics, jump + wall-kick + double jump (ground/wall-kick reset), and air-only opposite-aim recoil.
- [03: Thin-library stack options for commercial PC](./03-thin-library-stack-options.md): SDL3, Raylib 5.5, LÖVE, MonoGame 3.8.2+, and Rust (`sdl3`/`macroquad`) are all commercially viable; SDL3 leads on input/Steamworks, Raylib/LÖVE lead on solo speed, and SFML 3.0 lacks batching, gamepad mapping, and rumble.
- [04: Visual direction and solo asset pipeline](./04-visual-direction-pipeline.md): Vector/geometric shapes with procedural effects (no sprite sheets), 1920x1080 virtual 16:9 native rendering with letterbox/pillarbox, look-ahead camera with Flow zoom-out, and dark-bg/bright-edge/glowing-entity contrast.
- [05: Tech stack and language selection](./05-tech-stack-selection.md): C# on `.NET 8` with `MonoGame 3.8.2+` (`DesktopGL`), self-contained Windows and Linux/Steam Deck builds, and pure MonoGame rendering without extra third-party UI/vector frameworks.
- [06: Core architecture and simulation model](./06-core-architecture-simulation.md): 60 Hz custom fixed-timestep accumulator with render interpolation, headless pure-C# `SimulationWorld`, swept AABB + raycast tile grid with one-way platforms and feel helpers, and typed composition pools.
- [07: Procedural run structure for the vertical slice](./07-procedural-run-structure.md): One bounded chunk-stitched room per **Wave** with exit portal transitions, telegraphed sub-wave spawns scaling by survival time, frozen **Flow** during **Upgrade Draft** and transitions, one shared stackable modifier pool, and one fixed starting weapon.
- [08: Combat feel and juice](./08-combat-feel-juice.md): No hitstop and no camera effects; damage shown by vignette, flash, blink, sound, Flow loss; small knockback; fast player shots vs slow telegraphed warm enemy shots; Flow-scaled feedback; procedural synth audio with music toggle.
- [09: Commercial PC readiness](./09-commercial-pc-readiness.md): Steamworks.NET init/shutdown only with no-Steam fallback, no input remapping (fixed defaults), versioned atomic JSON for settings and best run, local-only crash log, windowed + borderless fullscreen with VSync toggle.
- [10: Vertical slice content scope](./10-vertical-slice-scope.md): Pulse rifle start; 4 enemies (Walker, Drone, Turret, Brute); 12-modifier draft pool in 4 groups; procedural 32x18 arena/traversal chunks with guaranteed-path validation; 3-chunk 96x18 rooms; single seeded Run.

## Not yet specified

(None — remaining scope is ticketed.)

## Out of scope

- **Full game engines** (Godot, Unity, GameMaker, Unreal): ruled out in favor of a thin library.
- **Non-PC platforms** (consoles, mobile, web): PC only for this effort.
- **Full-game content production:** content beyond the first playable vertical slice (full biome count, meta-progression tree, narrative, marketing).
- **Implementation code:** this map ends at the written project direction spec.
