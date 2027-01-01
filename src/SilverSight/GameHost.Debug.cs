using Microsoft.Xna.Framework.Input;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Debug;
using SilverSight.Game.Rendering;
using SilverSight.Sim.Player;

namespace SilverSight;

// Debug keys, screenshots, the smoke run's picture, and the overlay's read-out.
public sealed partial class GameHost
{
    private const int SmokeFrames = 30;

    /// <summary>How far ahead of the eye a test flash goes off, and how far it lights.</summary>
    private const float FlashAhead = 0.6f;
    private const float FlashRadius = 7f;

    private int _framesDrawn;
    private BenchRun? _bench;
    private long _benchFrameStart;
    private long _benchBytes;
    private double _updateMilliseconds;

    /// <summary>True while a measured run is going: the camera is the bench's, and every frame is redrawn.</summary>
    private bool Benching => _bench is { Finished: false };

    /// <summary>Starts the measured run the command line asked for, with the free camera at its first view.</summary>
    private void StartBench()
    {
        // Lights are out for twenty seconds, so they are measured from the first two views and no more.
        IReadOnlyList<BenchView> views = BenchRun.ViewsOf(_options.Bay);
        // With lights, the room that matters comes second: whatever the game is still busy with just after it starts lands on the first.
        _bench = new BenchRun(_options.BenchLights ? [.. views.Take(2).Reverse()] : views, _options.BenchSeconds);
        if (!_toggles.FlyCamera)
        {
            _toggles.ToggleFlyCamera();
        }

        if (_toggles.OverlayVisible)
        {
            _toggles.ToggleOverlay();
        }

        PlaceBenchCamera();
        _benchFrameStart = System.Diagnostics.Stopwatch.GetTimestamp();
        _benchBytes = GC.GetAllocatedBytesForCurrentThread();
    }

    private void PlaceBenchCamera()
    {
        if (_bench is { Finished: false } bench)
        {
            BenchView view = bench.View;
            _spectator = new Spectator(view.Eye, Microsoft.Xna.Framework.MathHelper.ToRadians(view.YawDegrees), Microsoft.Xna.Framework.MathHelper.ToRadians(view.PitchDegrees));
            _spectatorRoom = -1;
            _benchLightsDue = _options.BenchLights;
        }
    }

    private bool _benchLightsDue;

    /// <summary>Once a view has warmed up, puts its room's lights out if the command line asked for that: what it costs is then among the frames measured.</summary>
    private void SwitchBenchLights(BenchRun bench)
    {
        if (_benchLightsDue && !bench.Finished && bench.FramesMeasured > 0)
        {
            _benchLightsDue = false;
            _sim.PutOutLights(_sim.Level.FindRoom(bench.View.Eye));
        }
    }

    /// <summary>
    /// Notes what this frame cost, moves the camera on when a view has had its time, and at the end writes
    /// the report and closes the game.
    /// </summary>
    private void NoteBenchFrame(double drawMilliseconds)
    {
        if (_bench is not BenchRun bench || _presenter is null)
        {
            return;
        }

        long now = System.Diagnostics.Stopwatch.GetTimestamp();
        long bytes = GC.GetAllocatedBytesForCurrentThread();
        int before = bench.ViewIndex;
        bench.Add(new BenchFrame(
            System.Diagnostics.Stopwatch.GetElapsedTime(_benchFrameStart, now).TotalMilliseconds, _updateMilliseconds, drawMilliseconds,
            _presenter.TriangleCount, _presenter.Level.FlatTriangleCount, (int)GraphicsDevice.Metrics.DrawCount, bytes - _benchBytes));
        _benchFrameStart = now;
        _benchBytes = bytes;
        if (bench.ViewIndex != before)
        {
            PlaceBenchCamera();
        }

        SwitchBenchLights(bench);

        if (!bench.Finished)
        {
            return;
        }

        string machine = $"{Microsoft.Xna.Framework.Graphics.GraphicsAdapter.DefaultAdapter.Description}; "
            + $"{Environment.ProcessorCount} logical processors; window {GraphicsDevice.PresentationParameters.BackBufferWidth}x{GraphicsDevice.PresentationParameters.BackBufferHeight}; "
            + $"picture {_target?.Width}x{_target?.Height}; "
#if DEBUG
            + "DEBUG build"
#else
            + "Release build"
#endif
            + $"; bay {_options.Bay ?? "start"}{(_options.Night ? ", night" : ", day")}; {_sim.Guards.All.Count} guards.";
        string report = bench.Report(machine);
        try
        {
            string path = Path.GetFullPath(_options.BenchPath!);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, report);
            Console.WriteLine($"Bench written: {path}");
        }
        catch (IOException error)
        {
            Console.WriteLine($"Couldn't write the bench report: {error.Message}");
        }

        Console.WriteLine(report);
        Exit();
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

    private PlayerReadout Readout(LevelView view)
    {
        PlayerBody player = _sim.Player;
        string stance = player.OnLadder ? "LADDER" : !player.Grounded ? "AIR" : player.Crouched ? "CROUCH" : "GROUND";
        float speed = new System.Numerics.Vector2(player.Velocity.X, player.Velocity.Z).Length();
        string room = player.Room >= 0 ? _level.Rooms[player.Room].Def.Id : "NOWHERE";
        return new PlayerReadout(room, player.Position, speed, stance, view.Portals.Visible.Count, _level.Rooms.Count);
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
