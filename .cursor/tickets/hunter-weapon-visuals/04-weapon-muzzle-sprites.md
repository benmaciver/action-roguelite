# 04: Four Weapon silhouettes and Directional Starburst muzzle flash

**Spec:** .cursor/specs/hunter-weapon-visuals.md

**What to build:** Implement the primary-black military recipes and procedural shape builders for all four **Weapon**s (`Pulse Rifle`, `Shotgun`, `Railgun`, `Grenade Launcher`) with distinct sizes, details, per-**Weapon** hand `pivot`, and `muzzlePoint` aligned near `Tuning.MuzzleDistance`, plus the yellow pixel-art `Directional Starburst` muzzle flash frames baked into the same packed sprite sheet and JSON metadata.

**Blocked by:** 01: Standalone asset generator and export pipeline

**Status:** ready-for-agent

- [ ] `export` produces distinct sprites, `pivot`, and `muzzlePoint` metadata for `Pulse Rifle` (~`38x14` wu), `Shotgun` (~`44x14` wu), `Railgun` (~`50x16` wu), and `Grenade Launcher` (~`36x16` wu).
- [ ] Each **Weapon** uses the primary-black military palette (`#242934` / `#13161d` with `#5b677a` steel highlights) and signature visual details (optic glint, underbarrel tube/ribbed forend, twin rails/magenta coil slit, 6-shot rotary drum).
- [ ] Baked yellow `Directional Starburst` muzzle flash frames (`#fffbe0`, `#ffd43b`, `#ff8c1a`) are included in the packed sprite sheet and metadata.
- [ ] Automated tests verify all four `WeaponKind` entries, `pivot` and `muzzlePoint` metadata, and muzzle flash frames.
