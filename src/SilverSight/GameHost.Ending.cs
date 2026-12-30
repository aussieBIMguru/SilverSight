using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Hud;
using SilverSight.Game.Screens;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Player;

namespace SilverSight;

// The ending in the window (R36): each of its three scenes is a small level that nobody plays. While the
// flow is on one, its set is built and stepped as any level is, the free camera is put where the scene's
// script says each frame, and the script's sounds and lines are played as their moments pass.
public sealed partial class GameHost
{
    private EndingScript? _endingShown;
    private float _endingHeard;
    private readonly List<string> _endingSounds = [];

    /// <summary>
    /// One frame of the ending, while a scene of it is up: builds the scene's set if it is not the one
    /// standing, puts it and the camera where the script has them now, and lets its time pass.
    /// </summary>
    private void StepTheEnding(float frameSeconds, double elapsedSeconds)
    {
        if (_flow?.EndingNow is not EndingScript script)
        {
            if (_endingShown is not null)
            {
                // Left for the credits or the desk: the set's own sound and the scene's music go with it.
                _endingShown = null;
                _sounds?.EndingMusic(null);
                _sounds?.Hush();
            }

            return;
        }

        float seconds = _flow.Clock;
        if (!ReferenceEquals(script, _endingShown))
        {
            _endingShown = script;

            // No seconds to run before the first frame: that is for a level, and RunTheSetTo does it here with the script's own changes made.
            _options = _options with { Bay = Ending.BayOf(script.Scene, script.Facts), LevelName = null, StartSeconds = 0f };
            _level = BuildRig();
            UseSim(NewSim());
            _sim.Guards.Frozen = true;
            if (!_toggles.FlyCamera)
            {
                _toggles.ToggleFlyCamera();
            }

            // No level theme: the scene has its own music. A picture taken part way through starts none of it late.
            _sounds?.LevelMusic(false);
            _sounds?.EndingMusic(seconds < FlowSounds.SkipSeconds ? script.Music : null);
            _endingHeard = seconds < FlowSounds.SkipSeconds ? -0.001f : seconds;
            if (seconds >= FlowSounds.SkipSeconds)
            {
                RunTheSetTo(script, seconds);
            }
        }

        // The set and the camera are where the script says they are at this moment, whatever came before.
        script.Apply(_sim, seconds);
        (System.Numerics.Vector3 eye, float yaw, float pitch) = script.CameraAt(seconds);
        _spectator = new Spectator(eye, MathHelper.ToRadians(yaw), MathHelper.ToRadians(pitch));
        if (script.CutBetween(_endingHeard, seconds))
        {
            _spectatorRoom = -1;
        }

        // The set's own time: the sea runs, the people breathe.
        _stepsThisFrame = _clock.Advance(elapsedSeconds);
        for (int i = 0; i < _stepsThisFrame; i++)
        {
            _sim.Step(PlayerCommand.Idle, (float)_clock.StepSeconds);
        }

        _presenter?.ApplyEvents(_sim);
        _sounds?.Update(_sim, frameSeconds);
        _sim.Events.Clear();
        _sim.Messages.Clear();
        _sim.Guards.Spoken.Clear();
        _presenter?.Update(_sim, frameSeconds);

        // What is heard as its moment passes: a line's clip only if there is one, and only if voices are wanted.
        _endingSounds.Clear();
        script.Heard(_endingHeard, seconds, _endingSounds);
        foreach (string sound in _endingSounds)
        {
            bool spoken = sound.StartsWith("say_", StringComparison.Ordinal);
            if (_sounds is not null && _sounds.Player.Has(sound) && (!spoken || _sounds.SpokenWords))
            {
                _sounds.Ui(sound);
            }
        }

        _endingHeard = seconds;
    }

    /// <summary>For a picture taken part way through a scene: lets everything on its set that keeps its own time (a pose, the film on a screen) come to where it would be.</summary>
    private void RunTheSetTo(EndingScript script, float seconds)
    {
        float step = (float)_clock.StepSeconds;
        for (float at = 0f; at < seconds; at += step)
        {
            script.Apply(_sim, at);
            _sim.Step(PlayerCommand.Idle, step);
            _sim.Events.Clear();
            _sim.Messages.Clear();
            _sim.Guards.Spoken.Clear();
        }
    }

    /// <summary>Over a scene of the ending: the line being said, as the game's own subtitle.</summary>
    private void DrawTheEndingsWords(HudCanvas canvas)
    {
        if (_flow?.EndingNow is EndingScript script && script.LineAt(_flow.Clock, out float alpha) is EndingLine line)
        {
            _hudRenderer.Draw(canvas, new HudState { Subtitle = line.Shown.ToUpperInvariant(), SubtitleAlpha = alpha });
        }
    }
}
