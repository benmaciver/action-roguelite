# 07: Flow and combat feedback visuals

**Type:** grilling
**Status:** resolved
**Blocked by:** 02, 05

## Question

How should **Flow** aura/trail, red hit flash, invulnerability blink, muzzle flash, and weapon recoil integrate with the pre-rendered **Hunter** and **Weapon** sprites in `Hunter.Game`?

## Answer

- **Flow trail and aura (`Spectral Rainbow Cascade`):** Replace the flat `40x80` trail rectangles with Sandevistan-style stepped silhouette afterimages of the **Hunter** body sprite (cyan -> lime -> yellow -> magenta gradient, fading alpha by **Flow** level) plus a pulsing **Flow**-colored silhouette glow behind the **Hunter** when `Flow > 0.02f` (amplified at `IsMaxFlow`).
- **Red hit flash:** Generate a white-alpha mask texture from the baked sprite sheet at load time in `Hunter.Game` and draw it tinted `#ff3b3b` during `isHitFlash` (`hitFxTicks < 6`), avoiding custom shaders.
- **Invulnerability blink:** Keep the existing 4-tick `blinkOff` rule (`hitFxTicks >= 6 && (hitFxTicks / 4) % 2 == 1`) and hide the **Hunter** body, aiming arm, and **Weapon** together on "off" ticks.
- **Muzzle flash (`Directional Starburst`):** Replace the `28x28` cyan square at `MuzzleDistance = 50` with a yellow pixel-art `Directional Starburst` flash (`#fffbe0` core, `#ffd43b` flame, `#ff8c1a` tip, 2-tick decay) anchored at each **Weapon**'s baked `muzzlePoint`.
- **Weapon recoil:** Keep existing `Hunter.Sim` physics knockback (`ShotRecoil`) with no added visual **Weapon** kickback.
- **Prototype artifact:** Verified in `flow_muzzle_prototype.html` (Variant A: `Spectral Rainbow Cascade + Starburst`).
