using Hunter.Sim;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;

namespace Hunter.Game;

/// <summary>Custom fixed 60 Hz loop with render interpolation; draws into a 1920x1080 letterboxed canvas.</summary>
public sealed class HunterGame : Microsoft.Xna.Framework.Game
{
    static readonly string[] Room =
    {
        "................................",
        "................................",
        "................................",
        "................................",
        "................................",
        "................................",
        "................................",
        "................................",
        "................................",
        "..............====..............",
        "................................",
        "...........................#....",
        "......=====...............##....",
        "..........................##....",
        "...@......................##....",
        "................====....###.....",
        "................................",
        "################################",
    };

    readonly GraphicsDeviceManager _graphics;
    readonly ActionInput _input = new();
    SpriteBatch _batch = null!;
    Texture2D _pixel = null!;
    RenderTarget2D _canvas = null!;
    SimulationWorld _world = null!;
    double _accumulator;
    TimeSpan _last;
    int _hitFx = int.MaxValue / 2; // ticks since last hit (visual feedback only; no camera effects)
    readonly List<Particle> _particles = new();
    readonly List<(float X, float Y)> _trail = new();
    const int MaxTrail = 12;
    SoundEffect? _shotSfx;
    readonly Random _fxRng = new(1);

    struct Particle
    {
        public float X, Y, VX, VY, Size;
        public int Ticks, MaxTicks;
        public Color Color;
    }

    public HunterGame()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 1280,
            PreferredBackBufferHeight = 720,
        };
        Window.AllowUserResizing = true;
        Window.Title = "Hunter";
        IsMouseVisible = true;
        // We run our own fixed-step loop inside Update; MonoGame just paces frames.
        IsFixedTimeStep = false;
        _graphics.SynchronizeWithVerticalRetrace = true;
    }

    protected override void LoadContent()
    {
        _batch = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
        _canvas = new RenderTarget2D(GraphicsDevice, CanvasViewport.CanvasWidth, CanvasViewport.CanvasHeight);
        var map = TileMap.Parse(Room, out var spawn);
        _world = new SimulationWorld(map, spawn);
        _world.SpawnWalker(18 * Tuning.TileSize, 17 * Tuning.TileSize);
        _world.SpawnDrone(15 * Tuning.TileSize, 7 * Tuning.TileSize);
        _world.SpawnTurret(26 * Tuning.TileSize - Tuning.TurretWidth / 2f, 12 * Tuning.TileSize);
        _world.SpawnBrute(23 * Tuning.TileSize, 17 * Tuning.TileSize);
        _world.HunterHit += () => _hitFx = 0;
        _world.EnemyHit += (x, y, dx, dy) => SpawnBurst(x, y, dx, dy, 6, 320, 7, 12, new Color(255, 220, 120));
        _world.EnemyKilled += (x, y, dx, dy) => SpawnBurst(x, y, dx, dy, 18, 520, 12, 22, new Color(255, 110, 70));
        _shotSfx = CreatePulseShotSfx();
        _world.ShotFired += (pitch, volume) => _shotSfx?.Play(volume, pitch, 0f);
    }

    static SoundEffect? CreatePulseShotSfx()
    {
        try
        {
            const int sampleRate = 22050;
            const int samples = sampleRate / 16; // ~62 ms crisp pulse chirp
            var pcm = new byte[samples * 2];
            for (var i = 0; i < samples; i++)
            {
                var t = (float)i / samples;
                var freq = MathHelper.Lerp(660f, 220f, t);
                var env = (1f - t) * (1f - t);
                var wave = MathF.Sin(2f * MathF.PI * freq * i / sampleRate) >= 0 ? 1f : -1f;
                var val = (short)(wave * env * 10000f);
                pcm[i * 2] = (byte)(val & 0xFF);
                pcm[i * 2 + 1] = (byte)((val >> 8) & 0xFF);
            }
            return new SoundEffect(pcm, sampleRate, AudioChannels.Mono);
        }
        catch
        {
            return null;
        }
    }

    void SpawnBurst(float x, float y, float dirX, float dirY, int count, float speed, float size, int life, Color color)
    {
        var baseAng = MathF.Atan2(dirY, dirX);
        for (var i = 0; i < count; i++)
        {
            var spread = ((float)_fxRng.NextDouble() - 0.5f) * MathF.PI * 1.1f;
            var ang = baseAng + spread;
            var spd = speed * (0.4f + 0.6f * (float)_fxRng.NextDouble());
            _particles.Add(new Particle
            {
                X = x, Y = y,
                VX = MathF.Cos(ang) * spd,
                VY = MathF.Sin(ang) * spd,
                Size = size, Ticks = life, MaxTicks = life, Color = color,
            });
        }
    }

    CanvasViewport View => CanvasViewport.Fit(GraphicsDevice.PresentationParameters.BackBufferWidth,
                                              GraphicsDevice.PresentationParameters.BackBufferHeight);

    protected override void Update(GameTime gameTime)
    {
        if (_input.ExitRequested) { Exit(); return; }
        // Cap the frame delta so a stall cannot cause a spiral of death.
        _accumulator += Math.Min(gameTime.ElapsedGameTime.TotalSeconds, 0.25);
        while (_accumulator >= Tuning.Dt)
        {
            var h = _world.Hunter;
            _trail.Add((h.X, h.Y));
            if (_trail.Count > MaxTrail) _trail.RemoveAt(0);
            _world.Tick(_input.Sample(new Vector2(h.X, h.Y - Tuning.HunterHeight / 2), View));
            _accumulator -= Tuning.Dt;
            if (_hitFx < int.MaxValue / 2) _hitFx++;
            for (var i = _particles.Count - 1; i >= 0; i--)
            {
                var pt = _particles[i];
                pt.X += pt.VX * Tuning.Dt;
                pt.Y += pt.VY * Tuning.Dt;
                pt.VX *= 0.9f;
                pt.VY *= 0.9f;
                if (--pt.Ticks <= 0) _particles.RemoveAt(i);
                else _particles[i] = pt;
            }
        }
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        var alpha = (float)(_accumulator / Tuning.Dt);
        GraphicsDevice.SetRenderTarget(_canvas);
        GraphicsDevice.Clear(new Color(18, 20, 32));
        _batch.Begin(samplerState: SamplerState.PointClamp);
        var map = _world.Map;
        for (var r = 0; r < map.Height; r++)
            for (var c = 0; c < map.Width; c++)
            {
                var t = map[c, r];
                if (t == Tile.Empty) continue;
                var rect = new Rectangle(c * Tuning.TileSize, r * Tuning.TileSize, Tuning.TileSize,
                    t == Tile.OneWay ? 14 : Tuning.TileSize);
                _batch.Draw(_pixel, rect, t == Tile.Solid ? new Color(70, 78, 110) : new Color(120, 200, 220));
            }
        var hs = _world.Hunter;
        var x = MathHelper.Lerp(hs.PrevX, hs.X, alpha);
        var y = MathHelper.Lerp(hs.PrevY, hs.Y, alpha);

        // Flow-scaled hunter trail
        var trailLen = (int)MathF.Round(hs.Flow * MaxTrail);
        var trailStart = Math.Max(0, _trail.Count - trailLen);
        var trailColor = hs.IsMaxFlow ? new Color(255, 225, 100) : new Color(90, 220, 255);
        for (var i = trailStart; i < _trail.Count; i++)
        {
            var frac = (float)(i - trailStart + 1) / (trailLen + 1);
            var (tx, ty) = _trail[i];
            _batch.Draw(_pixel, new Rectangle((int)(tx - Tuning.HunterWidth / 2), (int)(ty - Tuning.HunterHeight),
                (int)Tuning.HunterWidth, (int)Tuning.HunterHeight), trailColor * (0.28f * frac * hs.Flow));
        }

        // Flow-scaled hunter glow (plus 100% Flow pulse)
        if (hs.Flow > 0.02f)
        {
            var pulse = hs.IsMaxFlow ? 1f + 0.25f * MathF.Sin(_world.TickCount * 0.35f) : 1f;
            var pad = (int)(10 + 18 * hs.Flow * pulse);
            var glowColor = hs.IsMaxFlow ? new Color(255, 230, 110) : new Color(90, 220, 255);
            _batch.Draw(_pixel, new Rectangle((int)(x - Tuning.HunterWidth / 2 - pad), (int)(y - Tuning.HunterHeight - pad),
                (int)Tuning.HunterWidth + pad * 2, (int)Tuning.HunterHeight + pad * 2), glowColor * (0.35f * hs.Flow));
        }

        var blinkOff = hs.Invulnerable && _hitFx >= 6 && (_hitFx / 4) % 2 == 1;
        var body = _hitFx < 6 ? Color.White : new Color(255, 190, 80); // white flash on hit
        if (!blinkOff)
            _batch.Draw(_pixel, new Rectangle((int)(x - Tuning.HunterWidth / 2), (int)(y - Tuning.HunterHeight),
                (int)Tuning.HunterWidth, (int)Tuning.HunterHeight), body);

        foreach (var e in _world.Enemies)
        {
            var ex = MathHelper.Lerp(e.PrevX, e.X, alpha);
            var ey = MathHelper.Lerp(e.PrevY, e.Y, alpha);
            var baseColor = e.Kind switch
            {
                EnemyKind.Drone => new Color(210, 90, 235),
                EnemyKind.Turret => new Color(220, 150, 60),
                EnemyKind.Brute => new Color(170, 50, 65),
                _ => new Color(235, 75, 75),
            };
            var color = e.HitFlashTicks > 0 ? Color.White : baseColor;
            _batch.Draw(_pixel, new Rectangle((int)(ex - e.Width / 2), (int)(ey - e.Height),
                (int)e.Width, (int)e.Height), color);

            if (e.TelegraphTicks > 0)
            {
                var charge = 1f - (float)e.TelegraphTicks / Tuning.EnemyTelegraphTicks;
                var cx = ex;
                var cy = ey - e.Height / 2f;
                var glowSz = 18f + 18f * charge;
                var aimAng = MathF.Atan2(e.AimY, e.AimX);
                _batch.Draw(_pixel, new Vector2(cx + e.AimX * 80f, cy + e.AimY * 80f), null,
                    new Color(255, 160, 60) * (0.25f + 0.5f * charge), aimAng,
                    new Vector2(0.5f, 0.5f), new Vector2(160, 3), SpriteEffects.None, 0);
                _batch.Draw(_pixel, new Vector2(cx, cy), null,
                    new Color(255, 210, 100) * (0.4f + 0.6f * charge), 0f,
                    new Vector2(0.5f, 0.5f), new Vector2(glowSz, glowSz), SpriteEffects.None, 0);
            }
        }

        foreach (var pt in _particles)
        {
            var fade = (float)pt.Ticks / pt.MaxTicks;
            var sz = pt.Size * fade;
            _batch.Draw(_pixel, new Vector2(pt.X, pt.Y), null, pt.Color * fade, 0f,
                new Vector2(0.5f, 0.5f), new Vector2(sz, sz), SpriteEffects.None, 0);
        }

        foreach (var p in _world.Projectiles)
        {
            if (!p.Active) continue;
            var px = MathHelper.Lerp(p.PrevX, p.X, alpha);
            var py = MathHelper.Lerp(p.PrevY, p.Y, alpha);
            var ang = MathF.Atan2(p.VY, p.VX);
            _batch.Draw(_pixel, new Vector2(px, py), null, new Color(90, 220, 255), ang, new Vector2(0.5f, 0.5f), new Vector2(36, 8), SpriteEffects.None, 0);
        }
        foreach (var p in _world.EnemyProjectiles)
        {
            if (!p.Active) continue;
            var px = MathHelper.Lerp(p.PrevX, p.X, alpha);
            var py = MathHelper.Lerp(p.PrevY, p.Y, alpha);
            var pos = new Vector2(px, py);
            _batch.Draw(_pixel, pos, null, new Color(255, 120, 30) * 0.45f, 0f, new Vector2(0.5f, 0.5f), new Vector2(28, 28), SpriteEffects.None, 0);
            _batch.Draw(_pixel, pos, null, new Color(255, 225, 130), 0f, new Vector2(0.5f, 0.5f), new Vector2(14, 14), SpriteEffects.None, 0);
        }
        if (_world.MuzzleFlashTicks > 0)
            _batch.Draw(_pixel, new Vector2(_world.MuzzleX, _world.MuzzleY), null, new Color(200, 245, 255), 0f, new Vector2(0.5f, 0.5f), new Vector2(28, 28), SpriteEffects.None, 0);
        // HUD bars
        _batch.Draw(_pixel, new Rectangle(40, 40, (int)(300 * hs.Health / Tuning.MaxHealth), 16), new Color(220, 60, 60));
        _batch.Draw(_pixel, new Rectangle(40, 60, (int)(300 * hs.Shield / Tuning.MaxShield), 10), new Color(80, 170, 255));
        _batch.Draw(_pixel, new Rectangle(40, 74, 300, 10), new Color(30, 36, 56));
        var flowBarColor = hs.IsMaxFlow
            ? Color.Lerp(new Color(255, 210, 70), Color.White, 0.5f + 0.5f * MathF.Sin(_world.TickCount * 0.35f))
            : new Color(80, 230, 255);
        _batch.Draw(_pixel, new Rectangle(40, 74, (int)(300 * hs.Flow), 10), flowBarColor);
        if (hs.IsMaxFlow)
            _batch.Draw(_pixel, new Rectangle(38, 72, 304, 14), new Color(255, 235, 130) * 0.35f);

        // Red vignette on hit, fading out
        if (_hitFx < 30)
        {
            var a = 0.5f * (1 - _hitFx / 30f);
            var red = new Color(200, 0, 0) * a;
            const int t = 120, W = CanvasViewport.CanvasWidth, H = CanvasViewport.CanvasHeight;
            _batch.Draw(_pixel, new Rectangle(0, 0, W, t), red);
            _batch.Draw(_pixel, new Rectangle(0, H - t, W, t), red);
            _batch.Draw(_pixel, new Rectangle(0, t, t, H - 2 * t), red);
            _batch.Draw(_pixel, new Rectangle(W - t, t, t, H - 2 * t), red);
        }
        _batch.End();

        GraphicsDevice.SetRenderTarget(null);
        GraphicsDevice.Clear(Color.Black);
        var v = View;
        _batch.Begin(samplerState: SamplerState.LinearClamp);
        _batch.Draw(_canvas, new Rectangle((int)Math.Round(v.OffsetX), (int)Math.Round(v.OffsetY),
            (int)Math.Round(CanvasViewport.CanvasWidth * v.Scale), (int)Math.Round(CanvasViewport.CanvasHeight * v.Scale)),
            Color.White);
        _batch.End();
        base.Draw(gameTime);
    }
}
