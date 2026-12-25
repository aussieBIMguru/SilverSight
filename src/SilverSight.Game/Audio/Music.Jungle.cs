using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// JUNGLE's own theme, written again for the band (Gavin, 25 Dec 2026: the later themes were thin and
// quiet; "driving beat and riffs, elec/heavy guitar"). It had been log drums and a flute at a sway.
//   Riff:  three, three and two: a power chord on the one, on the and-of-two and on the four, chugs
//          between, and the last chord a semitone up (B flat over A). The answering bar runs down
//          C sharp, B flat, A in its tail. Fifteen strokes in two bars.
//   Key:   A, in the mode with a flat second and a major third: the game's own D minor scale heard from
//          its fifth, so the motif fits it at the pitch it was written. The middle eight sit on D.
//   Pace:  138, with the toms talking in semiquavers the whole way.
//   Lead:  a breathy wooden flute, with the lead guitar an octave under it once they are looking for you.
// How it differs from its neighbours: SHIPYARD before it is a straight gallop in E minor at 176; PRISON
// after it is a half-time machine in F. This is the one built on toms and on a three-three-two, and the
// only one in this mode. A marimba goes round a five-note figure against the bar, as it did before.
// The tune opens with the game's motif at its own pitch, drawn out over four bars. Ours; it quotes nobody.
public static partial class Music
{
    /// <summary>JUNGLE's theme while the camp is quiet, and when it is not.</summary>
    public const string JungleCalm = "music_jungle_calm";

    /// <inheritdoc cref="JungleCalm"/>
    public const string JungleTense = "music_jungle_tense";

    /// <summary>Beats a minute of JUNGLE's theme, and how many beats it is: twenty-four bars.</summary>
    public const float JungleTempo = 138f;

    /// <inheritdoc cref="JungleTempo"/>
    public const int JungleBeats = 96;

    /// <summary>The A the riff sits on.</summary>
    private const int JungleRoot = 45;

    private static readonly Stroke[] JungleFirst =
    [
        new(0f, 0, 0.5f, 'c'), new(0.5f, 0, 0.3f, 'm'), new(1f, 0, 0.3f, 'm'), new(1.5f, 0, 0.5f, 'c'), new(2f, 0, 0.3f, 'm'), new(2.5f, 0, 0.3f, 'm'), new(3f, 1, 0.95f, 'c'),
    ];

    private static readonly Stroke[] JungleSecond =
    [
        new(0f, 0, 0.5f, 'c'), new(0.5f, 0, 0.3f, 'm'), new(1f, 0, 0.3f, 'm'), new(1.5f, 0, 0.5f, 'c'), new(2f, 0, 0.3f, 'm'),
        new(2.5f, 4, 0.5f, 'n'), new(3f, 1, 0.5f, 'n'), new(3.5f, 0, 0.5f, 'n'),
    ];

    // The middle eight: each bar's chord, as semitones from A.
    private static readonly int[] JungleMiddle = [5, 5, 1, 0, 5, 5, -2, 0];

    /// <summary>JUNGLE's riff, as semitones above A in the order they are struck.</summary>
    public static IReadOnlyList<int> JungleRiff => [.. JungleFirst.Concat(JungleSecond).Select(stroke => stroke.Step)];

    // The tune: the bar, the beat, how long, the note. The motif over bars 4 to 7 and again from 16.
    private static readonly (int Bar, float At, float For, int Note)[] JungleTune =
    [
        (4, 0f, 3f, 74), (4, 3f, 1f, 77), (5, 0f, 4f, 81), (6, 0f, 3f, 79), (6, 3f, 1f, 76), (7, 0f, 4f, 73),
        (8, 0f, 1.5f, 77), (8, 1.5f, 0.5f, 76), (8, 2f, 2f, 74), (9, 0f, 1f, 77), (9, 1f, 1f, 79), (9, 2f, 2f, 81),
        (10, 0f, 1.5f, 82), (10, 1.5f, 0.5f, 81), (10, 2f, 2f, 77), (11, 0f, 1f, 76), (11, 1f, 1f, 73), (11, 2f, 1f, 76), (11, 3f, 1f, 79),
        (12, 0f, 1.5f, 81), (12, 1.5f, 0.5f, 79), (12, 2f, 1f, 77), (12, 3f, 1f, 74), (13, 0f, 3f, 86), (13, 3f, 0.5f, 85), (13, 3.5f, 0.5f, 86),
        (14, 0f, 1f, 86), (14, 1f, 1f, 82), (14, 2f, 2f, 79), (15, 0f, 1.5f, 85), (15, 1.5f, 0.5f, 81), (15, 2f, 2f, 76),
        (16, 0f, 3f, 74), (16, 3f, 1f, 77), (17, 0f, 4f, 81), (18, 0f, 3f, 79), (18, 3f, 1f, 76), (19, 0f, 4f, 73),
        (20, 0f, 0.5f, 81), (20, 0.5f, 0.5f, 82), (20, 1f, 0.5f, 81), (20, 1.5f, 0.5f, 79), (20, 2f, 1f, 77), (20, 3f, 1f, 76),
        (21, 0f, 0.5f, 77), (21, 0.5f, 0.5f, 76), (21, 1f, 1f, 73), (21, 2f, 2f, 69),
        (22, 0f, 1f, 74), (22, 1f, 1f, 76), (22, 2f, 1f, 77), (22, 3f, 1f, 79), (23, 0f, 3f, 81),
    ];

    /// <summary>JUNGLE's tune, as notes in the order they are played.</summary>
    public static IReadOnlyList<int> JungleMelody => [.. JungleTune.Select(note => note.Note)];

    /// <inheritdoc cref="JungleCalm"/>
    public static short[] RenderJungleCalm(int sampleRate = Synth.DefaultSampleRate) => PerformJungle(tense: false, sampleRate).Loop;

    /// <inheritdoc cref="JungleCalm"/>
    public static short[] RenderJungleTense(int sampleRate = Synth.DefaultSampleRate) => PerformJungle(tense: true, sampleRate).Loop;

    private static ScoreTake PerformJungle(bool tense, int sampleRate)
    {
        Band band = new(JungleTempo, JungleBeats, sampleRate, seed: 3310);

        // The marimba's figure: five notes of the mode, so it meets the bar again only every five bars.
        int[] figure = [69, 73, 76, 70, 74];
        for (int bar = 0; bar < 24; bar++)
        {
            float start = bar * 4f;
            bool middle = bar is >= 8 and < 16, odd = bar % 2 == 1;
            int root = JungleRoot + (middle ? JungleMiddle[bar - 8] : 0);

            // The kick is the three-three-two; the back beat is a rim while it is quiet and a snare when not.
            band.Drums(Drum.Kick, "X.....x.....X...", start, 0.25f, tense ? 1f : 0.8f);
            band.Drums(tense ? Drum.Snare : Drum.Rim, "....X.......X...", start, 0.25f);
            band.Drums(Drum.Hat, tense ? "xoxoxoxoxoxoxoxo" : "x.xox.xox.xox.xo", start, 0.25f, 0.8f);

            // The toms talk between: three drums, a different sentence in the answering bar.
            (float At, float Hertz)[] toms = odd
                ? [(0.5f, 140f), (0.75f, 140f), (2f, 104f), (2.25f, 140f), (3.5f, 104f), (3.75f, 82f)]
                : [(0.5f, 104f), (0.75f, 140f), (2f, 104f), (2.5f, 82f), (2.75f, 82f)];
            foreach ((float at, float hertz) in toms)
            {
                band.Tom(start + at, hertz, tense ? 0.75f : 0.5f);
            }

            if (tense && bar % 8 == 0)
            {
                band.Crash(start);
            }

            for (int half = 0; half < 8; half++)
            {
                band.Chime(figure[(bar * 8 + half) % figure.Length], start + half * 0.5f, 0.4f, tense ? 0.05f : 0.1f);
            }

            if (middle)
            {
                // The middle eight: each chord struck on the three-three-two and chugged between.
                foreach (float at in (float[])[0f, 1.5f, 3f])
                {
                    if (tense)
                    {
                        band.Chord(root, start + at, at == 3f ? 0.9f : 0.5f);
                    }
                    else
                    {
                        band.Chug(root, start + at);
                    }

                    band.Bass(root - 12, start + at, 0.9f);
                }

                foreach (float at in (float[])[0.5f, 1f, 2f, 2.5f])
                {
                    band.Chug(root, start + at);
                    band.Bass(root - 12, start + at, 0.4f, 0.8f);
                }
            }
            else if (tense)
            {
                band.Riff(odd ? JungleSecond : JungleFirst, start, JungleRoot);
                foreach (Stroke stroke in odd ? JungleSecond : JungleFirst)
                {
                    band.Bass(JungleRoot - 12 + stroke.Step, start + stroke.At, MathF.Min(stroke.For, 0.45f));
                }
            }
            else
            {
                // Quiet, the riff with the palm on the strings.
                foreach (Stroke stroke in odd ? JungleSecond : JungleFirst)
                {
                    band.Chug(JungleRoot + stroke.Step, start + stroke.At);
                    band.Bass(JungleRoot - 12 + stroke.Step, start + stroke.At, MathF.Min(stroke.For, 0.45f), 0.9f);
                }
            }

            // A low reed holds the drone.
            band.Reeds(root, start, 3.8f, tense ? 0.03f : 0.05f);
        }

        // The flute, and under it the guitar once they are looking for you.
        foreach ((int bar, float at, float held, int note) in JungleTune)
        {
            band.Whistle(note + (tense ? 12 : 0), bar * 4f + at, held, tense ? 0.14f : 0.3f);
        }

        if (tense)
        {
            band.LeadTune(JungleTune, 4f);
        }

        return band.Mix(tense ? new BandMix { Level = ScoreTenseLevel } : new BandMix { Level = ScoreCalmLevel, RhythmDrive = RhythmDriveCalm, Rhythm = 0.36f });
    }
}
