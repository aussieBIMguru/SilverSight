using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// CAVES' own theme, written again for the band (Gavin, 25 Dec 2026: the later themes were thin and
// quiet; "driving beat and riffs, elec/heavy guitar"). Calm it had been a pulse under water at the edge of
// hearing; hunted, drums and brass with nothing driving them.
//   Riff:  a chord on the low F sharp, a chug, then the note half an octave up (the C over F sharp,
//          the sourest step there is) walked down through B and A; the answer holds the C and steps up
//          to C sharp, and every fourth bar ends on a chord a semitone over home. Seventeen strokes in
//          four bars.
//   Key:   F sharp, with that C in everything.
//   Pace:  six quavers to the bar in two big beats, 92 of those a minute: a pursuit that rolls.
//   Lead:  the lead guitar and low brass, played into a long echo so each note comes back off the rock;
//          calm, a bowed glass tone on its own.
// How it differs from its neighbours: FREIGHTER before it shuffles in twelve in G sharp minor; LAIR
// after it stamps in seven. This is the only theme in six, the only one on F sharp, and the only one
// played into an echo. It is a mission played by stealth: calm, it is a double thump like a pulse, drops
// of water, a low bass on F sharp and C, and the motif once on the glass. Hunted, it is the band.
// The game's motif is the tune of the second and the last four bars, moved to F sharp. Ours; it quotes nobody.
public static partial class Music
{
    /// <summary>CAVES' theme while the dark keeps you, and when it does not.</summary>
    public const string CavesCalm = "music_caves_calm";

    /// <inheritdoc cref="CavesCalm"/>
    public const string CavesTense = "music_caves_tense";

    /// <summary>Quavers a minute of CAVES' theme, and how many quavers it is: twenty-four bars of six.</summary>
    public const float CavesTempo = 276f;

    /// <inheritdoc cref="CavesTempo"/>
    public const int CavesBeats = 144;

    /// <summary>The F sharp the riff sits on.</summary>
    private const int CavesRoot = 42;

    private static readonly Stroke[] CavesFirst = [new(0f, 0, 1.9f, 'c'), new(2f, 0, 0.7f, 'm'), new(3f, 6, 0.95f, 'n'), new(4f, 5, 0.95f, 'n'), new(5f, 3, 0.95f, 'n')];

    private static readonly Stroke[] CavesSecond = [new(0f, 0, 1.9f, 'c'), new(2f, 0, 0.7f, 'm'), new(3f, 6, 1.9f, 'n'), new(5f, 7, 0.95f, 'n')];

    private static readonly Stroke[] CavesFourth = [new(0f, 0, 1.9f, 'c'), new(2f, 0, 0.7f, 'm'), new(3f, 1, 2.9f, 'c')];

    // The fourth bar when the motif is over it: C sharp, where the motif's last note belongs.
    private static readonly Stroke[] CavesTurn = [new(0f, 7, 2.9f, 'c'), new(3f, 7, 2.9f, 'c')];

    /// <summary>CAVES' riff, as semitones above F sharp in the order they are struck.</summary>
    public static IReadOnlyList<int> CavesRiff => [.. CavesFirst.Concat(CavesSecond).Concat(CavesFirst).Concat(CavesFourth).Select(stroke => stroke.Step)];

    // The tune: the bar, the quaver in it, how many quavers, the note. The motif over bars 4 to 7 and 20 to 23.
    private static readonly (int Bar, float At, float For, int Note)[] CavesTune =
    [
        (4, 0f, 4.5f, 78), (4, 4.5f, 1.5f, 81), (5, 0f, 6f, 85), (6, 0f, 4.5f, 83), (6, 4.5f, 1.5f, 80), (7, 0f, 6f, 77),
        (8, 0f, 3f, 78), (8, 3f, 1f, 76), (8, 4f, 1f, 73), (8, 5f, 1f, 72), (9, 0f, 3f, 73), (9, 3f, 3f, 69),
        (10, 0f, 2f, 78), (10, 2f, 1f, 81), (10, 3f, 3f, 84), (11, 0f, 3f, 85), (11, 3f, 3f, 86),
        (16, 0f, 1f, 73), (16, 1f, 1f, 76), (16, 2f, 1f, 78), (16, 3f, 3f, 81), (17, 0f, 2f, 80), (17, 2f, 1f, 78), (17, 3f, 2f, 76), (17, 5f, 1f, 73),
        (18, 0f, 3f, 78), (18, 3f, 1.5f, 72), (18, 4.5f, 1.5f, 73), (19, 0f, 1f, 66), (19, 1f, 1f, 69), (19, 2f, 1f, 73), (19, 3f, 3f, 79),
        (20, 0f, 4.5f, 78), (20, 4.5f, 1.5f, 81), (21, 0f, 6f, 85), (22, 0f, 4.5f, 83), (22, 4.5f, 1.5f, 80), (23, 0f, 6f, 77),
    ];

    /// <summary>CAVES' tune, as notes in the order they are played.</summary>
    public static IReadOnlyList<int> CavesMelody => [.. CavesTune.Select(note => note.Note)];

    /// <inheritdoc cref="CavesCalm"/>
    public static short[] RenderCavesCalm(int sampleRate = Synth.DefaultSampleRate) => PerformCaves(tense: false, sampleRate).Loop;

    /// <inheritdoc cref="CavesCalm"/>
    public static short[] RenderCavesTense(int sampleRate = Synth.DefaultSampleRate) => PerformCaves(tense: true, sampleRate).Loop;

    private static ScoreTake PerformCaves(bool tense, int sampleRate)
    {
        // Written in quavers; a foot taps every three of them.
        Band band = new(CavesTempo, CavesBeats, sampleRate, seed: 1616, pulse: 3f);
        for (int bar = 0; bar < 24; bar++)
        {
            float start = bar * 6f;
            int round = bar / 4, place = bar % 4;
            bool motif = round is 1 or 5;
            Stroke[] riff = place == 3 ? (motif ? CavesTurn : CavesFourth) : place == 1 ? CavesSecond : CavesFirst;

            if (tense)
            {
                // The pursuit: kick on the one and pushed before the two, snare on the two, a deep drum into the next bar.
                band.Drums(Drum.Kick, place == 3 ? "X.x..." : "X.x..x", start, 1f);
                band.Snare(start + 3f);
                band.Drums(Drum.Hat, "xxxXxx", start, 1f, 0.9f);
                if (place == 3)
                {
                    band.Tom(start + 4f, 110f);
                    band.Tom(start + 4.5f, 110f, 0.8f);
                    band.Tom(start + 5f, 84f);
                    band.Tom(start + 5.5f, 66f);
                }

                if (place == 0)
                {
                    band.Crash(start, 0.9f);
                }

                band.Riff(riff, start, CavesRoot);
                foreach (Stroke stroke in riff)
                {
                    band.Bass(CavesRoot - 12 + stroke.Step, start + stroke.At, MathF.Min(stroke.For, 1.8f));
                }

                // Strings on the open fifth, high over it.
                band.Strings(CavesRoot + 24, start, 5.8f, 0.045f);
                band.Strings(CavesRoot + 31, start, 5.8f, 0.04f);
            }
            else
            {
                // A pulse: two thumps close together, and nothing. Every other bar a rim, far off.
                band.Kick(start, 0.8f);
                band.Kick(start + 1f, 0.5f);
                if (bar % 2 == 1)
                {
                    band.Rim(start + 4f, 0.5f);
                }

                // The bass has the riff's bones: F sharp, and the C over it.
                band.Bass(CavesRoot - 12, start, 2.6f, 0.9f);
                band.Bass(CavesRoot - 12 + (place == 3 ? (motif ? 7 : 1) : 6), start + 3f, 2.6f, 0.75f);

                // Water: a drop, on a different quaver each bar.
                int drop = (bar * 5 + 2) % 6;
                band.Chime(90 + (bar % 3) * 3, start + drop, 0.5f, 0.07f);
                band.Chime(96, start + (drop + 3) % 6 + 0.5f, 0.4f, 0.035f);

                // The dark itself: the open fifth, held, and the sour note against it every fourth bar.
                band.Strings(CavesRoot + 12, start, 5.8f, 0.09f);
                band.Strings(CavesRoot + 19, start, 5.8f, 0.07f);
                if (place == 2)
                {
                    band.Strings(CavesRoot + 30, start, 5.8f, 0.04f);
                }
            }
        }

        foreach ((int bar, float at, float held, int note) in CavesTune)
        {
            if (tense)
            {
                band.Brass(note - 12, bar * 6f + at, held, 0.15f, octaves: true);
            }
            else if (bar is < 8 or >= 20)
            {
                // The bowed glass has only the motif.
                band.Whistle(note, bar * 6f + at, held, 0.22f);
            }
        }

        if (tense)
        {
            band.LeadTune(CavesTune, 6f);
        }

        // The echo: each note of the lead comes back a big beat later, and again.
        return band.Mix(tense
            ? new BandMix { Level = ScoreTenseLevel, EchoBeats = 3f, EchoAmount = 0.42f }
            : new BandMix { Level = ScoreStealthLevel, Drums = 0.6f });
    }
}
