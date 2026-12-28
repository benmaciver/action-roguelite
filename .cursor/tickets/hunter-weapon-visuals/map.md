## Destination

A ready-to-build spec for procedural pixel-art generation, parameter-based refinement, and baked asset rendering of the **Hunter** and the four **Weapon**s (`Pulse Rifle`, `Shotgun`, `Railgun`, `Grenade Launcher`).

## Notes

- Domain: `GLOSSARY.md` (use `Hunter`, `Weapon`, `Flow`, `Pulse Rifle`, `Shotgun`, `Railgun`, `Grenade Launcher`).
- Skills: `grilling`, `domain-modeling`, `prototype` (for visual prototype tickets), `clear-response` (keep user replies in concise ASD-STE100 Simplified Technical English).
- Constraints: Keep the retro pixelated style. Use no AI-generated assets and no stolen assets. Generate assets offline from editable code recipes, then bake static assets for runtime use in `Hunter.Game`.

## Decisions so far

- [Generator location and output format](01-generator-architecture.md): Standalone `tools/Hunter.AssetGen/` C# tool (outside `GameFromScratch.sln`) exports a packed PNG sprite sheet plus JSON metadata committed under `src/Hunter.Game/Assets/`.
- [Hunter sprite structure and articulation](02-hunter-sprite-structure.md): Pre-rendered full-body frames (`idle`, `run`, `jump`, `fall`) mirrored by `Facing`, plus one aiming arm and four **Weapon** sprites rotated continuously by `AimAngle`.

## Not yet specified

- Procedural pixel-art construction rules: how code recipes generate clean silhouettes, shading, outlines, and animations without manual pixel drawing.
- **Flow** and combat feedback visuals: how **Flow** aura/trail, hit flash, invulnerability blink, muzzle flash, and recoil integrate with the new sprites.
- `Hunter.Game` asset loading and renderer integration: how baked sprites load and map onto `HunterPose` and `WeaponKind`.
- Final implementation spec: assembling all resolved decisions into the target spec in `.cursor/specs/`.

## Out of scope

- Visuals for enemies (`Walker`, `Drone`, `Turret`, `Brute`), **Portal**, projectiles, and level tiles.
- Production implementation of the generator or `Hunter.Game` renderer changes (happens after this map reaches its destination spec).
