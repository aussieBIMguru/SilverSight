using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// WORKSHOP's own theme, written again for the band (Gavin, 25 Dec 2026: the later themes were thin and
// quiet; "driving beat and riffs, elec/heavy guitar"). It had been an escapement and a comb with no drum.
//   Riff:  clockwork: the low B under the palm on every other quaver and a picked note between each,
//          climbing fifth, seventh, octave and turning back; the answering bar goes fifth, sixth, fifth
//          and drops to the third. Fourteen strokes in two bars of seven.
//   Key:   B minor, with G and A for two bars each and E minor and F sharp to turn it round.
//   Pace:  seven quavers to the bar, counted two, two and three, at 252 quavers a minute.
//   Lead:  the lead guitar with a comb of steel tongues (a musical box nobody has finished) an octave
//          over it; calm, the comb alone picks the riff and the tune.
// How it differs from its neighbours: PRISON before it stamps at half time in F; SUMMIT after it is in
// ten, in B flat minor. This is the only theme in seven quavers, a machine with one short leg, and the
// only one whose riff is picked note by note and not chugged. An escapement ticks every quaver throughout.
// The game's motif comes in the third and fourth bars and again in the eleventh and twelfth, moved to B
// minor and laid across the fourteen quavers. Ours; it quotes nobody's music.
public static partial class Music
{
    /// <summary>WORKSHOP's theme while the place is ticking over, and when it is after you.</summary>
    public const string WorkshopCalm = "music_workshop_calm";

    /// <inheritdoc cref="WorkshopCalm"/>
    public const string WorkshopTense = "music_workshop_tense";

    /// <summary>Quavers a minute of WORKSHOP's theme, and how many quavers it is: sixteen bars of seven.</summary>
    public const float WorkshopTempo = 252f;

    /// <inheritdoc cref="WorkshopTempo"/>
    public const int WorkshopBeats = 112;

    /// <summary>The B the clockwork turns on.</summary>
    private const int WorkshopRoot = 47;

    private static readonly Stroke[] WorkshopFirst =
    [
        new(0f, 0, 0.6f, 'm'), new(1f, 7, 0.95f, 'n'), new(2f, 0, 0.6f, 'm'), new(3f, 10, 0.95f, 'n'), new(4f, 0, 0.6f, 'm'), new(5f, 12, 0.95f, 'n'), new(6f, 10, 0.95f, 'n'),
    ];

    private static readonly Stroke[] WorkshopSecond =
    [
        new(0f, 0, 0.6f, 'm'), new(1f, 7, 0.95f, 'n'), new(2f, 0, 0.6f, 'm'), new(3f, 8, 0.95f, 'n'), new(4f, 0, 0.6f, 'm'), new(5f, 7, 0.95f, 'n'), new(6f, 3, 0.95f, 'n'),
    ];

    // Each pair of bars' root, as semitones from B: none where the riff is played, and the chords between.
    private static readonly int[] WorkshopBars = [0, 0, -4, -2, 0, 0, -7, -5];

    /// <summary>WORKSHOP's riff, as semitones above B in the order they are struck.</summary>
    public static IReadOnlyList<int> WorkshopRiff => [.. WorkshopFirst.Concat(WorkshopSecond).Select(stroke => stroke.Step)];

    // The tune: the bar, the quaver in it, how many quavers, the note. The motif in bars 2 and 3 and in 10 and 11.
    private static readonly (int Bar, float At, float For, int Note)[] WorkshopTune =
    [
        (2, 0f, 3f, 83), (2, 3f, 1f, 86), (2, 4f, 3f, 90), (3, 0f, 3f, 88), (3, 3f, 1f, 85), (3, 4f, 3f, 82),
        (4, 0f, 2f, 86), (4, 2f, 2f, 83), (4, 4f, 3f, 79), (5, 0f, 2f, 81), (5, 2f, 2f, 83), (5, 4f, 3f, 86),
        (6, 0f, 2f, 85), (6, 2f, 2f, 81), (6, 4f, 3f, 76), (7, 0f, 2f, 78), (7, 2f, 2f, 81), (7, 4f, 3f, 85),
        (8, 0f, 4f, 86), (8, 4f, 1f, 85), (8, 5f, 2f, 83), (9, 0f, 2f, 78), (9, 2f, 2f, 83), (9, 4f, 3f, 90),
        (10, 0f, 3f, 83), (10, 3f, 1f, 86), (10, 4f, 3f, 90), (11, 0f, 3f, 88), (11, 3f, 1f, 85), (11, 4f, 3f, 82),
        (12, 0f, 2f, 88), (12, 2f, 2f, 86), (12, 4f, 3f, 83), (13, 0f, 2f, 79), (13, 2f, 2f, 83), (13, 4f, 3f, 88),
        (14, 0f, 2f, 90), (14, 2f, 2f, 85), (14, 4f, 3f, 82), (15, 0f, 1f, 85), (15, 1f, 1f, 82), (15, 2f, 1f, 78), (15, 3f, 1f, 82), (15, 4f, 3f, 85),
    ];

    /// <summary>WORKSHOP's tune, as notes in the order they are played.</summary>
    public static IReadOnlyList<int> WorkshopMelody => [.. WorkshopTune.Select(note => note.Note)];

    /// <inheritdoc cref="WorkshopCalm"/>
    public static short[] RenderWorkshopCalm(int sampleRate = Synth.DefaultSampleRate) => PerformWorkshop(tense: false, sampleRate).Loop;

    /// <inheritdoc cref="WorkshopCalm"/>
    public static short[] RenderWorkshopTense(int sampleRate = Synth.DefaultSampleRate) => PerformWorkshop(tense: true, sampleRate).Loop;

    private static ScoreTake PerformWorkshop(bool tense, int sampleRate)
    {
        // Written in quavers; a foot taps every two of them.
        Band band = new(WorkshopTempo, WorkshopBeats, sampleRate, seed: 7007, pulse: 2f);
        for (int bar = 0; bar < 16; bar++)
        {
            float start = bar * 7f;
            int away = WorkshopBars[bar / 2], root = WorkshopRoot + away;
            bool clockwork = away == 0, odd = bar % 2 == 1;

            // The escapement: every quaver, a lower tock where each group of the two, two and three begins.
            for (int quaver = 0; quaver < 7; quaver++)
            {
                band.Tick(start + quaver, quaver is 0 or 2 or 4 ? 0.06f : 0.035f, quaver is 0 or 2 or 4 ? 1500f : 2300f);
            }

            if (tense)
            {
                // Kick where the first and last groups begin, pushed once between; snare where the second begins and before the bar turns.
                band.Drums(Drum.Kick, odd ? "X..x....X....x" : "X..x....X.....", start, 0.5f);
                band.Drums(Drum.Snare, odd ? "....X.....X.oo" : "....X.....X...", start, 0.5f);
                band.Drums(Drum.Hat, "x.x.x.x.x.x.x.", start, 0.5f);
                band.Hat(start + 6f, 0.9f, open: true);
                band.Metal(start, 0.08f, 1300f);
                if (bar % 4 == 0)
                {
                    band.Crash(start);
                }
            }
            else
            {
                band.Kick(start, 0.85f);
                band.Kick(start + 4f, 0.75f);
                band.Rim(start + 2f, 0.9f);
                band.Snare(start + 5f, 0.45f);
                band.Drums(Drum.Hat, "x.x.x.x", start, 1f, 0.6f);
            }

            if (clockwork)
            {
                Stroke[] riff = odd ? WorkshopSecond : WorkshopFirst;
                band.Riff(riff, start, WorkshopRoot, tense ? 1f : 0.8f);
                foreach (Stroke stroke in riff)
                {
                    // The bass has the low B where the guitar has it, and the picked notes with it, an octave under.
                    band.Bass(WorkshopRoot - 12 + (stroke.How == 'm' ? 0 : stroke.Step), start + stroke.At, 0.9f, stroke.How == 'm' ? 1f : 0.75f);
                    if (!tense && stroke.How != 'm')
                    {
                        band.Chime(WorkshopRoot + 24 + stroke.Step, start + stroke.At, 1.5f, 0.11f);
                    }
                }
            }
            else
            {
                // The chords between: struck where each group begins and chugged in the gaps.
                foreach (float at in (float[])[0f, 2f, 4f])
                {
                    if (tense)
                    {
                        band.Chord(root, start + at, 0.95f);
                    }
                    else
                    {
                        band.Pick(root + 12, start + at, 1.8f, 0.8f);
                        band.Chime(root + 31, start + at + 1f, 1.5f, 0.1f);
                    }

                    band.Bass(root > 42 ? root - 12 : root, start + at, 1.6f);
                }

                foreach (float at in (float[])[1f, 3f, 5f, 6f])
                {
                    band.Chug(root, start + at, tense ? 1f : 0.7f);
                }
            }
        }

        // The tune: the guitar with the comb over it; calm, the comb alone, an octave down where it is easier on the ear.
        foreach ((int bar, float at, float held, int note) in WorkshopTune)
        {
            band.Chime(tense ? note + 12 : note, bar * 7f + at, held, tense ? 0.07f : 0.2f);
        }

        if (tense)
        {
            band.LeadTune(WorkshopTune, 7f);
        }

        return band.Mix(tense ? new BandMix { Level = ScoreTenseLevel } : new BandMix { Level = ScoreCalmLevel, RhythmDrive = RhythmDriveCalm, Rhythm = 0.5f });
    }
}
