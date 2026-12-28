using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// TRIAL's theme (R47): Quill's clockwork. Written for the band, and the first of Eaglet's that is meant to be funny.
//   Hook:  a music box that winds up a scale in thirds, trips on a wrong note, and lands on its feet.
//   Riff:  Eaglet's, moved up to F and played on tiptoe: short plucked notes with a rest after each, answered by a bass
//          that goes oom-pah.
//   Key:   F minor, with the odd note of the major let in.
//   Pace:  118, twenty-four bars, with a clock in it that never stops: tick on the beat, tock off it.
//   Lead:  calm, the music box. Tense (from the call for help), the guitar has the riff and the brass has the music box's tune.
// Ours; it quotes nobody's music. Not heard yet.
public static partial class Music
{
    /// <summary>TRIAL's theme while Quill is marking; and once he is shouting for help.</summary>
    public const string TrialCalm = "music_trial_calm";

    /// <inheritdoc cref="TrialCalm"/>
    public const string TrialTense = "music_trial_tense";

    /// <summary>Beats a minute, and beats in the loop: twenty-four bars of four.</summary>
    public const float TrialTempo = 118f;

    /// <inheritdoc cref="TrialTempo"/>
    public const int TrialBeats = 96;

    /// <summary>How far Eaglet's riff is moved, from D up to F, in semitones.</summary>
    private const int TrialRaise = 3;

    /// <summary>The roots under each bar of the riff, and under each two bars of the box's tune.</summary>
    private static readonly int[] TrialRoots = [41, 36], TrialSteps = [41, 46, 37, 36];

    /// <summary>The hook, over two bars: the beat, how long, the note. Up in thirds, one wrong step, and home.</summary>
    private static readonly (float At, float For, int Note)[] TrialBox =
        [(0f, 0.5f, 65), (0.5f, 0.5f, 68), (1f, 0.5f, 67), (1.5f, 0.5f, 70), (2f, 0.5f, 68), (2.5f, 0.5f, 72), (3f, 1f, 71), (4.5f, 0.5f, 72), (5f, 0.5f, 67), (5.5f, 0.5f, 64), (6f, 1.5f, 65)];

    /// <summary>TRIAL's own riff, as notes in the order they are played: the music box.</summary>
    public static IReadOnlyList<int> TrialRiff => [.. TrialBox.Select(note => note.Note)];

    /// <summary>TRIAL's tune, as notes in the order they are played: Eaglet's riff in F, and the music box.</summary>
    public static IReadOnlyList<int> TrialMelody => [.. EagletMotif.Select(note => note.Note + TrialRaise), .. TrialRiff];

    private static ScoreTake PerformTrial(bool tense, int sampleRate)
    {
        Band band = new(TrialTempo, TrialBeats, sampleRate, seed: 4701);
        const int rounds = TrialBeats / RiffBeats;
        for (int round = 0; round < rounds; round++)
        {
            float start = round * RiffBeats;
            TrialClock(band, start, tense ? 0.05f : 0.06f);
            if (tense)
            {
                TrialRescue(band, start, round);
            }
            else
            {
                TrialTiptoe(band, start, round);
            }
        }

        return band.Mix(tense
            ? new BandMix { Level = ScoreTenseLevel, RhythmDrive = 13f, EchoBeats = 0.5f, EchoAmount = 0.16f }
            : new BandMix { Level = ScoreCalmLevel, RhythmDrive = 2.5f, EchoBeats = 1f, EchoAmount = 0.2f });
    }

    /// <summary>Two bars of a clock, tick and tock.</summary>
    private static void TrialClock(Band band, float start, float loud)
    {
        for (int beat = 0; beat < RiffBeats; beat++)
        {
            band.Tick(start + beat, loud, 2300f);
            band.Tick(start + beat + 0.5f, loud * 0.7f, 1700f);
        }
    }

    /// <summary>Two bars of the calm loop: oom-pah underneath, and over it the riff on tiptoe or the box, turn about.</summary>
    private static void TrialTiptoe(Band band, float start, int round)
    {
        bool box = round % 4 >= 2;
        for (int beat = 0; beat < RiffBeats; beat++)
        {
            int root = box ? TrialSteps[round % 2 * 2 + beat / 4] : TrialRoots[beat / 4];
            if (beat % 2 == 0)
            {
                // Oom, on the root and then the fifth.
                band.Bass(root + (beat % 4 == 2 ? -5 : 0), start + beat, 0.4f, 1f);
                band.Kick(start + beat, 0.7f);
            }
            else
            {
                band.Pick(root + 19, start + beat, 0.2f, 0.34f);
                band.Pick(root + 24, start + beat, 0.2f, 0.3f);
                band.Rim(start + beat, 0.6f);
            }
        }

        if (!box)
        {
            foreach ((int note, float at, float _) in EagletMotif)
            {
                band.Pick(note + TrialRaise + 12, start + at, 0.24f, 0.72f);
            }
        }

        if (box || round % 4 == 1)
        {
            foreach ((float at, float held, int note) in TrialBox)
            {
                band.Chime(note + 12, start + at, held, box ? 0.1f : 0.04f);
            }
        }

        if (round % 4 == 3)
        {
            // The spring runs down, and is wound again.
            for (int i = 0; i < 6; i++)
            {
                band.Tick(start + 7f + i / 6f, 0.05f + i * 0.012f, 900f + i * 260f);
            }
        }
    }

    /// <summary>Two bars of the rescue: the same oom-pah at a gallop, the riff on the guitar, and the box's tune blown on brass.</summary>
    private static void TrialRescue(Band band, float start, int round)
    {
        bool box = round % 4 >= 2;
        for (int bar = 0; bar < 2; bar++)
        {
            float at = start + bar * 4f;
            int root = box ? TrialSteps[round % 2 * 2 + bar] : TrialRoots[bar];
            for (float beat = 0f; beat < 4f; beat += 0.5f)
            {
                band.Bass(root + (beat % 2f == 1f ? 12 : 0), at + beat, 0.4f, beat % 1f == 0f ? 1f : 0.72f);
            }

            foreach (float beat in (float[])[0.5f, 1.5f, 2.5f, 3.5f])
            {
                band.Chord(root, at + beat, 0.42f, 0.95f);
            }

            band.Drums(Drum.Kick, "X...X..oX...X.o.", at, 0.25f);
            band.Drums(Drum.Snare, bar == 1 && box ? "..o.X.o...ooXoXX" : "..o.X.o...o.X.o.", at, 0.25f, 1.05f);
            band.Drums(Drum.Hat, "x.xxx.xxx.xxx.xx", at, 0.25f, 0.7f);
        }

        if (round % 2 == 0)
        {
            band.Crash(start, 0.5f);
        }

        if (!box || round % 8 >= 6)
        {
            foreach ((int note, float at, float held) in EagletMotif)
            {
                band.Chug(note + TrialRaise, start + at, 0.8f);
                band.Lead(note + TrialRaise + 12, start + at, held * 0.8f);
            }
        }

        if (box)
        {
            foreach ((float at, float held, int note) in TrialBox)
            {
                band.Brass(note, start + at, held * 0.85f, 0.1f, octaves: true);
                band.Lead(note + 12, start + at, held * 0.85f, 0.7f);
                band.Chime(note + 12, start + at, held, 0.03f);
            }
        }
    }
}
