using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// EMBASSY's own theme (Gavin, 24 Dec 2026: "a waltz/DnB beat like track that can shift into a higher
// octane flavour if under fire"). A waltz at 174 beats a minute, which is a ballroom's pace in three and a
// breakbeat's pace as well: sixty-four bars, a chord every two. While nobody doubts you it is a
// waltz with something restless under it: bass on the one, plucked chords on the two and three, a vibraphone
// carrying the tune, strings behind, and quietly beneath all that a rolling sub-bass and ticking hats.
// Under fire the same bars become the breakbeat outright: kick and snare driving every bar, sixteenth
// hats, a growling bass, brass stabbing the two and three, and the tune an octave up on a lead and a
// driven string. The tune opens with the game's motif, stretched into three. Ours; it quotes nobody's music.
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

    /// <inheritdoc cref="EmbassyCalm"/>
    public static short[] RenderEmbassyCalm(int sampleRate = Synth.DefaultSampleRate) => RenderEmbassy(EmbassyCalm, tense: false, sampleRate);

    /// <inheritdoc cref="EmbassyCalm"/>
    public static short[] RenderEmbassyTense(int sampleRate = Synth.DefaultSampleRate) => RenderEmbassy(EmbassyTense, tense: true, sampleRate);

    /// <summary>The motif in three: each of its two phrases over two bars, at the bar it starts on and so many notes higher.</summary>
    private static IEnumerable<(int Bar, float Beat, float For, int Note)> WaltzMotif(int bar, int raise) =>
    [
        (bar, 0f, 2f, 62 + raise), (bar, 2f, 1f, 65 + raise), (bar + 1, 0f, 3f, 69 + raise),
        (bar + 2, 0f, 2f, 67 + raise), (bar + 2, 2f, 1f, 64 + raise), (bar + 3, 0f, 3f, 61 + raise),
    ];

    private static short[] RenderEmbassy(string name, bool tense, int sampleRate)
    {
        float beat = 60f / EmbassyTempo;
        int length = (int)MathF.Round(EmbassyBeats * beat * sampleRate);
        List<SynthVoice> voices = [];
        float[] plucked = new float[length], lead = new float[length];
        uint seed = 1924;

        for (int bar = 0; bar < EmbassyBars.Length * 2; bar++)
        {
            (int root, bool minor) = EmbassyBars[bar / 2];
            float start = bar * 3f;
            int third = minor ? 3 : 4;
            bool odd = bar % 2 == 1;
            int low = root > 40 ? root - 12 : root;

            if (tense)
            {
                // The break: kick on the one and pushed before the three, snare on the two and after the three.
                foreach (float at in odd ? (float[])[0f, 1.5f, 2.25f] : [0f, 1.5f])
                {
                    voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = 126f, Sweep = 0.34f, Volume = 0.98f, Delay = (start + at) * beat, Attack = 0.001f, Decay = 0.12f, Sustain = 0f, Hold = 0f, Release = 0.05f });
                }

                foreach ((float at, float loud) in odd ? ((float, float)[])[(1f, 0.46f), (2.5f, 0.4f), (2.75f, 0.14f)] : [(1f, 0.46f), (2.5f, 0.42f)])
                {
                    float when = (start + at) * beat;
                    voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 5400f, Volume = loud, Delay = when, Attack = 0.001f, Decay = 0.1f, Sustain = 0f, Hold = 0f, Release = 0.05f, Lowpass = 3800f });
                    voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = 205f, Sweep = 0.7f, Volume = loud * 0.85f, Delay = when, Attack = 0.001f, Decay = 0.07f, Sustain = 0f, Hold = 0f, Release = 0.03f });
                }

                for (float at = 0f; at < 3f; at += 0.25f)
                {
                    voices.Add(Brush((start + at) * beat, at % 0.5f == 0.25f ? 0.03f : 0.05f));
                }

                // The bass growls: two saws a hair apart, on a pattern of half-beats that leans forward.
                int[] growl = odd ? [0, 0, -1, 12, 0, 7] : [0, -1, 0, 0, 12, -1];
                for (int half = 0; half < growl.Length; half++)
                {
                    if (growl[half] < 0)
                    {
                        continue;
                    }

                    float at = (start + half * 0.5f) * beat;
                    foreach (float detune in (float[])[0.994f, 1.006f])
                    {
                        voices.Add(new SynthVoice
                        {
                            Wave = Waveform.Saw, Frequency = Hertz(low + growl[half]) * detune, Volume = 0.3f, Delay = at, Attack = 0.004f, Decay = 0.08f, Sustain = 0.6f,
                            Hold = 0.3f * beat, Release = 0.05f, Lowpass = 680f,
                        });
                    }

                    voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(low + growl[half]), Volume = 0.5f, Delay = at, Attack = 0.004f, Decay = 0.09f, Sustain = 0.5f, Hold = 0.3f * beat, Release = 0.05f });
                }

                // Brass on the two and the three, where the waltz had its plucked chords.
                foreach (float at in (float[])[1f, 2f])
                {
                    voices.Add(Horn(root + 24, (start + at) * beat, 0.3f * beat, 0.17f));
                    voices.Add(Horn(root + 24 + third, (start + at) * beat, 0.3f * beat, 0.14f));
                    voices.Add(Horn(root + 31, (start + at) * beat, 0.3f * beat, 0.14f));
                }

                // A driven string chugging the root under it all.
                for (int half = 0; half < 6; half++)
                {
                    AddString(plucked, sampleRate, root, (start + half * 0.5f) * beat, 0.4f * beat, 0.5f, half == 0 ? 1.2f : 0.07f, ref seed);
                    AddString(plucked, sampleRate, root + 7, (start + half * 0.5f) * beat + 0.004f, 0.4f * beat, 0.4f, half == 0 ? 1.2f : 0.06f, ref seed);
                }
            }
            else
            {
                // The waltz: a soft drum and the bass on the one, brushes and plucked chords on the two and three.
                voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = 110f, Sweep = 0.4f, Volume = 0.55f, Delay = start * beat, Attack = 0.001f, Decay = 0.13f, Sustain = 0f, Hold = 0f, Release = 0.05f });
                voices.Add(Bass(low, start * beat, 0.9f * beat, 0.62f));
                foreach (float at in (float[])[1f, 2f])
                {
                    voices.Add(Brush((start + at) * beat, 0.07f));
                    foreach (int step in (int[])[12, 12 + third, 19])
                    {
                        AddString(plucked, sampleRate, root + step, (start + at) * beat, 0.7f * beat, 0.42f, 0.5f, ref seed);
                    }
                }

                // And under it, what the room does not hear: a sub-bass rolling in half-beats, hats ticking,
                // and a ghost of a snare before every second bar.
                int[] roll = odd ? [-1, 0, 12, -1, 7, 0] : [-1, 12, 0, -1, 0, 7];
                for (int half = 0; half < roll.Length; half++)
                {
                    float at = (start + half * 0.5f) * beat;
                    voices.Add(Brush(at + 0.25f * beat, 0.016f));
                    if (roll[half] >= 0)
                    {
                        voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(low + roll[half]), Volume = 0.2f, Delay = at, Attack = 0.004f, Decay = 0.08f, Sustain = 0.4f, Hold = 0.2f * beat, Release = 0.05f });
                    }
                }

                if (odd)
                {
                    voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 5000f, Volume = 0.09f, Delay = (start + 2.5f) * beat, Attack = 0.001f, Decay = 0.08f, Sustain = 0f, Hold = 0f, Release = 0.04f, Lowpass = 3200f });
                }
            }

            // Strings hold each bar's chord, calm or not.
            voices.Add(Pad(root + 12, start * beat, 2.7f * beat, tense ? 0.06f : 0.09f));
            voices.Add(Pad(root + 12 + third, start * beat, 2.7f * beat, tense ? 0.04f : 0.07f));
        }

        // The tune: the motif in three at the start and again an octave up from bar 16, then what follows it.
        IEnumerable<(int Bar, float Beat, float For, int Note)> tune = WaltzMotif(0, 0).Concat(WaltzMotif(16, 12)).Concat(EmbassyTune);
        foreach ((int bar, float at, float held, int note) in tune)
        {
            float when = (bar * 3f + at) * beat, seconds = held * beat;
            if (tense)
            {
                AddString(lead, sampleRate, note, when, seconds, 0.65f, 1.5f, ref seed);
                voices.Add(SynthLead(note + 12, 1f, when, seconds, 0.11f));
            }
            else
            {
                // A vibraphone: a bell with a soft octave over it.
                voices.Add(Bell(note, when, seconds, 0.26f));
                voices.Add(Bell(note + 12, when, seconds * 0.6f, 0.06f));
            }
        }

        Amplify(plucked, tense ? RhythmDriveTense : 1.4f, sampleRate);
        Amplify(lead, 6f, sampleRate);

        short[] synth = ToLoop(Synth.Render(new SfxPreset(name, voices) { Volume = 0.55f }, sampleRate), EmbassyBeats * beat, sampleRate);
        short[] loop = new short[length];
        for (int i = 0; i < length; i++)
        {
            float mixed = synth[i] / 32768f * (tense ? 1f : 0.95f) + plucked[i] * (tense ? 0.24f : 0.3f) + lead[i] * 0.28f;
            loop[i] = (short)(MathF.Tanh(mixed * 1.15f) * 30000f);
        }

        return loop;
    }
}
