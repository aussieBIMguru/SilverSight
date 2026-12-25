using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// SUMMIT's own theme, written again for the band (Gavin, 25 Dec 2026: the later themes were thin and
// quiet; "driving beat and riffs, elec/heavy guitar"). It had been struck glass and held strings: no
// bass moved and there was no drum.
//   Riff:  a climb. Two groups of three galloped on the low B flat (a chord, then chugs), then two
//          chords of two quavers each that step up the mountain bar by bar: A flat and D flat, D flat
//          and E flat, E flat and F, G flat and F. Thirty-two strokes in four bars.
//   Key:   B flat minor.
//   Pace:  ten quavers to the bar, counted three, three, two and two, at 280 quavers a minute.
//   Lead:  a trumpet and the lead guitar together; calm, the trumpet alone over struck glass.
// How it differs from its neighbours: WORKSHOP before it is picked clockwork in seven; TOWER after it
// is five slow crotchets with a funk in them. This is the only theme in ten and the only one in B flat
// minor, and its riff is the only one that never repeats inside four bars. Kettledrums mark the bar.
// The game's motif is the tune of the seventh and eighth bars and of the last two, moved to B flat
// minor and laid across the ten. Ours; it quotes nobody's music.
public static partial class Music
{
    /// <summary>SUMMIT's theme while the road is quiet, and when it is not.</summary>
    public const string SummitCalm = "music_summit_calm";

    /// <inheritdoc cref="SummitCalm"/>
    public const string SummitTense = "music_summit_tense";

    /// <summary>Quavers a minute of SUMMIT's theme, and how many quavers it is: twenty bars of ten.</summary>
    public const float SummitTempo = 280f;

    /// <inheritdoc cref="SummitTempo"/>
    public const int SummitBeats = 200;

    /// <summary>The B flat the riff gallops on.</summary>
    private const int SummitRoot = 46;

    // The two chords that end each of the riff's four bars, as semitones from B flat.
    private static readonly (int First, int Second)[] SummitClimb = [(-2, 3), (3, 5), (5, 7), (8, 7)];

    /// <summary>SUMMIT's riff, as semitones above B flat in the order they are struck.</summary>
    public static IReadOnlyList<int> SummitRiff => [.. SummitClimb.SelectMany(climb => (int[])[0, 0, 0, 0, 0, 0, climb.First, climb.Second])];

    // The tune: the bar, the quaver in it, how many quavers, the note. The motif in bars 6 and 7 and in 18 and 19.
    private static readonly (int Bar, float At, float For, int Note)[] SummitTune =
    [
        (4, 0f, 3f, 77), (4, 3f, 3f, 75), (4, 6f, 2f, 72), (4, 8f, 2f, 73), (5, 0f, 3f, 77), (5, 3f, 3f, 78), (5, 6f, 2f, 80), (5, 8f, 2f, 82),
        (6, 0f, 3f, 82), (6, 3f, 3f, 85), (6, 6f, 4f, 89), (7, 0f, 3f, 87), (7, 3f, 3f, 84), (7, 8f, 2f, 81),
        (8, 0f, 6f, 82), (8, 6f, 2f, 80), (8, 8f, 2f, 77), (9, 0f, 3f, 78), (9, 3f, 3f, 77), (9, 6f, 2f, 73), (9, 8f, 2f, 75),
        (10, 0f, 3f, 77), (10, 3f, 1f, 78), (10, 4f, 2f, 80), (10, 6f, 2f, 82), (10, 8f, 2f, 84), (11, 0f, 6f, 85), (11, 6f, 2f, 82), (11, 8f, 2f, 81),
        (12, 0f, 3f, 82), (12, 3f, 3f, 85), (12, 6f, 2f, 87), (12, 8f, 2f, 89), (13, 0f, 3f, 90), (13, 3f, 3f, 89), (13, 6f, 2f, 85), (13, 8f, 2f, 87),
        (14, 0f, 3f, 89), (14, 3f, 3f, 87), (14, 6f, 2f, 82), (14, 8f, 2f, 84), (15, 0f, 3f, 85), (15, 3f, 3f, 82), (15, 6f, 2f, 78), (15, 8f, 2f, 77),
        (16, 0f, 1f, 70), (16, 1f, 1f, 73), (16, 2f, 1f, 77), (16, 3f, 3f, 82), (16, 6f, 2f, 80), (16, 8f, 2f, 77),
        (17, 0f, 1f, 73), (17, 1f, 1f, 77), (17, 2f, 1f, 80), (17, 3f, 3f, 85), (17, 6f, 2f, 85), (17, 8f, 2f, 87),
        (18, 0f, 3f, 82), (18, 3f, 3f, 85), (18, 6f, 4f, 89), (19, 0f, 3f, 87), (19, 3f, 3f, 84), (19, 8f, 2f, 81),
    ];

    /// <summary>SUMMIT's tune, as notes in the order they are played.</summary>
    public static IReadOnlyList<int> SummitMelody => [.. SummitTune.Select(note => note.Note)];

    /// <inheritdoc cref="SummitCalm"/>
    public static short[] RenderSummitCalm(int sampleRate = Synth.DefaultSampleRate) => PerformSummit(tense: false, sampleRate).Loop;

    /// <inheritdoc cref="SummitCalm"/>
    public static short[] RenderSummitTense(int sampleRate = Synth.DefaultSampleRate) => PerformSummit(tense: true, sampleRate).Loop;

    private static ScoreTake PerformSummit(bool tense, int sampleRate)
    {
        // Written in quavers; a foot taps every two of them.
        Band band = new(SummitTempo, SummitBeats, sampleRate, seed: 8848, pulse: 2f);

        // The struck glass: a note falling through the chord, one to each group of the bar.
        int[] glass = [89, 85, 82, 77];
        for (int bar = 0; bar < 20; bar++)
        {
            float start = bar * 10f;
            (int first, int second) = SummitClimb[bar % 4];

            // The kit: a kick where each group begins and a snare where it ends. Calm, rims for the snares and half the kicks' weight.
            band.Drums(Drum.Kick, tense ? "X....xX....xX...X..." : "X.....X.....X...X...", start, 0.5f, tense ? 1f : 0.8f);
            band.Drums(tense ? Drum.Snare : Drum.Rim, tense ? "....X.....X...X...Xo" : "....X.....X.......X.", start, 0.5f);
            band.Drums(Drum.Hat, tense ? "x.x.x.x.x.x.x.x.x.x." : "x...x.x...x.x...x...", start, 0.5f);

            // Kettledrums on the one and where the twos begin.
            band.Tom(start, 98f, tense ? 0.8f : 0.5f);
            band.Tom(start + 6f, 73f, tense ? 0.8f : 0.5f);
            if (tense && bar % 4 == 0)
            {
                band.Crash(start);
            }

            // The riff: each group of three a chord and a gallop, then the two chords that climb.
            foreach (float group in (float[])[0f, 3f])
            {
                // Calm, only the chord that opens the bar rings; the palm is down for the rest.
                if (tense || group == 0f)
                {
                    band.Chord(SummitRoot, start + group, 0.95f, tense ? 1f : 0.85f);
                }
                else
                {
                    band.Chug(SummitRoot, start + group);
                }

                band.Chug(SummitRoot, start + group + 1f);
                band.Chug(SummitRoot, start + group + 2f);
                band.Chug(SummitRoot, start + group + 2.5f, 0.8f);
                band.Bass(SummitRoot - 12, start + group, 0.9f);
                band.Bass(SummitRoot - 12, start + group + 1f, 0.8f, 0.8f);
                band.Bass(SummitRoot - 12, start + group + 2f, 0.45f, 0.8f);
                band.Bass(SummitRoot - 12, start + group + 2.5f, 0.45f, 0.7f);
            }

            foreach ((float at, int step) in ((float, int)[])[(6f, first), (8f, second)])
            {
                if (tense)
                {
                    band.Chord(SummitRoot + step, start + at, 1.9f);
                }
                else
                {
                    band.Pick(SummitRoot + step, start + at, 1.9f, 0.8f);
                    band.Pick(SummitRoot + step + 7, start + at, 1.9f, 0.6f);
                }

                band.Bass(SummitRoot - 12 + step, start + at, 1.8f);
            }

            // Cold and high over it: the glass, and strings in a bare fifth a long way under.
            float[] groups = [0f, 3f, 6f, 8f];
            for (int i = 0; i < groups.Length; i++)
            {
                band.Chime(glass[(i + bar) % glass.Length], start + groups[i], 2f, tense ? 0.05f : 0.12f);
            }

            band.Strings(SummitRoot + 12, start, 9.6f, tense ? 0.05f : 0.09f);
            band.Strings(SummitRoot + 19, start, 9.6f, tense ? 0.04f : 0.07f);
        }

        foreach ((int bar, float at, float held, int note) in SummitTune)
        {
            band.Brass(tense ? note : note - 12, bar * 10f + at, held, tense ? 0.16f : 0.32f);
        }

        if (tense)
        {
            band.LeadTune(SummitTune, 10f);
        }

        return band.Mix(tense ? new BandMix { Level = ScoreTenseLevel } : new BandMix { Level = ScoreCalmLevel, RhythmDrive = RhythmDriveCalm, Rhythm = 0.4f });
    }
}
