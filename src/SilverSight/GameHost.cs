using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SilverSight.Engine.Input;
using SilverSight.Engine.Rendering;
using SilverSight.Game;
using SilverSight.Game.Art;
using SilverSight.Game.Audio;
using SilverSight.Game.Debug;
using SilverSight.Game.Hud;
using SilverSight.Game.Input;
using SilverSight.Game.Rendering;
using SilverSight.Game.Screens;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Player;
using SilverSight.Sim.World;

namespace SilverSight;

/// <summary>
/// The window and main loop. Each frame: read devices, run 0 to 5 fixed 60 Hz sim steps, hand the sim's events
/// to the presenter, redraw the 3D scene if it is due, then present it with the HUD and debug overlay on top.
/// Mouse look reaches the camera every frame.
/// </summary>
/// <remarks>
/// The base class is written in full because <c>Game</c> alone means the SilverSight.Game namespace here.
/// Split by concern: starting and restarting bays in <c>GameHost.Bay.cs</c>, the pause menu in
/// <c>GameHost.Pause.cs</c>, debug keys and pictures in <c>GameHost.Debug.cs</c>. The rules of the bays
/// themselves are in <see cref="Bays"/>, where a test can reach them.
/// </remarks>
public sealed partial class GameHost : Microsoft.Xna.Framework.Game
{
    /// <summary>The window starts at this multiple of 240 lines: 720 tall.</summary>
    private const int WindowScale = 3;

    /// <summary>The file beside the exe that holds the key, mouse and pad bindings.</summary>
    public const string BindingsFile = "bindings.json";

    // Not readonly: the pause menu changes the bay, the difficulty and the time of day for the next start.
    private LaunchOptions _options;
    private readonly FixedTimestep _clock = new();
    private readonly SceneRefreshClock _sceneClock = new();
    private readonly InputDevices _devices = new();
    private readonly CommandReader _reader;
    private readonly Rumble _rumble = new();
    private bool _padShaking;
    private readonly DebugToggles _toggles = new();
    private readonly FrameStats _stats = new();
    private Level _level;
    private GameSim _sim;
    private RigTime _time;
    private Effect? _worldEffect;
    private Spectator _spectator;
    private int _spectatorRoom = -1;
    private RetroTarget? _target;
    private TextureSet? _textures;
    private GamePresenter? _presenter;
    private HudCanvas? _hudCanvas;
    private SoundDirector? _sounds;
    private readonly HudDirector _hud = new();
    private readonly HudRenderer _hudRenderer = new();
    private DebugOverlay? _overlay;
    private int _stepsThisFrame;

    /// <summary>Sets up the window and the sim.</summary>
    public GameHost(LaunchOptions options)
    {
        _options = options;
        foreach (string warning in options.Warnings)
        {
            Console.WriteLine($"Launch argument ignored: {warning}");
        }

        // Bindings come from a file beside the exe, written with the defaults the first time so there is
        // something to edit (D-80). A smoke run reads no devices and touches no files.
        InputBindings bindings = InputBindings.CreateDefault();
        if (options.SmokePath is null)
        {
            bindings = InputBindings.LoadOrCreate(Path.Combine(AppContext.BaseDirectory, BindingsFile), out IReadOnlyList<string> problems);
            foreach (string problem in problems)
            {
                Console.WriteLine($"Bindings: {problem}");
            }
        }

        _reader = new CommandReader(bindings);
        _time = options.Night ? RigTime.Night : RigTime.Day;
        _pauseMenu = new PauseMenu(Difficulty.Find(options.Difficulty).Name, options.Night, options.Debug);
        _paused = options.Paused;
        _level = BuildRig();
        Bays.StartPad(_level, options.Bay, out bool found);
        if (!found)
        {
            Console.WriteLine($"There is no bay '{options.Bay}'; starting at the usual place.");
        }

        _sim = NewSim();
        _wrist = new WristComputer(_pauseMenu);
        if (_paused)
        {
            _wrist.Open(_sim);
            for (int turn = 0; turn < options.WristPage; turn++)
            {
                _wrist.Turn(1, _sim);
            }

            if (options.PauseOptions)
            {
                _pauseMenu.EnterOptions();
                _wrist.Write(_sim);
            }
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

            // A measured run lets frames come as fast as they can: held to the screen's rate, every frame
            // would take a sixtieth of a second whatever it cost.
            SynchronizeWithVerticalRetrace = options.BenchPath is null,
        };

        // FixedTimestep is the only clock, so MonoGame's own fixed step stays off.
        IsFixedTimeStep = false;
        Content.RootDirectory = "Content";
        Window.Title = "SilverSight";
        Window.AllowUserResizing = true;
    }

    /// <summary>True when devices drive the game: never in a smoke run or a measured one, so both are repeatable.</summary>
    private bool ReadsDevices => _options.SmokePath is null && _options.BenchPath is null;

    /// <inheritdoc />
    protected override void LoadContent()
    {
        (int width, int height) = _toggles.Resolution;
        _target = new RetroTarget(GraphicsDevice, width, height);
        _textures = TextureFiles.LoadSet(GraphicsDevice);
        PaperScreens.Photos = TextureFiles.LoadPhotos(GraphicsDevice);
        _worldEffect = Content.Load<Effect>("Shaders/World");
        _presenter = new GamePresenter(GraphicsDevice, _worldEffect, _sim, _textures);
        _hudCanvas = new HudCanvas(GraphicsDevice, width, height);

        // A smoke run goes through every step of making and playing sounds, but with the level at nothing:
        // it may run while Gavin is working, and it still proves the sound path doesn't crash.
        _sounds = new SoundDirector();
        _sounds.Player.MusicPrefix = GameSettings.MusicPrefix;
        if (!ReadsDevices)
        {
            _sounds.Player.Volume = 0f;
        }

        _overlay = new DebugOverlay(GraphicsDevice);
        if (_options.BenchPath is not null)
        {
            StartBench();
        }

        StartDesigner();
        if (OpensOnTheFrontEnd(_options))
        {
            OpenTheFrontEnd();
        }
    }

    /// <inheritdoc />
    protected override void Update(GameTime gameTime)
    {
        long updateStart = System.Diagnostics.Stopwatch.GetTimestamp();
        float frameSeconds = (float)gameTime.ElapsedGameTime.TotalSeconds;

        // Paused, the mouse is let go: the window can be left, and the first frame back gives no look.
        _devices.Poll(Window, captureMouse: ReadsDevices && IsActive && !_paused && !FlowHasThePicture && (!Editing || _flying));
        IsMouseVisible = !_devices.MouseCaptured;
        HearTheFlow(frameSeconds);
        if (Editing)
        {
            // The designer has the window: no pause menu, no sim steps, no sounds.
            UpdateDesigner(frameSeconds, gameTime.ElapsedGameTime.TotalSeconds);
            _previousPad = _devices.Pad;
            _previousMouse = _devices.Mouse;
            base.Update(gameTime);
            return;
        }

        bool smokeBack = _playTesting && !ReadsDevices && _options.EditPlay == "back" && _framesDrawn >= SmokeBackAtFrame;
        if (smokeBack || (_playTesting && ReadsDevices && _devices.WasKeyPressed(Keys.Escape)))
        {
            StopPlayTest();
            base.Update(gameTime);
            return;
        }

        // The front end: its clock runs, and while one of its screens has the picture nothing else happens.
        KeepTheCreditsInTime(frameSeconds);
        _flow?.Advance(frameSeconds);
        if (FlowHasThePicture)
        {
            StepTheFlow();

            // A scene of the ending is a set with nobody in it to play: it is stepped here (R36).
            StepTheEnding(frameSeconds, gameTime.ElapsedGameTime.TotalSeconds);
            _previousPad = _devices.Pad;
            _previousMouse = _devices.Mouse;
            _stepsThisFrame = 0;
            base.Update(gameTime);
            return;
        }

        // In one of its missions: it is told when the mission ends, and takes the keys in the moment of dying.
        WatchTheFlowsMission();
        bool dying = _flowOwnsTheMission && _flow is { Screen: FlowScreen.Casualty };
        if (dying)
        {
            // No pausing a death.
        }
        else if (ReadsDevices && (_devices.WasKeyPressed(Keys.Escape) || PadPressed(Buttons.Start)))
        {
            TogglePause();
        }
        else if (ReadsDevices && _paused)
        {
            StepPauseMenu();
        }
        else if (ReadsDevices && ShowingResults)
        {
            StepResults();
        }

        // Freshly pressed, not held: any key, the mouse button, or the pad's A. Worked out before the
        // previous states are moved on, and used below for trying again after dying.
        bool freshPress = (_devices.Keyboard.GetPressedKeyCount() > 0 && _devices.PreviousKeyboard.GetPressedKeyCount() == 0)
            || (_devices.Mouse.LeftButton == ButtonState.Pressed && _previousMouse.LeftButton == ButtonState.Released)
            || PadPressed(Buttons.A);
        _previousPad = _devices.Pad;
        _previousMouse = _devices.Mouse;
        if (_paused || ShowingResults)
        {
            // Nothing moves and nothing is heard afresh: no sim steps, no events, no timers. The picture
            // and the menu over it are still drawn. Leaving and coming back never makes the clock catch up.
            // A finished mission stands still the same way, under its results.
            _stepsThisFrame = 0;
            base.Update(gameTime);
            return;
        }

        if (ReadsDevices)
        {
            bool leavingMenu = _devices.Keyboard.IsKeyDown(Keys.Escape) || _devices.Keyboard.IsKeyDown(Keys.Enter);
            // In a test bay a press after dying starts the bay again. In a mission the casualty form does that.
            if (!_flowOwnsTheMission && Bays.ShouldRestart(_sim, freshPress && !leavingMenu))
            {
                RestartBay();
            }

            HandleDebugKeys();
            _reader.AddFrame(_devices.MouseDelta, _devices.Pad.ThumbSticks.Right, _devices.WheelDelta, frameSeconds);
        }

        _stepsThisFrame = _clock.Advance(gameTime.ElapsedGameTime.TotalSeconds);

        // Dead in a mission: at the freeze the world stops, so the frame the bars cross is the last thing seen.
        if (dying && _flow is { Clock: >= PaperScreens.DeathFreezeSeconds })
        {
            _stepsThisFrame = 0;
        }
        for (int i = 0; i < _stepsThisFrame; i++)
        {
            // A smoke run reads no devices: it holds whatever buttons the command line named, or none.
            PlayerCommand command = ReadsDevices
                ? _reader.TakeCommand(_devices.Keyboard, _devices.Mouse, _devices.Pad)
                : PlayerCommand.Idle with { Buttons = _options.Hold };

            // The gamepad gets what the mouse doesn't need: help with the aim, and Use that reloads (BRIEF §5).
            bool pad = ReadsDevices && _reader.UsingPad;
            _sim.AutoAim = pad || _options.AutoAimAlways ? _options.AutoAim : 0f;
            _sim.UseAlsoReloads = pad;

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

        if (_options.Blast && _framesDrawn == BlastAtFrame && !_blastDone)
        {
            // For a picture: an explosion that hurts nobody, ahead of the camera and near the floor.
            _blastDone = true;
            (System.Numerics.Vector3 from, float facing) = _toggles.FlyCamera ? (_spectator.Position, _spectator.Yaw) : (_sim.Player.Eye, _sim.Player.Yaw);
            _sim.Explode(from + Spectator.Forward(facing, 0f) * BlastAhead - System.Numerics.Vector3.UnitY * 0.9f, 4f, 0f);
        }

        // Everyone who listens to the sim hears the same events, then the lists are emptied.
        _presenter?.ApplyEvents(_sim);
        _hud.ApplyEvents(_sim);
        _sounds?.ApplyEvents(_sim);
        _sounds?.Update(_sim, frameSeconds);
        _rumble.ApplyEvents(_sim);
        _rumble.Update(frameSeconds);
        ShakePad();
        _sim.Events.Clear();
        _sim.Messages.Clear();
        _sim.Guards.Spoken.Clear();
        _presenter?.Update(_sim, frameSeconds);
        _hud.Update(_sim, frameSeconds);
        _updateMilliseconds = System.Diagnostics.Stopwatch.GetElapsedTime(updateStart).TotalMilliseconds;
        base.Update(gameTime);
    }

    /// <inheritdoc />
    protected override void Draw(GameTime gameTime)
    {
        if (_target is null || _presenter is null || _overlay is null || _hudCanvas is null)
        {
            base.Draw(gameTime);
            return;
        }

        // The camera and crosshair are worked out every frame, so the HUD's crosshair follows the mouse even
        // when the scene itself is redrawn less often.
        long drawStart = System.Diagnostics.Stopwatch.GetTimestamp();
        float alpha = (float)_clock.Alpha;
        System.Numerics.Vector2 crosshair = default;
        CameraPose camera = _toggles.FlyCamera
            ? CameraView.FromSpectator(_level, _spectator, alpha, _reader.PendingYaw, _reader.PendingPitch, _spectatorRoom)
            : _presenter.PlayerCamera(_sim, alpha, _reader.PendingYaw, _reader.PendingPitch, out crosshair);
        _spectatorRoom = camera.Room;

        // A measured run redraws the scene every frame: the point is what a redraw costs.
        bool redraw = _sceneClock.Tick(gameTime.ElapsedGameTime.TotalSeconds, _toggles.SceneRefreshHz) || Benching;
        if (redraw)
        {
            _target.Wireframe = _toggles.Wireframe;
            _presenter.DrawScene(_target, _sim, new SceneRequest(camera, _toggles.Look, !_toggles.FlyCamera, crosshair, _toggles.MapLines));
        }

        if (Editing)
        {
            // The designer shows the picture in a panel of its own, with no HUD.
            _hudCanvas.Begin();
            _hudCanvas.End();
            _stats.AddFrame(gameTime.ElapsedGameTime.TotalSeconds, _stepsThisFrame, redraw);
            DrawDesigner((float)gameTime.ElapsedGameTime.TotalSeconds);
            FinishSmokeRun(_target, _hudCanvas);
            base.Draw(gameTime);
            return;
        }

        // The HUD is drawn into its own low-res picture every frame, then both are scaled up to the window.
        _hudCanvas.Begin();
        if (_options.HudDemo)
        {
            _hudRenderer.Draw(_hudCanvas, HudState.DemoOf(_options.HudDemoScreen));
        }
        else if (FlowHasThePicture)
        {
            // Outside a mission everything is paper on a desk (R14). The game's last picture goes with it,
            // for the photograph on a casualty form.
            _flow!.PaperWidth = _hudCanvas.Width;
            PaperScreens.Draw(_hudCanvas, _flow!, _target.Picture);
            DrawTheEndingsWords(_hudCanvas);
            DrawTheWipe();
        }
        else if (_paused || ShowingResults)
        {
            // The game's HUD underneath, unless the free camera is out, with the wrist computer or the
            // results laid over it.
            HudState under = _toggles.FlyCamera ? default : _hud.Build(_sim, crosshair, _presenter.Weapon.Scoped);
            _hudRenderer.Draw(_hudCanvas, OverTheGame(under));
        }
        else if (!_toggles.FlyCamera)
        {
            // In a mission the casualty form says you are down; the test bays' line about pressing a key is theirs.
            // On the way down from a roof, or on a rope, there is nothing to aim, count or be told: only the picture.
            HudState playing = _hud.Build(_sim, crosshair, _presenter.Weapon.Scoped);
            playing = (_sim.Jumping ? default : _sim.RopingIn ? new HudState { Message = playing.Message, MessageAlpha = playing.MessageAlpha } : playing) with { Calm = !Settings.Flashes };
            _hudRenderer.Draw(_hudCanvas, _flowOwnsTheMission && _sim.PlayerDead ? playing with { Message = null } : playing);

            // Arriving: out of black, with the case, the place and the hour at the lower left.
            if (_flowOwnsTheMission && _flow is { Screen: FlowScreen.Mission } && _sim.Mission.Def is MissionDef arriving)
            {
                PaperScreens.DrawArrival(_hudCanvas, arriving.Title, arriving.Place, arriving.When, (float)_sim.Seconds);
            }

            // Dead in a mission: the black bars come across the falling view before the form.
            if (_flowOwnsTheMission && _flow is { Screen: FlowScreen.Casualty } dying)
            {
                PaperScreens.DrawRedaction(_hudCanvas, dying.Clock);
            }
        }

        _hudCanvas.End();
        _target.Present();
        _hudCanvas.Present(_target.PresentedArea, _target.SoftScale);

        _stats.AddFrame(gameTime.ElapsedGameTime.TotalSeconds, _stepsThisFrame, redraw);
        if (_toggles.OverlayVisible)
        {
            _overlay.Update(_stats, _toggles, _presenter.TriangleCount, (_target.Width, _target.Height), Readout(_presenter.Level));
            _overlay.Draw(_target.PresentedArea);
        }

        FinishSmokeRun(_target, _hudCanvas);
        NoteBenchFrame(System.Diagnostics.Stopwatch.GetElapsedTime(drawStart).TotalMilliseconds);
        base.Draw(gameTime);
    }

    /// <summary>
    /// Sends the shake to the pad, while the pad is what is being played with. It is always told to stop
    /// once, when the shake ends or the mouse takes over, so it is never left buzzing.
    /// </summary>
    private void ShakePad()
    {
        bool shake = ReadsDevices && _reader.UsingPad && _devices.Pad.IsConnected && (_rumble.Low > 0f || _rumble.High > 0f);
        if (shake || _padShaking)
        {
            GamePad.SetVibration(PlayerIndex.One, shake ? _rumble.Low : 0f, shake ? _rumble.High : 0f);
            _padShaking = shake;
        }
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_padShaking)
            {
                GamePad.SetVibration(PlayerIndex.One, 0f, 0f);
            }

            _ui?.Dispose();
            _overlay?.Dispose();
            _presenter?.Dispose();
            _hudCanvas?.Dispose();
            _sounds?.Dispose();
            _textures?.Dispose();
            _target?.Dispose();
        }

        base.Dispose(disposing);
    }
}
