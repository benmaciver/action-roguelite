using Hunter.Sim;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Hunter.Game;

/// <summary>Renders the screen-space HUD, hit vignette, Upgrade Draft overlay, End screen, and Settings overlay.</summary>
internal static class GameOverlays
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
                DrawSettingsOverlay(batch, pixel, overlay.GetSettingsView(settings), settings);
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

    static void DrawUpgradeDraftOverlay(
        SpriteBatch batch,
        Texture2D pixel,
        SimulationWorld world,
        int draftIndex,
        bool hasTouchSelection,
        bool isTouchLocked)
    {
        const int centerX = CanvasViewport.CanvasWidth / 2;
        batch.Draw(pixel, new Rectangle(0, 0, CanvasViewport.CanvasWidth, CanvasViewport.CanvasHeight), Color.Black * 0.78f);

        PixelFont.DrawCentered(batch, pixel, "UPGRADE DRAFT", centerX, 170, 7, new Color(110, 230, 255));
        PixelFont.DrawCentered(batch, pixel, $"WAVE {world.WaveNumber} CLEARED - CHOOSE 1 MODIFIER", centerX, 250, 3, Color.White * 0.85f);

        var choices = world.DraftChoices;
        for (var i = 0; i < choices.Count; i++)
        {
            var kind = choices[i];
            var card = OverlayLayout.DraftCardRect(i);
            var rect = new Rectangle((int)card.X, (int)card.Y, (int)card.Width, (int)card.Height);
            var selected = i == draftIndex;
            var touchSelected = OperatingSystem.IsAndroid() && hasTouchSelection && selected;
            var groupColor = GetGroupColor(ModifierCatalog.GetGroup(kind));
            var borderColor = selected ? new Color(255, 225, 100) : groupColor * 0.7f;
            var borderPad = touchSelected ? 6 : 4;

            batch.Draw(pixel, new Rectangle(rect.X - borderPad, rect.Y - borderPad, rect.Width + borderPad * 2, rect.Height + borderPad * 2), borderColor);
            batch.Draw(pixel, rect, touchSelected ? new Color(36, 48, 78) : selected ? new Color(28, 36, 60) : new Color(18, 22, 38));
            batch.Draw(pixel, new Rectangle(rect.X, rect.Y, rect.Width, 8), groupColor);

            var cardCenterX = rect.X + rect.Width / 2;
            if (touchSelected)
                PixelFont.DrawCentered(batch, pixel, "SELECTED", cardCenterX, rect.Y + 26, 3, new Color(255, 225, 100));

            PixelFont.DrawCentered(batch, pixel, GetGroupLabel(ModifierCatalog.GetGroup(kind)), cardCenterX, rect.Y + 78, 3, groupColor);

            var (title, desc) = ModifierCatalog.GetDisplayText(kind);
            PixelFont.DrawCentered(batch, pixel, title, cardCenterX, rect.Y + 140, 4, Color.White);
            PixelFont.DrawCentered(batch, pixel, desc, cardCenterX, rect.Y + 195, 3, new Color(190, 215, 240));

            var stacks = world.GetModifierStacks(kind);
            PixelFont.DrawCentered(batch, pixel, $"STACKS: {stacks}", cardCenterX, rect.Y + 258, 3, new Color(255, 220, 120));
        }

        if (OperatingSystem.IsAndroid())
        {
            if (hasTouchSelection)
            {
                DrawButton(batch, pixel, OverlayLayout.DraftConfirmRect, "CONFIRM", new Color(120, 240, 170));
                PixelFont.DrawCentered(batch, pixel, "TAP CARD AGAIN OR CONFIRM", centerX, 810, 3, Color.White * 0.75f);
            }
            else
            {
                PixelFont.DrawCentered(batch, pixel,
                    isTouchLocked ? "CHOOSE A MODIFIER..." : "TAP A CARD TO SELECT",
                    centerX, 740, 3, Color.White * (isTouchLocked ? 0.45f : 0.75f));
            }
        }
        else
        {
            PixelFont.DrawCentered(batch, pixel, "[LEFT/RIGHT] CHOOSE   [ENTER/X] SELECT",
                centerX, 740, 3, Color.White * 0.75f);
        }
    }

    static void DrawEndScreen(
        SpriteBatch batch,
        Texture2D pixel,
        RunSummary summary,
        BestRunRecord? bestRun,
        bool isNewBest)
    {
        const int centerX = CanvasViewport.CanvasWidth / 2;
        batch.Draw(pixel, new Rectangle(0, 0, CanvasViewport.CanvasWidth, CanvasViewport.CanvasHeight), Color.Black * 0.72f);

        PixelFont.DrawCentered(batch, pixel, "RUN OVER", centerX, 220, 8, new Color(255, 100, 90));
        if (isNewBest)
            PixelFont.DrawCentered(batch, pixel, "NEW BEST RUN!", centerX, 300, 4, new Color(255, 225, 100));

        PixelFont.DrawCentered(batch, pixel, $"TIME: {FormatTime(summary.SurvivalTimeSeconds)}", centerX, 390, 5, Color.White);
        PixelFont.DrawCentered(batch, pixel, $"WAVES CLEARED: {summary.WavesCleared}", centerX, 460, 5, Color.White);
        PixelFont.DrawCentered(batch, pixel, $"SEED: {summary.Seed}", centerX, 530, 5, new Color(150, 220, 255));

        if (bestRun != null)
        {
            PixelFont.DrawCentered(batch, pixel,
                $"BEST: WAVES {bestRun.WavesCleared}   TIME {FormatTime(bestRun.SurvivalTimeSeconds)}",
                centerX, 620, 4, new Color(255, 220, 120));
        }

        if (OperatingSystem.IsAndroid())
        {
            DrawButton(batch, pixel, OverlayLayout.RunOverRestartRect, "RESTART", new Color(120, 240, 170));
            DrawButton(batch, pixel, OverlayLayout.RunOverSettingsRect, "SETTINGS", new Color(120, 220, 255));
        }
        else
        {
            PixelFont.DrawCentered(batch, pixel, "[R / ENTER] RESTART    [TAB] SETTINGS", centerX, 740, 4, new Color(180, 240, 255));
        }
    }

    static void DrawSettingsOverlay(
        SpriteBatch batch,
        Texture2D pixel,
        SettingsOverlayView view,
        GameSettings settings)
    {
        const int centerX = CanvasViewport.CanvasWidth / 2;
        batch.Draw(pixel, new Rectangle(0, 0, CanvasViewport.CanvasWidth, CanvasViewport.CanvasHeight), Color.Black * 0.8f);
        PixelFont.DrawCentered(batch, pixel, "SETTINGS", centerX, 180, 7, new Color(120, 220, 255));

        if (OperatingSystem.IsAndroid())
            DrawButton(batch, pixel, OverlayLayout.SettingsCloseRect, "CLOSE", new Color(255, 160, 120));

        for (var i = 0; i < view.Rows.Count; i++)
        {
            var row = view.Rows[i];
            var color = row.IsHighlighted ? new Color(255, 225, 100) : Color.White * 0.85f;
            PixelFont.DrawString(batch, pixel, row.Text, centerX - 340, 280 + i * 58, 4, color);

            if (i < 3)
            {
                var value = i switch
                {
                    0 => settings.MasterVolume,
                    1 => settings.SfxVolume,
                    _ => settings.MusicVolume,
                };
                DrawSlider(batch, pixel, OverlayLayout.SettingsSliderRect(i), value, row.IsHighlighted);
            }
        }

        if (view.NewRunConfirm.IsOpen)
        {
            var confirm = view.NewRunConfirm;
            PixelFont.DrawString(batch, pixel, "CONFIRM NEW RUN:", centerX - 340, 756, 4, new Color(255, 160, 120));
            PixelFont.DrawString(batch, pixel, confirm.CancelText, centerX + 68, 756, 4,
                confirm.IsCancelSelected ? new Color(255, 225, 100) : Color.White * 0.75f);
            PixelFont.DrawString(batch, pixel, confirm.ConfirmText, centerX + 284, 756, 4,
                confirm.IsConfirmSelected ? new Color(255, 225, 100) : Color.White * 0.75f);
        }

        PixelFont.DrawCentered(batch, pixel, view.HintText, centerX, 836, 3, Color.White * 0.7f);
    }

    static void DrawSlider(SpriteBatch batch, Texture2D pixel, OverlayRect rect, float value, bool highlighted)
    {
        var track = new Rectangle((int)rect.X, (int)(rect.Y + rect.Height * 0.35f), (int)rect.Width, (int)(rect.Height * 0.3f));
        batch.Draw(pixel, track, new Color(36, 44, 66));

        var clamped = Math.Clamp(value, 0f, 1f);
        var fillW = (int)MathF.Round(track.Width * clamped);
        var fillColor = highlighted ? new Color(255, 225, 100) : new Color(110, 220, 255);
        if (fillW > 0)
            batch.Draw(pixel, new Rectangle(track.X, track.Y, fillW, track.Height), fillColor);

        var knobX = track.X + fillW - 4;
        batch.Draw(pixel, new Rectangle(knobX, (int)rect.Y + 4, 8, (int)rect.Height - 8), Color.White);
    }

    static void DrawButton(SpriteBatch batch, Texture2D pixel, OverlayRect rect, string label, Color accent)
    {
        var box = new Rectangle((int)rect.X, (int)rect.Y, (int)rect.Width, (int)rect.Height);
        batch.Draw(pixel, new Rectangle(box.X - 2, box.Y - 2, box.Width + 4, box.Height + 4), accent * 0.75f);
        batch.Draw(pixel, box, new Color(20, 28, 46));
        PixelFont.DrawCentered(batch, pixel, label, box.X + box.Width / 2, box.Y + (box.Height - 21) / 2, 3, Color.White);
    }

    public static string FormatTime(float seconds)
    {
        var totalCentis = (int)MathF.Round(Math.Max(0f, seconds) * 100f);
        var mins = totalCentis / 6000;
        var secs = (totalCentis / 100) % 60;
        var centis = totalCentis % 100;
        return $"{mins:D2}:{secs:D2}.{centis:D2}";
    }

    static Color GetGroupColor(ModifierGroup group) => group switch
    {
        ModifierGroup.Weapon => new Color(255, 130, 90),
        ModifierGroup.Flow => new Color(90, 230, 255),
        ModifierGroup.Survival => new Color(100, 235, 140),
        ModifierGroup.Mobility => new Color(220, 140, 255),
        _ => Color.White,
    };

    static string GetGroupLabel(ModifierGroup group) => group switch
    {
        ModifierGroup.Weapon => "WEAPON",
        ModifierGroup.Flow => "FLOW",
        ModifierGroup.Survival => "SURVIVAL",
        ModifierGroup.Mobility => "MOBILITY",
        _ => "MODIFIER",
    };

    public static void DrawVirtualTouchControls(
        SpriteBatch batch,
        Texture2D pixel,
        VirtualTouchLayout layout,
        VirtualTouchState state)
    {
        DrawVirtualStick(batch, pixel, layout.LeftStick, state.LeftStickX, state.LeftStickY, state.LeftStickHeld, new Color(110, 220, 255));
        DrawVirtualStick(batch, pixel, layout.RightStick, state.RightStickX, state.RightStickY, state.RightStickHeld, new Color(255, 160, 110));
        DrawVirtualButton(batch, pixel, layout.JumpButton, "JUMP", state.JumpHeld, new Color(120, 240, 170));
        DrawVirtualButton(batch, pixel, layout.CycleWeaponButton, "WPN", state.CycleWeaponHeld, new Color(255, 220, 110));
        DrawVirtualButton(batch, pixel, layout.PauseButton, "MENU", false, new Color(180, 210, 255));
    }

    static void DrawVirtualStick(
        SpriteBatch batch,
        Texture2D pixel,
        TouchCircle stick,
        float stickX,
        float stickY,
        bool held,
        Color accent)
    {
        var baseAlpha = held ? 0.22f : 0.12f;
        var ringAlpha = held ? 0.7f : 0.4f;
        DrawFilledCircle(batch, pixel, stick.CenterX, stick.CenterY, stick.Radius, Color.Black * baseAlpha);
        DrawCircleRing(batch, pixel, stick.CenterX, stick.CenterY, stick.Radius, 3f, accent * ringAlpha);

        var knobRadius = stick.Radius * 0.36f;
        var knobX = stick.CenterX + stickX * stick.Radius * 0.6f;
        var knobY = stick.CenterY + stickY * stick.Radius * 0.6f;
        DrawFilledCircle(batch, pixel, knobX, knobY, knobRadius, accent * (held ? 0.65f : 0.32f));
    }

    static void DrawVirtualButton(
        SpriteBatch batch,
        Texture2D pixel,
        TouchCircle button,
        string label,
        bool held,
        Color accent)
    {
        DrawFilledCircle(batch, pixel, button.CenterX, button.CenterY, button.Radius, accent * (held ? 0.42f : 0.16f));
        DrawCircleRing(batch, pixel, button.CenterX, button.CenterY, button.Radius, 3f, accent * (held ? 0.9f : 0.5f));
        var textScale = Math.Clamp((int)MathF.Round(button.Radius / 20f), 2, 4);
        PixelFont.DrawCentered(batch, pixel, label, (int)button.CenterX, (int)(button.CenterY - textScale * 2.5f), textScale,
            Color.White * (held ? 0.95f : 0.75f));
    }

    static void DrawFilledCircle(SpriteBatch batch, Texture2D pixel, float cx, float cy, float radius, Color color)
    {
        var r = (int)MathF.Ceiling(radius);
        for (var dy = -r; dy <= r; dy += 2)
        {
            var halfW = MathF.Sqrt(Math.Max(0f, radius * radius - dy * dy));
            var w = (int)MathF.Round(halfW * 2f);
            if (w <= 0) continue;
            batch.Draw(pixel, new Rectangle((int)MathF.Round(cx - halfW), (int)MathF.Round(cy + dy), w, 2), color);
        }
    }

    static void DrawCircleRing(SpriteBatch batch, Texture2D pixel, float cx, float cy, float radius, float thickness, Color color)
    {
        const int segments = 28;
        var step = MathF.Tau / segments;
        var segLen = MathF.Tau * radius / segments + 1.5f;
        for (var i = 0; i < segments; i++)
        {
            var angle = i * step;
            var px = cx + MathF.Cos(angle) * radius;
            var py = cy + MathF.Sin(angle) * radius;
            batch.Draw(pixel, new Vector2(px, py), null, color, angle + MathF.PI * 0.5f,
                new Vector2(0.5f, 0.5f), new Vector2(segLen, thickness), SpriteEffects.None, 0f);
        }
    }
}
