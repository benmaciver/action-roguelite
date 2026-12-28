# 08: Game asset loading and renderer integration

**Type:** grilling
**Status:** resolved
**Blocked by:** 01, 02, 04, 06, 07

## Question

How should `Hunter.Game` load the baked PNG sprite sheet and JSON metadata from `src/Hunter.Game/Assets/` and map `HunterPose` and `WeaponKind` onto the new sprites?

## Answer

- **Asset packaging and loading**: `Hunter.AssetGen` exports `src/Hunter.Game/Assets/hunter-sheet.png` and `src/Hunter.Game/Assets/hunter-sheet.json`. `Hunter.Game.csproj` copies `Assets/**` to the output directory (`PreserveNewest`). `HunterGame.LoadContent` loads them via `Texture2D.FromStream` and fails fast on startup if either file is missing or invalid.
- **Animation state mapping from `HunterPose`**:
  - `!Grounded` and `VY < 0` selects `jump` (1 frame).
  - `!Grounded` and `VY >= 0` selects `fall` (1 frame).
  - `Grounded` and `|VX| > 20` maps `StridePhase` across the 6 `run` frames.
  - `Grounded` and `|VX| <= 20` cycles the 2 `idle` frames on a fixed 20-tick timer.
  - `Hunter.Sim` remains unchanged.
- **Muzzle flash baking and placement**: `Hunter.AssetGen` bakes the yellow `Directional Starburst` muzzle flash frames into `hunter-sheet.png`. `GameRenderer` anchors the flash at the drawn **Weapon**'s rotated `muzzlePoint` instead of `world.MuzzleX` and `world.MuzzleY`.
- **Trail history and silhouette mask reuse**: `HunterGame` records the body frame index and `Facing` alongside `(X, Y)` in `_trail`. `GameRenderer` generates a single white-alpha mask texture from `hunter-sheet.png` at load time and reuses it for `#ff3b3b` hit flash, **Flow** rainbow silhouette afterimages, and the pulsing **Flow** silhouette aura.
- **Crisp pixel scaling**: `GameRenderer` draws all sprites with `SamplerState.PointClamp` and scales them by `worldUnitsPerPixel` from `hunter-sheet.json` so any exported resolution maps to `40x80` world units.
