using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SilverSight.Engine.Input;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Debug;
using SilverSight.Game.Input;
using SilverSight.Game.Rendering;
using SilverSight.Game.Scenes;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Player;

namespace SilverSight;

/// <summary>
/// The window and main loop. Each frame: read devices, run 0 to 5 fixed 60 Hz sim steps, redraw the 3D scene
/// if it is due, then present. Mouse look reaches the camera every frame, between steps.
/// </summary>
/// <remarks>The base class is written in full because <c>Game</c> alone means the SilverSight.Game namespace here.</remarks>
public sealed class GameHost : Microsoft.Xna.Framework.Game
{
    private const int SceneWidth = 426;
    private const int SceneHeight = 240;
    private const int WindowScale = 3;
    private const int SmokeFrames = 30;

    private readonly LaunchOptions _options;
    private readonly FixedTimestep _clock = new();
    private readonly SceneRefreshClock _sceneClock = new();
    private readonly InputDevices _devices = new();
    private readonly CommandReader _reader = new();
    private readonly DebugToggles _toggles = new();
    private readonly Spectator _spectator = new(new System.Numerics.Vector3(0f, 1.6f, 4f), yaw: 0f, pitch: -0.38f);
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
            SynchronizeWithVerticalRetrace = true,
        };

        // FixedTimestep is the only clock, so MonoGame's own fixed step stays off.
        IsFixedTimeStep = false;
        Content.RootDirectory = "Content";
        Window.Title = "SilverSight";
        Window.AllowUserResizing = true;
    }

    /// <summary>True when the mouse should be captured for look: never in a smoke run, and only while focused.</summary>
    private bool WantsMouse => _options.SmokePath is null && IsActive;

    /// <inheritdoc />
    protected override void LoadContent()
    {
        _target = new RetroTarget(GraphicsDevice, SceneWidth, SceneHeight);
        _scene = new StartScene(
            GraphicsDevice, Content.Load<Effect>("Shaders/World"), Content.Load<Effect>("Shaders/Proof"));
    }

    /// <inheritdoc />
    protected override void Update(GameTime gameTime)
    {
        float frameSeconds = (float)gameTime.ElapsedGameTime.TotalSeconds;

        _devices.Poll(Window, WantsMouse);
        IsMouseVisible = !_devices.MouseCaptured;
        HandleDebugKeys();

        // A smoke run ignores the devices, so its picture never depends on what is pressed elsewhere.
        bool readDevices = _options.SmokePath is null;
        if (readDevices)
        {
            _reader.AddFrame(_devices.MouseDelta, _devices.Pad.ThumbSticks.Right, _devices.WheelDelta, frameSeconds);
        }

        int steps = _clock.Advance(gameTime.ElapsedGameTime.TotalSeconds);
        for (int i = 0; i < steps; i++)
        {
            PlayerCommand command = readDevices
                ? _reader.TakeCommand(_devices.Keyboard, _devices.Mouse, _devices.Pad)
                : PlayerCommand.Idle;
            _spectator.Step(command, (float)_clock.StepSeconds);
            _scene?.Update((float)_clock.StepSeconds);
        }

        base.Update(gameTime);
    }

    /// <inheritdoc />
    protected override void Draw(GameTime gameTime)
    {
        if (_target is not null && _scene is not null)
        {
            if (_sceneClock.Tick(gameTime.ElapsedGameTime.TotalSeconds, _toggles.SceneRefreshHz))
            {
                Matrix view = CameraView.FromSpectator(
                    _spectator, (float)_clock.Alpha, _reader.PendingYaw, _reader.PendingPitch);
                _scene.Draw(_target, view, _toggles.Look);
            }

            // The HUD will be drawn here every frame, whether or not the scene was redrawn.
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

    /// <summary>Esc quits until there is a pause screen; F2 cycles the scene redraw rate.</summary>
    private void HandleDebugKeys()
    {
        if (_devices.Keyboard.IsKeyDown(Keys.Escape))
        {
            Exit();
        }

        if (_devices.WasKeyPressed(Keys.F2))
        {
            _toggles.CycleSceneRefresh();
            _sceneClock.ForceRefresh();
            Window.Title = $"SilverSight · scene {_toggles.SceneRefreshHz} Hz";
        }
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
