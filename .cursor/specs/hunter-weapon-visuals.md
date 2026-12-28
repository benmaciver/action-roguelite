# Hunter & Weapon Visuals

## Problem Statement

Currently, the **Hunter** and equipped **Weapon** render as flat geometric rectangles in `Hunter.Game`, using a single placeholder cyan-accented rifle regardless of whether the **Hunter** is firing the `Pulse Rifle`, `Shotgun`, `Railgun`, or `Grenade Launcher`. Combat and movement feedback—such as the **Flow** trail, **Flow** aura, damage hit flash, and muzzle flash—also render as plain colored squares rather than cohesive character and weapon visuals. The project needs a retro pixelated visual identity for the **Hunter** and all four **Weapon**s that stays crisp at any resolution, allows rapid parameter-driven iteration without hand-drawing pixels or relying on external/AI-generated art, and integrates cleanly into `Hunter.Game` without altering `Hunter.Sim`.

## Solution

Introduce an offline procedural pixel-art generator tool that builds the **Hunter** (`Commando Bandana` action-hero design), aiming arm, all four **Weapon**s (`Pulse Rifle`, `Shotgun`, `Railgun`, `Grenade Launcher`), and `Directional Starburst` muzzle flash from tunable parameters and world-unit shape recipes. The tool supports a live-reloading local HTML previewer for rapid visual refinement and exports a single packed PNG sprite sheet alongside JSON metadata (frame rectangles, animation tags, pivots, muzzle points, and draw scale) into the game's assets directory. At runtime, `Hunter.Game` loads the baked sprite sheet and metadata, maps existing `HunterPose` and `WeaponKind` state to the pre-rendered frames and rotated **Weapon** sprites under crisp point-sampled scaling, and reuses a load-time white-alpha silhouette mask for the red hit flash, Sandevistan-style rainbow **Flow** trail, and pulsing **Flow** aura.

## User Stories

1. As a player, I want the **Hunter** to appear as a distinct retro pixel-art action-hero character (`Commando Bandana` with olive tactical vest, crimson headband with trailing tail, dark tactical shades, cargo pants, and combat boots), so that the protagonist feels iconic and readable against the dark arena background.
2. As a player, I want the **Hunter** to animate cleanly through `idle`, `run`, `jump`, and `fall` states based on my movement, so that platforming, wall-kicks, and running feel responsive and grounded.
3. As a player, I want the **Hunter** to face left or right according to my aim direction while keeping the sprite crisp and properly proportioned, so that 360-degree aiming feels natural in both directions.
4. As a player, I want the **Hunter**'s aiming arm and equipped **Weapon** to rotate smoothly across 360 degrees around the shoulder pivot, so that my aim angle is immediately clear during combat.
5. As a player, I want the equipped **Weapon** to flip upright when aiming left rather than appearing upside down, so that every firearm looks natural regardless of aim direction.
6. As a player, I want each of the four **Weapon**s (`Pulse Rifle`, `Shotgun`, `Railgun`, `Grenade Launcher`) to have an unmistakable, primary-black military silhouette and distinct size, so that I can tell at a glance which **Weapon** I have equipped.
7. As a player, I want the `Shotgun` to look like a long pump-action tactical shotgun with a full stock, underbarrel tube, and ribbed forend, so that it feels weighty and distinct from the `Pulse Rifle`.
8. As a player, I want the `Railgun` to look like a long anti-materiel sniper railgun with twin magnetic rails and a magenta coil slit, so that its piercing shots match its high-tech silhouette.
9. As a player, I want the `Grenade Launcher` to look like a bulky rotary drum launcher with a 6-shot cylinder and vertical foregrip, so that its arc-firing explosive identity is obvious.
10. As a player, I want muzzle flashes to appear as bright yellow pixel-art directional starbursts anchored directly at the current **Weapon**'s barrel tip, so that firing feels punchy and aligned with the drawn **Weapon**.
11. As a player, I want the **Hunter** to flash red (`#ff3b3b`) when taking damage and blink cleanly during post-hit invulnerability, so that damage feedback is unmistakable and consistent across body, arm, and **Weapon**.
12. As a player, I want building **Flow** to produce a pulsing silhouette aura and stepped Sandevistan-style rainbow **Hunter** silhouette afterimages matching my pose and facing, so that high-speed movement and max **Flow** feel kinetic and rewarding.
13. As a developer, I want the pixel-art generator to live in a standalone console tool outside the main game solution, so that regular game builds and test runs remain fast and unaffected by asset-generation tooling.
14. As a developer, I want to tune colors, proportions, and dimensions in a parameter file and inspect changes in an auto-reloading local browser previewer with zoom, pixel grid, background toggle, pose selector, and 360-degree aim slider, so that I can iterate on visuals without manual pixel painting or recompiling the game.
15. As a developer, I want to change the pixel grid density (`worldUnitsPerPixel`) in one place and have both baked sprites and runtime scaling preserve the `40x80` world-unit **Hunter** footprint, so that art density can be adjusted without breaking gameplay physics or hitboxes.
16. As a developer, I want `Hunter.Game` to load static baked PNG and JSON assets and fail fast if they are missing or invalid, so that runtime rendering has zero procedural generation overhead and catches packaging errors immediately.
17. As a developer, I want `Hunter.Sim` to remain unchanged by these visual upgrades, so that pure simulation determinism, reachability checks, and existing simulation tests stay intact.

## Implementation Decisions

### Standalone Asset Generator Architecture
- Create a standalone .NET 8 C# console project (`Hunter.AssetGen`) kept outside the main solution so standard solution builds and verification scripts remain focused on `Hunter.Sim`, `Hunter.Game`, and `Hunter.Tests`.
- Reference `Hunter.Sim` from `Hunter.AssetGen` to share `HunterPose` and `WeaponKind` definitions directly without duplicating domain enums or pose types.
- Provide two CLI subcommands:
  - `preview`: starts a local HTTP server hosting an HTML previewer that watches the recipe parameter file and auto-reloads on save, exposing view-only controls for zoom, pixel grid overlay, background color toggle, pose selection (`idle`, `run`, `jump`, `fall`), and a 360-degree **Weapon** aim slider.
  - `export`: rasterizes all sprites, packs them into a single PNG sprite sheet, and writes the accompanying JSON metadata into the game's assets directory.
- Both `preview` and `export` support optional `--scale` and `--out` CLI flags to override the defaults in the recipe configuration.
- Commit the baked sprite sheet PNG and JSON metadata to the repository; regenerate manually whenever recipes change.

### Recipe Configuration & Procedural Construction Rules
- Store tunable numbers and colors in a JSON recipe file (`recipes.json`) organized into four sections: `worldUnitsPerPixel`, `palette`, `hunter`, and `weapons`. Keep procedural shape builders in C# code driven by those parameters.
- Define all shapes in world units and rasterize to the target pixel grid using `worldUnitsPerPixel` (default `2`, yielding `20x40` px for the `40x80` world-unit **Hunter** bounds and `30x30` px per `60`-unit tile).
- Rasterize using center-point sampling (`(px + 0.5) * worldUnitsPerPixel` inside each world-unit shape) with binary pixel coverage and no anti-aliasing.
- Draw parts in painter's order per frame, then apply a 1px `#090b10` exterior outline using 4-neighbor (cardinal) checks. Separate overlapping limbs (such as rear leg vs. front leg) using darker rear-limb shading rather than internal black lines.
- Apply top-left directional edge highlights and bottom-right edge shadows to each part, scaling edge thickness proportionally with `worldUnitsPerPixel` (`1` px at `2:1`).

### Hunter Sprite Structure, Proportions, & Palette
- Export right-facing sprites only; `Hunter.Game` mirrors horizontally when `Facing` is negative.
- Fit the standing **Hunter** silhouette within `40x80` world units, centered in a padded `48x84` world-unit (`24x42` px at `2:1`) frame canvas anchored at bottom-center so exterior outlines and `run` leg strides never clip. At `2:1`, proportions are roughly `10x10` px head (`6x3` px visor), `10x14` px torso, and `14` px legs.
- Export pre-rendered full-body frames for four animation sets: `idle` (2 frames), `run` (6 frames), `jump` (1 frame), and `fall` (1 frame).
- Omit the front aiming arm from the **Hunter** body frames and export a separate aiming arm sprite plus a `shoulderPivot` coordinate so `Hunter.Game` layers `body` -> `aiming arm` -> **Weapon**.
- Use the `Commando Bandana` palette for high contrast against the `#0d101b` arena background:
  - Headgear: crimson red bandana with trailing tail (`#e84545` highlight, `#992228` shadow) and dark tactical shades with cyan glint (`#182436` / `#64e1fa`).
  - Torso & arms: olive tactical vest (`#6b8252` / `#4c5f3a` / `#2d3922`), exposed skin (`#f0be90` / `#c28658`), and black tactical gloves (`#242934`).
  - Legs & boots: dark slate cargo pants (`#3d4758` / `#232934`) and matte-black combat boots (`#242934` / `#13161d`).

### Weapon Silhouettes, Pivots, & Muzzle Flash Baking
- Export four separate **Weapon** sprites using the same `worldUnitsPerPixel` scale, primary-black military palette (`#242934` / `#13161d` with `#5b677a` steel edge highlights), per-**Weapon** hand `pivot`, and `muzzlePoint` offset aligned near `Tuning.MuzzleDistance` (`50`):
  - `Pulse Rifle` (~`38x14` world units): black tactical carbine with top Picatinny rail, holo optic with `#58e4ff` lens glint, curved magazine, and muzzle brake.
  - `Shotgun` (~`44x14` world units): long black tactical pump-action shotgun with full stock, long barrel, full-length underbarrel tube, and ribbed pump forend.
  - `Railgun` (~`50x16` world units): long black anti-materiel sniper railgun with long scope, twin magnetic rails, `#f060d0` coil slit, and heavy muzzle brake.
  - `Grenade Launcher` (~`36x16` world units): black rotary MGL-style drum launcher with 6-shot cylinder drum, wide 40mm barrel, and vertical foregrip.
- Bake yellow pixel-art `Directional Starburst` muzzle flash frames (`#fffbe0` core, `#ffd43b` flame, `#ff8c1a` tip) into the same packed sprite sheet.

### Baked Metadata Contract
- Export JSON metadata alongside the PNG sprite sheet containing:
  - `drawScale` (`worldUnitsPerPixel`) so `Hunter.Game` scales pixels back to world units consistently regardless of export density.
  - Named frame rectangles (`x`, `y`, `width`, `height`) for all **Hunter** body animation tags (`idle`, `run`, `jump`, `fall`), the aiming arm, each `WeaponKind`, and muzzle flash frames.
  - Anchor/pivot metadata (`shoulderPivot` on body frames, hand `pivot` and `muzzlePoint` on each **Weapon**).

### Game Asset Loading & Renderer Integration
- Configure `Hunter.Game` project packaging to copy baked assets to the build output directory (`PreserveNewest`).
- Load the sprite sheet via `Texture2D.FromStream` and parse the JSON metadata in `HunterGame.LoadContent`, failing fast on startup if either file is missing or invalid.
- Generate a single white-alpha mask texture from the baked sprite sheet at load time in `GameRenderer` (avoiding custom shaders) and reuse it for red hit flashes, **Flow** trail afterimages, and the **Flow** silhouette aura.
- Draw all sprites in `GameRenderer` using `SamplerState.PointClamp` scaled by `drawScale` (`worldUnitsPerPixel`).
- Map existing `HunterPose` fields to body frames without modifying `Hunter.Sim`:
  - `!Grounded` and `VY < 0` selects `jump` (1 frame).
  - `!Grounded` and `VY >= 0` selects `fall` (1 frame).
  - `Grounded` and `|VX| > 20` maps `StridePhase` across the 6 `run` frames.
  - `Grounded` and `|VX| <= 20` cycles the 2 `idle` frames on a fixed 20-tick timer.
- Rotate the aiming arm and equipped **Weapon** continuously by `AimAngle` around `shoulderPivot`, flipping the **Weapon** sprite vertically when `Facing` is negative so it remains upright.
- Anchor the `Directional Starburst` muzzle flash (2-tick decay) at the drawn **Weapon**'s rotated `muzzlePoint` rather than the simulation's fixed `MuzzleX`/`MuzzleY`.
- Keep existing `Hunter.Sim` physics knockback (`ShotRecoil`) with no added visual **Weapon** kickback.

### Flow & Combat Feedback Visuals
- **Flow trail (`Spectral Rainbow Cascade`)**: Extend `HunterGame` trail history to record the active body frame index and `Facing` alongside `(X, Y)`. Render Sandevistan-style stepped silhouette afterimages of the **Hunter** body sprite using the white-alpha mask tinted along a cyan -> lime -> yellow -> magenta gradient, with alpha fading by trail age and **Flow** level.
- **Flow aura**: When `Flow > 0.02f`, render a pulsing **Flow**-colored silhouette glow behind the **Hunter** using the white-alpha mask, amplified when `IsMaxFlow` is true.
- **Red hit flash**: During `isHitFlash` (`hitFxTicks < 6`), render the white-alpha mask tinted `#ff3b3b` over the **Hunter** body, aiming arm, and **Weapon**.
- **Invulnerability blink**: Preserve the existing 4-tick `blinkOff` rule (`hitFxTicks >= 6 && (hitFxTicks / 4) % 2 == 1`), hiding the **Hunter** body, aiming arm, and **Weapon** together on "off" ticks.

## Testing Decisions

- Good tests verify external behavior and data contracts (validating generated sprite sheet dimensions, non-empty frame bounds, exterior outline integrity, metadata completeness, and deterministic pose-to-frame or trail mapping) rather than internal pixel-drawing helper calls.
- **Generator & Metadata Contract (`Hunter.AssetGen` / pure mapping helpers)**:
  - Verify `export` produces a readable PNG and valid JSON metadata containing `drawScale`, `shoulderPivot`, all expected animation frame counts (`idle`: 2, `run`: 6, `jump`: 1, `fall`: 1), aiming arm, all four `WeaponKind` entries with `pivot` and `muzzlePoint`, and muzzle flash frames.
  - Verify rasterized frames respect `worldUnitsPerPixel` scaling, fit within `48x84` world-unit bounds, have no clipped exterior outlines on canvas borders, and contain only expected palette/outline colors.
- **Pose-to-Frame & Visual Mapping (`Hunter.Sim` / extracted pure helpers)**:
  - If frame-selection or rotated `muzzlePoint` math is extracted into pure testable helpers, test them with xUnit following the prior art in `HunterPoseTests` (table-driven `[Theory]` tests covering airborne jump/fall, grounded run stride phase mapping, idle timer cycling, and negative `Facing` weapon flip/muzzle transform).
- **Renderer & Startup Smoke Verification (`Hunter.Game`)**:
  - Verify `Hunter.Game` via full solution build (`scripts/check.sh` with `-warnaserror`, `dotnet format --verify-no-changes`, and `Hunter.Tests`) plus manual smoke testing of startup asset loading, 360-degree aiming, weapon switching, **Flow** rainbow trail/aura, red hit flash, invulnerability blink, and muzzle flash alignment.

## Out of Scope

- Visuals and sprite generation for enemies (`Walker`, `Drone`, `Turret`, `Brute`), **Portal**, projectiles, and level terrain tiles.
- Any changes to `Hunter.Sim` physics, hitboxes, `MuzzleDistance`, or `ShotRecoil`.
- Visual **Weapon** kickback animation or reload animations.
- Custom HLSL/GLSL shaders for hit flash or **Flow** aura effects.

## Further Notes

- Visual direction (`Commando Bandana` and `Spectral Rainbow Cascade + Starburst`) was validated via interactive HTML prototypes (`hunter_weapon_prototype.html` and `flow_muzzle_prototype.html`) prior to this specification.
- `GLOSSARY.md` domain terms (`Hunter`, `Weapon`, `Flow`, `Pulse Rifle`, `Shotgun`, `Railgun`, `Grenade Launcher`) are used throughout and should be preserved in code, metadata tags, and UI.
