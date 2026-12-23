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
