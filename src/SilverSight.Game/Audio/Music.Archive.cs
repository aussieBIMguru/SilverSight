using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// ARCHIVE's own theme (R21): your own office at night. Sixteen bars at 76, built on a clock. A
// pendulum ticks high and low on the beat, a plucked bass sounds once a bar and waits, a low pad sits
// on A minor and leans on the flat sixth, and the game's motif is picked out on something like a
// musical box left on a desk. When they are looking for you the same bars are wound tighter: the
// pendulum doubles and a ratchet runs up into each fourth bar, the bass walks in quavers, a rim
// keeps time, and the tune moves up an octave with a harder edge. Ours; nothing here quotes anyone's music.
public static partial class Music
{
    /// <summary>ARCHIVE's theme while nobody is looking for you, and when they are.</summary>
    public const string ArchiveCalm = "music_archive_calm";

    /// <inheritdoc cref="ArchiveCalm"/>
    public const string ArchiveTense = "music_archive_tense";

    /// <summary>Beats a minute of ARCHIVE's theme, and how many beats it is: sixteen bars.</summary>
    public const float ArchiveTempo = 76f;

    /// <inheritdoc cref="ArchiveTempo"/>
    public const int ArchiveBeats = 64;

    // Each bar's root: A, with F under it every fourth bar, and one climb to D and E before it comes home.
    private static readonly int[] ArchiveBars = [45, 45, 45, 41, 45, 45, 45, 41, 38, 38, 40, 40, 45, 45, 41, 45];

    /// <inheritdoc cref="ArchiveCalm"/>
    public static short[] RenderArchiveCalm(int sampleRate = Synth.DefaultSampleRate) => RenderArchive(ArchiveCalm, tense: false, sampleRate);

    /// <inheritdoc cref="ArchiveCalm"/>
    public static short[] RenderArchiveTense(int sampleRate = Synth.DefaultSampleRate) => RenderArchive(ArchiveTense, tense: true, sampleRate);

    private static short[] RenderArchive(string name, bool tense, int sampleRate)
    {
        float beat = 60f / ArchiveTempo;
        int length = (int)MathF.Round(ArchiveBeats * beat * sampleRate);
        List<SynthVoice> voices = [];
        float[] box = new float[length], bassString = new float[length];
        uint seed = 2106;

        for (int bar = 0; bar < ArchiveBars.Length; bar++)
        {
            int root = ArchiveBars[bar];
            float start = bar * 4f;

            // The pendulum: tick high, tock low. Twice as fast once they are after you.
            float every = tense ? 0.5f : 1f;
            for (int n = 0; n * every < 4f; n++)
            {
                bool tick = n % 2 == 0;
                voices.Add(new SynthVoice { Wave = Waveform.Square, Frequency = tick ? 2100f : 1500f, Duty = 0.18f, Volume = tick ? 0.06f : 0.045f, Delay = (start + n * every) * beat, Attack = 0.0005f, Decay = 0.02f, Sustain = 0f, Hold = 0f, Release = 0.008f, Lowpass = 4800f });
            }

            if (tense)
            {
                // A rim on two and four, and into every fourth bar a ratchet: something being wound.
                foreach (float at in (float[])[1f, 3f])
                {
                    voices.Add(new SynthVoice { Wave = Waveform.Square, Frequency = 760f, Duty = 0.3f, Volume = 0.15f, Delay = (start + at) * beat, Attack = 0.0005f, Decay = 0.03f, Sustain = 0f, Hold = 0f, Release = 0.01f, Lowpass = 2800f });
                }

                if (bar % 4 == 3)
                {
                    for (int click = 0; click < 12; click++)
                    {
                        voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 3000f + click * 260f, Volume = 0.05f + click * 0.012f, Delay = (start + 2.5f + click * 0.125f) * beat, Attack = 0.0005f, Decay = 0.012f, Sustain = 0f, Hold = 0f, Release = 0.005f, Lowpass = 6000f });
                    }
                }
            }

            // The bass: one plucked note and a long wait; in quavers, root and fifth, when it is tense.
            (float At, int Step)[] line = tense
                ? [(0f, 0), (0.5f, 0), (1f, 7), (1.5f, 0), (2f, 0), (2.5f, 3), (3f, 7), (3.5f, 5)]
                : bar % 2 == 0 ? [(0f, 0), (2.5f, 7)] : [(0f, 0)];
            foreach ((float at, int step) in line)
            {
                float when = (start + at) * beat;
                AddString(bassString, sampleRate, root - 12 + step, when, 0.8f * beat, 0.35f, tense ? 0.8f : 0.9f, ref seed);
                voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(root - 12 + step), Volume = tense ? 0.34f : 0.4f, Delay = when, Attack = 0.006f, Decay = 0.2f, Sustain = 0.25f, Hold = 0.2f * beat, Release = 0.12f });
            }

            // The pad: root and fifth an octave up, and in every other bar the flat sixth against them.
            voices.Add(Pad(root + 12, start * beat, 3.9f * beat, 0.07f));
            voices.Add(Pad(root + 19, start * beat, 3.9f * beat, 0.045f));
            if (bar % 2 == 1)
            {
                voices.Add(Pad(root + 20, (start + 2f) * beat, 1.9f * beat, 0.03f));
            }
        }

        // The tune: the motif from the third bar and again from the eleventh, on a musical box: a bright
        // pluck with a bell an octave above it.
        foreach (int from in (int[])[2, 10])
        {
            foreach ((int Note, float At, float For) played in Motif)
            {
                float when = (from * 4f + played.At * 2f) * beat, seconds = played.For * 2f * beat;
                int pitch = played.Note + (tense ? 24 : 12);
                AddString(box, sampleRate, pitch, when, 0.5f, 0.75f, 1f, ref seed);
                voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(pitch + 12), Volume = 0.07f, Delay = when, Attack = 0.002f, Decay = 0.5f, Sustain = 0f, Hold = 0f, Release = 0.2f });
                if (tense)
                {
                    voices.Add(SynthLead(pitch - 12, 1f, when, MathF.Min(seconds, 0.6f * beat), 0.08f));
                }
            }
        }

        Amplify(bassString, 2.2f, sampleRate);
        Amplify(box, tense ? 2.6f : 2f, sampleRate);

        short[] synth = ToLoop(Synth.Render(new SfxPreset(name, voices) { Volume = 0.55f }, sampleRate), ArchiveBeats * beat, sampleRate);
        short[] loop = new short[length];
        for (int i = 0; i < length; i++)
        {
            float mixed = synth[i] / 32768f * (tense ? 1f : 0.85f) + bassString[i] * 0.3f + box[i] * 0.22f;
            loop[i] = (short)(MathF.Tanh(mixed * 1.1f) * 30000f);
        }

        return loop;
    }
}