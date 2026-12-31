using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// RESCUE's theme (R58). ESCAPE's night again from the other side of the door, so ESCAPE's band with everything in it the other way up.
//   Hook:   ESCAPE's went up a chord as up a stair. This one goes down it as down a rope, and hangs there.
//   Riffs:  both, with their places changed: Sparrow's is in front, low and plucked, and Eaglet's answers a long way off, on a bell.
//   Key:    C minor, as far from ESCAPE's as there is.
//   Pace:   136 and dead straight, in sixteenths. ESCAPE's gallops; this has all night, until it hasn't.
//   Colour: the same organ and the same bells.
// Calm is Sparrow alone and nobody the wiser; the full band comes in as the cells open. Ours; it quotes nobody's music. Not heard yet.
public static partial class Music
{
    /// <summary>RESCUE's theme while nobody knows; and once the cells are open.</summary>
    public const string RescueCalm = "music_rescue_calm";

    /// <inheritdoc cref="RescueCalm"/>
    public const string RescueTense = "music_rescue_tense";

    /// <summary>Beats a minute, and beats in the loop: twenty-four bars of four.</summary>
    public const float RescueTempo = 136f;

    /// <inheritdoc cref="RescueTempo"/>
    public const int RescueBeats = 96;

    /// <summary>How far both riffs are moved, from D minor down to C minor, in semitones.</summary>
    private const int RescueRaise = -2;

    /// <summary>The hook, over two bars: the beat, how long, the note.</summary>
    private static readonly (float At, float For, int Note)[] RescueRope =
    [
        (0f, 0.25f, 79), (0.25f, 0.25f, 75), (0.5f, 0.25f, 72), (0.75f, 1.1f, 67), (2f, 0.5f, 68), (2.5f, 0.5f, 70), (3f, 0.9f, 72),
        (4f, 0.25f, 79), (4.25f, 0.25f, 74), (4.5f, 0.25f, 71), (4.75f, 1.1f, 65), (6f, 0.5f, 67), (6.5f, 0.5f, 68), (7f, 0.9f, 71),
    ];

    /// <summary>RESCUE's own riff, as notes in the order they are played.</summary>
    public static IReadOnlyList<int> RescueRiff => [.. RescueRope.Select(note => note.Note)];

    /// <summary>RESCUE's tune: Sparrow's riff, Eaglet's, and the rope.</summary>
    public static IReadOnlyList<int> RescueMelody => [.. Motif.Select(note => note.Note + RescueRaise), .. EagletMotif.Select(note => note.Note + RescueRaise), .. RescueRiff];

    private static ScoreTake PerformRescue(bool tense, int sampleRate)
    {
        Band band = new(RescueTempo, RescueBeats, sampleRate, seed: 5801);
        for (int round = 0; round < RescueBeats / RiffBeats; round++)
        {
            // Four rounds: Sparrow's riff twice, the rope, and Eaglet's far away; the last time through, the riffs together.
            float start = round * RiffBeats;
            int turn = round % 4;
            bool together = round >= 8, rope = turn == 2;
            RescueGround(band, start, rope, tense, fill: turn == 3);
            if (turn < 2 || (together && turn == 3))
            {
                foreach ((int note, float at, float held) in Motif)
                {
                    if (tense)
                    {
                        band.Lead(note + RescueRaise + 12, start + at, held * 0.95f);
                        band.Brass(note + RescueRaise, start + at, held * 0.8f, 0.06f, octaves: true);
                    }
                    else
                    {
                        // Plucked, low, and struck again half way through what is held: one string and nothing round it.
                        band.Pick(note + RescueRaise - 12, start + at, held * 0.5f, 0.85f);
                        band.Pick(note + RescueRaise, start + at + held * 0.5f, held * 0.4f, 0.4f);
                    }
                }
            }

            if (turn == 3 || (together && turn == 1))
            {
                foreach ((int note, float at, float held) in EagletMotif)
                {
                    if (tense)
                    {
                        band.Pick(note + RescueRaise + 12, start + at, held * 0.9f, 1f);
                    }
                    else
                    {
                        band.Chime(note + RescueRaise + 24, start + at, held, 0.028f);
                    }
                }
            }

            if (rope)
            {
                foreach ((float at, float held, int note) in RescueRope)
                {
                    band.Pick(note - 12, start + at, held, tense ? 0.9f : 0.7f);
                    if (tense)
                    {
                        band.Lead(note + (together ? 12 : 0), start + at, held * 0.9f, 0.9f);
                    }
                }
            }
        }

        return band.Mix(tense
            ? new BandMix { Level = ScoreTenseLevel, RhythmDrive = 10f, EchoBeats = 0.75f, EchoAmount = 0.16f }
            : new BandMix { Level = ScoreStealthLevel, RhythmDrive = 2.5f, LeadDrive = 2f, EchoBeats = 1.5f, EchoAmount = 0.42f });
    }

    /// <summary>Two bars of what is under it: a clock and a low string while it is quiet, and the whole band running once it isn't.</summary>
    private static void RescueGround(Band band, float start, bool rope, bool tense, bool fill)
    {
        // Home and its fifth under the riffs; under the rope, down a step at a time, as whoever is on it goes.
        int[] roots = rope ? [48, 46, 44, 43] : [48, 48, 43, 43];
        if (tense)
        {
            band.Crash(start, 0.5f);
            band.Drums(Drum.Kick, "X..xX...X..xX...X..xX...X..xX.x.", start, 0.25f, 0.95f);
            band.Drums(Drum.Snare, fill ? "....X..o....X.......X...x.xxXXXX" : "....X..o....X.......X..o....X..o", start, 0.25f);
            band.Drums(Drum.Hat, "XxxxXxxxXxxxXxxxXxxxXxxxXxxxXxxx", start, 0.25f, 0.55f);
        }
        else
        {
            band.Drums(Drum.Kick, "x.......x.......x.......x.....x.", start, 0.25f, 0.45f);
            band.Drums(Drum.Rim, "....x..........x....x.......x...", start, 0.25f, 0.45f);
            for (int beat = 0; beat < RiffBeats; beat++)
            {
                band.Tick(start + beat, beat % 2 == 0 ? 0.05f : 0.032f, beat % 2 == 0 ? 2100f : 1700f);
            }
        }

        for (int half = 0; half < roots.Length; half++)
        {
            int root = roots[half];
            float at = start + half * 2f;
            bool minor = root is 48;
            band.Organ(root + 12, at, 1.9f, tense ? 0.05f : 0.035f);
            band.Organ(root + 12 + (minor ? 3 : 4), at, 1.9f, tense ? 0.04f : 0.022f);
            band.Organ(root + 19, at, 1.9f, tense ? 0.04f : 0.022f);
            if (!tense)
            {
                band.Bass(root - 12, at, 0.8f, 0.8f);
                band.Bass(root - 12, at + 1.5f, 0.35f, 0.5f);
                continue;
            }

            band.Chime(half % 2 == 0 ? 79 : 72, at, 1.6f, 0.05f);
            band.Chord(root, at, 0.7f, 0.85f);
            for (int step = 0; step < 8; step++)
            {
                float on = at + step * 0.25f;
                if (step % 2 == 0)
                {
                    band.Bass(root - 12 + (step == 6 ? 12 : 0), on, 0.45f, step == 0 ? 1f : 0.8f);
                }

                if (step >= 3)
                {
                    band.Chug(root, on, step % 4 == 0 ? 0.95f : 0.65f);
                }
            }
        }

        if (fill && tense)
        {
            band.Tom(start + 6f, 150f);
            band.Tom(start + 6.5f, 120f);
            band.Tom(start + 7f, 95f);
            band.Tom(start + 7.5f, 75f);
        }
    }
}
