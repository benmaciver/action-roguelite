# 09: Wave director and Wave clear

**Spec:** `.cursor/specs/vertical-slice.md`

**What to build:** Enemies spawn in telegraphed sub-waves around the hunter inside the generated room; spawn rate and tier weights scale with survival time; the Wave clears when all enemies are defeated. Spawns follow the Run seed.

**Blocked by:** 07 (Drone, Turret, Brute), 08 (Procedural Chunk generator and room)

**Status:** ready-for-agent

- [ ] Telegraphed sub-wave spawns appear around the hunter
- [ ] Spawn rate and tier scale with survival time
- [ ] Wave clear event fires when all enemies are gone
- [ ] Same seed and inputs give same spawns
