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

## Audio

The game does not load external audio files. `SynthWave` in `src/Hunter.Sim/SynthWave.cs` generates all sound effects and music in code at runtime. `AudioBank` in `src/Hunter.Game/AudioBank.cs` converts each generated buffer into a MonoGame `SoundEffect` at startup.

`SynthWave` outputs **16-bit mono PCM audio** at `22050` Hz:

- **PCM (Pulse-Code Modulation)** stores raw, uncompressed audio as numeric amplitude samples over time.
- **16-bit** means each sample is a 16-bit signed integer (`short`, 2 bytes per sample).
- **Mono** means the audio uses one channel instead of two stereo channels.

`SynthWave.Render` loops over each sample index and calls a math generator function. Those functions combine sine, `Square`, `Triangle`, and `Saw` waveforms with `HashNoise`. `Render` clamps each value to `[-1, 1]`, scales it to a `short`, and writes two little-endian bytes into `byte[]`.

`SynthWave` provides five generators:

- `CreatePulseShot`: square wave sweep from 660 Hz to 220 Hz.
- `CreateHunterHit`: triangle wave sweep from 190 Hz to 52 Hz with hash noise.
- `CreateEnemyHit`: sine wave sweep from 940 Hz to 520 Hz.
- `CreateEnemyKill`: sawtooth wave sweep from 480 Hz to 70 Hz with hash noise.
- `CreateMusicLoop`: 8-second dark synthwave loop in A minor.
