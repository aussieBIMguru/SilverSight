using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// QUARRY's theme (R48): a long ride home with the sun in your eyes. Written for the band.
//   Hook:  a lone bell-like figure that falls down a fifth and hangs there, over open space.
//   Riff:  Eaglet's, moved to a seventh key and picked low and dry, a phrase and then a phrase of nothing.
//   Pace:  108, twenty-four bars, and the first of the scores in triplets: a gallop, three to the beat, where every
//          other theme goes in twos.
//   Lead:  calm, the plucked bass and the bell. Tense (from the bearings), the gallop is on the drums and the guitar, with
//          the riff over it and the falling fifth on brass.
// Ours; it quotes nobody's music. Not heard yet.
public static partial class Music
{
    /// <summary>QUARRY's theme on the way down; and on the way up.</summary>
    public const string QuarryCalm = "music_quarry_calm";

    /// <inheritdoc cref="QuarryCalm"/>
    public const string QuarryTense = "music_quarry_tense";

    /// <summary>Beats a minute, and beats in the loop: twenty-four bars of four.</summary>
    public const float QuarryTempo = 108f;

    /// <inheritdoc cref="QuarryTempo"/>
    public const int QuarryBeats = 96;

    /// <summary>How far Eaglet's riff is moved, in semitones.</summary>
    private const int QuarryRaise = 6;

    private const float Triplet = 1f / 3f;

    /// <summary>The roots under each bar of the riff, and under each two bars of the falling tune.</summary>
    private static readonly int[] QuarryRoots = [44, 42], QuarrySteps = [44, 40, 47, 42];

    /// <summary>The hook, over two bars: the beat, how long, the note.</summary>
    private static readonly (float At, float For, int Note)[] QuarryFall =
        [(0f, 1.5f, 75), (1f + 2f * Triplet, Triplet, 73), (2f, 2f, 68), (4f, 1f, 71), (5f, Triplet, 70), (5f + Triplet, Triplet, 68), (5f + 2f * Triplet, Triplet, 66), (6f, 2f, 63)];

    /// <summary>QUARRY's own riff, as notes in the order they are played: the falling tune.</summary>
    public static IReadOnlyList<int> QuarryRiff => [.. QuarryFall.Select(note => note.Note)];

    /// <summary>QUARRY's tune, as notes in the order they are played: Eaglet's riff, and the fall.</summary>
    public static IReadOnlyList<int> QuarryMelody => [.. EagletMotif.Select(note => note.Note + QuarryRaise), .. QuarryRiff];

    private static ScoreTake PerformQuarry(bool tense, int sampleRate)
    {
        Band band = new(QuarryTempo, QuarryBeats, sampleRate, seed: 4801);
        for (int round = 0; round < QuarryBeats / RiffBeats; round++)
        {
            float start = round * RiffBeats;
            if (tense)
            {
                QuarryGallop(band, start, round);
            }
            else
            {
                QuarryWalk(band, start, round);
            }
        }

        return band.Mix(tense
            ? new BandMix { Level = ScoreTenseLevel, RhythmDrive = 12f, EchoBeats = 2f * Triplet, EchoAmount = 0.18f }
            : new BandMix { Level = ScoreCalmLevel, RhythmDrive = 2f, EchoBeats = 1f + Triplet, EchoAmount = 0.34f });
    }

    /// <summary>Two bars of the way down: a slow hoofbeat, the riff low and dry, and the bell turn about with it.</summary>
    private static void QuarryWalk(Band band, float start, int round)
    {
        bool falls = round % 4 >= 2;
        for (int beat = 0; beat < RiffBeats; beat++)
        {
            int root = falls ? QuarrySteps[round % 2 * 2 + beat / 4] : QuarryRoots[beat / 4];
            band.Kick(start + beat, beat % 2 == 0 ? 0.75f : 0.45f);
            band.Rim(start + beat + 2f * Triplet, 0.35f);
            band.Tick(start + beat + Triplet, 0.03f, 1500f);
            if (beat % 2 == 0)
            {
                band.Bass(root, start + beat, 0.9f, 0.9f);
                band.Bass(root + 7, start + beat + 1f + 2f * Triplet, 0.3f, 0.6f);
            }
        }

        if (!falls)
        {
            foreach ((int note, float at, float held) in EagletMotif)
            {
                band.Pick(note + QuarryRaise, start + at, MathF.Max(0.3f, held), 0.8f);
            }

            return;
        }

        foreach ((float at, float held, int note) in QuarryFall)
        {
            band.Chime(note, start + at, held, 0.08f);
            band.Pick(note - 12, start + at, held, 0.4f);
        }
    }

    /// <summary>Two bars of the way up: three to the beat on everything that can carry it.</summary>
    private static void QuarryGallop(Band band, float start, int round)
    {
        bool falls = round % 4 >= 2;
        for (int beat = 0; beat < RiffBeats; beat++)
        {
            float at = start + beat;
            int root = falls ? QuarrySteps[round % 2 * 2 + beat / 4] : QuarryRoots[beat / 4];
            for (int third = 0; third < 3; third++)
            {
                // The gallop: one, and then two close together.
                if (third != 1 || beat % 4 == 3)
                {
                    band.Chug(root + 12, at + third * Triplet, third == 0 ? 0.95f : 0.65f);
                }

                band.Bass(root + (third == 2 && beat % 2 == 1 ? 12 : 0), at + third * Triplet, 0.28f, third == 0 ? 1f : 0.65f);
            }

            band.Drums(Drum.Kick, beat % 2 == 0 ? "X.o" : "o.o", at, Triplet);
            band.Drums(Drum.Snare, beat % 2 == 1 ? "X.." : beat % 8 == 6 ? ".oo" : "...", at, Triplet, 1.05f);
            band.Drums(Drum.Hat, "xxx", at, Triplet, 0.55f);
        }

        if (round % 2 == 0)
        {
            band.Crash(start, 0.5f);
        }

        if (!falls || round % 8 >= 6)
        {
            foreach ((int note, float at, float held) in EagletMotif)
            {
                band.Lead(note + QuarryRaise + 12, start + at, held * 0.85f);
            }
        }

        if (falls)
        {
            foreach ((float at, float held, int note) in QuarryFall)
            {
                band.Brass(note - 12, start + at, held * 0.9f, 0.1f, octaves: true);
                band.Lead(note, start + at, held * 0.85f, 0.6f);
            }
        }
    }
}
