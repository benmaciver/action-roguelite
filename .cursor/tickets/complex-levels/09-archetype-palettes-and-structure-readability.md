# 09: Archetype visual palettes and structure readability

**Type:** grilling
**Status:** open
**Blocked by:** 02, 03

## Question

How should [`GameRenderer`](../../../src/Hunter.Game/GameRenderer.cs) differentiate the macro archetypes from [Level archetypes and Wave progression](./02-level-archetypes-and-wave-progression.md) with light palette variations and make every v1 structure from [Complex Level structure catalog](./03-complex-structure-catalog.md) readable at high **Flow** speed without a full art overhaul?

Resolve:
- Palette token set per archetype (background grid, solid fill/edges, **Air Platform** glow, accent tint) and contrast rules so the **Hunter**, enemies, and projectiles always pop.
- Visual language for each v1 structure: path rails/tracks for moving platforms, directional indicators for launch pads, telegraph states for crumbling surfaces and timed hazards.
- Depth/elevation readability cues inside tall 18–90 tile **Level**s.
