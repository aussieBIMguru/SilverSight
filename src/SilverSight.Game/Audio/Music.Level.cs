using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// The mission's theme (Gavin, 23 Dec 2026: "espionagey actiony", then "more synth, guitar, aggression,
// less tinny", "driving relentless assault music, dnb undertones but espionage tones: industrial groove").
// Thirty-two fast bars in D minor: a broken two-step beat with struck metal in it, a growling bass held
// under a picked one, an electric guitar worked out here as plucked strings through an overdriven
// amplifier, and over all that hurry a slow tune, each chord and each phrase two bars long. Its tune opens with the game's own
// motif (Music.Motif) and its chords are the motif's: every tune in the game plays round the same idea.
// The tune is ours; nothing here quotes or imitates any film's or game's music.
public static partial class Music
{
    /// <summary>How hard the rhythm guitar's amplifier is driven, calm and tense, and the lead's. More is rougher.</summary>
    public const float RhythmDriveCalm = 5f;

    /// <inheritdoc cref="RhythmDriveCalm"/>
    public const float RhythmDriveTense = 11f;

    /// <inheritdoc cref="RhythmDriveCalm"/>
    public const float LeadDriveCalm = 2.2f;

    /// <inheritdoc cref="RhythmDriveCalm"/>
    public const float LeadDriveTense = 7f;

    /// <summary>The amplifier's speaker: nothing above this comes out of it, in hertz. It is what keeps the guitar from fizzing.</summary>
    public const float CabinetHertz = 2600f;

    // Each pair of bars' chord: the guitar's root (38 is its low string, tuned down to D) and whether the third is
    // minor. The core progression (D minor, B flat, A) first, as the title has it; then away and back.
    private static readonly (int Root, bool Minor)[] LevelBars =
    [
        (38, true), (38, true), (46, false), (45, false),
        (38, true), (45, false), (46, false), (45, false),
        (38, true), (38, true), (41, false), (43, true),
        (46, false), (48, false), (45, false), (38, true),
    ];

    // The tune after the motif, which has bars 4 and 5: the bar (from 0), the beat in it, how long, the note.
    private static readonly (int Bar, float Beat, float For, int Note)[] LevelAnswer =
    [
        (6, 0f, 1f, 77), (6, 1f, 1f, 74), (6, 2f, 1.5f, 70), (6, 3.5f, 0.5f, 74),
        (7, 0f, 2f, 76), (7, 2f, 1f, 73), (7, 3f, 1f, 69),
        (12, 0f, 1.5f, 74), (12, 1.5f, 0.5f, 77), (12, 2f, 1f, 82), (12, 3f, 1f, 81),
        (13, 0f, 1.5f, 79), (13, 1.5f, 0.5f, 76), (13, 2f, 2f, 84),
        (14, 0f, 1f, 81), (14, 1f, 1f, 79), (14, 2f, 1f, 76), (14, 3f, 1f, 73),
        (15, 0f, 3f, 74),
    ];

    /// <summary>
    /// The mission's tune as written, at half the speed it is played: the game's motif an octave up over
    /// bars 4 and 5, then its answer. Played, every beat of it is two.
    /// </summary>
    private static IEnumerable<(int Bar, float Beat, float For, int Note)> LevelTune()
    {
        foreach ((int note, float at, float length) in Motif)
        {
            yield return (4 + (int)(at / 4f), at % 4f, length, note + 12);
        }

        foreach ((int Bar, float Beat, float For, int Note) note in LevelAnswer)
        {
            yield return note;
        }
    }

    /// <summary>
    /// The mission's theme while nobody knows you are there: the beat at half its weight, the guitar muted
    /// and chugging on the low strings with an open chord every other bar, a picked bass in step with it
    /// over a low hum, a plucked synth in the bars the tune rests, and the tune picked clean an octave down.
    /// </summary>
    public static short[] RenderLevelCalm(int sampleRate = Synth.DefaultSampleRate) => RenderLevel(LevelCalm, tense: false, sampleRate);

    /// <summary>
    /// The same bars with the alarm up: the full broken beat with ghost strokes and fast cymbals, open
    /// power chords pushed across the bar with the amplifier driven hard, the bass leaping the octave over
    /// a growl, tom fills, and the tune on an overdriven lead with a synth doubling it.
    /// </summary>
    public static short[] RenderLevelTense(int sampleRate = Synth.DefaultSampleRate) => RenderLevel(LevelTense, tense: true, sampleRate);

    /// <summary>The theme of a camp or a base, calm: the same bars, guitar and bass under a field drum's cadence, kettledrums and horns.</summary>
    public const string MarchCalm = "music_march_calm";

    /// <summary>The same with the alarm up: the broken beat and the driven guitar, with the field drum rolling through it and brass on the pushes.</summary>
    public const string MarchTense = "music_march_tense";

    /// <inheritdoc cref="MarchCalm"/>
    public static short[] RenderMarchCalm(int sampleRate = Synth.DefaultSampleRate) => RenderLevel(MarchCalm, tense: false, sampleRate, march: true);

    /// <inheritdoc cref="MarchTense"/>
    public static short[] RenderMarchTense(int sampleRate = Synth.DefaultSampleRate) => RenderLevel(MarchTense, tense: true, sampleRate, march: true);

    /// <summary>The names of the calm and tense themes a level plays: the march for a military place, the mission theme otherwise.</summary>
    public static (string Calm, string Tense) ThemeOf(string levelId) =>
        levelId.StartsWith("barracks", StringComparison.OrdinalIgnoreCase) ? (MarchCalm, MarchTense) : (LevelCalm, LevelTense);

    /// <summary>
    /// What makes the theme a march: a field drum's cadence in quarter-beats all through, with a roll into
    /// every fourth bar; a kettledrum on each chord; and horns, held low when calm and stabbing the chord
    /// with the guitar when not.
    /// </summary>
    private static void AddMarch(List<SynthVoice> voices, int bar, int root, float start, float beat, bool tense)
    {
        // The cadence: sixteen strokes a bar, most of them barely touched, the accents where a drummer puts them.
        int[] accents = bar % 2 == 0 ? [0, 3, 6, 8, 12] : [0, 4, 6, 10, 12, 14];
        for (int stroke = 0; stroke < 16; stroke++)
        {
            bool roll = bar % 4 == 3 && stroke >= 12;
            bool accent = Array.IndexOf(accents, stroke) >= 0;
            float loud = (accent ? 0.2f : roll ? 0.13f : 0.045f) * (tense ? 1.25f : 1f);
            float when = (start + stroke * 0.25f) * beat;
            voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 4200f, Volume = loud, Delay = when, Attack = 0.001f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.03f, Lowpass = 3000f });
            if (accent)
            {
                voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = 230f, Sweep = 0.75f, Volume = loud, Delay = when, Attack = 0.001f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.03f });
            }

            if (roll)
            {
                // A roll is the same stroke again, halfway to the next.
                voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 4200f, Volume = loud * 0.8f, Delay = when + 0.125f * beat, Attack = 0.001f, Decay = 0.04f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 3000f });
            }
        }

        // A kettledrum on the chord's root as each chord arrives, and again on the third beat when tense.
        int drum = root > 41 ? root - 12 : root;
        foreach (float at in tense ? (float[])[0f, 2f] : bar % 2 == 0 ? [0f] : [])
        {
            voices.Add(new SynthVoice
            {
                Wave = Waveform.Sine, Frequency = Hertz(drum + 12), Sweep = 0.94f, Volume = 0.6f, Delay = (start + at) * beat, Attack = 0.003f, Decay = 0.35f, Sustain = 0.15f,
                Hold = 0.1f, Release = 0.3f,
            });
            voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 900f, Volume = 0.12f, Delay = (start + at) * beat, Attack = 0.001f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.03f, Lowpass = 500f });
        }

        // Horns: a bare fifth. Held under two bars when calm; short, on the guitar's pushes, when tense.
        if (tense)
        {
            foreach (int half in bar % 2 == 0 ? (int[])[0, 3, 6] : [0, 2, 5])
            {
                voices.Add(Horn(root + 12, (start + half * 0.5f) * beat, 0.4f * beat, 0.2f));
                voices.Add(Horn(root + 19, (start + half * 0.5f) * beat, 0.4f * beat, 0.17f));
                voices.Add(Horn(root + 24, (start + half * 0.5f) * beat, 0.4f * beat, 0.13f));
            }
        }
        else if (bar % 2 == 0)
        {
            voices.Add(Horn(root + 12, start * beat, 7f * beat, 0.11f));
            voices.Add(Horn(root + 19, start * beat, 7f * beat, 0.09f));
        }
    }

    private static short[] RenderLevel(string name, bool tense, int sampleRate, bool march = false)
    {
        float beat = 60f / LevelTempo;
        int length = (int)MathF.Round(LevelBeats * beat * sampleRate);
        List<SynthVoice> voices = [];
        float[] rhythm = new float[length], lead = new float[length];
        uint seed = 12345;

        for (int bar = 0; bar < LevelBars.Length * 2; bar++)
        {
            (int root, bool minor) = LevelBars[bar / 2];
            float start = bar * 4f;
            int third = minor ? 3 : 4;

            // The guitar, in half-beats. Tense: open chords pushed across the bar, three-three-two and then
            // two-three-three, muted strokes between. Calm: one open chord every other bar and the rest muted.
            for (int half = 0; half < 8; half++)
            {
                bool open = tense ? (bar % 2 == 0 ? half is 0 or 3 or 6 : half is 0 or 2 or 5) : half == 0 && bar % 2 == 0;
                float at = (start + half * 0.5f) * beat;
                if (open)
                {
                    float rings = (tense ? (half >= 5 ? 1f : 1.4f) : 0.9f) * beat * 0.95f;
                    AddString(rhythm, sampleRate, root, at, rings, 0.5f, 1.4f, ref seed);
                    AddString(rhythm, sampleRate, root + 7, at + 0.004f, rings, 0.45f, 1.4f, ref seed);
                    AddString(rhythm, sampleRate, root + 12, at + 0.008f, rings, 0.4f, 1.2f, ref seed);
                }
                else
                {
                    AddString(rhythm, sampleRate, root, at, 0.4f * beat, 0.5f, 0.07f, ref seed);
                    AddString(rhythm, sampleRate, root + 7, at, 0.4f * beat, 0.35f, 0.06f, ref seed);
                }

                // The bass, with the guitar: a saw an octave under it and a square on top, so it is heard on small speakers.
                int bassNote = (root > 41 ? root - 12 : root) + (tense && half is 3 or 7 ? 12 : 0);
                float weight = half % 2 == 0 ? 0.6f : 0.46f;
                voices.Add(new SynthVoice
                {
                    Wave = Waveform.Saw, Frequency = Hertz(bassNote), Volume = weight, Delay = at, Attack = 0.004f, Decay = 0.09f, Sustain = 0.6f,
                    Hold = 0.25f * beat, Release = 0.05f, Lowpass = 520f,
                });
                voices.Add(new SynthVoice
                {
                    Wave = Waveform.Square, Frequency = Hertz(bassNote + 12), Volume = weight * 0.4f, Delay = at, Attack = 0.004f, Decay = 0.08f, Sustain = 0.5f,
                    Hold = 0.2f * beat, Release = 0.05f, Lowpass = 800f,
                });
            }

            // Under the picked bass, one note held the whole bar: a hum while it is quiet, and with the
            // alarm up two saws a hair apart, which beat against each other and growl.
            int low = root > 41 ? root - 12 : root;
            if (tense)
            {
                foreach (float detune in (float[])[0.994f, 1.006f])
                {
                    voices.Add(new SynthVoice
                    {
                        Wave = Waveform.Saw, Frequency = Hertz(low) * detune, Volume = 0.3f, Delay = start * beat, Attack = 0.02f, Decay = 0.2f, Sustain = 0.85f,
                        Hold = 3.5f * beat, Release = 0.08f, Lowpass = 360f,
                    });
                }
            }
            else
            {
                voices.Add(new SynthVoice
                {
                    Wave = Waveform.Sine, Frequency = Hertz(low), Volume = 0.34f, Delay = start * beat, Attack = 0.03f, Decay = 0.2f, Sustain = 0.8f, Hold = 3.4f * beat, Release = 0.1f,
                });
            }

            if (march)
            {
                AddMarch(voices, bar, root, start, beat, tense);
            }

            // A plucked synth where the tune rests: half-beats up and down the chord, six notes long, so it turns against the bar.
            if (bar % 16 < 8 && !march)
            {
                int[] steps = [24, 24 + third, 31, 36, 31, 24 + third];
                for (int half = 0; half < 8; half++)
                {
                    voices.Add(new SynthVoice
                    {
                        Wave = Waveform.Saw, Frequency = Hertz(root + steps[(bar * 8 + half) % steps.Length]), Volume = tense ? 0.12f : 0.1f,
                        Delay = (start + half * 0.5f) * beat, Attack = 0.003f, Decay = 0.08f, Sustain = 0.2f, Hold = 0.02f, Release = 0.06f, Lowpass = 1500f,
                    });
                }
            }

            // A low held chord under it all.
            voices.Add(Pad(root + 12, start * beat, 3.6f * beat, tense ? 0.07f : 0.11f));
            voices.Add(Pad(root + 19, start * beat, 3.6f * beat, tense ? 0.05f : 0.09f));

            AddDrums(voices, start, beat, tense, odd: bar % 2 == 1, fill: bar % 8 == 7);
        }

        foreach ((int bar, float at, float length1, int note) in LevelTune())
        {
            float when = (bar * 4f + at) * 2f * beat, seconds = length1 * 2f * beat;
            if (march)
            {
                // The tune on horns in octaves, with the lead guitar over them once the alarm is up.
                voices.Add(Horn(note - 12, when, seconds, tense ? 0.3f : 0.26f));
                voices.Add(Horn(note - 24, when, seconds, tense ? 0.22f : 0.2f));
                if (tense)
                {
                    AddString(lead, sampleRate, note, when, seconds, 0.6f, 1.6f, ref seed);
                }
            }
            else if (tense)
            {
                AddString(lead, sampleRate, note, when, seconds, 0.6f, 1.6f, ref seed);
                voices.Add(SynthLead(note, 1f, when, seconds, 0.13f));
                voices.Add(SynthLead(note, 1.007f, when, seconds, 0.13f));
            }
            else
            {
                AddString(lead, sampleRate, note - 12, when, seconds, 0.7f, 1.1f, ref seed);
                voices.Add(SynthLead(note - 12, 1f, when, seconds, 0.07f));
            }
        }

        Amplify(rhythm, tense ? RhythmDriveTense : RhythmDriveCalm, sampleRate);
        Amplify(lead, tense ? LeadDriveTense : LeadDriveCalm, sampleRate);

        short[] synth = ToLoop(Synth.Render(new SfxPreset(name, voices) { Volume = 0.55f }, sampleRate), LevelBeats * beat, sampleRate);
        float rhythmLevel = tense ? 0.3f : 0.17f, leadLevel = tense ? 0.3f : 0.34f;
        short[] loop = new short[length];
        for (int i = 0; i < length; i++)
        {
            float mixed = synth[i] / 32768f * (tense ? 1f : 0.85f) + rhythm[i] * rhythmLevel + lead[i] * leadLevel;
            loop[i] = (short)(MathF.Tanh(mixed * 1.15f) * 30000f);
        }

        return loop;
    }

    /// <summary>
    /// One bar of the kit: a broken two-step. The kick on one and pushed late into the second half, the
    /// snare on two and four, and with the alarm up ghost strokes between them and cymbals twice as fast.
    /// Calm, it is the same beat with half of it left out: one snare a bar.
    /// </summary>
    private static void AddDrums(List<SynthVoice> voices, float start, float beat, bool tense, bool odd, bool fill)
    {
        float[] kicks = tense ? (odd ? [0f, 1.5f, 2.5f] : [0f, 2.5f, 3.5f]) : (odd ? [0f, 2.5f] : [0f]);
        foreach (float at in kicks)
        {
            voices.Add(new SynthVoice
            {
                Wave = Waveform.Sine, Frequency = 125f, Sweep = 0.35f, Volume = tense ? 0.95f : 0.8f, Delay = (start + at) * beat, Attack = 0.001f, Decay = 0.13f,
                Sustain = 0f, Hold = 0f, Release = 0.05f,
            });
        }

        // Snares: the two loud ones, and the quiet strokes that make the beat roll. Calm, only the second.
        (float At, float Loud)[] snares = tense
            ? (odd ? [(1f, 0.44f), (2.25f, 0.12f), (3f, 0.44f), (3.75f, 0.14f)] : [(1f, 0.44f), (1.75f, 0.12f), (3f, 0.44f)])
            : [(3f, 0.3f)];
        foreach ((float at, float loud) in snares)
        {
            // A snare is a crack of noise with a drum's note under it.
            float when = (start + at) * beat;
            voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 5200f, Volume = loud, Delay = when, Attack = 0.001f, Decay = 0.11f, Sustain = 0f, Hold = 0f, Release = 0.05f, Lowpass = 3600f });
            voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = 195f, Sweep = 0.7f, Volume = loud * 0.9f, Delay = when, Attack = 0.001f, Decay = 0.07f, Sustain = 0f, Hold = 0f, Release = 0.03f });
        }

        float tick = tense ? 0.25f : 0.5f;
        for (float at = 0f; at < 4f; at += tick)
        {
            voices.Add(Brush((start + at) * beat, at % 1f == 0.5f ? 0.045f : 0.028f));
        }

        // The industrial part: struck metal off the beat, and a piston's hiss before the fourth beat.
        foreach (float at in (float[])[1.75f, 3.5f])
        {
            foreach (float hertz in (float[])[1130f, 1687f])
            {
                voices.Add(new SynthVoice
                {
                    Wave = Waveform.Square, Frequency = hertz, Duty = 0.35f, Volume = tense ? 0.1f : 0.07f, Delay = (start + at) * beat, Attack = 0.0005f, Decay = 0.06f,
                    Sustain = 0.1f, Hold = 0.01f, Release = 0.09f, Lowpass = 3000f,
                });
            }
        }

        voices.Add(new SynthVoice
        {
            Wave = Waveform.Noise, Frequency = 2400f, Volume = tense ? 0.14f : 0.1f, Delay = (start + 2.75f) * beat, Attack = 0.03f, Decay = 0.12f, Sustain = 0f, Hold = 0f,
            Release = 0.04f, Lowpass = 1300f,
        });

        if (fill && tense)
        {
            // Three toms down into the next bar.
            float[] toms = [150f, 120f, 92f];
            for (int i = 0; i < toms.Length; i++)
            {
                voices.Add(new SynthVoice
                {
                    Wave = Waveform.Sine, Frequency = toms[i], Sweep = 0.65f, Volume = 0.6f, Delay = (start + 3.25f + i * 0.25f) * beat, Attack = 0.001f, Decay = 0.12f,
                    Sustain = 0f, Hold = 0f, Release = 0.05f,
                });
            }
        }
    }

    private static SynthVoice SynthLead(int note, float detune, float at, float seconds, float volume) => new()
    {
        Wave = Waveform.Saw, Frequency = Hertz(note) * detune, Volume = volume, Delay = at, Attack = 0.012f, Decay = 0.1f, Sustain = 0.75f,
        Hold = MathF.Max(0f, seconds - 0.16f), Release = 0.1f, Lowpass = 2400f, VibratoRate = 5.8f, VibratoDepth = 0.005f,
    };

    /// <summary>
    /// A plucked string, added into <paramref name="mix"/>: a burst of noise going round a delay as long as
    /// the note's period, losing a little each time round, which is how a string behaves. A note that runs
    /// past the end of the loop carries on from its start, so the loop has no seam.
    /// </summary>
    /// <param name="mix">The loop to add it to.</param>
    /// <param name="sampleRate">Samples a second.</param>
    /// <param name="note">Its pitch, 69 being the A above middle C.</param>
    /// <param name="at">When it is plucked, in seconds.</param>
    /// <param name="seconds">How long before a hand stops it.</param>
    /// <param name="volume">How hard it is plucked.</param>
    /// <param name="ringSeconds">How long it would ring if left: short for a string muted by the palm.</param>
    /// <param name="seed">The noise's seed, moved on, so every pluck differs and every render is the same.</param>
    public static void AddString(float[] mix, int sampleRate, int note, float at, float seconds, float volume, float ringSeconds, ref uint seed)
    {
        float hertz = Hertz(note);

        // Averaging two neighbours is half a sample of delay by itself; the rest is the line, read between two samples.
        float delay = sampleRate / hertz - 0.5f;
        int whole = (int)delay;
        float part = delay - whole;
        if (whole < 2 || mix.Length == 0)
        {
            return;
        }

        float[] line = new float[whole + 1];
        float soft = 0f;
        for (int i = 0; i < line.Length; i++)
        {
            seed = seed * 1664525u + 1013904223u;
            float noise = (seed >> 8) / 8388608f - 1f;

            // The pick is not a click: take the edge off the burst.
            soft += 0.55f * (noise - soft);
            line[i] = soft * volume;
        }

        float loss = MathF.Exp(-1f / (hertz * MathF.Max(0.01f, ringSeconds)));
        int total = (int)((seconds + 0.03f) * sampleRate), stopAt = (int)(seconds * sampleRate), first = (int)(at * sampleRate), head = 0;
        float last = 0f;
        for (int i = 0; i < total; i++)
        {
            int next = (head + 1) % line.Length;
            // The oldest sample is whole + 1 back and the next whole back: between them is the delay wanted.
            float read = line[next] * (1f - part) + line[head] * part;
            float fed = loss * 0.5f * (read + last);
            last = read;
            line[head] = fed;
            head = next;

            float hand = i < stopAt ? 1f : MathF.Max(0f, 1f - (i - stopAt) / (0.03f * sampleRate));
            mix[(first + i) % mix.Length] += read * hand;
        }
    }

    /// <summary>
    /// A guitar amplifier, in place: the signal is pushed into a soft clip, which is what makes two strings
    /// a fifth apart growl, and then through the speaker, which lets nothing harsh out.
    /// </summary>
    /// <param name="signal">The strings, replaced by what comes out of the speaker.</param>
    /// <param name="drive">How hard it is pushed.</param>
    /// <param name="sampleRate">Samples a second.</param>
    public static void Amplify(float[] signal, float drive, int sampleRate)
    {
        float keep = 1f - MathF.Exp(-MathF.Tau * CabinetHertz / sampleRate), first = 0f, second = 0f;
        for (int i = 0; i < signal.Length; i++)
        {
            float clipped = MathF.Tanh(signal[i] * drive);
            first += keep * (clipped - first);
            second += keep * (first - second);
            signal[i] = second;
        }
    }
}
