# 01: Generator location and output format

**Type:** grilling
**Status:** resolved
**Blocked by:** None

## Question

Where should the offline procedural pixel-art generator live (a tool project in this repo or a separate repo), and what baked asset format (PNG files, sprite sheet, or atlas plus metadata) should it export for `Hunter.Game`?

## Answer

- **Generator location:** A standalone .NET 8 C# console project at `tools/Hunter.AssetGen/` in this repository, kept separate from `GameFromScratch.sln` so solution builds and `scripts/check.sh` stay focused on the game and tests. It references `Hunter.Sim` for `HunterPose` and `WeaponKind` and runs via `dotnet run --project tools/Hunter.AssetGen`.
- **Baked asset format:** One packed PNG sprite sheet plus a JSON metadata file (recording frame rectangles, pivot points, and animation tags), loaded by `Hunter.Game` via `Texture2D.FromStream`.
- **Asset workflow:** Commit the baked PNG and JSON files under `src/Hunter.Game/Assets/` and regenerate them manually when recipes change.
