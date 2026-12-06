# Hunter — Runbook

A quick-start guide to building, launching, and playing **GameFromScratch** (`Hunter`).

---

## 1. Prerequisites

- **.NET 8 SDK** (this repo pins `8.0.100` with `latestFeature` roll-forward in [global.json](global.json)).
- On this machine, `.NET 8` is installed at `~/.dotnet`, so prepend it to `PATH` before running `dotnet` commands:

```bash
export PATH="$HOME/.dotnet:$PATH"
```

---

## 2. Starting the Game

### Run from source
```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet run --project src/Hunter.Game
```

### Build & Test
```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet build GameFromScratch.sln
dotnet test tests/Hunter.Tests --blame-hang-timeout 15s /nr:false
```

### Self-contained Release builds (`win-x64` and `linux-x64`)
```bash
./publish.sh
```
Outputs are written to `artifacts/win-x64` and `artifacts/linux-x64`.

---

## 3. Controls

The game automatically switches between **Keyboard + Mouse** and **Gamepad** based on whichever device was used last (`ActionInput.cs`).

### Movement & Combat
| Action | Keyboard + Mouse | Gamepad |
| --- | --- | --- |
| Move Left / Right | `A` / `D` or `Left` / `Right` | Left Stick or D-Pad `Left` / `Right` |
| Drop / Down | `S` or `Down` | Left Stick Down or D-Pad `Down` |
| Jump / Double Jump / Wall-Kick | `Space`, `W`, or `Up` | `A` or `LB` (`LeftShoulder`) |
| Aim (360°) | Mouse cursor | Right Stick |
| Fire Pulse Rifle | `Left Click` | `RT` (`RightTrigger`), `RB` (`RightShoulder`), or `X` |

### Menus & System
| Action | Input |
| --- | --- |
| Toggle Settings Overlay | `Tab` or `F1` |
| Navigate Settings | `W` / `S` or `Up` / `Down` |
| Adjust / Toggle Setting | `A` / `D`, `Left` / `Right`, `Enter`, or `Space` |
| Upgrade Draft: Pick Card | `1` / `2` / `3`, `Left`/`Right` (`A`/`D` or Gamepad D-Pad/Stick) + `Enter`/`Space`/`A`, or Click card |
| Restart after Run Over | `R`, `Enter`, or Gamepad `A` |
| Quit Game | `Esc` |

---

## 4. How to Play

1. **Survive the Wave**: You spawn immediately into a procedurally stitched 3-Chunk room with a Wave of enemies (**Walkers**, **Drones**, **Turrets**, and **Brutes**).
2. **Build Flow**: Moving fast, wall-kicking, and staying airborne fills the **Flow** meter (0%–100%, cyan/gold bar at the top-left). Stopping decays Flow. Higher Flow boosts weapon damage and reload speed.
3. **Manage Shield & Health**:
   - **Health** (red bar) is permanent for the Run; when it hits `0`, the Run ends.
   - **Shield** (blue bar) absorbs incoming damage and regenerates after a brief hit-free delay.
4. **Upgrade Draft**: Clearing all enemies in a Wave pauses the action and opens a 3-choice **Upgrade Draft**. Pick 1 **Modifier** to stack onto the Hunter for the rest of the Run.
5. **Exit Portal**: Once the Upgrade Draft is resolved, the HUD displays `EXIT PORTAL OPEN - HEAD RIGHT`. Head to the right side of the room and enter the Portal to advance to the next Wave.
6. **Settings**: Press `Tab` or `F1` anytime to adjust Master/SFX/Music volume, toggle Music, switch between `Windowed` and `BorderlessFullscreen`, or toggle `VSync`.
