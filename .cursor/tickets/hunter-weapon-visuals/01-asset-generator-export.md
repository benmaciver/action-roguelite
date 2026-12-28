# 01: Standalone asset generator and export pipeline

**Spec:** .cursor/specs/hunter-weapon-visuals.md

**What to build:** Create the standalone .NET 8 console asset generator outside the main game solution, referencing `Hunter.Sim` for `HunterPose` and `WeaponKind`. Implement the JSON recipe configuration (`worldUnitsPerPixel`, `palette`, `hunter`, `weapons`), the world-unit center-point rasterizer (painter's order, 4-neighbor `#090b10` exterior outline, proportional top-left highlight and bottom-right shadow), and the `export` CLI subcommand (`--scale`, `--out`) that packs a PNG sprite sheet and writes JSON metadata (`drawScale`, frame rectangles, pivots/muzzle points) into the game's assets directory, backed by automated contract tests.

**Blocked by:** None (can start immediately)

**Status:** ready-for-agent

- [ ] Standalone `Hunter.AssetGen` .NET 8 console project exists outside the main solution and references `Hunter.Sim`.
- [ ] `recipes.json` defines `worldUnitsPerPixel` (default `2`), `palette`, `hunter`, and `weapons` sections.
- [ ] World-unit center-point rasterizer produces binary pixel coverage with 4-neighbor `#090b10` exterior outlines and proportional directional edge shading.
- [ ] `export` subcommand (with `--scale` and `--out` overrides) writes a valid packed PNG sprite sheet and JSON metadata (`drawScale`, frame rectangles, pivots).
- [ ] Automated tests verify `export` output readability, `drawScale`, frame bounds, and exterior outline integrity.
