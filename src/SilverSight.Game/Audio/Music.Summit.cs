using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// SUMMIT's own theme. How it differs from every other (Gavin, 24 Dec 2026: "be careful with further
// tracks not to just use exact riff/feel as before levels"):
//   - It is in five: three beats and then two, every bar. Nothing else in the game is. The others are
//     in four, EMBASSY in three, SHIPYARD in a slow twelve.
//   - It is in B flat minor, a key none of the others uses.
//   - Calm, it is cold and high: a struck glass note falling through the chord like ice in a gutter, held
//     strings in bare fifths a long way under it, and wind. No bass moves; no drum.
//   - Hunted, the strings shake (the same fifths bowed fast), kettledrums take the three and the two, a
//     low string figure climbs a step every bar, as the road does, and the motif is on a trumpet.
// The game's motif comes in the fourth and fifth bars and again at the end, down a major third, each of
// its beats as written but laid across the five. Twelve bars at eighty-four. Ours; it quotes nobody's music.
public static partial class Music
{
    /// <summary>SUMMIT's theme while nobody is looking for you, and when they are.</summary>
    public const string SummitCalm = "music_summit_calm";

    /// <inheritdoc cref="SummitCalm"/>
    public const string SummitTense = "music_summit_tense";

    /// <summary>Beats a minute of SUMMIT's theme, and how many beats it is: twelve bars of five.</summary>
    public const float SummitTempo = 84f;

    /// <inheritdoc cref="SummitTempo"/>
    public const int SummitBeats = 60;

    // Each bar's chord: its root, and whether its third is minor. B flat minor, G flat, E flat minor, F; then B flat minor, D flat, G flat, F.
    private static readonly (int Root, bool Minor)[] SummitBars =
    [
        (46, true), (46, true), (42, false), (42, false), (39, true), (39, true),
        (41, false), (41, false), (46, true), (49, false), (42, false), (41, false),
    ];

    /// <inheritdoc cref="SummitCalm"/>
    public static short[] RenderSummitCalm(int sampleRate = Synth.DefaultSampleRate) => RenderSummit(SummitCalm, tense: false, sampleRate);

    /// <inheritdoc cref="SummitCalm"/>
    public static short[] RenderSummitTense(int sampleRate = Synth.DefaultSampleRate) => RenderSummit(SummitTense, tense: true, sampleRate);

    private static short[] RenderSummit(string name, bool tense, int sampleRate)
    {
        float beat = 60f / SummitTempo;
        List<SynthVoice> voices = [];

        // A struck glass: a sine with a partial well above it, gone almost at once.
        void Glass(int note, float atBeats, float volume)
        {
            float when = atBeats * beat;
            voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(note), Volume = volume, Delay = when, Attack = 0.001f, Decay = 0.5f, Sustain = 0.1f, Hold = 0.2f, Release = 0.7f });
            voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(note) * 3.01f, Volume = volume * 0.22f, Delay = when, Attack = 0.001f, Decay = 0.12f, Sustain = 0f, Hold = 0f, Release = 0.15f });
        }

        // A bowed string: a saw with the top off, slow to speak.
        void Bowed(int note, float atBeats, float beats, float volume, float attack = 0.3f)
        {
            float seconds = MathF.Max(0.05f, beats * beat - attack * 0.5f);
            voices.Add(new SynthVoice { Wave = Waveform.Saw, Frequency = Hertz(note), Volume = volume, Delay = atBeats * beat, Attack = attack, Decay = 0.1f, Sustain = 0.85f, Hold = seconds, Release = MathF.Min(0.5f, attack * 2f), Lowpass = tense ? 1500f : 900f, VibratoRate = 5.2f, VibratoDepth = 0.006f });
        }

        // A trumpet, for the tune when hunted: a narrow pulse, bright.
        void Trumpet(int note, float atBeats, float beats, float volume)
        {
            voices.Add(new SynthVoice { Wave = Waveform.Square, Frequency = Hertz(note), Duty = 0.2f, Volume = volume, Delay = atBeats * beat, Attack = 0.02f, Decay = 0.06f, Sustain = 0.8f, Hold = MathF.Max(0.08f, beats * beat - 0.06f), Release = 0.09f, Lowpass = 2600f, VibratoRate = 5.5f, VibratoDepth = 0.007f });
        }

        for (int bar = 0; bar < SummitBars.Length; bar++)
        {
            (int root, bool minor) = SummitBars[bar];
            float start = bar * 5f;
            int third = minor ? 3 : 4;

            // Wind: one long breath a bar, rising into the fourth beat.
            voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 3200f, Volume = tense ? 0.035f : 0.05f, Delay = start * beat, Attack = 3f * beat, Decay = 0.2f, Sustain = 0.6f, Hold = 0.6f * beat, Release = 1.3f * beat, Lowpass = 1300f });

            if (!tense)
            {
                // The strings: a bare fifth, held the whole bar, a long way down.
                Bowed(root, start, 5f, 0.07f, 0.6f);
                Bowed(root + 7, start, 5f, 0.05f, 0.6f);

                // The glass: down the chord on the three, and two more on the two.
                int[] fall = [root + 36 + 7, root + 36 + third, root + 36, root + 24 + 7, root + 24 + third];
                float[] when = [0f, 1f, 2f, 3f, 4f];
                for (int n = 0; n < fall.Length; n++)
                {
                    // Every other bar the last two are left out: the silence is part of it.
                    if (n >= 3 && bar % 2 == 1)
                    {
                        continue;
                    }

                    Glass(fall[n], start + when[n], n == 0 || n == 3 ? 0.085f : 0.06f);
                }

                continue;
            }

            // Hunted. The strings shake: the same fifth in quick strokes, four to a beat.
            for (int n = 0; n < 20; n++)
            {
                float accent = n % 4 == 0 ? 1f : 0.6f;
                Bowed(root + 12, start + n * 0.25f, 0.22f, 0.05f * accent, 0.012f);
                Bowed(root + 19, start + n * 0.25f, 0.22f, 0.035f * accent, 0.012f);
            }

            // Kettledrums on the three and the two: the root, the root, the fifth; the root, the fifth.
            (float At, int Note, float Volume)[] drums = [(0f, root - 12, 0.3f), (1f, root - 12, 0.16f), (2f, root - 5, 0.2f), (3f, root - 12, 0.28f), (4f, root - 5, 0.2f)];
            foreach ((float at, int note, float volume) in drums)
            {
                voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(note), Sweep = 0.82f, Volume = volume, Delay = (start + at) * beat, Attack = 0.002f, Decay = 0.22f, Sustain = 0.2f, Hold = 0.05f, Release = 0.25f });
                voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 500f, Volume = volume * 0.25f, Delay = (start + at) * beat, Attack = 0.001f, Decay = 0.04f, Sustain = 0f, Hold = 0f, Release = 0.03f, Lowpass = 700f });
            }

            // The climb: a low figure that goes up a step through the three and comes to rest on the two.
            int[] climb = [root, root + 2, root + third, root + 7, root + 5];
            for (int n = 0; n < climb.Length; n++)
            {
                voices.Add(new SynthVoice { Wave = Waveform.Square, Frequency = Hertz(climb[n]), Duty = 0.5f, Volume = 0.13f, Delay = (start + n) * beat, Attack = 0.01f, Decay = 0.1f, Sustain = 0.6f, Hold = 0.55f * beat, Release = 0.1f, Lowpass = 480f });
            }
        }

        // The tune: the game's motif, down a major third into B flat minor, over the fourth and fifth
        // bars and the last two. Calm it is on the glass, an octave up; hunted, on the trumpet.
        foreach (int from in (int[])[3, 10])
        {
            foreach ((int Note, float At, float For) played in Motif)
            {
                int note = played.Note - 4;
                float at = from * 5f + played.At * 1.25f;
                if (tense)
                {
                    Trumpet(note + 12, at, played.For * 1.25f, 0.1f);
                    Trumpet(note + 5, at, played.For * 1.25f, 0.045f);
                }
                else
                {
                    Glass(note + 12, at, 0.11f);
                    Bowed(note, at, played.For * 1.25f, 0.035f, 0.2f);
                }
            }
        }

        short[] synth = ToLoop(Synth.Render(new SfxPreset(name, voices) { Volume = tense ? 1f : 1.7f }, sampleRate), SummitBeats * beat, sampleRate);
        for (int i = 0; i < synth.Length; i++)
        {
            synth[i] = (short)(MathF.Tanh(synth[i] / 32768f * (tense ? 1.25f : 1.1f)) * 30000f);
        }

        return synth;
    }
}
