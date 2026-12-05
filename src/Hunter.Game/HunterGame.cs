using Hunter.Sim;
using Microsoft.Xna.Framework;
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
            _world.Tick(_input.Sample(new Vector2(h.X, h.Y - Tuning.HunterHeight / 2), View));
            _accumulator -= Tuning.Dt;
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
        _batch.Draw(_pixel, new Rectangle((int)(x - Tuning.HunterWidth / 2), (int)(y - Tuning.HunterHeight),
            (int)Tuning.HunterWidth, (int)Tuning.HunterHeight), new Color(255, 190, 80));
        foreach (var p in _world.Projectiles)
        {
            if (!p.Active) continue;
            var px = MathHelper.Lerp(p.PrevX, p.X, alpha);
            var py = MathHelper.Lerp(p.PrevY, p.Y, alpha);
            var ang = MathF.Atan2(p.VY, p.VX);
            _batch.Draw(_pixel, new Vector2(px, py), null, new Color(90, 220, 255), ang, new Vector2(0.5f, 0.5f), new Vector2(36, 8), SpriteEffects.None, 0);
        }
        if (_world.MuzzleFlashTicks > 0)
            _batch.Draw(_pixel, new Vector2(_world.MuzzleX, _world.MuzzleY), null, new Color(200, 245, 255), 0f, new Vector2(0.5f, 0.5f), new Vector2(28, 28), SpriteEffects.None, 0);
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
