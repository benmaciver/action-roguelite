# 01: Walking hunter in a tile room

**Spec:** `.cursor/specs/vertical-slice.md`

**What to build:** Launch the game and move a hunter around a hardcoded tile room. Sets up the .NET 8 / MonoGame solution, custom 60 Hz loop with render interpolation, the headless SimulationWorld seam driven by input snapshots, a test project, abstract-action keyboard/mouse input, and the 1920×1080 letterboxed canvas. The hunter runs with snappy acceleration, low air drag, jump, coyote time, jump buffering, and one-way platform drop-through (Down + Jump).

**Blocked by:** None (can start immediately)

**Status:** ready-for-agent

- [ ] Game launches straight into a playable room on Windows and Linux
- [ ] Simulation runs headless in tests from scripted input snapshots
- [ ] Same inputs produce the same state (determinism test)
- [ ] Jump, coyote, buffer and drop-through covered by headless tests
- [ ] Virtual canvas letterboxes/pillarboxes on any window size
