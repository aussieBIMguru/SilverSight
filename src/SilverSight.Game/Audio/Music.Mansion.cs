using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// MANSION's theme (R49): somebody going about a dark house in their socks. Written for the band.
//   Hook:  a tiptoe that climbs a third and creeps back down by half steps, stopping between each.
//   Riff:  Eaglet's, moved to an eighth key, the lowest yet, on a muted string.
//   Pace:  88, the slowest of the scores, sixteen bars, over a tall clock: tick on the beat, tock after it.
//   Lead:  calm, the muted string, a walking bass and the clock. Tense, the same pace at double time: the tiptoe turns into
//          a run on the guitar and the riff goes up to brass.
// Ours; it quotes nobody's music. Not heard yet.
public static partial class Music
{
    /// <summary>MANSION's theme unseen; and seen.</summary>
    public const string MansionCalm = "music_mansion_calm";

    /// <inheritdoc cref="MansionCalm"/>
    public const string MansionTense = "music_mansion_tense";

    /// <summary>Beats a minute, and beats in the loop: sixteen bars of four.</summary>
    public const float MansionTempo = 88f;

    /// <inheritdoc cref="MansionTempo"/>
    public const int MansionBeats = 64;

    /// <summary>How far Eaglet's riff is moved, in semitones.</summary>
    private const int MansionRaise = -4;

    /// <summary>The roots under each bar of the riff, and under each bar of the tiptoe.</summary>
    private static readonly int[] MansionRoots = [34, 32], MansionSteps = [34, 39, 37, 41];

    /// <summary>The hook, over two bars: the beat, how long, the note.</summary>
    private static readonly (float At, float For, int Note)[] MansionTiptoe =
        [(0f, 0.3f, 58), (1f, 0.3f, 61), (2f, 0.3f, 60), (2.5f, 0.3f, 59), (3.5f, 0.3f, 58), (4f, 0.3f, 65), (5f, 0.3f, 64), (6f, 0.3f, 61), (6.5f, 0.3f, 60), (7f, 0.7f, 57)];

    /// <summary>MANSION's own riff, as notes in the order they are played: the tiptoe.</summary>
    public static IReadOnlyList<int> MansionRiff => [.. MansionTiptoe.Select(note => note.Note)];

    /// <summary>MANSION's tune, as notes in the order they are played: Eaglet's riff, and the tiptoe.</summary>
    public static IReadOnlyList<int> MansionMelody => [.. EagletMotif.Select(note => note.Note + MansionRaise), .. MansionRiff];

    private static ScoreTake PerformMansion(bool tense, int sampleRate)
    {
        Band band = new(MansionTempo, MansionBeats, sampleRate, seed: 4901);
        for (int round = 0; round < MansionBeats / RiffBeats; round++)
        {
            float start = round * RiffBeats;
            bool creeps = round % 4 is 1 or 3;
            if (tense)
            {
                MansionRun(band, start, round, creeps);
            }
            else
            {
                MansionCreep(band, start, round, creeps);
            }
        }

        return band.Mix(tense
            ? new BandMix { Level = ScoreTenseLevel, RhythmDrive = 11f, EchoBeats = 0.5f, EchoAmount = 0.16f }
            : new BandMix { Level = ScoreStealthLevel, RhythmDrive = 2f, Drums = 0.55f, EchoBeats = 1.5f, EchoAmount = 0.3f });
    }

    private static int MansionRoot(int round, int beat, bool creeps) => creeps ? MansionSteps[round / 2 % 2 * 2 + beat / 4] : MansionRoots[beat / 4];

    /// <summary>Two bars unseen: the clock, a heartbeat, a bass that walks, and the riff and the tiptoe turn about.</summary>
    private static void MansionCreep(Band band, float start, int round, bool creeps)
    {
        for (int beat = 0; beat < RiffBeats; beat++)
        {
            float at = start + beat;
            int root = MansionRoot(round, beat, creeps);
            band.Tick(at, 0.07f, 1900f);
            band.Tick(at + 0.5f, 0.045f, 1350f);
            if (beat % 2 == 0)
            {
                band.Kick(at, 0.5f);
                band.Kick(at + 0.25f, 0.28f);
            }
            else
            {
                band.Rim(at, 0.3f);
            }

            band.Bass(root + (beat % 4) switch { 0 => 0, 1 => 7, 2 => 12, _ => 6 }, at, 0.45f, 0.8f);
        }

        if (creeps)
        {
            foreach ((float at, float held, int note) in MansionTiptoe)
            {
                band.Pick(note, start + at, held, 0.75f);
                band.Chime(note + 24, start + at, held, 0.03f);
            }

            return;
        }

        foreach ((int note, float at, float held) in EagletMotif)
        {
            band.Pick(note + MansionRaise, start + at, MathF.Min(0.4f, held), 0.9f);
        }

        // A cold chord behind it that never quite settles.
        band.Strings(MansionRoots[0] + 24, start, 4f, 0.03f);
        band.Strings(MansionRoots[0] + 30, start + 4f, 4f, 0.03f);
    }

    /// <summary>Two bars seen: double time, the tiptoe run twice over, the riff above it.</summary>
    private static void MansionRun(Band band, float start, int round, bool creeps)
    {
        for (int beat = 0; beat < RiffBeats; beat++)
        {
            float at = start + beat;
            int root = MansionRoot(round, beat, creeps);
            band.Drums(Drum.Kick, beat % 4 == 3 ? "X.oo" : "X.o.", at, 0.25f);
            band.Drums(Drum.Snare, beat % 8 == 7 ? ".oXX" : "..X.", at, 0.25f, 1.05f);
            band.Drums(Drum.Hat, "xxxx", at, 0.25f, 0.5f);
            for (int quarter = 0; quarter < 4; quarter++)
            {
                band.Chug(root + 12 + (quarter == 3 && beat % 2 == 1 ? 1 : 0), at + quarter * 0.25f, quarter == 0 ? 0.95f : 0.6f);
                band.Bass(root + (quarter == 2 ? 12 : 0), at + quarter * 0.25f, 0.22f, quarter == 0 ? 1f : 0.65f);
            }
        }

        if (round % 2 == 0)
        {
            band.Crash(start, 0.5f);
            foreach ((int note, float at, float held) in EagletMotif)
            {
                band.Lead(note + MansionRaise + 12, start + at, held * 0.85f);
                band.Brass(note + MansionRaise, start + at, held * 0.8f, 0.08f, octaves: true);
            }

            return;
        }

        // The tiptoe at twice the pace, and again a third up.
        foreach ((float at, _, int note) in MansionTiptoe)
        {
            band.Lead(note + 12, start + at / 2f, 0.24f);
            band.Lead(note + 15, start + 4f + at / 2f, 0.24f);
        }
    }
}
