using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// CARRIER's theme (R66): the third act's first, and Sparrow's.
//   Hook:   a bosun's pipe. One note held, a leap up off it, and a long fall back: it is whistled while nobody knows and sung by the lead after.
//   Riff:   Sparrow's motif, in B flat minor, which only SUMMIT has had.
//   Pace:   128 on an engine that never stops: three quavers, three and two, low and even, the swell of a ship. Nothing else is counted so.
//   Colour: a ping from a long way down, struck iron, and low strings. There is no organ in it, and no guitar until the deck.
// Calm is below decks; the full band is the helicopters. Ours; it quotes nobody's music. Not heard yet.
public static partial class Music
{
    /// <summary>CARRIER's theme below decks; and once there is an alarm, or a fight.</summary>
    public const string CarrierCalm = "music_carrier_calm";

    /// <inheritdoc cref="CarrierCalm"/>
    public const string CarrierTense = "music_carrier_tense";

    /// <summary>Beats a minute, and beats in the loop: thirty-two bars of four.</summary>
    public const float CarrierTempo = 128f;

    /// <inheritdoc cref="CarrierTempo"/>
    public const int CarrierBeats = 128;

    /// <summary>How far Sparrow's riff is moved, from D minor down to B flat minor, in semitones.</summary>
    private const int CarrierRaise = -4;

    /// <summary>The pipe, over two bars: the beat, how long, the note.</summary>
    private static readonly (float At, float For, int Note)[] CarrierPipe = [(0f, 1.5f, 77), (1.5f, 0.25f, 82), (1.75f, 2f, 89), (4f, 0.5f, 87), (4.5f, 0.5f, 85), (5f, 1f, 80), (6f, 1.75f, 81)];

    /// <summary>CARRIER's own riff, as notes in the order they are played.</summary>
    public static IReadOnlyList<int> CarrierRiff => [.. CarrierPipe.Select(note => note.Note)];

    /// <summary>CARRIER's tune: Sparrow's riff, and the pipe.</summary>
    public static IReadOnlyList<int> CarrierMelody => [.. Motif.Select(note => note.Note + CarrierRaise), .. CarrierRiff];

    private static ScoreTake PerformCarrier(bool tense, int sampleRate)
    {
        Band band = new(CarrierTempo, CarrierBeats, sampleRate, seed: 6601);
        for (int round = 0; round < CarrierBeats / RiffBeats; round++)
        {
            // Rounds of four: the engine alone, the pipe, the riff, the riff; and the second half with the pipe over the riff.
            float start = round * RiffBeats;
            int turn = round % 4;
            bool second = round >= 8, pipe = turn == 1 || (second && turn == 3), riff = turn >= 2;
            CarrierEngine(band, start, turn, tense);
            if (riff)
            {
                foreach ((int note, float at, float held) in Motif)
                {
                    if (tense)
                    {
                        band.Lead(note + CarrierRaise + 12, start + at, held * 0.95f);
                        band.Brass(note + CarrierRaise, start + at, held * 0.85f, 0.075f, octaves: true);
                    }
                    else
                    {
                        band.Strings(note + CarrierRaise - 12, start + at, held * 0.95f, 0.05f);
                        band.Chime(note + CarrierRaise + 12, start + at, held * 0.6f, 0.024f);
                    }
                }
            }

            if (pipe)
            {
                foreach ((float at, float held, int note) in CarrierPipe)
                {
                    band.Whistle(note, start + at, held * 0.95f, tense ? 0.05f : 0.034f);
                    if (tense)
                    {
                        band.Lead(note - 12, start + at, held * 0.9f, 0.8f);
                    }
                }
            }
        }

        return band.Mix(tense
            ? new BandMix { Level = ScoreTenseLevel, RhythmDrive = 9f, EchoBeats = 0.75f, EchoAmount = 0.18f }
            : new BandMix { Level = ScoreStealthLevel, RhythmDrive = 2f, LeadDrive = 2f, EchoBeats = 1.5f, EchoAmount = 0.46f });
    }

    /// <summary>Two bars of the engine: three, three and two in the bass, and what is struck over it.</summary>
    private static void CarrierEngine(Band band, float start, int turn, bool tense)
    {
        // B flat and G flat; then E flat and F under the riff's second time, which brings it round.
        int[] roots = turn == 3 ? [51, 53] : turn == 1 ? [46, 42] : [46, 46];
        for (int bar = 0; bar < roots.Length; bar++)
        {
            int root = roots[bar];
            float at = start + bar * 4f;
            bool minor = root is 46 or 51;
            foreach (float push in (float[])[0f, 1.5f, 3f])
            {
                band.Bass(root - 12, at + push, push == 3f ? 0.8f : 1.2f, tense ? 1f : 0.7f);
                if (tense)
                {
                    band.Chord(root, at + push, push == 3f ? 0.7f : 1f, 0.8f);
                }
            }

            band.Strings(root + 12, at, 3.9f, tense ? 0.04f : 0.03f);
            band.Strings(root + 12 + (minor ? 3 : 4), at, 3.9f, tense ? 0.035f : 0.022f);
            band.Metal(at + 2f, tense ? 0.05f : 0.022f, 620f);

            if (tense)
            {
                for (int step = 0; step < 16; step++)
                {
                    if (step is not (0 or 6 or 12))
                    {
                        band.Chug(root, at + step * 0.25f, step % 4 == 0 ? 0.9f : 0.55f);
                    }
                }
            }
        }

        if (tense)
        {
            band.Crash(start, 0.45f);
            band.Drums(Drum.Kick, "X.....X.....X...X.....X.....X.x.", start, 0.25f, 0.95f);
            band.Drums(Drum.Snare, turn == 3 ? "....X.......X.......X...x.xxXxXX" : "....X.......X..o....X.......X...", start, 0.25f);
            band.Drums(Drum.Hat, "x.xxX.xxx.xxX.xxx.xxX.xxx.xxX.xx", start, 0.25f, 0.6f);
            return;
        }

        // A ping, and its answer from further off.
        band.Chime(94, start + 0.5f, 2.5f, 0.02f);
        band.Chime(94, start + 3.5f, 2f, 0.008f);
        band.Drums(Drum.Kick, "x...............x...............", start, 0.25f, 0.4f);
        band.Drums(Drum.Rim, "......x.....x.........x.....x...", start, 0.25f, 0.32f);
    }
}
