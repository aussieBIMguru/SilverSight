using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// JUNGLE's own theme. How it differs from the rest (Gavin, 24 Dec 2026: "be careful with further tracks
// not to just use exact riff/feel as before"): it is the only one in compound time, six quavers to the
// bar in two swaying beats, where every other theme is in four (ARCHIVE swings its four; this has no
// four to swing). It sits on E, a key none of the others use, and on a single drone with the flat
// second above it and not on a round of chords. Nothing in it is a kit, a guitar, an organ or strings:
// it is log drums in three pitches, a marimba going round a five-note figure against the six (so the
// two only meet every five bars), a low reed drone, and a breathy wooden flute. The game's motif is
// played once in twelve bars, on the flute, at half the pace the other themes take it and with long
// gaps, as something heard across water.
// When they are looking for you, which here is also the assault, the same twelve bars are a war band:
// the log drums play every quaver with the accents moved to make three in the bar against the
// marimba's two, a deep drum marks each beat, low brass holds the drone in fifths and stabs the flat
// second, and the motif is given to brass in octaves, twice, at full pace. Ours; it quotes nobody.
public static partial class Music
{
    /// <summary>JUNGLE's theme while nobody is looking for you, and when they are.</summary>
    public const string JungleCalm = "music_jungle_calm";

    /// <inheritdoc cref="JungleCalm"/>
    public const string JungleTense = "music_jungle_tense";

    /// <summary>Dotted beats a minute of JUNGLE's theme (two to the bar), and how many quavers it is: twelve bars of six.</summary>
    public const float JungleTempo = 84f;

    /// <inheritdoc cref="JungleTempo"/>
    public const int JungleQuavers = 72;

    /// <summary>The note the whole of it hangs on: E below the bass stave.</summary>
    private const int JungleDrone = 40;

    /// <inheritdoc cref="JungleCalm"/>
    public static short[] RenderJungleCalm(int sampleRate = Synth.DefaultSampleRate) => RenderJungle(JungleCalm, tense: false, sampleRate);

    /// <inheritdoc cref="JungleCalm"/>
    public static short[] RenderJungleTense(int sampleRate = Synth.DefaultSampleRate) => RenderJungle(JungleTense, tense: true, sampleRate);

    private static short[] RenderJungle(string name, bool tense, int sampleRate)
    {
        // A quaver is a third of a dotted beat.
        float quaver = 60f / JungleTempo / 3f;
        List<SynthVoice> voices = [];

        void LogDrum(float at, int pitch, float volume)
        {
            // A struck hollow log: a sine that drops a little as it is hit, and the knock of the stick.
            float hertz = pitch switch { 0 => 98f, 1 => 131f, _ => 174f };
            voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = hertz, Sweep = -0.12f, Volume = volume, Delay = at, Attack = 0.001f, Decay = 0.11f, Sustain = 0f, Hold = 0f, Release = 0.07f });
            voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 900f, Volume = volume * 0.25f, Delay = at, Attack = 0.0005f, Decay = 0.012f, Sustain = 0f, Hold = 0f, Release = 0.01f, Lowpass = 1800f });
        }

        void Marimba(int note, float at, float volume)
        {
            voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(note), Volume = volume, Delay = at, Attack = 0.001f, Decay = 0.16f, Sustain = 0f, Hold = 0f, Release = 0.12f });
            voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(note) * 4f, Volume = volume * 0.18f, Delay = at, Attack = 0.001f, Decay = 0.04f, Sustain = 0f, Hold = 0f, Release = 0.03f });
        }

        void Flute(int note, float at, float seconds, float volume)
        {
            voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(note), Volume = volume, Delay = at, Attack = 0.09f, Decay = 0.1f, Sustain = 0.8f, Hold = MathF.Max(0.1f, seconds - 0.2f), Release = 0.25f, VibratoRate = 4.6f, VibratoDepth = 0.01f });
            voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = Hertz(note) * 2f, Volume = volume * 0.3f, Delay = at, Attack = 0.03f, Decay = 0.12f, Sustain = 0.4f, Hold = MathF.Max(0.05f, seconds * 0.5f), Release = 0.2f, Lowpass = 3800f });
        }

        // The marimba's five notes: the drone's fifth, the flat second over it, the fourth, and back.
        int[] round = [JungleDrone + 19, JungleDrone + 25, JungleDrone + 24, JungleDrone + 17, JungleDrone + 22];
        for (int bar = 0; bar < JungleQuavers / 6; bar++)
        {
            float start = bar * 6 * quaver;

            // The drone: a reed, held a bar at a time so the loop has no seam in it. Tense, low brass
            // takes it in fifths.
            voices.Add(new SynthVoice { Wave = Waveform.Saw, Frequency = Hertz(JungleDrone), Volume = tense ? 0.1f : 0.075f, Delay = start, Attack = 0.25f, Decay = 0.2f, Sustain = 0.9f, Hold = 6 * quaver - 0.5f, Release = 0.3f, Lowpass = tense ? 520f : 300f, VibratoRate = 0.7f, VibratoDepth = 0.01f });
            if (tense)
            {
                voices.Add(Horn(JungleDrone + 7, start, 6 * quaver, 0.07f));
                voices.Add(Horn(JungleDrone + 12, start, 6 * quaver, 0.05f));

                // The stab on the flat second, on the last quaver of every other bar, falling back onto the drone.
                if (bar % 2 == 1)
                {
                    voices.Add(Horn(JungleDrone + 25, start + 5 * quaver, quaver * 0.9f, 0.13f));
                    voices.Add(Horn(JungleDrone + 13, start + 5 * quaver, quaver * 0.9f, 0.11f));
                }
            }

            for (int n = 0; n < 6; n++)
            {
                float at = start + n * quaver;
                if (tense)
                {
                    // Every quaver, the accents every two: three in the bar, across the bar's own two.
                    LogDrum(at, n % 2 == 0 ? 1 : 2, n % 2 == 0 ? 0.3f : 0.14f);
                    if (n % 3 == 0)
                    {
                        // The deep drum on each of the bar's two beats.
                        voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = 62f, Sweep = -0.3f, Volume = 0.5f, Delay = at, Attack = 0.001f, Decay = 0.2f, Sustain = 0f, Hold = 0f, Release = 0.12f });
                    }
                }
                else if (n is 0 or 3 || (n == 5 && bar % 2 == 1) || (n == 2 && bar % 4 == 2))
                {
                    // Calm: the two beats, and a pick-up now and then, on logs of different pitch.
                    LogDrum(at, n == 0 ? 0 : n == 3 ? 1 : 2, n == 0 ? 0.26f : 0.17f);
                }

                // The marimba goes round its five against the bar's six.
                int step = bar * 6 + n;
                if (tense || n % 2 == 0 || step % 5 == 0)
                {
                    Marimba(round[step % round.Length], at, tense ? 0.07f : 0.085f);
                }
            }
        }

        // The tune. Calm: the motif once, on the flute, from the fifth bar, a quaver of the motif to a
        // dotted beat here, so it lasts four bars and the rest is drums and air. Tense: on brass in
        // octaves from the third bar and again from the ninth, a quaver to a quaver and a half.
        if (tense)
        {
            foreach (int bar in (int[])[2, 8])
            {
                foreach ((int note, float at, float held) in Motif)
                {
                    float when = (bar * 6 + at * 1.5f) * quaver, seconds = held * 1.5f * quaver;
                    voices.Add(Horn(note + 2 - 12, when, seconds, 0.15f));
                    voices.Add(Horn(note + 2, when, seconds, 0.1f));
                }
            }
        }
        else
        {
            foreach ((int note, float at, float held) in Motif)
            {
                Flute(note + 2 + 12, (4 * 6 + at * 3f) * quaver, held * 3f * quaver, 0.12f);
            }

            // And two calls answering it in the last bars: the fifth falling to the flat second, and home.
            Flute(JungleDrone + 43, (9 * 6 + 3) * quaver, 3 * quaver, 0.07f);
            Flute(JungleDrone + 37, (10 * 6) * quaver, 4 * quaver, 0.08f);
            Flute(JungleDrone + 36, (11 * 6) * quaver, 4.5f * quaver, 0.07f);
        }

        return ToLoop(Synth.Render(new SfxPreset(name, voices) { Volume = tense ? 0.6f : 0.55f }, sampleRate), JungleQuavers * quaver, sampleRate);
    }
}
