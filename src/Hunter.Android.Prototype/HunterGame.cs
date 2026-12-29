using Hunter.Sim;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Hunter.Game;

/// <summary>Android prototype shell: custom fixed 60 Hz loop with 1920x1080 letterboxed canvas and touch overlay.</summary>
public sealed class HunterGame : Microsoft.Xna.Framework.Game
{
    public const int MaxTrail = 12;
    const double MaxFrameDeltaSeconds = 0.25;
    const float ParticleDrag = 0.9f;
    static readonly Color ClearColor = new(10, 12, 22);

    readonly GraphicsDeviceManager _graphics;
    readonly TouchControls _touch = new();
    readonly ActionInput _input;
    SpriteBatch _batch = null!;
    Texture2D _pixel = null!;
    HunterAssets _hunterAssets = null!;
    RenderTarget2D _canvas = null!;
    SimulationWorld _world = null!;
    Camera2D _camera = null!;
    AudioBank _audio = null!;
    double _accumulator;
    int _hitFxTicks = int.MaxValue / 2;
    readonly List<Particle> _particles = new();
    readonly List<HunterTrailSample> _trail = new();
    readonly Random _fxRng = new(1);
    float _stridePhase;

    readonly GameSettings _settings;
    BestRunRecord? _bestRun;
    RunSummary? _endSummary;
    bool _isNewBest;
    readonly OverlayController _overlay = new();

    public HunterGame()
    {
        _input = new ActionInput(_touch);
        _settings = UserDataStore.LoadSettings();
        _bestRun = UserDataStore.LoadBestRun(_settings.Difficulty);

        _graphics = new GraphicsDeviceManager(this)
        {
            IsFullScreen = true,
            SupportedOrientations = DisplayOrientation.LandscapeLeft | DisplayOrientation.LandscapeRight,
        };
        IsFixedTimeStep = false;
    }

    protected override void LoadContent()
    {
        _batch = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
        _hunterAssets = HunterAssets.Load(GraphicsDevice);
        _canvas = new RenderTarget2D(GraphicsDevice, CanvasViewport.CanvasWidth, CanvasViewport.CanvasHeight);
        _audio = new AudioBank();
        ApplyAudioSettings();
        StartNewRun();
    }

    void StartNewRun()
    {
        var runSeed = Random.Shared.Next(1, int.MaxValue);
        var room = RoomGenerator.Generate(runSeed);
        _world = new SimulationWorld(
            room.Map,
            room.Spawn,
            runSeed,
            portal: room.Portal,
            difficulty: _settings.Difficulty,
            spriteMetadata: _hunterAssets.Metadata);
        _bestRun = UserDataStore.LoadBestRun(_world.Difficulty);
        _camera = new Camera2D(room.Map.Width * Tuning.TileSize, room.Map.Height * Tuning.TileSize);
        _camera.Snap(room.Spawn.X, room.Spawn.Y);
        _particles.Clear();
        _trail.Clear();
        _stridePhase = 0f;
        _hitFxTicks = int.MaxValue / 2;
        _endSummary = null;
        _isNewBest = false;
        _overlay.ResetForNewRun();
        _accumulator = 0;

        _world.HunterHit += () => { _hitFxTicks = 0; _audio.PlayHunterHit(); };
        _world.EnemyHit += (x, y, dx, dy) =>
        {
            SpawnBurst(new BurstParams(x, y, dx, dy, 6, 320, 7, 12, new Color(255, 220, 120)));
            _audio.PlayEnemyHit();
        };
        _world.EnemyKilled += (x, y, dx, dy) =>
        {
            SpawnBurst(new BurstParams(x, y, dx, dy, 18, 520, 12, 22, new Color(255, 110, 70)));
            _audio.PlayEnemyKill();
        };
        _world.ShotFired += (pitch, volume) => _audio.PlayShot(pitch, volume);
        _world.RoomTransitioned += _ => OnRoomTransitioned();
        _world.RunEnded += OnRunEnded;

        _world.StartWave();
    }

    void OnRoomTransitioned()
    {
        _camera = new Camera2D(_world.Map.Width * Tuning.TileSize, _world.Map.Height * Tuning.TileSize);
        _camera.Snap(_world.Hunter.X, _world.Hunter.Y);
        _particles.Clear();
        _trail.Clear();
        _stridePhase = 0f;
    }

    void OnRunEnded()
    {
        _endSummary = _world.GetRunSummary();
        var (best, isNew) = UserDataStore.RecordRunIfBest(_endSummary.Value);
        _bestRun = best;
        _isNewBest = isNew;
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
        _hunterAssets?.Dispose();
        _audio?.Dispose();
        base.UnloadContent();
    }

    void SpawnBurst(BurstParams burst)
    {
        var baseAng = MathF.Atan2(burst.DirY, burst.DirX);
        for (var i = 0; i < burst.Count; i++)
        {
            var spread = ((float)_fxRng.NextDouble() - 0.5f) * MathF.PI * 1.1f;
            var angle = baseAng + spread;
            var speed = burst.Speed * (0.4f + 0.6f * (float)_fxRng.NextDouble());
            _particles.Add(new Particle
            {
                X = burst.X,
                Y = burst.Y,
                VX = MathF.Cos(angle) * speed,
                VY = MathF.Sin(angle) * speed,
                Size = burst.Size,
                Ticks = burst.LifeTicks,
                MaxTicks = burst.LifeTicks,
                Color = burst.Color,
            });
        }
    }

    CanvasViewport View => CanvasViewport.Fit(
        GraphicsDevice.PresentationParameters.BackBufferWidth,
        GraphicsDevice.PresentationParameters.BackBufferHeight);

    protected override void Update(GameTime gameTime)
    {
        var activeOverlay = _overlay.GetActiveOverlay(_world.IsDraftOpen, _world.IsRunOver);
        _touch.Update(View, activeOverlay, _overlay.IsNewRunConfirmOpen);

        var keys = Keyboard.GetState();
        var pad = GamePad.GetState(PlayerIndex.One);
        if (HandleMenus(keys, pad))
        {
            base.Update(gameTime);
            return;
        }

        _accumulator += Math.Min(gameTime.ElapsedGameTime.TotalSeconds, MaxFrameDeltaSeconds);
        while (_accumulator >= Tuning.Dt)
        {
            StepSimulationTick();
            _accumulator -= Tuning.Dt;
        }
        base.Update(gameTime);
    }

    bool HandleMenus(KeyboardState keys, GamePadState pad)
    {
        if (_touch.TappedDraftCard is int cardIndex && _world.IsDraftOpen && !_overlay.IsSettingsOpen)
        {
            if (cardIndex >= 0 && cardIndex < _world.DraftChoices.Count)
                _world.SelectDraftChoice(cardIndex);
            return true;
        }

        var raw = SampleOverlayInput(keys, pad);
        var result = _overlay.Update(
            raw,
            _settings,
            _world.IsDraftOpen,
            _world.DraftChoices.Count,
            _world.IsRunOver);

        if (_touch.TappedSettingsRow is int row && _overlay.IsSettingsOpen)
        {
            result = ApplyTouchSettingsTap(row, _touch.TappedSettingsRightSide);
        }

        if (result.SelectedDraftIndex.HasValue)
            _world.SelectDraftChoice(result.SelectedDraftIndex.Value);

        if (result.StartNewRun) StartNewRun();
        if (result.ApplyAudio) ApplyAudioSettings();
        if (result.SaveSettings) UserDataStore.SaveSettings(_settings);

        return result.IsSimulationPaused;
    }

    OverlayStepResult ApplyTouchSettingsTap(int row, bool rightSide)
    {
        var delta = rightSide ? 1 : -1;
        var applyAudio = false;
        var save = false;
        var startNewRun = false;

        switch (row)
        {
            case 0:
                _settings.MasterVolume = Math.Clamp(_settings.MasterVolume + delta * OverlayController.VolumeStep, 0f, 1f);
                applyAudio = true;
                save = true;
                break;
            case 1:
                _settings.SfxVolume = Math.Clamp(_settings.SfxVolume + delta * OverlayController.VolumeStep, 0f, 1f);
                applyAudio = true;
                save = true;
                break;
            case 2:
                _settings.MusicVolume = Math.Clamp(_settings.MusicVolume + delta * OverlayController.VolumeStep, 0f, 1f);
                applyAudio = true;
                save = true;
                break;
            case 3:
                _settings.MusicEnabled = !_settings.MusicEnabled;
                applyAudio = true;
                save = true;
                break;
            case 6:
                _settings.Difficulty = (Difficulty)(((int)_settings.Difficulty + 1) % 3);
                save = true;
                break;
            case 7:
                StartNewRun();
                startNewRun = true;
                break;
        }

        return new OverlayStepResult(
            ActiveOverlay.Settings,
            IsSimulationPaused: true,
            SelectedDraftIndex: null,
            ApplyAudio: applyAudio,
            ApplyDisplay: false,
            SaveSettings: save,
            StartNewRun: startNewRun);
    }

    OverlayRawInput SampleOverlayInput(KeyboardState keys, GamePadState pad)
    {
        var backPressed = pad.IsConnected && pad.Buttons.Back == ButtonState.Pressed;
        return new OverlayRawInput(
            ToggleSettings: _touch.ToggleSettingsTapped || AnyKeyDown(keys, Keys.Tab, Keys.F1) || AnyPadDown(pad, Buttons.Start),
            Up: AnyKeyDown(keys, Keys.Up, Keys.W) || AnyPadDown(pad, Buttons.DPadUp, Buttons.LeftThumbstickUp),
            Down: AnyKeyDown(keys, Keys.Down, Keys.S) || AnyPadDown(pad, Buttons.DPadDown, Buttons.LeftThumbstickDown),
            Left: AnyKeyDown(keys, Keys.Left, Keys.A) || AnyPadDown(pad, Buttons.DPadLeft, Buttons.LeftThumbstickLeft),
            Right: AnyKeyDown(keys, Keys.Right, Keys.D) || AnyPadDown(pad, Buttons.DPadRight, Buttons.LeftThumbstickRight),
            Activate: _touch.ConfirmYesTapped || AnyKeyDown(keys, Keys.Enter, Keys.Space) || AnyPadDown(pad, Buttons.A),
            Cancel: _touch.ConfirmCancelTapped || backPressed || AnyKeyDown(keys, Keys.Escape) || AnyPadDown(pad, Buttons.B),
            DraftSelect: AnyKeyDown(keys, Keys.Enter) || AnyPadDown(pad, Buttons.X),
            Restart: _touch.RestartTapped || AnyKeyDown(keys, Keys.R, Keys.Enter) || AnyPadDown(pad, Buttons.A));
    }

    static bool AnyKeyDown(KeyboardState keys, params Keys[] candidates)
    {
        foreach (var key in candidates)
            if (keys.IsKeyDown(key)) return true;
        return false;
    }

    static bool AnyPadDown(GamePadState pad, params Buttons[] candidates)
    {
        if (!pad.IsConnected) return false;
        foreach (var button in candidates)
            if (pad.IsButtonDown(button)) return true;
        return false;
    }

    void StepSimulationTick()
    {
        var hunter = _world.Hunter;
        var snap = _input.Sample(new Vector2(hunter.X, hunter.Y - Tuning.HunterHeight / 2f), View, _camera);
        RecordHunterTrail(hunter, snap);

        _world.Tick(snap);
        _stridePhase = HunterPose.StepStridePhase(_stridePhase, _world.Hunter.VX, _world.Hunter.Grounded, Tuning.Dt);
        _camera.Update(_world.Hunter.X, _world.Hunter.Y, _world.Hunter.VX, snap.AimX, _world.Hunter.Flow, Tuning.Dt);
        if (_hitFxTicks < int.MaxValue / 2) _hitFxTicks++;

        UpdateParticles();
    }

    void RecordHunterTrail(HunterState hunter, InputSnapshot snap)
    {
        var pose = HunterPose.Compute(hunter.Grounded, hunter.VX, hunter.VY, snap.AimX, snap.AimY, _stridePhase);
        var selection = HunterSpritePose.Select(hunter.Grounded, hunter.VX, hunter.VY, _stridePhase, _world.TickCount, pose.Facing);
        _trail.Add(new HunterTrailSample(hunter.X, hunter.Y, selection));
        if (_trail.Count > MaxTrail) _trail.RemoveAt(0);
    }

    void UpdateParticles()
    {
        for (var i = _particles.Count - 1; i >= 0; i--)
        {
            var pt = _particles[i];
            pt.X += pt.VX * Tuning.Dt;
            pt.Y += pt.VY * Tuning.Dt;
            pt.VX *= ParticleDrag;
            pt.VY *= ParticleDrag;
            if (--pt.Ticks <= 0) _particles.RemoveAt(i);
            else _particles[i] = pt;
        }
    }

    Matrix CameraMatrix =>
        Matrix.CreateTranslation(-_camera.X, -_camera.Y, 0f) *
        Matrix.CreateScale(_camera.Zoom, _camera.Zoom, 1f) *
        Matrix.CreateTranslation(CanvasViewport.CanvasWidth / 2f, CanvasViewport.CanvasHeight / 2f, 0f);

    protected override void Draw(GameTime gameTime)
    {
        var alpha = (float)(_accumulator / Tuning.Dt);
        GraphicsDevice.SetRenderTarget(_canvas);
        GraphicsDevice.Clear(ClearColor);

        _batch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: CameraMatrix);
        GameRenderer.DrawWorld(_batch, _pixel, _hunterAssets, _world, _input, _trail, _particles, _hitFxTicks, _stridePhase, alpha);
        _batch.End();

        _batch.Begin(samplerState: SamplerState.PointClamp);
        GameOverlays.DrawHudAndOverlays(
            _batch, _pixel, _world, _hitFxTicks, _overlay, _settings, _endSummary, _bestRun, _isNewBest);
        _touch.Draw(_batch, _pixel, _overlay.GetActiveOverlay(_world.IsDraftOpen, _world.IsRunOver));
        _batch.End();

        GraphicsDevice.SetRenderTarget(null);
        GraphicsDevice.Clear(Color.Black);
        var viewport = View;
        _batch.Begin(samplerState: SamplerState.LinearClamp);
        _batch.Draw(_canvas, new Rectangle(
            (int)Math.Round(viewport.OffsetX),
            (int)Math.Round(viewport.OffsetY),
            (int)Math.Round(CanvasViewport.CanvasWidth * viewport.Scale),
            (int)Math.Round(CanvasViewport.CanvasHeight * viewport.Scale)), Color.White);
        _batch.End();
        base.Draw(gameTime);
    }
}
