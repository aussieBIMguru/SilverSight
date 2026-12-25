using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// LAIR's own theme. How it differs from the rest (Gavin, 24 Dec 2026: "be careful with further tracks
// not to just use exact riff/feel as before"): it is the only one with seven beats in the bar, counted
// four and three, and the only one on C sharp. What carries the tune is a music box (STORY, the music:
// Corvane is "too perfect, like a music box"): the game's motif a semitone down, every note exactly
// where it is written and exactly as loud as the last, over a machine that is not a kit: one piston
// stroke on the one and one on the five, a hiss of steam after each, and a drone of two notes a fifth
// apart that beats slowly against itself, as a big motor does heard through rock. While it is quiet that
// is all there is, and the box plays the motif once in six bars and then its own answer, the motif
// upside down. When they are after you the machine doubles: a low string figure in quavers that goes
// root, fifth, sixth and never lands, struck iron on the four-and-three, brass in octaves holding the
// drone's two notes a bar each, and the box goes on over all of it at the same pace and the same
// loudness as before, which is the point of it. Ours; it quotes nobody.
public static partial class Music
{
    /// <summary>LAIR's theme while nobody is looking for you, and when they are.</summary>
    public const string LairCalm = "music_lair_calm";

    /// <inheritdoc cref="LairCalm"/>
    public const string LairTense = "music_lair_tense";

    /// <summary>Beats a minute of LAIR's theme, and how many beats it is: twelve bars of seven.</summary>
    public const float LairTempo = 104f;

    /// <inheritdoc cref="LairTempo"/>
    public const int LairBeats = 84;

    /// <summary>The note the whole of it hangs on: the C sharp below the bass stave.</summary>
    private const int LairRoot = 37;

    /// <summary>How far the motif is moved to sit on that note: down a semitone.</summary>
    private const int LairShift = -1;

    /// <inheritdoc cref="LairCalm"/>
    public static short[] RenderLairCalm(int sampleRate = Synth.DefaultSampleRate) => RenderLair(LairCalm, tense: false, sampleRate);

    /// <inheritdoc cref="LairCalm"/>
    public static short[] RenderLairTense(int sampleRate = Synth.DefaultSampleRate) => RenderLair(LairTense, tense: true, sampleRate);

    private static short[] RenderLair(string name, bool tense, int sampleRate)
    {
        float beat = 60f / LairTempo;
        List<SynthVoice> voices = [];

        void Box(int note, float at, float volume)
        {
            // One tooth of a music box's comb: a clean high tone that is struck and dies, with the
            // octave over it for the ring. Never any louder or softer than the one before.
            voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(note + 12), Volume = volume, Delay = at, Attack = 0.001f, Decay = 0.5f, Sustain = 0f, Hold = 0f, Release = 0.3f });
            voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(note + 24) * 1.002f, Volume = volume * 0.4f, Delay = at, Attack = 0.001f, Decay = 0.22f, Sustain = 0f, Hold = 0f, Release = 0.15f });
            voices.Add(new SynthVoice { Wave = Waveform.Triangle, Frequency = Hertz(note + 12), Volume = volume * 0.3f, Delay = at, Attack = 0.001f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.03f });
        }

        void Piston(float at, float volume)
        {
            // A stroke of something heavy, and the steam let go after it.
            voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = 52f, Sweep = 0.7f, Volume = volume, Delay = at, Attack = 0.002f, Decay = 0.26f, Sustain = 0f, Hold = 0f, Release = 0.14f });
            voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 400f, Volume = volume * 0.25f, Delay = at, Attack = 0.001f, Decay = 0.04f, Sustain = 0f, Hold = 0f, Release = 0.03f, Lowpass = 700f });
            voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 5000f, Volume = volume * 0.11f, Delay = at + 0.5f * beat, Attack = 0.05f, Decay = 0.5f, Sustain = 0f, Hold = 0f, Release = 0.3f, Lowpass = 3600f });
        }

        void Iron(float at, float volume)
        {
            // Struck iron: two tones that do not agree, gone at once.
            voices.Add(new SynthVoice { Wave = Waveform.Square, Frequency = 830f, Volume = volume, Delay = at, Attack = 0.001f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.04f, Lowpass = 3000f });
            voices.Add(new SynthVoice { Wave = Waveform.Square, Frequency = 1244f, Volume = volume * 0.7f, Delay = at, Attack = 0.001f, Decay = 0.035f, Sustain = 0f, Hold = 0f, Release = 0.03f, Lowpass = 4200f });
        }

        // The box's two phrases, each two bars long: the motif, every beat of it one and three quarters
        // (eight beats written, fourteen played), and its answer, the motif turned upside down about its first note.
        const float stretch = 1.75f;
        int first = Motif[0].Note;
        for (int bar = 0; bar < LairBeats / 7; bar++)
        {
            float start = bar * 7f * beat;

            // The motor: two notes a fifth apart, each a hair out with itself, a bar at a time.
            foreach (int over in (int[])[0, 7])
            {
                voices.Add(new SynthVoice { Wave = Waveform.Saw, Frequency = Hertz(LairRoot + over), Volume = tense ? 0.1f : 0.085f, Delay = start, Attack = 0.3f, Decay = 0.2f, Sustain = 0.9f, Hold = 7f * beat - 0.5f, Release = 0.4f, Lowpass = 300f });
                voices.Add(new SynthVoice { Wave = Waveform.Saw, Frequency = Hertz(LairRoot + over) * 1.006f, Volume = tense ? 0.08f : 0.07f, Delay = start, Attack = 0.3f, Decay = 0.2f, Sustain = 0.9f, Hold = 7f * beat - 0.5f, Release = 0.4f, Lowpass = 300f });
            }

            // Four and three.
            Piston(start, tense ? 0.6f : 0.4f);
            Piston(start + 4f * beat, tense ? 0.5f : 0.3f);
            if (tense)
            {
                // The strings: quavers, root, fifth, sixth, and round again, so three against the seven.
                for (int half = 0; half < 14; half++)
                {
                    int over = ((bar * 14 + half) % 3) switch { 0 => 0, 1 => 7, _ => 8 };
                    voices.Add(new SynthVoice { Wave = Waveform.Saw, Frequency = Hertz(LairRoot + 12 + over), Volume = half is 0 or 8 ? 0.2f : 0.13f, Delay = start + half * 0.5f * beat, Attack = 0.006f, Decay = 0.07f, Sustain = 0.45f, Hold = 0.22f * beat, Release = 0.05f, Lowpass = 900f });
                }

                foreach (float at in (float[])[2f, 3f, 5.5f, 6.5f])
                {
                    Iron(start + at * beat, 0.07f);
                }

                // Brass, in octaves: the root one bar, the fifth the next, and a step up into every fourth.
                int held = bar % 4 == 3 ? 8 : bar % 2 == 0 ? 0 : 7;
                voices.Add(Horn(LairRoot + 12 + held, start, 6.5f * beat, 0.12f));
                voices.Add(Horn(LairRoot + 24 + held, start, 6.5f * beat, 0.08f));
            }
            else if (bar % 2 == 1)
            {
                // A breath of the minor third over the motor, every other bar.
                voices.Add(Pad(LairRoot + 27, start + 4f * beat, 3f * beat, 0.035f));
            }

            // The box: the motif in bars 1 and 2 of each six (tense: of each four), its answer two bars later.
            int cycle = tense ? 4 : 6, within = bar % cycle;
            if (within is 0 or 2)
            {
                foreach ((int note, float at, float _) in Motif)
                {
                    int played = within == 0 ? note : first - (note - first);
                    Box(played + LairShift, start + at * stretch * beat, 0.13f);
                }
            }
        }

        SfxPreset preset = new(name, voices) { Volume = tense ? 0.62f : 0.58f, TailSeconds = 0.8f, TailAmount = tense ? 0.25f : 0.4f };
        return ToLoop(Synth.Render(preset, sampleRate), LairBeats * beat, sampleRate);
    }
}
