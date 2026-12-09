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

    const int DraftCardWidth = 440;
    const int DraftCardHeight = 320;
    const int DraftCardGap = 50;
    const int DraftCardTopY = 340;

    public static Rectangle GetDraftCardRect(int index)
    {
        const int totalWidth = DraftCardWidth * 3 + DraftCardGap * 2;
        const int startX = (CanvasViewport.CanvasWidth - totalWidth) / 2;
        return new Rectangle(startX + index * (DraftCardWidth + DraftCardGap), DraftCardTopY, DraftCardWidth, DraftCardHeight);
    }

    public static void DrawHudAndOverlays(
        SpriteBatch batch,
        Texture2D pixel,
        SimulationWorld world,
        int hitFxTicks,
        bool showSettings,
        int settingsIndex,
        NewRunConfirmState newRunConfirm,
        GameSettings settings,
        int draftIndex,
        RunSummary? endSummary,
        BestRunRecord? bestRun,
        bool isNewBest,
        InputDeviceKind activeDevice)
    {
        DrawHud(batch, pixel, world, activeDevice);
        DrawHitVignette(batch, pixel, hitFxTicks);

        if (world.IsDraftOpen && !showSettings)
            DrawUpgradeDraftOverlay(batch, pixel, world, draftIndex, activeDevice);
        else if (world.IsRunOver && endSummary.HasValue && !showSettings)
            DrawEndScreen(batch, pixel, endSummary.Value, bestRun, isNewBest, activeDevice);

        if (showSettings)
            DrawSettingsOverlay(batch, pixel, settings, settingsIndex, newRunConfirm, activeDevice);
    }

    static int ScaledBarWidth(float currentMax, float baseMax, int maxWidthPx) =>
        baseMax > 0f && currentMax > 0f
            ? Math.Clamp((int)MathF.Round(HudBarWidth * (currentMax / baseMax)), 0, maxWidthPx)
            : 0;

    static void DrawHud(SpriteBatch batch, Texture2D pixel, SimulationWorld world, InputDeviceKind activeDevice)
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
        PixelFont.DrawString(batch, pixel, UiPrompts.HudSettings(activeDevice), CanvasViewport.CanvasWidth - 310, 40, 3, Color.White * 0.65f);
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

    static void DrawUpgradeDraftOverlay(SpriteBatch batch, Texture2D pixel, SimulationWorld world, int draftIndex, InputDeviceKind activeDevice)
    {
        const int centerX = CanvasViewport.CanvasWidth / 2;
        batch.Draw(pixel, new Rectangle(0, 0, CanvasViewport.CanvasWidth, CanvasViewport.CanvasHeight), Color.Black * 0.78f);

        PixelFont.DrawCentered(batch, pixel, "UPGRADE DRAFT", centerX, 170, 7, new Color(110, 230, 255));
        PixelFont.DrawCentered(batch, pixel, $"WAVE {world.WaveNumber} CLEARED - CHOOSE 1 MODIFIER", centerX, 250, 3, Color.White * 0.85f);

        var choices = world.DraftChoices;
        for (var i = 0; i < choices.Count; i++)
        {
            var kind = choices[i];
            var rect = GetDraftCardRect(i);
            var selected = i == draftIndex;
            var groupColor = GetGroupColor(ModifierCatalog.GetGroup(kind));
            var borderColor = selected ? new Color(255, 225, 100) : groupColor * 0.7f;

            batch.Draw(pixel, new Rectangle(rect.X - 4, rect.Y - 4, rect.Width + 8, rect.Height + 8), borderColor);
            batch.Draw(pixel, rect, selected ? new Color(28, 36, 60) : new Color(18, 22, 38));
            batch.Draw(pixel, new Rectangle(rect.X, rect.Y, rect.Width, 8), groupColor);

            var cardCenterX = rect.X + rect.Width / 2;
            PixelFont.DrawCentered(batch, pixel, $"[{i + 1}]", cardCenterX, rect.Y + 28, 4, selected ? new Color(255, 225, 100) : Color.White * 0.7f);
            PixelFont.DrawCentered(batch, pixel, GetGroupLabel(ModifierCatalog.GetGroup(kind)), cardCenterX, rect.Y + 78, 3, groupColor);

            var (title, desc) = GetModifierText(kind);
            PixelFont.DrawCentered(batch, pixel, title, cardCenterX, rect.Y + 140, 4, Color.White);
            PixelFont.DrawCentered(batch, pixel, desc, cardCenterX, rect.Y + 195, 3, new Color(190, 215, 240));

            var stacks = world.GetModifierStacks(kind);
            PixelFont.DrawCentered(batch, pixel, $"STACKS: {stacks}", cardCenterX, rect.Y + 258, 3, new Color(255, 220, 120));
        }

        PixelFont.DrawCentered(batch, pixel, UiPrompts.UpgradeDraft(activeDevice),
            centerX, 740, 3, Color.White * 0.75f);
    }

    static void DrawEndScreen(
        SpriteBatch batch,
        Texture2D pixel,
        RunSummary summary,
        BestRunRecord? bestRun,
        bool isNewBest,
        InputDeviceKind activeDevice)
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

        PixelFont.DrawCentered(batch, pixel, UiPrompts.EndOfRun(activeDevice), centerX, 740, 4, new Color(180, 240, 255));
    }

    static void DrawSettingsOverlay(
        SpriteBatch batch,
        Texture2D pixel,
        GameSettings settings,
        int settingsIndex,
        NewRunConfirmState newRunConfirm,
        InputDeviceKind activeDevice)
    {
        const int centerX = CanvasViewport.CanvasWidth / 2;
        batch.Draw(pixel, new Rectangle(0, 0, CanvasViewport.CanvasWidth, CanvasViewport.CanvasHeight), Color.Black * 0.8f);
        PixelFont.DrawCentered(batch, pixel, "SETTINGS", centerX, 180, 7, new Color(120, 220, 255));

        string[] rows =
        {
            $"MASTER VOLUME: {(int)MathF.Round(settings.MasterVolume * 100)}%",
            $"SFX VOLUME:    {(int)MathF.Round(settings.SfxVolume * 100)}%",
            $"MUSIC VOLUME:  {(int)MathF.Round(settings.MusicVolume * 100)}%",
            $"MUSIC:         {(settings.MusicEnabled ? "ON" : "OFF")}",
            $"DISPLAY:       {(settings.WindowMode == WindowMode.BorderlessFullscreen ? "BORDERLESS" : "WINDOWED")}",
            $"VSYNC:         {(settings.VSync ? "ON" : "OFF")}",
            $"DIFFICULTY:    {settings.Difficulty.ToString().ToUpperInvariant()}",
            "START NEW RUN",
        };

        for (var i = 0; i < rows.Length; i++)
        {
            var selected = i == settingsIndex && !newRunConfirm.IsOpen;
            var color = selected ? new Color(255, 225, 100) : Color.White * 0.85f;
            var prefix = i == settingsIndex ? "> " : "  ";
            PixelFont.DrawString(batch, pixel, prefix + rows[i], centerX - 340, 280 + i * 58, 4, color);
        }

        if (newRunConfirm.IsOpen)
        {
            var cancelSelected = !newRunConfirm.IsConfirmSelected;
            var cancelText = cancelSelected ? "> CANCEL" : "  CANCEL";
            var confirmText = newRunConfirm.IsConfirmSelected ? "> CONFIRM" : "  CONFIRM";
            PixelFont.DrawString(batch, pixel, "CONFIRM NEW RUN:", centerX - 340, 756, 4, new Color(255, 160, 120));
            PixelFont.DrawString(batch, pixel, cancelText, centerX + 68, 756, 4,
                cancelSelected ? new Color(255, 225, 100) : Color.White * 0.75f);
            PixelFont.DrawString(batch, pixel, confirmText, centerX + 284, 756, 4,
                newRunConfirm.IsConfirmSelected ? new Color(255, 225, 100) : Color.White * 0.75f);
        }

        var hint = UiPrompts.Settings(activeDevice, newRunConfirm.IsOpen);
        PixelFont.DrawCentered(batch, pixel, hint, centerX, 836, 3, Color.White * 0.7f);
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

    static (string Title, string Description) GetModifierText(ModifierKind kind)
    {
        if (ModifierCatalog.TryGetWeaponTarget(kind, out var weapon))
            return GetWeaponModifierText(weapon, kind);

        return kind switch
        {
            ModifierKind.UnlockShotgun => ("SHOTGUN", "UNLOCK SPREAD WEAPON"),
            ModifierKind.UnlockGrenadeLauncher => ("GRENADE LAUNCHER", "UNLOCK WEAPON"),
            ModifierKind.FlowGainRate => ("MOMENTUM", "6% FLOW GAIN"),
            ModifierKind.FlowDecayReduction => ("INERTIA", "6% LESS DECAY"),
            ModifierKind.FlowMaxBonus => ("PEAK SURGE", "MAX FLOW BONUS"),
            ModifierKind.ShieldRecharge => ("CAPACITOR", "6% SHIELD REGEN"),
            ModifierKind.ShieldCapacity => ("AEGIS CELL", "9 MAX SHIELD"),
            ModifierKind.HealthRestoreOnWaveClear => ("NANOREPAIR", "9 HP PER WAVE"),
            ModifierKind.HealthCapacity => ("VITALITY CORE", "9 MAX HEALTH"),
            ModifierKind.WallKickResetWindow => ("GRIP PADS", "WALL GRACE WINDOW"),
            ModifierKind.DoubleJumpHeight => ("JET BOOTS", "6% DOUBLE JUMP"),
            ModifierKind.UnlockRailgun => ("RAILGUN", "PIERCING SLUG"),
            _ => ("MODIFIER", "STACKABLE BONUS"),
        };
    }

    static (string Title, string Description) GetWeaponModifierText(WeaponKind weapon, ModifierKind kind)
    {
        var (titlePrefix, descPrefix) = weapon switch
        {
            WeaponKind.PulseRifle => ("PULSE", "PULSE RIFLE"),
            WeaponKind.Shotgun => ("SHOTGUN", "SHOTGUN"),
            WeaponKind.Railgun => ("RAILGUN", "RAILGUN"),
            WeaponKind.GrenadeLauncher => ("GRENADE", "LAUNCHER"),
            _ => ("WEAPON", "WEAPON"),
        };
        var spec = WeaponCatalog.GetSpec(weapon);
        if (kind == spec.DamageModifier)
            return ($"{titlePrefix} DAMAGE", $"{descPrefix} 6% DMG");
        if (kind == spec.FireRateModifier)
            return ($"{titlePrefix} RATE", $"{descPrefix} 6% RATE");
        return ($"{titlePrefix} VELOCITY", $"{descPrefix} 6% SPD");
    }
}
