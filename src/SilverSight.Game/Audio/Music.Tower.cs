using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// TOWER's own theme, written again for the band (Gavin, 25 Dec 2026: the later themes were thin and
// quiet; "driving beat and riffs, elec/heavy guitar"). Hunted, it had been a bass, a cymbal and a piano
// with no drum under them.
//   Riff:  a funk in five. Two chugs and the flat third, a chug and the fourth, the flat fifth flicked
//          back to the fourth, then over the last two beats a chord on C and one on B flat; the
//          answering bar reaches the fifth and ends on A flat and B flat. Seventeen strokes in two bars.
//   Key:   C minor, with four bars on A flat and B flat in the middle and a bar of G to turn it round.
//   Pace:  five crotchets to the bar, counted three and two, at 112, the semiquavers doing the running.
//   Lead:  a trumpet with the lead guitar under it; calm, a muted trumpet, once.
// How it differs from its neighbours: SUMMIT before it gallops in ten in B flat minor; FREIGHTER after
// it is a heavy shuffle in twelve. This is the only theme in five crotchets and the only one in C minor.
// It is a mission played by stealth until the alarm: calm, it is an empty office at two in the morning,
// an electric piano's chords, a bass that walks the three and then the two, a clock, and under them a
// soft kick and a rim so that it has a pulse. Hunted, the same sixteen bars run downstairs.
// The game's motif is the tune of the last two bars, moved to C minor and laid across the five. Ours; it
// quotes nobody's music.
public static partial class Music
{
    /// <summary>TOWER's theme while the building sleeps, and after the alarm.</summary>
    public const string TowerCalm = "music_tower_calm";

    /// <inheritdoc cref="TowerCalm"/>
    public const string TowerTense = "music_tower_tense";

    /// <summary>Beats a minute of TOWER's theme, and how many beats it is: sixteen bars of five.</summary>
    public const float TowerTempo = 112f;

    /// <inheritdoc cref="TowerTempo"/>
    public const int TowerBeats = 80;

    /// <summary>The low C the riff is played on.</summary>
    private const int TowerRoot = 36;

    private static readonly Stroke[] TowerFirst =
    [
        new(0f, 0, 0.2f, 'm'), new(0.25f, 0, 0.2f, 'm'), new(0.5f, 3, 0.5f, 'n'), new(1f, 0, 0.3f, 'm'), new(1.5f, 5, 0.5f, 'n'), new(2f, 6, 0.25f, 'n'), new(2.25f, 5, 0.7f, 'n'),
        new(3f, 0, 0.8f, 'c'), new(4f, -2, 0.95f, 'c'),
    ];

    private static readonly Stroke[] TowerSecond =
    [
        new(0f, 0, 0.2f, 'm'), new(0.25f, 0, 0.2f, 'm'), new(0.5f, 3, 0.5f, 'n'), new(1f, 0, 0.3f, 'm'), new(1.5f, 5, 0.5f, 'n'), new(2f, 7, 0.95f, 'n'),
        new(3f, -4, 0.95f, 'c'), new(4f, -2, 0.95f, 'c'),
    ];

    // The bars that leave C, as semitones from it: the middle four, and the last bar's G.
    private static readonly Stroke[] TowerStabs =
    [
        new(0f, 0, 1.4f, 'c'), new(1.5f, 0, 0.3f, 'm'), new(2f, 0, 0.3f, 'm'), new(2.5f, 0, 0.3f, 'm'), new(3f, 0, 0.95f, 'c'), new(4f, 0, 0.95f, 'c'),
    ];

    /// <summary>TOWER's riff, as semitones above C in the order they are struck.</summary>
    public static IReadOnlyList<int> TowerRiff => [.. TowerFirst.Concat(TowerSecond).Select(stroke => stroke.Step)];

    // The tune: the bar, the beat, how long, the note. The motif in bars 14 and 15.
    private static readonly (int Bar, float At, float For, int Note)[] TowerTune =
    [
        (4, 0f, 1.5f, 79), (4, 1.5f, 0.5f, 77), (4, 2f, 1f, 75), (4, 3f, 1f, 72), (4, 4f, 1f, 74),
        (5, 0f, 1.5f, 75), (5, 1.5f, 0.5f, 77), (5, 2f, 1f, 79), (5, 3f, 1f, 80), (5, 4f, 1f, 82),
        (6, 0f, 2f, 84), (6, 2f, 0.5f, 82), (6, 2.5f, 0.5f, 79), (6, 3f, 1f, 75), (6, 4f, 1f, 77),
        (7, 0f, 3f, 79), (7, 3f, 1f, 75), (7, 4f, 1f, 77),
        (8, 0f, 1.5f, 75), (8, 1.5f, 0.5f, 72), (8, 2f, 1f, 80), (8, 3f, 2f, 84), (9, 0f, 2f, 87), (9, 2f, 1f, 84), (9, 3f, 1f, 80), (9, 4f, 1f, 79),
        (10, 0f, 1.5f, 77), (10, 1.5f, 0.5f, 74), (10, 2f, 1f, 82), (10, 3f, 2f, 86), (11, 0f, 2f, 89), (11, 2f, 1f, 86), (11, 3f, 1f, 82), (11, 4f, 1f, 80),
        (12, 0f, 0.5f, 84), (12, 0.5f, 0.5f, 82), (12, 1f, 0.5f, 79), (12, 1.5f, 0.5f, 77), (12, 2f, 1f, 75), (12, 3f, 2f, 72),
        (13, 0f, 0.5f, 75), (13, 0.5f, 0.5f, 77), (13, 1f, 1f, 79), (13, 2f, 1f, 84), (13, 3f, 1f, 80), (13, 4f, 1f, 82),
        (14, 0f, 2f, 72), (14, 2f, 1f, 75), (14, 3f, 2f, 79), (15, 0f, 2f, 77), (15, 2f, 1f, 74), (15, 3f, 2f, 71),
    ];

    /// <summary>TOWER's tune, as notes in the order they are played.</summary>
    public static IReadOnlyList<int> TowerMelody => [.. TowerTune.Select(note => note.Note)];

    /// <inheritdoc cref="TowerCalm"/>
    public static short[] RenderTowerCalm(int sampleRate = Synth.DefaultSampleRate) => PerformTower(tense: false, sampleRate).Loop;

    /// <inheritdoc cref="TowerCalm"/>
    public static short[] RenderTowerTense(int sampleRate = Synth.DefaultSampleRate) => PerformTower(tense: true, sampleRate).Loop;

    private static ScoreTake PerformTower(bool tense, int sampleRate)
    {
        Band band = new(TowerTempo, TowerBeats, sampleRate, seed: 6012);
        for (int bar = 0; bar < 16; bar++)
        {
            float start = bar * 5f;
            bool odd = bar % 2 == 1;

            // Where the bar sits: C, but A flat and B flat for two bars each in the middle, and G to turn it round.
            int away = bar is 8 or 9 ? -4 : bar is 10 or 11 ? -2 : bar == 15 ? 7 : 0;
            int root = TowerRoot + away, third = away is -4 or -2 or 7 ? 4 : 3;
            Stroke[] riff = away != 0 ? TowerStabs : odd ? TowerSecond : TowerFirst;

            if (tense)
            {
                // The three and then the two: kick, snare, snare with a push; kick, snare. Cymbals in semiquavers.
                band.Drums(Drum.Kick, odd ? "X..x......x.X.....x." : "X..x......x.X.......", start, 0.25f);
                band.Drums(Drum.Snare, odd ? "....X..oX.......X.oo" : "....X..oX.......X...", start, 0.25f);
                band.Drums(Drum.Hat, "xoxoxoxoxoxoxoxoxoxo", start, 0.25f);
                band.Hat(start + 2.5f, 0.9f, open: true);
                if (bar % 4 == 0)
                {
                    band.Crash(start);
                }

                band.Riff(riff, start, root, bassUnder: true);

                // The piano stabs off the beat.
                foreach (float at in (float[])[0.75f, 3.5f])
                {
                    band.Chime(root + 24 + third, start + at, 0.5f, 0.07f);
                    band.Chime(root + 31, start + at, 0.5f, 0.07f);
                    band.Chime(root + 34, start + at, 0.5f, 0.06f);
                }
            }
            else
            {
                // An empty office: a soft kick on the one and where the two begins, a rim on the five, a clock.
                band.Kick(start, 0.6f);
                band.Kick(start + 3f, 0.5f);
                band.Rim(start + 4f, 0.8f);
                for (int beat = 0; beat < 5; beat++)
                {
                    band.Tick(start + beat, 0.05f, beat % 2 == 0 ? 1900f : 2500f);
                    band.Hat(start + beat + 0.5f, 0.4f);
                }

                // The piano's chord, held, its top note rung again on the fourth beat.
                foreach (int step in (int[])[24, 24 + third, 31, 34])
                {
                    band.Chime(root + step, start, 3.5f, 0.12f);
                }

                band.Chime(root + 34, start + 3f, 1.8f, 0.1f);

                // The bass walks the three and then the two.
                int[] walk = [0, third, 7, 10, 7];
                for (int beat = 0; beat < 5; beat++)
                {
                    band.Bass(root + walk[beat], start + beat, 0.85f, 0.9f);
                }
            }

            band.Strings(root + 24, start, 4.7f, tense ? 0.04f : 0.07f);
        }

        if (tense)
        {
            band.LeadTune(TowerTune, 5f, raise: -12);
            foreach ((int bar, float at, float held, int note) in TowerTune)
            {
                band.Brass(note, bar * 5f + at, held, 0.17f);
            }
        }
        else
        {
            // The muted trumpet has only the motif, at the end.
            foreach ((int bar, float at, float held, int note) in TowerTune.Where(note => note.Bar >= 14))
            {
                band.Colour(Horn(note - 12, band.At(bar * 5f + at), held * band.Beat, 0.26f) with { Lowpass = 900f });
            }
        }

        return band.Mix(tense ? new BandMix { Level = ScoreTenseLevel, RhythmDrive = 9f } : new BandMix { Level = ScoreStealthLevel, Drums = 0.5f });
    }
}
