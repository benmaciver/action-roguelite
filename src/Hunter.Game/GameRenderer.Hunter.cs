using Hunter.Sim;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Hunter.Game;

internal static partial class GameRenderer
{
    const int HunterHitFlashTicks = 6;
    const int HunterBlinkPeriodTicks = 4;

    static readonly Color HitFlashColor = new(255, 59, 59);
    static readonly Color MaxFlowColor = new(255, 230, 110);
    static readonly Color NormalFlowColor = new(90, 220, 255);

    static void DrawHunterTrail(SpriteBatch batch, HunterAssets hunterAssets, HunterState hunter, IReadOnlyList<HunterTrailSample> trail)
    {
        var visibleCount = FlowVisuals.ComputeVisibleTrailCount(hunter.Flow, trail.Count, HunterGame.MaxTrail);
        if (visibleCount <= 0) return;

        var trailStart = trail.Count - visibleCount;
        var metadata = hunterAssets.Metadata;
        var drawScale = metadata.DrawScale;
        var bodyOrigin = new Vector2(metadata.Hunter.FrameWidth / 2f, metadata.Hunter.FrameHeight);

        for (var i = 0; i < visibleCount; i++)
            DrawTrailSample(batch, hunterAssets, trail[trailStart + i], i, visibleCount, hunter.Flow, bodyOrigin, drawScale);
    }

    static void DrawTrailSample(
        SpriteBatch batch,
        HunterAssets hunterAssets,
        HunterTrailSample sample,
        int indexInVisible,
        int visibleCount,
        float flow,
        Vector2 bodyOrigin,
        float drawScale)
    {
        var style = FlowVisuals.ComputeTrailStep(indexInVisible, visibleCount, flow);
        var frame = hunterAssets.GetHunterBodyFrame(sample.Selection);
        var effects = ToHorizontalEffects(sample.Selection.MirrorHorizontally);
        var tint = new Color(style.R, style.G, style.B) * style.Alpha;

        batch.Draw(hunterAssets.MaskTexture, new Vector2(sample.X, sample.Y), frame, tint, 0f, bodyOrigin, drawScale, effects, 0f);
    }

    static void DrawHunterBody(
        SpriteBatch batch,
        HunterAssets hunterAssets,
        HunterState hunter,
        WeaponKind activeWeapon,
        int muzzleFlashTicks,
        long tickCount,
        int hitFxTicks,
        float aimX,
        float aimY,
        float stridePhase,
        float x,
        float y)
    {
        var pose = HunterPose.Compute(hunter.Grounded, hunter.VX, hunter.VY, aimX, aimY, stridePhase);
        var selection = HunterSpritePose.Select(hunter.Grounded, hunter.VX, hunter.VY, stridePhase, tickCount, pose.Facing);

        var metadata = hunterAssets.Metadata;
        var drawScale = metadata.DrawScale;
        var bodyFrame = hunterAssets.GetHunterBodyFrame(selection);
        var bodyOrigin = new Vector2(metadata.Hunter.FrameWidth / 2f, metadata.Hunter.FrameHeight);
        var bodyEffects = ToHorizontalEffects(selection.MirrorHorizontally);
        var bodyPos = new Vector2(x, y);

        DrawFlowAura(batch, hunterAssets, hunter, tickCount, bodyPos, bodyFrame, bodyOrigin, drawScale, bodyEffects);

        if (IsBlinkOff(hunter.Invulnerable, hitFxTicks)) return;

        var isHitFlash = hitFxTicks < HunterHitFlashTicks;
        DrawSpriteWithHitFlash(batch, hunterAssets, bodyPos, bodyFrame, 0f, bodyOrigin, drawScale, bodyEffects, isHitFlash);

        var shoulderPivot = metadata.Hunter.ShoulderPivot;
        var shoulderOffsetX = (shoulderPivot.X - metadata.Hunter.FrameWidth / 2f) * pose.Facing * drawScale;
        var shoulderOffsetY = (shoulderPivot.Y - metadata.Hunter.FrameHeight) * drawScale;
        var shoulderWorldPos = new Vector2(x + shoulderOffsetX, y + shoulderOffsetY);

        DrawAimingArm(batch, hunterAssets, metadata, pose, selection, shoulderWorldPos, drawScale, isHitFlash);
        DrawEquippedWeapon(batch, hunterAssets, metadata, activeWeapon, muzzleFlashTicks, pose, shoulderWorldPos, drawScale, isHitFlash);
    }

    static SpriteEffects ToHorizontalEffects(bool mirror) =>
        mirror ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

    static bool IsBlinkOff(bool invulnerable, int hitFxTicks) =>
        invulnerable && hitFxTicks >= HunterHitFlashTicks && (hitFxTicks / HunterBlinkPeriodTicks) % 2 == 1;

    static void DrawFlowAura(
        SpriteBatch batch,
        HunterAssets hunterAssets,
        HunterState hunter,
        long tickCount,
        Vector2 bodyPos,
        Rectangle bodyFrame,
        Vector2 bodyOrigin,
        float drawScale,
        SpriteEffects bodyEffects)
    {
        var aura = FlowVisuals.ComputeAura(hunter.Flow, hunter.IsMaxFlow, tickCount);
        if (!aura.Visible) return;

        var glowColor = (hunter.IsMaxFlow ? MaxFlowColor : NormalFlowColor) * aura.Alpha;
        var d = aura.SpreadWorldUnits;
        batch.Draw(hunterAssets.MaskTexture, bodyPos + new Vector2(-d, 0f), bodyFrame, glowColor, 0f, bodyOrigin, drawScale, bodyEffects, 0f);
        batch.Draw(hunterAssets.MaskTexture, bodyPos + new Vector2(d, 0f), bodyFrame, glowColor, 0f, bodyOrigin, drawScale, bodyEffects, 0f);
        batch.Draw(hunterAssets.MaskTexture, bodyPos + new Vector2(0f, -d), bodyFrame, glowColor, 0f, bodyOrigin, drawScale, bodyEffects, 0f);
        batch.Draw(hunterAssets.MaskTexture, bodyPos + new Vector2(0f, d), bodyFrame, glowColor, 0f, bodyOrigin, drawScale, bodyEffects, 0f);
    }

    static void DrawAimingArm(
        SpriteBatch batch,
        HunterAssets hunterAssets,
        HunterSpriteSheetMetadata metadata,
        HunterPose pose,
        HunterSpriteSelection selection,
        Vector2 shoulderWorldPos,
        float drawScale,
        bool isHitFlash)
    {
        var aimArm = metadata.Hunter.AimArm;
        var armFrame = aimArm.Frame.ToXnaRectangle();
        var armEffects = selection.MirrorHorizontally ? SpriteEffects.FlipVertically : SpriteEffects.None;
        var armOriginY = selection.MirrorHorizontally ? aimArm.Frame.Height - aimArm.Pivot.Y : aimArm.Pivot.Y;
        var armOrigin = new Vector2(aimArm.Pivot.X, armOriginY);

        DrawSpriteWithHitFlash(batch, hunterAssets, shoulderWorldPos, armFrame, pose.AimAngle, armOrigin, drawScale, armEffects, isHitFlash);
    }

    static void DrawEquippedWeapon(
        SpriteBatch batch,
        HunterAssets hunterAssets,
        HunterSpriteSheetMetadata metadata,
        WeaponKind activeWeapon,
        int muzzleFlashTicks,
        HunterPose pose,
        Vector2 shoulderWorldPos,
        float drawScale,
        bool isHitFlash)
    {
        var weapon = hunterAssets.GetWeapon(activeWeapon);
        var weaponTransform = WeaponSpriteTransform.Compute(
            shoulderWorldPos.X,
            shoulderWorldPos.Y,
            pose.AimAngle,
            pose.Facing,
            drawScale,
            weapon.Frame.Height,
            weapon.Pivot.X,
            weapon.Pivot.Y,
            weapon.MuzzlePoint.X,
            weapon.MuzzlePoint.Y);
        var weaponFrame = weapon.Frame.ToXnaRectangle();
        var weaponOrigin = new Vector2(weaponTransform.OriginX, weaponTransform.OriginY);
        var weaponEffects = weaponTransform.FlipVertically ? SpriteEffects.FlipVertically : SpriteEffects.None;

        DrawSpriteWithHitFlash(batch, hunterAssets, shoulderWorldPos, weaponFrame, pose.AimAngle, weaponOrigin, drawScale, weaponEffects, isHitFlash);

        if (muzzleFlashTicks > 0)
        {
            var flashMeta = metadata.MuzzleFlash;
            var flashIndex = WeaponSpriteTransform.SelectMuzzleFlashFrameIndex(muzzleFlashTicks, flashMeta.Frames.Count);
            var flashFrame = hunterAssets.GetMuzzleFlashFrame(flashIndex);
            var flashOriginY = WeaponSpriteTransform.ComputeOriginY(flashFrame.Height, flashMeta.Pivot.Y, weaponTransform.FlipVertically);
            var flashOrigin = new Vector2(flashMeta.Pivot.X, flashOriginY);
            var muzzlePos = new Vector2(weaponTransform.MuzzleWorldX, weaponTransform.MuzzleWorldY);

            batch.Draw(hunterAssets.SheetTexture, muzzlePos, flashFrame, Color.White, pose.AimAngle, flashOrigin, drawScale, weaponEffects, 0f);
        }
    }

    static void DrawSpriteWithHitFlash(
        SpriteBatch batch,
        HunterAssets hunterAssets,
        Vector2 position,
        Rectangle frame,
        float rotation,
        Vector2 origin,
        float drawScale,
        SpriteEffects effects,
        bool isHitFlash)
    {
        batch.Draw(hunterAssets.SheetTexture, position, frame, Color.White, rotation, origin, drawScale, effects, 0f);
        if (isHitFlash)
            batch.Draw(hunterAssets.MaskTexture, position, frame, HitFlashColor, rotation, origin, drawScale, effects, 0f);
    }
}
