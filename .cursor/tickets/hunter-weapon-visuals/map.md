## Destination

A ready-to-build spec for procedural pixel-art generation, parameter-based refinement, and baked asset rendering of the **Hunter** and the four **Weapon**s (`Pulse Rifle`, `Shotgun`, `Railgun`, `Grenade Launcher`).

## Notes

- Domain: `GLOSSARY.md` (use `Hunter`, `Weapon`, `Flow`, `Pulse Rifle`, `Shotgun`, `Railgun`, `Grenade Launcher`).
- Skills: `grilling`, `domain-modeling`, `prototype` (for visual prototype tickets), `clear-response` (keep user replies in concise ASD-STE100 Simplified Technical English).
- Constraints: Keep the retro pixelated style. Use no AI-generated assets and no stolen assets. Generate assets offline from editable code recipes, then bake static assets for runtime use in `Hunter.Game`.

## Decisions so far

- [Generator location and output format](01-generator-architecture.md): Standalone `tools/Hunter.AssetGen/` C# tool (outside `GameFromScratch.sln`) exports a packed PNG sprite sheet plus JSON metadata committed under `src/Hunter.Game/Assets/`.
- [Hunter sprite structure and articulation](02-hunter-sprite-structure.md): Pre-rendered full-body frames (`idle`, `run`, `jump`, `fall`) mirrored by `Facing`, plus one aiming arm and four **Weapon** sprites rotated continuously by `AimAngle`.
- [Pixel density and silhouette proportions](03-pixel-density-and-proportions.md): Adjustable `worldUnitsPerPixel` scale (default `2`, i.e. `20x40` px for `40x80` world units) on a `48x84` world-unit padded frame, with distinct `32`–`48` world-unit **Weapon** sizes and per-**Weapon** pivots.
- [Parameterized refinement and preview workflow](04-refinement-workflow.md): `recipes.json` holds tunable parameters (`worldUnitsPerPixel`, `palette`, `hunter`, `weapons`) for C# shape builders, with `preview` (local HTTP auto-reload HTML viewer) and `export` (writes packed PNG + JSON to `src/Hunter.Game/Assets/`) CLI subcommands.
- [Color palette and weapon silhouettes](05-palette-and-weapon-identity.md): Action-hero **Hunter** (`Commando Bandana`: olive vest, red headband, dark shades, 1px `#090b10` outline), primary-black military **Weapon**s (including a long `~44x14` wu pump-action `Shotgun`), and red hit flash.
- [Procedural pixel-art construction rules](06-procedural-construction-rules.md): Center-point sampling, 4-neighbor 1px `#090b10` exterior outline, darker rear-limb separation, top-left directional shading, `idle`/`run`/`jump`/`fall` (`2`/`6`/`1`/`1`) frames, and `body` -> `aiming arm` -> **Weapon** layering from `shoulderPivot`.
- [Flow and combat feedback visuals](07-flow-and-combat-feedback.md): Sandevistan rainbow **Hunter** silhouette trail + aura, load-time white-alpha `#ff3b3b` hit flash, 4-tick `blinkOff` hiding body/arm/**Weapon**, yellow `Directional Starburst` muzzle flash at `muzzlePoint`, and no visual **Weapon** recoil.
- [Game asset loading and renderer integration](08-game-renderer-integration.md): Baked `hunter-sheet.png` + `hunter-sheet.json` copied via `Hunter.Game.csproj`, `HunterPose` frame mapping, `muzzlePoint`-anchored starburst, white-alpha mask reused for hit flash / **Flow** trail / aura, and `SamplerState.PointClamp` scaled by `worldUnitsPerPixel`.

## Not yet specified

None — all decisions on the map are resolved. Ready to synthesize into `.cursor/specs/` via `/to-spec`.

## Out of scope

- Visuals for enemies (`Walker`, `Drone`, `Turret`, `Brute`), **Portal**, projectiles, and level tiles.
- Production implementation of the generator or `Hunter.Game` renderer changes (happens after this map reaches its destination spec).
