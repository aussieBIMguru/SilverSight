using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// COUNTDOWN's own theme: Varrick's version of the tune (STORY: "bent out of tune, with sirens"). How it
// differs from every other (Gavin, 24 Dec 2026: "be careful with further tracks not to just use exact
// riff/feel as before levels"):
//   - It is in seven: seven crotchets to the bar, counted four and three, so every bar comes up a beat
//     short and the next one starts before you are ready. TOWER is in five; nothing else is in seven.
//   - It is in C sharp minor, a semitone under the game's own D, and never settles: the bass goes down by
//     semitones under the same held notes.
//   - A clock ticks on every quaver from the first bar to the last and is never left out, with a lower
//     tock where the four ends and the three begins.
//   - The game's motif is played on two reeds a quarter-tone apart, so that it beats against itself: the
//     tune everybody knows, out of tune.
//   - A siren: two saws that wail up and down under everything, slowly while nobody has seen you, twice
//     as fast and louder once they have.
//   - Hunted, a hammered bass on every quaver, a drum on one and five, a crack on four and seven, and
//     the motif an octave up.
// Sixteen bars at a hundred and thirty-two. Ours; it quotes nobody's music.
public static partial class Music
{
    /// <summary>COUNTDOWN's theme while nobody is looking for you, and when they are.</summary>
    public const string CountdownCalm = "music_countdown_calm";

    /// <inheritdoc cref="CountdownCalm"/>
    public const string CountdownTense = "music_countdown_tense";

    /// <summary>Beats a minute of COUNTDOWN's theme, and how many beats it is: sixteen bars of seven.</summary>
    public const float CountdownTempo = 132f;

    /// <inheritdoc cref="CountdownTempo"/>
    public const int CountdownBeats = 112;

    /// <summary>How far apart the two reeds that play the motif are tuned: a quarter-tone, as a ratio.</summary>
    public const float CountdownBend = 1.029f;

    // Each bar's bass note: C sharp, then down by semitones to A, and back up the same way; twice, the second time ending on G sharp.
    private static readonly int[] CountdownBars = [37, 37, 36, 36, 35, 35, 34, 33, 37, 37, 36, 36, 35, 34, 33, 32];

    /// <inheritdoc cref="CountdownCalm"/>
    public static short[] RenderCountdownCalm(int sampleRate = Synth.DefaultSampleRate) => RenderCountdown(CountdownCalm, tense: false, sampleRate);

    /// <inheritdoc cref="CountdownCalm"/>
    public static short[] RenderCountdownTense(int sampleRate = Synth.DefaultSampleRate) => RenderCountdown(CountdownTense, tense: true, sampleRate);

    private static short[] RenderCountdown(string name, bool tense, int sampleRate)
    {
        float beat = 60f / CountdownTempo;
        List<SynthVoice> voices = [];

        // A reed: a narrow pulse, and another a quarter-tone over it.
        void Reeds(int note, float atBeats, float beats, float volume)
        {
            float when = atBeats * beat, seconds = MathF.Max(0.08f, beats * beat - 0.03f);
            foreach (float bend in (float[])[1f, CountdownBend])
            {
                voices.Add(new SynthVoice { Wave = Waveform.Square, Frequency = Hertz(note) * bend, Duty = 0.22f, Volume = volume, Delay = when, Attack = 0.02f, Decay = 0.08f, Sustain = 0.8f, Hold = seconds, Release = 0.12f, Lowpass = tense ? 2800f : 1900f });
            }
        }

        for (int bar = 0; bar < CountdownBars.Length; bar++)
        {
            int root = CountdownBars[bar];
            float start = bar * 7f;

            // The clock: every quaver, and a tock on the fifth beat, where the three begins.
            for (int n = 0; n < 14; n++)
            {
                bool tock = n is 0 or 8;
                voices.Add(new SynthVoice { Wave = Waveform.Square, Frequency = tock ? 1250f : 2350f, Duty = 0.5f, Volume = tock ? 0.035f : 0.02f, Delay = (start + n * 0.5f) * beat, Attack = 0.0005f, Decay = 0.012f, Sustain = 0f, Hold = 0f, Release = 0.01f, Lowpass = 5200f });
            }

            // The siren: two saws a little apart, wailing. It never stops; hunted, it is faster and nearer.
            foreach (float apart in (float[])[1f, 1.012f])
            {
                voices.Add(new SynthVoice
                {
                    Wave = Waveform.Saw, Frequency = Hertz(61) * apart, Volume = tense ? 0.05f : 0.028f, Delay = start * beat, Attack = 0.05f, Decay = 0.1f, Sustain = 0.9f,
                    Hold = 6.8f * beat, Release = 0.08f, Lowpass = tense ? 1500f : 900f, VibratoRate = tense ? 0.9f : 0.45f, VibratoDepth = 0.11f,
                });
            }

            // Two notes held over the moving bass: the fifth of where it began, and the note over it. They do not move, so the harmony sours as the bass goes down.
            voices.Add(Pad(56, start * beat, 6.6f * beat, tense ? 0.05f : 0.08f));
            voices.Add(Pad(57, start * beat, 6.6f * beat, tense ? 0.03f : 0.045f));

            // The bass. Calm: on one, and on five. Hunted: every quaver, hammered, the octave on the last of the four and of the three.
            if (tense)
            {
                for (int n = 0; n < 14; n++)
                {
                    int note = n is 7 or 13 ? root + 12 : root;
                    voices.Add(new SynthVoice { Wave = Waveform.Saw, Frequency = Hertz(note), Volume = n % 2 == 0 ? 0.42f : 0.3f, Delay = (start + n * 0.5f) * beat, Attack = 0.003f, Decay = 0.07f, Sustain = 0.4f, Hold = 0.05f, Release = 0.05f, Lowpass = 620f });
                }

                // A drum on one and five; a crack on four and seven.
                foreach (float at in (float[])[0f, 4f])
                {
                    voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = 96f, Sweep = 0.5f, Volume = 0.7f, Delay = (start + at) * beat, Attack = 0.001f, Decay = 0.14f, Sustain = 0f, Hold = 0f, Release = 0.06f });
                }

                foreach (float at in (float[])[3f, 6f])
                {
                    voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 4800f, Volume = 0.3f, Delay = (start + at) * beat, Attack = 0.001f, Decay = 0.09f, Sustain = 0f, Hold = 0f, Release = 0.04f, Lowpass = 3400f });
                }
            }
            else
            {
                foreach ((float at, float beats) in ((float, float)[])[(0f, 3.6f), (4f, 2.6f)])
                {
                    voices.Add(new SynthVoice { Wave = Waveform.Triangle, Frequency = Hertz(root), Volume = 0.34f, Delay = (start + at) * beat, Attack = 0.01f, Decay = 0.3f, Sustain = 0.5f, Hold = beats * beat, Release = 0.2f, Lowpass = 500f });
                }
            }
        }

        // The tune: the game's motif on the two reeds, over the fifth and sixth bars and again over the
        // thirteenth and fourteenth, its eight beats pressed into seven and a half so that it is always
        // a little ahead of the bar; a semitone down, in C sharp minor.
        foreach (int from in (int[])[4, 12])
        {
            foreach ((int Note, float At, float For) played in Motif)
            {
                Reeds(played.Note - 1 + (tense ? 12 : 0), from * 7f + played.At * 0.9375f, played.For * 0.9375f, tense ? 0.075f : 0.06f);
            }
        }

        // And its answer, which is only the first three notes again, lower, and left there.
        foreach (int from in (int[])[8, 15])
        {
            int count = 0;
            foreach ((int Note, float At, float For) played in Motif)
            {
                if (count++ < 3)
                {
                    Reeds(played.Note - 13, from * 7f + played.At * 0.9375f, played.For * 0.9375f, 0.05f);
                }
            }
        }

        short[] synth = ToLoop(Synth.Render(new SfxPreset(name, voices) { Volume = 0.6f }, sampleRate), CountdownBeats * beat, sampleRate);
        for (int i = 0; i < synth.Length; i++)
        {
            synth[i] = (short)(MathF.Tanh(synth[i] / 32768f * (tense ? 1.3f : 1.1f)) * 30000f);
        }

        return synth;
    }
}
