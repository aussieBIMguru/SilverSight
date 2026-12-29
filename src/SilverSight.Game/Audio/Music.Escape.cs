using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// ESCAPE's theme (R54). Two agents who can't be seen together, one leading and the other covering, in somebody else's castle.
//   Hook:   up a chord three notes to the beat, as up a stair, and down the far side a step at a time.
//   Riffs:  both. Sparrow's asks on the lead, Eaglet's answers on the guitars, and on the walls they are played at once.
//   Key:    F sharp minor, which only CHAMBERS has had, and at half as fast again.
//   Pace:   148, twenty-four bars, and every beat of it in three: a gallop. Nothing else in the second act is counted so.
//   Colour: a church organ and tubular bells, for the place; the bells are the alarm's, and are in tune with it.
// Nothing at all is played until the cells open (SoundDirector.Escape.cs). Ours; it quotes nobody's music. Not heard yet.
public static partial class Music
{
    /// <summary>ESCAPE's theme with nobody after you; and with everybody.</summary>
    public const string EscapeCalm = "music_escape_calm";

    /// <inheritdoc cref="EscapeCalm"/>
    public const string EscapeTense = "music_escape_tense";

    /// <summary>Beats a minute, and beats in the loop: twenty-four bars of four, each beat in three.</summary>
    public const float EscapeTempo = 148f;

    /// <inheritdoc cref="EscapeTempo"/>
    public const int EscapeBeats = 96;

    /// <summary>How far both riffs are moved, from D minor up to F sharp minor, in semitones.</summary>
    private const int EscapeRaise = 4;

    /// <summary>A third of a beat, which is what the whole of it is counted in.</summary>
    private const float Trip = 1f / 3f;

    /// <summary>The hook, over two bars: the beat, how long, the note.</summary>
    private static readonly (float At, float For, int Note)[] EscapeStair =
    [
        (0f, Trip, 66), (Trip, Trip, 69), (2f * Trip, Trip, 73), (1f, 2f * Trip, 78), (5f * Trip, Trip, 76), (2f, 2f * Trip, 74), (8f * Trip, Trip, 73), (3f, 0.9f, 71),
        (4f, Trip, 65), (13f * Trip, Trip, 68), (14f * Trip, Trip, 71), (5f, 2f * Trip, 77), (17f * Trip, Trip, 74), (6f, 2f * Trip, 73), (20f * Trip, Trip, 71), (7f, 0.9f, 68),
    ];

    /// <summary>ESCAPE's own riff, as notes in the order they are played.</summary>
    public static IReadOnlyList<int> EscapeRiff => [.. EscapeStair.Select(note => note.Note)];

    /// <summary>ESCAPE's tune: Sparrow's riff, Eaglet's, and the stair.</summary>
    public static IReadOnlyList<int> EscapeMelody => [.. Motif.Select(note => note.Note + EscapeRaise), .. EagletMotif.Select(note => note.Note + EscapeRaise), .. EscapeRiff];

    /// <summary>Where a note written on the half beat falls when the beat is in three: two thirds of the way along it.</summary>
    private static float InThree(float at)
    {
        float whole = MathF.Floor(at);
        return whole + (at - whole > 0.25f ? 2f * Trip : 0f);
    }

    private static ScoreTake PerformEscape(bool tense, int sampleRate)
    {
        Band band = new(EscapeTempo, EscapeBeats, sampleRate, seed: 5401);
        for (int round = 0; round < EscapeBeats / RiffBeats; round++)
        {
            // Four rounds: one riff, the other, and the stair twice; the third time through, both riffs together before it.
            float start = round * RiffBeats;
            int turn = round % 4;
            bool together = round >= 8, stair = turn >= 2;
            EscapeGallop(band, start, stair, tense, fill: turn == 3);
            if (turn == 0 || (together && turn == 1))
            {
                foreach ((int note, float at, float held) in Motif)
                {
                    band.Lead(note + EscapeRaise + (tense ? 12 : 0), start + InThree(at), held * 0.95f, tense ? 1f : 0.7f);
                    band.Organ(note + EscapeRaise, start + InThree(at), held * 0.95f, tense ? 0.05f : 0.07f);
                }
            }

            if (turn == 1 || (together && turn == 0))
            {
                foreach ((int note, float at, float held) in EagletMotif)
                {
                    band.Pick(note + EscapeRaise, start + InThree(at), held * 0.9f, tense ? 1f : 0.7f);
                    if (tense)
                    {
                        band.Brass(note + EscapeRaise, start + InThree(at), held * 0.7f, 0.07f, octaves: true);
                    }
                }
            }

            if (stair)
            {
                foreach ((float at, float held, int note) in EscapeStair)
                {
                    band.Pick(note - 12, start + at, held, tense ? 0.9f : 0.75f);
                    if (tense)
                    {
                        band.Lead(note + (turn == 3 ? 12 : 0), start + at, held * 0.9f, 0.85f);
                    }
                }
            }
        }

        return band.Mix(tense
            ? new BandMix { Level = ScoreTenseLevel, RhythmDrive = 10f, EchoBeats = 2f * Trip, EchoAmount = 0.16f }
            : new BandMix { Level = ScoreCalmLevel, RhythmDrive = 4f, LeadDrive = 3f, EchoBeats = 4f * Trip, EchoAmount = 0.35f });
    }

    /// <summary>Two bars of what is under it: a horse's feet, a bass that runs with them, and the bells.</summary>
    private static void EscapeGallop(Band band, float start, bool stair, bool tense, bool fill)
    {
        // Home and away under the riffs; under the stair, down through the relative major and back up to the same place.
        int[] roots = stair ? [38, 40, 42, 37] : [42, 42, 37, 37];
        if (tense)
        {
            band.Crash(start, 0.5f);
            band.Drums(Drum.Kick, "X.xX.xX.xX.xX.xX.xX.xX.x", start, Trip, 0.95f);
            band.Drums(Drum.Snare, fill ? "...X..o..X.....X..xxxXXX" : "...X..o..X.....X..o..X.o", start, Trip);
            band.Drums(Drum.Hat, "XxxXxxXxxXxxXxxXxxXxxXxx", start, Trip, 0.6f);
        }
        else
        {
            band.Drums(Drum.Kick, "X..x.xX..x.xX..x.xX..x.x", start, Trip, 0.6f);
            band.Drums(Drum.Rim, "...x.....x.....x.....x.x", start, Trip, 0.6f);
            band.Drums(Drum.Hat, "x.xx.xx.xx.xx.xx.xx.xx.x", start, Trip, 0.4f);
        }

        for (int half = 0; half < roots.Length; half++)
        {
            int root = roots[half];
            float at = start + half * 2f;
            bool minor = root is 42;
            band.Organ(root + 24, at, 1.9f, 0.05f);
            band.Organ(root + 24 + (minor ? 3 : 4), at, 1.9f, 0.04f);
            band.Organ(root + 31, at, 1.9f, 0.04f);

            // The alarm's own two notes, a bell to each.
            band.Chime(half % 2 == 0 ? 73 : 66, at, 1.6f, tense ? 0.05f : 0.035f);
            for (int beat = 0; beat < 2; beat++)
            {
                float on = at + beat;
                band.Bass(root, on, 0.5f, 1f);
                band.Bass(root + (beat == 1 ? 12 : 0), on + 2f * Trip, 0.28f, 0.8f);
                if (!tense)
                {
                    continue;
                }

                if (beat == 0)
                {
                    band.Chord(root + 12, on, 0.6f, 0.85f);
                }
                else
                {
                    band.Chug(root + 12, on, 0.95f);
                    band.Chug(root + 12, on + Trip, 0.65f);
                }

                band.Chug(root + 12, on + 2f * Trip, 0.85f);
            }
        }

        if (fill && tense)
        {
            band.Tom(start + 6f, 150f);
            band.Tom(start + 6f + 2f * Trip, 120f);
            band.Tom(start + 7f, 95f);
            band.Tom(start + 7f + 2f * Trip, 75f);
        }
    }
}
