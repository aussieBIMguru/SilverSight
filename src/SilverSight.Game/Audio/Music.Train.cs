using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// TRAIN's own theme (Gavin, 23 Dec 2026: "mid paced, DnB, somewhat upbeat, increases when you're under
// fire/in gun fights vs stealthing around the train"). Thirty-two bars at a steady 140: a two-step beat
// with the rails' own double click in it, a rolling bass that never stops, bright electric-piano chords
// that lift where the other themes brood (D minor, F, C, G minor), and the game's motif on a plucked line.
// Under fire the same bars fill out: ghost snares and fast cymbals, the bass growling, guitar chugging
// with the wheels, brass on the turns, and the tune an octave up. Ours; nothing here quotes anyone's music.
public static partial class Music
{
    /// <summary>TRAIN's theme while you move through it unseen, and under fire.</summary>
    public const string TrainCalm = "music_train_calm";

    /// <inheritdoc cref="TrainCalm"/>
    public const string TrainTense = "music_train_tense";

    /// <summary>Beats a minute of TRAIN's theme, and how many beats it is: thirty-two bars.</summary>
    public const float TrainTempo = 140f;

    /// <inheritdoc cref="TrainTempo"/>
    public const int TrainBeats = 128;

    // Each pair of bars' chord: the bass's root and whether the third is minor. It lifts to the major twice.
    private static readonly (int Root, bool Minor)[] TrainBars =
    [
        (38, true), (41, false), (36, false), (43, true),
        (38, true), (41, false), (46, false), (45, false),
        (38, true), (41, false), (36, false), (43, true),
        (46, false), (48, false), (45, false), (38, true),
    ];

    // What follows the motif in the tune: the bar of sixteen (from 0), the beat in it, how long, the note.
    private static readonly (int Bar, float Beat, float For, int Note)[] TrainAnswer =
    [
        (6, 0f, 1f, 77), (6, 1f, 1f, 74), (6, 2f, 2f, 70),
        (7, 0f, 1.5f, 76), (7, 1.5f, 0.5f, 73), (7, 2f, 2f, 69),
        (12, 0f, 1f, 74), (12, 1f, 1f, 77), (12, 2f, 2f, 82),
        (13, 0f, 1f, 79), (13, 1f, 1f, 76), (13, 2f, 2f, 84),
        (14, 0f, 1f, 81), (14, 1f, 1f, 79), (14, 2f, 1f, 76), (14, 3f, 1f, 73),
        (15, 0f, 3f, 74),
    ];

    /// <inheritdoc cref="TrainCalm"/>
    public static short[] RenderTrainCalm(int sampleRate = Synth.DefaultSampleRate) => RenderTrain(TrainCalm, tense: false, sampleRate).Loop;

    /// <inheritdoc cref="TrainCalm"/>
    public static short[] RenderTrainTense(int sampleRate = Synth.DefaultSampleRate) => RenderTrain(TrainTense, tense: true, sampleRate).Loop;

    /// <summary>The bass's roll over two bars, as semitones above the root in the order they are played: what tells this theme from the others.</summary>
    public static IReadOnlyList<int> TrainRiff => [0, 0, 12, 0, 7, 0, 12, 7, 5, 0, 0, 12, 7, 0, 12, 7, 0, 5, 7];

    /// <summary>TRAIN's tune, as notes in the order they are played: the motif, and its answer.</summary>
    public static IReadOnlyList<int> TrainMelody => AfterMotif(TrainAnswer.Select(note => note.Note));

    private static ScoreTake RenderTrain(string name, bool tense, int sampleRate)
    {
        float beat = 60f / TrainTempo;
        int length = (int)MathF.Round(TrainBeats * beat * sampleRate);
        List<SynthVoice> voices = [];
        float[] guitar = new float[length], lead = new float[length];
        uint seed = 2024;

        for (int bar = 0; bar < TrainBars.Length * 2; bar++)
        {
            (int root, bool minor) = TrainBars[bar / 2];
            float start = bar * 4f;
            int third = minor ? 3 : 4;
            bool odd = bar % 2 == 1;

            // The two-step: kick on one and pushed late, snare on two and four. It is there even when
            // calm, lighter; under fire it gets ghost strokes and a second late kick.
            foreach (float at in tense ? (odd ? (float[])[0f, 1.5f, 2.5f] : [0f, 2.5f, 3.5f]) : [0f, 2.5f])
            {
                voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = 122f, Sweep = 0.36f, Volume = tense ? 0.95f : 0.7f, Delay = (start + at) * beat, Attack = 0.001f, Decay = 0.13f, Sustain = 0f, Hold = 0f, Release = 0.05f });
            }

            (float At, float Loud)[] snares = tense
                ? (odd ? [(1f, 0.44f), (2.25f, 0.12f), (3f, 0.44f), (3.75f, 0.14f)] : [(1f, 0.44f), (1.75f, 0.12f), (3f, 0.44f)])
                : [(1f, 0.22f), (3f, 0.26f)];
            foreach ((float at, float loud) in snares)
            {
                float when = (start + at) * beat;
                voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 5200f, Volume = loud, Delay = when, Attack = 0.001f, Decay = 0.1f, Sustain = 0f, Hold = 0f, Release = 0.05f, Lowpass = 3600f });
                voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = 200f, Sweep = 0.7f, Volume = loud * 0.85f, Delay = when, Attack = 0.001f, Decay = 0.07f, Sustain = 0f, Hold = 0f, Release = 0.03f });
            }

            for (float at = 0f; at < 4f; at += tense ? 0.25f : 0.5f)
            {
                voices.Add(Brush((start + at) * beat, at % 1f == 0.5f ? 0.045f : 0.028f));
            }

            // The rails: two clicks close together, twice a bar, as a wheel crosses a joint.
            foreach (float at in (float[])[0.75f, 2.75f])
            {
                foreach (float gap in (float[])[0f, 0.17f])
                {
                    voices.Add(new SynthVoice { Wave = Waveform.Square, Frequency = 640f, Duty = 0.3f, Volume = 0.11f, Delay = (start + at + gap) * beat, Attack = 0.0005f, Decay = 0.02f, Sustain = 0f, Hold = 0f, Release = 0.008f, Lowpass = 2400f });
                }
            }

            // The bass rolls: a pattern of quarter-beats that leans on the off-beats and never rests for long.
            int low = root > 41 ? root - 12 : root;
            int[] roll = odd ? [0, -1, 0, 12, -1, 7, 0, -1, 12, -1, 7, 0, -1, 5, 7, -1] : [0, -1, -1, 0, 12, -1, 0, 7, -1, 0, -1, 12, 7, -1, 5, -1];
            for (int quarter = 0; quarter < roll.Length; quarter++)
            {
                if (roll[quarter] < 0)
                {
                    continue;
                }

                float at = (start + quarter * 0.25f) * beat;
                voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(low + roll[quarter]), Volume = 0.5f, Delay = at, Attack = 0.004f, Decay = 0.09f, Sustain = 0.5f, Hold = 0.12f * beat, Release = 0.05f });
                voices.Add(new SynthVoice
                {
                    Wave = Waveform.Saw, Frequency = Hertz(low + roll[quarter]) * (tense ? 1.006f : 1f), Volume = tense ? 0.42f : 0.22f, Delay = at, Attack = 0.004f, Decay = 0.08f,
                    Sustain = 0.5f, Hold = 0.12f * beat, Release = 0.05f, Lowpass = tense ? 620f : 420f,
                });
            }

            // Electric piano: the chord struck on the push before the bar and again in the middle, bright and short.
            foreach (float at in (float[])[0f, 1.5f, 2.5f])
            {
                foreach (int step in (int[])[24, 24 + third, 31, 34])
                {
                    voices.Add(Bell(root + step, (start + at) * beat, 0.6f * beat, tense ? 0.07f : 0.09f));
                }
            }

            if (tense)
            {
                // Guitar chugging with the wheels, an open chord on one; brass on the last bar of each four.
                for (int half = 0; half < 8; half++)
                {
                    float at = (start + half * 0.5f) * beat;
                    bool open = half == 0 || (odd && half == 5);
                    AddString(guitar, sampleRate, root, at, (open ? 1.2f : 0.4f) * beat, 0.5f, open ? 1.3f : 0.07f, ref seed);
                    AddString(guitar, sampleRate, root + 7, at + 0.004f, (open ? 1.2f : 0.4f) * beat, 0.4f, open ? 1.3f : 0.06f, ref seed);
                }

                if (bar % 4 == 3)
                {
                    foreach (float at in (float[])[2f, 3f, 3.5f])
                    {
                        voices.Add(Horn(root + 24, (start + at) * beat, 0.35f * beat, 0.2f));
                        voices.Add(Horn(root + 31, (start + at) * beat, 0.35f * beat, 0.17f));
                    }
                }
            }

            voices.Add(Pad(root + 12, start * beat, 3.6f * beat, 0.07f));
        }

        // The tune, at half its written speed: the motif over bars 8 to 11 and 24 onwards, then its answer.
        IEnumerable<(float At, float For, int Note)> tune = Motif.Select(note => ((4f * 4f + note.At) * 2f, note.For * 2f, note.Note + 12))
            .Concat(TrainAnswer.Select(note => ((note.Bar * 4f + note.Beat) * 2f, note.For * 2f, note.Note)));
        foreach ((float at, float held, int note) in tune)
        {
            float when = at * beat, seconds = held * beat;
            AddString(lead, sampleRate, tense ? note : note - 12, when, seconds, 0.65f, tense ? 1.5f : 0.9f, ref seed);
            voices.Add(SynthLead(tense ? note : note - 12, 1f, when, MathF.Min(seconds, tense ? seconds : 0.5f * beat), tense ? 0.12f : 0.08f));
        }

        Amplify(guitar, RhythmDriveTense, sampleRate);
        Amplify(lead, tense ? 6f : 1.8f, sampleRate);

        short[] synth = ToLoop(Synth.Render(new SfxPreset(name, voices) { Volume = 0.55f }, sampleRate), TrainBeats * beat, sampleRate);
        float[] mixed = new float[length];
        for (int i = 0; i < length; i++)
        {
            mixed[i] = synth[i] / 32768f * (tense ? 1f : 0.9f) + guitar[i] * 0.26f + lead[i] * (tense ? 0.28f : 0.32f);
        }

        // Brought to the score's levels (R35): a mission played by stealth, so quiet until the shooting starts.
        return new ScoreTake(Master(mixed, tense ? ScoreTenseLevel : ScoreStealthLevel), DrumBeatShare(voices, beat, TrainBeats));
    }
}
