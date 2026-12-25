using SilverSight.Sim;

namespace SilverSight.Game.Audio;

// A place coming apart (DestructDef, R36; COUNTDOWN's way out): its own alarm, which is not the bell an
// alarm button rings. Two notes, low then lower, over and over, from everywhere at once, for as long as
// the sim says the place is going. Made from the bell's own sound, pitched down: nobody has heard it.
public sealed partial class SoundDirector
{
    /// <summary>Seconds from one note of the destruct alarm to the next, how loud it is, and its two notes as pitch against the bell's.</summary>
    public const float DestructNoteSeconds = 0.55f, DestructVolume = 0.5f, DestructHigh = -0.3f, DestructLow = -0.62f;

    /// <summary>How far down a shudder of the whole place is pitched against an explosion.</summary>
    public const float RumblePitch = -0.7f;

    private float _destructIn;
    private int _destructNotes;

    /// <summary>How many notes the destruct alarm has sounded since the sim began: for tests.</summary>
    public int DestructNotes => _destructNotes;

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
            _player.Play(Sounds.AlarmBell, DestructVolume, pitch: _destructNotes++ % 2 == 0 ? DestructHigh : DestructLow);
        }
    }
}
