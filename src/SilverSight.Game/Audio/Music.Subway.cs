using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// SUBWAY's theme (R46; ACT2_STORY §7): wheels over rail joints. Written for the band.
//   Hook:  a train's two-note horn, dropped a minor third and answered lower down, always a little ahead of the beat.
//   Riff:  Eaglet's, moved down to C. Calm, it is played on one muted string and comes round like a train: far
//          off, nearer, by you, and gone.
//   Key:   C minor.
//   Pace:  142, thirty-two bars. Under everything, calm or not, the clack of four wheels: two and two, and a gap.
//   Lead:  calm, the muted string. Tense, the guitar has the riff and the brass has the horn.
// Ours; it quotes nobody's music. Not heard yet.
public static partial class Music
{
    /// <summary>SUBWAY's theme while nobody is on to you; and when they are, and from the bell on.</summary>
    public const string SubwayCalm = "music_subway_calm";

    /// <inheritdoc cref="SubwayCalm"/>
    public const string SubwayTense = "music_subway_tense";

    /// <summary>Beats a minute, and beats in the loop: thirty-two bars of four.</summary>
    public const float SubwayTempo = 142f;

    /// <inheritdoc cref="SubwayTempo"/>
    public const int SubwayBeats = 128;

    /// <summary>How far Eaglet's riff is moved, from D down to C, in semitones.</summary>
    private const int SubwayRaise = -2;

    /// <summary>The roots under the riff's two bars, and under the horn's four.</summary>
    private static readonly int[] SubwayRoots = [36, 43], SubwayFalls = [36, 44, 41, 43];

    /// <summary>The hook, over two bars: the beat, how long, the note. The horn, and what answers it.</summary>
    private static readonly (float At, float For, int Note)[] SubwayHorn = [(0f, 1.25f, 63), (1.5f, 2f, 60), (3.5f, 0.5f, 58), (4f, 1.25f, 60), (5.5f, 1f, 55), (6.5f, 0.5f, 56), (7f, 1f, 58)];

    /// <summary>How loud the calm loop's muted string is in each round of four: a train that comes, passes and goes.</summary>
    private static readonly float[] SubwayNearness = [0.3f, 0.52f, 0.78f, 0.4f];

    /// <summary>SUBWAY's own riff, as notes in the order they are played: the horn.</summary>
    public static IReadOnlyList<int> SubwayRiff => [.. SubwayHorn.Select(note => note.Note)];

    /// <summary>SUBWAY's tune, as notes in the order they are played: Eaglet's riff in C, and the horn.</summary>
    public static IReadOnlyList<int> SubwayMelody => [.. EagletMotif.Select(note => note.Note + SubwayRaise), .. SubwayRiff];

    private static ScoreTake PerformSubway(bool tense, int sampleRate)
    {
        Band band = new(SubwayTempo, SubwayBeats, sampleRate, seed: 4601);
        const int rounds = SubwayBeats / RiffBeats;
        for (int round = 0; round < rounds; round++)
        {
            float start = round * RiffBeats;
            SubwayWheels(band, start, tense ? 0.05f : 0.035f + 0.045f * SubwayNearness[round % 4]);
            if (tense)
            {
                SubwayChase(band, start, round);
            }
            else
            {
                SubwayWalk(band, start, round);
            }
        }

        return band.Mix(tense
            ? new BandMix { Level = ScoreTenseLevel, RhythmDrive = 13f, EchoBeats = 0.75f, EchoAmount = 0.18f }
            : new BandMix { Level = ScoreCalmLevel, RhythmDrive = 3f, EchoBeats = 0.75f, EchoAmount = 0.34f });
    }

    /// <summary>Two bars of wheels: da-dum, da-dum, and a gap, once to a bar.</summary>
    private static void SubwayWheels(Band band, float start, float loud)
    {
        for (float bar = 0f; bar < RiffBeats; bar += 4f)
        {
            foreach ((float at, float hertz) in ((float, float)[])[(0f, 1500f), (0.25f, 1180f), (1f, 1500f), (1.25f, 1180f)])
            {
                band.Tick(start + bar + at, loud, hertz);
                band.Tick(start + bar + 2f + at * 0.5f, loud * 0.45f, hertz * 0.8f);
            }
        }
    }

    /// <summary>Two bars of the calm loop: a pulse on every beat, a low note held, and the riff on a muted string, near or far.</summary>
    private static void SubwayWalk(Band band, float start, int round)
    {
        bool horn = round % 8 >= 6;
        int root = horn ? SubwayFalls[round % 4] : SubwayRoots[0];
        band.Strings(root + 12, start, RiffBeats, 0.07f);
        band.Strings(root + 19, start, RiffBeats, 0.04f);
        for (int beat = 0; beat < RiffBeats; beat++)
        {
            band.Kick(start + beat, beat % 4 == 0 ? 0.85f : 0.5f);
            band.Bass((beat >= 4 && !horn ? SubwayRoots[1] - 12 : root) + (beat % 4 == 3 ? 12 : 0), start + beat, 0.42f, 0.72f);
            band.Bass(root, start + beat + 0.5f, 0.3f, 0.45f);
            if (beat % 4 == 2)
            {
                band.Rim(start + beat, 0.55f);
            }
        }

        if (horn)
        {
            // A long way down the tunnel.
            foreach ((float at, float held, int note) in SubwayHorn)
            {
                band.Brass(note - 12, start + at, held, 0.05f);
                band.Pick(note, start + at, held * 0.7f, 0.42f);
            }

            return;
        }

        foreach ((int note, float at, float held) in EagletMotif)
        {
            band.Pick(note + SubwayRaise, start + at, held * 0.55f, SubwayNearness[round % 4]);
        }
    }

    /// <summary>Two bars of the chase: a drum on every beat and between, the riff at the full, the horn over the top of it.</summary>
    private static void SubwayChase(Band band, float start, int round)
    {
        bool horn = round % 4 == 3, both = round % 8 >= 5;
        for (int bar = 0; bar < 2; bar++)
        {
            float at = start + bar * 4f;
            int root = horn ? SubwayFalls[(round / 4 * 2 + bar) % 4] : SubwayRoots[bar];
            band.Chord(root, at, 1.4f);
            band.Chord(root, at + 1.5f, 0.9f, 0.85f);
            band.Chord(root, at + 2.5f, 1.4f, 0.9f);
            for (float beat = 0f; beat < 4f; beat += 0.5f)
            {
                band.Bass(root, at + beat, 0.4f, beat % 1f == 0f ? 1f : 0.7f);
            }

            band.Drums(Drum.Kick, "X.o.X...X.o.X..o", at, 0.25f);
            band.Drums(Drum.Snare, bar == 1 && round % 4 == 3 ? "....X..o....XooX" : "....X.......X..o", at, 0.25f, 1.1f);
            band.Drums(Drum.Hat, "x.x.x.x.x.x.x.x.", at, 0.25f, 0.75f);
        }

        if (round % 2 == 0)
        {
            band.Crash(start, 0.55f);
        }

        if (!horn)
        {
            foreach ((int note, float at, float held) in EagletMotif)
            {
                band.Chug(note + SubwayRaise, start + at, 0.85f);
                band.Lead(note + SubwayRaise + 12, start + at, held * 0.95f);
            }
        }

        if (horn || both)
        {
            foreach ((float at, float held, int note) in SubwayHorn)
            {
                band.Brass(note, start + at, held, both ? 0.06f : 0.11f, octaves: true);
                if (horn)
                {
                    band.Lead(note + 12, start + at, held * 0.95f, 0.9f);
                }
            }
        }
    }
}