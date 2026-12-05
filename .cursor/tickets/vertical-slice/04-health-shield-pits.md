# 04: Health, Shield, damage feedback, pit falls

**Spec:** `.cursor/specs/vertical-slice.md`

**What to build:** The hunter has Shield and Health. Shield recharges after a hit-free delay; Health reaching zero emits a Run-end event. Hits give red vignette, white flash, invulnerability blink, hit sound; no shake or hitstop. Falling in a pit deals minor damage and returns the hunter to safe ground.

**Blocked by:** 01 (Walking hunter in a tile room)

**Status:** ready-for-agent

- [ ] Shield absorbs damage first and recharges after the delay
- [ ] Health zero ends the Run (event emitted)
- [ ] Hit feedback shown without camera effects
- [ ] Pit fall deals minor damage and respawns on safe ground
- [ ] Covered by headless tests
