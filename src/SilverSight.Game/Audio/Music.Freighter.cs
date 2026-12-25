using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// FREIGHTER's own theme. How it differs from the rest (Gavin, 24 Dec 2026: "be careful with further
// tracks not to just use exact riff/feel as before"):
//   - It is in seven: seven quavers to the bar, counted two, two and three, so every bar lurches and
//     comes up late, as a deck does in a head sea. Nothing else in the game is in seven. SHIPYARD, the
//     other tune with water in it, rolls evenly in twelve; CAVES and SUMMIT are in five.
//   - It is in C minor, which no other theme uses, and its chords are the motif's own three moved there
//     (C minor, A flat, G) with F minor and B flat for the turn.
//   - Its voice is a squeezebox: pairs of reeds a hair apart, breathed in on one half of the bar and out
//     on the other. Under it, quiet, is the ship: an engine's thump on the first of each group, and a
//     wire singing in the wind, high up, that never settles on a note of the chord. The game's motif comes
//     once in the sixteen bars, on the reeds, a tone down from where it is written and drawn out over two
//     bars of seven.
//   - Hunted, the same bars are stamped: a deep drum on the first of each group and a crack on the sixth
//     quaver, the bass running root, root, fifth against the seven, the reeds stabbing the off-quavers, a
//     bell struck hard at the top of every fourth bar, and the motif twice on brass in octaves.
// Sixteen bars of seven at two hundred and ten quavers a minute: thirty-two seconds. Ours; it quotes nobody.
public static partial class Music
{
    /// <summary>FREIGHTER's theme while nobody is looking for you, and when they are.</summary>
    public const string FreighterCalm = "music_freighter_calm";

    /// <inheritdoc cref="FreighterCalm"/>
    public const string FreighterTense = "music_freighter_tense";

    /// <summary>Quavers a minute of FREIGHTER's theme, and how many quavers it is: sixteen bars of seven.</summary>
    public const float FreighterTempo = 210f;

    /// <inheritdoc cref="FreighterTempo"/>
    public const int FreighterQuavers = 112;

    /// <summary>How far the motif is moved to sit in C minor: down a tone.</summary>
    private const int FreighterShift = -2;

    // Each bar's chord: its root, and whether its third is minor. C minor, A flat and G as the motif has
    // them; then F minor, E flat and B flat for the turn home.
    private static readonly (int Root, bool Minor)[] FreighterBars =
    [
        (36, true), (36, true), (44, false), (43, false), (36, true), (41, true), (44, false), (43, false),
        (36, true), (36, true), (39, false), (41, true), (44, false), (46, false), (43, false), (36, true),
    ];

    /// <inheritdoc cref="FreighterCalm"/>
    public static short[] RenderFreighterCalm(int sampleRate = Synth.DefaultSampleRate) => RenderFreighter(FreighterCalm, tense: false, sampleRate);

    /// <inheritdoc cref="FreighterCalm"/>
    public static short[] RenderFreighterTense(int sampleRate = Synth.DefaultSampleRate) => RenderFreighter(FreighterTense, tense: true, sampleRate);

    private static short[] RenderFreighter(string name, bool tense, int sampleRate)
    {
        float quaver = 60f / FreighterTempo;
        List<SynthVoice> voices = [];

        // A squeezebox note: two reeds a hair apart, with the bellows' slow swell on them.
        void Reed(int note, float atQuavers, float quavers, float volume, float attack = 0.06f)
        {
            float when = atQuavers * quaver, seconds = MathF.Max(0.06f, quavers * quaver - attack);
            foreach (float detune in (float[])[0.996f, 1.004f])
            {
                voices.Add(new SynthVoice
                {
                    Wave = Waveform.Square, Frequency = Hertz(note) * detune, Duty = 0.36f, Volume = volume, Delay = when, Attack = attack, Decay = 0.08f, Sustain = 0.8f,
                    Hold = seconds, Release = 0.09f, Lowpass = tense ? 2100f : 1500f, VibratoRate = 3.2f, VibratoDepth = 0.003f,
                });
            }
        }

        void Drum(float atQuavers, float hertz, float volume)
        {
            float when = atQuavers * quaver;
            voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = hertz, Sweep = 0.55f, Volume = volume, Delay = when, Attack = 0.001f, Decay = 0.16f, Sustain = 0f, Hold = 0f, Release = 0.08f });
            voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 600f, Volume = volume * 0.18f, Delay = when, Attack = 0.001f, Decay = 0.02f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 900f });
        }

        // Where each group of the bar begins: two, two and three.
        float[] groups = [0f, 2f, 4f];
        for (int bar = 0; bar < FreighterBars.Length; bar++)
        {
            (int root, bool minor) = FreighterBars[bar];
            float start = bar * 7f;
            int third = minor ? 3 : 4;

            if (tense)
            {
                // The stamp: a deep drum on each group, lighter on the second, and a crack on the sixth quaver.
                Drum(start, 62f, 0.7f);
                Drum(start + 2f, 74f, 0.42f);
                Drum(start + 4f, 62f, 0.6f);
                voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 5000f, Volume = 0.34f, Delay = (start + 5f) * quaver, Attack = 0.001f, Decay = 0.09f, Sustain = 0f, Hold = 0f, Release = 0.04f, Lowpass = 3400f });
                for (int tick = 0; tick < 7; tick++)
                {
                    voices.Add(Brush((start + tick) * quaver, tick is 0 or 2 or 4 ? 0.02f : 0.045f));
                }

                // The bass: root, root, fifth, round and round, so it turns against the seven.
                for (int tick = 0; tick < 7; tick++)
                {
                    int note = (bar * 7 + tick) % 3 == 2 ? root + 7 : root;
                    voices.Add(new SynthVoice
                    {
                        Wave = Waveform.Saw, Frequency = Hertz(note), Volume = tick is 0 or 4 ? 0.38f : 0.27f, Delay = (start + tick) * quaver, Attack = 0.004f, Decay = 0.07f, Sustain = 0.5f,
                        Hold = 0.5f * quaver, Release = 0.04f, Lowpass = 520f,
                    });
                }

                // The reeds, stabbed on the quavers between the drums.
                foreach (float at in (float[])[1f, 3f, 5f, 6f])
                {
                    Reed(root + 12, start + at, 0.5f, 0.06f, attack: 0.008f);
                    Reed(root + 12 + third, start + at, 0.5f, 0.05f, attack: 0.008f);
                    Reed(root + 19, start + at, 0.5f, 0.05f, attack: 0.008f);
                }

                if (bar % 4 == 0)
                {
                    voices.Add(Bell(root + 36, start * quaver, 4f * quaver, 0.16f));
                    voices.Add(Bell(root + 43, start * quaver, 4f * quaver, 0.08f));
                }
            }
            else
            {
                // The engine, a long way under your feet: a thump on the first of each group, the third the least.
                for (int group = 0; group < groups.Length; group++)
                {
                    Drum(start + groups[group], 48f, group == 0 ? 0.36f : group == 1 ? 0.22f : 0.28f);
                }

                // The squeezebox, breathed in over the two twos and out over the three.
                Reed(root + 12, start, 3.8f, 0.05f, attack: 0.18f);
                Reed(root + 19, start, 3.8f, 0.04f, attack: 0.18f);
                Reed(root + 12 + third, start + 4f, 2.8f, 0.045f, attack: 0.14f);
                Reed(root + 24, start + 4f, 2.8f, 0.03f, attack: 0.14f);
                voices.Add(Bass(root, start * quaver, 3.6f * quaver, 0.3f));
                voices.Add(Bass(root + 7, (start + 4f) * quaver, 2.6f * quaver, 0.2f));

                // The wire in the wind: one long high note every other bar, sliding, never on the chord.
                if (bar % 2 == 1)
                {
                    voices.Add(new SynthVoice
                    {
                        Wave = Waveform.Sine, Frequency = Hertz(root + 49 + bar % 3), Sweep = bar % 4 == 1 ? 1.06f : 0.95f, Volume = 0.035f, Delay = (start + 1f) * quaver, Attack = 0.5f, Decay = 0.3f,
                        Sustain = 0.7f, Hold = 4f * quaver, Release = 0.6f, VibratoRate = 6.5f, VibratoDepth = 0.012f,
                    });
                }
            }
        }

        // The tune: the game's motif, a tone down, each of its beats a quaver and three quarters long, so
        // its two halves take a bar of seven each. Quiet: once, on the reeds, from the fifth bar. Hunted:
        // on brass in octaves from the third bar and the eleventh.
        const float stretch = 1.75f;
        foreach (int bar in tense ? (int[])[2, 10] : [4])
        {
            foreach ((int note, float at, float held) in Motif)
            {
                float when = bar * 7f + at * stretch, quavers = held * stretch;
                if (tense)
                {
                    voices.Add(Horn(note + FreighterShift, when * quaver, quavers * quaver, 0.17f));
                    voices.Add(Horn(note + FreighterShift - 12, when * quaver, quavers * quaver, 0.13f));
                }
                else
                {
                    Reed(note + FreighterShift + 12, when, quavers, 0.075f, attack: 0.05f);
                }
            }
        }

        SfxPreset preset = new(name, voices) { Volume = tense ? 0.6f : 0.56f, TailSeconds = tense ? 0.35f : 0.8f, TailAmount = tense ? 0.2f : 0.35f };
        return ToLoop(Synth.Render(preset, sampleRate), FreighterQuavers * quaver, sampleRate);
    }
}
