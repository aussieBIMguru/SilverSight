using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// FACTORY's theme (R67): Sparrow's, by day, in somebody's clean and busy works.
//   Hook:   a thing being put together. Seven notes on small struck metal; the first time round there are three of them, then four, then five, and
//           only when all seven are in does the lead sing it whole. No other theme is made by adding to itself.
//   Riff:   Sparrow's motif, up a tone in E minor, the brightest it has been.
//   Pace:   150, thirty-two bars, dead even: a line that runs. A press comes down on the last quaver of every bar, just before you expect it.
//   Colour: struck metal, a ticking counter and glass. No horns while it is quiet and no organ at all.
// Calm is people at work; the full band is the ropes coming down. Ours; it quotes nobody's music. Not heard yet.
public static partial class Music
{
    /// <summary>FACTORY's theme while the works is at work; and once there is an alarm, or a fight.</summary>
    public const string FactoryCalm = "music_factory_calm";

    /// <inheritdoc cref="FactoryCalm"/>
    public const string FactoryTense = "music_factory_tense";

    /// <summary>Beats a minute, and beats in the loop: thirty-two bars of four.</summary>
    public const float FactoryTempo = 150f;

    /// <inheritdoc cref="FactoryTempo"/>
    public const int FactoryBeats = 128;

    /// <summary>How far Sparrow's riff is moved, from D minor up to E minor, in semitones.</summary>
    private const int FactoryRaise = 2;

    /// <summary>The seven parts of it over two bars: the beat, how long, the note, and which is put in when.</summary>
    private static readonly (float At, float For, int Note, int Part)[] FactoryParts =
        [(0f, 0.75f, 76, 1), (1.5f, 0.5f, 83, 4), (2f, 0.75f, 79, 2), (3f, 1f, 78, 5), (4f, 0.75f, 74, 3), (5.5f, 0.5f, 81, 6), (6f, 1.5f, 71, 7)];

    /// <summary>FACTORY's own hook with all its parts in, as notes in the order they are played.</summary>
    public static IReadOnlyList<int> FactoryRiff => [.. FactoryParts.Select(part => part.Note)];

    /// <summary>FACTORY's tune: Sparrow's riff, and the hook.</summary>
    public static IReadOnlyList<int> FactoryMelody => [.. Motif.Select(note => note.Note + FactoryRaise), .. FactoryRiff];

    private static ScoreTake PerformFactory(bool tense, int sampleRate)
    {
        const int fewest = 3, whole = 7;
        Band band = new(FactoryTempo, FactoryBeats, sampleRate, seed: 6701);
        for (int round = 0; round < FactoryBeats / RiffBeats; round++)
        {
            // Two halves of eight rounds: five in which the hook is put together, and three with the riff, the last over the whole of the hook.
            float start = round * RiffBeats;
            int turn = round % 8, parts = Math.Min(whole, fewest + turn);
            bool riff = turn is 5 or 6 or 7, hook = turn != 5;
            FactoryLine(band, start, turn, tense);
            if (riff)
            {
                foreach ((int note, float at, float held) in Motif)
                {
                    if (tense)
                    {
                        band.Lead(note + FactoryRaise + 12, start + at, held * 0.95f);
                        band.Brass(note + FactoryRaise, start + at, held * 0.85f, 0.065f, octaves: true);
                    }
                    else
                    {
                        band.Pick(note + FactoryRaise, start + at, held * 0.9f, 0.55f);
                        band.Strings(note + FactoryRaise - 12, start + at, held * 0.95f, 0.03f);
                    }
                }
            }

            foreach ((float at, float held, int note, int part) in FactoryParts)
            {
                if (!hook || part > parts)
                {
                    continue;
                }

                band.Chime(note + 12, start + at, held * 0.7f, tense ? 0.03f : 0.024f);
                if (tense)
                {
                    band.Pick(note - 12, start + at, held * 0.9f, 0.8f);
                    if (parts == whole && !riff)
                    {
                        band.Lead(note, start + at, held * 0.95f, 0.85f);
                    }
                }
            }
        }

        return band.Mix(tense
            ? new BandMix { Level = ScoreTenseLevel, RhythmDrive = 9f, EchoBeats = 0.5f, EchoAmount = 0.15f }
            : new BandMix { Level = ScoreStealthLevel, RhythmDrive = 2f, LeadDrive = 2f, EchoBeats = 0.75f, EchoAmount = 0.34f });
    }

    /// <summary>Two bars of the line running: an even bass, a counter that ticks, and the press.</summary>
    private static void FactoryLine(Band band, float start, int turn, bool tense)
    {
        // E and C while it is being put together; A minor and B under the riff, which brings it round.
        int[] roots = turn switch { 1 or 3 => [40, 48], 6 => [45, 45], 7 => [45, 47], _ => [40, 40] };
        for (int bar = 0; bar < roots.Length; bar++)
        {
            int root = roots[bar];
            float at = start + bar * 4f;
            for (int quaver = 0; quaver < 7; quaver++)
            {
                band.Bass(root - 12 + (tense && quaver % 4 == 3 ? 12 : 0), at + quaver * 0.5f, 0.42f, (quaver % 2 == 0 ? 0.85f : 0.55f) * (tense ? 1f : 0.7f));
            }

            band.Strings(root + 24, at, 3.9f, tense ? 0.034f : 0.018f);
            band.Strings(root + 31, at, 3.9f, tense ? 0.03f : 0.014f);

            // The press, and what it lets go of.
            band.Metal(at + 3.5f, tense ? 0.075f : 0.03f, 410f);
            band.Tick(at + 3.75f, tense ? 0.03f : 0.012f, 3100f);
            if (tense)
            {
                band.Chord(root, at, 1.3f, 0.85f);
                band.Chord(root, at + 3.5f, 0.45f, 0.95f);
                for (int step = 6; step < 14; step++)
                {
                    band.Chug(root, at + step * 0.25f, step % 2 == 0 ? 0.85f : 0.5f);
                }
            }
        }

        if (tense)
        {
            band.Crash(start, turn is 0 or 5 ? 0.55f : 0.3f);
            band.Drums(Drum.Kick, "X...x...X...x.X.X...x...X.x.x.X.", start, 0.25f, 0.95f);
            band.Drums(Drum.Snare, turn is 4 or 7 ? "....X.......X...X.x.X.x.XxXxXXXX" : "....X.......X.......X..o....X...", start, 0.25f);
            band.Drums(Drum.Hat, "x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.", start, 0.25f, 0.65f);
            return;
        }

        for (int step = 0; step < 16; step++)
        {
            band.Tick(start + step * 0.5f, step % 4 == 0 ? 0.016f : 0.008f, step % 4 == 0 ? 2500f : 2100f);
        }

        band.Drums(Drum.Kick, "x.......x.......x.......x.......", start, 0.25f, 0.34f);
        band.Drums(Drum.Rim, "....x.......x.......x.......x.x.", start, 0.25f, 0.26f);
    }
}
