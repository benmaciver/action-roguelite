# 07: Flow rainbow trail, Flow aura, red hit flash, and blink

**Spec:** .cursor/specs/hunter-weapon-visuals.md

**What to build:** Extend trail history to record active **Hunter** body frame index and `Facing` alongside `(X, Y)`. Render the Sandevistan-style `Spectral Rainbow Cascade` **Flow** trail and pulsing **Flow** silhouette aura (`IsMaxFlow` amplified) using the white-alpha mask, render the `#ff3b3b` red hit flash (`hitFxTicks < 6`) across **Hunter** body, aiming arm, and **Weapon**, and preserve the 4-tick `blinkOff` invulnerability blink hiding body, arm, and **Weapon** together.

**Blocked by:** 06: Equipped Weapon 360-degree aiming and muzzlePoint starburst

**Status:** ready-for-agent

- [ ] Trail history records active **Hunter** body frame index and `Facing` alongside `(X, Y)` and renders stepped silhouette afterimages tinted along a cyan -> lime -> yellow -> magenta gradient fading by trail age and **Flow**.
- [ ] When `Flow > 0.02f`, a pulsing **Flow** silhouette aura renders behind the **Hunter** using the white-alpha mask, amplified when `IsMaxFlow` is true.
- [ ] During `hitFxTicks < 6`, the white-alpha mask tinted `#ff3b3b` renders over **Hunter** body, aiming arm, and **Weapon**.
- [ ] During `hitFxTicks >= 6 && (hitFxTicks / 4) % 2 == 1`, **Hunter** body, aiming arm, and **Weapon** are hidden together.
