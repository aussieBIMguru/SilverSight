using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// BARRACKS' own theme (Gavin, 23 Dec 2026: "a slower/espionage/spier theme vs the upbeat platform one";
// "each level is unique theme songs"). Sixteen slow bars in D minor: a walking plucked bass, brushes with
// a swing in them, a few vibraphone notes, and the game's motif on a guitar with a tremble in it, answered
// by a muted horn. A field drum rolls quietly into every fourth bar, which is all the army it gets until
// the alarm. Then the same bars are played hard: a backbeat, the bass doubled and driven, guitar stabs off
// the beat, brass, and the tune an octave up. Ours; nothing here quotes or imitates anyone's music.
public static partial class Music
{
    /// <summary>BARRACKS' theme while nobody knows you are there, and with the alarm up.</summary>
    public const string BarracksCalm = "music_barracks_calm";

    /// <inheritdoc cref="BarracksCalm"/>
    public const string BarracksTense = "music_barracks_tense";

    /// <summary>Beats a minute of BARRACKS' theme, and how many beats it is: sixteen bars at a walk.</summary>
    public const float BarracksTempo = 96f;

    /// <inheritdoc cref="BarracksTempo"/>
    public const int BarracksBeats = 64;

    // Each bar's chord: the bass's root and whether the third is minor. The motif's own chords first.
    private static readonly (int Root, bool Minor)[] BarracksBars =
    [
        (38, true), (38, true), (34, false), (33, false),
        (38, true), (43, true), (34, false), (33, false),
        (38, true), (38, true), (41, false), (43, true),
        (34, false), (33, false), (38, true), (38, true),
    ];

    // The horn's answer to the motif: the bar (from 0), the beat in it, how long, the note.
    private static readonly (int Bar, float Beat, float For, int Note)[] BarracksAnswer =
    [
        (10, 0f, 1.5f, 69), (10, 1.5f, 0.5f, 72), (10, 2f, 2f, 77),
        (11, 0f, 1f, 74), (11, 1f, 1f, 70), (11, 2f, 2f, 67),
        (12, 0f, 3f, 65), (13, 0f, 1.5f, 64), (13, 1.5f, 0.5f, 61), (13, 2f, 2f, 57),
        (14, 0f, 4f, 62),
    ];

    /// <inheritdoc cref="BarracksCalm"/>
    public static short[] RenderBarracksCalm(int sampleRate = Synth.DefaultSampleRate) => RenderBarracks(BarracksCalm, tense: false, sampleRate).Loop;

    /// <inheritdoc cref="BarracksCalm"/>
    public static short[] RenderBarracksTense(int sampleRate = Synth.DefaultSampleRate) => RenderBarracks(BarracksTense, tense: true, sampleRate).Loop;

    /// <summary>The horn's answer to the motif, as notes in the order they are played: what tells this theme from the others.</summary>
    public static IReadOnlyList<int> BarracksRiff => [.. BarracksAnswer.Select(note => note.Note)];

    private static ScoreTake RenderBarracks(string name, bool tense, int sampleRate)
    {
        float beat = 60f / BarracksTempo;
        int length = (int)MathF.Round(BarracksBeats * beat * sampleRate);
        List<SynthVoice> voices = [];
        float[] guitar = new float[length], stabs = new float[length];
        uint seed = 777;

        for (int bar = 0; bar < BarracksBars.Length; bar++)
        {
            (int root, bool minor) = BarracksBars[bar];
            float start = bar * 4f;
            int third = minor ? 3 : 4;

            // The bass walks: root, third, fifth, and a step towards the next bar's root. Tense, it is
            // played twice as often and an octave is added on top.
            int next = BarracksBars[(bar + 1) % BarracksBars.Length].Root;
            int[] walk = [root, root + third, root + 7, next + (next > root ? -1 : 1)];
            for (int step = 0; step < (tense ? 8 : 4); step++)
            {
                int note = walk[tense ? step / 2 : step] + (tense && step % 2 == 1 ? 12 : 0);
                float at = (start + step * (tense ? 0.5f : 1f)) * beat, held = (tense ? 0.4f : 0.8f) * beat;
                voices.Add(Bass(note, at, held, tense ? 0.62f : 0.55f));
                voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(note), Volume = 0.3f, Delay = at, Attack = 0.004f, Decay = 0.1f, Sustain = 0.5f, Hold = held * 0.5f, Release = 0.06f });
            }

            // Brushes with a swing: on the beat, and two thirds of the way to the next.
            for (int tick = 0; tick < 4; tick++)
            {
                voices.Add(Brush((start + tick) * beat, 0.05f));
                voices.Add(Brush((start + tick + 0.67f) * beat, tense ? 0.05f : 0.03f));
                if (tense)
                {
                    voices.Add(Brush((start + tick + 0.33f) * beat, 0.03f));
                }
            }

            // Two and four: a rim when calm, a snare with a body when not. One on the first beat under it.
            foreach (float at in (float[])[1f, 3f])
            {
                float when = (start + at) * beat;
                if (tense)
                {
                    voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 5200f, Volume = 0.42f, Delay = when, Attack = 0.001f, Decay = 0.11f, Sustain = 0f, Hold = 0f, Release = 0.05f, Lowpass = 3600f });
                    voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = 195f, Sweep = 0.7f, Volume = 0.36f, Delay = when, Attack = 0.001f, Decay = 0.07f, Sustain = 0f, Hold = 0f, Release = 0.03f });
                }
                else
                {
                    // R35: under the rim a quiet snare, and a second drum on the three, so that the walk has a
                    // backbeat while it is still quiet (Gavin: a driving beat everywhere but the stealth missions).
                    voices.Add(new SynthVoice { Wave = Waveform.Square, Frequency = 820f, Duty = 0.3f, Volume = 0.1f, Delay = when, Attack = 0.0005f, Decay = 0.018f, Sustain = 0f, Hold = 0f, Release = 0.005f, Lowpass = 2600f });
                    voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 5200f, Volume = 0.22f, Delay = when, Attack = 0.001f, Decay = 0.09f, Sustain = 0f, Hold = 0f, Release = 0.04f, Lowpass = 3600f });
                }
            }

            foreach (float at in tense ? (float[])[0f, 2f, 2.67f] : [0f, 2f])
            {
                voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = 118f, Sweep = 0.38f, Volume = tense ? 0.9f : 0.5f, Delay = (start + at) * beat, Attack = 0.001f, Decay = 0.13f, Sustain = 0f, Hold = 0f, Release = 0.05f });
            }

            // The army: a field drum rolling into every fourth bar. Barely there when calm.
            if (bar % 4 == 3)
            {
                for (int stroke = 0; stroke < 8; stroke++)
                {
                    float loud = (tense ? 0.2f : 0.07f) * (0.5f + stroke / 14f);
                    voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 4200f, Volume = loud, Delay = (start + 3f + stroke * 0.125f) * beat, Attack = 0.001f, Decay = 0.04f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 3000f });
                }
            }

            // A vibraphone: two notes of the chord, off the beat, left to ring. Tense, brass stabs it instead.
            if (tense)
            {
                foreach (float at in (float[])[1.5f, 3.5f])
                {
                    voices.Add(Horn(root + 24, (start + at) * beat, 0.3f * beat, 0.2f));
                    voices.Add(Horn(root + 24 + third, (start + at) * beat, 0.3f * beat, 0.17f));
                    voices.Add(Horn(root + 31, (start + at) * beat, 0.3f * beat, 0.15f));
                    AddString(stabs, sampleRate, root + 12, (start + at) * beat, 0.3f * beat, 0.5f, 0.4f, ref seed);
                    AddString(stabs, sampleRate, root + 19, (start + at) * beat, 0.3f * beat, 0.45f, 0.4f, ref seed);
                }
            }
            else if (bar % 2 == 0)
            {
                voices.Add(Bell(root + 36, (start + 1.5f) * beat, 2f * beat, 0.16f));
                voices.Add(Bell(root + 36 + third, (start + 2.5f) * beat, 1.5f * beat, 0.13f));
            }

            voices.Add(Pad(root + 12, start * beat, 3.6f * beat, tense ? 0.07f : 0.1f));
            voices.Add(Pad(root + 19, start * beat, 3.6f * beat, tense ? 0.05f : 0.08f));
        }

        // The motif over bars 4 to 7 at half its written speed, on a guitar that trembles; the answer on a horn.
        foreach ((int note, float at, float held) in Motif)
        {
            float when = (16f + at * 2f) * beat, seconds = held * 2f * beat;
            AddString(guitar, sampleRate, note + (tense ? 12 : 0), when, seconds, 0.7f, 1.8f, ref seed);
            if (tense)
            {
                voices.Add(SynthLead(note + 12, 1f, when, seconds, 0.1f));
            }
        }

        foreach ((int bar, float at, float held, int note) in BarracksAnswer)
        {
            float when = (bar * 4f + at) * beat;
            voices.Add(Horn(note, when, held * beat, tense ? 0.3f : 0.24f));
            if (tense)
            {
                voices.Add(Horn(note + 12, when, held * beat, 0.16f));
            }
        }

        // The tremble: the guitar's level rocked six times a second, before the amplifier.
        for (int i = 0; i < guitar.Length; i++)
        {
            guitar[i] *= 0.72f + 0.28f * MathF.Sin(MathF.Tau * 6f * i / sampleRate);
        }

        Amplify(guitar, tense ? 4f : 1.6f, sampleRate);
        Amplify(stabs, 8f, sampleRate);

        short[] synth = ToLoop(Synth.Render(new SfxPreset(name, voices) { Volume = 0.55f }, sampleRate), BarracksBeats * beat, sampleRate);
        float[] mixed = new float[length];
        for (int i = 0; i < length; i++)
        {
            mixed[i] = synth[i] / 32768f * (tense ? 1f : 0.9f) + guitar[i] * (tense ? 0.3f : 0.36f) + stabs[i] * 0.22f;
        }

        // Brought to the score's levels (R35), so no mission is quieter than PLATFORM.
        return new ScoreTake(Master(mixed, tense ? ScoreTenseLevel : ScoreCalmLevel), DrumBeatShare(voices, beat, BarracksBeats));
    }
}
