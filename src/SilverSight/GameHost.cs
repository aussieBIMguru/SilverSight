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
/// if it is due, then present it with the debug overlay on top. Mouse look reaches the camera every frame.
/// </summary>
/// <remarks>The base class is written in full because <c>Game</c> alone means the SilverSight.Game namespace here.</remarks>
public sealed class GameHost : Microsoft.Xna.Framework.Game
{
    /// <summary>The window starts at this multiple of 240 lines: 720 tall.</summary>
    private const int WindowScale = 3;
    private const int SmokeFrames = 30;

    private readonly LaunchOptions _options;
    private readonly FixedTimestep _clock = new();
    private readonly SceneRefreshClock _sceneClock = new();
    private readonly InputDevices _devices = new();
    private readonly CommandReader _reader = new();
    private readonly DebugToggles _toggles = new();
    private readonly FrameStats _stats = new();
    private readonly Spectator _spectator;
    private RetroTarget? _target;
    private RoomScene? _scene;
    private DebugOverlay? _overlay;
    private int _framesDrawn;
    private int _stepsThisFrame;

    /// <summary>Sets up the window.</summary>
    public GameHost(LaunchOptions options)
    {
        _options = options;
        foreach (string warning in options.Warnings)
        {
            Console.WriteLine($"Launch argument ignored: {warning}");
        }

        if (options.FourByThree)
        {
            _toggles.CycleSize();
        }

        _spectator = options.View is ViewPlacement view
            ? new Spectator(view.Position, MathHelper.ToRadians(view.YawDegrees), MathHelper.ToRadians(view.PitchDegrees))
            : new Spectator(RoomScene.Spawn.Position, RoomScene.Spawn.Yaw, RoomScene.Spawn.Pitch);

        _ = new GraphicsDeviceManager(this)
        {
            // HiDef means Direct3D feature level 10+, which our shader model 4 effects need. The default,
            // Reach, rejects them with E_INVALIDARG when the effect loads.
            GraphicsProfile = GraphicsProfile.HiDef,
            PreferredBackBufferWidth = 426 * WindowScale,
            PreferredBackBufferHeight = 240 * WindowScale,
            SynchronizeWithVerticalRetrace = true,
        };

        // FixedTimestep is the only clock, so MonoGame's own fixed step stays off.
        IsFixedTimeStep = false;
        Content.RootDirectory = "Content";
        Window.Title = "SilverSight";
        Window.AllowUserResizing = true;
    }

    /// <summary>True when devices drive the game: never in a smoke run, so its picture is repeatable.</summary>
    private bool ReadsDevices => _options.SmokePath is null;

    /// <inheritdoc />
    protected override void LoadContent()
    {
        (int width, int height) = _toggles.Resolution;
        _target = new RetroTarget(GraphicsDevice, width, height);
        _scene = new RoomScene(GraphicsDevice, Content.Load<Effect>("Shaders/World"));
        _overlay = new DebugOverlay(GraphicsDevice);
    }

    /// <inheritdoc />
    protected override void Update(GameTime gameTime)
    {
        float frameSeconds = (float)gameTime.ElapsedGameTime.TotalSeconds;

        _devices.Poll(Window, captureMouse: ReadsDevices && IsActive);
        IsMouseVisible = !_devices.MouseCaptured;
        if (ReadsDevices)
        {
            HandleDebugKeys();
            _reader.AddFrame(_devices.MouseDelta, _devices.Pad.ThumbSticks.Right, _devices.WheelDelta, frameSeconds);
        }

        _stepsThisFrame = _clock.Advance(gameTime.ElapsedGameTime.TotalSeconds);
        for (int i = 0; i < _stepsThisFrame; i++)
        {
            PlayerCommand command = ReadsDevices
                ? _reader.TakeCommand(_devices.Keyboard, _devices.Mouse, _devices.Pad)
                : PlayerCommand.Idle;
            _spectator.Step(command, (float)_clock.StepSeconds);
        }

        base.Update(gameTime);
    }

    /// <inheritdoc />
    protected override void Draw(GameTime gameTime)
    {
        if (_target is null || _scene is null || _overlay is null)
        {
            base.Draw(gameTime);
            return;
        }

        bool redraw = _sceneClock.Tick(gameTime.ElapsedGameTime.TotalSeconds, _toggles.SceneRefreshHz);
        if (redraw)
        {
            Matrix view = CameraView.FromSpectator(
                _spectator, (float)_clock.Alpha, _reader.PendingYaw, _reader.PendingPitch);
            _target.Wireframe = _toggles.Wireframe;
            _scene.Draw(_target, view, _toggles.Look);
        }

        _target.Present();

        _stats.AddFrame(gameTime.ElapsedGameTime.TotalSeconds, _stepsThisFrame, redraw);
        if (_toggles.OverlayVisible)
        {
            _overlay.Update(_stats, _toggles, _scene.TriangleCount, (_target.Width, _target.Height));
            _overlay.Draw(_target.PresentedArea);
        }

        FinishSmokeRun(_target);
        base.Draw(gameTime);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _overlay?.Dispose();
            _scene?.Dispose();
            _target?.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>Esc quits until there is a pause screen. F1 to F7 flip the debug switches; F12 saves a picture.</summary>
    private void HandleDebugKeys()
    {
        if (_devices.Keyboard.IsKeyDown(Keys.Escape))
        {
            Exit();
        }

        bool changed = true;
        if (_devices.WasKeyPressed(Keys.F1))
        {
            _toggles.CycleSize();
            (int width, int height) = _toggles.Resolution;
            _target?.Resize(width, height);
        }
        else if (_devices.WasKeyPressed(Keys.F2)) _toggles.CycleSceneRefresh();
        else if (_devices.WasKeyPressed(Keys.F3)) _toggles.ToggleFilter();
        else if (_devices.WasKeyPressed(Keys.F4)) _toggles.ToggleFog();
        else if (_devices.WasKeyPressed(Keys.F5)) _toggles.ToggleDither();
        else if (_devices.WasKeyPressed(Keys.F6)) _toggles.ToggleWireframe();
        else if (_devices.WasKeyPressed(Keys.F7)) _toggles.ToggleOverlay();
        else if (_devices.WasKeyPressed(Keys.F12)) SaveScreenshot();
        else changed = false;

        if (changed)
        {
            _sceneClock.ForceRefresh();
        }
    }

    /// <summary>Saves the low-res picture to a time-stamped file in screenshots/ beside the exe.</summary>
    private void SaveScreenshot()
    {
        if (_target is null)
        {
            return;
        }

        string path = Path.Combine(AppContext.BaseDirectory, "screenshots", $"shot_{DateTime.Now:yyyyMMdd_HHmmss}.png");
        try
        {
            _target.SavePng(path);
            Console.WriteLine($"Saved {path}");
        }
        catch (IOException error)
        {
            Console.WriteLine($"Couldn't save a screenshot: {error.Message}");
        }
    }

    /// <summary>
    /// In a smoke run, saves the low-res picture and the whole window after a few frames, then closes the game.
    /// </summary>
    private void FinishSmokeRun(RetroTarget target)
    {
        if (_options.SmokePath is null || ++_framesDrawn != SmokeFrames)
        {
            return;
        }

        target.SavePng(_options.SmokePath);
        target.SaveWindowPng(Path.ChangeExtension(_options.SmokePath, null) + "_window.png");
        Console.WriteLine($"Smoke run OK: {Path.GetFullPath(_options.SmokePath)}");
        Exit();
    }
}
