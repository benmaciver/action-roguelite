using Hunter.Sim;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Hunter.Game;

internal struct Particle
{
    public float X, Y, VX, VY, Size;
    public int Ticks, MaxTicks;
    public Color Color;
}

internal readonly record struct BurstParams(
    float X,
    float Y,
    float DirX,
    float DirY,
    int Count,
    float Speed,
    float Size,
    int LifeTicks,
    Color Color);

/// <summary>Renders the world-space simulation state (terrain, portal, spawns, hunter, enemies, projectiles, particles).</summary>
internal static partial class GameRenderer
{
    const int GridStepTiles = 4;
    const int GridLineThickness = 2;
    const int OneWayHeight = 8;
    const int OneWayGlowPadding = 2;
    const int OneWayGlowHeight = 14;
    const int SolidTopEdgePx = 4;
    const int SolidSideEdgePx = 3;
    const int PortalFrameBorder = 4;
    const float SpawnTelegraphBaseSize = 42f;

    static readonly Color GridColor = new(20, 24, 40);
    static readonly Color SolidBodyColor = new(26, 30, 48);
    static readonly Color SolidEdgeColor = new(100, 165, 240);
    static readonly Color OneWayGlowColor = new(100, 225, 250);
    static readonly Color PortalOuterColor = new(70, 220, 255);
    static readonly Color PortalCoreColor = new(210, 250, 255);

    public static void DrawWorld(
        SpriteBatch batch,
        Texture2D pixel,
        HunterAssets hunterAssets,
        SimulationWorld world,
        ActionInput input,
        IReadOnlyList<HunterTrailSample> trail,
        IReadOnlyList<Particle> particles,
        int hitFxTicks,
        float stridePhase,
        float alpha)
    {
        var map = world.Map;
        DrawBackgroundGrid(batch, pixel, map);
        DrawTerrain(batch, pixel, map);

        if (world.IsPortalOpen)
            DrawPortal(batch, pixel, world.PortalPosition, world.TickCount);

        DrawPendingSpawns(batch, pixel, world.PendingSpawns);

        var hunter = world.Hunter;
        var interpX = MathHelper.Lerp(hunter.PrevX, hunter.X, alpha);
        var interpY = MathHelper.Lerp(hunter.PrevY, hunter.Y, alpha);

        var (aimX, aimY) = world.Aim;
        DrawHunterTrail(batch, hunterAssets, hunter, trail);
        DrawHunterBody(batch, hunterAssets, hunter, world.ActiveWeapon, world.MuzzleFlashTicks, world.TickCount, hitFxTicks, aimX, aimY, stridePhase, interpX, interpY);

        if (input.ActiveDevice is InputDeviceKind.Gamepad or InputDeviceKind.Touch)
            DrawGamepadReticle(batch, pixel, input.RingRadius, aimX, aimY, interpX, interpY);

        DrawEnemies(batch, pixel, world.Enemies, alpha);
        DrawParticles(batch, pixel, particles);
        DrawProjectiles(batch, pixel, world, alpha);
    }

    static void DrawBackgroundGrid(SpriteBatch batch, Texture2D pixel, TileMap map)
    {
        var worldW = map.Width * Tuning.TileSize;
        var worldH = map.Height * Tuning.TileSize;
        var step = Tuning.TileSize * GridStepTiles;

        for (var gridX = 0; gridX <= worldW; gridX += step)
            batch.Draw(pixel, new Rectangle(gridX, 0, GridLineThickness, worldH), GridColor);
        for (var gridY = 0; gridY <= worldH; gridY += step)
            batch.Draw(pixel, new Rectangle(0, gridY, worldW, GridLineThickness), GridColor);
    }

    static void DrawTerrain(SpriteBatch batch, Texture2D pixel, TileMap map)
    {
        var tileSize = Tuning.TileSize;
        for (var row = 0; row < map.Height; row++)
        {
            for (var col = 0; col < map.Width; col++)
            {
                var tile = map[col, row];
                if (tile == Tile.Empty) continue;

                var px = col * tileSize;
                var py = row * tileSize;
                if (tile == Tile.OneWay)
                {
                    batch.Draw(pixel, new Rectangle(px, py - OneWayGlowPadding, tileSize, OneWayGlowHeight), OneWayGlowColor * 0.25f);
                    batch.Draw(pixel, new Rectangle(px, py, tileSize, OneWayHeight), OneWayGlowColor);
                    continue;
                }

                batch.Draw(pixel, new Rectangle(px, py, tileSize, tileSize), SolidBodyColor);
                if (map[col, row - 1] != Tile.Solid)
                    batch.Draw(pixel, new Rectangle(px, py, tileSize, SolidTopEdgePx), SolidEdgeColor);
                if (map[col, row + 1] != Tile.Solid)
                    batch.Draw(pixel, new Rectangle(px, py + tileSize - SolidSideEdgePx, tileSize, SolidSideEdgePx), SolidEdgeColor * 0.55f);
                if (map[col - 1, row] != Tile.Solid)
                    batch.Draw(pixel, new Rectangle(px, py, SolidSideEdgePx, tileSize), SolidEdgeColor * 0.75f);
                if (map[col + 1, row] != Tile.Solid)
                    batch.Draw(pixel, new Rectangle(px + tileSize - SolidSideEdgePx, py, SolidSideEdgePx, tileSize), SolidEdgeColor * 0.75f);
            }
        }
    }

    static void DrawPortal(SpriteBatch batch, Texture2D pixel, (float X, float Y) portalPos, long tickCount)
    {
        var pulse = 0.85f + 0.15f * MathF.Sin(tickCount * 0.18f);
        var width = (int)(Tuning.PortalRadius * 2f);
        var height = (int)Tuning.PortalHeight;
        var left = (int)(portalPos.X - Tuning.PortalRadius);
        var top = (int)(portalPos.Y - Tuning.PortalHeight);

        batch.Draw(pixel, new Rectangle(left - 12, top - 12, width + 24, height + 16), PortalOuterColor * (0.22f * pulse));
        batch.Draw(pixel, new Rectangle(left, top, width, height), PortalOuterColor * (0.45f * pulse));
        var coreWidth = Math.Max(8, (int)(width * 0.5f * pulse));
        var coreLeft = (int)(portalPos.X - coreWidth / 2f);
        batch.Draw(pixel, new Rectangle(coreLeft, top + PortalFrameBorder, coreWidth, height - PortalFrameBorder * 2), PortalCoreColor * 0.9f);
        batch.Draw(pixel, new Rectangle(left, top, width, PortalFrameBorder), PortalCoreColor);
        batch.Draw(pixel, new Rectangle(left, top, PortalFrameBorder, height), PortalOuterColor);
        batch.Draw(pixel, new Rectangle(left + width - PortalFrameBorder, top, PortalFrameBorder, height), PortalOuterColor);
    }

    static void DrawPendingSpawns(SpriteBatch batch, Texture2D pixel, IReadOnlyList<PendingSpawn> pendingSpawns)
    {
        foreach (var pending in pendingSpawns)
        {
            var progress = 1f - Math.Clamp((float)pending.TicksRemaining / Tuning.SpawnTelegraphTicks, 0f, 1f);
            var tint = GetEnemyColor(pending.Kind);
            var height = GetEnemyHeight(pending.Kind);
            var center = new Vector2(pending.X, pending.Y - height / 2f);
            var boxSize = SpawnTelegraphBaseSize * (1.2f - 0.55f * progress);

            batch.Draw(pixel, new Vector2(center.X, center.Y - 120f * (1f - progress) * 0.5f), null,
                tint * (0.18f + 0.35f * progress), 0f, new Vector2(0.5f, 0.5f),
                new Vector2(6f, height + 140f * (1f - progress)), SpriteEffects.None, 0f);

            batch.Draw(pixel, center, null, tint * (0.35f + 0.55f * progress), MathF.PI * 0.25f + progress * 1.5f,
                new Vector2(0.5f, 0.5f), new Vector2(boxSize, boxSize), SpriteEffects.None, 0f);
            batch.Draw(pixel, center, null, Color.White * (0.5f + 0.5f * progress), 0f,
                new Vector2(0.5f, 0.5f), new Vector2(10f, 10f), SpriteEffects.None, 0f);
        }
    }
}
