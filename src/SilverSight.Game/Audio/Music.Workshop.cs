using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// WORKSHOP's own theme. How it differs from every other (Gavin, 24 Dec 2026: "be careful with further
// tracks not to just use exact riff/feel as before levels"):
//   - It is in seven: two, two and three quavers to the bar, a machine with one short leg. Nothing else
//     in the game is. The others are in four, EMBASSY in three, SUMMIT in five, SHIPYARD in a slow twelve.
//   - It is in E minor, and its sounds are a workshop's: an escapement ticking every quaver, a comb of
//     steel tongues (a musical box that somebody has not finished) picking the chord, a plucked bass.
//   - Calm, that is all there is, with a breath of steam every fourth bar. No drum.
//   - Hunted, the same bars are driven: a low saw on every quaver, a kick on the two, two and three, an
//     anvil on the first quaver and the fifth, a snare on the sixth, and the motif on a horn.
// The game's motif comes in the seventh and eighth bars and again in the last two, up a tone into E
// minor, its eight beats laid across fourteen quavers. Sixteen bars. Ours; it quotes nobody's music.
public static partial class Music
{
    /// <summary>WORKSHOP's theme while nobody is at the gate, and when they are.</summary>
    public const string WorkshopCalm = "music_workshop_calm";

    /// <inheritdoc cref="WorkshopCalm"/>
    public const string WorkshopTense = "music_workshop_tense";

    /// <summary>Quavers a minute of WORKSHOP's theme, and how many quavers it is: sixteen bars of seven.</summary>
    public const float WorkshopTempo = 252f;

    /// <inheritdoc cref="WorkshopTempo"/>
    public const int WorkshopBeats = 112;

    // Each bar's chord: its root, and whether its third is minor. E minor, C, B; E minor, G, A minor, B; and round again to end on E minor.
    private static readonly (int Root, bool Minor)[] WorkshopBars =
    [
        (40, true), (40, true), (48, false), (47, false), (40, true), (43, false), (45, true), (47, false),
        (40, true), (40, true), (48, false), (47, false), (45, true), (43, false), (47, false), (40, true),
    ];

    /// <inheritdoc cref="WorkshopCalm"/>
    public static short[] RenderWorkshopCalm(int sampleRate = Synth.DefaultSampleRate) => RenderWorkshop(WorkshopCalm, tense: false, sampleRate);

    /// <inheritdoc cref="WorkshopCalm"/>
    public static short[] RenderWorkshopTense(int sampleRate = Synth.DefaultSampleRate) => RenderWorkshop(WorkshopTense, tense: true, sampleRate);

    private static short[] RenderWorkshop(string name, bool tense, int sampleRate)
    {
        float beat = 60f / WorkshopTempo;
        List<SynthVoice> voices = [];

        // One tongue of the comb: a thin square that rings briefly, with a partial a little sharp of the octave.
        void Comb(int note, float atBeats, float volume)
        {
            float when = atBeats * beat;
            voices.Add(new SynthVoice { Wave = Waveform.Square, Duty = 0.18f, Frequency = Hertz(note), Volume = volume, Delay = when, Attack = 0.001f, Decay = 0.16f, Sustain = 0.12f, Hold = 0.04f, Release = 0.3f, Lowpass = 3800f });
            voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(note) * 2.02f, Volume = volume * 0.5f, Delay = when, Attack = 0.001f, Decay = 0.09f, Sustain = 0f, Hold = 0f, Release = 0.12f });
        }

        // The accents of the bar: quavers 0, 2 and 4 begin its two, two and three.
        bool Accent(int quaver) => quaver is 0 or 2 or 4;

        for (int bar = 0; bar < WorkshopBars.Length; bar++)
        {
            (int root, bool minor) = WorkshopBars[bar];
            float start = bar * 7f;
            int third = minor ? 3 : 4;

            for (int quaver = 0; quaver < 7; quaver++)
            {
                float when = (start + quaver) * beat;

                // The escapement: a tick on every quaver, a tock on each accent.
                voices.Add(new SynthVoice
                {
                    Wave = Waveform.Noise, Frequency = Accent(quaver) ? 3400f : 6200f, Volume = Accent(quaver) ? 0.11f : 0.06f, Delay = when, Attack = 0.0005f, Decay = 0.018f,
                    Sustain = 0f, Hold = 0f, Release = 0.012f, Lowpass = Accent(quaver) ? 2600f : 5200f,
                });

                if (tense)
                {
                    // The drive: a low saw on every quaver, root and fifth, leaping the octave on the last.
                    int low = root + (quaver is 3 or 5 ? 7 : quaver == 6 ? 12 : 0);
                    voices.Add(new SynthVoice
                    {
                        Wave = Waveform.Saw, Frequency = Hertz(low), Volume = Accent(quaver) ? 0.42f : 0.3f, Delay = when, Attack = 0.004f, Decay = 0.07f, Sustain = 0.5f, Hold = 0.4f * beat,
                        Release = 0.04f, Lowpass = 560f,
                    });
                }
            }

            // The comb picks the chord: up through the two and the two, and down through the three.
            int[] picked = [root + 24, root + 24 + third, root + 31, root + 36, root + 36 + third, root + 31, root + 24 + third];
            for (int quaver = 0; quaver < 7; quaver++)
            {
                // Every other bar it leaves out the fourth and the last: the gaps are the limp.
                if (bar % 2 == 1 && quaver is 3 or 6)
                {
                    continue;
                }

                Comb(picked[quaver], start + quaver, (tense ? 0.05f : 0.085f) * (Accent(quaver) ? 1f : 0.7f));
            }

            // The bass: plucked on the first quaver and the fifth, where the three begins.
            foreach ((int quaver, int note) in ((int, int)[])[(0, root), (4, root + 7)])
            {
                voices.Add(new SynthVoice
                {
                    Wave = Waveform.Sine, Frequency = Hertz(note), Sweep = 0.97f, Volume = tense ? 0.4f : 0.3f, Delay = (start + quaver) * beat, Attack = 0.003f, Decay = 0.3f,
                    Sustain = 0.25f, Hold = 0.1f, Release = 0.25f,
                });
            }

            if (!tense)
            {
                // A breath of steam every fourth bar, across its three.
                if (bar % 4 == 3)
                {
                    voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 6000f, Volume = 0.035f, Delay = (start + 4f) * beat, Attack = 1.2f * beat, Decay = 0.1f, Sustain = 0.5f, Hold = 0.4f * beat, Release = 1.2f * beat, Lowpass = 4200f });
                }

                // And a low held fifth, so the bars have a floor.
                voices.Add(Pad(root + 12, start * beat, 6.6f * beat, 0.06f));
                voices.Add(Pad(root + 19, start * beat, 6.6f * beat, 0.04f));
                continue;
            }

            // Hunted: a kick on the two, the two and the three; a snare on the sixth quaver.
            foreach (int quaver in (int[])[0, 2, 4])
            {
                voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = 118f, Sweep = 0.4f, Volume = quaver == 0 ? 0.9f : 0.7f, Delay = (start + quaver) * beat, Attack = 0.001f, Decay = 0.12f, Sustain = 0f, Hold = 0f, Release = 0.05f });
            }

            float snare = (start + 5f) * beat;
            voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 5000f, Volume = 0.4f, Delay = snare, Attack = 0.001f, Decay = 0.1f, Sustain = 0f, Hold = 0f, Release = 0.05f, Lowpass = 3400f });
            voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = 200f, Sweep = 0.7f, Volume = 0.34f, Delay = snare, Attack = 0.001f, Decay = 0.07f, Sustain = 0f, Hold = 0f, Release = 0.03f });

            // The anvil: two partials that are not in tune with each other, on the first quaver and the fifth.
            foreach (int quaver in (int[])[0, 4])
            {
                foreach (float hertz in (float[])[987f, 1471f, 2210f])
                {
                    voices.Add(new SynthVoice
                    {
                        Wave = Waveform.Square, Duty = 0.3f, Frequency = hertz, Volume = quaver == 0 ? 0.075f : 0.05f, Delay = (start + quaver) * beat, Attack = 0.0005f, Decay = 0.08f,
                        Sustain = 0.08f, Hold = 0.01f, Release = 0.14f, Lowpass = 3600f,
                    });
                }
            }
        }

        // The tune: the game's motif, up a tone into E minor, over the seventh and eighth bars and the
        // last two. Calm it is on the comb, an octave up; hunted, on a horn with the comb above it.
        foreach (int from in (int[])[6, 14])
        {
            foreach ((int Note, float At, float For) played in Motif)
            {
                int note = played.Note + 2;
                float at = from * 7f + played.At * 1.75f;
                if (tense)
                {
                    voices.Add(Horn(note, at * beat, played.For * 1.75f * beat, 0.16f));
                    Comb(note + 12, at, 0.07f);
                }
                else
                {
                    Comb(note + 12, at, 0.13f);
                    Comb(note, at, 0.06f);
                }
            }
        }

        short[] synth = ToLoop(Synth.Render(new SfxPreset(name, voices) { Volume = tense ? 0.8f : 1.5f }, sampleRate), WorkshopBeats * beat, sampleRate);
        for (int i = 0; i < synth.Length; i++)
        {
            synth[i] = (short)(MathF.Tanh(synth[i] / 32768f * (tense ? 1.25f : 1.1f)) * 30000f);
        }

        return synth;
    }
}
