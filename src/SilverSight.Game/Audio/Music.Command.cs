using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// COMMAND's theme (R69): Eagle's, in somebody's school for soldiers.
//   Hook:   drill. One calls four notes, and the whole squad gives them back a bar later and an octave down. No other theme answers itself with
//           its own words.
//   Riff:   Eaglet's, in the G an octave under SIEGE's: the lowest the guitars have had it.
//   Pace:   168, thirty-two bars, on boots: left, left, left right left, on a low drum, and the snare kept for the last beat of the bar.
//   Colour: a small bright bleep in semiquavers, for the screens, which changes its mind every bar. No horns while it is quiet.
// Calm is on hands and knees over their heads, with the boots a long way down; the full band is the grille giving way. Ours; it quotes nobody's
// music. Not heard yet.
public static partial class Music
{
    /// <summary>COMMAND's theme in the vents; and from the drop on.</summary>
    public const string CommandCalm = "music_command_calm";

    /// <inheritdoc cref="CommandCalm"/>
    public const string CommandTense = "music_command_tense";

    /// <summary>Beats a minute, and beats in the loop: thirty-two bars of four.</summary>
    public const float CommandTempo = 168f;

    /// <inheritdoc cref="CommandTempo"/>
    public const int CommandBeats = 128;

    /// <summary>How far Eaglet's riff is moved, from D minor down to G minor, in semitones.</summary>
    private const int CommandRaise = -7;

    /// <summary>How long after a call the squad gives it back, in beats, and how far down, in semitones.</summary>
    private const float CommandAnswerBeats = 4f;
    private const int CommandAnswerDown = -12;

    /// <summary>The call, over a bar: the beat, how long, the note.</summary>
    private static readonly (float At, float For, int Note)[] CommandCall = [(0f, 0.45f, 74), (0.5f, 0.45f, 74), (1.5f, 1f, 77), (3f, 0.6f, 72)];

    /// <summary>The same thing the second time it is called: it ends up where it began to go.</summary>
    private static readonly (float At, float For, int Note)[] CommandSecondCall = [(0f, 0.45f, 74), (0.5f, 0.45f, 72), (1.5f, 1f, 70), (3f, 0.6f, 67)];

    /// <summary>COMMAND's own hook, call and answer, as notes in the order they are played.</summary>
    public static IReadOnlyList<int> CommandRiff => [.. CommandCall.Select(note => note.Note), .. CommandCall.Select(note => note.Note + CommandAnswerDown)];

    /// <summary>COMMAND's tune: Eaglet's riff, and the hook.</summary>
    public static IReadOnlyList<int> CommandMelody => [.. EagletMotif.Select(note => note.Note + CommandRaise), .. CommandRiff];

    private static ScoreTake PerformCommand(bool tense, int sampleRate)
    {
        Band band = new(CommandTempo, CommandBeats, sampleRate, seed: 6901);
        for (int round = 0; round < CommandBeats / RiffBeats; round++)
        {
            // Two halves of eight rounds: four of drill, two of the riff, and two of both, the squad answering over it.
            float start = round * RiffBeats;
            int turn = round % 8;
            bool riff = turn >= 4, drill = turn is < 4 or >= 6;
            CommandBoots(band, start, turn, tense);
            if (riff)
            {
                foreach ((int note, float at, float held) in EagletMotif)
                {
                    band.Pick(note + CommandRaise, start + at, held * 0.9f, tense ? 1f : 0.5f);
                    if (tense)
                    {
                        band.Lead(note + CommandRaise + 12, start + at, held * 0.95f, drill ? 0.7f : 1f);
                        band.Brass(note + CommandRaise, start + at, held * 0.8f, 0.06f, octaves: true);
                    }
                }
            }

            if (!drill)
            {
                continue;
            }

            foreach ((float at, float held, int note) in turn % 2 == 0 ? CommandCall : CommandSecondCall)
            {
                float answer = start + CommandAnswerBeats + at;
                int low = note + CommandAnswerDown;
                if (!tense)
                {
                    band.Whistle(note, start + at, held, 0.035f);
                    band.Pick(low, answer, held, 0.45f);
                    continue;
                }

                band.Lead(note, start + at, held * 0.95f, 0.95f);

                // Everybody at once: two guitars, the horns and the bass.
                band.Chord(low - 12, answer, held * 0.8f, 0.8f);
                band.Pick(low, answer, held * 0.9f, 1f);
                band.Brass(low, answer, held * 0.85f, 0.08f, octaves: true);
            }
        }

        return band.Mix(tense
            ? new BandMix { Level = ScoreTenseLevel, RhythmDrive = 10f, EchoBeats = 0.5f, EchoAmount = 0.14f }
            : new BandMix { Level = ScoreStealthLevel, RhythmDrive = 2f, LeadDrive = 2f, EchoBeats = 0.75f, EchoAmount = 0.36f });
    }

    /// <summary>Two bars of what is under it: the boots, the bass that walks with them, and the screens.</summary>
    private static void CommandBoots(Band band, float start, int turn, bool tense)
    {
        // G and E flat while they drill; down through F and back by D under the riff.
        int[] roots = turn switch { 1 => [43, 39], 3 => [39, 41], 5 => [43, 38], 7 => [41, 38], _ => [43, 43] };
        for (int bar = 0; bar < roots.Length; bar++)
        {
            int root = roots[bar];
            float at = start + bar * 4f;

            // Left, left, left right left.
            foreach (float step in (float[])[0f, 1f, 2f, 2.5f, 3f])
            {
                band.Bass(root - 12, at + step, 0.4f, step == 0f ? 1f : tense ? 0.85f : 0.6f);
                if (!tense)
                {
                    band.Tom(at + step, 62f, step == 0f ? 0.4f : 0.28f);
                }
            }

            band.Strings(root + 24, at, 3.9f, tense ? 0.03f : 0.02f);
            CommandScreens(band, root + 36, at, bar + turn, tense ? 0.016f : 0.011f);
            if (!tense)
            {
                band.Tick(at + 3f, 0.014f, 1700f);
                continue;
            }

            band.Chord(root, at, 0.9f, 0.9f);
            for (int step = 4; step < 16; step++)
            {
                if (step % 4 != 1)
                {
                    band.Chug(root, at + step * 0.25f, step % 2 == 0 ? 0.9f : 0.55f);
                }
            }
        }

        if (!tense)
        {
            return;
        }

        band.Crash(start, turn is 0 or 4 ? 0.55f : 0.28f);
        band.Drums(Drum.Kick, "X...X...X.X.X...X...X...X.X.X.x.", start, 0.25f, 0.95f);
        band.Drums(Drum.Snare, turn is 3 or 7 ? "....X.......X...o.ooX.ooXxXxXXXX" : "....X..o....X.x.....X..o.o..X.xx", start, 0.25f);
        band.Drums(Drum.Hat, "x.xxx.xxx.xxx.xxx.xxx.xxx.xxx.xx", start, 0.25f, 0.6f);
    }

    /// <summary>A bar of screens: a fifth and an octave in semiquavers, in one order or another, with holes in it.</summary>
    private static void CommandScreens(Band band, int root, float at, int order, float loud)
    {
        int[] steps = [0, 7, 12, 7, 15, 12, 7, 0];
        for (int i = 0; i < 16; i++)
        {
            if ((i + order) % 5 == 3)
            {
                continue;
            }

            band.Colour(new SynthVoice
            {
                Wave = Waveform.Square, Frequency = Hertz(root + steps[(i * (order % 2 == 0 ? 1 : 3) + order) % steps.Length]), Volume = loud, Delay = band.At(at + i * 0.25f), Attack = 0.001f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.02f,
                Highpass = 500f,
            });
        }
    }
}
