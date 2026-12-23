using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

/// <summary>
/// The front end's music, written here as notes and played by the same synth as the sound effects: our own
/// tunes, no files. A theme that lasts the credits and the spy, the chord the title lands on, and a quiet
/// loop for the desk (Gavin, R14 play-test). First guesses, not yet heard by anyone.
/// </summary>
/// <remarks>
/// Both are in D minor and deliberately plain: a slow tune over a pulsing bass, then a walking bass under a
/// few bell notes. Nothing here quotes or imitates any film's or game's music.
/// </remarks>
public static class Music
{
    /// <summary>The theme under the credits and the spy: ten seconds, played once.</summary>
    public const string Intro = "music_intro";

    /// <summary>The chord the title arrives on, whether the theme ran out or was skipped.</summary>
    public const string TitleChord = "music_title";

    /// <summary>The desk's loop: files, clearance, cases, dossier.</summary>
    public const string Desk = "music_desk";

    /// <summary>Beats a minute of the theme. Sixteen beats are the ten seconds of the credits and the spy.</summary>
    public const float IntroTempo = 96f;

    /// <summary>Beats a minute of the desk's loop, and how many beats it is.</summary>
    public const float DeskTempo = 72f;

    /// <inheritdoc cref="DeskTempo"/>
    public const int DeskBeats = 32;

    /// <summary>The theme, rendered. It stops short of the shot, which has the last beat to itself.</summary>
    public static short[] RenderIntro()
    {
        float beat = 60f / IntroTempo;
        List<SynthVoice> voices = [];

        // The tune: a muted horn.
        (int Note, float At, float For)[] tune =
        [
            (62, 0f, 1.5f), (65, 1.5f, 0.5f), (69, 2f, 2f),
            (67, 4f, 1.5f), (64, 5.5f, 0.5f), (61, 6f, 2f),
            (62, 8f, 1f), (65, 9f, 1f), (69, 10f, 1f), (74, 11f, 1f),
            (72, 12f, 1.5f), (70, 13.5f, 0.5f), (69, 14f, 0.7f),
        ];
        foreach ((int note, float at, float length) in tune)
        {
            voices.Add(Horn(note, at * beat, length * beat, 0.5f));
        }

        // The bass: eighth notes on one pitch a bar, moving in the third bar and falling in the fourth.
        int[] bassByHalfBeat =
        [
            38, 38, 38, 38, 38, 38, 38, 38,
            33, 33, 33, 33, 33, 33, 33, 33,
            38, 38, 38, 38, 41, 41, 41, 41,
            34, 34, 34, 34, 33, 33, 33,
        ];
        for (int i = 0; i < bassByHalfBeat.Length; i++)
        {
            voices.Add(Bass(bassByHalfBeat[i], i * 0.5f * beat, 0.4f * beat, i % 2 == 0 ? 0.6f : 0.42f));
        }

        // Low strings holding each bar's chord, a drum on the bars that matter, and a brush on the off beats.
        (int Low, int High)[] pads = [(50, 57), (45, 52), (50, 57), (46, 53)];
        for (int bar = 0; bar < pads.Length; bar++)
        {
            float length = bar == pads.Length - 1 ? 2.8f : 4f;
            voices.Add(Pad(pads[bar].Low, bar * 4f * beat, length * beat, 0.16f));
            voices.Add(Pad(pads[bar].High, bar * 4f * beat, length * beat, 0.13f));
        }

        foreach (float at in (float[])[0f, 8f, 12f])
        {
            voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = 73f, Sweep = 0.7f, Volume = 0.7f, Delay = at * beat, Attack = 0.002f, Decay = 0.2f, Sustain = 0.2f, Hold = 0.05f, Release = 0.3f });
        }

        for (float at = 0.5f; at < 14.6f; at += 1f)
        {
            voices.Add(Brush(at * beat, 0.1f));
        }

        return Synth.Render(new SfxPreset(Intro, voices) { Volume = 0.6f, TailSeconds = 0.3f, TailAmount = 0.2f });
    }

    /// <summary>The title's chord: D minor with a ninth on top, struck and left to ring.</summary>
    public static SfxPreset TitlePreset
    {
        get
        {
            List<SynthVoice> voices = [];
            foreach (int note in (int[])[38, 50, 57, 62, 65, 69])
            {
                voices.Add(Pad(note, 0f, 1.6f, note < 50 ? 0.3f : 0.2f, release: 2.2f));
            }

            voices.Add(Bell(76, 0.05f, 1.2f, 0.3f));
            voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = 73f, Sweep = 0.6f, Volume = 0.9f, Attack = 0.002f, Decay = 0.3f, Sustain = 0.2f, Hold = 0.1f, Release = 0.5f });
            return new SfxPreset(TitleChord, voices) { Volume = 0.6f, TailSeconds = 0.8f, TailAmount = 0.35f };
        }
    }

    /// <summary>
    /// The desk's loop, rendered to exactly its own length so it repeats without a gap: every note has ended
    /// before the loop does.
    /// </summary>
    public static short[] RenderDesk(int sampleRate = Synth.DefaultSampleRate)
    {
        float beat = 60f / DeskTempo;
        List<SynthVoice> voices = [];

        // A walking bass, a note a beat, a chord a bar: Dm, Gm, Dm, A, Dm, B flat, Gm, A.
        int[] walk =
        [
            38, 41, 45, 41, 43, 46, 50, 46, 38, 41, 45, 48, 33, 37, 40, 43,
            38, 41, 45, 41, 34, 38, 41, 38, 31, 34, 38, 43, 33, 40, 37, 33,
        ];
        for (int i = 0; i < walk.Length; i++)
        {
            voices.Add(Bass(walk[i], i * beat, 0.62f * beat, 0.5f));
        }

        // A few bell notes over it, with room between them.
        (int Note, float At, float For)[] bells =
        [
            (69, 0.5f, 1f), (65, 2f, 1.5f), (67, 4.5f, 1f), (74, 6f, 1.5f),
            (69, 8.5f, 0.5f), (72, 9f, 0.5f), (69, 10f, 1.5f), (64, 12.5f, 1f), (73, 14f, 1.2f),
            (65, 16.5f, 1f), (69, 18f, 1.5f), (74, 20.5f, 0.5f), (70, 21f, 0.5f), (65, 22f, 1.5f),
            (67, 24.5f, 1f), (70, 26f, 1.5f), (69, 28.5f, 1f), (64, 30f, 0.8f),
        ];
        foreach ((int note, float at, float length) in bells)
        {
            voices.Add(Bell(note, at * beat, length * beat, 0.26f));
        }

        // A brush on the second and fourth beats.
        for (int i = 1; i < DeskBeats; i += 2)
        {
            voices.Add(Brush(i * beat, 0.05f));
        }

        short[] rendered = Synth.Render(new SfxPreset(Desk, voices) { Volume = 0.55f }, sampleRate);
        short[] loop = new short[(int)MathF.Round(DeskBeats * beat * sampleRate)];
        Array.Copy(rendered, loop, Math.Min(rendered.Length, loop.Length));
        return loop;
    }

    /// <summary>The loop under an open dossier: slower and emptier than the desk's, with a clock in it.</summary>
    public const string Dossier = "music_dossier";

    /// <summary>A level's theme while nobody knows you are there, and the same theme once they do. One tempo, one length, so one fades into the other.</summary>
    public const string LevelCalm = "music_level_calm";

    /// <inheritdoc cref="LevelCalm"/>
    public const string LevelTense = "music_level_tense";

    /// <summary>Beats a minute and beats of the dossier's loop, and of the level's two.</summary>
    public const float DossierTempo = 60f;

    /// <inheritdoc cref="DossierTempo"/>
    public const int DossierBeats = 16;

    /// <inheritdoc cref="DossierTempo"/>
    public const float LevelTempo = 116f;

    /// <inheritdoc cref="DossierTempo"/>
    public const int LevelBeats = 64;

    /// <summary>The dossier's loop: two held notes that move twice, five bell notes, and a wall clock.</summary>
    public static short[] RenderDossier(int sampleRate = Synth.DefaultSampleRate)
    {
        float beat = 60f / DossierTempo;
        List<SynthVoice> voices = [];
        (int Low, int High, float At, float For)[] pads = [(38, 45, 0f, 7.4f), (34, 41, 8f, 3.5f), (33, 40, 12f, 3.2f)];
        foreach ((int low, int high, float at, float length) in pads)
        {
            voices.Add(Pad(low, at * beat, length * beat, 0.2f));
            voices.Add(Pad(high, at * beat, length * beat, 0.15f));
        }

        (int Note, float At, float For)[] bells = [(69, 2f, 1.5f), (74, 5f, 1.5f), (72, 9f, 1f), (70, 10.5f, 1f), (69, 13f, 1.5f)];
        foreach ((int note, float at, float length) in bells)
        {
            voices.Add(Bell(note, at * beat, length * beat, 0.22f));
        }

        // Tick, tock.
        for (int i = 0; i < DossierBeats; i++)
        {
            voices.Add(new SynthVoice
            {
                Wave = Waveform.Noise, Frequency = i % 2 == 0 ? 4200f : 3200f, Volume = 0.07f, Delay = i * beat, Attack = 0.0005f, Decay = 0.012f, Sustain = 0f,
                Hold = 0f, Release = 0.004f, Lowpass = 2600f,
            });
        }

        return ToLoop(Synth.Render(new SfxPreset(Dossier, voices) { Volume = 0.55f }, sampleRate), DossierBeats * beat, sampleRate);
    }

    // The mission's theme (Gavin, 23 Dec 2026: "espionagey actiony, and a more upbeat/tense version that plays
    // during alarm phases"). Sixteen bars in D minor at a brisk walk. Each bar has a chord: its root for
    // the bass, whether its third is minor, and the three notes the plucked line and the stabs use.
    private static readonly (int Root, bool Minor, int[] Notes)[] LevelBars =
    [
        (38, true, [62, 65, 69]), (38, true, [62, 65, 69]), (34, false, [58, 62, 65]), (33, false, [57, 61, 64]),
        (38, true, [62, 65, 69]), (41, false, [60, 65, 69]), (43, true, [58, 62, 67]), (33, false, [57, 61, 64]),
        (38, true, [62, 65, 69]), (38, true, [62, 65, 69]), (34, false, [58, 62, 65]), (36, false, [60, 64, 67]),
        (38, true, [62, 65, 69]), (34, false, [58, 62, 65]), (43, true, [58, 62, 67]), (38, true, [62, 65, 69]),
    ];

    // The tune, in the second half of each eight bars: the bar (from 0), the beat in it, how long, the note.
    private static readonly (int Bar, float Beat, float For, int Note)[] LevelTune =
    [
        (4, 0f, 1.5f, 69), (4, 1.5f, 0.5f, 74), (4, 2f, 1f, 72), (4, 3f, 1f, 69),
        (5, 0f, 1.5f, 65), (5, 1.5f, 0.5f, 69), (5, 2f, 2f, 72),
        (6, 0f, 1f, 70), (6, 1f, 1f, 69), (6, 2f, 1.5f, 67), (6, 3.5f, 0.5f, 70),
        (7, 0f, 2f, 69), (7, 2f, 1f, 73), (7, 3f, 1f, 76),
        (12, 0f, 1.5f, 74), (12, 1.5f, 0.5f, 77), (12, 2f, 1f, 76), (12, 3f, 1f, 74),
        (13, 0f, 1.5f, 70), (13, 1.5f, 0.5f, 74), (13, 2f, 2f, 77),
        (14, 0f, 1f, 79), (14, 1f, 1f, 77), (14, 2f, 1f, 76), (14, 3f, 1f, 73),
        (15, 0f, 3f, 74),
    ];

    /// <summary>
    /// The mission's theme while nobody knows you are there: a bass that steps round each chord and leaves
    /// gaps, a tick of cymbal and a rim on two and four, a plucked line in the bars the tune rests, and the
    /// tune on a muted horn.
    /// </summary>
    public static short[] RenderLevelCalm(int sampleRate = Synth.DefaultSampleRate) => RenderLevel(LevelCalm, tense: false, sampleRate);

    /// <summary>
    /// The same sixteen bars with the alarm up: the bass on every half beat and leaping the octave, a drum
    /// on every beat with a crack on two and four, cymbal in quarter-beats, the chords stabbed by horns off
    /// the beat, and the tune doubled an octave up, short and hard.
    /// </summary>
    public static short[] RenderLevelTense(int sampleRate = Synth.DefaultSampleRate) => RenderLevel(LevelTense, tense: true, sampleRate);

    private static short[] RenderLevel(string name, bool tense, int sampleRate)
    {
        float beat = 60f / LevelTempo;
        List<SynthVoice> voices = [];
        for (int bar = 0; bar < LevelBars.Length; bar++)
        {
            (int root, bool minor, int[] notes) = LevelBars[bar];
            float start = bar * 4f;
            int third = minor ? 3 : 4;

            // The bass: eight half-beats. Two shapes, taken in turn; a rest is -1. Tense, the rests are filled an octave up.
            int[] shape = bar % 2 == 0 ? [0, -1, 0, third, -1, 5, -1, 7] : [0, -1, 7, -1, 5, third, -1, 0];
            for (int half = 0; half < shape.Length; half++)
            {
                if (shape[half] >= 0)
                {
                    voices.Add(Bass(root + shape[half], (start + half * 0.5f) * beat, 0.42f * beat, half == 0 ? 0.62f : 0.48f));
                }
                else if (tense)
                {
                    voices.Add(Bass(root + 12, (start + half * 0.5f) * beat, 0.3f * beat, 0.4f));
                }
            }

            // Cymbal: half-beats when calm, quarter-beats when not.
            float tick = tense ? 0.25f : 0.5f;
            for (float at = 0f; at < 4f; at += tick)
            {
                voices.Add(Brush((start + at) * beat, at % 1f == 0f ? 0.05f : 0.035f));
            }

            // Two and four: a rim click, or a snare's crack. Tense, a drum on every beat under them.
            foreach (float at in (float[])[1f, 3f])
            {
                voices.Add(tense
                    ? new SynthVoice { Wave = Waveform.Noise, Frequency = 5200f, Volume = 0.34f, Delay = (start + at) * beat, Attack = 0.001f, Decay = 0.08f, Sustain = 0f, Hold = 0f, Release = 0.04f, Lowpass = 2800f }
                    : new SynthVoice { Wave = Waveform.Square, Frequency = 820f, Duty = 0.3f, Volume = 0.12f, Delay = (start + at) * beat, Attack = 0.0005f, Decay = 0.018f, Sustain = 0f, Hold = 0f, Release = 0.005f, Lowpass = 2600f });
            }

            if (tense)
            {
                for (int kick = 0; kick < 4; kick++)
                {
                    voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = 66f, Sweep = 0.6f, Volume = 0.8f, Delay = (start + kick) * beat, Attack = 0.002f, Decay = 0.1f, Sustain = 0f, Hold = 0f, Release = 0.04f });
                }

                // Horns stab the chord off the beat.
                foreach (float at in (float[])[1.5f, 3.5f])
                {
                    foreach (int note in notes)
                    {
                        voices.Add(Horn(note, (start + at) * beat, 0.3f * beat, 0.2f));
                    }
                }
            }
            else
            {
                voices.Add(Pad(notes[0] - 12, start * beat, 3.3f * beat, 0.09f));
                voices.Add(Pad(notes[2] - 12, start * beat, 3.3f * beat, 0.07f));
            }

            // The plucked line, where the tune rests: up the chord in an uneven pattern of quarter-beats.
            if (bar % 8 < 4)
            {
                int[] plucks = [2, 5, 8, 11, 14];
                for (int i = 0; i < plucks.Length; i++)
                {
                    voices.Add(Pluck(notes[i % notes.Length] + 12, (start + plucks[i] * 0.25f) * beat, tense ? 0.2f : 0.15f));
                }
            }
        }

        foreach ((int bar, float at, float length, int note) in LevelTune)
        {
            float when = (bar * 4f + at) * beat;
            voices.Add(Horn(note, when, (tense ? MathF.Min(length, 0.6f) : length) * beat, tense ? 0.3f : 0.34f));
            if (tense)
            {
                voices.Add(Horn(note + 12, when, MathF.Min(length, 0.45f) * beat, 0.2f));
            }
        }

        return ToLoop(Synth.Render(new SfxPreset(name, voices) { Volume = 0.55f }, sampleRate), LevelBeats * beat, sampleRate);
    }

    private static SynthVoice Pluck(int note, float at, float volume) => new()
    {
        Wave = Waveform.Square, Frequency = Hertz(note), Duty = 0.22f, Volume = volume, Delay = at, Attack = 0.002f, Decay = 0.09f, Sustain = 0.15f,
        Hold = 0.02f, Release = 0.06f, Lowpass = 2000f,
    };
    /// <summary>Cuts or pads a rendered piece to exactly a loop's length, so it repeats on the beat.</summary>
    private static short[] ToLoop(short[] rendered, float seconds, int sampleRate)
    {
        short[] loop = new short[(int)MathF.Round(seconds * sampleRate)];
        Array.Copy(rendered, loop, Math.Min(rendered.Length, loop.Length));
        return loop;
    }

    /// <summary>A note's pitch in hertz from its number, 69 being the A above middle C.</summary>
    public static float Hertz(int note) => 440f * MathF.Pow(2f, (note - 69) / 12f);

    private static SynthVoice Horn(int note, float at, float seconds, float volume) => new()
    {
        Wave = Waveform.Saw, Frequency = Hertz(note), Volume = volume, Delay = at, Attack = 0.035f, Decay = 0.1f, Sustain = 0.7f,
        Hold = MathF.Max(0f, seconds - 0.2f), Release = 0.14f, Lowpass = 1300f, VibratoRate = 5.5f, VibratoDepth = 0.006f,
    };

    private static SynthVoice Bass(int note, float at, float seconds, float volume) => new()
    {
        Wave = Waveform.Triangle, Frequency = Hertz(note), Volume = volume, Delay = at, Attack = 0.006f, Decay = 0.08f, Sustain = 0.55f,
        Hold = MathF.Max(0f, seconds - 0.14f), Release = 0.06f, Lowpass = 700f,
    };

    private static SynthVoice Pad(int note, float at, float seconds, float volume, float release = 0.35f) => new()
    {
        Wave = Waveform.Saw, Frequency = Hertz(note), Volume = volume, Delay = at, Attack = 0.25f, Decay = 0.2f, Sustain = 0.8f,
        Hold = MathF.Max(0f, seconds - 0.45f), Release = release, Lowpass = 650f, VibratoRate = 4.5f, VibratoDepth = 0.004f,
    };

    private static SynthVoice Bell(int note, float at, float seconds, float volume) => new()
    {
        Wave = Waveform.Sine, Frequency = Hertz(note), Volume = volume, Delay = at, Attack = 0.004f, Decay = 0.35f, Sustain = 0.25f,
        Hold = MathF.Max(0f, seconds - 0.35f), Release = 0.4f, VibratoRate = 5f, VibratoDepth = 0.003f,
    };

    private static SynthVoice Brush(float at, float volume) => new()
    {
        Wave = Waveform.Noise, Frequency = 7000f, Volume = volume, Delay = at, Attack = 0.004f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 3200f,
    };
}
