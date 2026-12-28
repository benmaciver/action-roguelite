# 05: Game asset loading and Hunter pose rendering

**Spec:** .cursor/specs/hunter-weapon-visuals.md

**What to build:** Configure `Hunter.Game` to package the baked sprite sheet and metadata (`PreserveNewest`), load them at startup (failing fast if missing or invalid), generate a load-time white-alpha silhouette mask texture, and render the **Hunter** body (`idle`, `run`, `jump`, `fall` mapped from `HunterPose` via pure testable helpers) and aiming arm rotated around `shoulderPivot` under `SamplerState.PointClamp` scaled by `drawScale`, without modifying `Hunter.Sim` physics.

**Blocked by:** 03: Commando Bandana Hunter body frames and aiming arm

**Status:** ready-for-agent

- [ ] Baked sprite sheet PNG and JSON metadata are packaged with `Hunter.Game` (`PreserveNewest`) and loaded at startup with fail-fast validation.
- [ ] Load-time white-alpha silhouette mask texture is generated from the baked sprite sheet.
- [ ] Pure pose-to-frame mapping selects `jump` (`!Grounded && VY < 0`), `fall` (`!Grounded && VY >= 0`), 6-frame `run` (`Grounded && |VX| > 20` via `StridePhase`), and 2-frame `idle` (`Grounded && |VX| <= 20` on a 20-tick timer), and mirrors horizontally on negative `Facing`.
- [ ] `GameRenderer` draws the **Hunter** body and aiming arm under `SamplerState.PointClamp` scaled by `drawScale`, and xUnit `[Theory]` tests cover all pose-to-frame cases.
