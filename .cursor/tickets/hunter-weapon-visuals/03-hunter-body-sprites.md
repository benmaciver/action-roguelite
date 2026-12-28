# 03: Commando Bandana Hunter body frames and aiming arm

**Spec:** .cursor/specs/hunter-weapon-visuals.md

**What to build:** Implement the `Commando Bandana` **Hunter** recipe and procedural shape builders for right-facing full-body animation sets (`idle`: 2 frames, `run`: 6 frames, `jump`: 1 frame, `fall`: 1 frame) plus the separate aiming arm sprite and `shoulderPivot` coordinate. Fit the standing silhouette within `40x80` world units centered in `48x84` world-unit padded frames anchored at bottom-center, using darker rear-limb shading to separate overlapping limbs, and export them into the packed sprite sheet and metadata.

**Blocked by:** 01: Standalone asset generator and export pipeline

**Status:** ready-for-agent

- [ ] `export` produces `idle` (2 frames), `run` (6 frames), `jump` (1 frame), `fall` (1 frame), and the aiming arm sprite with `shoulderPivot` metadata.
- [ ] All **Hunter** body frames use the `Commando Bandana` palette (crimson headband with tail, dark tactical shades with cyan glint, olive vest, skin, gloves, dark slate cargo pants, matte-black boots) and darker rear-limb shading.
- [ ] Frames fit within `48x84` world-unit padded bounds with no clipped `#090b10` exterior outlines on canvas borders.
- [ ] Automated tests verify frame counts, `shoulderPivot`, palette/outline color integrity, and `worldUnitsPerPixel` scaling.
