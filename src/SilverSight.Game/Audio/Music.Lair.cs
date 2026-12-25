using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// LAIR's own theme, written again for the band (Gavin, 25 Dec 2026: the later themes were thin and
// quiet; "driving beat and riffs, elec/heavy guitar"; the last two missions the biggest). It had been a
// music box over a piston and a drone, and all but silent.
//   Riff:  a stamp in seven. A chord on the low C sharp, three chugs, the chord again, and the flat
//          third and fourth picked on the way to the bar's last three beats, which are a chord on A
//          galloped and a chord on G sharp. The answering bar turns its tail down (E, D sharp) and ends
//          on B and on the D a semitone over home. Twenty-four strokes in two bars.
//   Key:   C sharp minor.
//   Pace:  seven crotchets to the bar, counted four and three, at 104: the slowest and the heaviest, the
//          kick doubled in semiquavers under the chugs.
//   Lead:  a music box (STORY: Corvane is "too perfect, like a music box") which plays the motif exactly
//          as written and exactly as loud whatever happens under it, and the lead guitar round it. Brass
//          in octaves hold the roots once they are after you.
// How it differs from its neighbours: CAVES before it rolls in six on F sharp; COUNTDOWN after it is
// the fastest thing in the game, in four. This is the only theme in seven crotchets, the only one in
// C sharp minor, and the only one whose tune is a music box. With COUNTDOWN it is made the loudest.
// The game's motif, a semitone down, is the box's whole part: stated in the first bar, and in the
// second answered upside down. Ours; it quotes nobody's music.
public static partial class Music
{
    /// <summary>LAIR's theme while the place runs itself, and when it turns on you.</summary>
    public const string LairCalm = "music_lair_calm";

    /// <inheritdoc cref="LairCalm"/>
    public const string LairTense = "music_lair_tense";

    /// <summary>Beats a minute of LAIR's theme, and how many beats it is: twelve bars of seven.</summary>
    public const float LairTempo = 104f;

    /// <inheritdoc cref="LairTempo"/>
    public const int LairBeats = 84;

    /// <summary>The low C sharp the riff stamps on.</summary>
    private const int LairRoot = 37;

    private static readonly Stroke[] LairFirst =
    [
        new(0f, 0, 0.95f, 'c'), new(1f, 0, 0.2f, 'm'), new(1.25f, 0, 0.2f, 'm'), new(1.5f, 0, 0.3f, 'm'), new(2f, 0, 0.7f, 'c'), new(2.75f, 0, 0.2f, 'm'),
        new(3f, 3, 0.5f, 'n'), new(3.5f, 5, 0.5f, 'n'),
        new(4f, 8, 0.95f, 'c'), new(5f, 8, 0.2f, 'm'), new(5.25f, 8, 0.2f, 'm'), new(5.5f, 8, 0.3f, 'm'), new(6f, 7, 0.95f, 'c'),
    ];

    private static readonly Stroke[] LairSecond =
    [
        new(0f, 0, 0.95f, 'c'), new(1f, 0, 0.2f, 'm'), new(1.25f, 0, 0.2f, 'm'), new(1.5f, 0, 0.3f, 'm'), new(2f, 0, 0.7f, 'c'), new(2.75f, 0, 0.2f, 'm'),
        new(3f, 3, 0.5f, 'n'), new(3.5f, 2, 0.5f, 'n'),
        new(4f, -2, 1.4f, 'c'), new(5.5f, -2, 0.3f, 'm'), new(6f, 1, 0.95f, 'c'),
    ];

    /// <summary>LAIR's riff, as semitones above C sharp in the order they are struck.</summary>
    public static IReadOnlyList<int> LairRiff => [.. LairFirst.Concat(LairSecond).Select(stroke => stroke.Step)];

    // The music box's two bars: the motif a semitone down, its second half fitted into the bar's last three
    // beats, and then the same shape upside down. The beat, how long, the note.
    private static readonly (float At, float For, int Note)[] LairBox =
    [
        (0f, 1.5f, 61), (1.5f, 0.5f, 64), (2f, 2f, 68), (4f, 1.5f, 66), (5.5f, 0.5f, 63), (6f, 1f, 60),
        (7f, 1.5f, 73), (8.5f, 0.5f, 69), (9f, 2f, 66), (11f, 1.5f, 71), (12.5f, 0.5f, 74), (13f, 1f, 78),
    ];

    // The guitar's part round it: the bar, the beat, how long, the note.
    private static readonly (int Bar, float At, float For, int Note)[] LairTune =
    [
        (2, 0f, 2f, 80), (2, 2f, 1f, 76), (2, 3f, 1f, 78), (2, 4f, 2f, 81), (2, 6f, 1f, 80),
        (3, 0f, 3f, 85), (3, 3f, 0.5f, 83), (3, 3.5f, 0.5f, 80), (3, 4f, 2f, 78), (3, 6f, 1f, 81),
        (6, 0f, 0.5f, 85), (6, 0.5f, 0.5f, 83), (6, 1f, 0.5f, 80), (6, 1.5f, 0.5f, 78), (6, 2f, 1f, 76), (6, 3f, 1f, 73), (6, 4f, 1f, 76), (6, 5f, 1f, 81), (6, 6f, 1f, 84),
        (7, 0f, 2f, 85), (7, 2f, 2f, 88), (7, 4f, 2f, 90), (7, 6f, 1f, 86),
        (8, 0f, 1.5f, 80), (8, 1.5f, 0.5f, 78), (8, 2f, 2f, 76), (8, 4f, 1.5f, 81), (8, 5.5f, 0.5f, 80), (8, 6f, 1f, 84),
        (9, 0f, 1f, 73), (9, 1f, 1f, 76), (9, 2f, 1f, 80), (9, 3f, 1f, 85), (9, 4f, 2f, 83), (9, 6f, 1f, 86),
    ];

    /// <summary>LAIR's tune, as notes in the order they are played: the box's, then the guitar's.</summary>
    public static IReadOnlyList<int> LairMelody => [.. LairBox.Select(note => note.Note), .. LairTune.Select(note => note.Note)];

    /// <inheritdoc cref="LairCalm"/>
    public static short[] RenderLairCalm(int sampleRate = Synth.DefaultSampleRate) => PerformLair(tense: false, sampleRate).Loop;

    /// <inheritdoc cref="LairCalm"/>
    public static short[] RenderLairTense(int sampleRate = Synth.DefaultSampleRate) => PerformLair(tense: true, sampleRate).Loop;

    private static ScoreTake PerformLair(bool tense, int sampleRate)
    {
        Band band = new(LairTempo, LairBeats, sampleRate, seed: 9001);
        for (int bar = 0; bar < 12; bar++)
        {
            float start = bar * 7f;
            bool odd = bar % 2 == 1;
            Stroke[] riff = odd ? LairSecond : LairFirst;

            if (tense)
            {
                // The stamp: kick on the one and the five with the snare between, and the kick doubled under every chug.
                band.Drums(Drum.Kick, odd ? "X...xxx.....x.x.X.....x....." : "X...xxx.....x.x.X...xxx.....", start, 0.25f);
                band.Drums(Drum.Snare, odd ? "........X...............X.oo" : "........X...............X...", start, 0.25f);
                band.Drums(Drum.Hat, "x.x.x.x.x.x.x.x.x.x.x.x.x.x.", start, 0.25f);
                band.Hat(start + 3.5f, 0.9f, open: true);
                band.Crash(start, odd ? 0.6f : 1f);
                band.Metal(start + 4f, 0.09f, 980f);
                band.Metal(start + 6f, 0.09f, 1240f);
                if (odd)
                {
                    band.Tom(start + 5f, 110f);
                    band.Tom(start + 5.25f, 84f);
                }

                band.Riff(riff, start, LairRoot, bassUnder: true);

                // Brass in octaves on the roots: the home note for four beats, then the bar's two last chords.
                band.Brass(LairRoot + 24, start, 3.8f, 0.13f, octaves: true);
                band.Brass(LairRoot + 24 + (odd ? -2 : 8), start + 4f, 1.9f, 0.13f, octaves: true);
                band.Brass(LairRoot + 24 + (odd ? 1 : 7), start + 6f, 0.95f, 0.13f, octaves: true);
            }
            else
            {
                // The machine: a piston on the one and the five, a quieter stroke between, steam after each.
                band.Kick(start);
                band.Kick(start + 4f);
                band.Snare(start + 2f, 0.55f);
                band.Snare(start + 6f, 0.55f);
                band.Drums(Drum.Hat, "x.x.x.x.x.x.x.", start, 0.5f, 0.6f);
                band.Hat(start + 0.5f, 0.8f, open: true);
                band.Hat(start + 4.5f, 0.8f, open: true);

                // The riff with the palm on the strings, and the bass under it.
                foreach (Stroke stroke in riff)
                {
                    band.Chug(LairRoot + stroke.Step, start + stroke.At, stroke.How == 'm' ? 0.8f : 1f);
                    band.Bass(LairRoot + stroke.Step, start + stroke.At, MathF.Min(stroke.For, 0.9f), stroke.How == 'm' ? 0.7f : 1f);
                }
            }

            // The motor heard through rock: two notes a fifth apart, a hair out with themselves.
            band.Strings(LairRoot + 12, start, 6.8f, tense ? 0.06f : 0.1f);
            band.Colour(Pad(LairRoot + 19, band.At(start), 6.8f * band.Beat, tense ? 0.05f : 0.08f) with { Frequency = Hertz(LairRoot + 19) * 1.004f });
        }

        // The box: every two bars, every note exactly as loud as the last, calm or not.
        for (int pair = 0; pair < 6; pair++)
        {
            foreach ((float at, float held, int note) in LairBox)
            {
                band.Chime(note + 24, pair * 14f + at, held, 0.2f);
                if (tense && pair is 2 or 5)
                {
                    // Twice the guitar joins it.
                    band.Lead(note + 12, pair * 14f + at, held * 0.96f);
                }
            }
        }

        if (tense)
        {
            band.LeadTune(LairTune, 7f);
            band.LeadTune(LairTune, 7f, 0.5f, raise: -12);
        }
        else
        {
            // Calm, a muted horn has the guitar's first phrase and its last.
            foreach ((int bar, float at, float held, int note) in LairTune.Where(note => note.Bar is 2 or 3 or 8 or 9))
            {
                band.Brass(note - 12, bar * 7f + at, held, 0.2f);
            }
        }

        float most = ScoreFinaleBoost;
        return band.Mix(tense
            ? new BandMix { Level = ScoreTenseLevel * most, RhythmDrive = 13f }
            : new BandMix { Level = ScoreCalmLevel * most, RhythmDrive = RhythmDriveCalm, Rhythm = 0.4f });
    }
}
