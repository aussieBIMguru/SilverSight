using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// HAVEN (R57), the last: Gavin asked for "balls to the wall action/driving". Three themes, one after another, and the keys go where you go:
// down to the bottom of the place, and up again.
//
// The way down.
//   Hook:   a pedal: one high note struck over and over, and the note above it falling a half step at a time. Something being counted down.
//   Riff:   Eaglet's, on the guitars.
//   Key:    E minor, then D, C and B: a step lower every eight bars, as each missile is under the last.
//   Pace:   180, thirty-two bars. A kick on every beat and the bass galloping in octaves under it; SURFACE's snare was on the off beat, and this
//           one's never is.
//   Colour: a combo organ's stabs. It is somebody's idea of 1965 down there.
// The bottom of it.
//   Calm:   Sparrow's riff alone, on one string with a heart going under it: what is heard with the guns on you.
//   Tense:  from the first shot. Both riffs at once, nothing taking turns, in B minor, where the way down left off.
//   Hook:   four shoves up against the beat, and a long note to hang from. 186, thirty-two bars.
// The way up.
//   Both, and a gear on top: B minor, C sharp, D and E, back up the steps the way down went by; a siren; the guitars in semiquavers without a rest.
//   Hook:   a run that gets a step further up each time it is tried. 187, forty bars, and the loudest thing in the act.
//   Calm:   the same two riffs a long way up, over strings, once the plane is out of it.
// Ours; they quote nobody's music. Not heard yet.
public static partial class Music
{
    /// <summary>HAVEN's theme on the way down: with nobody after you, and with everybody.</summary>
    public const string HavenCalm = "music_haven_calm", HavenTense = "music_haven_tense";

    /// <summary>The theme of its lowest chamber: with the guns on you, and from Sparrow's first shot.</summary>
    public const string HavenLastCalm = "music_haven_last_calm", HavenLastTense = "music_haven_last_tense";

    /// <summary>The theme of the way back up: out of it and in the air, and before that.</summary>
    public const string HavenClimbCalm = "music_haven_climb_calm", HavenClimbTense = "music_haven_climb_tense";

    /// <summary>What the second and third of them are listed under: no level's names.</summary>
    public const string HavenLastName = "music_haven_last", HavenClimbName = "music_haven_climb";

    /// <summary>Beats a minute and beats in the loop, for each of the three.</summary>
    public const float HavenTempo = 180f, HavenLastTempo = 186f, HavenClimbTempo = 187f;

    /// <inheritdoc cref="HavenTempo"/>
    public const int HavenBeats = 128, HavenLastBeats = 128, HavenClimbBeats = 160;

    /// <summary>How far the riffs, which are written in D, are moved in each quarter of the way down, in semitones; at the bottom; and in each quarter of the way up.</summary>
    private static readonly int[] HavenDown = [2, 0, -2, -3], HavenUp = [-3, -1, 0, 2];

    /// <inheritdoc cref="HavenDown"/>
    private const int HavenBottom = -3;

    /// <summary>The way down's hook, in quavers over two bars and in D: the pedal and what falls over it.</summary>
    private static readonly int[] HavenPedal = [74, 69, 73, 69, 72, 69, 71, 69, 70, 67, 69, 67, 68, 64, 67, 61];

    /// <summary>The bottom's hook, over two bars and in D: the beat, how long, the note.</summary>
    private static readonly (float At, float For, int Note)[] HavenShove =
        [(0f, 0.7f, 62), (0.75f, 0.7f, 64), (1.5f, 0.45f, 65), (2f, 1.9f, 69), (4f, 0.7f, 64), (4.75f, 0.7f, 67), (5.5f, 0.45f, 69), (6f, 1.9f, 73)];

    /// <summary>The way up's hook, in quavers over two bars and in D.</summary>
    private static readonly int[] HavenRun = [62, 64, 65, 69, 64, 65, 67, 70, 69, 71, 73, 76, 73, 76, 79, 81];

    /// <summary>Each one's own riff, as notes in the order they are played.</summary>
    public static IReadOnlyList<int> HavenRiff => HavenPedal;

    /// <inheritdoc cref="HavenRiff"/>
    public static IReadOnlyList<int> HavenLastRiff => [.. HavenShove.Select(note => note.Note)];

    /// <inheritdoc cref="HavenRiff"/>
    public static IReadOnlyList<int> HavenClimbRiff => HavenRun;

    /// <summary>Each one's tune: the riffs in it, and its hook.</summary>
    public static IReadOnlyList<int> HavenMelody => [.. EagletMotif.Select(note => note.Note + HavenDown[0]), .. HavenRiff];

    /// <inheritdoc cref="HavenMelody"/>
    public static IReadOnlyList<int> HavenLastMelody => [.. EagletMotif.Select(note => note.Note + HavenBottom), .. Motif.Select(note => note.Note + HavenBottom), .. HavenLastRiff];

    /// <inheritdoc cref="HavenMelody"/>
    public static IReadOnlyList<int> HavenClimbMelody => [.. EagletMotif.Select(note => note.Note + HavenUp[0]), .. Motif.Select(note => note.Note + HavenUp[0]), .. HavenClimbRiff];

    private static ScoreTake PerformHaven(bool tense, int sampleRate)
    {
        Band band = new(HavenTempo, HavenBeats, sampleRate, seed: 5701);
        const int rounds = HavenBeats / RiffBeats;
        for (int round = 0; round < rounds; round++)
        {
            float start = round * RiffBeats;
            int raise = HavenDown[round / 4], part = round % 4;
            HavenEngine(band, start, raise, tense, fill: part == 3);
            HavenOrgan(band, start, raise, tense ? 0.05f : 0.035f);

            // Twice the riff, once the hook over chugs, and once both together: then down a step.
            if (part != 2)
            {
                foreach ((int note, float at, float held) in EagletMotif)
                {
                    band.Pick(note + raise, start + at, tense ? held : held * 0.6f, tense ? 1f : 0.75f);
                    if (tense && part == 1)
                    {
                        band.Lead(note + raise + 12, start + at, held * 0.95f, 0.85f);
                    }
                }
            }

            if (part >= 2)
            {
                for (int i = 0; i < HavenPedal.Length; i++)
                {
                    band.Lead(HavenPedal[i] + raise, start + i * 0.5f, 0.42f, i % 2 == 0 ? 0.95f : 0.65f);
                }
            }
        }

        return band.Mix(tense
            ? new BandMix { Level = ScoreTenseLevel, RhythmDrive = 13f, EchoBeats = 0.75f, EchoAmount = 0.12f }
            : new BandMix { Level = ScoreCalmLevel, RhythmDrive = 7f, LeadDrive = 4f, EchoBeats = 0.75f, EchoAmount = 0.25f });
    }

    /// <summary>Two bars of what drives the way down: a kick on every beat, a bass that gallops in octaves, and semiquavers under the palm.</summary>
    private static void HavenEngine(Band band, float start, int raise, bool tense, bool fill)
    {
        band.Drums(Drum.Kick, tense ? "X.x.X...X.x.X..xX.x.X...X.x.X.xx" : "X...X...X...X...X...X...X...X...", start, 0.25f, tense ? 1f : 0.75f);
        band.Drums(Drum.Snare, tense && fill ? "....X.......X.......X...x.xxXXXX" : "....X.......X.......X.......X...", start, 0.25f, tense ? 1.05f : 0.55f);
        band.Drums(Drum.Hat, "x.o.x.o.x.o.x.o.x.o.x.o.x.o.x.o.", start, 0.25f, 0.7f);
        band.Drums(Drum.OpenHat, "..x...x...x...x...x...x...x...x.", start, 0.25f, tense ? 1f : 0.6f);
        if (tense)
        {
            band.Crash(start, 0.55f);
        }

        for (float at = 0f; at < RiffBeats; at += 0.5f)
        {
            int root = EagletRoot(at) + raise;
            bool onBeat = at % 1f == 0f;
            band.Bass(onBeat ? root : root + 12, start + at, onBeat ? 0.4f : 0.22f, onBeat ? 1f : 0.8f);
            if (tense)
            {
                if (!onBeat)
                {
                    band.Bass(root + 12, start + at + 0.25f, 0.2f, 0.7f);
                }

                band.Chug(root, start + at, onBeat ? 0.95f : 0.7f);
                band.Chug(root, start + at + 0.25f, 0.5f);
            }
            else if (!onBeat)
            {
                band.Chug(root, start + at, 0.5f);
            }
        }
    }

    /// <summary>Two bars of the organ: a chord stabbed off the beat, minor and then major.</summary>
    private static void HavenOrgan(Band band, float start, int raise, float loud)
    {
        foreach (float at in (float[])[0.5f, 1.75f, 2.5f, 3.5f, 4.5f, 5.75f, 6.5f, 7.25f])
        {
            int root = at < 4f ? 62 : 57;
            foreach (int step in (int[])[0, at < 4f ? 3 : 4, 7])
            {
                band.Organ(root + raise + step, start + at, 0.3f, loud);
            }
        }
    }

    private static ScoreTake PerformHavenLast(bool tense, int sampleRate)
    {
        Band band = new(HavenLastTempo, HavenLastBeats, sampleRate, seed: 5702);
        const int rounds = HavenLastBeats / RiffBeats;
        for (int round = 0; round < rounds; round++)
        {
            float start = round * RiffBeats;
            if (!tense)
            {
                HavenHeld(band, start, round);
                continue;
            }

            // Half time in the third quarter, so that the last comes down on it.
            bool stamps = round / 4 == 2, hook = round % 4 == 2;
            HavenShooting(band, start, stamps, fill: round % 4 == 3);
            foreach ((int note, float at, float held) in EagletMotif)
            {
                band.Pick(note + HavenBottom, start + at, held, 1f);
            }

            if (hook)
            {
                foreach ((float at, float held, int note) in HavenShove)
                {
                    band.Lead(note + HavenBottom + 12, start + at, held, 1f);
                    band.Brass(note + HavenBottom, start + at, held, 0.1f, octaves: true);
                }
            }
            else
            {
                foreach ((int note, float at, float held) in Motif)
                {
                    band.Lead(note + HavenBottom + 12, start + at, held * 0.95f, 1.05f);
                    band.Brass(note + HavenBottom, start + at, held * 0.9f, 0.12f, octaves: true);
                }
            }
        }

        return band.Mix(tense
            ? new BandMix { Level = ScoreTenseLevel, RhythmDrive = 13f, EchoBeats = 0.5f, EchoAmount = 0.12f }
            : new BandMix { Level = ScoreStealthLevel, LeadDrive = 1.6f, Lead = 0.5f, Drums = 0.5f, EchoBeats = 1.5f, EchoAmount = 0.45f });
    }

    /// <summary>Two bars with the guns on you: a heart, one low string, and Sparrow's riff at half its pace.</summary>
    private static void HavenHeld(Band band, float start, int round)
    {
        band.Drums(Drum.Kick, "Xx..Xx..", start, 1f, 0.6f);
        int low = (round / 2 % 4) switch { 0 => 38, 1 => 38, 2 => 34, _ => 33 };
        band.Bass(low + HavenBottom, start, 3.6f, 0.4f);
        band.Bass(low + HavenBottom, start + 4f, 3.6f, 0.4f);
        band.Strings(74 + HavenBottom, start, RiffBeats * 0.98f, 0.03f);
        band.Strings(75 + HavenBottom, start + 4f, RiffBeats * 0.48f, 0.014f);
        if (round % 2 == 0)
        {
            foreach ((int note, float at, float held) in Motif)
            {
                band.Lead(note + HavenBottom, start + at * 2f, held * 1.8f, 0.55f);
            }
        }
    }

    /// <summary>Two bars of the fight at the bottom: feet that never stop, and the hands either at the full or stamping.</summary>
    private static void HavenShooting(Band band, float start, bool stamps, bool fill)
    {
        band.Crash(start, 0.6f);
        band.Drums(Drum.Kick, "X.xxX.xxX.xxX.xxX.xxX.xxX.xxX.xx", start, 0.25f, 0.95f);
        band.Drums(Drum.Snare, fill ? "....X.......X...X...X...XXXXXXXX" : stamps ? "........X...............X......." : "....X.......X..o....X.......X..o", start, 0.25f, stamps ? 1.25f : 1.1f);
        band.Drums(Drum.Hat, stamps ? "X...X...X...X...X...X...X...X..." : "X.x.X.x.X.x.X.x.X.x.X.x.X.x.X.x.", start, 0.25f, 0.85f);
        for (float at = 0f; at < RiffBeats; at += 0.5f)
        {
            int root = EagletRoot(at) + HavenBottom;
            band.Bass(root, start + at, 0.42f, at % 1f == 0f ? 1f : 0.8f);
            if (stamps && at % 2f == 0f)
            {
                band.Chord(root, start + at, 1.4f, 1f);
            }
            else if (!stamps)
            {
                band.Chug(root, start + at, at % 1.5f == 0f ? 1f : 0.7f);
            }
        }
    }

    private static ScoreTake PerformHavenClimb(bool tense, int sampleRate)
    {
        Band band = new(HavenClimbTempo, HavenClimbBeats, sampleRate, seed: 5703);
        const int rounds = HavenClimbBeats / RiffBeats, step = rounds / 4;
        for (int round = 0; round < rounds; round++)
        {
            float start = round * RiffBeats;
            int raise = HavenUp[round / step], part = round % step;
            if (tense)
            {
                HavenFlatOut(band, start, raise, fill: part == step - 1);
            }
            else
            {
                HavenAloft(band, start, raise);
            }

            // The run ends every step, and lifts it on to the next.
            bool run = part == step - 1;
            if (run)
            {
                for (int i = 0; i < HavenRun.Length; i++)
                {
                    band.Lead(HavenRun[i] + raise, start + i * 0.5f, 0.45f, tense ? 1f : 0.5f);
                    if (tense)
                    {
                        band.Pick(HavenRun[i] + raise - 12, start + i * 0.5f, 0.45f, 0.9f);
                    }
                }

                continue;
            }

            foreach ((int note, float at, float held) in EagletMotif)
            {
                band.Pick(note + raise, start + at, held, tense ? 1.05f : 0.45f);
            }

            foreach ((int note, float at, float held) in Motif)
            {
                band.Lead(note + raise + 12, start + at, held * 0.96f, tense ? 1.05f : 0.6f);
                if (tense)
                {
                    band.Brass(note + raise, start + at, held * 0.92f, 0.13f, octaves: true);
                }
                else
                {
                    band.Chime(note + raise + 12, start + at, held, 0.08f);
                }
            }
        }

        return band.Mix(tense
            ? new BandMix { Level = ScoreTenseLevel * ScoreFinaleBoost, Drums = 0.68f, RhythmDrive = 14f, EchoBeats = 0.5f, EchoAmount = 0.1f }
            : new BandMix { Level = ScoreCalmLevel * ScoreFinaleBoost, RhythmDrive = 4f, LeadDrive = 3f, EchoBeats = 1f, EchoAmount = 0.35f });
    }

    /// <summary>Two bars of the way up: everything there is.</summary>
    private static void HavenFlatOut(Band band, float start, int raise, bool fill)
    {
        band.Crash(start, 0.7f);
        band.Crash(start + 4f, 0.45f);
        band.Drums(Drum.Kick, "XxxxXxxxXxxxXxxxXxxxXxxxXxxxXxxx", start, 0.25f, 0.8f);
        band.Drums(Drum.Snare, fill ? "X...X...X...X...X.X.X.X.XXXXXXXX" : "....X..x....X.x.....X..x....X.xx", start, 0.25f, 1.15f);
        band.Drums(Drum.OpenHat, "X...X...X...X...X...X...X...X...", start, 0.25f, 1f);
        for (float at = 0f; at < RiffBeats; at += 0.25f)
        {
            int root = EagletRoot(at) + raise;
            band.Chug(root, start + at, at % 1f == 0f ? 1f : at % 0.5f == 0f ? 0.75f : 0.55f);
            if (at % 0.5f == 0f)
            {
                band.Bass(root, start + at, 0.42f, at % 1f == 0f ? 1f : 0.85f);
            }
        }

        // The siren: up over a bar and a half, and dropped.
        band.Colour(new SynthVoice
        {
            Wave = Waveform.Saw, Frequency = Hertz(69 + raise), Glide = 0.5f, GlideSeconds = band.At(5f), Volume = 0.045f, Delay = band.At(start), Attack = 0.05f, Decay = 0.1f, Sustain = 0.9f, Hold = band.At(5f),
            Release = 0.3f, Lowpass = 2200f, Highpass = 200f,
        });
    }

    /// <summary>Two bars in the air: a beat that is still going, and a great deal of room over it.</summary>
    private static void HavenAloft(Band band, float start, int raise)
    {
        band.Drums(Drum.Kick, "X...X...X...X...", start, 0.5f, 0.6f);
        band.Drums(Drum.Rim, "..x...x...x...x.", start, 0.5f, 0.45f);
        band.Drums(Drum.Hat, "x.x.x.x.x.x.x.x.", start, 0.5f, 0.5f);
        for (int bar = 0; bar < 2; bar++)
        {
            int root = EagletRoot(bar * 4f) + raise;
            band.Bass(root, start + bar * 4f, 1.8f, 0.7f);
            band.Bass(root, start + bar * 4f + 2f, 1.8f, 0.6f);
            foreach (int step in (int[])[24, 24 + (bar == 0 ? 3 : 4), 31, 36])
            {
                band.Strings(root + step, start + bar * 4f, 3.9f, 0.05f);
            }
        }
    }
}
