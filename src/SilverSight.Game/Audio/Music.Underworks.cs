using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// UNDERWORKS (R50) has two themes, and both riffs are in both: whoever is down there is somebody we know.
//
// The caves'. Machines in a hole in the ground, and an old tune coming up through the floor.
//   Hook:  a lurch: off the root to the note that fits worst with it, and down again a half step short.
//   Riffs: Sparrow's at half its pace on a bent string, from the first bar; Eaglet's under it on the guitar, in a ninth key.
//   Pace:  100, twenty-four bars, with a pump's stroke on every beat and struck iron where a snare would be.
// Sparrow's own. The two riffs at each other's throats, a phrase each, and at last both at once.
//   Hook:  a run down in threes against the four, which nothing else in the score does.
//   Riffs: Eaglet's as it was written, in D; Sparrow's answers it, in D as well, up on the lead.
//   Pace:  190, the quickest there is, forty bars, a kick on every beat and no rest anywhere.
// Ours; they quote nobody's music. Not heard yet.
public static partial class Music
{
    /// <summary>UNDERWORKS' theme with nobody after you; and with everybody.</summary>
    public const string UnderworksCalm = "music_underworks_calm";

    /// <inheritdoc cref="UnderworksCalm"/>
    public const string UnderworksTense = "music_underworks_tense";

    /// <summary>The theme of the fight at its end: while people talk; and once the shooting starts.</summary>
    public const string SparrowDuelCalm = "music_sparrow_duel_calm";

    /// <inheritdoc cref="SparrowDuelCalm"/>
    public const string SparrowDuelTense = "music_sparrow_duel_tense";

    /// <summary>The name the fight's theme is listed under: no level's, but what <see cref="DuelThemeOf"/> is made from.</summary>
    public const string SparrowDuelName = "music_sparrow_duel";

    /// <summary>Beats a minute, and beats in the loop: the caves'.</summary>
    public const float UnderworksTempo = 100f;

    /// <inheritdoc cref="UnderworksTempo"/>
    public const int UnderworksBeats = 96;

    /// <summary>Beats a minute, and beats in the loop: the fight's.</summary>
    public const float SparrowDuelTempo = 190f;

    /// <inheritdoc cref="SparrowDuelTempo"/>
    public const int SparrowDuelBeats = 160;

    /// <summary>How far each riff is moved in the caves, in semitones: into the same key as the other.</summary>
    private const int UnderworksRaise = -1;

    private static readonly int[] UnderworksRoots = [37, 37, 38, 36];

    /// <summary>The caves' hook, over two bars: the beat, how long, the note.</summary>
    private static readonly (float At, float For, int Note)[] UnderworksLurch =
        [(0f, 0.7f, 49), (0.75f, 0.7f, 55), (1.5f, 1.4f, 54), (3f, 0.9f, 49), (4f, 0.7f, 48), (4.75f, 0.7f, 56), (5.5f, 1.4f, 54), (7f, 0.9f, 50)];

    /// <summary>The fight's hook, over two bars: three quavers down, and three, against the beat.</summary>
    private static readonly (float At, float For, int Note)[] SparrowDuelRun =
    [
        (0f, 0.45f, 74), (0.5f, 0.45f, 70), (1f, 0.45f, 69), (1.5f, 0.45f, 72), (2f, 0.45f, 69), (2.5f, 0.45f, 67), (3f, 0.45f, 70), (3.5f, 0.45f, 67),
        (4f, 0.45f, 65), (4.5f, 0.45f, 69), (5f, 0.45f, 65), (5.5f, 0.45f, 64), (6f, 0.95f, 61), (7f, 0.95f, 64),
    ];

    /// <summary>UNDERWORKS' own riff, as notes in the order they are played.</summary>
    public static IReadOnlyList<int> UnderworksRiff => [.. UnderworksLurch.Select(note => note.Note)];

    /// <summary>UNDERWORKS' tune: Sparrow's riff, Eaglet's, and the lurch.</summary>
    public static IReadOnlyList<int> UnderworksMelody => [.. EagletMotif.Select(note => note.Note + UnderworksRaise), .. Motif.Select(note => note.Note + UnderworksRaise), .. UnderworksRiff];

    /// <summary>The fight's own riff, as notes in the order they are played.</summary>
    public static IReadOnlyList<int> SparrowDuelRiff => [.. SparrowDuelRun.Select(note => note.Note)];

    /// <summary>The fight's tune: one riff, the other, and the run.</summary>
    public static IReadOnlyList<int> SparrowDuelMelody => [.. EagletMotif.Select(note => note.Note), .. Motif.Select(note => note.Note + 12), .. SparrowDuelRiff];

    /// <summary>The theme of a level's duel, calm for what is said before it and tense for the fight; null where the level's own plays on.</summary>
    /// <param name="levelId">The level's id.</param>
    public static (string Calm, string Tense)? DuelThemeOf(string levelId) =>
        levelId.StartsWith("underworks", StringComparison.OrdinalIgnoreCase) ? (SparrowDuelCalm, SparrowDuelTense) : null;

    private static ScoreTake PerformUnderworks(bool tense, int sampleRate)
    {
        Band band = new(UnderworksTempo, UnderworksBeats, sampleRate, seed: 5001);
        const int rounds = UnderworksBeats / RiffBeats;
        for (int round = 0; round < rounds; round++)
        {
            float start = round * RiffBeats;
            int root = UnderworksRoots[round / 2 % UnderworksRoots.Length];
            UnderworksMachines(band, start, root, tense, fill: round % 4 == 3);
            if (round % 4 >= 2)
            {
                foreach ((float at, float held, int note) in UnderworksLurch)
                {
                    band.Pick(note, start + at, held, tense ? 1f : 0.85f);
                    if (tense)
                    {
                        band.Lead(note + 12, start + at, held, 0.8f);
                    }
                }
            }
            else
            {
                foreach ((int note, float at, float held) in EagletMotif)
                {
                    band.Pick(note + UnderworksRaise, start + at, tense ? held : held * 0.7f, tense ? 1f : 0.55f);
                }
            }

            // Sparrow's, at half its pace: one time through takes two rounds. Every note is bent up into from a semitone and a half under.
            if (round % 2 == 0)
            {
                foreach ((int note, float at, float held) in Motif)
                {
                    band.Lead(note + UnderworksRaise + (tense ? 12 : 0), start + at * 2f, held * 1.9f, tense ? 0.9f : 0.75f, bend: 2, detune: 1.004f);
                }
            }

            band.Strings(root + 24, start, RiffBeats * 0.96f, tense ? 0.03f : 0.05f);
            band.Strings(root + 30, start, RiffBeats * 0.96f, tense ? 0.015f : 0.03f);
        }

        return band.Mix(tense
            ? new BandMix { Level = ScoreTenseLevel, EchoBeats = 0.75f, EchoAmount = 0.2f }
            : new BandMix { Level = ScoreCalmLevel, RhythmDrive = 5f, LeadDrive = 3f, EchoBeats = 1.5f, EchoAmount = 0.35f });
    }

    /// <summary>Two bars of the plant room: a pump on the beat, iron on the off ones, and a bass that never leaves the floor.</summary>
    private static void UnderworksMachines(Band band, float start, int root, bool tense, bool fill)
    {
        band.Drums(Drum.Kick, tense ? "X..xX...X..xX.x." : "X...X...X...X...", start, 0.5f, tense ? 1f : 0.8f);
        band.Drums(Drum.Hat, tense ? "xxXxxxXxxxXxxxXx" : "..x...x...x...x.", start, 0.5f, tense ? 0.7f : 0.5f);
        for (int beat = 0; beat < RiffBeats; beat++)
        {
            float at = start + beat;
            if (beat % 4 == 2)
            {
                band.Metal(at, tense ? 0.12f : 0.09f, 760f);
                band.Snare(at, tense ? 1f : 0.45f);
            }

            band.Tick(at + 0.75f, 0.04f, 900f);
            band.Bass(root, at, 0.7f, beat % 4 == 0 ? 1f : 0.7f);
            if (tense)
            {
                band.Bass(root + (beat % 2 == 1 ? 6 : 0), at + 0.5f, 0.4f, 0.7f);
                band.Chug(root + 12, at + 0.25f, 0.7f);
                band.Chug(root + 12, at + 0.5f, 0.85f);
                band.Chug(root + 12, at + 0.75f, 0.7f);
            }
        }

        if (fill && tense)
        {
            band.Tom(start + 6.5f, 140f);
            band.Tom(start + 7f, 110f);
            band.Tom(start + 7.5f, 85f);
        }
    }

    private static ScoreTake PerformSparrowDuel(bool tense, int sampleRate)
    {
        Band band = new(SparrowDuelTempo, SparrowDuelBeats, sampleRate, seed: 5002);
        const int rounds = SparrowDuelBeats / RiffBeats, part = 5;
        for (int round = 0; round < rounds; round++)
        {
            float start = round * RiffBeats;
            SparrowDuelKit(band, start, tense, fill: round % part == part - 1);
            for (float at = 0f; at < RiffBeats; at += 0.5f)
            {
                int root = SparrowDuelRoot(at);
                band.Bass(root, start + at, 0.42f, at % 1f == 0f ? 1f : 0.75f);
                if (tense)
                {
                    band.Chug(root, start + at, at % 2f == 0f ? 1f : 0.7f);
                }
            }

            // Eaglet's, Sparrow's, Eaglet's, Sparrow's, a phrase each; then the run down, or both of them at once.
            int turn = round % part;
            bool both = turn == part - 1 && round >= rounds / 2;
            if (turn is 0 or 2 || both)
            {
                foreach ((int note, float at, float held) in EagletMotif)
                {
                    band.Pick(note, start + at, held, 1f);
                    if (tense)
                    {
                        band.Brass(note, start + at, held * 0.8f, 0.06f, octaves: true);
                    }
                }
            }

            if (turn is 1 or 3 || both)
            {
                foreach ((int note, float at, float held) in Motif)
                {
                    band.Lead(note + 12, start + at, held * 0.95f, tense ? 1f : 0.7f);
                    band.Strings(note, start + at, held, 0.04f);
                }
            }

            if (turn == part - 1 && !both)
            {
                foreach ((float at, float held, int note) in SparrowDuelRun)
                {
                    band.Lead(note, start + at, held, tense ? 1f : 0.7f);
                }
            }
        }

        return band.Mix(tense
            ? new BandMix { Level = ScoreTenseLevel, RhythmDrive = 12f, EchoBeats = 0.5f, EchoAmount = 0.12f }
            : new BandMix { Level = ScoreCalmLevel, RhythmDrive = 6f, LeadDrive = 4f, EchoBeats = 1f, EchoAmount = 0.25f });
    }

    private static int SparrowDuelRoot(float beat) => EagletRoot(beat);

    /// <summary>The kit under the fight: flat out; and before it, the same feet with the hands held back.</summary>
    private static void SparrowDuelKit(Band band, float start, bool tense, bool fill)
    {
        if (!tense)
        {
            band.Drums(Drum.Kick, "X...x...X...x...", start, 0.5f, 0.55f);
            band.Drums(Drum.Rim, "..x...x...x...x.", start, 0.5f, 0.6f);
            band.Drums(Drum.Hat, "..x...x...x...x.", start, 0.5f, 0.6f);
            return;
        }

        band.Crash(start, 0.55f);
        band.Drums(Drum.Kick, "X.xXX.x.X.xXX.xx", start, 0.5f);
        band.Drums(Drum.Snare, fill ? "..X...X...X.XXXX" : "..X...X...X...X.", start, 0.5f, 1.05f);
        band.Drums(Drum.Hat, "XxXxXxXxXxXxXxXx", start, 0.5f, 0.8f);
    }
}
