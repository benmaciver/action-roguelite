# 03: Pixel density and silhouette proportions

**Type:** grilling
**Status:** resolved
**Blocked by:** 02

## Question

What pixel grid scale (world units per pixel), **Hunter** proportions within `Tuning.HunterWidth` (`40`) and `Tuning.HunterHeight` (`80`), and **Weapon** dimensions match the existing retro pixelated design?

## Answer

- **Adjustable pixel grid scale:** `tools/Hunter.AssetGen/` accepts a configurable `worldUnitsPerPixel` parameter (default `2`, i.e., `2:1` draw scale under `PointClamp`, giving `20x40` px for `40x80` world units and `30x30` px per `60`-unit tile). Code recipes define shapes in world units and rasterize to the selected grid; exported JSON metadata stores `drawScale` (`worldUnitsPerPixel`) so `Hunter.Game` always renders the same world size.
- **Hunter frame bounds and proportions:** The standing **Hunter** silhouette fits within `40x80` world units (`20x40` px at `2:1`), centered in a padded `48x84` world-unit (`24x42` px at `2:1`) frame canvas anchored at bottom-center so outlines and `run` leg strides do not clip. At `2:1`, proportions are roughly `10x10` px head (`6x3` px visor), `10x14` px torso, and `14` px legs.
- **Weapon dimensions:** The four **Weapon** sprites use the same `worldUnitsPerPixel` scale with distinct world-unit sizes (`Railgun` ~`48x14`, `Pulse Rifle` ~`36x12`, `Shotgun` ~`32x14`, `Grenade Launcher` ~`34x16`), each exporting a per-**Weapon** hand pivot and muzzle offset aligned near `Tuning.MuzzleDistance` (`50`).
