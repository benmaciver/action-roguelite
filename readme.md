# GameFromScratch (`Hunter`)

`Hunter` is a solo PC 2D action-roguelite platforming shooter in C# on .NET 8 and MonoGame (`DesktopGL`).
The project separates pure simulation in `src/Hunter.Sim/` from the MonoGame shell in `src/Hunter.Game/`.

## Architecture

```mermaid
flowchart TB
    subgraph Game["src/Hunter.Game (MonoGame Shell)"]
        HG["HunterGame<br/>60 Hz fixed loop &amp; canvas"]
        AI["ActionInput<br/>Keyboard/Mouse &amp; Gamepad"]
        GR["GameRenderer &amp; GameOverlays<br/>World, HUD, Draft &amp; Settings UI"]
        AB["AudioBank<br/>MonoGame SoundEffect playback"]
        SS["SteamService<br/>Steamworks.NET"]
    end

    subgraph Sim["src/Hunter.Sim (Pure .NET 8 Simulation)"]
        SW["SimulationWorld<br/>Thin tick coordinator &amp; public events"]
        SUB["Stateful Subsystems<br/>HunterMovement, Collision, Weapons,<br/>Projectiles, Enemies &amp; RunProgression"]
        RG["RoomGenerator &amp; ChunkGenerator<br/>32x18 Chunks → 96x18 Room &amp; Portal"]
        WD["WaveDirector<br/>Walker, Drone, Turret &amp; Brute Waves"]
        MC["ModifierCatalog<br/>Upgrade Draft Modifiers"]
        SY["SynthWave<br/>Procedural 22050 Hz PCM audio"]
        UD["UserDataStore<br/>settings.json &amp; best-run.json"]
        CAM["Camera2D &amp; CanvasViewport"]
    end

    subgraph Tests["tests/Hunter.Tests"]
        UT["Simulation &amp; Unit Tests<br/>(no MonoGame dependency)"]
    end

    AI -->|"InputSnapshot"| HG
    HG -->|"Step(dt, input)"| SW
    HG -->|"Startup buffers"| AB
    HG -->|"Draw state"| GR
    HG --- SS

    SW -->|"Coordinates"| SUB
    SW --- RG
    SW --- WD
    SW --- MC
    AB -->|"Generate PCM"| SY
    HG -->|"Load / Save"| UD
    GR -->|"Project world"| CAM

    UT -->|"Tests directly"| Sim
```

## Core Gameplay Loop

1. You control the **Hunter** in a **Run** from spawn until **Health** reaches `0`.
2. Moving fast, wall-kicking, and staying airborne fill the **Flow** meter from `0%` to `100%`.
3. Stopping causes **Flow** to decay, and taking damage reduces **Flow**.
4. Higher **Flow** increases assault rifle damage and reload speed.
5. **Shield** absorbs incoming damage first and regenerates after a short hit-free delay.
6. **Health** sits beneath **Shield**, and its depletion ends the **Run**.
7. Each **Wave** spawns **Walker**, **Drone**, **Turret**, and **Brute** enemies around the **Hunter**.
8. Defeating all enemies in a **Wave** pauses the simulation and opens an **Upgrade Draft**.
9. Pick one of three **Modifier** cards to stack on the **Hunter** for the **Run**.
10. Selecting a **Modifier** opens the **Portal** on the right side of the room.
11. Enter the **Portal** to transition to a new room and start the next **Wave**.

## Rooms and Chunks

`RoomGenerator` in `src/Hunter.Sim/RoomGenerator.cs` stitches three `32x18` **Chunk** blocks left to right into one `96x18` room.
`ChunkGenerator` in `src/Hunter.Sim/ChunkGenerator.cs` builds each **Chunk** as an `Arena` or `Traversal` block and validates reachability.
Every room contains at least one `Arena` **Chunk** and places the **Hunter** spawn on the left and the **Portal** on the right.

## Weapons and Modifiers

The **Hunter** fires a 360-degree assault rifle that applies ground recoil or air recoil.
`ModifierCatalog` in `src/Hunter.Sim/Modifier.cs` defines 12 stackable **Modifier** types across four groups:

- `Weapon`: `WeaponDamage`, `WeaponFireRate`, `WeaponProjectileSpeed`.
- `Flow`: `FlowGainRate`, `FlowDecayReduction`, `FlowMaxBonus`.
- `Survival`: `ShieldRecharge`, `ShieldCapacity`, `HealthRestoreOnWaveClear`.
- `AirRecoil`: `AirRecoilStrength`, `WallKickResetWindow`, `DoubleJumpHeight`.

## Controls

`ActionInput` in `src/Hunter.Game/ActionInput.cs` switches automatically between keyboard/mouse and gamepad based on last use.

### Movement and Combat

| Action | Keyboard and Mouse | Gamepad |
| --- | --- | --- |
| Move Left or Right | `A` / `D` or `Left` / `Right` | Left Stick or D-Pad `Left` / `Right` |
| Drop or Down | `S` or `Down` | Left Stick Down or D-Pad `Down` |
| Jump, Double Jump, or Wall-Kick | `Space`, `W`, or `Up` | `A` or `LB` (`LeftShoulder`) |
| Aim (360-degree) | Mouse cursor | Right Stick |
| Fire Assault Rifle | `Left Click` | `RT` (`RightTrigger`), `RB` (`RightShoulder`), or `X` |

### Menus and Settings

- Press `Tab` or `F1` to open or close the Settings overlay.
- Press `W` / `S` or `Up` / `Down` to select a Settings row.
- Press `A` / `D`, `Left` / `Right`, `Enter`, or `Space` to adjust or toggle a setting.
- The Settings overlay controls `MasterVolume`, `SfxVolume`, `MusicVolume`, `MusicEnabled`, `WindowMode` (`Windowed` or `BorderlessFullscreen`), and `VSync`.
- In an **Upgrade Draft**, highlight a card with `A` / `D`, `Left` / `Right`, D-Pad, or Left Stick, and press `Enter` or gamepad `X` to pick a **Modifier**.
- After a **Run** ends, press `R`, `Enter`, or gamepad `A` to start a new **Run**.

## Persistence

`UserDataStore` in `src/Hunter.Sim/UserDataStore.cs` saves versioned JSON files in the `Hunter` folder under `Environment.SpecialFolder.ApplicationData`.

- `settings.json` stores audio and display settings.
- `best-run.json` stores the best **Run** record by `WavesCleared` and `SurvivalTimeSeconds`.

## Audio

The game generates all sound effects and music in code at runtime without external audio files.
`SynthWave` in `src/Hunter.Sim/SynthWave.cs` outputs 16-bit mono PCM audio at `22050` Hz.
`AudioBank` in `src/Hunter.Game/AudioBank.cs` converts each generated buffer into a MonoGame `SoundEffect` at startup.
`SynthWave` provides five generators:

- `CreateAssaultRifleShot`: square wave sweep from `660` Hz to `220` Hz.
- `CreateHunterHit`: triangle wave sweep from `190` Hz to `52` Hz with `HashNoise`.
- `CreateEnemyHit`: sine wave sweep from `940` Hz to `520` Hz.
- `CreateEnemyKill`: sawtooth wave sweep from `480` Hz to `70` Hz with `HashNoise`.
- `CreateMusicLoop`: 8-second dark synthwave loop in A minor.

## Build, Test, and Run

Prepend `~/.dotnet` to `PATH` before you run `dotnet` commands:

```bash
export PATH="$HOME/.dotnet:$PATH"
```

Run the game from source:

```bash
dotnet run --project src/Hunter.Game
```

Build the solution:

```bash
dotnet build GameFromScratch.sln
```

Run the test suite:

```bash
dotnet test tests/Hunter.Tests --blame-hang-timeout 15s /nr:false
```

Build self-contained release packages for `win-x64` and `linux-x64` in `artifacts/win-x64` and `artifacts/linux-x64`:

```bash
./publish.sh
```

## Project Documentation

- [AGENTS.md](AGENTS.md): repository rules and test command.
- [GLOSSARY.md](GLOSSARY.md): domain terms (`Run`, `Flow`, `Wave`, `Upgrade Draft`, `Shield`, `Health`, `Chunk`, `Hunter`, `Walker`, `Drone`, `Turret`, `Brute`, `Modifier`, `Portal`).
- [RUNBOOK.md](RUNBOOK.md): build, launch, and play quick-start guide.
- [docs/adr/0001-stateful-simulation-subsystems.md](docs/adr/0001-stateful-simulation-subsystems.md): ADR for splitting `SimulationWorld` into stateful simulation subsystems.
