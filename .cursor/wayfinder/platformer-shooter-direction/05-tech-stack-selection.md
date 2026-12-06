# 05: Tech stack and language selection

**Type:** grilling
**Status:** resolved
**Blocked by:** [02: Movement feel, aiming model, and PC input](./02-movement-aiming-input.md), [03: Thin-library stack options for commercial PC](./03-thin-library-stack-options.md), [04: Visual direction and solo asset pipeline](./04-visual-direction-pipeline.md)

## Question

Given the aiming/input model, visual pipeline, and thin-library research, which programming language and thin library will we commit to for the vertical slice and commercial PC target?

## Answer

- **Language and framework:** C# on `.NET 8` with `MonoGame 3.8.2+`.
- **Platform backend and OS targets:** `DesktopGL` (OpenGL) targeting Windows and Linux (including Steam Deck) from a single cross-platform codebase.
- **Packaging:** Self-contained `.NET 8` builds so players do not need a separate .NET runtime installation.
- **Rendering dependencies:** Pure MonoGame (`GraphicsDevice`, `SpriteBatch`, `RenderTarget2D`, and custom `Effect` shaders) for procedural geometry and effects in the vertical slice, with no extra third-party rendering or UI frameworks.
- **Steamworks path:** `Steamworks.NET` for commercial PC distribution when Steam integration is added.
