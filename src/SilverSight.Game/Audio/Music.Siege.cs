using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// SIEGE's theme (R41; ACT2_STORY §7): the first with Eaglet's riff at full tilt. Written for the band.
//   Riff:  Eaglet's own (EagletMotif), moved to G: hammer's rhythm, leap's notes.
//   Key:   G minor, which was ARCHIVE's: the same house. The riff's own two bars rock from G to D.
//   Pace:  165, dead straight, thirty-two bars.
//   Lead:  the guitar, an octave over the riff; a second tune over E flat, F and C minor in the middle.
// What is left of ARCHIVE is its organ, stuck on one chord of G minor however the band moves under it, as
// if somebody had fallen on the keys. Its shuffle, its walking bass and Sparrow's motif are gone.
// It is a fight from the first minute, so calm is not quiet: the same band with the riff on low strings
// every other time round, the organ louder, and half the kit. Ours; it quotes nobody's music. Not heard yet.
public static partial class Music
{
    /// <summary>SIEGE's theme while nobody is on to you, and when they are.</summary>
    public const string SiegeCalm = "music_siege_calm";

    /// <inheritdoc cref="SiegeCalm"/>
    public const string SiegeTense = "music_siege_tense";

    /// <summary>How many beats SIEGE's theme is: thirty-two bars, at <see cref="EagletTempo"/>.</summary>
    public const int SiegeBeats = 128;

    /// <summary>How far up Eaglet's riff is moved, from D to G, in semitones.</summary>
    private const int SiegeRaise = 5;

    /// <summary>The chord the organ is stuck on: G, B flat and D.</summary>
    private static readonly int[] SiegeStuck = [55, 58, 62];

    /// <summary>The middle eight bars' roots, two bars each: E flat, F, C, D.</summary>
    private static readonly int[] SiegeMiddle = [39, 41, 36, 38];

    /// <summary>The tune over them, which falls where the riff climbs. The bar, the beat, how long, the note.</summary>
    private static readonly (int Bar, float At, float For, int Note)[] SiegeTune =
    [
        (16, 0f, 1.5f, 79), (16, 1.5f, 1.5f, 75), (16, 3f, 1f, 77), (17, 0f, 2.5f, 74), (17, 2.5f, 0.5f, 70), (17, 3f, 1f, 72),
        (18, 0f, 1.5f, 77), (18, 1.5f, 1.5f, 72), (18, 3f, 1f, 74), (19, 0f, 3f, 69), (19, 3f, 1f, 72),
        (20, 0f, 1.5f, 75), (20, 1.5f, 1.5f, 72), (20, 3f, 1f, 67), (21, 0f, 1.5f, 75), (21, 1.5f, 1.5f, 79), (21, 3f, 1f, 82),
        (22, 0f, 2f, 81), (22, 2f, 2f, 78), (23, 0f, 1f, 74), (23, 1f, 1f, 78), (23, 2f, 2f, 81),
    ];

    /// <summary>SIEGE's riff, as notes in the order they are struck: Eaglet's, in G.</summary>
    public static IReadOnlyList<int> SiegeRiff => [.. EagletMotif.Select(note => note.Note + SiegeRaise)];

    /// <summary>SIEGE's tune, as notes in the order they are played.</summary>
    public static IReadOnlyList<int> SiegeMelody => [.. SiegeRiff.Select(note => note + 12), .. SiegeTune.Select(note => note.Note)];

    private static ScoreTake PerformSiege(bool tense, int sampleRate)
    {
        Band band = new(EagletTempo, SiegeBeats, sampleRate, seed: 4101);
        const int rounds = SiegeBeats / RiffBeats;
        for (int round = 0; round < rounds; round++)
        {
            // Four rounds of the riff alone, four with the lead over it, four of the middle, four of everything.
            float start = round * RiffBeats;
            int part = round / 4;
            bool middle = part == 2, last = round % 4 == 3;
            int RootAt(float beat) => middle ? SiegeMiddle[round % 4] : EagletRoot(beat) + SiegeRaise;

            SiegeKit(band, start, tense, last);
            for (float at = 0f; at < RiffBeats; at += 0.5f)
            {
                // Calm, the bass leaves every other quaver out.
                if (tense || at % 1f == 0f)
                {
                    band.Bass(RootAt(at) - 12, start + at, tense ? 0.45f : 0.8f, at % 1f == 0f ? 1f : 0.8f);
                }
            }

            if (middle || part == 1)
            {
                SiegeChords(band, start, RootAt, tense);
            }
            else if (tense || round % 2 == 0)
            {
                SiegeGuitar(band, start, RootAt);
            }
            else
            {
                for (float at = 0f; at < RiffBeats; at += 1f)
                {
                    band.Chug(RootAt(at), start + at, 0.7f);
                }
            }

            if (part is 1 or 3 && (tense || last))
            {
                foreach ((int note, float at, float held) in EagletMotif)
                {
                    band.Lead(note + SiegeRaise + 12, start + at, held * 0.96f, tense ? 1f : 0.7f);
                }
            }

            // The organ, stuck: struck again each time round and never moved.
            foreach (int note in SiegeStuck)
            {
                band.Organ(note, start, RiffBeats * 0.97f, tense ? 0.035f : 0.06f);
            }
        }

        if (tense)
        {
            band.LeadTune(SiegeTune, 4f);
        }
        else
        {
            foreach ((int bar, float at, float held, int note) in SiegeTune)
            {
                band.Organ(note, bar * 4f + at, held, 0.1f);
            }
        }

        return band.Mix(tense ? new BandMix() : new BandMix { Level = ScoreCalmLevel, RhythmDrive = 7f, LeadDrive = 4f });
    }

    /// <summary>The riff on the rhythm guitar, chugging wherever it leaves room.</summary>
    private static void SiegeGuitar(Band band, float start, Func<float, int> rootAt)
    {
        float free = 0f;
        foreach ((int note, float at, float held) in EagletMotif)
        {
            for (; free + 0.49f < at; free += 0.5f)
            {
                band.Chug(rootAt(free), start + free, 0.8f);
            }

            band.Pick(note + SiegeRaise, start + at, held);
            free = at + held;
        }
    }

    /// <summary>Under somebody else's tune: a chord on the bar and one pushed ahead of the third beat, chugs between.</summary>
    private static void SiegeChords(Band band, float start, Func<float, int> rootAt, bool tense)
    {
        for (float bar = 0f; bar < RiffBeats; bar += 4f)
        {
            int root = rootAt(bar);
            band.Chord(root, start + bar, 0.9f);
            band.Chord(root, start + bar + 1.5f, 0.9f);
            for (float at = 2.5f; at < 4f; at += tense ? 0.5f : 1f)
            {
                band.Chug(root, start + bar + at);
            }
        }
    }

    /// <summary>The kit: driving when tense; calm, a kick and a rim with the hats closed. A run on the toms ends every fourth time round.</summary>
    private static void SiegeKit(Band band, float start, bool tense, bool fill)
    {
        if (!tense)
        {
            band.Drums(Drum.Kick, "X...x...X...x...", start, 0.5f, 0.8f);
            band.Drums(Drum.Rim, "..X...X...X...X.", start, 0.5f, 0.8f);
            band.Drums(Drum.Hat, "x.x.x.x.x.x.x.x.", start, 0.5f, 0.7f);
            return;
        }

        band.Crash(start, 0.7f);
        band.Drums(Drum.Kick, "X..xX..xX..xX.xx", start, 0.5f);
        band.Drums(Drum.Snare, "..X...X...X...X.", start, 0.5f);
        band.Drums(Drum.Hat, "XxXxXxXxXxXxXxXx", start, 0.5f);
        if (fill)
        {
            band.Tom(start + 6.5f, 150f);
            band.Tom(start + 7f, 120f);
            band.Tom(start + 7.25f, 105f);
            band.Tom(start + 7.5f, 90f);
        }
    }
}
