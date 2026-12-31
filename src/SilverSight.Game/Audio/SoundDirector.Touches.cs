using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Player;

namespace SilverSight.Game.Audio;

// Small things for 2.0.0 (Gavin, 1 Jan 2027): the last words some have in place of a cry, a heartbeat when you are badly hurt, and a
// magazine that can be heard running out. The numbers are first guesses, never heard by Claude.
public sealed partial class SoundDirector
{
    /// <summary>The share of full health below which your heart is heard.</summary>
    public const float HeartBelow = 0.25f;

    /// <summary>Seconds from one beat to the next: as it starts to be heard, and with nearly nothing left.</summary>
    public const float HeartSlowSeconds = 1.05f, HeartFastSeconds = 0.7f;

    /// <summary>
    /// How loud a beat is just after you were hurt, and once that has worn off, over so many seconds: health doesn't come back by itself,
    /// so at the full it would beat to the end of the mission.
    /// </summary>
    public const float HeartFresh = 0.75f, HeartSettled = 0.25f, HeartSettlesSeconds = 10f;

    /// <summary>How many of the last rounds in a gun are heard to be the last, and the least a magazine holds for it to be worth hearing.</summary>
    public const int LastRoundsHeard = 3, LastRoundsLeastMagazine = 6;

    /// <summary>How much higher the very last shot is played, as a share of an octave: thinner, as an emptying gun is.</summary>
    public const float LastRoundsPitch = 0.12f;

    private int _deaths, _knockOuts;
    private float _heartIn, _sinceHurt, _healthHeard = PlayerVitals.MaxHealth;

    /// <summary>How near its end a magazine is, once a shot has been fired: 0 until the last few, and 1 for the very last.</summary>
    /// <param name="left">Rounds left in it after the shot.</param>
    /// <param name="size">What it holds.</param>
    public static float RunningLow(int left, int size) =>
        size < LastRoundsLeastMagazine || left >= LastRoundsHeard ? 0f : (LastRoundsHeard - Math.Max(0, left)) / (float)LastRoundsHeard;

    /// <summary>How loud a heartbeat is, 0 for none.</summary>
    /// <param name="health">Health left, of <see cref="PlayerVitals.MaxHealth"/>.</param>
    /// <param name="sinceHurt">Seconds since you were last hurt.</param>
    public static float HeartVolume(float health, float sinceHurt) =>
        health <= 0f || health >= PlayerVitals.MaxHealth * HeartBelow ? 0f
        : HeartFresh + (HeartSettled - HeartFresh) * Math.Clamp(sinceHurt / HeartSettlesSeconds, 0f, 1f);

    /// <summary>Seconds from one beat to the next: quicker the less is left.</summary>
    public static float HeartSeconds(float health) =>
        HeartFastSeconds + (HeartSlowSeconds - HeartFastSeconds) * Math.Clamp(health / (PlayerVitals.MaxHealth * HeartBelow), 0f, 1f);

    /// <summary>Whether a line is one of those said by somebody as they are shot.</summary>
    public static bool IsLastWords(in SpokenLine line) => !line.Story && Array.IndexOf(GuardLines.LastWords, line.Text) >= 0;

    private bool CanSay(GameSim sim, in SpokenLine line) =>
        SpokenWords && _player.Has(Voices.Name(Voices.OfSpeaker(sim.Level, sim.Guards.All, line.Guard), line.Text));

    /// <summary>Whether somebody who has just gone down is saying something, and so doesn't cry out as well.</summary>
    private bool HasLastWords(GameSim sim, int figure)
    {
        foreach (SpokenLine line in sim.Guards.Spoken)
        {
            if (line.Guard >= 0 && line.Guard < sim.Guards.All.Count && sim.Guards.All[line.Guard].Figure == figure && IsLastWords(line) && CanSay(sim, line))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Seconds from the shot to the last words after it, which would be lost under it. A first guess.</summary>
    public const float LastWordsWait = 0.22f;

    private SpokenLine? _lastWords;
    private float _lastWordsIn;

    private void UpdateLastWords(GameSim sim, float frameSeconds)
    {
        _lastWordsIn -= frameSeconds;
        if (_lastWords is SpokenLine line && _lastWordsIn <= 0f)
        {
            _lastWords = null;
            PlaySpoken(sim, Voices.Name(Voices.OfSpeaker(sim.Level, sim.Guards.All, line.Guard), line.Text), line, (Math.Abs(line.Guard) * 5 % 7 - 3) * ClipPitchSpread);
        }
    }

    private void UpdateHeart(GameSim sim, float frameSeconds)
    {
        float health = sim.Vitals.Health;
        _sinceHurt = health < _healthHeard ? 0f : _sinceHurt + frameSeconds;
        _healthHeard = health;
        float volume = sim.Mission.Outcome == MissionOutcome.Playing && !sim.FinaleBegun ? HeartVolume(health, _sinceHurt) : 0f;
        _heartIn = volume > 0f ? _heartIn - frameSeconds : 0f;
        if (volume > 0f && _heartIn <= 0f)
        {
            // It stands back for whoever is speaking, as the place does.
            _player.Play(Sounds.Heartbeat, volume * _duck);
            _heartIn = HeartSeconds(health);
        }
    }
}
