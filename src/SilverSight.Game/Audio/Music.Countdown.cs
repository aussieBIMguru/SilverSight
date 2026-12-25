using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// COUNTDOWN's own theme: Varrick's version of the tune (STORY: "bent out of tune, with sirens"). Written
// again for the band (Gavin, 25 Dec 2026: the later themes were thin and quiet; "driving beat and riffs,
// elec/heavy guitar"; the last two missions the biggest). It had been a clock and two reeds in seven.
//   Riff:  a chord and three chugs on the low E flat, then the fifth, the flat fifth and the fourth
//          picked off the beat with a chug between each: a line that slides down by semitones and never
//          settles. The answering bar ends on the chord a semitone over home, and every fourth bar is
//          three chords climbing back to it. Twenty strokes in four bars.
//   Key:   E flat minor: the game's own key pushed up a semitone.
//   Pace:  184 in four, the fastest in the game, the kick on every quaver the snare is not on.
//   Lead:  two lead guitars a fifth of a semitone apart, so the tune everybody knows beats against
//          itself; calm, two reeds do the same. A siren wails under all of it and a clock ticks every
//          quaver from the first bar to the last.
// How it differs from its neighbours: LAIR before it is the slowest and heaviest, in seven; PLATFORM,
// which the campaign began with, is a broken two-step in D minor at 160. This is the fastest, the only
// one in E flat minor, the only one with its lead out of tune on purpose, and with LAIR the loudest.
// The game's motif is stated three times, moved up the semitone: it is the finale. Ours; it quotes nobody.
public static partial class Music
{
    /// <summary>COUNTDOWN's theme while the clock runs, and when they have found you as well.</summary>
    public const string CountdownCalm = "music_countdown_calm";

    /// <inheritdoc cref="CountdownCalm"/>
    public const string CountdownTense = "music_countdown_tense";

    /// <summary>Beats a minute of COUNTDOWN's theme, and how many beats it is: thirty-two bars.</summary>
    public const float CountdownTempo = 184f;

    /// <inheritdoc cref="CountdownTempo"/>
    public const int CountdownBeats = 128;

    /// <summary>How far under its twin the second lead is tuned, as a ratio: a fifth of a semitone.</summary>
    public const float CountdownBentTuning = 0.9885f;

    /// <summary>The low E flat the riff runs on.</summary>
    private const int CountdownRoot = 39;

    private static readonly Stroke[] CountdownFirst =
    [
        new(0f, 0, 0.5f, 'c'), new(0.5f, 0, 0.2f, 'm'), new(0.75f, 0, 0.2f, 'm'), new(1f, 0, 0.3f, 'm'), new(1.5f, 7, 0.5f, 'n'), new(2f, 0, 0.3f, 'm'),
        new(2.5f, 6, 0.5f, 'n'), new(3f, 0, 0.3f, 'm'), new(3.5f, 5, 0.5f, 'n'),
    ];

    private static readonly Stroke[] CountdownSecond =
    [
        new(0f, 0, 0.5f, 'c'), new(0.5f, 0, 0.2f, 'm'), new(0.75f, 0, 0.2f, 'm'), new(1f, 0, 0.3f, 'm'), new(1.5f, 7, 0.5f, 'n'), new(2f, 0, 0.3f, 'm'),
        new(2.5f, 6, 0.5f, 'n'), new(3f, 1, 0.95f, 'c'),
    ];

    private static readonly Stroke[] CountdownClimb = [new(0f, -4, 1.4f, 'c'), new(1.5f, -2, 1.4f, 'c'), new(3f, 0, 0.95f, 'c')];

    // The fourth bar when the motif is over it: B flat, where the motif's last note belongs.
    private static readonly Stroke[] CountdownTurn = [new(0f, -5, 1.4f, 'c'), new(1.5f, -5, 1.4f, 'c'), new(3f, -5, 0.95f, 'c')];

    /// <summary>COUNTDOWN's riff, as semitones above E flat in the order they are struck.</summary>
    public static IReadOnlyList<int> CountdownRiff => [.. CountdownFirst.Concat(CountdownSecond).Concat(CountdownClimb).Select(stroke => stroke.Step)];

    // The motif up a semitone and an octave, drawn out over four bars: the beat from the round's start, how long, the note.
    private static readonly (float At, float For, int Note)[] CountdownMotif = [(0f, 3f, 75), (3f, 1f, 78), (4f, 4f, 82), (8f, 3f, 80), (11f, 1f, 77), (12f, 4f, 74)];

    // The rest of the tune: the bar, the beat, how long, the note.
    private static readonly (int Bar, float At, float For, int Note)[] CountdownTune =
    [
        (8, 0f, 2f, 82), (8, 2f, 1f, 80), (8, 3f, 1f, 78), (9, 0f, 1.5f, 80), (9, 1.5f, 0.5f, 78), (9, 2f, 1f, 75), (9, 3f, 1f, 76),
        (10, 0f, 1f, 82), (10, 1f, 1f, 85), (10, 2f, 2f, 87), (11, 0f, 1.5f, 90), (11, 1.5f, 1.5f, 89), (11, 3f, 1f, 87),
        (12, 0f, 0.5f, 87), (12, 0.5f, 0.5f, 85), (12, 1f, 0.5f, 82), (12, 1.5f, 0.5f, 80), (12, 2f, 1f, 78), (12, 3f, 1f, 75),
        (13, 0f, 1f, 78), (13, 1f, 1f, 80), (13, 2f, 1f, 82), (13, 3f, 1f, 83),
        (14, 0f, 3f, 82), (14, 3f, 0.5f, 81), (14, 3.5f, 0.5f, 80), (15, 0f, 1.5f, 78), (15, 1.5f, 1.5f, 80), (15, 3f, 1f, 82),
        (24, 0f, 0.5f, 75), (24, 0.5f, 0.5f, 78), (24, 1f, 0.5f, 82), (24, 1.5f, 0.5f, 87), (24, 2f, 2f, 90), (25, 0f, 1f, 89), (25, 1f, 1f, 87), (25, 2f, 1f, 85), (25, 3f, 1f, 88),
        (26, 0f, 0.5f, 87), (26, 0.5f, 0.5f, 90), (26, 1f, 3f, 94), (27, 0f, 1.5f, 90), (27, 1.5f, 1.5f, 92), (27, 3f, 1f, 94),
    ];

    /// <summary>COUNTDOWN's tune, as notes in the order they are played.</summary>
    public static IReadOnlyList<int> CountdownMelody => [.. CountdownMotif.Select(note => note.Note), .. CountdownTune.Select(note => note.Note)];

    /// <inheritdoc cref="CountdownCalm"/>
    public static short[] RenderCountdownCalm(int sampleRate = Synth.DefaultSampleRate) => PerformCountdown(tense: false, sampleRate).Loop;

    /// <inheritdoc cref="CountdownCalm"/>
    public static short[] RenderCountdownTense(int sampleRate = Synth.DefaultSampleRate) => PerformCountdown(tense: true, sampleRate).Loop;

    private static ScoreTake PerformCountdown(bool tense, int sampleRate)
    {
        Band band = new(CountdownTempo, CountdownBeats, sampleRate, seed: 2359);
        for (int bar = 0; bar < 32; bar++)
        {
            float start = bar * 4f;
            int round = bar / 4, place = bar % 4;

            // The rounds the motif is stated in: the second, the sixth and the last.
            bool motif = round is 1 or 5 or 7;
            Stroke[] riff = place == 3 ? (motif ? CountdownTurn : CountdownClimb) : place == 1 ? CountdownSecond : CountdownFirst;

            // The clock: every quaver, never left out, with a lower tock on the three.
            for (int half = 0; half < 8; half++)
            {
                band.Tick(start + half * 0.5f, half == 4 ? 0.08f : 0.05f, half == 4 ? 1500f : 2300f);
            }

            // Kick on every quaver the snare is not on; calm, the kick on one and three and pushed once.
            band.Drums(Drum.Kick, tense ? "X.x...x.X.x...x." : "X.......X.x.....", start, 0.25f, tense ? 1f : 0.85f);
            band.Drums(Drum.Snare, tense && place == 3 ? "....X.......X.xx" : "....X.......X...", start, 0.25f, tense ? 1f : 0.7f);
            band.Drums(Drum.Hat, tense ? "x.x.x.x.x.x.x.x." : "x...x...x...x...", start, 0.25f);
            if (tense)
            {
                band.Hat(start + 3.5f, 0.9f, open: true);
                if (place == 0)
                {
                    band.Crash(start);
                }

                band.Riff(riff, start, CountdownRoot, bassUnder: true);
            }
            else
            {
                // The riff with the palm on the strings.
                foreach (Stroke stroke in riff)
                {
                    band.Chug(CountdownRoot + stroke.Step, start + stroke.At, stroke.How == 'm' ? 0.8f : 1f);
                    band.Bass(CountdownRoot + stroke.Step, start + stroke.At, MathF.Min(stroke.For, 0.45f), stroke.How == 'm' ? 0.7f : 1f);
                }
            }

            // The siren: two saws wailing up and down, once in two bars while it is quiet and once a bar when it is not.
            if (tense || bar % 2 == 0)
            {
                foreach (float apart in (float[])[1f, 1.5f])
                {
                    band.Colour(new SynthVoice
                    {
                        Wave = Waveform.Saw, Frequency = Hertz(63) * apart, Volume = tense ? 0.045f : 0.035f, Delay = band.At(start), Attack = 0.1f, Decay = 0.1f, Sustain = 0.9f,
                        Hold = (tense ? 3.6f : 7.6f) * band.Beat, Release = 0.1f, Lowpass = 2200f, VibratoRate = 1f / ((tense ? 4f : 8f) * band.Beat), VibratoDepth = 0.12f,
                    });
                }
            }

            // Brass on the home note, an octave apart, in the rounds with no tune over them.
            if (tense && round is 0 or 4)
            {
                band.Brass(CountdownRoot + 24, start, 0.9f, 0.14f, octaves: true);
                band.Brass(CountdownRoot + 24, start + 1.5f, 0.45f, 0.14f, octaves: true);
            }

            band.Strings(CountdownRoot + 12, start, 3.8f, tense ? 0.05f : 0.08f);
            band.Strings(CountdownRoot + 19, start, 3.8f, tense ? 0.04f : 0.06f);
        }

        // The motif, bent: the two leads never quite agree. The last time it is an octave up as well.
        foreach (int round in (int[])[1, 5, 7])
        {
            foreach ((float at, float held, int note) in CountdownMotif)
            {
                float when = round * 16f + at;
                if (tense)
                {
                    band.Lead(note, when, held * 0.96f, 1f, bend: held >= 4f ? 2 : 0);
                    band.Lead(note, when, held * 0.96f, 0.8f, detune: CountdownBentTuning);
                    if (round == 7)
                    {
                        band.Lead(note + 12, when, held * 0.96f, 0.6f);
                    }
                }
                else
                {
                    band.Reeds(note - 12, when, held, 0.14f);
                    band.Colour(SynthLead(note - 12, CountdownBentTuning, band.At(when), held * band.Beat, 0.12f));
                }
            }
        }

        if (tense)
        {
            band.LeadTune(CountdownTune, 4f);
            band.LeadTune(CountdownTune, 4f, 0.7f, detune: CountdownBentTuning);
        }
        else
        {
            foreach ((int bar, float at, float held, int note) in CountdownTune)
            {
                band.Reeds(note - 12, bar * 4f + at, held, 0.11f);
            }
        }

        float most = ScoreFinaleBoost;
        return band.Mix(tense
            ? new BandMix { Level = ScoreTenseLevel * most, RhythmDrive = 13f }
            : new BandMix { Level = ScoreCalmLevel * most, RhythmDrive = RhythmDriveCalm, Rhythm = 0.4f });
    }
}
