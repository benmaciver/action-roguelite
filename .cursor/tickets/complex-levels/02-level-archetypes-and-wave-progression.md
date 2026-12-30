# 02: Level archetypes and Wave progression

**Type:** grilling
**Status:** resolved
**Blocked by:** None

## Question

What distinct macro **Level** archetypes should exist so consecutive **Level**s feel structurally different, and how should **Wave** progression across a **Run** pace variety and complexity?

Resolve:
- The v1 catalog of **Level** archetypes (silhouettes, verticality profiles, arena vs traversal balance) and their canonical names in [GLOSSARY.md](../../../GLOSSARY.md).
- Anti-repetition and selection rules between consecutive **Level**s in a **Run**.
- How **Wave** number scales layout complexity, archetype variety, and introduction of complex structures across early, mid, and late **Run**s (and whether **Difficulty** interacts with this) — note that **Level** height (`18–90` tiles) is random and unrelated to **Wave** number per [Vertical topology and Chunk architecture](./01-vertical-topology-and-chunk-architecture.md).

## Answer

- **Canonical domain term and scope**: Standardized as **Archetype** in [GLOSSARY.md](../../../GLOSSARY.md) (`_Avoid_: Biome, theme, layout, template`). **Archetype**s govern **spatial architecture only** (seam openness, closed internal walls/dividers, **Air Platform** hatches vs open-air drops, `Arena` vs `Traversal` **Chunk** mix, bottom-row pit frequency, kinetic structure/hazard affinity) plus light visual palettes (settled in [Archetype visual palettes and structure readability](./09-archetype-palettes-and-structure-readability.md)). Enemy composition stays strictly in `WaveDirector`, **Difficulty** remains combat-only, and **Archetype** names stay internal (not displayed on the HUD).
- **V1 Archetype catalog** (`4` canonical **Archetype**s):
  1. **Crucible** (`1–5` rows) — *Open multi-tier combat decks*: `Arena`-heavy (~75%), open horizontal sightlines, **Air Platform** hatches on vertical seams, mostly solid bottom floor (minimal pits), light kinetic structures, low hazard density.
  2. **Gauntlet** (`1–5` rows) — *Airborne pit-crossing course*: `Traversal`-heavy (~65%), stepped horizontal elevation bands (`Low`/`Mid`/`High`), frequent bottom-row pits, strong affinity for floating **Air Platform** chains, moving platforms, and crumbling surfaces.
  3. **Bastion** (`1–5` rows) — *Partitioned cover fortress*: cover-heavy **Chunk**s, highest frequency of closed internal horizontal walls (on `2+` rows) and closed floor dividers forcing flanking loops, solid bottom floor, higher hazard affinity.
  4. **Spire** (`2–5` rows only) — *Vertical drop-wells & wall-kick chimneys*: high vertical seam openness preferring aligned **open-air holes** across stacked rows, column-splitting horizontal walls, strong affinity for launch/bounce pads and wall-kick climbs.
- **Height coupling, selection, and anti-repetition**:
  - Roll **Level** row count (`1..5`) uniformly first, **excluding the immediately previous Level's row count** (all `1..5` eligible on Wave 1) so every **Wave** transition shifts vertical scale while staying unrelated to **Wave** number.
  - Pick the **Archetype** **uniformly at random** from **Archetype**s eligible for the rolled row count and **Wave** stage, **excluding the immediately previous Level's Archetype** (no shuffle-bag; at `1` row, `3` **Archetype**s are eligible so at least `2` remain after exclusion; at `2–5` rows, all `4` are eligible).
  - **Within a Level**, duplicate **Chunk** recipes may appear adjacent to each other anywhere (horizontally or vertically; no within-**Level** **Chunk** anti-repetition constraint).
- **Wave progression (4-band complexity ramp)**:
  - **Wave 1 (Onboarding)**: **Crucible** only (across any rolled height `1–5` rows), zero hazards, zero crumbling surfaces, safe **Air Platform** hatches on all vertical seams, minimal closed internal walls, optional basic moving platforms / launch pads only.
  - **Waves 2–3 (Early expansion)**: Full height-eligible **Archetype** pool unlocked, introducing moving platforms, launch/bounce pads, stepped horizontal elevation bands, and occasional closed walls / open-air vertical drops (hazards and crumbling surfaces remain absent).
  - **Waves 4–6 (Mid ramp)**: Introduce crumbling surfaces and simple hazards; ramp kinetic structure density, combined kinetic setups, and closed horizontal/vertical dividers toward each **Archetype**'s target profile.
  - **Wave 7+ (Late ceiling)**: Full complexity ceiling and maximum kinetic structure/hazard budget for endless play.

**Related assets**:
- Added **Archetype** (`Crucible`, `Gauntlet`, `Bastion`, `Spire`) to [GLOSSARY.md](../../../GLOSSARY.md).
