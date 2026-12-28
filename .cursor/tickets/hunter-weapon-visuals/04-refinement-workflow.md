# 04: Parameterized refinement and preview workflow

**Type:** grilling
**Status:** resolved
**Blocked by:** 01

## Question

How should the recipe parameters, preview viewer, and bake command work so the user can refine **Hunter** and **Weapon** visuals quickly without drawing pixels by hand?

## Answer

- **Parameter storage (`recipes.json`):** `tools/Hunter.AssetGen/recipes.json` stores tunable numbers and colors in four sections (`worldUnitsPerPixel`, `palette`, `hunter`, `weapons`), while C# code defines the procedural shape builders.
- **Preview workflow (`preview`):** `dotnet run --project tools/Hunter.AssetGen -- preview` starts a local HTTP server with an HTML previewer that watches `recipes.json` and auto-reloads on save. The previewer provides view-only controls: zoom, pixel grid toggle, background color toggle, pose selector (`idle`, `run`, `jump`, `fall`), and a 360-degree **Weapon** aim slider.
- **Export workflow (`export`):** `dotnet run --project tools/Hunter.AssetGen -- export` writes the packed PNG sprite sheet and JSON metadata to `src/Hunter.Game/Assets/`. Both `preview` and `export` accept optional `--scale` and `--out` CLI flags to override `recipes.json` defaults.
