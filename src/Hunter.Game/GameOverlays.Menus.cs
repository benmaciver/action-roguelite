using Hunter.Sim;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Hunter.Game;

internal static partial class GameOverlays
{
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

    static void DrawSettingsOverlay(SpriteBatch batch, Texture2D pixel, SettingsOverlayView view)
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

            if (row.SliderValue.HasValue)
                DrawSlider(batch, pixel, OverlayLayout.SettingsSliderRect(i), row.SliderValue.Value, row.IsHighlighted);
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
}
