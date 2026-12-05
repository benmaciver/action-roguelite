# 09: Commercial PC readiness

**Type:** grilling
**Status:** resolved
**Blocked by:** [02: Movement feel, aiming model, and PC input](./02-movement-aiming-input.md), [05: Tech stack and language selection](./05-tech-stack-selection.md)

## Question

How will `Steamworks.NET` integration, keyboard/mouse and gamepad input remapping, settings and save/run-state serialization, crash reporting, and display/fullscreen/aspect-ratio handling be scoped and structured for the `MonoGame DesktopGL (.NET 8)` Windows and Linux target?

## Answer

- **Steamworks:** `Steamworks.NET` init and shutdown only, with a no-Steam fallback so the game runs without the client. Achievements, stats, cloud, and leaderboards come after the slice.
- **Input remapping:** None in the slice. Fixed defaults from [02](./02-movement-aiming-input.md). Keep input as abstract actions so remapping can be added later.
- **Persistence:** Settings (audio, display) and a best-run record as versioned JSON. Write atomically (temp file, then rename) in the OS user-data folder. No mid-run save.
- **Crash reporting:** A global exception handler writes a local log and crash file, then shows a message. No network upload.
- **Display:** Windowed and borderless fullscreen, plus a VSync toggle. The 1920x1080 virtual canvas from [04](./04-visual-direction-pipeline.md) handles aspect ratio with letterbox/pillarbox. No exclusive fullscreen.
