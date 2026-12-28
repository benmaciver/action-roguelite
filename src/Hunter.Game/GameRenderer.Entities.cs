using Hunter.Sim;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Hunter.Game;

internal static partial class GameRenderer
{
    const int ReticleDotCount = 24;

    static void DrawGamepadReticle(SpriteBatch batch, Texture2D pixel, float radius, float aimX, float aimY, float x, float y)
    {
        var hunterCenter = new Vector2(x, y - Tuning.HunterHeight / 2f);
        var aimLen = MathF.Sqrt(aimX * aimX + aimY * aimY);
        var dirX = aimLen > 0.001f ? aimX / aimLen : 1f;
        var dirY = aimLen > 0.001f ? aimY / aimLen : 0f;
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
            // Match the muzzleFlash sprite palette in hunter-sheet.png (#FF8C1A, #FFD43B, #FFFBE0).
            var (glowColor, coreColor, glowScale, coreScale) = proj.WeaponKind switch
            {
                WeaponKind.Shotgun => (new Color(255, 140, 26) * 0.45f, new Color(255, 212, 59), new Vector2(22, 14), new Vector2(14, 8)),
                WeaponKind.Railgun => (new Color(255, 140, 26) * 0.45f, new Color(255, 251, 224), new Vector2(88, 18), new Vector2(76, 6)),
                WeaponKind.GrenadeLauncher => (new Color(255, 140, 26) * 0.45f, new Color(255, 212, 59), new Vector2(26, 26), new Vector2(16, 14)),
                _ => (new Color(255, 140, 26) * 0.45f, new Color(255, 251, 224), new Vector2(44, 16), new Vector2(36, 8)),
            };
            batch.Draw(pixel, new Vector2(px, py), null, glowColor, angle, new Vector2(0.5f, 0.5f), glowScale, SpriteEffects.None, 0);
            batch.Draw(pixel, new Vector2(px, py), null, coreColor, angle, new Vector2(0.5f, 0.5f), coreScale, SpriteEffects.None, 0);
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
