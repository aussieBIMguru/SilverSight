using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// TOWER's own theme. How it differs from every other (Gavin, 24 Dec 2026: "be careful with further
// tracks not to just use exact riff/feel as before levels"):
//   - It is in five: five crotchets to the bar, counted three and two. Nothing else is. The others are in
//     four, but for EMBASSY's waltz and SHIPYARD's slow twelve.
//   - It is in F minor. The others sit in D, A, G or E.
//   - Calm, it is an empty office at two in the morning: an electric piano's chords, held, with the top
//     note rung again on the fourth beat; a plucked bass that walks the three and then the two; a clock.
//     No drums at all. The game's motif comes once, on a muted trumpet, stretched across two bars of five.
//   - Hunted, the same bars run downstairs: the bass plays all ten quavers, a closed cymbal chatters in
//     semiquavers with the accent moving, a rim knock answers on the fourth beat, the piano stabs off the
//     beat, and the trumpet takes the motif an octave up with a second one a third under it.
// Sixteen bars at a hundred and twelve. Ours; it quotes nobody's music.
public static partial class Music
{
    /// <summary>TOWER's theme while nobody is looking for you, and when they are.</summary>
    public const string TowerCalm = "music_tower_calm";

    /// <inheritdoc cref="TowerCalm"/>
    public const string TowerTense = "music_tower_tense";

    /// <summary>Beats a minute of TOWER's theme, and how many beats it is: sixteen bars of five.</summary>
    public const float TowerTempo = 112f;

    /// <inheritdoc cref="TowerTempo"/>
    public const int TowerBeats = 80;

    // Each bar's chord: its root, and whether its third is minor. F minor, D flat, B flat minor, C; then F minor, A flat, D flat, G, C.
    private static readonly (int Root, bool Minor)[] TowerBars =
    [
        (41, true), (41, true), (37, false), (37, false), (46, true), (46, true), (36, false), (36, false),
        (41, true), (44, false), (37, false), (46, true), (43, true), (36, false), (41, true), (36, false),
    ];

    /// <inheritdoc cref="TowerCalm"/>
    public static short[] RenderTowerCalm(int sampleRate = Synth.DefaultSampleRate) => RenderTower(TowerCalm, tense: false, sampleRate);

    /// <inheritdoc cref="TowerCalm"/>
    public static short[] RenderTowerTense(int sampleRate = Synth.DefaultSampleRate) => RenderTower(TowerTense, tense: true, sampleRate);

    private static short[] RenderTower(string name, bool tense, int sampleRate)
    {
        float beat = 60f / TowerTempo;
        List<SynthVoice> voices = [];

        // An electric piano: a sine with a bell of a partial over it that dies at once.
        void Piano(int note, float atBeats, float beats, float volume)
        {
            float when = atBeats * beat, seconds = MathF.Max(0.05f, beats * beat);
            voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(note), Volume = volume, Delay = when, Attack = 0.004f, Decay = 0.5f, Sustain = 0.35f, Hold = seconds, Release = 0.35f, VibratoRate = 5.2f, VibratoDepth = 0.004f });
            voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(note) * 4f, Volume = volume * 0.22f, Delay = when, Attack = 0.001f, Decay = 0.09f, Sustain = 0f, Hold = 0f, Release = 0.05f });
        }

        // A muted trumpet: a thin pulse, pinched.
        void Trumpet(int note, float atBeats, float beats, float volume)
        {
            float when = atBeats * beat, seconds = MathF.Max(0.08f, beats * beat - 0.04f);
            voices.Add(new SynthVoice { Wave = Waveform.Square, Frequency = Hertz(note), Duty = 0.16f, Volume = volume, Delay = when, Attack = 0.03f, Decay = 0.06f, Sustain = 0.8f, Hold = seconds, Release = 0.1f, Lowpass = tense ? 2600f : 1700f, VibratoRate = 5.5f, VibratoDepth = 0.007f });
        }

        for (int bar = 0; bar < TowerBars.Length; bar++)
        {
            (int root, bool minor) = TowerBars[bar];
            float start = bar * 5f;
            int third = minor ? 3 : 4;
            int[] chord = [root + 12, root + 12 + third, root + 19, root + 24 + (minor ? 2 : 4)];

            if (tense)
            {
                // Stabs off the beat: after one, after three, after four.
                foreach (float at in (float[])[0.5f, 2.5f, 3.5f])
                {
                    foreach (int note in chord)
                    {
                        Piano(note, start + at, 0.2f, 0.055f);
                    }
                }
            }
            else
            {
                // Held, and the top note rung again where the two begins.
                foreach (int note in chord)
                {
                    Piano(note, start, 2.6f, 0.06f);
                }

                Piano(chord[3], start + 3f, 1.6f, 0.07f);
            }

            // The bass: plucked. Calm, it walks three and two; hunted, every quaver, the fifth on the off-beats.
            float[] steps = tense ? [0f, 0.5f, 1f, 1.5f, 2f, 2.5f, 3f, 3.5f, 4f, 4.5f] : [0f, 1f, 2f, 3f, 4f];
            for (int n = 0; n < steps.Length; n++)
            {
                int note = tense ? (n % 2 == 1 ? root + 7 : n == 6 ? root + 12 : root) : n switch { 1 => root + third, 2 => root + 7, 3 => root + 12, 4 => root + 7, _ => root };
                voices.Add(new SynthVoice { Wave = Waveform.Triangle, Frequency = Hertz(note), Volume = tense ? 0.3f : 0.24f, Delay = (start + steps[n]) * beat, Attack = 0.003f, Decay = 0.16f, Sustain = 0.25f, Hold = tense ? 0.05f : 0.16f, Release = 0.12f, Lowpass = 700f });
            }

            // The clock: a dry tick on every beat, the one a shade lower.
            for (int n = 0; n < 5 && !tense; n++)
            {
                voices.Add(new SynthVoice { Wave = Waveform.Square, Frequency = n == 0 ? 1500f : 2100f, Duty = 0.5f, Volume = 0.018f, Delay = (start + n) * beat, Attack = 0.0005f, Decay = 0.012f, Sustain = 0f, Hold = 0f, Release = 0.01f, Lowpass = 5000f });
            }

            if (!tense)
            {
                continue;
            }

            // A closed cymbal in semiquavers; the accent falls on one, on three, and on the quaver before four.
            for (int n = 0; n < 20; n++)
            {
                bool accent = n is 0 or 8 or 14;
                voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 9500f, Volume = accent ? 0.07f : 0.03f, Delay = (start + n * 0.25f) * beat, Attack = 0.0005f, Decay = 0.02f, Sustain = 0f, Hold = 0f, Release = 0.015f, Lowpass = 11000f });
            }

            // A low drum on one and on the quaver after two; a rim knock on four.
            foreach ((float at, float volume) in ((float, float)[])[(0f, 0.36f), (2.5f, 0.26f)])
            {
                voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = 74f, Sweep = 0.55f, Volume = volume, Delay = (start + at) * beat, Attack = 0.001f, Decay = 0.12f, Sustain = 0f, Hold = 0f, Release = 0.06f });
            }

            voices.Add(new SynthVoice { Wave = Waveform.Square, Frequency = 820f, Duty = 0.3f, Volume = 0.09f, Delay = (start + 3f) * beat, Attack = 0.0005f, Decay = 0.03f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 3200f });
        }

        // The tune: the game's motif on the trumpet over the seventh and eighth bars and again over the
        // last two, its eight beats stretched to ten; up a minor third, in F minor.
        foreach (int from in (int[])[6, 14])
        {
            foreach ((int Note, float At, float For) played in Motif)
            {
                int note = played.Note + 3 + (tense ? 12 : 0);
                Trumpet(note, from * 5f + played.At * 1.25f, played.For * 1.25f, tense ? 0.1f : 0.09f);
                if (tense)
                {
                    Trumpet(note - 3, from * 5f + played.At * 1.25f, played.For * 1.25f, 0.045f);
                }
            }
        }

        // The answer, in the third and eleventh bars: three notes climbing on the piano, and one left hanging.
        foreach (int bar in (int[])[2, 10])
        {
            int root = TowerBars[bar].Root + 36;
            Piano(root, bar * 5f + 1f, 0.5f, 0.07f);
            Piano(root + 4, bar * 5f + 1.5f, 0.5f, 0.07f);
            Piano(root + 7, bar * 5f + 2f, 1f, 0.07f);
            Piano(root + 11, bar * 5f + 3f, 2f, 0.08f);
        }

        short[] synth = ToLoop(Synth.Render(new SfxPreset(name, voices) { Volume = 0.6f }, sampleRate), TowerBeats * beat, sampleRate);
        for (int i = 0; i < synth.Length; i++)
        {
            synth[i] = (short)(MathF.Tanh(synth[i] / 32768f * (tense ? 1.25f : 1.1f)) * 30000f);
        }

        return synth;
    }
}
