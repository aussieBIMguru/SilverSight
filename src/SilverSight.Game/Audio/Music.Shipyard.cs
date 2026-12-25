using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// SHIPYARD's own theme, written again for the band (Gavin, 25 Dec 2026: the later themes were thin and
// quiet; "driving beat and riffs, elec/heavy guitar"). It had been a slow swell with no kit and no guitar.
//   Riff:  a gallop on the low E string, a quaver and two semiquavers to the beat like a riveter, broken
//          by a chord on G in the first bar and by C and D climbing home in the second; every fourth bar
//          it lands on B and hangs there. Eighteen strokes in two bars.
//   Key:   E minor. The middle eight go C, D, E and C, D, B.
//   Pace:  176, dead straight: the fastest gallop in the game.
//   Lead:  the lead guitar with a second a fourth under it, and a horn doubling it; calm, the horn alone.
// How it differs from its neighbours: ARCHIVE before it swings in G at 132; JUNGLE after it is a drum
// piece in A at 138 on a three-three-two. This is the one that gallops, and the only one in E. A struck
// plate rings off the beat all the way through, which is the yard.
// The tune opens with the game's motif, moved to E and drawn out over four bars. Ours; it quotes nobody.
public static partial class Music
{
    /// <summary>SHIPYARD's theme while nobody knows you are there, and when they do.</summary>
    public const string ShipyardCalm = "music_shipyard_calm";

    /// <inheritdoc cref="ShipyardCalm"/>
    public const string ShipyardTense = "music_shipyard_tense";

    /// <summary>Beats a minute of SHIPYARD's theme, and how many beats it is: thirty-two bars.</summary>
    public const float ShipyardTempo = 176f;

    /// <inheritdoc cref="ShipyardTempo"/>
    public const int ShipyardBeats = 128;

    /// <summary>The low E the riff gallops on.</summary>
    private const int ShipyardRoot = 40;

    // The gallop: a quaver and two semiquavers. Then each bar's own ending.
    private static readonly Stroke[] ShipyardGallop =
    [
        new(0f, 0, 0.3f, 'm'), new(0.5f, 0, 0.2f, 'm'), new(0.75f, 0, 0.2f, 'm'), new(1f, 0, 0.3f, 'm'), new(1.5f, 0, 0.2f, 'm'), new(1.75f, 0, 0.2f, 'm'),
    ];

    private static readonly Stroke[] ShipyardFirst = [.. ShipyardGallop, new(2f, 3, 0.9f, 'c'), new(3f, 0, 0.3f, 'm'), new(3.5f, 0, 0.2f, 'm'), new(3.75f, 0, 0.2f, 'm')];

    private static readonly Stroke[] ShipyardSecond = [.. ShipyardGallop, new(2f, 8, 0.95f, 'c'), new(3f, 10, 0.95f, 'c')];

    private static readonly Stroke[] ShipyardHang = [.. ShipyardGallop, new(2f, 7, 1.9f, 'c')];

    // Under the motif's last note the whole bar is on B, where that note belongs; and the loop's last bar stays home.
    private static readonly Stroke[] ShipyardTurn =
    [
        new(0f, 7, 0.45f, 'c'), new(0.5f, 7, 0.2f, 'm'), new(0.75f, 7, 0.2f, 'm'), new(1f, 7, 0.3f, 'm'), new(1.5f, 7, 0.2f, 'm'), new(1.75f, 7, 0.2f, 'm'), new(2f, 7, 1.9f, 'c'),
    ];

    private static readonly Stroke[] ShipyardHome = [.. ShipyardGallop, new(2f, 0, 1.9f, 'c')];

    // The middle eight: a chord a bar, each galloped on its own root.
    private static readonly int[] ShipyardMiddle = [8, 10, 0, 0, 8, 10, 7, 7];

    /// <summary>SHIPYARD's riff, as semitones above E in the order they are struck.</summary>
    public static IReadOnlyList<int> ShipyardRiff => [.. ShipyardFirst.Concat(ShipyardSecond).Select(stroke => stroke.Step)];

    // The tune: the bar, the beat, how long, the note. The motif in E over bars 8 to 11 and again from 24.
    private static readonly (int Bar, float At, float For, int Note)[] ShipyardTune =
    [
        (8, 0f, 3f, 76), (8, 3f, 1f, 79), (9, 0f, 4f, 83), (10, 0f, 3f, 81), (10, 3f, 1f, 78), (11, 0f, 4f, 75),
        (12, 0f, 1f, 83), (12, 1f, 1f, 81), (12, 2f, 2f, 79), (13, 0f, 1f, 78), (13, 1f, 1f, 79), (13, 2f, 2f, 81),
        (14, 0f, 2f, 83), (14, 2f, 1f, 86), (14, 3f, 1f, 88), (15, 0f, 2f, 88), (15, 2f, 2f, 87),
        (16, 0f, 1.5f, 84), (16, 1.5f, 0.5f, 83), (16, 2f, 2f, 79), (17, 0f, 1.5f, 86), (17, 1.5f, 0.5f, 84), (17, 2f, 2f, 81),
        (18, 0f, 3f, 88), (18, 3f, 0.5f, 86), (18, 3.5f, 0.5f, 83), (19, 0f, 1f, 79), (19, 1f, 1f, 81), (19, 2f, 2f, 83),
        (20, 0f, 1f, 84), (20, 1f, 1f, 88), (20, 2f, 2f, 91), (21, 0f, 1f, 90), (21, 1f, 1f, 86), (21, 2f, 2f, 81),
        (22, 0f, 2f, 83), (22, 2f, 2f, 87), (23, 0f, 3f, 90),
        (24, 0f, 3f, 76), (24, 3f, 1f, 79), (25, 0f, 4f, 83), (26, 0f, 3f, 81), (26, 3f, 1f, 78), (27, 0f, 4f, 75),
        (28, 0f, 0.5f, 88), (28, 0.5f, 0.5f, 86), (28, 1f, 0.5f, 83), (28, 1.5f, 0.5f, 81), (28, 2f, 0.5f, 79), (28, 2.5f, 0.5f, 78), (28, 3f, 1f, 76),
        (29, 0f, 1f, 79), (29, 1f, 1f, 78), (29, 2f, 2f, 76),
        (30, 0f, 0.5f, 83), (30, 0.5f, 0.5f, 81), (30, 1f, 0.5f, 79), (30, 1.5f, 0.5f, 78), (30, 2f, 0.5f, 76), (30, 2.5f, 0.5f, 74), (30, 3f, 1f, 71),
        (31, 0f, 3.5f, 76),
    ];

    /// <summary>SHIPYARD's tune, as notes in the order they are played.</summary>
    public static IReadOnlyList<int> ShipyardMelody => [.. ShipyardTune.Select(note => note.Note)];

    /// <inheritdoc cref="ShipyardCalm"/>
    public static short[] RenderShipyardCalm(int sampleRate = Synth.DefaultSampleRate) => PerformShipyard(tense: false, sampleRate).Loop;

    /// <inheritdoc cref="ShipyardCalm"/>
    public static short[] RenderShipyardTense(int sampleRate = Synth.DefaultSampleRate) => PerformShipyard(tense: true, sampleRate).Loop;

    private static ScoreTake PerformShipyard(bool tense, int sampleRate)
    {
        Band band = new(ShipyardTempo, ShipyardBeats, sampleRate, seed: 1907);
        for (int bar = 0; bar < 32; bar++)
        {
            float start = bar * 4f;
            bool middle = bar is >= 16 and < 24;

            // The kit gallops with the guitar. Calm, the same beat with the pushes left out.
            band.Drums(Drum.Kick, tense ? "X.xx....X.xx...." : "X.......X.x.....", start, 0.25f, tense ? 1f : 0.85f);
            band.Drums(Drum.Snare, tense ? (bar % 2 == 1 ? "....X.......X.oo" : "....X.......X...") : "....X.......X...", start, 0.25f, tense ? 1f : 0.7f);
            band.Drums(Drum.Hat, tense ? "x.x.x.x.x.x.x.x." : "x...x...x...x...", start, 0.25f);
            if (tense && bar % 8 == 0)
            {
                band.Crash(start);
            }

            if (tense && bar % 8 == 7)
            {
                band.Tom(start + 3f, 150f);
                band.Tom(start + 3.25f, 150f);
                band.Tom(start + 3.5f, 115f);
                band.Tom(start + 3.75f, 88f);
            }

            // The riveter: a struck plate off the beat.
            band.Metal(start + 1.5f, tense ? 0.09f : 0.07f);
            band.Metal(start + 3.5f, tense ? 0.09f : 0.07f, 1420f);

            if (middle)
            {
                // The middle eight: a chord on the one, and its root galloped under the palm for the rest of the bar.
                int root = ShipyardRoot + ShipyardMiddle[bar - 16];
                if (tense)
                {
                    band.Chord(root, start, 0.5f);
                    band.Chord(root, start + 2f, 0.5f);
                }

                for (int beat = 0; beat < 4; beat++)
                {
                    foreach (float at in (float[])[0.5f, 0.75f])
                    {
                        band.Chug(root, start + beat + at);
                    }

                    if (!tense || beat % 2 == 1)
                    {
                        band.Chug(root, start + beat);
                    }

                    band.Bass(root > 44 ? root - 12 : root, start + beat, 0.45f);
                    band.Bass(root > 44 ? root - 12 : root, start + beat + 0.5f, 0.4f, 0.8f);
                }
            }
            else
            {
                Stroke[] riff = bar == 31 ? ShipyardHome : bar is 11 or 27 ? ShipyardTurn : bar % 4 == 3 ? ShipyardHang : bar % 2 == 1 ? ShipyardSecond : ShipyardFirst;

                // Calm, the same riff with the palm kept on the strings: only the chord that opens a bar rings.
                band.Riff(riff, start, ShipyardRoot, bassUnder: true, held: !tense);
            }

            // Low strings under it all: the open fifth.
            band.Strings(52, start, 3.7f, tense ? 0.05f : 0.08f);
            band.Strings(59, start, 3.7f, tense ? 0.04f : 0.06f);
        }

        if (tense)
        {
            band.LeadTune(ShipyardTune, 4f);
            band.LeadTune(ShipyardTune, 4f, 0.55f, raise: -5);
        }

        foreach ((int bar, float at, float held, int note) in ShipyardTune)
        {
            band.Brass(tense ? note : note - 12, bar * 4f + at, held, tense ? 0.12f : 0.3f);
        }

        return band.Mix(tense ? new BandMix { Level = ScoreTenseLevel } : new BandMix { Level = ScoreCalmLevel, RhythmDrive = RhythmDriveCalm, Rhythm = 0.36f });
    }
}
