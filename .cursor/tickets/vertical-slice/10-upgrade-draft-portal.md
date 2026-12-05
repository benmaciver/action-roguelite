# 10: Upgrade Draft, modifiers, exit portal

**Spec:** `.cursor/specs/vertical-slice.md`

**What to build:** After a Wave clear, the game pauses for an Upgrade Draft of 3 distinct choices from 12 stackable modifiers in four groups (weapon, Flow, survival, air recoil). Flow is frozen. Afterwards an exit portal opens at the room's right end and leads to the next room.

**Blocked by:** 05 (Flow meter), 09 (Wave director and Wave clear)

**Status:** ready-for-agent

- [ ] Draft shows 3 non-duplicate choices; simulation paused
- [ ] All 12 modifiers work and stack
- [ ] Flow frozen during draft and transition
- [ ] Portal appears after draft and loads the next Wave room
- [ ] Covered by headless tests
