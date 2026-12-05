# 11: Run loop: end screen, restart, best run, settings

**Spec:** `.cursor/specs/vertical-slice.md`

**What to build:** Start a Run instantly; on Health zero show the end screen (survival time, cleared Waves, seed) and allow instant restart. Best run and settings (volume sliders, music toggle, windowed/borderless, VSync) persist as versioned JSON written atomically to the user-data folder.

**Blocked by:** 04 (Health, Shield, damage feedback, pit falls), 09 (Wave director and Wave clear)

**Status:** ready-for-agent

- [ ] Game starts directly into a Run
- [ ] End screen shows time, Waves cleared, seed
- [ ] Instant restart works
- [ ] Best run saved and loaded
- [ ] Settings saved and applied between sessions
- [ ] Round-trip, atomic write and version handling tested
