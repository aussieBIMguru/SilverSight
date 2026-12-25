using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// EMBASSY's own theme (Gavin, 24 Dec 2026: "a waltz/DnB beat like track that can shift into a higher
// octane flavour if under fire"; 25 Dec: the score from here on was thin and quiet). Written again for
// the band (Music.Band.cs).
//   Riff:  in three. A power chord on the one, two chugs, then the chord's third and fifth picked on the
//          way out; the next bar answers it downwards from the octave. Eleven strokes over two bars.
//   Key:   D minor, a chord every two bars (the motif's own three and round by G minor, F and C).
//   Pace:  174 in three: a ballroom's pace, and a breakbeat's.
//   Lead:  calm, a vibraphone; under fire, the lead guitar, bent into its long notes.
// How it differs from its neighbours: it is the only theme in three. SAFEHOUSE before it is four on the
// floor at 156; ARCHIVE after it swings in G. Calm, it is a mission played by stealth and so a waltz, but
// one with a kick on every one, rims on the two and three and a bass that rolls: quieter than the rest,
// never without a pulse. Under fire the same bars are a breakbeat in three with the guitar on top.
// The tune opens with the game's motif, stretched into three. Ours; it quotes nobody's music.
public static partial class Music
{
    /// <summary>EMBASSY's theme while you pass for a guest, and under fire.</summary>
    public const string EmbassyCalm = "music_embassy_calm";

    /// <inheritdoc cref="EmbassyCalm"/>
    public const string EmbassyTense = "music_embassy_tense";

    /// <summary>Beats a minute of EMBASSY's theme, and how many beats it is: sixty-four bars of three.</summary>
    public const float EmbassyTempo = 174f;

    /// <inheritdoc cref="EmbassyTempo"/>
    public const int EmbassyBeats = 192;

    // Each pair of bars' chord: the bass's root and whether the third is minor.
    private static readonly (int Root, bool Minor)[] EmbassyBars =
    [
        (38, true), (33, false), (34, false), (34, false), (31, true), (31, true), (33, false), (33, false),
        (38, true), (33, false), (41, false), (41, false), (31, true), (31, true), (33, false), (33, false),
        (38, true), (38, true), (34, false), (34, false), (36, false), (36, false), (41, false), (41, false),
        (31, true), (31, true), (38, true), (38, true), (33, false), (33, false), (38, true), (38, true),
    ];

    // The tune after the motif: the bar (from 0), the beat in it, how many beats, the note.
    private static readonly (int Bar, float Beat, float For, int Note)[] EmbassyTune =
    [
        (4, 0f, 2f, 65), (4, 2f, 1f, 70), (5, 0f, 3f, 74), (6, 0f, 1f, 72), (6, 1f, 1f, 70), (6, 2f, 1f, 69), (7, 0f, 3f, 70),
        (8, 0f, 2f, 67), (8, 2f, 1f, 70), (9, 0f, 3f, 74), (10, 0f, 1f, 72), (10, 1f, 1f, 70), (10, 2f, 1f, 67), (11, 0f, 3f, 69),
        (12, 0f, 3f, 73), (13, 0f, 2f, 76), (13, 2f, 1f, 73), (14, 0f, 1f, 69), (14, 1f, 1f, 73), (14, 2f, 1f, 76), (15, 0f, 3f, 81),
        (20, 0f, 2f, 77), (20, 2f, 1f, 72), (21, 0f, 3f, 69), (22, 0f, 1f, 72), (22, 1f, 1f, 77), (22, 2f, 1f, 81), (23, 0f, 3f, 77),
        (24, 0f, 2f, 79), (24, 2f, 1f, 74), (25, 0f, 3f, 70), (26, 0f, 1f, 74), (26, 1f, 1f, 79), (26, 2f, 1f, 82), (27, 0f, 3f, 79),
        (28, 0f, 3f, 76), (29, 0f, 3f, 73), (30, 0f, 1f, 69), (30, 1f, 1f, 71), (30, 2f, 1f, 73), (31, 0f, 3f, 76),
        (32, 0f, 3f, 74), (33, 0f, 2f, 77), (33, 2f, 1f, 74), (34, 0f, 3f, 69), (35, 0f, 3f, 65),
        (36, 0f, 3f, 70), (37, 0f, 2f, 74), (37, 2f, 1f, 70), (38, 0f, 3f, 65), (39, 0f, 3f, 62),
        (40, 0f, 3f, 67), (41, 0f, 2f, 72), (41, 2f, 1f, 76), (42, 0f, 3f, 79), (43, 0f, 3f, 76),
        (44, 0f, 3f, 77), (45, 0f, 2f, 81), (45, 2f, 1f, 77), (46, 0f, 3f, 72), (47, 0f, 3f, 69),
        (48, 0f, 1f, 67), (48, 1f, 1f, 70), (48, 2f, 1f, 74), (49, 0f, 3f, 79), (50, 0f, 1f, 77), (50, 1f, 1f, 74), (50, 2f, 1f, 70), (51, 0f, 3f, 67),
        (52, 0f, 1f, 65), (52, 1f, 1f, 69), (52, 2f, 1f, 74), (53, 0f, 3f, 77), (54, 0f, 1f, 74), (54, 1f, 1f, 69), (54, 2f, 1f, 65), (55, 0f, 3f, 62),
        (56, 0f, 2f, 64), (56, 2f, 1f, 69), (57, 0f, 3f, 73), (58, 0f, 2f, 76), (58, 2f, 1f, 73), (59, 0f, 3f, 69),
        (60, 0f, 2f, 62), (60, 2f, 1f, 65), (61, 0f, 3f, 69), (62, 0f, 3f, 74), (63, 0f, 2f, 62),
    ];

    /// <summary>EMBASSY's riff over a minor chord, as semitones above the root in the order they are struck.</summary>
    public static IReadOnlyList<int> EmbassyRiff => [0, 0, 0, 3, 7, 0, 0, 12, 7, 3, 0];

    /// <summary>EMBASSY's tune, as notes in the order they are played.</summary>
    public static IReadOnlyList<int> EmbassyMelody => [.. WaltzMotif(0, 0).Concat(EmbassyTune).Select(note => note.Note)];

    /// <inheritdoc cref="EmbassyCalm"/>
    public static short[] RenderEmbassyCalm(int sampleRate = Synth.DefaultSampleRate) => PerformEmbassy(tense: false, sampleRate).Loop;

    /// <inheritdoc cref="EmbassyCalm"/>
    public static short[] RenderEmbassyTense(int sampleRate = Synth.DefaultSampleRate) => PerformEmbassy(tense: true, sampleRate).Loop;

    /// <summary>The motif in three: each of its two phrases over two bars, at the bar it starts on and so many notes higher.</summary>
    private static IEnumerable<(int Bar, float Beat, float For, int Note)> WaltzMotif(int bar, int raise) =>
    [
        (bar, 0f, 2f, 62 + raise), (bar, 2f, 1f, 65 + raise), (bar + 1, 0f, 3f, 69 + raise),
        (bar + 2, 0f, 2f, 67 + raise), (bar + 2, 2f, 1f, 64 + raise), (bar + 3, 0f, 3f, 61 + raise),
    ];

    private static ScoreTake PerformEmbassy(bool tense, int sampleRate)
    {
        Band band = new(EmbassyTempo, EmbassyBeats, sampleRate, seed: 1924);
        for (int bar = 0; bar < EmbassyBars.Length * 2; bar++)
        {
            (int root, bool minor) = EmbassyBars[bar / 2];
            float start = bar * 3f;
            int third = minor ? 3 : 4, low = root > 40 ? root - 12 : root, guitar = root < 36 ? root + 12 : root;
            bool odd = bar % 2 == 1;

            if (tense)
            {
                // The break in three: kick on the one and pushed before the three, snare on the two and after it.
                band.Drums(Drum.Kick, odd ? "X.....x..x.." : "X.....x.....", start, 0.25f);
                band.Drums(Drum.Snare, odd ? "....X.....Xo" : "....X..o..X.", start, 0.25f);
                band.Drums(Drum.Hat, "x.x.x.x.x.x.", start, 0.25f);
                band.Hat(start + 2.5f, 0.8f, open: true);
                if (bar % 8 == 0)
                {
                    band.Crash(start);
                }

                if (bar % 8 == 7)
                {
                    band.Tom(start + 2f, 150f);
                    band.Tom(start + 2.25f, 120f);
                    band.Tom(start + 2.5f, 120f);
                    band.Tom(start + 2.75f, 92f);
                }

                // The riff, and the bass leaning forward under it.
                Stroke[] riff = odd
                    ? [new(0f, 0, 0.5f, 'c'), new(0.5f, 0, 0.4f, 'm'), new(1f, 12, 0.5f, 'n'), new(1.5f, 7, 0.5f, 'n'), new(2f, third, 0.5f, 'n'), new(2.5f, 0, 0.4f, 'm')]
                    : [new(0f, 0, 1f, 'c'), new(1f, 0, 0.4f, 'm'), new(1.5f, 0, 0.4f, 'm'), new(2f, third, 0.5f, 'n'), new(2.5f, 7, 0.5f, 'n')];
                band.Riff(riff, start, guitar);
                int[] growl = odd ? [0, 0, -1, 12, 0, 7] : [0, -1, 0, 0, 12, -1];
                for (int half = 0; half < growl.Length; half++)
                {
                    if (growl[half] >= 0)
                    {
                        band.Bass(low + growl[half], start + half * 0.5f, 0.42f);
                    }
                }
            }
            else
            {
                // The waltz, with a pulse: a kick on the one, rims on the two and three, a cymbal ticking between.
                band.Kick(start, 0.7f);
                band.Rim(start + 1f, 0.5f);
                band.Rim(start + 2f, 0.6f);
                band.Drums(Drum.Hat, "x.xoxox.xoxo", start, 0.25f, 0.5f);
                band.Bass(low, start, 0.9f);

                // Plucked chords on the two and three, as a waltz has them.
                foreach (float at in (float[])[1f, 2f])
                {
                    band.Pick(guitar + 12, start + at, 0.7f, 0.6f);
                    band.Pick(guitar + 12 + third, start + at, 0.7f, 0.5f);
                    band.Pick(guitar + 19, start + at, 0.7f, 0.5f);
                }

                // Under it, what the room does not hear: the bass rolling on in half-beats.
                int[] roll = odd ? [-1, -1, 12, -1, 7, 0] : [-1, -1, -1, 12, 0, 7];
                for (int half = 0; half < roll.Length; half++)
                {
                    if (roll[half] >= 0)
                    {
                        band.Bass(low + roll[half], start + half * 0.5f, 0.4f, 0.55f);
                    }
                }
            }

            // Strings hold each bar's chord, calm or not.
            band.Colour(Pad(root + 12, band.At(start), 2.7f * band.Beat, tense ? 0.06f : 0.1f));
            band.Colour(Pad(root + 12 + third, band.At(start), 2.7f * band.Beat, tense ? 0.04f : 0.08f));
        }

        // The tune: the motif in three at the start and again an octave up from bar 16, then what follows it.
        IEnumerable<(int Bar, float Beat, float For, int Note)> tune = WaltzMotif(0, 0).Concat(WaltzMotif(16, 12)).Concat(EmbassyTune);
        foreach ((int bar, float at, float held, int note) in tune)
        {
            float when = bar * 3f + at;
            if (tense)
            {
                band.Lead(note, when, held * 0.96f, 1f, bend: held >= 3f && bar % 4 == 1 ? 2 : 0);
                band.Colour(SynthLead(note + 12, 1f, band.At(when), held * band.Beat, 0.05f));
            }
            else
            {
                // A vibraphone: a bell with a soft octave over it.
                band.Colour(Bell(note, band.At(when), held * band.Beat, 0.3f));
                band.Colour(Bell(note + 12, band.At(when), held * band.Beat * 0.6f, 0.07f));
            }
        }

        return band.Mix(tense
            ? new BandMix { Level = ScoreTenseLevel }
            : new BandMix { Level = ScoreStealthLevel, RhythmDrive = 1.5f, Rhythm = 0.6f, Drums = 0.5f });
    }
}
