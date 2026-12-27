namespace SilverSight.Game.Audio;

// STREETS' theme (R42; ACT2_STORY §7): Eaglet's riff on the run. Written for the band.
//   Hook:  its own, on the bass and in the brass: up a fifth, over the top, and down past where it began.
//   Riff:  Eaglet's, moved to E. It has no third in its first bar, so the same notes are major or minor by
//          what is under them.
//   Key:   E major while nobody has seen you, E minor once they have.
//   Pace:  176, forty bars. Calm, everything goes at half of it: a broken beat of eighty-eight, a bass that
//          walks, a clean guitar chopping off the beat, and the riff at half its speed. Seen, the beat and
//          the riff go at the whole of it. The bars are the same bars, so one still fades into the other.
//   Lead:  calm, picked and doubled on chimes; tense, the lead guitar over brass.
// SIEGE is the same riff dead straight, in G minor, on a wall of guitars; this swings, and has air in it.
// Ours; it quotes nobody's music. Not heard yet.
public static partial class Music
{
    /// <summary>STREETS' theme while nobody is on to you, and when they are.</summary>
    public const string StreetsCalm = "music_streets_calm";

    /// <inheritdoc cref="StreetsCalm"/>
    public const string StreetsTense = "music_streets_tense";

    /// <summary>Beats a minute, and beats in the loop: forty bars of four.</summary>
    public const float StreetsTempo = 176f;

    /// <inheritdoc cref="StreetsTempo"/>
    public const int StreetsBeats = 160;

    /// <summary>How far up Eaglet's riff is moved, from D to E, in semitones; and the beats in one time round the chords.</summary>
    private const int StreetsRaise = 2, StreetsRound = 16;

    /// <summary>The chords of a round, a bar each: calm, E, A, F sharp minor, B; tense, E minor, C, A minor, B. Each its root and its third.</summary>
    private static readonly (int Root, int Third)[] StreetsMajor = [(40, 4), (45, 4), (42, 3), (47, 4)], StreetsMinor = [(40, 3), (36, 4), (45, 3), (47, 4)];

    /// <summary>The middle rounds' chords: calm, C sharp minor, A, E, B; tense, C, D, E minor, B.</summary>
    private static readonly (int Root, int Third)[] StreetsMajorMiddle = [(37, 3), (45, 4), (40, 4), (47, 4)], StreetsMinorMiddle = [(36, 4), (38, 4), (40, 3), (47, 4)];

    /// <summary>The hook, in beats of the calm, slow count: the note, the beat, how long. Its sixth is the major's.</summary>
    private static readonly (int Note, float At, float For)[] StreetsHook =
    [
        (52, 0f, 0.5f), (59, 0.75f, 0.5f), (61, 1.5f, 0.75f), (59, 2.5f, 0.5f), (54, 3.25f, 0.5f), (52, 4f, 0.5f), (47, 4.75f, 0.5f), (49, 5.5f, 1f), (47, 7f, 0.75f),
    ];

    /// <summary>The tune over the middle: long notes against all that running. The bar of the round, the beat, how long, the note in the major.</summary>
    private static readonly (int Bar, float At, float For, int Note)[] StreetsTune =
    [
        (0, 0f, 3f, 68), (0, 3f, 1f, 71), (1, 0f, 2.5f, 73), (1, 2.5f, 1.5f, 69), (2, 0f, 3f, 71), (2, 3f, 1f, 68), (3, 0f, 2f, 66), (3, 2f, 2f, 63),
    ];

    /// <summary>STREETS' riff, as notes in the order they are struck: its hook.</summary>
    public static IReadOnlyList<int> StreetsRiff => [.. StreetsHook.Select(note => note.Note)];

    /// <summary>STREETS' tune, as notes in the order they are played: Eaglet's riff in E, and the middle.</summary>
    public static IReadOnlyList<int> StreetsMelody => [.. EagletMotif.Select(note => note.Note + StreetsRaise), .. StreetsTune.Select(note => note.Note)];

    /// <summary>A note of the major as the minor has it: its third and its sixth each a semitone down. The leading note stays, for the B major at the end of a round.</summary>
    private static int InMinor(int note) => ((note - 40) % 12 + 12) % 12 is 4 or 9 ? note - 1 : note;

    private static ScoreTake PerformStreets(bool tense, int sampleRate)
    {
        Band band = new(StreetsTempo, StreetsBeats, sampleRate, seed: 4201);
        const int rounds = StreetsBeats / StreetsRound;
        for (int round = 0; round < rounds; round++)
        {
            // Two rounds each: the hook; the riff; the middle; the riff again; the riff and the hook at once.
            int part = round / 2;
            float start = round * StreetsRound;
            bool middle = part == 2;
            (int Root, int Third)[] chords = middle ? (tense ? StreetsMinorMiddle : StreetsMajorMiddle) : tense ? StreetsMinor : StreetsMajor;
            StreetsKit(band, start, tense, round % 2 == 1);
            for (int bar = 0; bar < 4; bar++)
            {
                (int root, int third) = chords[bar];
                StreetsBass(band, start + bar * 4f, root, third, chords[(bar + 1) % 4].Root, tense);
                StreetsChop(band, start + bar * 4f, root, third, tense);
            }

            if (part is 0 or 4)
            {
                PlayStreetsHook(band, start, tense);
            }

            if (part is 1 or 3 or 4)
            {
                PlayStreetsRiff(band, start, tense);
            }

            if (middle)
            {
                foreach ((int bar, float at, float held, int note) in StreetsTune)
                {
                    if (tense)
                    {
                        band.Lead(InMinor(note), start + bar * 4f + at, held * 0.96f);
                        band.Strings(InMinor(note) - 12, start + bar * 4f + at, held, 0.05f);
                    }
                    else
                    {
                        band.Pick(note, start + bar * 4f + at, held);
                        band.Chime(note + 12, start + bar * 4f + at, held, 0.06f);
                    }
                }
            }
        }

        return band.Mix(tense
            ? new BandMix { RhythmDrive = 8f, EchoBeats = 0.75f, EchoAmount = 0.2f }
            : new BandMix { Level = ScoreCalmLevel, RhythmDrive = 1.6f, LeadDrive = 2f, EchoBeats = 1.5f, EchoAmount = 0.3f });
    }

    /// <summary>The hook: calm, once a round on a reed at the slow count; tense, in the brass, twice as fast and twice.</summary>
    private static void PlayStreetsHook(Band band, float start, bool tense)
    {
        foreach ((int note, float at, float held) in StreetsHook)
        {
            if (tense)
            {
                band.Brass(InMinor(note), start + at, held, 0.09f, octaves: true);
                band.Brass(InMinor(note), start + 8f + at, held, 0.09f, octaves: true);
            }
            else
            {
                band.Reeds(note + 12, start + at * 2f, held * 1.8f, 0.07f);
            }
        }
    }

    /// <summary>Eaglet's riff: calm, once a round at half its speed, picked clean; tense, twice a round at the whole of it on the lead.</summary>
    private static void PlayStreetsRiff(Band band, float start, bool tense)
    {
        foreach ((int note, float at, float held) in EagletMotif)
        {
            int moved = note + StreetsRaise;
            if (tense)
            {
                band.Lead(moved + 12, start + at, held * 0.96f);
                band.Lead(moved + 12, start + RiffBeats + at, held * 0.96f);
                band.Pick(moved, start + at, held, 0.8f);
            }
            else
            {
                band.Pick(moved + 12, start + at * 2f, held * 1.9f);
                band.Chime(moved + 24, start + at * 2f, held * 1.5f, 0.04f);
            }
        }
    }

    /// <summary>
    /// One bar of the bass. It walks: root, third, fifth, and a step short of wherever it is going next.
    /// Tense, it does the same in quavers with the octave thrown in.
    /// </summary>
    private static void StreetsBass(Band band, float at, int root, int third, int next, bool tense)
    {
        int approach = next > root ? next - 1 : next + 1;
        int[] walk = [root, root + third, root + 7, approach];
        for (int i = 0; i < walk.Length; i++)
        {
            band.Bass(walk[i] - 12, at + i, tense ? 0.45f : 0.85f, i == 0 ? 1f : 0.85f);
            if (tense)
            {
                band.Bass(i == 3 ? walk[i] - 12 : root, at + i + 0.5f, 0.4f, 0.75f);
            }
        }
    }

    /// <summary>One bar of the guitar: short, off the beat, with the third on top that says major or minor. Tense, it drives between them.</summary>
    private static void StreetsChop(Band band, float at, int root, int third, bool tense)
    {
        float[] chops = tense ? [0f, 1.5f, 3f] : [0.5f, 1.5f, 2.5f, 3.5f];
        foreach (float chop in chops)
        {
            band.Chord(root, at + chop, tense ? 0.7f : 0.28f, tense ? 1f : 0.7f);
            band.Pick(root + 12 + third, at + chop, tense ? 0.6f : 0.25f, 0.7f);
        }

        if (tense)
        {
            foreach (float chug in (float[])[0.75f, 1f, 2.25f, 2.5f, 3.75f])
            {
                band.Chug(root, at + chug, 0.7f);
            }
        }
    }

    /// <summary>The kit, a broken beat: calm, one bar of it to eight beats, with ghosts; tense, one to four, and a run to end every other round.</summary>
    private static void StreetsKit(Band band, float start, bool tense, bool fill)
    {
        const string kick = "X..x......X.x...", snare = "....X..x.x..X..x", hat = "X.x.X.xxX.x.X.x.";
        float step = tense ? 0.25f : 0.5f, length = step * 16f;
        for (float at = 0f; at < StreetsRound; at += length)
        {
            band.Drums(Drum.Kick, kick, start + at, step, tense ? 1f : 0.85f);
            band.Drums(Drum.Snare, snare, start + at, step, tense ? 1f : 0.7f);
            band.Drums(Drum.Hat, hat, start + at, step, tense ? 0.9f : 0.7f);
        }

        if (!tense)
        {
            return;
        }

        band.Crash(start, 0.6f);
        if (fill)
        {
            foreach ((float at, float hertz) in ((float, float)[])[(14f, 170f), (14.5f, 150f), (14.75f, 150f), (15f, 125f), (15.5f, 100f), (15.75f, 85f)])
            {
                band.Tom(start + at, hertz);
            }
        }
    }
}
