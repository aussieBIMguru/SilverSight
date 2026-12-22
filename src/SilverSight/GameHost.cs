using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Scenes;
using SilverSight.Sim.Core;

namespace SilverSight;

/// <summary>The window and main loop: a fixed 60 Hz simulation with one redraw per frame.</summary>
/// <remarks>The base class is written in full because <c>Game</c> alone means the SilverSight.Game namespace here.</remarks>
public sealed class GameHost : Microsoft.Xna.Framework.Game
{
    private const int SceneWidth = 426;
    private const int SceneHeight = 240;
    private const int WindowScale = 3;
    private const int SmokeFrames = 30;

    private readonly LaunchOptions _options;
    private readonly FixedTimestep _clock = new();
    private RetroTarget? _target;
    private StartScene? _scene;
    private int _framesDrawn;

    /// <summary>Sets up the window.</summary>
    public GameHost(LaunchOptions options)
    {
        _options = options;
        _ = new GraphicsDeviceManager(this)
        {
            // HiDef means Direct3D feature level 10+, which our shader model 4 effects need. The default,
            // Reach, rejects them with E_INVALIDARG when the effect loads.
            GraphicsProfile = GraphicsProfile.HiDef,
            PreferredBackBufferWidth = SceneWidth * WindowScale,
            PreferredBackBufferHeight = SceneHeight * WindowScale,
        };

        // FixedTimestep is the only clock, so MonoGame's own fixed step stays off.
        IsFixedTimeStep = false;
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        Window.Title = "SilverSight";
        Window.AllowUserResizing = true;
    }

    /// <inheritdoc />
    protected override void LoadContent()
    {
        _target = new RetroTarget(GraphicsDevice, SceneWidth, SceneHeight);
        _scene = new StartScene(GraphicsDevice, Content.Load<Effect>("Shaders/Proof"));
    }

    /// <inheritdoc />
    protected override void Update(GameTime gameTime)
    {
        if (Keyboard.GetState().IsKeyDown(Keys.Escape))
        {
            Exit();
        }

        int steps = _clock.Advance(gameTime.ElapsedGameTime.TotalSeconds);
        for (int i = 0; i < steps; i++)
        {
            _scene?.Update((float)_clock.StepSeconds);
        }

        base.Update(gameTime);
    }

    /// <inheritdoc />
    protected override void Draw(GameTime gameTime)
    {
        if (_target is not null && _scene is not null)
        {
            _scene.Draw(_target);
            _target.Present();
            FinishSmokeRun(_target);
        }

        base.Draw(gameTime);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _scene?.Dispose();
            _target?.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>In a smoke run, saves a picture after a few frames and closes the game.</summary>
    private void FinishSmokeRun(RetroTarget target)
    {
        if (_options.SmokePath is null || ++_framesDrawn != SmokeFrames)
        {
            return;
        }

        target.SavePng(_options.SmokePath);
        Console.WriteLine($"Smoke run OK: {Path.GetFullPath(_options.SmokePath)}");
        Exit();
    }
}
