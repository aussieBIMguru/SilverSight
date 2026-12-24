using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// CAVES' own theme. How it differs from the rest (Gavin, 24 Dec 2026: "be careful with further tracks
// not to just use exact riff/feel as before"): it is the only one with five beats in the bar, counted
// three and two, and the slowest of them. It sits on F sharp, which no other theme uses, and its
// harmony is the tritone over that note and a cluster of whole tones, not a round of chords and not
// JUNGLE's flat second. Nothing in it is a kit, a guitar, a marimba or a horn section while it is quiet:
// it is a slow double thump like a pulse heard under water, single drops of water that each come back
// twice off the rock, struck glass, and the game's motif once in twelve bars on a bowed glass tone, at
// less than half the pace any other theme takes it, a third higher than it is written.
// When they are after you the same twelve bars are a pursuit in five: deep drums on the one and the
// four with the rest of the bar filled in, a bass that goes root, root, tritone in half-beats, strings
// shaking on the open fifth, a cymbal wash at the top of every other bar, and the motif on low brass in
// octaves twice over. The whole thing is played into a long echo. Ours; it quotes nobody.
public static partial class Music
{
    /// <summary>CAVES' theme while nobody is looking for you, and when they are.</summary>
    public const string CavesCalm = "music_caves_calm";

    /// <inheritdoc cref="CavesCalm"/>
    public const string CavesTense = "music_caves_tense";

    /// <summary>Beats a minute of CAVES' theme, and how many beats it is: twelve bars of five.</summary>
    public const float CavesTempo = 76f;

    /// <inheritdoc cref="CavesTempo"/>
    public const int CavesBeats = 60;

    /// <summary>The note the whole of it hangs on: F sharp below the bass stave.</summary>
    private const int CavesRoot = 42;

    /// <summary>How far the motif is moved up to sit on that note: a major third.</summary>
    private const int CavesShift = 4;

    /// <inheritdoc cref="CavesCalm"/>
    public static short[] RenderCavesCalm(int sampleRate = Synth.DefaultSampleRate) => RenderCaves(CavesCalm, tense: false, sampleRate);

    /// <inheritdoc cref="CavesCalm"/>
    public static short[] RenderCavesTense(int sampleRate = Synth.DefaultSampleRate) => RenderCaves(CavesTense, tense: true, sampleRate);

    private static short[] RenderCaves(string name, bool tense, int sampleRate)
    {
        float beat = 60f / CavesTempo;
        List<SynthVoice> voices = [];

        void Drop(int note, float at, float volume)
        {
            // A drop of water: a short tone that rises as it lands, and comes back twice off the rock, each time fainter and duller.
            for (int echo = 0; echo < 3; echo++)
            {
                voices.Add(new SynthVoice
                {
                    Wave = Waveform.Sine, Frequency = Hertz(note), Sweep = 1.22f, Volume = volume * (echo == 0 ? 1f : echo == 1 ? 0.42f : 0.2f), Delay = at + echo * 0.37f * beat,
                    Attack = 0.001f, Decay = 0.07f, Sustain = 0f, Hold = 0f, Release = 0.05f, Lowpass = echo == 0 ? 0f : 2600f - echo * 700f,
                });
            }
        }

        void Glass(int note, float at, float seconds, float volume)
        {
            // A bowed glass: it comes in slowly, with the octave and a little air over it.
            voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(note), Volume = volume, Delay = at, Attack = 0.22f, Decay = 0.2f, Sustain = 0.85f, Hold = MathF.Max(0.1f, seconds - 0.4f), Release = 0.5f, VibratoRate = 3.1f, VibratoDepth = 0.004f });
            voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(note + 12) * 1.003f, Volume = volume * 0.3f, Delay = at + 0.05f, Attack = 0.3f, Decay = 0.2f, Sustain = 0.7f, Hold = MathF.Max(0.1f, seconds - 0.5f), Release = 0.5f });
        }

        void Drum(float at, float hertz, float volume)
        {
            voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = hertz, Sweep = 0.6f, Volume = volume, Delay = at, Attack = 0.001f, Decay = 0.2f, Sustain = 0f, Hold = 0f, Release = 0.12f });
            voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 700f, Volume = volume * 0.2f, Delay = at, Attack = 0.001f, Decay = 0.02f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 1100f });
        }

        // Where the drops fall in each bar, in beats, and on which note above the root: never the same bar twice running.
        (float At, int Over)[][] drops =
        [
            [(0.5f, 43), (3.25f, 38)], [(2f, 48)], [(1.25f, 36), (4.5f, 43)], [(3f, 50)],
        ];

        // The struck glass: a cluster of whole tones over the root, one note of it at a time.
        int[] cluster = [CavesRoot + 24, CavesRoot + 26, CavesRoot + 30, CavesRoot + 32];
        for (int bar = 0; bar < CavesBeats / 5; bar++)
        {
            float start = bar * 5f * beat;
            if (tense)
            {
                // Three and two: the deep drum on the one and the four, lighter strokes on the rest, and
                // a run into the next bar at the end of every fourth.
                Drum(start, 58f, 0.62f);
                Drum(start + 3f * beat, 58f, 0.55f);
                foreach (float at in (float[])[1f, 2f, 2.5f, 4f, 4.5f])
                {
                    Drum(start + at * beat, at % 1f == 0f ? 92f : 118f, at % 1f == 0f ? 0.3f : 0.18f);
                }

                if (bar % 4 == 3)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        Drum(start + (4f + i * 0.25f) * beat, 130f - i * 16f, 0.34f);
                    }
                }

                // The bass, in half-beats: root, root, tritone, and round again, so it turns against the five.
                for (int half = 0; half < 10; half++)
                {
                    int note = (bar * 10 + half) % 3 == 2 ? CavesRoot - 12 + 6 : CavesRoot - 12;
                    voices.Add(new SynthVoice { Wave = Waveform.Saw, Frequency = Hertz(note), Volume = half % 2 == 0 ? 0.34f : 0.24f, Delay = start + half * 0.5f * beat, Attack = 0.004f, Decay = 0.08f, Sustain = 0.5f, Hold = 0.2f * beat, Release = 0.05f, Lowpass = 480f });
                }

                // Strings shaking on the open fifth: four strokes to the beat, very short.
                for (int stroke = 0; stroke < 20; stroke++)
                {
                    foreach (int over in (int[])[12, 19])
                    {
                        voices.Add(new SynthVoice { Wave = Waveform.Saw, Frequency = Hertz(CavesRoot + over), Volume = stroke % 4 == 0 ? 0.06f : 0.04f, Delay = start + stroke * 0.25f * beat, Attack = 0.01f, Decay = 0.03f, Sustain = 0.6f, Hold = 0.08f * beat, Release = 0.04f, Lowpass = 1700f });
                    }
                }

                if (bar % 2 == 0)
                {
                    voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 9000f, Volume = 0.1f, Delay = start, Attack = 0.004f, Decay = 0.5f, Sustain = 0.15f, Hold = 0.3f, Release = 0.9f, Lowpass = 6000f });
                }
            }
            else
            {
                // The pulse: two soft thumps close together at the top of the bar, and nothing else low.
                Drum(start, 46f, 0.42f);
                Drum(start + 0.42f * beat, 44f, 0.26f);
                foreach ((float at, int over) in drops[bar % drops.Length])
                {
                    Drop(CavesRoot + over, start + at * beat, 0.11f);
                }

                // One note of the cluster every other bar, struck and left.
                if (bar % 2 == 1)
                {
                    voices.Add(Bell(cluster[bar / 2 % cluster.Length], start + 2f * beat, 3f * beat, 0.1f));
                }

                // A breath of the open fifth under every third bar, so the silence has a floor.
                if (bar % 3 == 0)
                {
                    voices.Add(Pad(CavesRoot + 12, start, 5f * beat, 0.05f));
                    voices.Add(Pad(CavesRoot + 18, start + 2f * beat, 3f * beat, 0.03f));
                }
            }
        }

        // The tune. Quiet: once, on the glass, from the fifth bar, each quaver of the motif two beats
        // and a half long, so it takes four bars. Hunted: on low brass in octaves from the third bar
        // and the ninth, each quaver one beat and a quarter, so it takes two.
        if (tense)
        {
            foreach (int bar in (int[])[2, 8])
            {
                foreach ((int note, float at, float held) in Motif)
                {
                    float when = (bar * 5f + at * 1.25f) * beat, seconds = held * 1.25f * beat;
                    voices.Add(Horn(note + CavesShift - 12, when, seconds, 0.16f));
                    voices.Add(Horn(note + CavesShift - 24, when, seconds, 0.12f));
                }
            }
        }
        else
        {
            foreach ((int note, float at, float held) in Motif)
            {
                Glass(note + CavesShift + 12, (4 * 5f + at * 2.5f) * beat, held * 2.5f * beat, 0.1f);
            }
        }

        SfxPreset preset = new(name, voices) { Volume = tense ? 0.6f : 0.58f, TailSeconds = tense ? 0.5f : 1.1f, TailAmount = tense ? 0.25f : 0.45f };
        return ToLoop(Synth.Render(preset, sampleRate), CavesBeats * beat, sampleRate);
    }
}
