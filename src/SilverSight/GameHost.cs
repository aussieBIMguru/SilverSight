using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SilverSight.Engine.Input;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Art;
using SilverSight.Game.Audio;
using SilverSight.Game.Debug;
using SilverSight.Game.Hud;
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
/// The window and main loop. Each frame: read devices, run 0 to 5 fixed 60 Hz sim steps, hand the sim's events
/// to the presenter, redraw the 3D scene if it is due, then present it with the HUD and debug overlay on top.
/// Mouse look reaches the camera every frame.
/// </summary>
/// <remarks>The base class is written in full because <c>Game</c> alone means the SilverSight.Game namespace here.</remarks>
public sealed class GameHost : Microsoft.Xna.Framework.Game
{
    /// <summary>The window starts at this multiple of 240 lines: 720 tall.</summary>
    private const int WindowScale = 3;
    private const int SmokeFrames = 30;

    /// <summary>How far ahead of the eye a test flash goes off, and how far it lights.</summary>
    private const float FlashAhead = 0.6f;
    private const float FlashRadius = 7f;

    /// <summary>The file beside the exe that holds the key, mouse and pad bindings.</summary>
    public const string BindingsFile = "bindings.json";

    /// <summary>Seconds run before the first frame when a gun is picked on the command line, so it is up and ready.</summary>
    private const float WeaponPickSeconds = 1.2f;

    // Not readonly: the pause menu changes the bay, the difficulty and the time of day for the next start.
    private LaunchOptions _options;
    private readonly PauseMenu _pauseMenu;
    private bool _paused;
    private readonly FixedTimestep _clock = new();
    private readonly SceneRefreshClock _sceneClock = new();
    private readonly InputDevices _devices = new();
    private readonly CommandReader _reader;
    private readonly Rumble _rumble = new();
    private bool _padShaking;
    private readonly DebugToggles _toggles = new();
    private readonly FrameStats _stats = new();
    private string _startPad;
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
        _pauseMenu = new PauseMenu(Difficulty.Find(options.Difficulty).Name, options.Night);
        _paused = options.Paused;
        _level = BuildRig(_time, options.MaxGuards);

        string pad = options.Bay is null ? HalcyonRig.StartPad : $"bay.{options.Bay}";
        if (_level.FindPad(pad) is null)
        {
            Console.WriteLine($"There is no bay '{options.Bay}'; starting at the usual place.");
            pad = HalcyonRig.StartPad;
        }

        _startPad = pad;
        _sim = NewSim();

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
        _worldEffect = Content.Load<Effect>("Shaders/World");
        _presenter = new GamePresenter(GraphicsDevice, _worldEffect, _sim, _textures);
        _hudCanvas = new HudCanvas(GraphicsDevice, width, height);

        // A smoke run goes through every step of making and playing sounds, but with the level at nothing:
        // it may run while Gavin is working, and it still proves the sound path doesn't crash.
        _sounds = new SoundDirector();
        if (!ReadsDevices)
        {
            _sounds.Player.Volume = 0f;
        }
        _overlay = new DebugOverlay(GraphicsDevice);
    }

    /// <inheritdoc />
    protected override void Update(GameTime gameTime)
    {
        float frameSeconds = (float)gameTime.ElapsedGameTime.TotalSeconds;

        // Paused, the mouse is let go: the window can be left, and the first frame back gives no look.
        _devices.Poll(Window, captureMouse: ReadsDevices && IsActive && !_paused);
        IsMouseVisible = !_devices.MouseCaptured;
        if (ReadsDevices && (_devices.WasKeyPressed(Keys.Escape) || PadPressed(Buttons.Start)))
        {
            _paused = !_paused;
            _pauseMenu.Open();
            _sceneClock.ForceRefresh();
        }
        else if (ReadsDevices && _paused)
        {
            StepPauseMenu();
        }

        _previousPad = _devices.Pad;
        if (_paused)
        {
            // Nothing moves and nothing is heard afresh: no sim steps, no events, no timers. The picture
            // and the menu over it are still drawn. Leaving and coming back never makes the clock catch up.
            _stepsThisFrame = 0;
            base.Update(gameTime);
            return;
        }

        if (ReadsDevices)
        {
            // Down: any key or the mouse button, freshly pressed, and you are trying again.
            bool pressed = (_devices.Keyboard.GetPressedKeyCount() > 0 && _devices.PreviousKeyboard.GetPressedKeyCount() == 0)
                || _devices.Mouse.LeftButton == ButtonState.Pressed;
            bool leavingMenu = _devices.Keyboard.IsKeyDown(Keys.Escape) || _devices.Keyboard.IsKeyDown(Keys.Enter);
            if (_sim.PlayerDead && _sim.DeadSeconds > RestartAfterSeconds && pressed && !leavingMenu)
            {
                RestartBay();
            }

            HandleDebugKeys();
            _reader.AddFrame(_devices.MouseDelta, _devices.Pad.ThumbSticks.Right, _devices.WheelDelta, frameSeconds);
        }

        _stepsThisFrame = _clock.Advance(gameTime.ElapsedGameTime.TotalSeconds);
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
        float alpha = (float)_clock.Alpha;
        System.Numerics.Vector2 crosshair = default;
        CameraPose camera = _toggles.FlyCamera
            ? CameraView.FromSpectator(_level, _spectator, alpha, _reader.PendingYaw, _reader.PendingPitch, _spectatorRoom)
            : _presenter.PlayerCamera(_sim, alpha, _reader.PendingYaw, _reader.PendingPitch, out crosshair);
        _spectatorRoom = camera.Room;

        bool redraw = _sceneClock.Tick(gameTime.ElapsedGameTime.TotalSeconds, _toggles.SceneRefreshHz);
        if (redraw)
        {
            _target.Wireframe = _toggles.Wireframe;
            _presenter.DrawScene(_target, _sim, new SceneRequest(camera, _toggles.Look, !_toggles.FlyCamera, crosshair, _toggles.MapLines));
        }

        // The HUD is drawn into its own low-res picture every frame, then both are scaled up to the window.
        _hudCanvas.Begin();
        if (_options.HudDemo)
        {
            _hudRenderer.Draw(_hudCanvas, HudState.DemoOf(_options.HudDemoScreen));
        }
        else if (_paused)
        {
            // The game's HUD underneath, unless the free camera is out, with the menu laid over it.
            HudState under = _toggles.FlyCamera ? default : _hud.Build(_sim, crosshair, _presenter.Weapon.Scoped);
            _hudRenderer.Draw(_hudCanvas, under with { Screen = HudScreen.Pause, ScreenLines = _pauseMenu.Lines, ScreenSelected = _pauseMenu.Selected });
        }
        else if (!_toggles.FlyCamera)
        {
            _hudRenderer.Draw(_hudCanvas, _hud.Build(_sim, crosshair, _presenter.Weapon.Scoped));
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
        base.Draw(gameTime);
    }

    /// <inheritdoc />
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

            _overlay?.Dispose();
            _presenter?.Dispose();
            _hudCanvas?.Dispose();
            _sounds?.Dispose();
            _textures?.Dispose();
            _target?.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// Builds the rig. Its garrison is on it only in the <c>guards</c> bay, or when <c>--guards n</c> asks:
    /// the other bays are for trying something else, and a patrol walking in would get in the way.
    /// </summary>
    private Level BuildRig(RigTime time, int maxGuards)
    {
        RigGuards guards = _options.Bay == "ambush" ? RigGuards.Ambush
            : _options.Bay == "devices" ? RigGuards.Wing
            : _options.Bay == "guards" || maxGuards >= 0 ? RigGuards.Garrison
            : RigGuards.None;
        LevelDef def = HalcyonRig.Build(time, out IReadOnlyList<string> builderProblems, guards: guards);
        if (maxGuards >= 0)
        {
            // Keep the posed targets and the first few guards; drop the rest.
            int kept = 0;
            def = def with { Figures = [.. def.Figures.Where(figure => figure.Guard is null || kept++ < maxGuards)] };
        }

        Level level = Level.Build(def);
        foreach (string problem in builderProblems.Concat(level.Problems))
        {
            Console.WriteLine($"Level problem: {problem}");
        }

        return level;
    }

    /// <summary>Seconds after dying before a key press starts the bay again: long enough not to be an accident.</summary>
    private const float RestartAfterSeconds = 0.5f;

    /// <summary>
    /// A fresh sim at the bay's start, set up as the command line asked. In the bays with guards who fight,
    /// the player starts with whatever armour the difficulty allows.
    /// </summary>
    private GameSim NewSim()
    {
        // Every bay starts with everything: these are test bays, and each weapon should be to hand in all of them.
        _sim = GameSim.AtPad(_level, _startPad, difficulty: Difficulty.Find(_options.Difficulty), loadout: SilverSight.Sim.Weapons.Arsenal.Everything);
        if (_options.Bay is "guards" or "ambush")
        {
            _sim.Vitals.AddArmour(_sim.Difficulty.StartArmour);
        }

        ApplyStartOptions(_options);
        return _sim;
    }

    /// <summary>After dying: the bay starts again from the top, at once.</summary>
    private void RestartBay()
    {
        if (_worldEffect is null || _textures is null)
        {
            return;
        }

        _level = BuildRig(_time, _options.MaxGuards);
        NewSim();
        _presenter?.Dispose();
        _presenter = new GamePresenter(GraphicsDevice, _worldEffect, _sim, _textures);
        _spectatorRoom = -1;
        _sceneClock.ForceRefresh();
    }

    /// <summary>
    /// Debug: swaps day for night or back. The rig is rebuilt and the sim starts afresh where the player stands,
    /// so doors, lamps, guns and guards all go back to how they began.
    /// </summary>
    private void SwitchTimeOfDay()
    {
        if (_worldEffect is null || _textures is null)
        {
            return;
        }

        _time = _time == RigTime.Day ? RigTime.Night : RigTime.Day;
        _level = BuildRig(_time, _options.MaxGuards);
        _sim = new GameSim(_level, _sim.Player.Position, _sim.Player.Yaw);
        _presenter?.Dispose();
        _presenter = new GamePresenter(GraphicsDevice, _worldEffect, _sim, _textures);
        _spectatorRoom = -1;
    }

    /// <summary>Sets the sim up as the command line asked, before the first frame: doors, lamps, gun, clock.</summary>
    private void ApplyStartOptions(LaunchOptions options)
    {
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

        _sim.Guards.Frozen = options.FreezeGuards;

        // A contact sheet: each guard held in one moment of a named clip.
        for (int i = 0; i < options.Clips.Count && i < _sim.Guards.All.Count; i++)
        {
            _sim.Guards.HoldForPicture(i, SilverSight.Sim.Bodies.Poses.Find(options.Clips[i]), options.ClipAt);
        }

        float stepSeconds = (float)_clock.StepSeconds;
        float runFor = options.StartSeconds;
        if (options.Weapon > 0)
        {
            _sim.Step(PlayerCommand.Idle with { SelectWeapon = options.Weapon }, stepSeconds);
            runFor = MathF.Max(runFor, WeaponPickSeconds);
        }

        // Run the clock on, so a picture can catch a searchlight mid-sweep or a gun already raised.
        for (int i = 0; i < (int)(runFor / stepSeconds); i++)
        {
            _sim.Step(PlayerCommand.Idle, stepSeconds);
        }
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

    private GamePadState _previousPad;

    /// <summary>True on the frame a pad button goes down.</summary>
    private bool PadPressed(Buttons button) => _devices.Pad.IsButtonDown(button) && _previousPad.IsButtonUp(button);

    /// <summary>
    /// The pause menu's keys: W and S or the arrows (or the D-pad) move, Enter (or A) chooses. Escape and
    /// Start, which open and shut it, are read by the caller.
    /// </summary>
    private void StepPauseMenu()
    {
        if (_devices.WasKeyPressed(Keys.Up) || _devices.WasKeyPressed(Keys.W) || PadPressed(Buttons.DPadUp))
        {
            _pauseMenu.Move(-1);
        }
        else if (_devices.WasKeyPressed(Keys.Down) || _devices.WasKeyPressed(Keys.S) || PadPressed(Buttons.DPadDown))
        {
            _pauseMenu.Move(1);
        }
        else if (_devices.WasKeyPressed(Keys.Enter) || PadPressed(Buttons.A))
        {
            Apply(_pauseMenu.Choose());
        }
    }

    /// <summary>Does what was chosen from the pause menu.</summary>
    private void Apply(PauseChoice choice)
    {
        switch (choice.Action)
        {
            case PauseAction.Resume:
                _paused = false;
                break;

            case PauseAction.Restart:
                StartBay(_options.Bay);
                break;

            case PauseAction.GoToBay:
                StartBay(choice.Bay);
                break;

            case PauseAction.NextDifficulty:
                // Kept for the next start, so a fight under way isn't changed under your feet.
                _options = _options with { Difficulty = PauseMenu.DifficultyAfter(Difficulty.Find(_options.Difficulty).Name) };
                _pauseMenu.Show(_options.Difficulty, _time == RigTime.Night);
                break;

            case PauseAction.SwitchTime:
                _time = _time == RigTime.Day ? RigTime.Night : RigTime.Day;
                _pauseMenu.Show(Difficulty.Find(_options.Difficulty).Name, _time == RigTime.Night);
                break;

            case PauseAction.Quit:
                Exit();
                break;
        }
    }

    /// <summary>
    /// Starts a bay from the top, with the difficulty and time of day now set, and goes back to the game.
    /// A name with no such bay starts at the rig's usual place.
    /// </summary>
    private void StartBay(string? bay)
    {
        _options = _options with { Bay = bay };
        if (_toggles.FlyCamera)
        {
            _toggles.ToggleFlyCamera();
        }

        // The rig is rebuilt first: who is on it depends on the bay.
        _level = BuildRig(_time, _options.MaxGuards);
        string pad = bay is null ? HalcyonRig.StartPad : $"bay.{bay}";
        _startPad = _level.FindPad(pad) is null ? HalcyonRig.StartPad : pad;
        RestartBay();
        _paused = false;
    }

    /// <summary>F1 to F11 flip the debug switches; F12 saves a picture. Escape is the pause menu's.</summary>
    private void HandleDebugKeys()
    {
        bool changed = true;
        if (_devices.WasKeyPressed(Keys.F1))
        {
            _toggles.CycleSize();
            (int width, int height) = _toggles.Resolution;
            _target?.Resize(width, height);
            _hudCanvas?.Resize(width, height);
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
        else if (_devices.WasKeyPressed(Keys.F10)) _sim.BreakLamp(_sim.NearestLitLamp(_sim.Player.Eye));
        else if (_devices.WasKeyPressed(Keys.F11)) _sim.Flash(_sim.Player.Eye + _sim.Player.Forward * FlashAhead, FlashRadius);
        else if (_devices.WasKeyPressed(Keys.F12)) SaveScreenshot();
        else if (_devices.WasKeyPressed(Keys.N)) SwitchTimeOfDay();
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
    private void FinishSmokeRun(RetroTarget target, HudCanvas hud)
    {
        if (_options.SmokePath is null || ++_framesDrawn != SmokeFrames)
        {
            return;
        }

        // The window first, while it still holds this frame; then the low-res picture with the HUD stamped on.
        target.SaveWindowPng(Path.ChangeExtension(_options.SmokePath, null) + "_window.png");
        target.Stamp(hud.Picture);
        target.SavePng(_options.SmokePath);
        Console.WriteLine($"Smoke run OK: {Path.GetFullPath(_options.SmokePath)}");
        Exit();
    }
}
