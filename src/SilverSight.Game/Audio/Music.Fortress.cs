using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// FORTRESS's theme (R55). An army comes up the garden of a very expensive house.
//   Hook:   four steps up and four steps down round a chord, every one of them trembled on a mandolin: the house's own music, being marched on.
//   Riff:   Eaglet's, on the guitars, with the horns behind it.
//   Key:    D minor, the key both riffs were first written in, and which no other theme of the act has. The bass comes down the four
//           old southern steps under it: D, C, B flat, A.
//   Pace:   122, thirty-two bars: a march. A field drum's semiquavers never stop, where the others of the act break their beat or gallop.
//   Colour: the mandolin, and low horns.
// The laboratory has the calm one, which thins to the drum and the mandolin every other round. Ours; it quotes nobody's music. Not heard yet.
public static partial class Music
{
    /// <summary>FORTRESS's theme with nobody after you; and with everybody.</summary>
    public const string FortressCalm = "music_fortress_calm";

    /// <inheritdoc cref="FortressCalm"/>
    public const string FortressTense = "music_fortress_tense";

    /// <summary>Beats a minute, and beats in the loop: thirty-two bars of four.</summary>
    public const float FortressTempo = 122f;

    /// <inheritdoc cref="FortressTempo"/>
    public const int FortressBeats = 128;

    /// <summary>The hook, over two bars: the beat, how long, the note.</summary>
    private static readonly (float At, float For, int Note)[] FortressTremble =
    [
        (0f, 1.5f, 74), (1.5f, 0.5f, 76), (2f, 1.5f, 77), (3.5f, 0.5f, 79),
        (4f, 1.5f, 77), (5.5f, 0.5f, 74), (6f, 1f, 73), (7f, 1f, 69),
    ];

    /// <summary>The bass's four steps down, two beats to each.</summary>
    private static readonly int[] FortressSteps = [38, 36, 34, 33];

    /// <summary>FORTRESS's own riff, as notes in the order they are played.</summary>
    public static IReadOnlyList<int> FortressRiff => [.. FortressTremble.Select(note => note.Note)];

    /// <summary>FORTRESS's tune: Eaglet's riff, and the hook.</summary>
    public static IReadOnlyList<int> FortressMelody => [.. EagletMotif.Select(note => note.Note), .. FortressRiff];

    private static ScoreTake PerformFortress(bool tense, int sampleRate)
    {
        Band band = new(FortressTempo, FortressBeats, sampleRate, seed: 5501);
        for (int round = 0; round < FortressBeats / RiffBeats; round++)
        {
            // Four rounds: the hook, the riff, the hook again, and the riff with the hook over it.
            float start = round * RiffBeats;
            int turn = round % 4;
            bool riff = turn is 1 or 3, hook = turn != 1;
            FortressMarch(band, start, riff, tense, fill: turn == 3);
            if (riff)
            {
                foreach ((int note, float at, float held) in EagletMotif)
                {
                    band.Pick(note, start + at, held * 0.9f, tense ? 1f : 0.7f);
                    if (tense)
                    {
                        band.Lead(note + 12, start + at, held * 0.95f, turn == 3 ? 0.7f : 1f);
                        band.Brass(note, start + at, held * 0.8f, 0.07f, octaves: true);
                    }
                }
            }

            if (hook)
            {
                foreach ((float at, float held, int note) in FortressTremble)
                {
                    Mandolin(band, note, start + at, held, tense ? 0.13f : 0.11f);
                    if (tense && !riff)
                    {
                        band.Lead(note, start + at, held * 0.92f, 0.9f);
                    }
                }
            }
        }

        return band.Mix(tense
            ? new BandMix { Level = ScoreTenseLevel, RhythmDrive = 9f, EchoBeats = 0.75f, EchoAmount = 0.18f }
            : new BandMix { Level = ScoreCalmLevel, RhythmDrive = 3.5f, LeadDrive = 3f });
    }

    /// <summary>Two bars of what is under it: the field drum, the feet, and the four steps down.</summary>
    private static void FortressMarch(Band band, float start, bool riff, bool tense, bool fill)
    {
        const float semiquaver = 0.25f;
        if (tense)
        {
            band.Crash(start, riff ? 0.6f : 0.4f);
            band.Drums(Drum.Kick, "X.X.X.X.X.X.X.XX", start, 0.5f, 0.95f);
            band.Drums(Drum.Snare, fill ? "o.ooXoooo.ooXooooxoxXxoxxxXxXXXX" : "o.ooXoooo.ooXoxoo.ooXoooo.ooXoxx", start, semiquaver);
            band.Drums(Drum.Hat, "xXxXxXxXxXxXxXxX", start, 0.5f, 0.6f);
        }
        else
        {
            band.Drums(Drum.Kick, "X.x.X.x.X.x.X.x.", start, 0.5f, 0.6f);
            band.Drums(Drum.Snare, "o...o.oo....o.ooo...o.ooo.oooooo", start, semiquaver, 0.7f);
            band.Drums(Drum.Rim, "..x...x...x...x.", start, 0.5f, 0.5f);
        }

        for (int step = 0; step < FortressSteps.Length; step++)
        {
            // Under the riff it stays at home for a bar and goes to the A for the other, as the riff does.
            int root = riff ? (step < 2 ? 38 : 33) : FortressSteps[step];
            float at = start + step * 2f;
            band.Bass(root, at, 0.7f, 1f);
            band.Bass(root, at + 1f, 0.45f, 0.8f);
            band.Bass(root + (step % 2 == 1 ? 12 : 7), at + 1.5f, 0.4f, 0.75f);
            band.Brass(root + 12, at, 1.7f, tense ? 0.06f : 0.045f);
            if (!tense)
            {
                continue;
            }

            if (riff)
            {
                band.Chug(root + 12, at + 1f, 0.5f);
                continue;
            }

            band.Chord(root + 12, at, 0.9f, 0.9f);
            band.Chug(root + 12, at + 1f, 0.9f);
            band.Chug(root + 12, at + 1.25f, 0.6f);
            band.Chug(root + 12, at + 1.5f, 0.9f);
            band.Chug(root + 12, at + 1.75f, 0.6f);
        }
    }

    /// <summary>A held note as a mandolin has to play it: struck over and over, six to the beat, and swelling a little.</summary>
    private static void Mandolin(Band band, int note, float at, float beats, float loud)
    {
        const float stroke = 1f / 6f;
        int strokes = (int)MathF.Round(beats / stroke);
        for (int i = 0; i < strokes; i++)
        {
            float swell = 0.7f + 0.3f * MathF.Sin(MathF.PI * (i + 1) / (strokes + 1)), down = i % 2 == 0 ? 1f : 0.8f;

            // Two strings to a note, never quite agreeing.
            foreach (float apart in (float[])[0.998f, 1.003f])
            {
                band.Colour(new SynthVoice
                {
                    Wave = Waveform.Triangle, Frequency = Hertz(note) * apart, Volume = loud * swell * down, Delay = band.At(at + i * stroke), Attack = 0.001f, Decay = 0.09f, Sustain = 0f, Hold = 0f, Release = 0.03f,
                    Highpass = 200f, Drive = 1.8f,
                });
            }
        }
    }
}
