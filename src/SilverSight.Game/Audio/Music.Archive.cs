using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// ARCHIVE's own theme, written again after Gavin played it (24 Dec 2026: "music could afford to be a
// bit jazzier/boppier... they're all beginning to sound a little too similar"). It is a caper, not a
// clock: sixteen bars at 132 with the quavers swung, in G where every other theme sits in D or A. Finger
// snaps on two and four and a shaker between them (no kick, no snare); a plucked bass in a bouncing
// two-feel with a skip into each bar; an organ jabbing the third and seventh of each chord off the beat;
// and the game's motif whistled, answered by a short run up and down the chord. It moves through
// changes the others do not have (G minor, C, E flat, D, and round by C minor, F and B flat to D again).
// When they are looking for you the same bars go into four: the bass walks every beat, the shaker runs
// in swung quavers with a ride over it, bongos talk in the gaps, the organ holds and growls, and the
// whistle is doubled an octave up with a reed under it. BARRACKS is the other theme with a swing in it, and
// it is a slow march-time brood on brushes, guitar and vibraphone; this is half again as fast, has no
// drum kit at all, and its tune is carried by a whistle and an organ. Ours; it quotes nobody's music.
public static partial class Music
{
    /// <summary>ARCHIVE's theme while nobody is looking for you, and when they are.</summary>
    public const string ArchiveCalm = "music_archive_calm";

    /// <inheritdoc cref="ArchiveCalm"/>
    public const string ArchiveTense = "music_archive_tense";

    /// <summary>Beats a minute of ARCHIVE's theme, and how many beats it is: sixteen bars.</summary>
    public const float ArchiveTempo = 132f;

    /// <inheritdoc cref="ArchiveTempo"/>
    public const int ArchiveBeats = 64;

    /// <summary>How far into the beat the second quaver of a swung pair falls: two thirds, not a half.</summary>
    public const float ArchiveSwing = 2f / 3f;

    // Each bar's chord: its root, and how far above it the third and the seventh lie.
    private static readonly (int Root, int Third, int Seventh)[] ArchiveBars =
    [
        (43, 3, 10), (48, 4, 10), (43, 3, 10), (48, 4, 10), (51, 4, 11), (50, 4, 10), (43, 3, 10), (50, 4, 10),
        (48, 3, 10), (53, 4, 10), (46, 4, 11), (51, 4, 11), (45, 3, 10), (50, 4, 10), (43, 3, 10), (50, 4, 10),
    ];

    /// <inheritdoc cref="ArchiveCalm"/>
    public static short[] RenderArchiveCalm(int sampleRate = Synth.DefaultSampleRate) => RenderArchive(ArchiveCalm, tense: false, sampleRate);

    /// <inheritdoc cref="ArchiveCalm"/>
    public static short[] RenderArchiveTense(int sampleRate = Synth.DefaultSampleRate) => RenderArchive(ArchiveTense, tense: true, sampleRate);

    /// <summary>A time in beats with its off-beat quavers pushed late: the swing.</summary>
    private static float Swung(float beats)
    {
        float whole = MathF.Floor(beats), part = beats - whole;
        return MathF.Abs(part - 0.5f) < 0.02f ? whole + ArchiveSwing : beats;
    }

    private static short[] RenderArchive(string name, bool tense, int sampleRate)
    {
        float beat = 60f / ArchiveTempo;
        int length = (int)MathF.Round(ArchiveBeats * beat * sampleRate);
        List<SynthVoice> voices = [];
        float[] bassString = new float[length];
        uint seed = 2106;

        for (int bar = 0; bar < ArchiveBars.Length; bar++)
        {
            (int root, int third, int seventh) = ArchiveBars[bar];
            int next = ArchiveBars[(bar + 1) % ArchiveBars.Length].Root;
            float start = bar * 4f;

            // Finger snaps on two and four, and a shaker: on the beat and its swung quaver.
            foreach (float at in (float[])[1f, 3f])
            {
                voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 2400f, Volume = 0.2f, Delay = (start + at) * beat, Attack = 0.0005f, Decay = 0.035f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 3400f });
                voices.Add(new SynthVoice { Wave = Waveform.Square, Frequency = 1250f, Duty = 0.2f, Volume = 0.05f, Delay = (start + at) * beat, Attack = 0.0005f, Decay = 0.012f, Sustain = 0f, Hold = 0f, Release = 0.006f, Lowpass = 3000f });
            }

            for (int n = 0; n < 4; n++)
            {
                bool both = tense || n % 2 == 1;
                voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 7000f, Volume = 0.04f, Delay = (start + n) * beat, Attack = 0.001f, Decay = 0.03f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 9000f });
                if (both)
                {
                    voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 7000f, Volume = 0.028f, Delay = (start + n + ArchiveSwing) * beat, Attack = 0.001f, Decay = 0.02f, Sustain = 0f, Hold = 0f, Release = 0.015f, Lowpass = 9000f });
                }

                if (tense)
                {
                    // The ride over it, ringing on every beat.
                    voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 9000f, Volume = n % 2 == 1 ? 0.06f : 0.04f, Delay = (start + n) * beat, Attack = 0.001f, Decay = 0.12f, Sustain = 0f, Hold = 0f, Release = 0.1f, Lowpass = 11000f });
                }
            }

            if (tense)
            {
                // Bongos in the gaps: a high and a low, a different figure in odd and even bars.
                (float At, bool High)[] hands = bar % 2 == 0 ? [(0.5f, true), (2f, false), (2.5f, true)] : [(1.5f, true), (2.5f, false), (3.5f, true), (3f + ArchiveSwing / 2f, true)];
                foreach ((float at, bool high) in hands)
                {
                    voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = high ? 392f : 262f, Sweep = -0.25f, Volume = 0.16f, Delay = (start + Swung(at)) * beat, Attack = 0.001f, Decay = 0.06f, Sustain = 0f, Hold = 0f, Release = 0.04f });
                }
            }

            // The bass. Calm: root, then its fifth, then a skip into the next bar from a semitone under
            // it. Tense: it walks every beat, root, third, fifth, and the same approach.
            (float At, int Note)[] line = tense
                ? [(0f, root), (1f, root + third), (2f, root + 7), (3f, next - 1)]
                : [(0f, root), (2f, root + 7), (3f + ArchiveSwing, next - 1)];
            foreach ((float at, int note) in line)
            {
                float when = (start + at) * beat;
                bool skip = at > 3.5f;
                AddString(bassString, sampleRate, note, when, (skip ? 0.3f : 0.9f) * beat, skip ? 0.22f : 0.36f, 0.7f, ref seed);
                voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(note), Volume = skip ? 0.2f : 0.36f, Delay = when, Attack = 0.005f, Decay = 0.16f, Sustain = 0.2f, Hold = (skip ? 0.1f : 0.35f) * beat, Release = 0.08f });
            }

            // The organ: the third and seventh, jabbed on one and on the swung quaver after two. Tense,
            // the second jab is held to the bar's end with the tremolo on.
            foreach ((float at, float beats) in ((float, float)[])[(0f, 0.3f), (1f + ArchiveSwing, tense ? 2.2f : 0.35f)])
            {
                foreach (int tone in (int[])[root + 12 + third, root + 12 + seventh])
                {
                    voices.Add(new SynthVoice
                    {
                        Wave = Waveform.Square, Frequency = Hertz(tone), Duty = 0.5f, Volume = tense ? 0.06f : 0.05f, Delay = (start + at) * beat, Attack = 0.004f, Decay = 0.03f, Sustain = 0.8f,
                        Hold = beats * beat, Release = 0.04f, Lowpass = tense ? 2600f : 1900f, VibratoRate = 6.5f, VibratoDepth = tense ? 0.012f : 0.006f,
                    });
                    voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(tone + 12), Volume = 0.025f, Delay = (start + at) * beat, Attack = 0.004f, Decay = 0.03f, Sustain = 0.8f, Hold = beats * beat, Release = 0.04f, VibratoRate = 6.5f, VibratoDepth = 0.008f });
                }
            }
        }

        // The tune: the game's motif whistled over the seventh and eighth bars and again over the last
        // two, where G minor turns to D as the motif does; its off-beats swung, in G minor (a fifth
        // under where the other themes put it), and at twice their pace.
        void Whistle(int note, float atBeats, float beats, float volume)
        {
            float when = atBeats * beat, seconds = MathF.Max(0.08f, beats * beat - 0.03f);
            voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(note), Volume = volume, Delay = when, Attack = 0.025f, Decay = 0.05f, Sustain = 0.85f, Hold = seconds, Release = 0.06f, VibratoRate = 5.5f, VibratoDepth = 0.012f });
            voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = Hertz(note) * 2f, Volume = volume * 0.12f, Delay = when, Attack = 0.02f, Decay = 0.05f, Sustain = 0.5f, Hold = seconds * 0.6f, Release = 0.05f, Lowpass = 5000f });
            if (tense)
            {
                voices.Add(SynthLead(note - 12, 1f, when, seconds, volume * 0.45f));
            }
        }

        const int lift = 24;
        foreach (int from in (int[])[6, 14])
        {
            foreach ((int Note, float At, float For) played in Motif)
            {
                Whistle(played.Note - 7 + lift, from * 4f + Swung(played.At), played.For, 0.14f);
                if (tense)
                {
                    // Hunted, a second whistle an octave over the first, thinner.
                    voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(played.Note - 7 + lift + 12), Volume = 0.05f, Delay = (from * 4f + Swung(played.At)) * beat, Attack = 0.02f, Decay = 0.05f, Sustain = 0.8f, Hold = MathF.Max(0.08f, played.For * beat - 0.03f), Release = 0.06f, VibratoRate = 5.5f, VibratoDepth = 0.012f });
                }
            }
        }

        // The answer, in the third and eleventh bars: a run up the chord and back in swung quavers.
        foreach (int bar in (int[])[2, 10])
        {
            (int root, int third, int seventh) = ArchiveBars[bar];
            int[] run = [root + third, root + 7, root + seventh, root + 14, root + seventh, root + 7, root + third, root];
            for (int n = 0; n < run.Length; n++)
            {
                Whistle(run[n] + 24, bar * 4f + Swung(n * 0.5f), 0.4f, 0.11f);
            }
        }

        Amplify(bassString, 2.2f, sampleRate);

        short[] synth = ToLoop(Synth.Render(new SfxPreset(name, voices) { Volume = 0.55f }, sampleRate), ArchiveBeats * beat, sampleRate);
        short[] loop = new short[length];
        for (int i = 0; i < length; i++)
        {
            float mixed = synth[i] / 32768f * (tense ? 1f : 0.9f) + bassString[i] * 0.32f;
            loop[i] = (short)(MathF.Tanh(mixed * 1.1f) * 30000f);
        }

        return loop;
    }
}