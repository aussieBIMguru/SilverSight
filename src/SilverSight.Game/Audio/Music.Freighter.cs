using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// FREIGHTER's own theme, written again for the band (Gavin, 25 Dec 2026: the later themes were thin and
// quiet; "driving beat and riffs, elec/heavy guitar"). It had been a squeezebox over an engine's thump.
//   Riff:  a heavy shuffle, long and short like a hull taking a sea: a chord and a chug, twice, then
//          three notes walked up and back (the flat third, the fourth, the flat third) and a chord to
//          land on. The answering bar walks down from the fifth and lands a tone under, on F sharp.
//          Seventeen strokes in two bars.
//   Key:   G sharp minor, which nothing else is in; E and F sharp in the middle, D sharp to turn it round.
//   Pace:  twelve quavers to the bar in four big beats, 100 of those a minute.
//   Lead:  a squeezebox (two reeds a hair apart) with the lead guitar; calm, the squeezebox alone.
// How it differs from its neighbours: TOWER before it is a funk in five in C minor; CAVES after it is a
// slow six on F sharp with an echo on everything. This is the only shuffle in twelve and the only theme
// with a squeezebox. A ship's bell is struck at the top of every fourth bar.
// The game's motif is the tune of the last two bars, moved to G sharp minor. Ours; it quotes nobody.
public static partial class Music
{
    /// <summary>FREIGHTER's theme while the ship does not know you are aboard, and when it does.</summary>
    public const string FreighterCalm = "music_freighter_calm";

    /// <inheritdoc cref="FreighterCalm"/>
    public const string FreighterTense = "music_freighter_tense";

    /// <summary>Quavers a minute of FREIGHTER's theme, and how many quavers it is: sixteen bars of twelve.</summary>
    public const float FreighterTempo = 300f;

    /// <inheritdoc cref="FreighterTempo"/>
    public const int FreighterQuavers = 192;

    /// <summary>The G sharp the riff rolls on.</summary>
    private const int FreighterRoot = 44;

    private static readonly Stroke[] FreighterFirst =
    [
        new(0f, 0, 1.6f, 'c'), new(2f, 0, 0.7f, 'm'), new(3f, 0, 1.6f, 'c'), new(5f, 0, 0.7f, 'm'),
        new(6f, 3, 0.95f, 'n'), new(7f, 5, 0.95f, 'n'), new(8f, 3, 0.95f, 'n'), new(9f, 0, 1.9f, 'c'), new(11f, 0, 0.7f, 'm'),
    ];

    private static readonly Stroke[] FreighterSecond =
    [
        new(0f, 0, 1.6f, 'c'), new(2f, 0, 0.7f, 'm'), new(3f, 0, 1.6f, 'c'), new(5f, 0, 0.7f, 'm'),
        new(6f, 7, 0.95f, 'n'), new(7f, 5, 0.95f, 'n'), new(8f, 3, 0.95f, 'n'), new(9f, -2, 2.9f, 'c'),
    ];

    // The bars that leave G sharp: a chord on each big beat with a chug before the next.
    private static readonly Stroke[] FreighterStabs =
    [
        new(0f, 0, 1.9f, 'c'), new(2f, 0, 0.7f, 'm'), new(3f, 0, 1.9f, 'c'), new(5f, 0, 0.7f, 'm'), new(6f, 0, 1.9f, 'c'), new(8f, 0, 0.7f, 'm'), new(9f, 0, 1.9f, 'c'), new(11f, 0, 0.7f, 'm'),
    ];

    /// <summary>FREIGHTER's riff, as semitones above G sharp in the order they are struck.</summary>
    public static IReadOnlyList<int> FreighterRiff => [.. FreighterFirst.Concat(FreighterSecond).Select(stroke => stroke.Step)];

    // The tune: the bar, the quaver in it, how many quavers, the note. The motif in bars 14 and 15.
    private static readonly (int Bar, float At, float For, int Note)[] FreighterTune =
    [
        (4, 0f, 3f, 80), (4, 3f, 2f, 78), (4, 5f, 1f, 75), (4, 6f, 3f, 76), (4, 9f, 3f, 75), (5, 0f, 3f, 73), (5, 3f, 3f, 75), (5, 6f, 3f, 71), (5, 9f, 3f, 73),
        (6, 0f, 2f, 80), (6, 2f, 1f, 83), (6, 3f, 3f, 85), (6, 6f, 2f, 83), (6, 8f, 1f, 80), (6, 9f, 3f, 78), (7, 0f, 6f, 80), (7, 6f, 3f, 78), (7, 9f, 3f, 73),
        (8, 0f, 3f, 76), (8, 3f, 3f, 80), (8, 6f, 6f, 83), (9, 0f, 3f, 88), (9, 3f, 3f, 87), (9, 6f, 3f, 83), (9, 9f, 3f, 80),
        (10, 0f, 3f, 78), (10, 3f, 3f, 82), (10, 6f, 6f, 85), (11, 0f, 3f, 87), (11, 3f, 3f, 82), (11, 6f, 3f, 79), (11, 9f, 3f, 75),
        (12, 0f, 1f, 80), (12, 1f, 1f, 83), (12, 2f, 1f, 80), (12, 3f, 3f, 87), (12, 6f, 1f, 85), (12, 7f, 1f, 83), (12, 8f, 1f, 80), (12, 9f, 3f, 78),
        (13, 0f, 1f, 75), (13, 1f, 1f, 78), (13, 2f, 1f, 80), (13, 3f, 3f, 83), (13, 6f, 3f, 80), (13, 9f, 3f, 78),
        (14, 0f, 4f, 80), (14, 4f, 2f, 83), (14, 6f, 6f, 87), (15, 0f, 4f, 85), (15, 4f, 2f, 82), (15, 6f, 6f, 79),
    ];

    /// <summary>FREIGHTER's tune, as notes in the order they are played.</summary>
    public static IReadOnlyList<int> FreighterMelody => [.. FreighterTune.Select(note => note.Note)];

    /// <inheritdoc cref="FreighterCalm"/>
    public static short[] RenderFreighterCalm(int sampleRate = Synth.DefaultSampleRate) => PerformFreighter(tense: false, sampleRate).Loop;

    /// <inheritdoc cref="FreighterCalm"/>
    public static short[] RenderFreighterTense(int sampleRate = Synth.DefaultSampleRate) => PerformFreighter(tense: true, sampleRate).Loop;

    private static ScoreTake PerformFreighter(bool tense, int sampleRate)
    {
        // Written in quavers; a foot taps every three of them.
        Band band = new(FreighterTempo, FreighterQuavers, sampleRate, seed: 4470, pulse: 3f);
        for (int bar = 0; bar < 16; bar++)
        {
            float start = bar * 12f;
            bool odd = bar % 2 == 1;

            // Where the bar sits: G sharp, but E for two bars and F sharp and D sharp for one each in the middle, and D sharp to end.
            int away = bar is 8 or 9 ? -4 : bar == 10 ? -2 : bar is 11 or 15 ? -5 : 0;
            int root = FreighterRoot + away;
            Stroke[] riff = away != 0 ? FreighterStabs : odd ? FreighterSecond : FreighterFirst;

            // The shuffle: kick on the one and the three with a push before each, snare on the two and the four.
            band.Drums(Drum.Kick, tense ? "X....xX....x" : "X.....X.....", start, 1f, tense ? 1f : 0.85f);
            band.Drums(Drum.Snare, tense && odd ? "...X.....Xoo" : "...X.....X..", start, 1f, tense ? 1f : 0.6f);
            band.Drums(Drum.Hat, tense ? "XoxXoxXoxXox" : "x.xx.xx.xx.x", start, 1f, 0.9f);
            if (tense && bar % 4 == 0)
            {
                band.Crash(start);
            }

            // The ship's bell, at the top of every fourth bar.
            if (bar % 4 == 0)
            {
                band.Chime(87, start, 6f, tense ? 0.12f : 0.16f);
                band.Metal(start, 0.06f, 1760f);
            }

            foreach (Stroke stroke in riff)
            {
                // Calm, the palm stays on the strings and the chords are left to the squeezebox.
                if (tense)
                {
                    band.Riff([stroke], start, root);
                }
                else
                {
                    band.Chug(root + stroke.Step, start + stroke.At, stroke.How == 'm' ? 0.8f : 1f);
                }

                int note = root + stroke.Step - 12;
                band.Bass(note < 30 ? note + 12 : note, start + stroke.At, MathF.Min(stroke.For, 1.8f), stroke.How == 'm' ? 0.8f : 1f);
            }

            // The squeezebox: breathed in for half the bar and out for the other, the chord's fifth and its octave.
            foreach (float at in (float[])[0f, 6f])
            {
                band.Reeds(root + 19, start + at, 5.6f, tense ? 0.035f : 0.06f);
                band.Reeds(root + 24, start + at, 5.6f, tense ? 0.03f : 0.05f);
            }
        }

        foreach ((int bar, float at, float held, int note) in FreighterTune)
        {
            band.Reeds(note, bar * 12f + at, held, tense ? 0.07f : 0.15f);
        }

        if (tense)
        {
            band.LeadTune(FreighterTune, 12f);
        }

        return band.Mix(tense ? new BandMix { Level = ScoreTenseLevel } : new BandMix { Level = ScoreCalmLevel, RhythmDrive = RhythmDriveCalm, Rhythm = 0.4f });
    }
}
