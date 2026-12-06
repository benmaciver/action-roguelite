using Hunter.Sim;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Hunter.Game;

internal static partial class GameRenderer
{
    const float MaxFlowPulseSpeed = 0.35f;
    const float MaxFlowPulseAmp = 0.25f;
    const int HunterHitFlashTicks = 6;
    const int HunterBlinkPeriodTicks = 4;
    const int ReticleDotCount = 24;

    static readonly Color HunterBodyColor = new(255, 190, 80);
    static readonly Color HunterBackLimbColor = new(185, 130, 50);
    static readonly Color HunterVisorColor = new(120, 240, 255);
    static readonly Color RifleColor = new(180, 220, 245);
    static readonly Color MaxFlowColor = new(255, 230, 110);
    static readonly Color NormalFlowColor = new(90, 220, 255);

    static void DrawHunterTrail(SpriteBatch batch, Texture2D pixel, HunterState hunter, IReadOnlyList<(float X, float Y)> trail)
    {
        var trailLen = (int)MathF.Round(hunter.Flow * HunterGame.MaxTrail);
        var trailStart = Math.Max(0, trail.Count - trailLen);
        var trailColor = hunter.IsMaxFlow ? MaxFlowColor : NormalFlowColor;
        for (var i = trailStart; i < trail.Count; i++)
        {
            var frac = (float)(i - trailStart + 1) / (trailLen + 1);
            var (tx, ty) = trail[i];
            batch.Draw(pixel, new Rectangle((int)(tx - Tuning.HunterWidth / 2f), (int)(ty - Tuning.HunterHeight),
                (int)Tuning.HunterWidth, (int)Tuning.HunterHeight), trailColor * (0.28f * frac * hunter.Flow));
        }
    }

    static void DrawHunterBody(
        SpriteBatch batch,
        Texture2D pixel,
        HunterState hunter,
        long tickCount,
        int hitFxTicks,
        float lastAimX,
        float lastAimY,
        float stridePhase,
        float x,
        float y)
    {
        if (hunter.Flow > 0.02f)
        {
            var pulse = hunter.IsMaxFlow ? 1f + MaxFlowPulseAmp * MathF.Sin(tickCount * MaxFlowPulseSpeed) : 1f;
            var pad = (int)(10 + 18 * hunter.Flow * pulse);
            var glowColor = hunter.IsMaxFlow ? MaxFlowColor : NormalFlowColor;
            batch.Draw(pixel, new Rectangle((int)(x - Tuning.HunterWidth / 2f - pad), (int)(y - Tuning.HunterHeight - pad),
                (int)Tuning.HunterWidth + pad * 2, (int)Tuning.HunterHeight + pad * 2), glowColor * (0.35f * hunter.Flow));
        }

        var blinkOff = hunter.Invulnerable && hitFxTicks >= HunterHitFlashTicks && (hitFxTicks / HunterBlinkPeriodTicks) % 2 == 1;
        if (blinkOff) return;

        var pose = HunterPose.Compute(hunter.Grounded, hunter.VX, hunter.VY, lastAimX, lastAimY, stridePhase);
        var isHitFlash = hitFxTicks < HunterHitFlashTicks;
        var primaryColor = isHitFlash ? Color.White : HunterBodyColor;
        var backLimbColor = isHitFlash ? new Color(220, 220, 220) : HunterBackLimbColor;
        var visorColor = isHitFlash ? Color.White : HunterVisorColor;
        var rifleColor = isHitFlash ? Color.White : RifleColor;

        var bobY = pose.BodyBobY;
        var hipPos = new Vector2(x, y - 35f + bobY);
        var backShoulderPos = new Vector2(x - pose.Facing * 3f, y - 57f + bobY);
        var frontShoulderPos = new Vector2(x + pose.Facing * 2f, y - 55f + bobY);

        var frontLegAngle = pose.LegSwingRad - pose.Facing * pose.JumpFallFactor * 0.34f;
        var backLegAngle = -pose.LegSwingRad + pose.Facing * pose.JumpFallFactor * 0.24f;
        var backArmAngle = -pose.LegSwingRad * 0.7f + pose.Facing * pose.JumpFallFactor * 0.45f;
        var torsoTilt = pose.Facing * 0.06f * pose.StrideStrength;

        // Soft silhouette glow within the 40x80 bounds.
        batch.Draw(pixel, new Rectangle((int)(x - Tuning.HunterWidth / 2f), (int)(y - Tuning.HunterHeight),
            (int)Tuning.HunterWidth, (int)Tuning.HunterHeight), primaryColor * 0.14f);

        batch.Draw(pixel, backShoulderPos, null, backLimbColor, backArmAngle,
            new Vector2(0.5f, 0f), new Vector2(5f, 22f), SpriteEffects.None, 0f);
        batch.Draw(pixel, hipPos, null, backLimbColor, backLegAngle,
            new Vector2(0.5f, 0f), new Vector2(7f, 34f), SpriteEffects.None, 0f);

        batch.Draw(pixel, new Vector2(x, y - 49f + bobY), null, primaryColor, torsoTilt,
            new Vector2(0.5f, 0.5f), new Vector2(16f, 28f), SpriteEffects.None, 0f);
        batch.Draw(pixel, new Vector2(x, y - 70f + bobY), null, primaryColor, 0f,
            new Vector2(0.5f, 0.5f), new Vector2(14f, 14f), SpriteEffects.None, 0f);
        batch.Draw(pixel, new Vector2(x + pose.Facing * 3f, y - 71f + bobY), null, visorColor, 0f,
            new Vector2(0.5f, 0.5f), new Vector2(9f, 5f), SpriteEffects.None, 0f);

        batch.Draw(pixel, hipPos, null, primaryColor, frontLegAngle,
            new Vector2(0.5f, 0f), new Vector2(7f, 34f), SpriteEffects.None, 0f);

        batch.Draw(pixel, frontShoulderPos, null, primaryColor, pose.AimAngle,
            new Vector2(0f, 0.5f), new Vector2(18f, 6f), SpriteEffects.None, 0f);
        var handPos = frontShoulderPos + new Vector2(MathF.Cos(pose.AimAngle) * 10f, MathF.Sin(pose.AimAngle) * 10f);
        batch.Draw(pixel, handPos, null, rifleColor, pose.AimAngle,
            new Vector2(0.12f, 0.5f), new Vector2(36f, 8f), SpriteEffects.None, 0f);
    }

    static void DrawGamepadReticle(SpriteBatch batch, Texture2D pixel, float radius, float lastAimX, float lastAimY, float x, float y)
    {
        var hunterCenter = new Vector2(x, y - Tuning.HunterHeight / 2f);
        var aimLen = MathF.Sqrt(lastAimX * lastAimX + lastAimY * lastAimY);
        var dirX = aimLen > 0.001f ? lastAimX / aimLen : 1f;
        var dirY = aimLen > 0.001f ? lastAimY / aimLen : 0f;
        var reticlePos = hunterCenter + new Vector2(dirX * radius, dirY * radius);

        for (var i = 0; i < ReticleDotCount; i++)
        {
            var angle = i * (2f * MathF.PI / ReticleDotCount);
            var dotPos = hunterCenter + new Vector2(MathF.Cos(angle) * radius, MathF.Sin(angle) * radius);
            batch.Draw(pixel, dotPos, null, NormalFlowColor * 0.22f, 0f,
                new Vector2(0.5f, 0.5f), new Vector2(4, 4), SpriteEffects.None, 0);
        }

        batch.Draw(pixel, reticlePos, null, NormalFlowColor * 0.45f, 0f,
            new Vector2(0.5f, 0.5f), new Vector2(26, 26), SpriteEffects.None, 0);
        batch.Draw(pixel, reticlePos, null, PortalCoreColor, 0f,
            new Vector2(0.5f, 0.5f), new Vector2(12, 12), SpriteEffects.None, 0);
    }

    static void DrawEnemies(SpriteBatch batch, Texture2D pixel, IReadOnlyList<Enemy> enemies, float alpha)
    {
        foreach (var enemy in enemies)
        {
            var ex = MathHelper.Lerp(enemy.PrevX, enemy.X, alpha);
            var ey = MathHelper.Lerp(enemy.PrevY, enemy.Y, alpha);
            var baseColor = GetEnemyColor(enemy.Kind);
            var color = enemy.HitFlashTicks > 0 ? Color.White : baseColor;

            batch.Draw(pixel, new Rectangle((int)(ex - enemy.Width / 2f - 5), (int)(ey - enemy.Height - 5),
                (int)enemy.Width + 10, (int)enemy.Height + 10), baseColor * 0.28f);
            batch.Draw(pixel, new Rectangle((int)(ex - enemy.Width / 2f), (int)(ey - enemy.Height),
                (int)enemy.Width, (int)enemy.Height), color);

            if (enemy.TelegraphTicks > 0)
            {
                var charge = 1f - (float)enemy.TelegraphTicks / Tuning.EnemyTelegraphTicks;
                var centerX = ex;
                var centerY = ey - enemy.Height / 2f;
                var glowSize = 18f + 18f * charge;
                var aimAngle = MathF.Atan2(enemy.AimY, enemy.AimX);
                batch.Draw(pixel, new Vector2(centerX + enemy.AimX * 80f, centerY + enemy.AimY * 80f), null,
                    new Color(255, 160, 60) * (0.25f + 0.5f * charge), aimAngle,
                    new Vector2(0.5f, 0.5f), new Vector2(160, 3), SpriteEffects.None, 0);
                batch.Draw(pixel, new Vector2(centerX, centerY), null,
                    new Color(255, 210, 100) * (0.4f + 0.6f * charge), 0f,
                    new Vector2(0.5f, 0.5f), new Vector2(glowSize, glowSize), SpriteEffects.None, 0);
            }
        }
    }

    static void DrawParticles(SpriteBatch batch, Texture2D pixel, IReadOnlyList<Particle> particles)
    {
        foreach (var particle in particles)
        {
            var fade = (float)particle.Ticks / particle.MaxTicks;
            var size = particle.Size * fade;
            batch.Draw(pixel, new Vector2(particle.X, particle.Y), null, particle.Color * fade, 0f,
                new Vector2(0.5f, 0.5f), new Vector2(size, size), SpriteEffects.None, 0);
        }
    }

    static void DrawProjectiles(SpriteBatch batch, Texture2D pixel, SimulationWorld world, float alpha)
    {
        foreach (var blast in world.BlastEffects)
        {
            var fade = Math.Clamp((float)blast.TicksRemaining / blast.MaxTicks, 0f, 1f);
            var expand = 0.45f + 0.55f * (1f - fade);
            var outerSize = blast.Radius * 2f * expand;
            var innerSize = outerSize * 0.55f;
            var pos = new Vector2(blast.X, blast.Y);
            batch.Draw(pixel, pos, null, new Color(255, 110, 35) * (0.45f * fade), 0f,
                new Vector2(0.5f, 0.5f), new Vector2(outerSize, outerSize), SpriteEffects.None, 0);
            batch.Draw(pixel, pos, null, new Color(255, 235, 140) * (0.75f * fade), 0f,
                new Vector2(0.5f, 0.5f), new Vector2(innerSize, innerSize), SpriteEffects.None, 0);
        }
        foreach (var proj in world.Projectiles)
        {
            if (!proj.Active) continue;
            var px = MathHelper.Lerp(proj.PrevX, proj.X, alpha);
            var py = MathHelper.Lerp(proj.PrevY, proj.Y, alpha);
            var angle = MathF.Atan2(proj.VY, proj.VX);
            if (proj.Weapon == WeaponKind.GrenadeLauncher)
            {
                var pos = new Vector2(px, py);
                batch.Draw(pixel, pos, null, new Color(255, 140, 40) * 0.45f, angle, new Vector2(0.5f, 0.5f), new Vector2(26, 26), SpriteEffects.None, 0);
                batch.Draw(pixel, pos, null, new Color(255, 220, 110), angle, new Vector2(0.5f, 0.5f), new Vector2(16, 14), SpriteEffects.None, 0);
            }
            else if (proj.Weapon == WeaponKind.Shotgun)
            {
                batch.Draw(pixel, new Vector2(px, py), null, new Color(255, 165, 60) * 0.45f, angle, new Vector2(0.5f, 0.5f), new Vector2(22, 14), SpriteEffects.None, 0);
                batch.Draw(pixel, new Vector2(px, py), null, new Color(255, 225, 130), angle, new Vector2(0.5f, 0.5f), new Vector2(14, 8), SpriteEffects.None, 0);
            }
            else
            {
                batch.Draw(pixel, new Vector2(px, py), null, NormalFlowColor * 0.35f, angle, new Vector2(0.5f, 0.5f), new Vector2(44, 16), SpriteEffects.None, 0);
                batch.Draw(pixel, new Vector2(px, py), null, new Color(170, 245, 255), angle, new Vector2(0.5f, 0.5f), new Vector2(36, 8), SpriteEffects.None, 0);
            }
        }
        foreach (var proj in world.EnemyProjectiles)
        {
            if (!proj.Active) continue;
            var px = MathHelper.Lerp(proj.PrevX, proj.X, alpha);
            var py = MathHelper.Lerp(proj.PrevY, proj.Y, alpha);
            var pos = new Vector2(px, py);
            batch.Draw(pixel, pos, null, new Color(255, 120, 30) * 0.45f, 0f, new Vector2(0.5f, 0.5f), new Vector2(28, 28), SpriteEffects.None, 0);
            batch.Draw(pixel, pos, null, new Color(255, 225, 130), 0f, new Vector2(0.5f, 0.5f), new Vector2(14, 14), SpriteEffects.None, 0);
        }
        if (world.MuzzleFlashTicks > 0)
        {
            batch.Draw(pixel, new Vector2(world.MuzzleX, world.MuzzleY), null, new Color(200, 245, 255), 0f,
                new Vector2(0.5f, 0.5f), new Vector2(28, 28), SpriteEffects.None, 0);
        }
    }

    static Color GetEnemyColor(EnemyKind kind) => kind switch
    {
        EnemyKind.Drone => new Color(210, 90, 235),
        EnemyKind.Turret => new Color(220, 150, 60),
        EnemyKind.Brute => new Color(170, 50, 65),
        _ => new Color(235, 75, 75),
    };

    static float GetEnemyHeight(EnemyKind kind) => kind switch
    {
        EnemyKind.Drone => Tuning.DroneHeight,
        EnemyKind.Turret => Tuning.TurretHeight,
        EnemyKind.Brute => Tuning.BruteHeight,
        _ => Tuning.WalkerHeight,
    };
}
