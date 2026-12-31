using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// PLANE's themes (R52). Gavin, 29 Dec 2026: "a fairly upbeat, action like theme throughout, doubled notes to drive it and a tense
// theme at the end when youre mia and taken hostage". Written for the band.
//   Hook:  a climb out, every note of it struck twice, up through the chord and over the top, and down again to go round.
//   Riff:  Eaglet's, up a semitone, and every note of it struck twice as well: the bass and the hats do nothing else either.
//   Key:   E flat minor, leaning on its major for the hook: F sharp, C sharp, B. The one theme of the act's that sounds pleased with itself.
//   Pace:  158, thirty-two bars. Calm it is the same tune already moving, with half the kit: he asked for it throughout.
//   Tense: four on the floor, the whole kit, both guitars, and the hook on brass.
// And the other: a slow heart, a clock, two strings a semitone apart that never settle, and Eaglet's riff at a quarter of its pace, going flat.
// Ours; it quotes nobody's music. Not heard yet.
public static partial class Music
{
    /// <summary>PLANE's theme in the hold; and upstairs, to the flight deck.</summary>
    public const string PlaneCalm = "music_plane_calm";

    /// <inheritdoc cref="PlaneCalm"/>
    public const string PlaneTense = "music_plane_tense";

    /// <summary>What plays from the moment the flight deck is found empty: one loop, by itself.</summary>
    public const string PlaneTaken = "music_plane_taken";

    /// <summary>Beats a minute, and beats in the loop: thirty-two bars of four.</summary>
    public const float PlaneTempo = 158f;

    /// <inheritdoc cref="PlaneTempo"/>
    public const int PlaneBeats = 128;

    /// <summary>The same for the other: eight bars, very slow.</summary>
    public const float PlaneTakenTempo = 66f;

    /// <inheritdoc cref="PlaneTakenTempo"/>
    public const int PlaneTakenBeats = 32;

    /// <summary>How far Eaglet's riff is moved, from D up to E flat, in semitones.</summary>
    private const int PlaneRaise = 1;

    /// <summary>The roots under each bar of the riff, and under each bar of the climb.</summary>
    private static readonly int[] PlaneRoots = [39, 34], PlaneLift = [42, 37, 35, 37];

    /// <summary>The hook, over two bars, as it is before it is doubled: the beat, how long, the note.</summary>
    private static readonly (float At, float For, int Note)[] PlaneClimb =
        [(0f, 0.5f, 66), (0.5f, 0.5f, 70), (1f, 1f, 73), (2f, 0.5f, 75), (2.5f, 0.5f, 73), (3f, 1f, 78), (4f, 0.5f, 77), (4.5f, 0.5f, 75), (5f, 1f, 73), (6f, 1f, 70), (7f, 1f, 68)];

    /// <summary>PLANE's own riff, as notes in the order they are played: the climb, each note twice.</summary>
    public static IReadOnlyList<int> PlaneRiff => [.. PlaneClimb.SelectMany(note => (int[])[note.Note, note.Note])];

    /// <summary>PLANE's tune, as notes in the order they are played: Eaglet's riff in E flat, and the climb.</summary>
    public static IReadOnlyList<int> PlaneMelody => [.. EagletMotif.Select(note => note.Note + PlaneRaise), .. PlaneRiff];

    private static ScoreTake PerformPlane(bool tense, int sampleRate)
    {
        Band band = new(PlaneTempo, PlaneBeats, sampleRate, seed: 5201);
        const int rounds = PlaneBeats / RiffBeats;
        for (int round = 0; round < rounds; round++)
        {
            PlaneRound(band, round * RiffBeats, round, tense);
        }

        return band.Mix(tense
            ? new BandMix { Level = ScoreTenseLevel, RhythmDrive = 10f, EchoBeats = 0.75f, EchoAmount = 0.18f }
            : new BandMix { Level = ScoreCalmLevel, RhythmDrive = 4f, EchoBeats = 0.75f, EchoAmount = 0.28f });
    }

    /// <summary>Two bars: the riff, or for two rounds in every four the climb.</summary>
    private static void PlaneRound(Band band, float start, int round, bool tense)
    {
        bool climbs = round % 4 >= 2;
        if (tense && round % 4 == 0)
        {
            band.Crash(start, 0.5f);
        }

        for (int bar = 0; bar < 2; bar++)
        {
            float at = start + bar * 4f;
            int root = climbs ? PlaneLift[round % 2 * 2 + bar] : PlaneRoots[bar];
            bool fill = tense && bar == 1 && round % 4 == 3;
            band.Drums(Drum.Kick, tense ? "X...X...X...X.X." : "X.......X.......", at, 0.25f, tense ? 1f : 0.7f);
            band.Drums(Drum.Snare, fill ? "....X...XXooXXXX" : tense ? "....X.......X..o" : "............o...", at, 0.25f, tense ? 1f : 0.7f);
            band.Drums(Drum.Hat, tense ? "XX.xXX.xXX.xXX.x" : "xx..xx..xx..xx..", at, 0.25f, tense ? 0.65f : 0.5f);
            if (!tense)
            {
                band.Drums(Drum.Rim, "....X.......X...", at, 0.25f, 0.5f);
            }

            // The engine of it: two quick notes and a breath, on every beat of every bar.
            for (int beat = 0; beat < 4; beat++)
            {
                float on = at + beat;
                int octave = beat == 3 ? 12 : 0;
                band.Bass(root + octave, on, 0.22f, 1f);
                band.Bass(root + octave, on + 0.25f, 0.22f, 0.85f);
                band.Bass(root, on + 0.75f, 0.2f, 0.6f);
                if (tense)
                {
                    band.Chug(root + (root < 38 ? 12 : 0), on, beat % 2 == 0 ? 1f : 0.8f);
                    band.Chug(root + (root < 38 ? 12 : 0), on + 0.25f, 0.8f);
                }
            }

            // Open air over it.
            band.Strings(root + 24, at, 3.9f, tense ? 0.03f : 0.05f);
            band.Strings(root + 31, at, 3.9f, tense ? 0.025f : 0.04f);
        }

        if (climbs)
        {
            foreach ((float at, float held, int note) in PlaneClimb)
            {
                float half = held / 2f;
                foreach (float strike in (float[])[0f, half])
                {
                    if (tense)
                    {
                        band.Lead(note, start + at + strike, half * 0.85f, strike == 0f ? 0.95f : 0.8f);
                        band.Brass(note - 12, start + at + strike, half * 0.8f, 0.07f, octaves: true);
                    }
                    else
                    {
                        band.Pick(note, start + at + strike, half * 0.9f, strike == 0f ? 0.8f : 0.6f);
                        band.Chime(note + 12, start + at + strike, half, 0.03f);
                    }
                }
            }

            return;
        }

        foreach ((int note, float at, float held) in EagletMotif)
        {
            float half = held / 2f;
            band.Pick(note + PlaneRaise, start + at, half * 0.9f, tense ? 1f : 0.7f);
            band.Pick(note + PlaneRaise, start + at + half, half * 0.9f, tense ? 0.85f : 0.5f);
            if (tense)
            {
                band.Lead(note + PlaneRaise + 12, start + at, half * 0.85f, 0.75f);
                band.Lead(note + PlaneRaise + 12, start + at + half, half * 0.85f, 0.6f);
            }
        }
    }

    /// <summary>What plays while the player is taken: nothing in it hurries, and nothing in it settles.</summary>
    public static short[] RenderPlaneTaken(int sampleRate = Synth.DefaultSampleRate)
    {
        Band band = new(PlaneTakenTempo, PlaneTakenBeats, sampleRate, seed: 5202);
        for (int bar = 0; bar < PlaneTakenBeats / 4; bar++)
        {
            float at = bar * 4f;
            for (int beat = 0; beat < 4; beat += 2)
            {
                // A heart, and a clock that is not with it.
                band.Kick(at + beat, 0.6f);
                band.Kick(at + beat + 0.35f, 0.4f);
                band.Bass(27, at + beat, 1.8f, 0.7f);
            }

            for (float beat = 0f; beat < 4f; beat += 0.75f)
            {
                band.Tick(at + beat, 0.05f, 1900f);
            }

            band.Strings(63, at, 4.1f, 0.06f);
            band.Strings(bar % 2 == 0 ? 64 : 62, at, 4.1f, 0.05f);
            band.Strings(bar % 4 == 3 ? 52 : 51, at, 4.1f, 0.07f);
        }

        // His riff, or as much of it as he gets out: four times as slow, each note let go flat.
        foreach ((int note, float at, float held) in EagletMotif)
        {
            float beat = at * 4f;
            if (beat < PlaneTakenBeats - 1f)
            {
                band.Pick(note + PlaneRaise, beat, held * 3.4f, 0.8f);
                band.Chime(note + PlaneRaise + 12, beat + 0.06f, held * 3f, 0.04f);
            }
        }

        return band.Mix(new BandMix { Level = ScoreStealthLevel, RhythmDrive = 2f, EchoBeats = 1.5f, EchoAmount = 0.4f }).Loop;
    }
}
