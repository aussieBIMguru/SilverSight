using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// PRISON's own theme. STORY.md asks for "just the beat, no melody", and Gavin found the themes growing
// alike (24 Dec 2026). So, how it differs from every other:
//   - It is in five: bars of five beats, counted three and two. Nothing else in the game is.
//   - It has no chords, no guitar, no horn and no tune. Calm, it is a building's noises in time: a
//     piston's thump on the one and the four, a relay ticking the half-beats, a knock on a pipe, a hum
//     on one low F, and every fourth bar a door slammed a long way off.
//   - The game's motif is there as a rhythm only: its six notes tapped on a pipe, high or low as the
//     tune rises or falls, with no pitch to hum.
//   - Hunted, the same bars at the same pace are an engine: a kick on every beat, struck metal, a snare
//     on the two and the four, a saw bass that rocks between F and the G flat a semitone over it, a
//     klaxon rising across every other bar, and the motif hammered out on an anvil, now with its notes.
// Sixteen bars at a hundred and fifty-two beats a minute. Ours; it quotes nobody's music.
public static partial class Music
{
    /// <summary>PRISON's theme while nobody is after you, and when they are.</summary>
    public const string PrisonCalm = "music_prison_calm";

    /// <inheritdoc cref="PrisonCalm"/>
    public const string PrisonTense = "music_prison_tense";

    /// <summary>Beats a minute of PRISON's theme, and how many beats it is: sixteen bars of five.</summary>
    public const float PrisonTempo = 152f;

    /// <inheritdoc cref="PrisonTempo"/>
    public const int PrisonBeats = 80;

    // The one low note everything sits on: the F below the bass's bottom string.
    private const int PrisonDrone = 29;

    /// <inheritdoc cref="PrisonCalm"/>
    public static short[] RenderPrisonCalm(int sampleRate = Synth.DefaultSampleRate) => RenderPrison(PrisonCalm, tense: false, sampleRate);

    /// <inheritdoc cref="PrisonCalm"/>
    public static short[] RenderPrisonTense(int sampleRate = Synth.DefaultSampleRate) => RenderPrison(PrisonTense, tense: true, sampleRate);

    private static short[] RenderPrison(string name, bool tense, int sampleRate)
    {
        float beat = 60f / PrisonTempo;
        List<SynthVoice> voices = [];

        // Something struck: two square waves that are not in tune with each other, cut short.
        void Struck(float at, float low, float high, float volume, float rings)
        {
            voices.Add(new SynthVoice { Wave = Waveform.Square, Frequency = low, Duty = 0.3f, Volume = volume, Delay = at, Attack = 0.0005f, Decay = rings, Sustain = 0f, Hold = 0f, Release = rings * 0.6f, Lowpass = 3400f });
            voices.Add(new SynthVoice { Wave = Waveform.Square, Frequency = high, Duty = 0.4f, Volume = volume * 0.6f, Delay = at, Attack = 0.0005f, Decay = rings * 1.4f, Sustain = 0f, Hold = 0f, Release = rings, Lowpass = 4600f });
        }

        for (int bar = 0; bar < PrisonBeats / 5; bar++)
        {
            float start = bar * 5f;

            // The hum: one low F under everything, and with the alarm up a second a hair off it, growling.
            foreach (float detune in tense ? (float[])[0.994f, 1.006f] : [1f])
            {
                voices.Add(new SynthVoice
                {
                    Wave = tense ? Waveform.Saw : Waveform.Sine, Frequency = Hertz(PrisonDrone + 12) * detune, Volume = tense ? 0.16f : 0.2f, Delay = start * beat,
                    Attack = 0.05f, Decay = 0.2f, Sustain = 0.85f, Hold = 4.6f * beat, Release = 0.1f, Lowpass = tense ? 330f : 0f,
                });
            }

            // The piston: three and two. Hunted, a kick on every beat with those two the heavier.
            for (int n = 0; n < 5; n++)
            {
                bool strong = n is 0 or 3;
                if (!tense && !strong)
                {
                    continue;
                }

                voices.Add(new SynthVoice
                {
                    Wave = Waveform.Sine, Frequency = strong ? 96f : 118f, Sweep = 0.45f, Volume = strong ? (tense ? 0.9f : 0.6f) : 0.55f, Delay = (start + n) * beat,
                    Attack = 0.001f, Decay = 0.14f, Sustain = 0f, Hold = 0f, Release = 0.06f,
                });
            }

            // The relay: every half-beat, louder where the bar turns over.
            for (int half = 0; half < 10; half++)
            {
                voices.Add(new SynthVoice
                {
                    Wave = Waveform.Noise, Frequency = 6400f, Volume = half is 0 or 6 ? 0.05f : 0.026f, Delay = (start + half * 0.5f) * beat, Attack = 0.0005f, Decay = 0.012f,
                    Sustain = 0f, Hold = 0f, Release = 0.01f, Lowpass = 7000f,
                });
            }

            // A knock on a pipe after the two and on the five; the knocks swap round every other bar.
            foreach (float at in bar % 2 == 0 ? (float[])[1.5f, 4f] : [2.5f, 4.5f])
            {
                Struck((start + at) * beat, 640f, 1012f, tense ? 0.07f : 0.06f, 0.05f);
            }

            // Every fourth bar a door a long way off: a thud with a rattle after it.
            if (bar % 4 == 3)
            {
                voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 700f, Volume = 0.16f, Delay = (start + 3f) * beat, Attack = 0.002f, Decay = 0.3f, Sustain = 0f, Hold = 0f, Release = 0.25f, Lowpass = 520f });
                voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = 150f, Sweep = 0.7f, Volume = 0.14f, Delay = (start + 3f) * beat, Attack = 0.002f, Decay = 0.25f, Sustain = 0f, Hold = 0f, Release = 0.2f });
            }

            if (!tense)
            {
                continue;
            }

            // The snare, on the two and the four of each bar: a crack with a drum's note under it.
            foreach (float at in (float[])[1f, 3.5f])
            {
                voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 5200f, Volume = 0.36f, Delay = (start + at) * beat, Attack = 0.001f, Decay = 0.1f, Sustain = 0f, Hold = 0f, Release = 0.05f, Lowpass = 3600f });
                voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = 190f, Sweep = 0.7f, Volume = 0.3f, Delay = (start + at) * beat, Attack = 0.001f, Decay = 0.07f, Sustain = 0f, Hold = 0f, Release = 0.03f });
            }

            // The bass: F and the G flat over it, rocking across the bar, with a square an octave up to be heard.
            (float At, int Note)[] riff = [(0f, 0), (0.5f, 0), (1.5f, 1), (2f, 0), (3f, 0), (3.5f, 3), (4.5f, 1)];
            foreach ((float at, int step) in riff)
            {
                float when = (start + at) * beat;
                voices.Add(new SynthVoice { Wave = Waveform.Saw, Frequency = Hertz(PrisonDrone + 12 + step), Volume = 0.42f, Delay = when, Attack = 0.004f, Decay = 0.09f, Sustain = 0.55f, Hold = 0.22f * beat, Release = 0.05f, Lowpass = 560f });
                voices.Add(new SynthVoice { Wave = Waveform.Square, Frequency = Hertz(PrisonDrone + 24 + step), Volume = 0.16f, Delay = when, Attack = 0.004f, Decay = 0.08f, Sustain = 0.5f, Hold = 0.18f * beat, Release = 0.05f, Lowpass = 900f });
            }

            // Struck metal off the beat.
            foreach (float at in (float[])[2.25f, 4.75f])
            {
                Struck((start + at) * beat, 1130f, 1687f, 0.09f, 0.06f);
            }

            // The klaxon, every other bar: one note climbing a minor third across the bar.
            if (bar % 2 == 1)
            {
                voices.Add(new SynthVoice
                {
                    Wave = Waveform.Saw, Frequency = Hertz(65), Sweep = 1.19f, Volume = 0.07f, Delay = start * beat, Attack = 0.3f, Decay = 0.2f, Sustain = 0.9f,
                    Hold = 3.6f * beat, Release = 0.3f, Lowpass = 1500f,
                });
            }
        }

        // The motif, over the seventh and eighth bars and the fifteenth and sixteenth. Calm, a tap on a
        // pipe for each of its notes, the higher pipe when the tune has gone up. Hunted, an anvil with
        // the notes themselves, up a minor third into F, and a second a fifth under it.
        foreach (int from in (int[])[6, 14])
        {
            int before = Motif[0].Note;
            foreach ((int note, float at, float length) in Motif)
            {
                float when = (from * 5f + at) * beat;
                if (tense)
                {
                    foreach ((int pitch, float volume) in ((int, float)[])[(note + 15, 0.13f), (note + 8, 0.07f)])
                    {
                        voices.Add(new SynthVoice
                        {
                            Wave = Waveform.Square, Frequency = Hertz(pitch), Duty = 0.3f, Volume = volume, Delay = when, Attack = 0.001f, Decay = 0.12f, Sustain = 0.35f,
                            Hold = MathF.Max(0.02f, length * beat - 0.2f), Release = 0.12f, Lowpass = 2600f,
                        });
                    }
                }
                else
                {
                    bool up = note >= before;
                    Struck(when, up ? 880f : 587f, up ? 1390f : 930f, 0.1f, 0.07f + 0.03f * length);
                }

                before = note;
            }
        }

        short[] synth = ToLoop(Synth.Render(new SfxPreset(name, voices) { Volume = 0.6f }, sampleRate), PrisonBeats * beat, sampleRate);
        for (int i = 0; i < synth.Length; i++)
        {
            synth[i] = (short)(MathF.Tanh(synth[i] / 32768f * (tense ? 1.3f : 1.1f)) * 30000f);
        }

        return synth;
    }
}
