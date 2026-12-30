# 01: Vertical topology and Chunk architecture

**Type:** grilling
**Status:** resolved
**Blocked by:** None

## Question

How should a 96-tile-wide **Level** grow to roughly 2x–3x its current 18-tile height (target 36–54 tiles)?

Resolve:
- Exact height range (fixed height vs per-**Level** varied height within 36–54 tiles).
- **Chunk** architecture: taller single-row **Chunk**s (e.g. 3x1 at 32x36–54), a 2D **Chunk** grid (e.g. 3x2 or 3x3 at 32x18), or another modular structure.
- Seam and anchor rules between **Chunk**s, including elevation shifts and vertical openings.
- Spawn and **Portal** placement rules when both can occupy varied elevations.
- Bottom-of-**Level** pit and safe-ground respawn behavior in multi-story layouts.

## Answer

- **Level dimensions and height variation**: **Level**s remain `96` tiles wide (`3` columns of `32`-tile **Chunk**s) and expand to a **random height from `18` to `90` tiles** in `18`-tile steps (`18, 36, 54, 72, or 90` tiles — `1` to `5` rows of **Chunk**s). Height is chosen randomly per **Level** and is **unrelated to Wave number**.
- **Chunk architecture and grid connectivity**: Uniform 2D grid of `32 × 18` **Chunk**s (`3 × R`, `R ∈ {1..5}`). Every cell in the grid is active and playable (no sealed void cells). Multi-row **Level**s (`R >= 2`) maintain **looped connectivity** (a spanning tree plus extra open borders) so the **Hunter** has alternate routes and no dead-end traps.
- **Vertical seams (between stacked Chunks only)**:
  - Decided at the **Level** topology layer as **open** or **closed** (solid floor divider) for every internal border between an upper **Chunk** and a lower **Chunk**.
  - Each open vertical border opens **1 or 2 of 3 fixed horizontal slots** across the 32-tile width (**Left**, **Center**, **Right**, each ~6–8 tiles wide). Both neighboring **Chunk**s honor these slots so **any** upper **Chunk** can stack on **any** lower **Chunk** without fixed vertical pairs.
  - Open vertical slots **default to drop-through Air Platform hatches** (so the **Hunter**, **Walker**s, and **Brute**s can cross horizontally, jump up through from below, or drop through) while allowing **pure open-air holes** on some seams for fast vertical drops.
  - **Bottom-row (ground) Chunks are exempt on their bottom edge** — they sit above the bottom-of-**Level** boundary, not another **Chunk**, and freely use normal floors and selective pits. **Top-row Chunks** sit under the implicit solid ceiling (`row < 0`) with no top vertical openings.
- **Horizontal seams (between side-by-side Chunks)**:
  - Each open left-right border picks one of **3 height bands** inside the 18-tile **Chunk** (**Low**, **Mid**, or **High**, e.g., ~rows 15, 10, 5) with a solid landing lip and clear headroom on both sides, letting a **Chunk** step up or down from left to right.
  - On multi-row **Level**s (`R >= 2`), occasional left-right borders may be **closed** (solid walls) to encourage vertical routing around them while preserving looped connectivity. On single-row **Level**s (`R == 1`), horizontal borders stay open.
- **Spawn and Portal placement**: Both are placed at **Level** generation on distinct guaranteed **static solid landing pads** (≥ 3 tiles wide, ≥ 3 tiles clear headroom, never overhanging a pit). Both may occupy any row and horizontal position in the `3 × R` grid; **no minimum separation distance is required** because the **Portal** only opens after all **Wave** enemies are defeated.
- **Bottom-of-Level pits and safe-ground respawn**: Selective bottomless pits remain on the **bottom row only** (most bottom-row **Chunk**s provide solid floors so falls from upper rows land in lower combat space rather than instant pit damage). Falling past `(Height + 1) * TileSize` deals `PitDamage` and respawns the **Hunter** on the **last static solid ground tile touched** (never **Air Platform**s, moving platforms, or crumbling surfaces; initialized to spawn), even if that tile is on a higher row.

**Related assets**:
- Updated **Chunk** in [GLOSSARY.md](../../../GLOSSARY.md).
- Recorded architecture decision in [0002-2d-chunk-grid-and-seam-contract.md](../../../docs/adr/0002-2d-chunk-grid-and-seam-contract.md).
