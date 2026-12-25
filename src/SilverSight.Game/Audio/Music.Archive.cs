using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// ARCHIVE's own theme (Gavin, 24 Dec 2026: "jazzier/boppier"; 25 Dec: the later themes were thin and
// quiet). Written again for the band (Music.Band.cs).
//   Riff:  a swung blues figure on the guitar: the root, its flat third and fourth on the way up, a chord,
//          and the next bar down again from the fifth through the flat fifth. Fourteen strokes in two bars.
//   Key:   G minor, twelve bars round and round twice (G minor, D, G minor; C minor; E flat, D, home).
//   Pace:  132 with every quaver swung: a shuffle.
//   Lead:  calm, a whistle; hunted, an organ through a spinning speaker takes the first chorus and the lead
//          guitar the second.
// How it differs from its neighbours: it is the only theme that swings. EMBASSY before it is a waltz at
// 174; SHIPYARD after it gallops dead straight at 176 in E. It is a mission played by stealth, a caper:
// calm, it is finger snaps on two and four over a soft kick, a shaker, a walking bass, an organ jabbing off
// the beat and the game's motif whistled. Hunted, the same twenty-four bars are a shuffle played hard.
// The first chorus opens with the game's motif, moved to G. Ours; it quotes nobody's music.
public static partial class Music
{
    /// <summary>ARCHIVE's theme while nobody is looking for you, and when they are.</summary>
    public const string ArchiveCalm = "music_archive_calm";

    /// <inheritdoc cref="ArchiveCalm"/>
    public const string ArchiveTense = "music_archive_tense";

    /// <summary>Beats a minute of ARCHIVE's theme, and how many beats it is: twenty-four bars.</summary>
    public const float ArchiveTempo = 132f;

    /// <inheritdoc cref="ArchiveTempo"/>
    public const int ArchiveBeats = 96;

    /// <summary>How far into the beat the second quaver of a swung pair falls: two thirds, not a half.</summary>
    public const float ArchiveSwing = 2f / 3f;

    // The twelve bars: each one's root, and how far above it the third lies. Played twice.
    private static readonly (int Root, int Third)[] ArchiveBars =
    [
        (43, 3), (50, 4), (43, 3), (43, 3), (48, 3), (48, 3), (43, 3), (43, 3), (51, 4), (50, 4), (43, 3), (50, 4),
    ];

    private static readonly Stroke[] ArchiveRiffUp =
    [
        new(0f, 0, 0.6f, 'n'), new(ArchiveSwing, 0, 0.3f, 'm'), new(1f, 3, 0.6f, 'n'), new(1f + ArchiveSwing, 5, 0.33f, 'n'),
        new(2f, 0, 0.9f, 'c'), new(3f, 0, 0.3f, 'm'), new(3f + ArchiveSwing, -2, 0.33f, 'n'),
    ];

    private static readonly Stroke[] ArchiveRiffDown =
    [
        new(0f, 0, 0.6f, 'n'), new(ArchiveSwing, 0, 0.3f, 'm'), new(1f, 7, 0.6f, 'n'), new(1f + ArchiveSwing, 6, 0.33f, 'n'),
        new(2f, 5, 0.6f, 'n'), new(2f + ArchiveSwing, 3, 0.33f, 'n'), new(3f, 0, 0.9f, 'c'),
    ];

    /// <summary>ARCHIVE's riff, as semitones above the bar's root in the order they are struck.</summary>
    public static IReadOnlyList<int> ArchiveRiff => [.. ArchiveRiffUp.Concat(ArchiveRiffDown).Select(stroke => stroke.Step)];

    // The first chorus: the game's motif in G, and what answers it. The bar, the beat, how long, the note.
    private static readonly (int Bar, float At, float For, int Note)[] ArchiveChorus =
    [
        (0, 0f, 1.5f, 67), (0, 1.5f, 0.5f, 70), (0, 2f, 2f, 74), (1, 0f, 1.5f, 72), (1, 1.5f, 0.5f, 69), (1, 2f, 2f, 66),
        (2, 0f, 1f, 74), (2, 1f, ArchiveSwing, 72), (2, 1f + ArchiveSwing, 0.33f, 70), (2, 2f, 2f, 67), (3, 3f + ArchiveSwing, 0.33f, 65),
        (4, 0f, 1.5f, 75), (4, 1f + ArchiveSwing, 0.33f, 72), (4, 2f, 2f, 79), (5, 0f, 1f, 77), (5, 1f, 1f, 75), (5, 2f, 1.6f, 72), (5, 3f + ArchiveSwing, 0.33f, 70),
        (6, 0f, 1.5f, 74), (6, 1f + ArchiveSwing, 0.33f, 70), (6, 2f, 2f, 67),
        (8, 0f, 1f, 75), (8, 1f, 1f, 79), (8, 2f, 2f, 82), (9, 0f, 1f, 81), (9, 1f, 1f, 78), (9, 2f, 2f, 74),
        (10, 0f, 3f, 79), (11, 0f, ArchiveSwing, 74), (11, ArchiveSwing, 0.33f, 72), (11, 1f, 1f, 69), (11, 2f, 1.5f, 66),
    ];

    // The second chorus: the guitar's.
    private static readonly (int Bar, float At, float For, int Note)[] ArchiveSolo =
    [
        (12, 0f, ArchiveSwing, 67), (12, ArchiveSwing, 0.33f, 70), (12, 1f, ArchiveSwing, 72), (12, 1f + ArchiveSwing, 0.33f, 73), (12, 2f, 1.6f, 74),
        (13, 0f, 1f, 78), (13, 1f, ArchiveSwing, 74), (13, 1f + ArchiveSwing, 0.33f, 72), (13, 2f, 2f, 69),
        (14, 0f, ArchiveSwing, 79), (14, ArchiveSwing, 0.33f, 77), (14, 1f, ArchiveSwing, 74), (14, 1f + ArchiveSwing, 0.33f, 72), (14, 2f, ArchiveSwing, 70), (14, 2f + ArchiveSwing, 0.33f, 67),
        (14, 3f, ArchiveSwing, 65), (14, 3f + ArchiveSwing, 0.33f, 67), (15, 0f, 3f, 67),
        (16, 0f, 1.6f, 75), (16, 1f + ArchiveSwing, 0.33f, 72), (16, 2f, 1f, 79), (16, 3f, ArchiveSwing, 77), (16, 3f + ArchiveSwing, 0.33f, 75),
        (17, 0f, 2f, 72), (17, 2f, ArchiveSwing, 75), (17, 2f + ArchiveSwing, 0.33f, 77), (17, 3f, 1f, 79),
        (18, 0f, 1.6f, 82), (18, 1f + ArchiveSwing, 0.33f, 79), (18, 2f, ArchiveSwing, 77), (18, 2f + ArchiveSwing, 0.33f, 74), (18, 3f, 1f, 70),
        (19, 0f, ArchiveSwing, 67), (19, ArchiveSwing, 0.33f, 70), (19, 1f, 2f, 74),
        (20, 0f, ArchiveSwing, 75), (20, ArchiveSwing, 0.33f, 79), (20, 1f, 1f, 82), (20, 2f, 2f, 87),
        (21, 0f, 1f, 86), (21, 1f, 1f, 81), (21, 2f, 1f, 78), (21, 3f, 1f, 74),
        (22, 0f, 1.6f, 79), (22, 1f + ArchiveSwing, 0.33f, 77), (22, 2f, ArchiveSwing, 74), (22, 2f + ArchiveSwing, 0.33f, 70), (22, 3f, 1f, 67),
        (23, 0f, 1f, 66), (23, 1f, 1f, 69), (23, 2f, 1.5f, 74),
    ];

    /// <summary>ARCHIVE's tune, as notes in the order they are played.</summary>
    public static IReadOnlyList<int> ArchiveMelody =>[.. ArchiveChorus.Concat(ArchiveSolo).Select(note => note.Note)];

    /// <inheritdoc cref="ArchiveCalm"/>
    public static short[] RenderArchiveCalm(int sampleRate = Synth.DefaultSampleRate) => PerformArchive(tense: false, sampleRate).Loop;

    /// <inheritdoc cref="ArchiveCalm"/>
    public static short[] RenderArchiveTense(int sampleRate = Synth.DefaultSampleRate) => PerformArchive(tense: true, sampleRate).Loop;

    private static ScoreTake PerformArchive(bool tense, int sampleRate)
    {
        Band band = new(ArchiveTempo, ArchiveBeats, sampleRate, seed: 2106);
        for (int bar = 0; bar < 24; bar++)
        {
            (int root, int third) = ArchiveBars[bar % 12];
            float start = bar * 4f;
            int low = root - 12;
            bool odd = bar % 2 == 1;

            // The bass walks a note a beat: up the chord and over the top one bar, back down the next.
            int[] walk = third == 4 ? (odd ? [0, 4, 7, 10] : [0, 4, 7, 9]) : (odd ? [10, 9, 7, 3] : [0, 3, 7, 9]);
            for (int beat = 0; beat < 4; beat++)
            {
                band.Bass(low + walk[beat], start + beat, tense ? 0.6f : 0.85f, tense ? 1f : 0.9f);
                if (tense)
                {
                    // Hunted, each note is kicked up the octave on the swung quaver.
                    band.Bass(low + walk[beat] + 12, start + beat + ArchiveSwing, 0.3f, 0.7f);
                }
            }

            for (int beat = 0; beat < 4; beat++)
            {
                // The shaker, or the cymbal: on the beat and on its swung quaver.
                band.Hat(start + beat, tense ? 0.9f : 0.5f);
                band.Hat(start + beat + ArchiveSwing, tense ? 0.7f : 0.35f, open: tense && beat == 3);
            }

            if (tense)
            {
                // The shuffle: kick on one and three with a push into the three, the snare on two and four.
                band.Kick(start);
                band.Kick(start + 1f + ArchiveSwing, 0.75f);
                band.Kick(start + 2f);
                band.Snare(start + 1f);
                band.Snare(start + 3f);
                band.Snare(start + 3f + ArchiveSwing, 0.3f);
                if (bar % 12 == 0)
                {
                    band.Crash(start);
                }

                if (bar % 12 == 11)
                {
                    band.Tom(start + 2f + ArchiveSwing, 150f);
                    band.Tom(start + 3f, 120f);
                    band.Tom(start + 3f + ArchiveSwing, 92f);
                }

                band.Riff(odd ? ArchiveRiffDown : ArchiveRiffUp, start, root);
            }
            else
            {
                // The caper: a soft kick on one and three, fingers snapped on two and four.
                band.Kick(start, 0.6f);
                band.Kick(start + 2f, 0.5f);
                band.Rim(start + 1f, 0.9f);
                band.Rim(start + 3f, 0.9f);
            }

            // The organ jabs the third and the seventh off the beat; hunted, it holds them and growls.
            foreach (float at in tense ? (float[])[0f, 2f] : [ArchiveSwing, 2f + ArchiveSwing])
            {
                band.Organ(root + 12 + third, start + at, tense ? 1.6f : 0.3f, tense ? 0.05f : 0.09f);
                band.Organ(root + 22, start + at, tense ? 1.6f : 0.3f, tense ? 0.04f : 0.07f);
            }
        }

        // The tune. Calm, whistled, and the second chorus left to the organ, quietly. Hunted, the organ has
        // the first chorus with the whistle over it and the guitar has the second.
        foreach ((int bar, float at, float held, int note) in ArchiveChorus)
        {
            band.Whistle(note + 12, bar * 4f + at, held, tense ? 0.1f : 0.2f);
            if (tense)
            {
                band.Organ(note, bar * 4f + at, held, 0.13f);
            }
        }

        if (tense)
        {
            band.LeadTune(ArchiveSolo, 4f);
        }
        else
        {
            foreach ((int bar, float at, float held, int note) in ArchiveSolo)
            {
                band.Organ(note, bar * 4f + at, held, 0.09f);
            }
        }

        return band.Mix(tense
            ? new BandMix { Level = ScoreTenseLevel, RhythmDrive = 8f, LeadDrive = 5f }
            : new BandMix { Level = ScoreStealthLevel, Drums = 0.5f });
    }
}
