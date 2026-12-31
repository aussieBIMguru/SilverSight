using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// SURFACE's theme (R56). One person on a very large field, and everything in the air and on the snow coming at them.
//   Hook:   a high, cold whistle over four bars: up a fifth, over the top by half a step, and a long way down to where it doesn't quite settle.
//   Riff:   Eaglet's at its hardest (ACT2_STORY §7: nobody is helping): the guitars, the bass and both feet all play it at once, in one block.
//   Key:    C sharp minor, which was LAIR's: the other time somebody went in alone. Under the hook the bass goes C sharp, A, F sharp, G sharp.
//   Pace:   172, thirty-two bars, with the snare on every off beat: a run in deep snow, always falling forward. No other theme has its back
//           beat there: they put it on two and four, or halve it, or march.
//   Colour: the whistle, glass bells an octave over it, and a rotor's chop, four to the beat, that never quite goes away.
// Calm is what is heard until the first relay is out: the chop, the feet, and the whistle by itself. Ours; it quotes nobody's music. Not heard yet.
public static partial class Music
{
    /// <summary>SURFACE's theme before the first relay is out; and from then on.</summary>
    public const string SurfaceCalm = "music_surface_calm";

    /// <inheritdoc cref="SurfaceCalm"/>
    public const string SurfaceTense = "music_surface_tense";

    /// <summary>Beats a minute, and beats in the loop: thirty-two bars of four.</summary>
    public const float SurfaceTempo = 172f;

    /// <inheritdoc cref="SurfaceTempo"/>
    public const int SurfaceBeats = 128;

    /// <summary>How far Eaglet's riff is moved from where it was written, in semitones.</summary>
    private const int SurfaceRaise = -1;

    /// <summary>The hook, over four bars: the beat, how long, the note.</summary>
    private static readonly (float At, float For, int Note)[] SurfaceWhistle =
    [
        (0f, 3f, 73), (3f, 1f, 80), (4f, 2.5f, 81), (6.5f, 0.5f, 80), (7f, 1f, 76),
        (8f, 2f, 78), (10f, 1f, 76), (11f, 1f, 73), (12f, 3f, 72), (15f, 1f, 68),
    ];

    /// <summary>The bass's root in each bar of the hook.</summary>
    private static readonly int[] SurfaceRoots = [37, 33, 30, 32];

    /// <summary>SURFACE's own riff, as notes in the order they are played.</summary>
    public static IReadOnlyList<int> SurfaceRiff => [.. SurfaceWhistle.Select(note => note.Note)];

    /// <summary>SURFACE's tune: Eaglet's riff, and the hook.</summary>
    public static IReadOnlyList<int> SurfaceMelody => [.. EagletMotif.Select(note => note.Note + SurfaceRaise), .. SurfaceRiff];

    private static ScoreTake PerformSurface(bool tense, int sampleRate)
    {
        const int phrase = 16;
        Band band = new(SurfaceTempo, SurfaceBeats, sampleRate, seed: 5601);
        for (int turn = 0; turn < SurfaceBeats / phrase; turn++)
        {
            // The riff twice, the hook twice, and round again; the last time, the hook with the riff under it.
            float start = turn * phrase;
            bool riff = turn is 0 or 1 or 4 or 5 or 7, hook = turn is 2 or 3 or 6 or 7;
            for (int half = 0; half < phrase / RiffBeats; half++)
            {
                float at = start + half * RiffBeats;
                SurfaceKit(band, at, tense, block: riff && !hook, fill: half == 1 && turn % 2 == 1);
                Chop(band, at, tense);
                if (riff)
                {
                    SurfaceBlock(band, at, tense, over: hook);
                }
                else
                {
                    SurfaceGround(band, at, half * 2, tense);
                }
            }

            if (hook || !tense)
            {
                foreach ((float at, float held, int note) in SurfaceWhistle)
                {
                    band.Whistle(note, start + at, held * 0.95f, tense ? 0.16f : hook ? 0.14f : 0.07f);
                    band.Chime(note + 12, start + at, held, tense ? 0.06f : 0.05f);
                    if (tense)
                    {
                        band.Lead(note, start + at, held * 0.95f, 0.9f, bend: held >= 2.5f ? 1 : 0);
                    }
                }
            }
        }

        return band.Mix(tense
            ? new BandMix { Level = ScoreTenseLevel, RhythmDrive = 10f, EchoBeats = 1.5f, EchoAmount = 0.22f }
            : new BandMix { Level = ScoreCalmLevel, RhythmDrive = 4f, LeadDrive = 3f });
    }

    /// <summary>The riff as one block: the guitars, the bass and, from <see cref="SurfaceKit"/>, the feet.</summary>
    private static void SurfaceBlock(Band band, float start, bool tense, bool over)
    {
        foreach ((int note, float at, float held) in EagletMotif)
        {
            int moved = note + SurfaceRaise;
            band.Pick(moved, start + at, held * 0.85f, tense ? 1f : 0.6f);
            band.Bass(moved - 12 >= 44 ? moved - 24 : moved - 12, start + at, held * 0.85f, 1f);
            if (tense)
            {
                band.Chord(at < 4f ? 37 : 32, start + at, held * 0.6f, held >= 1f ? 0.9f : 0.5f);
                if (!over)
                {
                    band.Lead(moved + 12, start + at, held * 0.9f, 0.85f);
                }
            }
        }
    }

    /// <summary>What is under the hook, for two of its bars: quavers on the root, and a chord held across the bar.</summary>
    private static void SurfaceGround(Band band, float start, int bar, bool tense)
    {
        for (int b = 0; b < 2; b++)
        {
            int root = SurfaceRoots[bar + b];
            float at = start + b * 4f;
            for (int quaver = 0; quaver < 8; quaver++)
            {
                band.Bass(quaver == 7 ? root + 7 : root, at + quaver * 0.5f, 0.42f, quaver % 2 == 0 ? 1f : 0.75f);
                if (tense && quaver > 1)
                {
                    band.Chug(root < 32 ? root + 12 : root, at + quaver * 0.5f, quaver % 2 == 0 ? 0.9f : 0.65f);
                }
            }

            band.Strings(root + 24, at, 3.8f, tense ? 0.05f : 0.07f);
            if (tense)
            {
                band.Chord(root < 32 ? root + 12 : root, at, 0.95f);
            }
        }
    }

    /// <summary>Two bars of the kit. In a block the feet play the riff's own rhythm; otherwise they are on the beat, with the snare always after it.</summary>
    private static void SurfaceKit(Band band, float start, bool tense, bool block, bool fill)
    {
        if (!tense)
        {
            band.Drums(Drum.Kick, "X.x.X.x.X.x.X.x.", start, 0.5f, 0.65f);
            band.Drums(Drum.Rim, ".x.x.x.x.x.x.x.x", start, 0.5f, 0.35f);
            band.Drums(Drum.Hat, "x.x.x.x.x.x.x.x.", start, 0.5f, 0.4f);
            return;
        }

        band.Crash(start, block ? 0.7f : 0.45f);
        band.Drums(Drum.Kick, block ? "X.X.XXX.X.X.X.XXX.X.XXX.X.X.X.XX" : "X...X...X...X...X...X...X...X.xx", start, 0.25f, 0.95f);
        band.Drums(Drum.Snare, fill ? ".X.X.X.X.X.XXXXX" : ".X.X.X.X.X.X.X.X", start, 0.5f, 0.85f);
        band.Drums(Drum.Hat, "X.X.X.X.X.X.X.X.", start, 0.5f, 0.7f);
        if (fill)
        {
            for (int i = 0; i < 4; i++)
            {
                band.Tom(start + 7f + i * 0.25f, 190f - i * 28f, 0.8f);
            }
        }
    }

    /// <summary>The rotor: a soft thud of air four times to the beat, coming nearer and going off again over the two bars.</summary>
    private static void Chop(Band band, float start, bool tense)
    {
        const int strokes = RiffBeats * 4;
        for (int i = 0; i < strokes; i++)
        {
            float near = 0.55f + 0.45f * MathF.Sin(MathF.Tau * i / strokes);
            band.Colour(new SynthVoice
            {
                Wave = Waveform.Noise, Frequency = 1800f, Volume = (tense ? 0.05f : 0.09f) * near * (i % 4 == 0 ? 1.2f : 0.85f), Delay = band.At(start + i * 0.25f),
                Attack = 0.012f, Decay = 0.045f, Sustain = 0f, Hold = 0f, Release = 0.02f, Highpass = 110f, Lowpass = 620f,
            });
        }
    }
}
