# 06: Equipped Weapon 360-degree aiming and muzzlePoint starburst

**Spec:** .cursor/specs/hunter-weapon-visuals.md

**What to build:** Render the equipped **Weapon** (`Pulse Rifle`, `Shotgun`, `Railgun`, or `Grenade Launcher`) layered over the aiming arm and rotated continuously by `AimAngle` around `shoulderPivot`, flipping the **Weapon** sprite vertically when `Facing` is negative so it stays upright. Anchor the baked `Directional Starburst` muzzle flash (2-tick decay) at the drawn **Weapon**'s rotated `muzzlePoint`, with pure testable helpers and xUnit tests for flip and `muzzlePoint` transform math.

**Blocked by:** 04: Four Weapon silhouettes and Directional Starburst muzzle flash, 05: Game asset loading and Hunter pose rendering

**Status:** ready-for-agent

- [ ] `GameRenderer` draws the active `WeaponKind` sprite layered over the aiming arm around `shoulderPivot`, rotated by `AimAngle`.
- [ ] Equipped **Weapon** flips vertically when `Facing` is negative so it never appears upside down.
- [ ] `Directional Starburst` muzzle flash renders at the drawn **Weapon**'s rotated `muzzlePoint` during active muzzle flash ticks without changing `Hunter.Sim` `MuzzleDistance` or `ShotRecoil`.
- [ ] Pure helper math for negative `Facing` weapon flip and rotated `muzzlePoint` calculation is covered by xUnit `[Theory]` tests.
