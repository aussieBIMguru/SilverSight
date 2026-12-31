using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// AIRPORT's theme (R51): music to wait by, and then nobody is waiting. Written for the band.
//   Hook:  the four notes that come before an announcement, falling, and then a hurried answer going back up: a call you have to run for.
//   Riff:  Eaglet's, up a fifth in A. Calm, it is on a muted string and hardly there (ACT2_STORY §7: quiet until the chase).
//   Key:   A minor, over an organ in a department store's ceiling.
//   Pace:  143, twenty-four bars. Calm it sways, on a rim and a shaker with the bass leaning on the off beat; nothing else in the score does.
//   Tense: from the shots in the hall, a broken beat at twice the hurry, the guitars, and the announcement on brass.
// Ours; it quotes nobody's music. Not heard yet.
public static partial class Music
{
    /// <summary>AIRPORT's theme among the passengers; and from the moment the last of them runs.</summary>
    public const string AirportCalm = "music_airport_calm";

    /// <inheritdoc cref="AirportCalm"/>
    public const string AirportTense = "music_airport_tense";

    /// <summary>Beats a minute, and beats in the loop: twenty-four bars of four.</summary>
    public const float AirportTempo = 143f;

    /// <inheritdoc cref="AirportTempo"/>
    public const int AirportBeats = 96;

    /// <summary>How far Eaglet's riff is moved, from D up to A, in semitones.</summary>
    private const int AirportRaise = 7;

    /// <summary>The roots under each bar of the riff, and under each bar of the announcement.</summary>
    private static readonly int[] AirportRoots = [45, 40], AirportSteps = [41, 43, 38, 40];

    /// <summary>The hook, over two bars: the beat, how long, the note. Four bells down, and a run back up on the off beats.</summary>
    private static readonly (float At, float For, int Note)[] AirportCall =
        [(0f, 1f, 81), (1f, 1f, 77), (2f, 1f, 74), (3f, 1.5f, 69), (4.5f, 0.5f, 71), (5f, 0.5f, 72), (5.5f, 0.5f, 76), (6f, 0.5f, 74), (6.5f, 1.5f, 79)];

    /// <summary>AIRPORT's own riff, as notes in the order they are played: the announcement.</summary>
    public static IReadOnlyList<int> AirportRiff => [.. AirportCall.Select(note => note.Note)];

    /// <summary>AIRPORT's tune, as notes in the order they are played: Eaglet's riff in A, and the announcement.</summary>
    public static IReadOnlyList<int> AirportMelody => [.. EagletMotif.Select(note => note.Note + AirportRaise), .. AirportRiff];

    private static ScoreTake PerformAirport(bool tense, int sampleRate)
    {
        Band band = new(AirportTempo, AirportBeats, sampleRate, seed: 5101);
        const int rounds = AirportBeats / RiffBeats;
        for (int round = 0; round < rounds; round++)
        {
            if (tense)
            {
                AirportChase(band, round * RiffBeats, round);
            }
            else
            {
                AirportLounge(band, round * RiffBeats, round);
            }
        }

        return band.Mix(tense
            ? new BandMix { Level = ScoreTenseLevel, RhythmDrive = 12f, EchoBeats = 0.75f, EchoAmount = 0.16f }
            : new BandMix { Level = ScoreCalmLevel, RhythmDrive = 2f, EchoBeats = 1.5f, EchoAmount = 0.3f });
    }

    /// <summary>The root under a bar: the riff's own two, or the announcement's four.</summary>
    private static int AirportRoot(int round, int bar) => round % 4 >= 2 ? AirportSteps[round % 2 * 2 + bar] : AirportRoots[bar];

    /// <summary>Two bars of the waiting: a sway on the rim, a soft organ, and the riff on a muted string or the announcement on bells.</summary>
    private static void AirportLounge(Band band, float start, int round)
    {
        band.Drums(Drum.Rim, "X..X..X...X..X..", start, 0.5f, 0.5f);
        band.Drums(Drum.Hat, "xxxxxxxxxxxxxxxx", start, 0.5f, 0.35f);
        for (int bar = 0; bar < 2; bar++)
        {
            float at = start + bar * 4f;
            int root = AirportRoot(round, bar);
            band.Kick(at, 0.5f);
            band.Kick(at + 2f, 0.4f);
            band.Bass(root, at, 1.3f, 0.9f);
            band.Bass(root - 5, at + 1.5f, 0.5f, 0.6f);
            band.Bass(root - 5, at + 2f, 1.3f, 0.8f);
            band.Bass(root, at + 3.5f, 0.5f, 0.6f);

            // The organ on the off beats, short: the root's fifth, third above and the note under the octave.
            foreach (float beat in (float[])[0.5f, 2f, 3.5f])
            {
                band.Organ(root + 19, at + beat, 0.6f, 0.05f);
                band.Organ(root + 22, at + beat, 0.6f, 0.045f);
                band.Organ(root + 27, at + beat, 0.6f, 0.04f);
            }
        }

        if (round % 4 >= 2)
        {
            foreach ((float at, float held, int note) in AirportCall)
            {
                band.Chime(note, start + at, held * 1.6f, 0.1f);
            }
        }
        else
        {
            foreach ((int note, float at, float _) in EagletMotif)
            {
                band.Pick(note + AirportRaise, start + at, 0.2f, 0.55f);
            }
        }
    }

    /// <summary>Two bars of the chase: a broken beat, the riff on both guitars, and the announcement shouted.</summary>
    private static void AirportChase(Band band, float start, int round)
    {
        bool call = round % 4 >= 2;
        if (round % 2 == 0)
        {
            band.Crash(start, 0.55f);
        }

        for (int bar = 0; bar < 2; bar++)
        {
            float at = start + bar * 4f;
            int root = AirportRoot(round, bar);
            band.Drums(Drum.Kick, "X.X.......XX....", at, 0.25f);
            band.Drums(Drum.Snare, bar == 1 && round % 4 == 3 ? "....X..o.o..XXXX" : "....X..o.o..X..o", at, 0.25f, 1.05f);
            band.Drums(Drum.Hat, "X.x.X.x.X.x.X.xx", at, 0.25f, 0.7f);
            for (float beat = 0f; beat < 4f; beat += 0.5f)
            {
                band.Bass(root + (beat is 1.5f or 3.5f ? 12 : 0), at + beat, 0.4f, beat % 1f == 0f ? 1f : 0.75f);
                if (call)
                {
                    band.Chug(root, at + beat, beat % 2f == 0f ? 1f : 0.7f);
                }
            }
        }

        if (call)
        {
            foreach ((float at, float held, int note) in AirportCall)
            {
                band.Brass(note - 12, start + at, held * 0.9f, 0.09f, octaves: true);
                band.Lead(note, start + at, held * 0.9f, 0.7f);
            }
        }
        else
        {
            foreach ((int note, float at, float held) in EagletMotif)
            {
                band.Pick(note + AirportRaise, start + at, held, 1f);
                if (round >= 4)
                {
                    band.Lead(note + AirportRaise + 12, start + at, held * 0.9f, 0.85f);
                }
            }
        }
    }
}
