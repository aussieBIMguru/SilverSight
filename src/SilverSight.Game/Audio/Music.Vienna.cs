using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// VIENNA's own theme (Gavin, 24 Dec 2026: "Vienna tense stealth"). Sixteen bars at 92: a heartbeat for a
// kick, a clock for a hat, a bass that walks two notes and stops to listen, a low pad that never
// resolves (D minor with the flat second leaning on it), and the game's motif picked out very quietly on
// a plucked string with a tremble in it, as if on a zither in a room upstairs. When they have seen you
// the same bars close in: the clock doubles, a rim-shot and a snare come in, the bass grows teeth, and
// horns stab on the turns. Ours; nothing here quotes anyone's music.
public static partial class Music
{
    /// <summary>VIENNA's theme while nobody has seen you, and when they have.</summary>
    public const string ViennaCalm = "music_vienna_calm";

    /// <inheritdoc cref="ViennaCalm"/>
    public const string ViennaTense = "music_vienna_tense";

    /// <summary>Beats a minute of VIENNA's theme, and how many beats it is: sixteen bars.</summary>
    public const float ViennaTempo = 92f;

    /// <inheritdoc cref="ViennaTempo"/>
    public const int ViennaBeats = 64;

    // Each bar's root. It sits on D, leans on E flat, and only once goes anywhere else.
    private static readonly int[] ViennaBars = [38, 38, 39, 38, 38, 38, 39, 38, 43, 43, 41, 39, 38, 38, 39, 38];

    /// <inheritdoc cref="ViennaCalm"/>
    public static short[] RenderViennaCalm(int sampleRate = Synth.DefaultSampleRate) => RenderVienna(ViennaCalm, tense: false, sampleRate).Loop;

    /// <inheritdoc cref="ViennaCalm"/>
    public static short[] RenderViennaTense(int sampleRate = Synth.DefaultSampleRate) => RenderVienna(ViennaTense, tense: true, sampleRate).Loop;

    /// <summary>The bass's two bars, as semitones above the root in the order they are played: what tells this theme from the others.</summary>
    public static IReadOnlyList<int> ViennaRiff => [0, 0, 3, 0, 7, 5];

    private static ScoreTake RenderVienna(string name, bool tense, int sampleRate)
    {
        float beat = 60f / ViennaTempo;
        int length = (int)MathF.Round(ViennaBeats * beat * sampleRate);
        List<SynthVoice> voices = [];
        float[] zither = new float[length], bassString = new float[length], guitar = new float[length];
        uint seed = 1683;

        for (int bar = 0; bar < ViennaBars.Length; bar++)
        {
            int root = ViennaBars[bar];
            float start = bar * 4f;
            bool odd = bar % 2 == 1;

            // The heartbeat: two soft thumps close together, then nothing. Under pressure a third, late.
            foreach (float at in tense ? (float[])[0f, 0.5f, 2.5f, 3.25f] : [0f, 0.5f])
            {
                voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = 96f, Sweep = 0.45f, Volume = tense ? 0.9f : at == 0f ? 0.6f : 0.4f, Delay = (start + at) * beat, Attack = 0.002f, Decay = 0.16f, Sustain = 0f, Hold = 0f, Release = 0.06f });
            }

            // The clock: a dry tick on every beat; on every half and quarter once they are after you.
            for (float at = 0f; at < 4f; at += tense ? 0.25f : 1f)
            {
                voices.Add(new SynthVoice { Wave = Waveform.Square, Frequency = at % 1f == 0f ? 1900f : 2500f, Duty = 0.2f, Volume = at % 1f == 0f ? 0.05f : 0.028f, Delay = (start + at) * beat, Attack = 0.0005f, Decay = 0.018f, Sustain = 0f, Hold = 0f, Release = 0.006f, Lowpass = 5200f });
            }

            // R35 (Gavin: the score wants a driving beat everywhere but the missions played by stealth): the
            // heartbeat is answered. Calm, a soft drum before the three and a quiet snare on the four, so
            // three beats in four carry a stroke. Seen, a snare on the two as well, and a guitar with the
            // palm on it going with the bass, open on the one.
            if (!tense)
            {
                voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = 96f, Sweep = 0.45f, Volume = 0.45f, Delay = (start + 2f) * beat, Attack = 0.002f, Decay = 0.16f, Sustain = 0f, Hold = 0f, Release = 0.06f });
                voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 5000f, Volume = 0.2f, Delay = (start + 3f) * beat, Attack = 0.001f, Decay = 0.09f, Sustain = 0f, Hold = 0f, Release = 0.04f, Lowpass = 3400f });
            }
            else
            {
                voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 5000f, Volume = 0.3f, Delay = (start + 1f) * beat, Attack = 0.001f, Decay = 0.1f, Sustain = 0f, Hold = 0f, Release = 0.05f, Lowpass = 3400f });
                for (int half = 0; half < 8; half++)
                {
                    bool open = half == 0 || (odd && half == 5);
                    float at = (start + half * 0.5f) * beat;
                    AddString(guitar, sampleRate, root, at, (open ? 0.9f : 0.4f) * beat, 0.5f, open ? 1.2f : 0.07f, ref seed);
                    AddString(guitar, sampleRate, root + 7, at + 0.004f, (open ? 0.9f : 0.4f) * beat, 0.4f, open ? 1.2f : 0.06f, ref seed);
                }
            }

            if (tense)
            {
                // A rim-shot on two, a snare on four, and a brush pushing between them.
                voices.Add(new SynthVoice { Wave = Waveform.Square, Frequency = 820f, Duty = 0.3f, Volume = 0.16f, Delay = (start + 1f) * beat, Attack = 0.0005f, Decay = 0.03f, Sustain = 0f, Hold = 0f, Release = 0.01f, Lowpass = 3000f });
                voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 5000f, Volume = 0.36f, Delay = (start + 3f) * beat, Attack = 0.001f, Decay = 0.11f, Sustain = 0f, Hold = 0f, Release = 0.05f, Lowpass = 3400f });
                for (float at = 0.5f; at < 4f; at += 1f)
                {
                    voices.Add(Brush((start + at) * beat, 0.04f));
                }
            }

            // The bass: two notes and a rest, a different two in the answering bar. Plucked, with a sine under it.
            (float At, int Step)[] walk = odd ? [(0f, 0), (1.5f, 7), (2f, 5)] : [(0f, 0), (0.75f, 0), (2.5f, 3)];
            foreach ((float at, int step) in walk)
            {
                float when = (start + at) * beat;
                AddString(bassString, sampleRate, root + step, when, 0.9f * beat, 0.35f, 0.9f, ref seed);
                voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(root + step), Volume = 0.42f, Delay = when, Attack = 0.006f, Decay = 0.2f, Sustain = 0.3f, Hold = 0.25f * beat, Release = 0.12f });
                if (tense)
                {
                    voices.Add(new SynthVoice { Wave = Waveform.Saw, Frequency = Hertz(root + step) * 1.005f, Volume = 0.3f, Delay = when, Attack = 0.004f, Decay = 0.14f, Sustain = 0.45f, Hold = 0.3f * beat, Release = 0.08f, Lowpass = 560f });
                }
            }

            // The pad: root and fifth, with the flat second sounding against it in every other bar.
            // (R35: fuller while it is quiet, so that being as loud as the rest does not fall to the heartbeat alone.)
            voices.Add(Pad(root + 12, start * beat, 3.9f * beat, tense ? 0.075f : 0.14f));
            voices.Add(Pad(root + 19, start * beat, 3.9f * beat, tense ? 0.05f : 0.1f));
            if (odd)
            {
                voices.Add(Pad(root + 25, (start + 2f) * beat, 1.9f * beat, 0.035f));
            }

            if (tense && bar % 4 == 3)
            {
                foreach (float at in (float[])[2.5f, 3f, 3.5f])
                {
                    voices.Add(Horn(root + 24, (start + at) * beat, 0.3f * beat, 0.19f));
                    voices.Add(Horn(root + 27, (start + at) * beat, 0.3f * beat, 0.15f));
                }
            }
        }

        // The tune: the motif from the fifth bar and again from the thirteenth, each note struck and
        // then trembled, a zither's way of holding a note.
        foreach (int from in (int[])[4, 12])
        {
            foreach ((int Note, float At, float For) played in Motif)
            {
                float when = (from * 4f + played.At * 2f) * beat, seconds = played.For * 2f * beat;
                int pitch = tense ? played.Note + 12 : played.Note;
                for (float tremble = 0f; tremble < seconds; tremble += 0.14f)
                {
                    AddString(zither, sampleRate, pitch, when + tremble, 0.3f, 0.7f, tremble == 0f ? 1f : 0.45f, ref seed);
                }

                if (tense)
                {
                    voices.Add(SynthLead(pitch, 1f, when, MathF.Min(seconds, 0.6f * beat), 0.09f));
                }
            }
        }

        Amplify(bassString, 2.2f, sampleRate);
        Amplify(zither, tense ? 3f : 1.6f, sampleRate);

        short[] synth = ToLoop(Synth.Render(new SfxPreset(name, voices) { Volume = 0.55f }, sampleRate), ViennaBeats * beat, sampleRate);
        Amplify(guitar, RhythmDriveTense, sampleRate);
        float[] mixed = new float[length];
        for (int i = 0; i < length; i++)
        {
            mixed[i] = synth[i] / 32768f * (tense ? 1f : 0.85f) + bassString[i] * 0.3f + zither[i] * (tense ? 0.24f : 0.2f) + guitar[i] * 0.2f;
        }

        // Brought to the score's levels (R35), so no mission is quieter than PLATFORM.
        return new ScoreTake(Master(mixed, tense ? ScoreTenseLevel : ScoreCalmLevel), DrumBeatShare(voices, beat, ViennaBeats));
    }
}
