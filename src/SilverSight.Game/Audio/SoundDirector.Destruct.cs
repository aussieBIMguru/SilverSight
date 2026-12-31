using SilverSight.Sim;

namespace SilverSight.Game.Audio;

// A place coming apart (DestructDef, R36; COUNTDOWN's way out): its own alarm, which is not the bell an
// alarm button rings. Two notes, low then lower, over and over, from everywhere at once, for as long as
// the sim says the place is going; left behind with the place by whoever flies away from it. Made from the bell's own sound, pitched down: nobody has heard it.
public sealed partial class SoundDirector
{
    /// <summary>Seconds from one note of the destruct alarm to the next, how loud it is, and its two notes as pitch against the bell's.</summary>
    public const float DestructNoteSeconds = 0.55f, DestructVolume = 0.5f, DestructHigh = -0.3f, DestructLow = -0.62f;

    /// <summary>How far down a shudder of the whole place is pitched against an explosion.</summary>
    public const float RumblePitch = -0.7f;

    /// <summary>How far from the doors of a place left by plane its alarm is heard, in metres. A first guess.</summary>
    public const float DestructMetres = 130f;

    /// <summary>
    /// How much of the alarm is heard, 0 to 1: all of it inside, and less the further the player gets once they are out of the doors for a
    /// plane (<see cref="SilverSight.Sim.World.RampDef"/>). It is the base's, not the plane's (Gavin, 30 Dec 2026). Pure.
    /// </summary>
    public static float DestructHeard(GameSim sim)
    {
        if (sim.RampStage == RampStage.None || sim.Level.Def.Mission?.Ramp is not { Way: { Length: > 0 } way })
        {
            return 1f;
        }

        float near = Nearness(System.Numerics.Vector3.Distance(sim.Player.Position, way[0]), DestructMetres);
        return near * near;
    }

    private float _destructIn;
    private int _destructNotes;

    private void UpdateDestruct(GameSim sim, float frameSeconds)
    {
        if (!sim.DestructRunning || sim.PlayerDead || sim.Mission.Outcome != SilverSight.Sim.Missions.MissionOutcome.Playing)
        {
            _destructIn = 0f;
            return;
        }

        _destructIn -= frameSeconds;
        if (_destructIn <= 0f)
        {
            _destructIn = DestructNoteSeconds;
            float heard = DestructHeard(sim);
            if (heard > 0f)
            {
                _player.Play(Sounds.AlarmBell, DestructVolume * heard, pitch: _destructNotes++ % 2 == 0 ? DestructHigh : DestructLow);
            }
        }
    }
}
