using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// SAFEHOUSE's own theme (Gavin, 24 Dec 2026: "SAFEHOUSE SHOULD BE UPBEAT ACTION"). Thirty-two bars at a
// fast 156: a kick on every beat with the hat open on the off-beats, a bass that pumps octaves in
// quavers and never lets up, brass stabs pushed ahead of the bar, and the game's motif shouted on a
// lead. It is a siege, so it starts already moving; with men in the house the same bars fill out with
// driven guitar on every quaver, snare fills, the bass growling and the tune an octave up. The sound
// director steps it up with each wave as well as when you are hunted. Ours; it quotes nobody's music.
public static partial class Music
{
    /// <summary>SAFEHOUSE's theme between waves, and with them in the house.</summary>
    public const string SafehouseCalm = "music_safehouse_calm";

    /// <inheritdoc cref="SafehouseCalm"/>
    public const string SafehouseTense = "music_safehouse_tense";

    /// <summary>Beats a minute of SAFEHOUSE's theme, and how many beats it is: thirty-two bars.</summary>
    public const float SafehouseTempo = 156f;

    /// <inheritdoc cref="SafehouseTempo"/>
    public const int SafehouseBeats = 128;

    // Each pair of bars' chord: the bass's root and whether the third is minor. D minor, driving up to the A.
    private static readonly (int Root, bool Minor)[] SafehouseBars =
    [
        (38, true), (38, true), (46, false), (48, false),
        (38, true), (41, false), (43, true), (45, false),
        (38, true), (38, true), (46, false), (48, false),
        (41, false), (43, true), (45, false), (45, false),
    ];

    // What follows the motif in the tune: the bar of sixteen (from 0), the beat in it, how long, the note.
    private static readonly (int Bar, float Beat, float For, int Note)[] SafehouseAnswer =
    [
        (6, 0f, 0.5f, 79), (6, 0.5f, 0.5f, 77), (6, 1f, 1f, 74), (6, 2f, 2f, 79),
        (7, 0f, 0.5f, 81), (7, 0.5f, 0.5f, 79), (7, 1f, 1f, 76), (7, 2f, 2f, 81),
        (12, 0f, 1f, 77), (12, 1f, 0.5f, 81), (12, 1.5f, 0.5f, 84), (12, 2f, 2f, 86),
        (13, 0f, 1f, 79), (13, 1f, 0.5f, 82), (13, 1.5f, 0.5f, 86), (13, 2f, 2f, 87),
        (14, 0f, 0.5f, 88), (14, 0.5f, 0.5f, 85), (14, 1f, 0.5f, 81), (14, 1.5f, 0.5f, 85), (14, 2f, 2f, 88),
        (15, 0f, 3f, 85),
    ];

    /// <inheritdoc cref="SafehouseCalm"/>
    public static short[] RenderSafehouseCalm(int sampleRate = Synth.DefaultSampleRate) => RenderSafehouse(SafehouseCalm, tense: false, sampleRate).Loop;

    /// <inheritdoc cref="SafehouseCalm"/>
    public static short[] RenderSafehouseTense(int sampleRate = Synth.DefaultSampleRate) => RenderSafehouse(SafehouseTense, tense: true, sampleRate).Loop;

    /// <summary>The tune's answer to the motif, as notes in the order they are played: what tells this theme from the others.</summary>
    public static IReadOnlyList<int> SafehouseRiff => [.. SafehouseAnswer.Select(note => note.Note)];

    private static ScoreTake RenderSafehouse(string name, bool tense, int sampleRate)
    {
        float beat = 60f / SafehouseTempo;
        int length = (int)MathF.Round(SafehouseBeats * beat * sampleRate);
        List<SynthVoice> voices = [];
        float[] guitar = new float[length], lead = new float[length];
        uint seed = 1414;

        for (int bar = 0; bar < SafehouseBars.Length * 2; bar++)
        {
            (int root, bool minor) = SafehouseBars[bar / 2];
            float start = bar * 4f;
            int third = minor ? 3 : 4;
            bool turn = bar % 4 == 3;

            // Four on the floor, the snare on two and four, the hat open between. Even between waves.
            for (int count = 0; count < 4; count++)
            {
                float at = (start + count) * beat;
                voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = 128f, Sweep = 0.34f, Volume = tense ? 1f : 0.8f, Delay = at, Attack = 0.001f, Decay = 0.12f, Sustain = 0f, Hold = 0f, Release = 0.05f });
                voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 9000f, Volume = tense ? 0.09f : 0.07f, Delay = (start + count + 0.5f) * beat, Attack = 0.001f, Decay = 0.09f, Sustain = 0f, Hold = 0f, Release = 0.06f, Lowpass = 9000f });
                if (count % 2 == 1)
                {
                    voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 5200f, Volume = tense ? 0.46f : 0.32f, Delay = at, Attack = 0.001f, Decay = 0.11f, Sustain = 0f, Hold = 0f, Release = 0.05f, Lowpass = 3800f });
                    voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = 205f, Sweep = 0.7f, Volume = tense ? 0.38f : 0.26f, Delay = at, Attack = 0.001f, Decay = 0.07f, Sustain = 0f, Hold = 0f, Release = 0.03f });
                }
            }

            for (float at = 0f; at < 4f; at += tense ? 0.25f : 0.5f)
            {
                voices.Add(Brush((start + at) * beat, 0.03f));
            }

            // A snare run into every fourth bar when they are in the house.
            if (tense && turn)
            {
                for (int i = 0; i < 6; i++)
                {
                    float at = (start + 2.5f + i * 0.25f) * beat;
                    voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 5200f, Volume = 0.16f + i * 0.05f, Delay = at, Attack = 0.001f, Decay = 0.07f, Sustain = 0f, Hold = 0f, Release = 0.03f, Lowpass = 3600f });
                }
            }

            // The bass: quavers, root and octave turn about, with a run up into the next chord on the turn.
            int low = root > 43 ? root - 12 : root;
            for (int quaver = 0; quaver < 8; quaver++)
            {
                int step = turn && quaver >= 6 ? (quaver == 6 ? 7 : 10) : quaver % 2 == 0 ? 0 : 12;
                float at = (start + quaver * 0.5f) * beat;
                voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(low + step), Volume = 0.5f, Delay = at, Attack = 0.004f, Decay = 0.09f, Sustain = 0.55f, Hold = 0.22f * beat, Release = 0.05f });
                voices.Add(new SynthVoice
                {
                    Wave = Waveform.Saw, Frequency = Hertz(low + step) * (tense ? 1.007f : 1f), Volume = tense ? 0.44f : 0.26f, Delay = at, Attack = 0.004f, Decay = 0.08f,
                    Sustain = 0.5f, Hold = 0.22f * beat, Release = 0.05f, Lowpass = tense ? 700f : 460f,
                });
            }

            // Brass: a stab pushed half a beat ahead of the bar, and an answer on the "and" of two.
            foreach ((float at, float held) in (ReadOnlySpan<(float, float)>)[(-0.5f, 0.45f), (1.5f, 0.3f), (2.5f, 0.3f)])
            {
                if (bar == 0 && at < 0f)
                {
                    continue;
                }

                foreach (int step in (int[])[24, 24 + third, 31])
                {
                    voices.Add(Horn(root + step, (start + at) * beat, held * beat, tense ? 0.15f : 0.11f));
                }
            }

            // Guitar: a muted chug under it between waves; open and driven on every quaver with them in.
            for (int quaver = 0; quaver < 8; quaver++)
            {
                if (!tense && quaver % 2 == 1)
                {
                    continue;
                }

                float at = (start + quaver * 0.5f) * beat;
                bool open = tense && (quaver == 0 || quaver == 3 || quaver == 6);
                AddString(guitar, sampleRate, root, at, (open ? 1f : 0.38f) * beat, tense ? 0.5f : 0.34f, open ? 1.2f : 0.06f, ref seed);
                AddString(guitar, sampleRate, root + 7, at + 0.004f, (open ? 1f : 0.38f) * beat, tense ? 0.42f : 0.28f, open ? 1.2f : 0.06f, ref seed);
                if (tense)
                {
                    AddString(guitar, sampleRate, root + 12, at + 0.008f, (open ? 1f : 0.38f) * beat, 0.34f, open ? 1.2f : 0.06f, ref seed);
                }
            }

            voices.Add(Pad(root + 12, start * beat, 3.7f * beat, tense ? 0.05f : 0.07f));
        }

        // The tune, at half its written speed: the motif over bars 8 to 11 and 24 onwards, then its answer.
        IEnumerable<(float At, float For, int Note)> tune = Motif.Select(note => ((4f * 4f + note.At) * 2f, note.For * 2f, note.Note + 12))
            .Concat(SafehouseAnswer.Select(note => ((note.Bar * 4f + note.Beat) * 2f, note.For * 2f, note.Note)));
        foreach ((float at, float held, int note) in tune)
        {
            float when = at * beat, seconds = held * beat;
            AddString(lead, sampleRate, tense ? note : note - 12, when, seconds, 0.65f, tense ? 1.5f : 1f, ref seed);
            voices.Add(SynthLead(tense ? note : note - 12, 1f, when, seconds, tense ? 0.13f : 0.09f));
        }

        Amplify(guitar, tense ? RhythmDriveTense : RhythmDriveCalm, sampleRate);
        Amplify(lead, tense ? 6.5f : 3f, sampleRate);

        short[] synth = ToLoop(Synth.Render(new SfxPreset(name, voices) { Volume = 0.55f }, sampleRate), SafehouseBeats * beat, sampleRate);
        float[] mixed = new float[length];
        for (int i = 0; i < length; i++)
        {
            mixed[i] = synth[i] / 32768f * (tense ? 1f : 0.92f) + guitar[i] * (tense ? 0.27f : 0.2f) + lead[i] * (tense ? 0.28f : 0.3f);
        }

        // Brought to the score's levels (R35), so no mission is quieter than PLATFORM.
        return new ScoreTake(Master(mixed, tense ? ScoreTenseLevel : ScoreCalmLevel), DrumBeatShare(voices, beat, SafehouseBeats));
    }
}
