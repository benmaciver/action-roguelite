# Uniform 2D Chunk grid with decoupled seam contracts

To expand **Level**s from `96 × 18` to a random `18`–`90` tile vertical range without locking stacked **Chunk**s into repeated vertical pairs, every **Level** is assembled as a uniform `3 × R` grid (`R ∈ {1..5}`) of `32 × 18` **Chunk**s where a **Level**-level topology pass decides open vs closed borders and enforces standardized seam geometry across them. Internal vertical borders between stacked **Chunk**s open 1–2 of 3 fixed slots (**Left**, **Center**, **Right** — defaulting to **Air Platform** hatches with some open-air holes), bottom-row **Chunk**s remain exempt on their bottom edge for ground/pit layouts, and internal horizontal borders use 3 elevation bands (**Low**, **Mid**, **High**) with optional closed walls on multi-row **Level**s while preserving looped connectivity.

## Considered Options

- **Tall single-row column Chunks (`3 × 1` at `32 × 18..90`)**: Avoids horizontal slice seams inside each column, but forces every recipe to author up to 5× vertical space, discards direct reuse of `32 × 18` recipes, and sharply limits upper/lower mix-and-match variety.
- **2D `32 × 18` grid with multi-cell (`1 × 2` / `1 × 3`) vertical setpieces**: Enables uninterrupted multi-row setpieces, at the cost of grid-packing complexity and extra recipe contracts that standardized 3-slot vertical openings largely cover.
- **Recipe-owned vertical openings**: Lets each **Chunk** choose its own hole coordinates, but constrains stacking to pre-matched vertical pairs, hurting **Level** variety.

## Consequences

- Any **Chunk** recipe can stack cleanly above or below any other **Chunk** across all 5 **Level** heights (`18, 36, 54, 72, 90` tiles) as long as it honors the 3-slot vertical and 3-band horizontal seam contracts.
- Bottom-row **Chunk**s keep free-form bottom floors and selective bottomless pits; pit safe-ground tracking must record only static solid tiles so multi-story falls never respawn the **Hunter** onto **Air Platform**s, moving platforms, or crumbling surfaces.
- Reachability validation (`ChunkReachability`) and enemy navigation must handle 2D multi-story traversal (upward climbs, drop-through hatches, and looped routing around closed internal walls) rather than a single left-to-right `anchorRow`.
