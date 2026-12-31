using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// RAID's theme (R43; ACT2_STORY §7): a building that is a machine. Written for the band.
//   Hook:  a five-note cell on a pulsing synth, in sixteenths. Five against four, so it never sits on the same
//          beat twice in a bar, and comes round only every five beats: a relay clicking over.
//   Riff:  Eaglet's, moved down to B, with the palm on the strings.
//   Key:   B minor. The middle climbs a step a bar, as the lift does: B, C sharp, D, E.
//   Pace:  126, thirty-two bars, a kick on every beat. SIEGE and STREETS break their beat; this never does.
//   Lead:  calm, nobody: the riff is only ever chugged, and the pulse opens and shuts. Tense, the lead guitar
//          has the riff at the full, over open chords and struck metal, and brass climbs the middle.
// Ours; it quotes nobody's music. Not heard yet.
public static partial class Music
{
    /// <summary>RAID's theme while nobody is on to you; and when they are, in the lift, and from the vault to the roof.</summary>
    public const string RaidCalm = "music_raid_calm";

    /// <inheritdoc cref="RaidCalm"/>
    public const string RaidTense = "music_raid_tense";

    /// <summary>Beats a minute, and beats in the loop: thirty-two bars of four.</summary>
    public const float RaidTempo = 126f;

    /// <inheritdoc cref="RaidTempo"/>
    public const int RaidBeats = 128;

    /// <summary>How far Eaglet's riff is moved, from D down to B, in semitones.</summary>
    private const int RaidRaise = -3;

    /// <summary>The five notes of the pulse, a sixteenth each.</summary>
    private static readonly int[] RaidCell = [47, 59, 54, 57, 50];

    /// <summary>The roots under the riff's two bars, and under the middle's four, which go up like floors.</summary>
    private static readonly int[] RaidRoots = [47, 42], RaidFloors = [47, 49, 50, 52];

    /// <summary>The middle's tune, over two bars to each note but the last: the beat of eight bars, how long, the note.</summary>
    private static readonly (float At, float For, int Note)[] RaidTune =
    [
        (0f, 3f, 66), (3f, 1f, 71), (4f, 3f, 68), (7f, 1f, 73), (8f, 3f, 69), (11f, 1f, 74), (12f, 2f, 71), (14f, 2f, 76),
        (16f, 3f, 74), (19f, 1f, 71), (20f, 3f, 73), (23f, 1f, 68), (24f, 4f, 74), (28f, 2f, 71), (30f, 2f, 70),
    ];

    /// <summary>RAID's riff, as notes in the order they are struck: the pulse, once round the bar.</summary>
    public static IReadOnlyList<int> RaidRiff => [.. Enumerable.Range(0, 16).Select(i => RaidCell[i % RaidCell.Length])];

    /// <summary>RAID's tune, as notes in the order they are played: Eaglet's riff in B, and the middle.</summary>
    public static IReadOnlyList<int> RaidMelody => [.. EagletMotif.Select(note => note.Note + RaidRaise), .. RaidTune.Select(note => note.Note)];

    private static ScoreTake PerformRaid(bool tense, int sampleRate)
    {
        Band band = new(RaidTempo, RaidBeats, sampleRate, seed: 4301);
        const int rounds = RaidBeats / RiffBeats;
        for (int round = 0; round < rounds; round++)
        {
            // Four rounds each: the pulse with half the riff; all of it; the middle, climbing; all of it again.
            int part = round / 4;
            float start = round * RiffBeats;
            bool middle = part == 2;
            RaidKit(band, start, tense, fill: round % 4 == 3);
            for (int bar = 0; bar < 2; bar++)
            {
                int root = middle ? RaidFloors[(round * 2 + bar) % 4] : RaidRoots[bar];
                RaidBar(band, start + bar * 4f, root, tense, chugs: middle || (part == 0 && round % 2 == 0));
            }

            if (!middle && (part != 0 || round % 2 == 1))
            {
                PlayRaidRiff(band, start, tense);
            }
        }

        foreach ((float at, float held, int note) in RaidTune)
        {
            float when = 2 * 4 * RiffBeats + at;
            if (tense)
            {
                band.Lead(note, when, held * 0.96f);
                band.Brass(note - 12, when, held, 0.08f, octaves: true);
            }
            else
            {
                band.Strings(note, when, held, 0.09f);
                band.Pick(note - 12, when, held, 0.6f);
            }
        }

        RaidPulse(band, tense);
        return band.Mix(tense
            ? new BandMix { RhythmDrive = 9f, EchoBeats = 0.75f, EchoAmount = 0.22f }
            : new BandMix { Level = ScoreCalmLevel, RhythmDrive = 4f });
    }

    /// <summary>The pulse, from one end of the loop to the other. Its speaker opens over eight bars and shuts over the next eight.</summary>
    private static void RaidPulse(Band band, bool tense)
    {
        for (int i = 0; i < RaidBeats * 4; i++)
        {
            float at = i * 0.25f, swing = 0.5f - 0.5f * MathF.Cos(MathF.Tau * at / 64f);
            band.Colour(new SynthVoice
            {
                Wave = Waveform.Saw, Frequency = Hertz(RaidCell[i % RaidCell.Length]), Volume = (tense ? 0.13f : 0.17f) * (i % 4 == 0 ? 1.25f : 1f), Delay = band.At(at),
                Attack = 0.003f, Decay = 0.075f, Sustain = 0.12f, Hold = 0.01f, Release = 0.03f, Lowpass = 500f + swing * (tense ? 2600f : 1500f), Highpass = 60f, Drive = 1.6f,
            });
        }
    }

    /// <summary>One bar of the bass and the guitar under it: calm, a held low note on each beat and the odd chug; tense, quavers with the octave, and open chords pushed ahead of the bar.</summary>
    private static void RaidBar(Band band, float at, int root, bool tense, bool chugs)
    {
        for (float beat = 0f; beat < 4f; beat += tense ? 0.5f : 1f)
        {
            band.Bass(root - 12 + (tense && beat % 1f != 0f ? 12 : 0), at + beat, tense ? 0.42f : 0.7f, beat % 1f == 0f ? 1f : 0.75f);
        }

        if (tense)
        {
            band.Chord(root, at, 1.4f);
            band.Chord(root, at + 1.5f, 1.4f, 0.9f);
            band.Chord(root, at + 3.5f, 0.5f, 0.9f);
        }

        if (chugs)
        {
            foreach (float beat in tense ? (float[])[0.75f, 1f, 2.25f, 2.75f, 3f] : [0f, 0.75f, 1.5f, 3f])
            {
                band.Chug(root, at + beat, tense ? 0.7f : 0.85f);
            }
        }
    }

    /// <summary>Eaglet's riff: with the palm down; and, tense, on the lead an octave up as well.</summary>
    private static void PlayRaidRiff(Band band, float start, bool tense)
    {
        foreach ((int note, float at, float held) in EagletMotif)
        {
            int moved = note + RaidRaise;
            band.Chug(moved, start + at, tense ? 0.8f : 1f);
            if (tense)
            {
                band.Lead(moved + 12, start + at, held * 0.96f);
            }
        }
    }

    /// <summary>The kit, two bars of it: a kick on every beat whatever happens. Calm, a rim and ticks; tense, the snare, open cymbals between, and a press being struck.</summary>
    private static void RaidKit(Band band, float start, bool tense, bool fill)
    {
        for (float bar = 0f; bar < RiffBeats; bar += 4f)
        {
            band.Drums(Drum.Kick, tense ? "X...X...X...X..x" : "X...X...X...X...", start + bar, 0.25f, tense ? 1f : 0.85f);
            if (tense)
            {
                band.Drums(Drum.Snare, "....X.......X..o", start + bar, 0.25f);
                band.Drums(Drum.OpenHat, "..x...x...x...x.", start + bar, 0.25f, 0.9f);
                band.Drums(Drum.Hat, "x..xx..xx..xx..x", start + bar, 0.25f, 0.7f);
                band.Metal(start + bar + 1.75f, 0.09f, 940f);
                band.Metal(start + bar + 3.25f, 0.07f, 1270f);
            }
            else
            {
                band.Drums(Drum.Rim, "....x.......x...", start + bar, 0.25f, 0.7f);
                band.Tick(start + bar + 0.5f, 0.05f);
                band.Tick(start + bar + 2.5f, 0.05f, 1700f);
                band.Metal(start + bar + 3.5f, 0.05f, 720f);
            }
        }

        if (tense && fill)
        {
            foreach ((float at, float hertz) in ((float, float)[])[(6f, 160f), (6.5f, 140f), (6.75f, 120f), (7f, 105f), (7.5f, 90f)])
            {
                band.Tom(start + at, hertz);
            }
        }

        if (tense)
        {
            band.Crash(start, 0.5f);
        }
    }
}
