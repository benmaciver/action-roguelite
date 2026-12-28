# 05: Color palette and weapon silhouettes

**Type:** prototype
**Status:** resolved
**Blocked by:** 02, 03

## Question

Which color palette, shading rules, and distinct silhouettes for the **Hunter** and the four **Weapon**s (`Pulse Rifle`, `Shotgun`, `Railgun`, `Grenade Launcher`) produce the desired retro pixelated look?

## Answer

- **Direction (`Commando Bandana`):** Classic action-hero **Hunter** with primary-black military **Weapon**s, rendered with a 1px dark outline (`#090b10`) and 3-tone shading so dark gear separates cleanly from the `#0d101b` arena background.
- **Hunter palette and silhouette:**
  - Headgear: Crimson red bandana with trailing tail (`#e84545` highlight, `#992228` shadow) and dark tactical shades with cyan glint (`#182436` / `#64e1fa`).
  - Torso & arms: Olive tactical vest (`#6b8252` / `#4c5f3a` / `#2d3922`), exposed skin (`#f0be90` / `#c28658`), and black tactical gloves (`#242934`).
  - Legs & boots: Dark slate cargo pants (`#3d4758` / `#232934`) and matte-black combat boots (`#242934` / `#13161d`).
- **Weapon palette and silhouettes (primary black `#242934` / `#13161d` with `#5b677a` steel edge highlights):**
  - `Pulse Rifle` (~`38x14` wu): Black tactical carbine (top Picatinny rail, holo optic with `#58e4ff` lens glint, curved magazine, muzzle brake).
  - `Shotgun` (~`44x14` wu, extended from `03`'s `32x14` estimate): Long black tactical pump-action shotgun (full stock, long barrel, full-length underbarrel tube, ribbed pump forend).
  - `Railgun` (~`50x16` wu): Long black anti-materiel sniper railgun (long scope, twin magnetic rails, `#f060d0` coil slit, heavy muzzle brake).
  - `Grenade Launcher` (~`36x16` wu): Black rotary MGL-style drum launcher (6-shot cylinder drum, wide 40mm barrel, vertical foregrip).
- **Hit flash:** Damage hit flash renders **red** (`#ff3b3b`) rather than white.
- **Prototype artifact:** Verified in `hunter_weapon_prototype.html` (Variant A: `Commando Bandana`).

