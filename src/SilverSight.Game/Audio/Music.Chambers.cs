using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// CHAMBERS' theme (R44; ACT2_STORY §7): a held breath. Written for the band.
//   Hook:  a low swing of six notes, out and back over two bars like something hung from a high ceiling.
//   Riff:  Eaglet's, moved up to F sharp. Calm, it is never whole at first: one muted string plays a few notes
//          of it, stops as if at a noise, and the next time gets a little further.
//   Key:   F sharp minor.
//   Pace:  96, twenty-four bars, in half time: the slowest of the act so far, and the only one with its back
//          beat on the third beat of the bar.
//   Lead:  calm, nobody. Tense begins on the first note of the riff, whole, because that is what comes back on
//          the shot after the silence of the count (SoundDirector).
// Ours; it quotes nobody's music. Not heard yet.
public static partial class Music
{
    /// <summary>CHAMBERS' theme while nobody is on to you; and when they are, and from the shot on.</summary>
    public const string ChambersCalm = "music_chambers_calm";

    /// <inheritdoc cref="ChambersCalm"/>
    public const string ChambersTense = "music_chambers_tense";

    /// <summary>Beats a minute, and beats in the loop: twenty-four bars of four.</summary>
    public const float ChambersTempo = 96f;

    /// <inheritdoc cref="ChambersTempo"/>
    public const int ChambersBeats = 96;

    /// <summary>How far Eaglet's riff is moved, from D up to F sharp, in semitones.</summary>
    private const int ChambersRaise = 4;

    /// <summary>The roots under the riff's two bars, and under the swing's four.</summary>
    private static readonly int[] ChambersRoots = [42, 37], ChambersFalls = [42, 38, 43, 37];

    /// <summary>The hook, over two bars: the beat, how long, the note.</summary>
    private static readonly (float At, float For, int Note)[] ChambersSwing = [(0f, 1.5f, 54), (1.5f, 0.5f, 57), (2f, 2f, 61), (4f, 1.5f, 62), (5.5f, 0.5f, 61), (6f, 2f, 56)];

    /// <summary>How many of the riff's notes each round of the calm loop gets through before it stops: two bars to a round.</summary>
    private static readonly int[] ChambersReach = [0, 4, 7, 0, 7, 10, 0, 14, 0, 4, 14, 0];

    /// <summary>CHAMBERS' own riff, as notes in the order they are played: the swing.</summary>
    public static IReadOnlyList<int> ChambersRiff => [.. ChambersSwing.Select(note => note.Note)];

    /// <summary>CHAMBERS' tune, as notes in the order they are played: Eaglet's riff in F sharp, and the swing.</summary>
    public static IReadOnlyList<int> ChambersMelody => [.. EagletMotif.Select(note => note.Note + ChambersRaise), .. ChambersRiff];

    private static ScoreTake PerformChambers(bool tense, int sampleRate)
    {
        Band band = new(ChambersTempo, ChambersBeats, sampleRate, seed: 4401);
        const int rounds = ChambersBeats / RiffBeats;
        for (int round = 0; round < rounds; round++)
        {
            float start = round * RiffBeats;
            if (tense)
            {
                ChambersFight(band, start, round);
            }
            else
            {
                ChambersWait(band, start, round);
            }
        }

        return band.Mix(tense
            ? new BandMix { RhythmDrive = 11f, EchoBeats = 1f, EchoAmount = 0.25f }
            : new BandMix { Level = ScoreStealthLevel, RhythmDrive = 2f, EchoBeats = 0.75f, EchoAmount = 0.3f });
    }

    /// <summary>Two bars of the calm loop: a string held from end to end, a pulse of two soft strokes, and as much of the riff as dares.</summary>
    private static void ChambersWait(Band band, float start, int round)
    {
        band.Strings(54, start, RiffBeats, 0.1f);
        band.Strings(round % 4 == 3 ? 62 : 61, start, RiffBeats, 0.055f);
        for (float bar = 0f; bar < RiffBeats; bar += 4f)
        {
            // A heart: two strokes and a wait.
            band.Kick(start + bar, 0.6f);
            band.Kick(start + bar + 0.5f, 0.4f);
            band.Bass(42 - 12, start + bar, 0.9f, 0.7f);
            band.Tick(start + bar + 2f, 0.04f, 1500f);
        }

        int reach = ChambersReach[round];
        for (int i = 0; i < reach; i++)
        {
            (int note, float at, float held) = EagletMotif[i];
            band.Pick(note + ChambersRaise, start + at, held * 0.6f, 0.62f);
        }

        if (reach == 0)
        {
            foreach ((float at, float held, int note) in ChambersSwing)
            {
                band.Strings(note - 12, start + at, held, 0.09f);
            }
        }
    }

    /// <summary>Two bars of the fight: the riff at the full for four rounds, the swing in the brass for two, and round again with both.</summary>
    private static void ChambersFight(Band band, float start, int round)
    {
        bool swing = round % 6 >= 4, both = round is >= 6 and < 10;
        for (int bar = 0; bar < 2; bar++)
        {
            float at = start + bar * 4f;
            int root = swing ? ChambersFalls[(round * 2 + bar) % 4] : ChambersRoots[bar];
            band.Chord(root, at, 2.4f);
            band.Chord(root, at + 2.5f, 1.4f, 0.9f);
            for (float beat = 0f; beat < 4f; beat += 0.5f)
            {
                band.Bass(root - 12, at + beat, 0.42f, beat % 2f == 0f ? 1f : 0.72f);
            }

            // Half time: the snare once a bar, on the third beat, with toms rolling up to it.
            band.Drums(Drum.Kick, "X..x..X...X..x..", at, 0.25f);
            band.Drums(Drum.Snare, bar == 1 && round % 2 == 1 ? "........X....ooX" : "........X.......", at, 0.25f, 1.15f);
            band.Drums(Drum.OpenHat, "x...x...x...x...", at, 0.25f, 0.8f);
            band.Drums(Drum.Hat, "..x...x...x.x.x.", at, 0.25f, 0.8f);
            foreach ((float beat, float hertz) in ((float, float)[])[(1.25f, 120f), (1.5f, 105f), (1.75f, 90f)])
            {
                band.Tom(at + beat, hertz, 0.8f);
            }
        }

        band.Crash(start, 0.6f);
        if (!swing)
        {
            foreach ((int note, float at, float held) in EagletMotif)
            {
                band.Chug(note + ChambersRaise, start + at, 0.85f);
                band.Lead(note + ChambersRaise + 12, start + at, held * 0.96f);
            }
        }

        if (swing || both)
        {
            foreach ((float at, float held, int note) in ChambersSwing)
            {
                band.Brass(note, start + at, held, both ? 0.06f : 0.11f, octaves: true);
                if (swing)
                {
                    band.Lead(note + 12, start + at, held * 0.96f, 0.9f);
                }
            }
        }
    }
}