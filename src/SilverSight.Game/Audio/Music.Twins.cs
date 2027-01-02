using SilverSight.Engine.Audio;
using SilverSight.Sim;
using SilverSight.Sim.World;

namespace SilverSight.Game.Audio;

// The twins' two themes (HOTEL, R70): one hook between them, as they have one face between them.
//   Yin:    light, quick and sharp. The hook is on plucked strings, every note stopped as soon as it is struck, five notes to the octave as the
//           old lutes of Shanghai have it, and a note rolled by the fingertips wherever one would be held. Wood blocks; the guitar only jabs.
//   Yang:   the first half of the same hook at half the pace, two octaves down, on everybody at once: big drums, power chords, a gong. The lute
//           is still there, a long way up, as if her sister were watching.
//   Riff:   Sparrow's in both, each in a key of its own: the lead's, since it is Sparrow they are fighting.
// Calm is what they have to say to each other; the full band is the fight. Ours; they quote nobody's music. Not heard yet.
public static partial class Music
{
    /// <summary>The names the two are listed under: no level's, but whoever's fight it is.</summary>
    public const string YinName = "music_yin", YangName = "music_yang";

    /// <summary>Yin's theme while the twins talk, and while she fights.</summary>
    public const string YinCalm = "music_yin_calm", YinTense = "music_yin_tense";

    /// <summary>Yang's, the same.</summary>
    public const string YangCalm = "music_yang_calm", YangTense = "music_yang_tense";

    /// <summary>Beats a minute, and beats in the loop: twenty-four bars of four each.</summary>
    public const float YinTempo = 166f, YangTempo = 114f;

    /// <inheritdoc cref="YinTempo"/>
    public const int YinBeats = 96, YangBeats = 96;

    /// <summary>How far Sparrow's riff is moved for each, in semitones: up to F minor, and down to B minor.</summary>
    private const int YinRaise = 3, YangRaise = -3;

    /// <summary>Yin's hook over two bars, in F minor's five notes: the beat, how long it is held by being rolled (0 for a plain pluck), the note.</summary>
    private static readonly (float At, float Roll, int Note)[] YinHook =
    [
        (0f, 0f, 77), (0.25f, 0f, 80), (0.5f, 0f, 82), (1f, 0f, 80), (1.5f, 0f, 84), (1.75f, 0f, 82), (2f, 0f, 80), (2.5f, 0f, 77), (3f, 1f, 75),
        (4f, 0f, 77), (4.25f, 0f, 75), (4.5f, 0f, 72), (5f, 0f, 75), (5.5f, 0f, 77), (6f, 0f, 80), (6.5f, 0f, 77), (7f, 1f, 77),
    ];

    /// <summary>Yang's, over two bars, in B minor's: the beat, how long, the note.</summary>
    private static readonly (float At, float For, int Note)[] YangHook =
        [(0f, 0.9f, 47), (1f, 0.45f, 50), (1.5f, 1.4f, 52), (3f, 0.9f, 50), (4f, 1.4f, 54), (5.5f, 0.45f, 52), (6f, 0.9f, 50), (7f, 0.9f, 42)];

    /// <summary>Each hook, as notes in the order they are played.</summary>
    public static IReadOnlyList<int> YinRiff => [.. YinHook.Select(note => note.Note)];

    /// <inheritdoc cref="YinRiff"/>
    public static IReadOnlyList<int> YangRiff => [.. YangHook.Select(note => note.Note)];

    /// <summary>Each tune: Sparrow's riff, and the hook.</summary>
    public static IReadOnlyList<int> YinMelody => [.. Motif.Select(note => note.Note + YinRaise), .. YinRiff];

    /// <inheritdoc cref="YinMelody"/>
    public static IReadOnlyList<int> YangMelody => [.. Motif.Select(note => note.Note + YangRaise), .. YangRiff];

    /// <summary>A lute's string plucked and stopped: a hard bright start, a hair under the note, and gone in a fifth of a second.</summary>
    private static void Lute(Band band, int note, float at, float loud)
    {
        band.Colour(new SynthVoice
        {
            Wave = Waveform.Square, Duty = 0.24f, Frequency = Hertz(note), Volume = loud, Delay = band.At(at), Attack = 0.001f, Decay = 0.15f, Sustain = 0f, Hold = 0f, Release = 0.03f,
            Glide = 0.965f, GlideSeconds = 0.025f, Lowpass = 3600f, Highpass = 160f,
        });
        band.Colour(new SynthVoice
        {
            Wave = Waveform.Triangle, Frequency = Hertz(note + 12), Volume = loud * 0.5f, Delay = band.At(at), Attack = 0.0005f, Decay = 0.06f, Sustain = 0f, Hold = 0f, Release = 0.02f, Highpass = 300f,
        });
    }

    /// <summary>A note kept up by rolling it: struck eight times to the beat, swelling.</summary>
    private static void Rolled(Band band, int note, float at, float beats, float loud)
    {
        int strokes = (int)MathF.Round(beats * 8f);
        for (int i = 0; i < strokes; i++)
        {
            Lute(band, note, at + i * 0.125f, loud * (0.5f + 0.5f * i / strokes));
        }
    }

    /// <summary>A gong: partials that do not agree, sinking a little, for as long as it is let.</summary>
    private static void Gong(Band band, float at, float loud)
    {
        foreach ((float hertz, float level, float seconds) in ((float, float, float)[])[(98f, 1f, 2.6f), (147f, 0.6f, 2f), (233f, 0.45f, 1.5f), (371f, 0.25f, 0.9f)])
        {
            band.Colour(new SynthVoice
            {
                Wave = Waveform.Sine, Frequency = hertz, Volume = loud * level, Delay = band.At(at), Attack = 0.01f, Decay = seconds, Sustain = 0f, Hold = 0f, Release = 0.1f, Glide = 1.05f, GlideSeconds = 0.5f,
            });
        }
    }

    private static ScoreTake PerformYin(bool tense, int sampleRate)
    {
        Band band = new(YinTempo, YinBeats, sampleRate, seed: 7001);
        for (int round = 0; round < YinBeats / RiffBeats; round++)
        {
            // Twice six rounds: the hook twice, the riff over it, the hook an octave up, and the riff by itself and with everything.
            float start = round * RiffBeats;
            int turn = round % 6, up = turn == 3 ? 12 : 0;
            bool riff = turn is 2 or 4 or 5;
            YinFeet(band, start, turn, tense);
            foreach ((float at, float roll, int note) in YinHook)
            {
                if (turn == 4 && at >= 4f)
                {
                    continue;
                }

                float loud = tense ? 0.085f : 0.07f;
                if (roll > 0f)
                {
                    Rolled(band, note + up, start + at, roll, loud);
                }
                else
                {
                    Lute(band, note + up, start + at, loud);
                }

                // The guitar has the same notes an octave and a half below, cut as short.
                if (tense && at % 1f == 0f)
                {
                    band.Pick(note - 24, start + at, 0.3f, 0.95f);
                }
            }

            if (riff)
            {
                foreach ((int note, float at, float held) in Motif)
                {
                    if (tense)
                    {
                        band.Lead(note + YinRaise + 12, start + at, held * 0.9f, 1f);
                    }
                    else
                    {
                        band.Whistle(note + YinRaise + 12, start + at, held * 0.9f, 0.05f);
                    }
                }
            }
        }

        return band.Mix(tense
            ? new BandMix { Level = ScoreTenseLevel, RhythmDrive = 8f, EchoBeats = 0.5f, EchoAmount = 0.16f }
            : new BandMix { Level = ScoreStealthLevel, RhythmDrive = 2f, LeadDrive = 2f, EchoBeats = 0.75f, EchoAmount = 0.34f });
    }

    /// <summary>Two bars of what Yin dances on: wood blocks and a light kit, a bass that skips, and strings cut short.</summary>
    private static void YinFeet(Band band, float start, int turn, bool tense)
    {
        int[] roots = turn switch { 1 => [41, 39], 3 => [44, 39], 4 => [37, 39], 5 => [36, 39], _ => [41, 41] };
        for (int bar = 0; bar < roots.Length; bar++)
        {
            int root = roots[bar];
            float at = start + bar * 4f;
            foreach ((float step, int above) in ((float, int)[])[(0f, 0), (0.75f, 0), (1.5f, 12), (2f, 0), (2.75f, 7), (3.5f, 12)])
            {
                band.Bass(root + above - (root + above > 48 ? 12 : 0), at + step, 0.3f, tense ? 1f : 0.7f);
            }

            // Bows that bite and let go, on the off beats.
            foreach (float off in (float[])[0.5f, 1.5f, 2.5f, 3.5f])
            {
                band.Strings(root + 24, at + off, 0.22f, tense ? 0.05f : 0.035f);
                band.Strings(root + 31, at + off, 0.22f, tense ? 0.04f : 0.028f);
            }

            if (tense)
            {
                band.Chord(root, at, 0.5f, 0.95f);
                band.Chord(root, at + 1.5f, 0.3f, 0.8f);
                foreach (float chug in (float[])[0.75f, 1f, 2f, 2.25f, 2.75f, 3f, 3.25f, 3.75f])
                {
                    band.Chug(root, at + chug, 0.85f);
                }
            }
        }

        band.Drums(Drum.Rim, "x.ox.x.ox.x.x.oxx.ox.x.ox.xxx.xx", start, 0.25f, tense ? 0.7f : 0.55f);
        if (!tense)
        {
            band.Drums(Drum.Kick, "x.......x.......x.......x.......", start, 0.25f, 0.45f);
            return;
        }

        band.Crash(start, turn is 0 or 3 ? 0.5f : 0.2f);
        band.Drums(Drum.Kick, "X..x....X.x.....X..x....X.x...x.", start, 0.25f, 0.95f);
        band.Drums(Drum.Snare, turn is 2 or 5 ? "....X..o....X..o....X..oX.xxXxXX" : "....X..o....X..o....X..o....X.ox", start, 0.25f);
        band.Drums(Drum.Hat, "xxx.xxx.xxx.xxx.xxx.xxx.xxx.xxx.", start, 0.25f, 0.7f);
    }

    private static ScoreTake PerformYang(bool tense, int sampleRate)
    {
        Band band = new(YangTempo, YangBeats, sampleRate, seed: 7002);
        for (int round = 0; round < YangBeats / RiffBeats; round++)
        {
            float start = round * RiffBeats;
            int turn = round % 6;
            bool riff = turn is 2 or 3 or 5;
            YangTread(band, start, turn, tense);
            foreach ((float at, float held, int note) in YangHook)
            {
                if (tense)
                {
                    band.Chord(note - 12, start + at, held, 1f);
                    band.Pick(note, start + at, held, 0.8f);
                    band.Brass(note, start + at, held * 0.9f, 0.07f, octaves: true);
                    if (!riff)
                    {
                        band.Lead(note + 24, start + at, held * 0.95f, 0.75f);
                    }
                }
                else
                {
                    band.Pick(note, start + at, held, 0.6f);
                    band.Strings(note + 12, start + at, held * 0.9f, 0.03f);
                }
            }

            // Her sister's, from up on the balcony: the opening of it, once in every three rounds.
            if (turn % 3 == 1)
            {
                foreach ((float at, float roll, int note) in YinHook.Take(9))
                {
                    Lute(band, note + YangRaise - YinRaise + (roll > 0f ? 12 : 0), start + 4f + at * 0.5f, 0.04f);
                }
            }

            if (riff)
            {
                foreach ((int note, float at, float held) in Motif)
                {
                    if (tense)
                    {
                        band.Lead(note + YangRaise + 12, start + at, held * 0.95f, 1f);
                    }
                    else
                    {
                        band.Whistle(note + YangRaise, start + at, held * 0.9f, 0.05f);
                    }
                }
            }
        }

        return band.Mix(tense
            ? new BandMix { Level = ScoreTenseLevel, RhythmDrive = 13f, EchoBeats = 0.5f, EchoAmount = 0.14f }
            : new BandMix { Level = ScoreStealthLevel, RhythmDrive = 3f, LeadDrive = 2f, EchoBeats = 1f, EchoAmount = 0.36f });
    }

    /// <summary>Two bars of Yang coming: drums as big as a cart, a bass that leans on every beat, and the gong.</summary>
    private static void YangTread(Band band, float start, int turn, bool tense)
    {
        int root = turn is 2 or 5 ? 31 : 35;
        for (int beat = 0; beat < 8; beat++)
        {
            band.Bass(beat >= 6 ? 33 : root, start + beat, 0.8f, beat % 4 == 0 ? 1f : 0.75f);
            if (tense && beat % 2 == 1)
            {
                band.Chug(root, start + beat + 0.5f, 0.9f);
                band.Chug(root, start + beat + 0.75f, 0.7f);
            }
        }

        if (turn is 0 or 3)
        {
            Gong(band, start, tense ? 0.16f : 0.11f);
        }

        foreach ((float at, float hertz, float loud) in ((float, float, float)[])[(0f, 58f, 1f), (1.5f, 58f, 0.7f), (2f, 74f, 0.8f), (3f, 58f, 0.6f), (4f, 58f, 1f), (5.5f, 58f, 0.7f), (6f, 74f, 0.8f), (6.75f, 92f, 0.6f), (7f, 74f, 0.8f), (7.5f, 58f, 0.9f)])
        {
            band.Tom(start + at, hertz, loud * (tense ? 0.9f : 0.5f));
        }

        if (!tense)
        {
            return;
        }

        band.Crash(start, turn is 0 or 3 ? 0.6f : 0.25f);
        band.Drums(Drum.Kick, "X.....X.X...X...X.....X.X..xX.X.", start, 0.25f);
        band.Drums(Drum.Snare, turn == 5 ? "....X.......X.......X...X.X.XXXX" : "....X.......X..o....X.......X.oo", start, 0.25f);
        band.Drums(Drum.Hat, "x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.", start, 0.25f, 0.8f);
    }
}

public sealed partial class SoundDirector
{
    /// <summary>The pair of loops for a mission with the twins in it: Yin's from the moment they speak, Yang's once her sister is down, and the level's own before and after; null for any other. Pure.</summary>
    public static (string Calm, string Tense)? ThemeOfTheTwins(GameSim sim) =>
        sim.Level.Def.Mission?.Twins is null ? null
        : sim.Twins is TwinsStage.None or TwinsStage.Over ? Music.ThemeOf(sim.Level.Def.Id)
        : sim.YangsTurn ? (Music.YangCalm, Music.YangTense)
        : (Music.YinCalm, Music.YinTense);
}
