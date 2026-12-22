using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SilverSight.Engine.Input;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Art;
using SilverSight.Game.Debug;
using SilverSight.Game.Input;
using SilverSight.Game.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Player;
using SilverSight.Sim.World;

namespace SilverSight;

/// <summary>
/// The window and main loop. Each frame: read devices, run 0 to 5 fixed 60 Hz sim steps, turn the sim's events
/// into changes to the view, redraw the 3D scene if it is due, then present it with the debug overlay on top.
/// Mouse look reaches the camera every frame.
/// </summary>
/// <remarks>The base class is written in full because <c>Game</c> alone means the SilverSight.Game namespace here.</remarks>
public sealed class GameHost : Microsoft.Xna.Framework.Game
{
    /// <summary>The window starts at this multiple of 240 lines: 720 tall.</summary>
    private const int WindowScale = 3;
    private const int SmokeFrames = 30;

    /// <summary>How far ahead of the eye a test flash goes off, and how far it lights. First guesses for R4's muzzle flash.</summary>
    private const float FlashAhead = 0.6f;
    private const float FlashRadius = 7f;

    private readonly LaunchOptions _options;
    private readonly FixedTimestep _clock = new();
    private readonly SceneRefreshClock _sceneClock = new();
    private readonly InputDevices _devices = new();
    private readonly CommandReader _reader = new();
    private readonly DebugToggles _toggles = new();
    private readonly FrameStats _stats = new();
    private readonly DynamicLights _lights = new();
    private readonly Level _level;
    private readonly GameSim _sim;
    private Spectator _spectator;
    private int _spectatorRoom = -1;
    private RetroTarget? _target;
    private TextureSet? _textures;
    private LevelView? _view;
    private LineBatch? _lines;
    private DebugOverlay? _overlay;
    private int _framesDrawn;
    private int _stepsThisFrame;

    /// <summary>Sets up the window and the sim.</summary>
    public GameHost(LaunchOptions options)
    {
        _options = options;
        foreach (string warning in options.Warnings)
        {
            Console.WriteLine($"Launch argument ignored: {warning}");
        }

        _level = Level.Build(HalcyonRig.Build(out IReadOnlyList<string> builderProblems));
        foreach (string problem in builderProblems.Concat(_level.Problems))
        {
            Console.WriteLine($"Level problem: {problem}");
        }

        string pad = options.Bay is null ? HalcyonRig.StartPad : $"bay.{options.Bay}";
        if (_level.FindPad(pad) is null)
        {
            Console.WriteLine($"There is no bay '{options.Bay}'; starting at the usual place.");
            pad = HalcyonRig.StartPad;
        }

        _sim = GameSim.AtPad(_level, pad);
        if (options.DoorsOpen)
        {
            Array.Fill(_sim.State.DoorOpen, 1f);
        }

        foreach (string lampId in options.BreakLamps)
        {
            int lamp = FindLamp(lampId);
            if (lamp < 0 || !_sim.BreakLamp(lamp))
            {
                Console.WriteLine($"There is no lamp '{lampId}' to break.");
            }
        }

        // Run the clock on, so a picture can catch a searchlight at a chosen point of its sweep.
        for (int i = 0; i < (int)(options.StartSeconds / _clock.StepSeconds); i++)
        {
            _sim.Step(PlayerCommand.Idle, (float)_clock.StepSeconds);
        }

        if (options.FourByThree)
        {
            _toggles.CycleSize();
        }

        if (options.MapLines)
        {
            _toggles.ToggleMapLines();
        }

        _spectator = new Spectator(_sim.Player.Eye, _sim.Player.Yaw, 0f);
        if (options.View is ViewPlacement view)
        {
            _spectator = new Spectator(view.Position, MathHelper.ToRadians(view.YawDegrees), MathHelper.ToRadians(view.PitchDegrees));
            _toggles.ToggleFlyCamera();
        }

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
        _textures = TextureFiles.LoadSet(GraphicsDevice);
        _view = new LevelView(GraphicsDevice, Content.Load<Effect>("Shaders/World"), _level, _sim.State, _textures);
        _lines = new LineBatch(GraphicsDevice);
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

            // The free camera takes the controls while it is out; the player stands still but the world goes on.
            float stepSeconds = (float)_clock.StepSeconds;
            if (_toggles.FlyCamera)
            {
                _spectator.Step(command, stepSeconds);
                _sim.Step(PlayerCommand.Idle, stepSeconds);
            }
            else
            {
                _sim.Step(command, stepSeconds);
            }
        }

        if (_options.Flash)
        {
            // Held alight for a picture: a new flash every frame, a little ahead of the camera.
            (System.Numerics.Vector3 eye, float yaw, float pitch) = _toggles.FlyCamera
                ? (_spectator.Position, _spectator.Yaw, _spectator.Pitch)
                : (_sim.Player.Eye, _sim.Player.Yaw, _sim.Player.Pitch);
            _sim.Flash(eye + Spectator.Forward(yaw, pitch) * FlashAhead, FlashRadius);
        }

        _lights.Update(frameSeconds);
        ApplyEvents();
        base.Update(gameTime);
    }

    /// <inheritdoc />
    protected override void Draw(GameTime gameTime)
    {
        if (_target is null || _view is null || _overlay is null || _lines is null)
        {
            base.Draw(gameTime);
            return;
        }

        bool redraw = _sceneClock.Tick(gameTime.ElapsedGameTime.TotalSeconds, _toggles.SceneRefreshHz);
        if (redraw)
        {
            float alpha = (float)_clock.Alpha;
            CameraPose camera = _toggles.FlyCamera
                ? CameraView.FromSpectator(_level, _spectator, alpha, _reader.PendingYaw, _reader.PendingPitch, _spectatorRoom)
                : CameraView.FromPlayer(_level, _sim.Player, alpha, _reader.PendingYaw, _reader.PendingPitch);
            _spectatorRoom = camera.Room;

            _target.Wireframe = _toggles.Wireframe;
            _view.Draw(_target, camera, _toggles.Look, _lights, _sim.Seconds);
            if (_toggles.MapLines)
            {
                LevelOverlay.Add(_lines, _level, _sim.State, _view.Portals, _sim.Player);
                _lines.Draw(_view.View, _view.Projection);
            }

            _target.End();
        }

        _target.Present();

        _stats.AddFrame(gameTime.ElapsedGameTime.TotalSeconds, _stepsThisFrame, redraw);
        if (_toggles.OverlayVisible)
        {
            _overlay.Update(_stats, _toggles, _view.TriangleCount, (_target.Width, _target.Height), Readout(_view));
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
            _lines?.Dispose();
            _view?.Dispose();
            _textures?.Dispose();
            _target?.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>Turns what the sim reported into changes to the view. Sound joins in here in R4.</summary>
    private void ApplyEvents()
    {
        foreach (SimEvent simEvent in _sim.Events)
        {
            switch (simEvent.Kind)
            {
                case SimEventKind.LampBroken:
                    _view?.RebuildForLamp(simEvent.Subject);
                    break;

                case SimEventKind.Flash:
                    _lights.AddFlash(_level, _sim.State, simEvent.Position, simEvent.Amount);
                    break;
            }
        }

        _sim.Events.Clear();
    }

    private int FindLamp(string id)
    {
        for (int i = 0; i < _level.Lamps.Count; i++)
        {
            if (_level.Lamps[i].Def.Id == id)
            {
                return i;
            }
        }

        return -1;
    }

    private PlayerReadout Readout(LevelView view)
    {
        PlayerBody player = _sim.Player;
        string stance = player.OnLadder ? "LADDER" : !player.Grounded ? "AIR" : player.Crouched ? "CROUCH" : "GROUND";
        float speed = new System.Numerics.Vector2(player.Velocity.X, player.Velocity.Z).Length();
        string room = player.Room >= 0 ? _level.Rooms[player.Room].Def.Id : "NOWHERE";
        return new PlayerReadout(room, player.Position, speed, stance, view.Portals.Visible.Count, _level.Rooms.Count);
    }

    /// <summary>Esc quits until there is a pause screen. F1 to F9 flip the debug switches; F12 saves a picture.</summary>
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
        else if (_devices.WasKeyPressed(Keys.F8))
        {
            // The free camera sets off from wherever the player is looking.
            _toggles.ToggleFlyCamera();
            if (_toggles.FlyCamera)
            {
                _spectator = new Spectator(_sim.Player.Eye, _sim.Player.Yaw, _sim.Player.Pitch);
                _spectatorRoom = _sim.Player.Room;
            }
        }
        else if (_devices.WasKeyPressed(Keys.F9)) _toggles.ToggleMapLines();
        else if (_devices.WasKeyPressed(Keys.F10))
        {
            // Stand-ins until there are guns: break the nearest lamp, or let off a flash.
            _sim.BreakLamp(_sim.NearestLitLamp(_sim.Player.Eye));
        }
        else if (_devices.WasKeyPressed(Keys.F11))
        {
            _sim.Flash(_sim.Player.Eye + _sim.Player.Forward * FlashAhead, FlashRadius);
        }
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
