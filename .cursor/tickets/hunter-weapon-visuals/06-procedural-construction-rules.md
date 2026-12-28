# 06: Procedural pixel-art construction rules

**Type:** grilling
**Status:** resolved
**Blocked by:** 01, 02, 03

## Question

How should `tools/Hunter.AssetGen/` construct clean silhouettes, outlines, shading, and `idle`, `run`, `jump`, and `fall` animation frames from world-unit code recipes across adjustable `worldUnitsPerPixel` scales?

## Answer

- **Rasterization:** Use center-point sampling (`(px + 0.5) * worldUnitsPerPixel` inside each world-unit shape) with binary pixel coverage and no anti-aliasing.
- **Outlines and limb separation:** Rasterize all parts in painter's order, then apply a 1px `#090b10` exterior outline using 4-neighbor (cardinal) checks. Separate overlapping limbs (such as rear leg vs front leg) with darker rear-limb shading rather than internal black lines.
- **Directional shading:** Apply top-left edge highlights and bottom-right edge shadows to each part, with edge thickness scaling proportionally with `worldUnitsPerPixel` (`1` px at `2:1`).
- **Animation frame counts:** Export `idle` (2 frames), `run` (6 frames), `jump` (1 frame), and `fall` (1 frame).
- **Aiming arm and Weapon layering:** Omit the front aiming arm from **Hunter** body frames and export a `shoulderPivot` so `Hunter.Game` draws `body` -> `aiming arm` -> **Weapon**.

