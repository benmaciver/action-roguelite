using Hunter.Sim;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Hunter.Game;

/// <summary>Renders the screen-space HUD, hit vignette, and modal overlay dispatch.</summary>
internal static partial class GameOverlays
{
    const int HudMarginX = 40;
    const int HudBarWidth = 300;
    const int HealthBarY = 40;
    const int HealthBarHeight = 16;
    const int ShieldBarY = 60;
    const int ShieldBarHeight = 10;
    const int FlowBarY = 74;
    const int FlowBarHeight = 10;

    const int VignetteDurationTicks = 30;
    const int VignetteBorderPx = 120;

    public static void DrawHudAndOverlays(
        SpriteBatch batch,
        Texture2D pixel,
        SimulationWorld world,
        int hitFxTicks,
        OverlayController overlay,
        GameSettings settings,
        RunSummary? endSummary,
        BestRunRecord? bestRun,
        bool isNewBest)
    {
        DrawHud(batch, pixel, world);
        DrawHitVignette(batch, pixel, hitFxTicks);

        switch (overlay.GetActiveOverlay(world.IsDraftOpen, world.IsRunOver))
        {
            case ActiveOverlay.UpgradeDraft:
                DrawUpgradeDraftOverlay(batch, pixel, world, overlay.DraftIndex, overlay.HasDraftTouchSelection, overlay.IsDraftTouchLocked);
                break;
            case ActiveOverlay.RunOver when endSummary.HasValue:
                DrawEndScreen(batch, pixel, endSummary.Value, bestRun, isNewBest);
                break;
            case ActiveOverlay.Settings:
                DrawSettingsOverlay(batch, pixel, overlay.GetSettingsView(settings));
                break;
        }
    }

    static int ScaledBarWidth(float currentMax, float baseMax, int maxWidthPx) =>
        baseMax > 0f && currentMax > 0f
            ? Math.Clamp((int)MathF.Round(HudBarWidth * (currentMax / baseMax)), 0, maxWidthPx)
            : 0;

    static void DrawHud(SpriteBatch batch, Texture2D pixel, SimulationWorld world)
    {
        const int maxBarWidth = CanvasViewport.CanvasWidth - HudMarginX * 2;
        var hunter = world.Hunter;

        void DrawBar(int y, int height, int width, float value, float currentMax, Color bg, Color fill)
        {
            var ratio = currentMax > 0f ? Math.Clamp(value / currentMax, 0f, 1f) : 0f;
            batch.Draw(pixel, new Rectangle(HudMarginX, y, width, height), bg);
            batch.Draw(pixel, new Rectangle(HudMarginX, y, (int)(width * ratio), height), fill);
        }

        DrawBar(HealthBarY, HealthBarHeight, ScaledBarWidth(world.MaxHealth, Tuning.MaxHealth, maxBarWidth), hunter.Health, world.MaxHealth, new Color(50, 20, 24), new Color(220, 60, 60));
        DrawBar(ShieldBarY, ShieldBarHeight, ScaledBarWidth(world.MaxShield, Tuning.MaxShield, maxBarWidth), hunter.Shield, world.MaxShield, new Color(20, 34, 54), new Color(80, 170, 255));

        var flowWidth = ScaledBarWidth(world.MaxFlow, Tuning.MaxFlow, maxBarWidth);
        var flowBarColor = hunter.IsMaxFlow
            ? Color.Lerp(new Color(255, 210, 70), Color.White, 0.5f + 0.5f * MathF.Sin(world.TickCount * 0.35f))
            : new Color(80, 230, 255);
        DrawBar(FlowBarY, FlowBarHeight, flowWidth, hunter.Flow, world.MaxFlow, new Color(30, 36, 56), flowBarColor);
        if (hunter.IsMaxFlow)
            batch.Draw(pixel, new Rectangle(HudMarginX - 2, FlowBarY - 2, flowWidth + 4, FlowBarHeight + 4), new Color(255, 235, 130) * 0.35f);

        PixelFont.DrawString(batch, pixel, $"WAVE {world.WaveNumber}   TIME {FormatTime(world.SurvivalTimeSeconds)}",
            HudMarginX, 98, 3, Color.White * 0.85f);
        DrawWeaponHud(batch, pixel, world);
        if (world.IsPortalOpen)
            PixelFont.DrawCentered(batch, pixel, "EXIT PORTAL OPEN - HEAD RIGHT", CanvasViewport.CanvasWidth / 2, 46, 3, new Color(120, 240, 255));
        if (!OperatingSystem.IsAndroid())
            PixelFont.DrawString(batch, pixel, "[TAB] SETTINGS", CanvasViewport.CanvasWidth - 310, 40, 3, Color.White * 0.65f);
    }

    static void DrawWeaponHud(SpriteBatch batch, Texture2D pixel, SimulationWorld world)
    {
        PixelFont.DrawString(batch, pixel, $"WEAPON: {world.ActiveWeaponName}", HudMarginX, 128, 3, new Color(110, 230, 255));

        const int slotY = 158;
        const int slotWidth = 66;
        const int slotHeight = 32;
        const int slotGap = 10;
        var slots = world.WeaponSlots;
        for (var i = 0; i < slots.Count; i++)
        {
            var slot = slots[i];
            var x = HudMarginX + i * (slotWidth + slotGap);
            var bgColor = slot.Equipped
                ? new Color(36, 72, 98)
                : slot.Unlocked
                    ? new Color(26, 32, 48)
                    : new Color(14, 16, 26);
            var borderColor = slot.Equipped
                ? new Color(110, 230, 255)
                : slot.Unlocked
                    ? new Color(110, 130, 165)
                    : new Color(45, 50, 70);
            var textColor = slot.Equipped
                ? Color.White
                : slot.Unlocked
                    ? Color.White * 0.8f
                    : Color.White * 0.28f;

            batch.Draw(pixel, new Rectangle(x - 2, slotY - 2, slotWidth + 4, slotHeight + 4), borderColor);
            batch.Draw(pixel, new Rectangle(x, slotY, slotWidth, slotHeight), bgColor);
            PixelFont.DrawCentered(batch, pixel, $"[{slot.SlotNumber}]", x + slotWidth / 2, slotY + 6, 3, textColor);
        }
    }

    static void DrawHitVignette(SpriteBatch batch, Texture2D pixel, int hitFxTicks)
    {
        if (hitFxTicks >= VignetteDurationTicks) return;
        var alpha = 0.5f * (1f - (float)hitFxTicks / VignetteDurationTicks);
        var red = new Color(200, 0, 0) * alpha;
        const int canvasW = CanvasViewport.CanvasWidth;
        const int canvasH = CanvasViewport.CanvasHeight;

        batch.Draw(pixel, new Rectangle(0, 0, canvasW, VignetteBorderPx), red);
        batch.Draw(pixel, new Rectangle(0, canvasH - VignetteBorderPx, canvasW, VignetteBorderPx), red);
        batch.Draw(pixel, new Rectangle(0, VignetteBorderPx, VignetteBorderPx, canvasH - 2 * VignetteBorderPx), red);
        batch.Draw(pixel, new Rectangle(canvasW - VignetteBorderPx, VignetteBorderPx, VignetteBorderPx, canvasH - 2 * VignetteBorderPx), red);
    }
}
