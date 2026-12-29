using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// RETREAT's themes (R53). ACT2_STORY §7: "Sparrow's. Sun-warmed on a clean guitar, then Act One's drive once they land. No trace of
// Eaglet's". Written for the band.
//   Hook:  a lazy, skipping turn round the top of a major chord, off the beat as often as on it.
//   Riff:  Sparrow's, in G minor and its major: the game's own motif, which nobody has had to themselves since the first act.
//   Key:   B flat, and G minor under the motif: E flat, F, B flat. The act's one theme in the sun.
//   Pace:  134, twenty-four bars. Calm it is a guitar with nothing on it, a marimba on the off beats and a rim: nobody is in a hurry.
//   Tense: the same hook driven: a gallop on two guitars, the whole kit, brass under the motif. It is played from the moment the call ends.
// And two others: the dance band on the wireless, a long way off; and what is under the talk in the long room, which is the motif, very
// slow, with a floor that keeps going from under it. Ours; it quotes nobody's music. Not heard yet.
public static partial class Music
{
    /// <summary>RETREAT's theme on holiday; and from the call to the last door.</summary>
    public const string RetreatCalm = "music_retreat_calm";

    /// <inheritdoc cref="RetreatCalm"/>
    public const string RetreatTense = "music_retreat_tense";

    /// <summary>What the wireless on the beach plays; and what is under the talk in the long room.</summary>
    public const string RetreatWireless = "music_retreat_wireless", RetreatTaken = "music_retreat_taken";

    /// <summary>Beats a minute, and beats in the loop: twenty-four bars of four.</summary>
    public const float RetreatTempo = 134f;

    /// <inheritdoc cref="RetreatTempo"/>
    public const int RetreatBeats = 96;

    /// <summary>The dance band's pace and length: sixteen bars; and the long room's: eight, very slow.</summary>
    public const float RetreatWirelessTempo = 116f, RetreatTakenTempo = 60f;

    /// <inheritdoc cref="RetreatWirelessTempo"/>
    public const int RetreatWirelessBeats = 64, RetreatTakenBeats = 32;

    /// <summary>How far Sparrow's motif is moved, from D minor up to G minor, in semitones.</summary>
    private const int RetreatRaise = 5;

    /// <summary>The roots under each bar of a round of four: under the hook, and under the motif.</summary>
    private static readonly int[] RetreatSun = [46, 39, 41, 46], RetreatShade = [43, 38, 39, 41];

    /// <summary>The hook, over two bars: the beat, how long, the note.</summary>
    private static readonly (float At, float For, int Note)[] RetreatTurn =
        [(0f, 0.75f, 74), (0.75f, 0.75f, 77), (1.5f, 1f, 79), (2.5f, 0.5f, 77), (3f, 1f, 74), (4.5f, 0.5f, 75), (5f, 0.75f, 74), (5.75f, 0.75f, 72), (6.5f, 1.5f, 70)];

    /// <summary>RETREAT's own riff, as notes in the order they are played.</summary>
    public static IReadOnlyList<int> RetreatRiff => [.. RetreatTurn.Select(note => note.Note)];

    /// <summary>RETREAT's tune, as notes in the order they are played: Sparrow's motif in G minor, and the turn.</summary>
    public static IReadOnlyList<int> RetreatMelody => [.. Motif.Select(note => note.Note + RetreatRaise), .. RetreatRiff];

    private static ScoreTake PerformRetreat(bool tense, int sampleRate)
    {
        Band band = new(RetreatTempo, RetreatBeats, sampleRate, seed: 5301);
        for (int bar = 0; bar < RetreatBeats / 4; bar++)
        {
            RetreatBar(band, bar, tense);
        }

        // Eight bars of the hook, eight of the motif, and eight of both.
        for (int round = 0; round < RetreatBeats / 8; round++)
        {
            float start = round * 8f;
            bool motif = round >= 4;
            if (round is < 4 or >= 8)
            {
                RetreatHook(band, start, tense, under: motif);
            }

            if (motif)
            {
                foreach ((int note, float at, float held) in Motif)
                {
                    int raised = note + RetreatRaise + (round % 4 >= 2 && tense ? 12 : 0);
                    if (tense)
                    {
                        band.Lead(raised, start + at, held * 0.95f, 0.95f);
                        band.Brass(raised - 12, start + at, held * 0.8f, 0.07f, octaves: true);
                    }
                    else
                    {
                        band.Pick(raised, start + at, held, 0.85f);
                        band.Whistle(raised + 12, start + at, held * 0.9f, 0.035f);
                    }
                }
            }
        }

        return band.Mix(tense
            ? new BandMix { Level = ScoreTenseLevel, RhythmDrive = 9f, EchoBeats = 0.75f, EchoAmount = 0.16f }
            : new BandMix { Level = ScoreCalmLevel, RhythmDrive = 1.4f, EchoBeats = 1.5f, EchoAmount = 0.32f });
    }

    /// <summary>The hook, struck clean, or driven an octave up as well.</summary>
    private static void RetreatHook(Band band, float start, bool tense, bool under)
    {
        foreach ((float at, float held, int note) in RetreatTurn)
        {
            float loud = under ? 0.55f : 0.9f;
            band.Pick(note - (under ? 12 : 0), start + at, held, loud);
            if (tense && !under)
            {
                band.Lead(note, start + at, held * 0.9f, 0.85f);
            }
            else if (!tense)
            {
                band.Chime(note + 12, start + at, held, 0.035f);
            }
        }
    }

    /// <summary>One bar of what is under it.</summary>
    private static void RetreatBar(Band band, int bar, bool tense)
    {
        float start = bar * 4f;
        bool shade = bar is >= 8 and < 16;
        int root = (shade ? RetreatShade : RetreatSun)[bar % 4];
        if (!tense)
        {
            // Feet up: a rim on the two and the four, a shaken hat, and everything else leaning on the off beat.
            band.Drums(Drum.Kick, "X.....x.X.......", start, 0.25f, 0.6f);
            band.Drums(Drum.Rim, "....X.......X.x.", start, 0.25f, 0.6f);
            band.Drums(Drum.Hat, "x.xxx.xxx.xxx.xx", start, 0.25f, 0.4f);
            foreach ((float at, int up) in ((float, int)[])[(0f, 0), (1.5f, 7), (2.5f, 12), (3f, 7)])
            {
                band.Bass(root + (up > 7 ? 12 : 0), start + at, 0.6f, at == 0f ? 0.9f : 0.65f);
            }

            int third = shade && bar % 4 != 2 && bar % 4 != 3 ? 3 : 4;
            foreach (float at in (float[])[0.5f, 1.5f, 2.5f, 3.5f])
            {
                foreach (int up in (int[])[24, 24 + third, 31])
                {
                    band.Chime(root + up, start + at, 0.35f, 0.035f);
                }
            }

            return;
        }

        if (bar % 8 == 0)
        {
            band.Crash(start, 0.6f);
        }

        // Up and running: Act One's own gallop, a long and two shorts to every beat.
        band.Drums(Drum.Kick, "X.XXX.X.X.XXX.X.", start, 0.25f, 0.95f);
        band.Drums(Drum.Snare, bar % 8 == 7 ? "....X...X.XXXXXX" : "....X.......X..o", start, 0.25f);
        band.Drums(Drum.Hat, "x.xxx.xxx.xxx.xx", start, 0.25f, 0.6f);
        for (int beat = 0; beat < 4; beat++)
        {
            float on = start + beat;
            band.Bass(root, on, 0.45f, 1f);
            band.Bass(root, on + 0.5f, 0.22f, 0.8f);
            band.Bass(root, on + 0.75f, 0.22f, 0.8f);
            if (beat == 0)
            {
                band.Chord(root + 12 - (root > 43 ? 12 : 0), on, 0.9f, 0.9f);
                continue;
            }

            band.Chug(root + 12 - (root > 43 ? 12 : 0), on, 0.95f);
            band.Chug(root + 12 - (root > 43 ? 12 : 0), on + 0.5f, 0.75f);
            band.Chug(root + 12 - (root > 43 ? 12 : 0), on + 0.75f, 0.8f);
        }
    }

    /// <summary>
    /// The dance band: two reeds in sixths, a plucked bass that walks and a brush, sixteen bars in no hurry. Then what a small set on a beach leaves
    /// of it: nothing low, nothing high, a hiss, and the signal coming and going.
    /// </summary>
    public static short[] RenderRetreatWireless(int sampleRate = Synth.DefaultSampleRate)
    {
        Band band = new(RetreatWirelessTempo, RetreatWirelessBeats, sampleRate, seed: 5302);
        int[] roots = [41, 41, 46, 41, 43, 48, 41, 48];
        (int Bar, float At, float For, int Note)[] tune =
        [
            (0, 0f, 1.5f, 69), (0, 1.5f, 0.5f, 70), (0, 2f, 2f, 72), (1, 0f, 1f, 74), (1, 1f, 1f, 72), (1, 2f, 2f, 69), (2, 0f, 1.5f, 70), (2, 1.5f, 0.5f, 72), (2, 2f, 2f, 74), (3, 0f, 3f, 72),
            (4, 0f, 1.5f, 71), (4, 1.5f, 0.5f, 72), (4, 2f, 2f, 74), (5, 0f, 1f, 76), (5, 1f, 1f, 74), (5, 2f, 2f, 70), (6, 0f, 1f, 69), (6, 1f, 1f, 67), (6, 2f, 2f, 65), (7, 0f, 3f, 67),
        ];
        for (int bar = 0; bar < RetreatWirelessBeats / 4; bar++)
        {
            float start = bar * 4f;
            int root = roots[bar % 8];
            band.Bass(root, start, 0.9f, 0.7f);
            band.Bass(root + 7, start + 2f, 0.9f, 0.6f);
            band.Drums(Drum.Hat, "x...X.x.x...X.x.", start, 0.25f, 0.6f);
            foreach (float at in (float[])[1f, 3f])
            {
                foreach (int up in (int[])[12, 16, 19])
                {
                    band.Chime(root + up, start + at, 0.4f, 0.05f);
                }
            }
        }

        foreach ((int bar, float at, float held, int note) in tune)
        {
            foreach (int half in (int[])[0, 8])
            {
                band.Reeds(note, (bar + half) * 4f + at, held * 0.95f, 0.09f);
                band.Reeds(note - 9 + (note % 12 is 0 or 5 ? 1 : 0), (bar + half) * 4f + at, held * 0.95f, 0.05f);
            }
        }

        return ThroughASmallSet(band.Mix(new BandMix { Level = ScoreStealthLevel, RhythmDrive = 1.2f }).Loop, sampleRate);
    }

    /// <summary>What a wireless the size of a loaf does to music. The fading goes round a whole number of times, so the loop still joins.</summary>
    private static short[] ThroughASmallSet(short[] music, int sampleRate)
    {
        float low = 0f, high = 0f, lowBlend = 1f - MathF.Exp(-MathF.Tau * 420f / sampleRate), highBlend = 1f - MathF.Exp(-MathF.Tau * 2500f / sampleRate);
        float[] thin = new float[music.Length];
        uint noise = 90211;

        // Round twice and kept the second time, so that the filters are already where they will be when it comes round.
        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = 0; i < music.Length; i++)
            {
                float sample = music[i] / 32768f;
                low += (sample - low) * lowBlend;
                high += (sample - low - high) * highBlend;
                noise = noise * 1664525u + 1013904223u;
                float turn = i / (float)music.Length * MathF.Tau, fade = 0.82f + 0.12f * MathF.Sin(turn * 5f) + 0.06f * MathF.Sin(turn * 13f);
                thin[i] = MathF.Tanh(high * 3f) * fade + ((noise >> 16) / 32768f - 1f) * 0.012f;
            }
        }

        return Master(thin, ScoreStealthLevel);
    }

    /// <summary>What is under the talk in the long room: a heart, a held chord whose floor drops a step at a time, and Sparrow's motif at a quarter of its pace.</summary>
    public static short[] RenderRetreatTaken(int sampleRate = Synth.DefaultSampleRate)
    {
        Band band = new(RetreatTakenTempo, RetreatTakenBeats, sampleRate, seed: 5303);
        int[] floor = [31, 31, 30, 30, 29, 29, 26, 26];
        for (int bar = 0; bar < floor.Length; bar++)
        {
            float at = bar * 4f;
            band.Kick(at, 0.55f);
            band.Kick(at + 0.4f, 0.35f);
            band.Kick(at + 2f, 0.5f);
            band.Bass(floor[bar], at, 3.6f, 0.75f);
            band.Strings(floor[bar] + 24, at, 4.1f, 0.06f);
            band.Strings(58, at, 4.1f, 0.05f);
            band.Strings(bar % 4 == 3 ? 63 : 62, at, 4.1f, 0.05f);
            band.Tick(at + 1f, 0.04f, 1500f);
            band.Tick(at + 3f, 0.04f, 1500f);
        }

        foreach ((int note, float at, float held) in Motif)
        {
            band.Pick(note + RetreatRaise, at * 4f, held * 3.6f, 0.75f);
            band.Whistle(note + RetreatRaise + 12, at * 4f + 0.1f, held * 3.2f, 0.03f);
        }

        return band.Mix(new BandMix { Level = ScoreStealthLevel, RhythmDrive = 1.6f, EchoBeats = 1.5f, EchoAmount = 0.4f }).Loop;
    }
}
