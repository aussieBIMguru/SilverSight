using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// Eaglet's riff (R40; ACT2_STORY §7): Act Two's answer to Music.Motif, on a driven guitar. Candidates
// that differ in shape and not only in notes, for Gavin to pick from by ear; nobody has heard any of them.
//   Leap    jumps an octave on the off beat, falls through the chord, and is into the A bar half a beat early.
//   Hammer  hardly moves: two knocks on the root and a step, counted three, three and two, a step higher each time.
//   Dive    misses the first beat, runs down, and climbs back by the C that turns to C sharp under it.
// He heard them and wanted hammer's drive with leap's notes, less scattered, so there are two more:
//   Surge   hammer's own rhythm, three, three and two, knocking; one leap to the octave and then only down, and it breathes on the last beat.
//   Charge  the same without the breath: quavers from end to end.
// Each is two bars of four over D minor and A, so that Sparrow's can answer it or be played on top of it, and
// each is left hanging without its last two notes, so that something may be left unfinished. Ours; they quote nobody's music.
public static partial class Music
{
    /// <summary>Whose riff a theme's tune carries.</summary>
    public enum RiffOwner
    {
        /// <summary>The first act's: <see cref="Motif"/>.</summary>
        Sparrow,

        /// <summary>The second act's: <see cref="EagletMotif"/>.</summary>
        Eaglet,

        /// <summary>One answering the other, or both at once.</summary>
        Both,
    }

    /// <summary>A riff Eaglet's might be.</summary>
    /// <param name="Name">One word, used in the file names.</param>
    /// <param name="Notes">Each note, the beat it starts on, and how many beats it lasts: two bars of four.</param>
    public sealed record EagletCandidate(string Name, IReadOnlyList<(int Note, float At, float For)> Notes);

    /// <summary>
    /// Which of <see cref="EagletCandidates"/> is Eaglet's, from 0. Surge: Gavin liked "the drive of hammer
    /// and the general notes of leap, if a bit too all over the shop", and said to go ahead with a blend.
    /// </summary>
    public const int EagletPick = 3;

    /// <summary>Beats a minute the candidates are played at, and beats in the pieces played by the band.</summary>
    public const float EagletTempo = 165f;

    /// <inheritdoc cref="EagletTempo"/>
    public const int EagletBeats = 64;

    /// <summary>Beats in a riff, his or Sparrow's: two bars of four.</summary>
    public const int RiffBeats = 8;

    /// <summary>The riffs to pick from: three to begin with, and two made from what Gavin said of them.</summary>
    public static IReadOnlyList<EagletCandidate> EagletCandidates { get; } =
    [
        new("leap",
        [
            (50, 0f, 0.5f), (62, 0.5f, 1f), (60, 1.5f, 0.5f), (57, 2f, 1f), (53, 3f, 0.5f), (55, 3.5f, 1f),
            (57, 4.5f, 0.5f), (61, 5f, 1f), (64, 6f, 1f), (57, 7f, 1f),
        ]),
        new("hammer",
        [
            (50, 0f, 0.5f), (50, 0.5f, 0.5f), (53, 1f, 0.5f), (50, 1.5f, 0.5f), (50, 2f, 0.5f), (55, 2.5f, 0.5f), (57, 3f, 1f),
            (49, 4f, 0.5f), (49, 4.5f, 0.5f), (52, 5f, 0.5f), (49, 5.5f, 0.5f), (49, 6f, 0.5f), (55, 6.5f, 0.5f), (52, 7f, 0.5f), (57, 7.5f, 0.5f),
        ]),
        new("dive",
        [
            (57, 0.5f, 0.25f), (55, 0.75f, 0.25f), (53, 1f, 0.5f), (50, 1.5f, 0.5f), (45, 2f, 1.5f), (48, 3.5f, 0.5f),
            (49, 4f, 1.5f), (52, 5.5f, 0.5f), (57, 6f, 1.5f), (61, 7.5f, 0.5f),
        ]),
        new("surge",
        [
            (50, 0f, 0.5f), (50, 0.5f, 0.5f), (62, 1f, 0.5f), (60, 1.5f, 0.5f), (60, 2f, 0.5f), (57, 2.5f, 0.5f), (55, 3f, 1f),
            (57, 4f, 0.5f), (57, 4.5f, 0.5f), (61, 5f, 0.5f), (57, 5.5f, 0.5f), (57, 6f, 0.5f), (64, 6.5f, 0.5f), (61, 7f, 1f),
        ]),
        new("charge",
        [
            (50, 0f, 0.5f), (50, 0.5f, 0.5f), (62, 1f, 0.5f), (60, 1.5f, 0.5f), (57, 2f, 0.5f), (57, 2.5f, 0.5f), (53, 3f, 0.5f), (55, 3.5f, 0.5f),
            (57, 4f, 0.5f), (57, 4.5f, 0.5f), (61, 5f, 0.5f), (57, 5.5f, 0.5f), (57, 6f, 0.5f), (64, 6.5f, 0.5f), (61, 7f, 0.5f), (57, 7.5f, 0.5f),
        ]),
    ];

    /// <summary>Eaglet's riff: what every theme of Act Two's that is his is written round.</summary>
    public static IReadOnlyList<(int Note, float At, float For)> EagletMotif => EagletCandidates[EagletPick].Notes;

    /// <summary>Whether a tune has in it, in any key, the riff or riffs it is meant to carry.</summary>
    public static bool Carries(IReadOnlyList<int> melody, RiffOwner whose) =>
        (whose == RiffOwner.Eaglet || HasRiff(melody, Motif)) && (whose == RiffOwner.Sparrow || HasRiff(melody, EagletMotif));

    /// <summary>Whether a tune has a riff's notes in a row, in any key.</summary>
    public static bool HasRiff(IReadOnlyList<int> melody, IReadOnlyList<(int Note, float At, float For)> riff)
    {
        for (int from = 0; from + riff.Count <= melody.Count; from++)
        {
            int raise = melody[from] - riff[0].Note, same = 0;
            while (same < riff.Count && melody[from + same] == riff[same].Note + raise)
            {
                same++;
            }

            if (same == riff.Count)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>A candidate alone on the rhythm guitar: four times round.</summary>
    public static short[] RenderEagletAlone(EagletCandidate riff, int sampleRate = Synth.DefaultSampleRate)
    {
        Band band = new(EagletTempo, EagletBeats / 2, sampleRate, seed: 8101);
        for (float start = 0f; start < EagletBeats / 2; start += RiffBeats)
        {
            EagletGuitar(band, riff, start);
        }

        return band.Mix(new BandMix { Level = ScoreCalmLevel }).Loop;
    }

    /// <summary>
    /// A candidate with the whole band. The rhythm guitar has it for eight bars, then the lead takes it an
    /// octave up over chords, and for the last four bars both have it. All three candidates are given the
    /// same arrangement, so that what is compared is the riff.
    /// </summary>
    public static ScoreTake RenderEagletBand(EagletCandidate riff, int sampleRate = Synth.DefaultSampleRate)
    {
        Band band = new(EagletTempo, EagletBeats, sampleRate, seed: 8102);
        for (int round = 0; round < EagletBeats / RiffBeats; round++)
        {
            float start = round * RiffBeats;
            EagletKit(band, start, fill: round % 4 == 3);
            EagletBass(band, start);
            bool lead = round >= 4, both = round >= 6;
            if (!lead || both)
            {
                EagletGuitar(band, riff, start);
            }
            else
            {
                EagletChords(band, start);
            }

            if (lead)
            {
                foreach ((int note, float at, float held) in riff.Notes)
                {
                    band.Lead(note + 12, start + at, held * 0.96f);
                }
            }
        }

        return band.Mix(new BandMix());
    }

    /// <summary>A candidate with Sparrow's: his and then Sparrow's answer, twice, and then four times both at once.</summary>
    public static ScoreTake RenderEagletWithSparrow(EagletCandidate riff, int sampleRate = Synth.DefaultSampleRate)
    {
        Band band = new(EagletTempo, EagletBeats, sampleRate, seed: 8103);
        for (int round = 0; round < EagletBeats / RiffBeats; round++)
        {
            float start = round * RiffBeats;
            EagletKit(band, start, fill: round % 4 == 3);
            EagletBass(band, start);
            bool both = round >= 4;
            if (both || round % 2 == 0)
            {
                EagletGuitar(band, riff, start);
            }
            else
            {
                EagletChords(band, start);
            }

            if (both || round % 2 == 1)
            {
                // Sparrow's as the first act has it: a horn, with a vibraphone on the same notes.
                foreach ((int note, float at, float held) in Motif)
                {
                    band.Brass(note, start + at, held, 0.5f, octaves: true);
                    band.Chime(note + 12, start + at, held, 0.16f);
                }
            }
        }

        return band.Mix(new BandMix());
    }

    /// <summary>The riff on the rhythm guitar, with the low string chugging wherever it leaves half a beat or more empty.</summary>
    private static void EagletGuitar(Band band, EagletCandidate riff, float start)
    {
        float free = 0f;
        foreach ((int note, float at, float held) in riff.Notes)
        {
            for (; free + 0.49f < at; free += 0.5f)
            {
                band.Chug(EagletRoot(free), start + free, 0.8f);
            }

            band.Pick(note, start + at, held);
            free = at + held;
        }
    }

    /// <summary>What the rhythm guitar plays when somebody else has the tune: a chord on the bar and one pushed ahead of the third beat, chugs between.</summary>
    private static void EagletChords(Band band, float start)
    {
        for (int bar = 0; bar < 2; bar++)
        {
            float at = bar * 4f;
            int root = EagletRoot(at);
            band.Chord(root, start + at, 0.9f);
            band.Chug(root, start + at + 1f);
            band.Chord(root, start + at + 1.5f, 0.9f);
            for (float chug = 2.5f; chug < 4f; chug += 0.5f)
            {
                band.Chug(root, start + at + chug);
            }
        }
    }

    /// <summary>The bass, on the chord's root in quavers.</summary>
    private static void EagletBass(Band band, float start)
    {
        for (float at = 0f; at < RiffBeats; at += 0.5f)
        {
            band.Bass(EagletRoot(at), start + at, 0.45f, at % 1f == 0f ? 1f : 0.8f);
        }
    }

    /// <summary>The kit: a snare on two and four, kicks that push ahead of the third beat, and a run on the snare to end every eighth bar.</summary>
    private static void EagletKit(Band band, float start, bool fill)
    {
        band.Crash(start, 0.7f);
        band.Drums(Drum.Kick, "X..xX...X..xX.x.", start, 0.5f);
        band.Drums(Drum.Snare, fill ? "..X...X...X.xxXX" : "..X...X...X...X.", start, 0.5f);
        band.Drums(Drum.Hat, "XxXxXxXxXxXxXxXx", start, 0.5f);
    }

    /// <summary>The root under a beat of the riff: low D for the first bar, low A for the second.</summary>
    private static int EagletRoot(float beat) => beat < 4f ? 38 : 33;
}
