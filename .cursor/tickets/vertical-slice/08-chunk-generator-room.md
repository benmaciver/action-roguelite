# 08: Procedural Chunk generator and room

**Spec:** `.cursor/specs/vertical-slice.md`

**What to build:** Seeded generation of arena and traversal Chunks (32×18 tiles, 60 px) with matching left/right anchors and a path-first approach; a headless reachability check using the real movement rules; failed Chunks regenerate. A room is 3 Chunks (96×18) with at least one arena Chunk and no adjacent arena Chunks sharing a variant. Same seed gives same layout.

**Blocked by:** 01 (Walking hunter in a tile room), 03 (Wall-kick, double jump, air recoil)

**Status:** ready-for-agent

- [ ] Rooms generate and are playable end to end
- [ ] Reachability check validates every Chunk; failures regenerate
- [ ] Many-seed test: reachability, anchors, ≥1 arena, no adjacent same variant
- [ ] Same seed reproduces layout
