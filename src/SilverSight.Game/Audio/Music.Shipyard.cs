using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// SHIPYARD's own theme. How it differs from every other, since Gavin found them growing alike (24 Dec
// 2026: "be careful with further tracks not to just use exact riff/feel as before levels"):
//   - It is in compound time, twelve quavers to the bar, a slow swell like water against a quay. Every
//     other theme is in four but EMBASSY's waltz, which is three times its pace.
//   - It is in E minor. The others sit in D, A or G.
//   - It has no kit, no guitar, no organ and no whistle. Calm, it is a foghorn's two low notes, a ship's
//     bell, a bowed bass that leans on the two big beats of the bar, and rain ticking; the game's motif
//     comes once, drawn out to twice its length on a muted horn. BARRACKS broods too, but on brushes and
//     a vibraphone in a march's four; VIENNA is a heartbeat and a zither.
//   - Hunted, the same bars are hammered: a galloping pair of low drums (long-short, long-short), a struck
//     plate on the off-beats like a riveter, the bass in octaves on every beat, horns in fourths, and the
//     motif on the horn an octave up with a second horn a fourth under it.
// Sixteen bars at sixty-six dotted crotchets a minute. Ours; it quotes nobody's music.
public static partial class Music
{
    /// <summary>SHIPYARD's theme while nobody is looking for you, and when they are.</summary>
    public const string ShipyardCalm = "music_shipyard_calm";

    /// <inheritdoc cref="ShipyardCalm"/>
    public const string ShipyardTense = "music_shipyard_tense";

    /// <summary>Quavers a minute of SHIPYARD's theme (sixty-six dotted crotchets), and how many quavers it is: sixteen bars of twelve.</summary>
    public const float ShipyardTempo = 198f;

    /// <inheritdoc cref="ShipyardTempo"/>
    public const int ShipyardQuavers = 192;

    // Each bar's chord: its root, and whether its third is minor. E minor, C, A minor, B; then E minor, G, C, A minor, F sharp, B.
    private static readonly (int Root, bool Minor)[] ShipyardBars =
    [
        (40, true), (40, true), (36, false), (36, false), (45, true), (45, true), (35, false), (35, false),
        (40, true), (43, false), (36, false), (45, true), (42, true), (35, false), (40, true), (35, false),
    ];

    /// <inheritdoc cref="ShipyardCalm"/>
    public static short[] RenderShipyardCalm(int sampleRate = Synth.DefaultSampleRate) => RenderShipyard(ShipyardCalm, tense: false, sampleRate);

    /// <inheritdoc cref="ShipyardCalm"/>
    public static short[] RenderShipyardTense(int sampleRate = Synth.DefaultSampleRate) => RenderShipyard(ShipyardTense, tense: true, sampleRate);

    private static short[] RenderShipyard(string name, bool tense, int sampleRate)
    {
        float quaver = 60f / ShipyardTempo;
        List<SynthVoice> voices = [];

        // A muted horn: a narrow square wave with the top taken off and a slow tremble.
        void Horn(int note, float atQuavers, float quavers, float volume)
        {
            float when = atQuavers * quaver, seconds = MathF.Max(0.1f, quavers * quaver - 0.05f);
            voices.Add(new SynthVoice { Wave = Waveform.Square, Frequency = Hertz(note), Duty = 0.28f, Volume = volume, Delay = when, Attack = 0.05f, Decay = 0.08f, Sustain = 0.8f, Hold = seconds, Release = 0.12f, Lowpass = tense ? 1900f : 1200f, VibratoRate = 4.6f, VibratoDepth = 0.008f });
            voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(note), Volume = volume * 0.6f, Delay = when, Attack = 0.06f, Decay = 0.08f, Sustain = 0.85f, Hold = seconds, Release = 0.12f });
        }

        for (int bar = 0; bar < ShipyardBars.Length; bar++)
        {
            (int root, bool minor) = ShipyardBars[bar];
            float start = bar * 12f;
            int third = minor ? 3 : 4;

            // The foghorn: the root and the fifth under everything, swelling in over the first half of the bar.
            foreach ((int tone, float volume) in ((int, float)[])[(root, 0.16f), (root + 7, 0.07f)])
            {
                voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(tone), Volume = volume, Delay = start * quaver, Attack = 2.2f * quaver, Decay = 0.3f, Sustain = 0.8f, Hold = 7.5f * quaver, Release = 2f * quaver });
            }

            // The bowed bass: it leans on the two big beats of the bar. Hunted, octaves on all four.
            float[] pushes = tense ? [0f, 3f, 6f, 9f] : [0f, 6f];
            for (int n = 0; n < pushes.Length; n++)
            {
                int note = tense && n % 2 == 1 ? root + 12 : root;
                voices.Add(new SynthVoice { Wave = Waveform.Square, Frequency = Hertz(note), Duty = 0.5f, Volume = tense ? 0.2f : 0.13f, Delay = (start + pushes[n]) * quaver, Attack = tense ? 0.01f : 0.09f, Decay = 0.12f, Sustain = 0.6f, Hold = (tense ? 2f : 4f) * quaver, Release = 0.2f, Lowpass = tense ? 520f : 300f });
            }

            // Rain: a tick on every quaver, a shade louder on the beats.
            for (int n = 0; n < 12; n++)
            {
                voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 8000f, Volume = n % 3 == 0 ? 0.028f : 0.014f, Delay = (start + n) * quaver, Attack = 0.001f, Decay = 0.02f, Sustain = 0f, Hold = 0f, Release = 0.015f, Lowpass = 10000f });
            }

            // The ship's bell, once every other bar: a struck note with a sour partial over it.
            if (bar % 2 == 0)
            {
                voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(76), Volume = 0.07f, Delay = (start + 9f) * quaver, Attack = 0.001f, Decay = 0.5f, Sustain = 0.15f, Hold = 0.3f, Release = 0.9f });
                voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(76) * 2.76f, Volume = 0.03f, Delay = (start + 9f) * quaver, Attack = 0.001f, Decay = 0.25f, Sustain = 0f, Hold = 0f, Release = 0.3f });
            }

            if (!tense)
            {
                continue;
            }

            // The drums: a gallop, long-short on every beat, the long one lower.
            for (int beat = 0; beat < 4; beat++)
            {
                foreach ((float at, float pitch, float volume) in ((float, float, float)[])[(0f, 82f, 0.34f), (2f, 110f, 0.2f)])
                {
                    voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = pitch, Sweep = -0.35f, Volume = volume, Delay = (start + beat * 3f + at) * quaver, Attack = 0.001f, Decay = 0.11f, Sustain = 0f, Hold = 0f, Release = 0.07f });
                    voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 900f, Volume = volume * 0.35f, Delay = (start + beat * 3f + at) * quaver, Attack = 0.001f, Decay = 0.03f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 1400f });
                }
            }

            // The riveter: a struck plate on the quaver after the second and fourth beats.
            foreach (float at in (float[])[4f, 10f])
            {
                voices.Add(new SynthVoice { Wave = Waveform.Square, Frequency = 1480f, Duty = 0.3f, Volume = 0.07f, Delay = (start + at) * quaver, Attack = 0.0005f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.05f, Lowpass = 4200f });
                voices.Add(new SynthVoice { Wave = Waveform.Square, Frequency = 2217f, Duty = 0.4f, Volume = 0.04f, Delay = (start + at) * quaver, Attack = 0.0005f, Decay = 0.09f, Sustain = 0f, Hold = 0f, Release = 0.08f, Lowpass = 5200f });
            }

            // Horns in fourths, held across the second half of the bar.
            Horn(root + 12 + third, start + 6f, 5f, 0.05f);
            Horn(root + 12 + third + 5, start + 6f, 5f, 0.04f);
        }

        // The tune: the game's motif on the muted horn, each of its beats drawn out to a dotted crotchet,
        // over the seventh and eighth bars and again over the last two; up a tone, in E minor.
        foreach (int from in (int[])[6, 14])
        {
            foreach ((int Note, float At, float For) played in Motif)
            {
                int note = played.Note + 2 + (tense ? 12 : 0);
                Horn(note, from * 12f + played.At * 3f, played.For * 3f, tense ? 0.11f : 0.12f);
                if (tense)
                {
                    Horn(note - 5, from * 12f + played.At * 3f, played.For * 3f, 0.05f);
                }
            }
        }

        // The answer, in the third and eleventh bars: the foghorn's call, two long notes falling a minor third.
        foreach (int bar in (int[])[2, 10])
        {
            int root = ShipyardBars[bar].Root + 24;
            Horn(root + 7, bar * 12f + 3f, 4f, 0.07f);
            Horn(root + 4, bar * 12f + 7.5f, 4.5f, 0.07f);
        }

        short[] synth = ToLoop(Synth.Render(new SfxPreset(name, voices) { Volume = 0.6f }, sampleRate), ShipyardQuavers * quaver, sampleRate);
        for (int i = 0; i < synth.Length; i++)
        {
            synth[i] = (short)(MathF.Tanh(synth[i] / 32768f * (tense ? 1.25f : 1.1f)) * 30000f);
        }

        return synth;
    }
}
