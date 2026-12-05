# 05: Flow meter

**Spec:** `.cursor/specs/vertical-slice.md`

**What to build:** Flow fills 0–100% from speed, wall-kicks and airtime, decays when stopped, loses a little on hit, and can be frozen. It scales weapon damage and reload speed. HUD bar, a 100% cue, and glow, shot pitch/volume and trail length scale with Flow.

**Blocked by:** 03 (Wall-kick, double jump, air recoil), 04 (Health, Shield, damage feedback, pit falls)

**Status:** ready-for-agent

- [ ] Flow rises with speed, wall-kicks, airtime and decays when still
- [ ] Damage and reload scale with Flow
- [ ] Hit causes small Flow loss
- [ ] Freeze hook holds Flow constant
- [ ] HUD bar and 100% cue visible; glow/pitch/trail scale
- [ ] Covered by headless tests
