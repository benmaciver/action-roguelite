using Hunter.Sim;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Hunter.Game;

/// <summary>Custom fixed 60 Hz loop with render interpolation; draws into a 1920x1080 letterboxed canvas.</summary>
public sealed class HunterGame : Microsoft.Xna.Framework.Game
{
    readonly GraphicsDeviceManager _graphics;
    readonly ActionInput _input = new();
    SpriteBatch _batch = null!;
    Texture2D _pixel = null!;
    RenderTarget2D _canvas = null!;
    SimulationWorld _world = null!;
    Camera2D _camera = null!;
    AudioBank _audio = null!;
    double _accumulator;
    int _hitFx = int.MaxValue / 2; // ticks since last hit (visual feedback only; no camera effects)
    readonly List<Particle> _particles = new();
    readonly List<(float X, float Y)> _trail = new();
    const int MaxTrail = 12;
    readonly Random _fxRng = new(1);
    float _lastAimX = 1f, _lastAimY;

    GameSettings _settings = null!;
    BestRunRecord? _bestRun;
    RunSummary? _endSummary;
    bool _isNewBest;
    bool _showSettings;
    int _settingsIndex;
    KeyboardState _prevKeys;

    struct Particle
    {
        public float X, Y, VX, VY, Size;
        public int Ticks, MaxTicks;
        public Color Color;
    }

    public HunterGame()
    {
        _settings = UserDataStore.LoadSettings();
        _bestRun = UserDataStore.LoadBestRun();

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
        ApplyDisplaySettings(applyChanges: false);
    }

    protected override void LoadContent()
    {
        _batch = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
        _canvas = new RenderTarget2D(GraphicsDevice, CanvasViewport.CanvasWidth, CanvasViewport.CanvasHeight);
        _audio = new AudioBank();
        ApplyDisplaySettings(applyChanges: true);
        ApplyAudioSettings();
        StartNewRun();
    }

    void StartNewRun(int? seed = null)
    {
        var runSeed = seed ?? Random.Shared.Next(1, int.MaxValue);
        var room = RoomGenerator.Generate(runSeed);
        _world = new SimulationWorld(room.Map, room.Spawn, runSeed);
        _camera = new Camera2D(room.Map.Width * Tuning.TileSize, room.Map.Height * Tuning.TileSize);
        _camera.Snap(room.Spawn.X, room.Spawn.Y);
        _particles.Clear();
        _trail.Clear();
        _hitFx = int.MaxValue / 2;
        _endSummary = null;
        _isNewBest = false;
        _showSettings = false;
        _accumulator = 0;

        _world.HunterHit += () => { _hitFx = 0; _audio.PlayHunterHit(); };
        _world.EnemyHit += (x, y, dx, dy) =>
        {
            SpawnBurst(x, y, dx, dy, 6, 320, 7, 12, new Color(255, 220, 120));
            _audio.PlayEnemyHit();
        };
        _world.EnemyKilled += (x, y, dx, dy) =>
        {
            SpawnBurst(x, y, dx, dy, 18, 520, 12, 22, new Color(255, 110, 70));
            _audio.PlayEnemyKill();
        };
        _world.ShotFired += (pitch, volume) => _audio.PlayShot(pitch, volume);
        _world.WaveCleared += _ => _world.StartWave();
        _world.RunEnded += OnRunEnded;

        _world.StartWave();
    }

    void OnRunEnded()
    {
        _endSummary = _world.GetRunSummary();
        var (best, isNew) = UserDataStore.RecordRunIfBest(_endSummary.Value);
        _bestRun = best;
        _isNewBest = isNew;
    }

    void ApplyDisplaySettings(bool applyChanges)
    {
        _graphics.SynchronizeWithVerticalRetrace = _settings.VSync;
        var borderless = _settings.WindowMode == WindowMode.BorderlessFullscreen;
        _graphics.HardwareModeSwitch = false;
        _graphics.IsFullScreen = borderless;
        if (borderless)
        {
            var mode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
            _graphics.PreferredBackBufferWidth = mode.Width;
            _graphics.PreferredBackBufferHeight = mode.Height;
        }
        else
        {
            _graphics.PreferredBackBufferWidth = 1280;
            _graphics.PreferredBackBufferHeight = 720;
        }
        if (applyChanges)
            _graphics.ApplyChanges();
    }

    void ApplyAudioSettings()
    {
        if (_audio == null) return;
        _audio.SfxVolume = Math.Clamp(_settings.MasterVolume * _settings.SfxVolume, 0f, 1f);
        _audio.MusicVolume = Math.Clamp(_settings.MasterVolume * _settings.MusicVolume, 0f, 1f);
        _audio.MusicEnabled = _settings.MusicEnabled;
    }

    protected override void UnloadContent()
    {
        _audio?.Dispose();
        base.UnloadContent();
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

    static bool JustPressed(KeyboardState cur, KeyboardState prev, Keys key) =>
        cur.IsKeyDown(key) && !prev.IsKeyDown(key);

    void HandleMenus(KeyboardState keys)
    {
        if (JustPressed(keys, _prevKeys, Keys.Tab) || JustPressed(keys, _prevKeys, Keys.F1))
            _showSettings = !_showSettings;

        if (_showSettings)
        {
            const int rowCount = 6;
            if (JustPressed(keys, _prevKeys, Keys.Up) || JustPressed(keys, _prevKeys, Keys.W))
                _settingsIndex = (_settingsIndex + rowCount - 1) % rowCount;
            if (JustPressed(keys, _prevKeys, Keys.Down) || JustPressed(keys, _prevKeys, Keys.S))
                _settingsIndex = (_settingsIndex + 1) % rowCount;

            var delta = 0;
            if (JustPressed(keys, _prevKeys, Keys.Left) || JustPressed(keys, _prevKeys, Keys.A)) delta = -1;
            if (JustPressed(keys, _prevKeys, Keys.Right) || JustPressed(keys, _prevKeys, Keys.D)) delta = 1;
            var toggle = delta != 0 || JustPressed(keys, _prevKeys, Keys.Enter) || JustPressed(keys, _prevKeys, Keys.Space);

            var changed = false;
            var displayChanged = false;
            switch (_settingsIndex)
            {
                case 0 when delta != 0:
                    _settings.MasterVolume = Math.Clamp(_settings.MasterVolume + delta * 0.05f, 0f, 1f);
                    changed = true;
                    break;
                case 1 when delta != 0:
                    _settings.SfxVolume = Math.Clamp(_settings.SfxVolume + delta * 0.05f, 0f, 1f);
                    changed = true;
                    break;
                case 2 when delta != 0:
                    _settings.MusicVolume = Math.Clamp(_settings.MusicVolume + delta * 0.05f, 0f, 1f);
                    changed = true;
                    break;
                case 3 when toggle:
                    _settings.MusicEnabled = !_settings.MusicEnabled;
                    changed = true;
                    break;
                case 4 when toggle:
                    _settings.WindowMode = _settings.WindowMode == WindowMode.Windowed
                        ? WindowMode.BorderlessFullscreen
                        : WindowMode.Windowed;
                    changed = true;
                    displayChanged = true;
                    break;
                case 5 when toggle:
                    _settings.VSync = !_settings.VSync;
                    changed = true;
                    displayChanged = true;
                    break;
            }

            if (changed)
            {
                ApplyAudioSettings();
                if (displayChanged) ApplyDisplaySettings(applyChanges: true);
                UserDataStore.SaveSettings(_settings);
            }
            return;
        }

        if (_world.IsRunOver)
        {
            if (JustPressed(keys, _prevKeys, Keys.R) || JustPressed(keys, _prevKeys, Keys.Enter))
                StartNewRun();
            else if (JustPressed(keys, _prevKeys, Keys.S) && _endSummary.HasValue)
                StartNewRun(_endSummary.Value.Seed);
        }
    }

    protected override void Update(GameTime gameTime)
    {
        if (_input.ExitRequested) { Exit(); return; }

        var keys = Keyboard.GetState();
        HandleMenus(keys);
        _prevKeys = keys;

        if (_showSettings || _world.IsRunOver)
        {
            base.Update(gameTime);
            return;
        }

        // Cap the frame delta so a stall cannot cause a spiral of death.
        _accumulator += Math.Min(gameTime.ElapsedGameTime.TotalSeconds, 0.25);
        while (_accumulator >= Tuning.Dt)
        {
            var h = _world.Hunter;
            _trail.Add((h.X, h.Y));
            if (_trail.Count > MaxTrail) _trail.RemoveAt(0);
            var snap = _input.Sample(new Vector2(h.X, h.Y - Tuning.HunterHeight / 2f), View, _camera);
            if (snap.AimX != 0f || snap.AimY != 0f) { _lastAimX = snap.AimX; _lastAimY = snap.AimY; }
            _world.Tick(snap);
            _camera.Update(_world.Hunter.X, _world.Hunter.VX, snap.AimX, _world.Hunter.Flow, Tuning.Dt);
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

    static string FormatTime(float seconds)
    {
        var totalCentis = (int)MathF.Round(Math.Max(0f, seconds) * 100f);
        var mins = totalCentis / 6000;
        var secs = (totalCentis / 100) % 60;
        var centis = totalCentis % 100;
        return $"{mins:D2}:{secs:D2}.{centis:D2}";
    }

    Matrix CameraMatrix =>
        Matrix.CreateTranslation(-_camera.X, -_camera.Y, 0f) *
        Matrix.CreateScale(_camera.Zoom, _camera.Zoom, 1f) *
        Matrix.CreateTranslation(CanvasViewport.CanvasWidth / 2f, CanvasViewport.CanvasHeight / 2f, 0f);

    protected override void Draw(GameTime gameTime)
    {
        var alpha = (float)(_accumulator / Tuning.Dt);
        GraphicsDevice.SetRenderTarget(_canvas);
        GraphicsDevice.Clear(new Color(10, 12, 22));

        // World-space pass with smooth-damped camera (no shake, no hitstop)
        _batch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: CameraMatrix);
        var map = _world.Map;
        var worldW = map.Width * Tuning.TileSize;
        var worldH = map.Height * Tuning.TileSize;

        // Subtle dark background grid for speed readability
        var gridColor = new Color(20, 24, 40);
        for (var gx = 0; gx <= worldW; gx += Tuning.TileSize * 4)
            _batch.Draw(_pixel, new Rectangle(gx, 0, 2, worldH), gridColor);
        for (var gy = 0; gy <= worldH; gy += Tuning.TileSize * 4)
            _batch.Draw(_pixel, new Rectangle(0, gy, worldW, 2), gridColor);

        // Terrain: dark interior + bright exposed edges
        var solidBody = new Color(26, 30, 48);
        var solidEdge = new Color(100, 165, 240);
        var oneWayGlow = new Color(100, 225, 250);
        for (var r = 0; r < map.Height; r++)
            for (var c = 0; c < map.Width; c++)
            {
                var t = map[c, r];
                if (t == Tile.Empty) continue;
                var px = c * Tuning.TileSize;
                var py = r * Tuning.TileSize;
                if (t == Tile.OneWay)
                {
                    _batch.Draw(_pixel, new Rectangle(px, py - 2, Tuning.TileSize, 14), oneWayGlow * 0.25f);
                    _batch.Draw(_pixel, new Rectangle(px, py, Tuning.TileSize, 8), oneWayGlow);
                    continue;
                }

                _batch.Draw(_pixel, new Rectangle(px, py, Tuning.TileSize, Tuning.TileSize), solidBody);
                if (map[c, r - 1] != Tile.Solid)
                    _batch.Draw(_pixel, new Rectangle(px, py, Tuning.TileSize, 4), solidEdge);
                if (map[c, r + 1] != Tile.Solid)
                    _batch.Draw(_pixel, new Rectangle(px, py + Tuning.TileSize - 3, Tuning.TileSize, 3), solidEdge * 0.55f);
                if (map[c - 1, r] != Tile.Solid)
                    _batch.Draw(_pixel, new Rectangle(px, py, 3, Tuning.TileSize), solidEdge * 0.75f);
                if (map[c + 1, r] != Tile.Solid)
                    _batch.Draw(_pixel, new Rectangle(px + Tuning.TileSize - 3, py, 3, Tuning.TileSize), solidEdge * 0.75f);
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

        // Squash-and-stretch + multi-part hunter + aim-rotated pulse rifle
        var stretch = hs.Grounded ? 0f : Math.Clamp(-hs.VY / Tuning.JumpSpeed * 0.16f, -0.14f, 0.16f);
        var drawW = Tuning.HunterWidth * (1f - stretch * 0.6f);
        var drawH = Tuning.HunterHeight * (1f + stretch);
        var blinkOff = hs.Invulnerable && _hitFx >= 6 && (_hitFx / 4) % 2 == 1;
        var bodyColor = _hitFx < 6 ? Color.White : new Color(255, 190, 80);
        if (!blinkOff)
        {
            _batch.Draw(_pixel, new Rectangle((int)(x - drawW / 2 - 4), (int)(y - drawH - 4),
                (int)drawW + 8, (int)drawH + 8), bodyColor * 0.22f);
            _batch.Draw(_pixel, new Rectangle((int)(x - drawW / 2), (int)(y - drawH),
                (int)drawW, (int)drawH), bodyColor);
            // Visor accent
            var aimAng = MathF.Atan2(_lastAimY, _lastAimX);
            var facing = _lastAimX >= 0f ? 1f : -1f;
            _batch.Draw(_pixel, new Rectangle((int)(x + facing * 4 - 8), (int)(y - drawH + 12), 16, 8),
                new Color(120, 240, 255));
            // Aim-rotated pulse rifle
            var center = new Vector2(x, y - drawH * 0.52f);
            _batch.Draw(_pixel, center, null, new Color(180, 220, 245), aimAng,
                new Vector2(0.15f, 0.5f), new Vector2(44, 10), SpriteEffects.None, 0);
        }

        // Gamepad ring reticle around hunter
        if (_input.ActiveDevice == InputDeviceKind.Gamepad)
        {
            var hc = new Vector2(x, y - Tuning.HunterHeight / 2f);
            var r = _input.RingRadius;
            var aimLen = MathF.Sqrt(_lastAimX * _lastAimX + _lastAimY * _lastAimY);
            var dx = aimLen > 0.001f ? _lastAimX / aimLen : 1f;
            var dy = aimLen > 0.001f ? _lastAimY / aimLen : 0f;
            var reticlePos = hc + new Vector2(dx * r, dy * r);
            // Faint orbit ring
            const int ringDots = 24;
            for (var i = 0; i < ringDots; i++)
            {
                var a = i * (2f * MathF.PI / ringDots);
                var p = hc + new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r);
                _batch.Draw(_pixel, p, null, new Color(90, 220, 255) * 0.22f, 0f,
                    new Vector2(0.5f, 0.5f), new Vector2(4, 4), SpriteEffects.None, 0);
            }
            // Bright ring reticle
            _batch.Draw(_pixel, reticlePos, null, new Color(90, 220, 255) * 0.45f, 0f,
                new Vector2(0.5f, 0.5f), new Vector2(26, 26), SpriteEffects.None, 0);
            _batch.Draw(_pixel, reticlePos, null, new Color(220, 250, 255), 0f,
                new Vector2(0.5f, 0.5f), new Vector2(12, 12), SpriteEffects.None, 0);
        }

        // Enemies with soft glow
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
            _batch.Draw(_pixel, new Rectangle((int)(ex - e.Width / 2 - 5), (int)(ey - e.Height - 5),
                (int)e.Width + 10, (int)e.Height + 10), baseColor * 0.28f);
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
            _batch.Draw(_pixel, new Vector2(px, py), null, new Color(90, 220, 255) * 0.35f, ang, new Vector2(0.5f, 0.5f), new Vector2(44, 16), SpriteEffects.None, 0);
            _batch.Draw(_pixel, new Vector2(px, py), null, new Color(170, 245, 255), ang, new Vector2(0.5f, 0.5f), new Vector2(36, 8), SpriteEffects.None, 0);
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
        _batch.End();

        // Screen-space HUD & Overlays pass
        _batch.Begin(samplerState: SamplerState.PointClamp);
        _batch.Draw(_pixel, new Rectangle(40, 40, (int)(300 * hs.Health / Tuning.MaxHealth), 16), new Color(220, 60, 60));
        _batch.Draw(_pixel, new Rectangle(40, 60, (int)(300 * hs.Shield / Tuning.MaxShield), 10), new Color(80, 170, 255));
        _batch.Draw(_pixel, new Rectangle(40, 74, 300, 10), new Color(30, 36, 56));
        var flowBarColor = hs.IsMaxFlow
            ? Color.Lerp(new Color(255, 210, 70), Color.White, 0.5f + 0.5f * MathF.Sin(_world.TickCount * 0.35f))
            : new Color(80, 230, 255);
        _batch.Draw(_pixel, new Rectangle(40, 74, (int)(300 * hs.Flow), 10), flowBarColor);
        if (hs.IsMaxFlow)
            _batch.Draw(_pixel, new Rectangle(38, 72, 304, 14), new Color(255, 235, 130) * 0.35f);

        PixelFont.DrawString(_batch, _pixel, $"WAVE {_world.WaveNumber}   TIME {FormatTime(_world.SurvivalTimeSeconds)}", 40, 98, 3, Color.White * 0.85f);
        PixelFont.DrawString(_batch, _pixel, "[TAB] SETTINGS", CanvasViewport.CanvasWidth - 310, 40, 3, Color.White * 0.65f);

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

        if (_world.IsRunOver && _endSummary.HasValue && !_showSettings)
            DrawEndScreen(_endSummary.Value);

        if (_showSettings)
            DrawSettingsOverlay();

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

    void DrawEndScreen(RunSummary summary)
    {
        const int cx = CanvasViewport.CanvasWidth / 2;
        _batch.Draw(_pixel, new Rectangle(0, 0, CanvasViewport.CanvasWidth, CanvasViewport.CanvasHeight), Color.Black * 0.72f);

        PixelFont.DrawCentered(_batch, _pixel, "RUN OVER", cx, 220, 8, new Color(255, 100, 90));
        if (_isNewBest)
            PixelFont.DrawCentered(_batch, _pixel, "NEW BEST RUN!", cx, 300, 4, new Color(255, 225, 100));

        PixelFont.DrawCentered(_batch, _pixel, $"TIME: {FormatTime(summary.SurvivalTimeSeconds)}", cx, 390, 5, Color.White);
        PixelFont.DrawCentered(_batch, _pixel, $"WAVES CLEARED: {summary.WavesCleared}", cx, 460, 5, Color.White);
        PixelFont.DrawCentered(_batch, _pixel, $"SEED: {summary.Seed}", cx, 530, 5, new Color(150, 220, 255));

        if (_bestRun != null)
            PixelFont.DrawCentered(_batch, _pixel,
                $"BEST: WAVES {_bestRun.WavesCleared}   TIME {FormatTime(_bestRun.SurvivalTimeSeconds)}",
                cx, 620, 4, new Color(255, 220, 120));

        PixelFont.DrawCentered(_batch, _pixel, "[R / ENTER] RESTART    [S] RETRY SEED    [TAB] SETTINGS", cx, 740, 4, new Color(180, 240, 255));
    }

    void DrawSettingsOverlay()
    {
        const int cx = CanvasViewport.CanvasWidth / 2;
        _batch.Draw(_pixel, new Rectangle(0, 0, CanvasViewport.CanvasWidth, CanvasViewport.CanvasHeight), Color.Black * 0.8f);
        PixelFont.DrawCentered(_batch, _pixel, "SETTINGS", cx, 180, 7, new Color(120, 220, 255));

        string[] rows =
        {
            $"MASTER VOLUME: {(int)MathF.Round(_settings.MasterVolume * 100)}%",
            $"SFX VOLUME:    {(int)MathF.Round(_settings.SfxVolume * 100)}%",
            $"MUSIC VOLUME:  {(int)MathF.Round(_settings.MusicVolume * 100)}%",
            $"MUSIC:         {(_settings.MusicEnabled ? "ON" : "OFF")}",
            $"DISPLAY:       {(_settings.WindowMode == WindowMode.BorderlessFullscreen ? "BORDERLESS" : "WINDOWED")}",
            $"VSYNC:         {(_settings.VSync ? "ON" : "OFF")}",
        };

        for (var i = 0; i < rows.Length; i++)
        {
            var selected = i == _settingsIndex;
            var color = selected ? new Color(255, 225, 100) : Color.White * 0.85f;
            var prefix = selected ? "> " : "  ";
            PixelFont.DrawString(_batch, _pixel, prefix + rows[i], cx - 340, 310 + i * 70, 4, color);
        }

        PixelFont.DrawCentered(_batch, _pixel, "[UP/DOWN] SELECT   [LEFT/RIGHT] ADJUST   [TAB] CLOSE", cx, 800, 3, Color.White * 0.7f);
    }
}
