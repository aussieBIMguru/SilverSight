using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// PRISON's own theme, written again for the band (Gavin, 25 Dec 2026: the later themes were thin and
// quiet; "driving beat and riffs, elec/heavy guitar"). STORY.md asks for "just the beat, no melody", and
// calm it still is that.
//   Riff:  a machine: three semiquaver chugs and a chord, twice, then the chord a semitone up (G flat over
//          F) held, and a tail that falls A flat, G flat. The answering bar ends on E flat and G flat
//          chords. Nineteen strokes in two bars.
//   Key:   F, with the flat second leaning on it the whole time.
//   Pace:  152 at half time: the snare falls once a bar, on the three, so it stamps at 76.
//   Lead:  hunted, a klaxon rising over every other bar and the lead guitar; calm, none: a pipe is knocked.
// How it differs from its neighbours: JUNGLE before it is toms on a three-three-two at 138; WORKSHOP
// after it is clockwork in seven. This is the only theme at half time and the only one in F. It is a
// mission played by stealth until you have your gear: calm, it is a piston's kick, a relay ticking, a low
// bass and the game's motif knocked on a pipe as a rhythm with no notes. Hunted, it is the band.
// Hunted, the guitar plays the motif outright, moved to F. Ours; it quotes nobody's music.
public static partial class Music
{
    /// <summary>PRISON's theme while you are a prisoner going about unseen, and once they are after you.</summary>
    public const string PrisonCalm = "music_prison_calm";

    /// <inheritdoc cref="PrisonCalm"/>
    public const string PrisonTense = "music_prison_tense";

    /// <summary>Beats a minute of PRISON's theme, and how many beats it is: twenty bars.</summary>
    public const float PrisonTempo = 152f;

    /// <inheritdoc cref="PrisonTempo"/>
    public const int PrisonBeats = 80;

    /// <summary>The F the riff is hammered on.</summary>
    private const int PrisonRoot = 41;

    private static readonly Stroke[] PrisonFirst =
    [
        new(0f, 0, 0.2f, 'm'), new(0.25f, 0, 0.2f, 'm'), new(0.5f, 0, 0.2f, 'm'), new(0.75f, 0, 0.6f, 'c'), new(1.5f, 0, 0.2f, 'm'), new(1.75f, 0, 0.2f, 'm'),
        new(2f, 1, 0.95f, 'c'), new(3f, 0, 0.2f, 'm'), new(3.25f, 0, 0.2f, 'm'), new(3.5f, 3, 0.25f, 'n'), new(3.75f, 1, 0.25f, 'n'),
    ];

    private static readonly Stroke[] PrisonSecond =
    [
        new(0f, 0, 0.2f, 'm'), new(0.25f, 0, 0.2f, 'm'), new(0.5f, 0, 0.2f, 'm'), new(0.75f, 0, 0.6f, 'c'), new(1.5f, 0, 0.2f, 'm'), new(1.75f, 0, 0.2f, 'm'),
        new(2f, -2, 0.95f, 'c'), new(3f, 1, 0.95f, 'c'),
    ];

    /// <summary>PRISON's riff, as semitones above F in the order they are struck.</summary>
    public static IReadOnlyList<int> PrisonRiff => [.. PrisonFirst.Concat(PrisonSecond).Select(stroke => stroke.Step)];

    // The guitar's part, hunted: the bar, the beat, how long, the note. The motif in F over bars 4 to 7 and from 16.
    private static readonly (int Bar, float At, float For, int Note)[] PrisonTune =
    [
        (4, 0f, 3f, 77), (4, 3f, 1f, 80), (5, 0f, 4f, 84), (6, 0f, 3f, 82), (6, 3f, 1f, 79), (7, 0f, 4f, 76),
        (12, 0f, 1f, 84), (12, 1f, 1f, 82), (12, 2f, 1f, 80), (12, 3f, 1f, 77), (13, 0f, 2f, 78), (13, 2f, 2f, 77),
        (14, 0f, 0.5f, 84), (14, 0.5f, 0.5f, 85), (14, 1f, 1f, 84), (14, 2f, 2f, 80), (15, 0f, 1f, 78), (15, 1f, 3f, 77),
        (16, 0f, 3f, 77), (16, 3f, 1f, 80), (17, 0f, 4f, 84), (18, 0f, 3f, 82), (18, 3f, 1f, 79), (19, 0f, 4f, 76),
    ];

    /// <summary>PRISON's tune, as notes in the order they are played.</summary>
    public static IReadOnlyList<int> PrisonMelody => [.. PrisonTune.Select(note => note.Note)];

    /// <inheritdoc cref="PrisonCalm"/>
    public static short[] RenderPrisonCalm(int sampleRate = Synth.DefaultSampleRate) => PerformPrison(tense: false, sampleRate).Loop;

    /// <inheritdoc cref="PrisonCalm"/>
    public static short[] RenderPrisonTense(int sampleRate = Synth.DefaultSampleRate) => PerformPrison(tense: true, sampleRate).Loop;

    private static ScoreTake PerformPrison(bool tense, int sampleRate)
    {
        Band band = new(PrisonTempo, PrisonBeats, sampleRate, seed: 5150);
        for (int bar = 0; bar < 20; bar++)
        {
            float start = bar * 4f;
            bool odd = bar % 2 == 1;
            Stroke[] riff = odd ? PrisonSecond : PrisonFirst;

            if (tense)
            {
                // Half time: the snare once a bar, on the three, and the kick stamping round it.
                band.Drums(Drum.Kick, odd ? "X..x..x.....x.x." : "X..x..x.....x...", start, 0.25f);
                band.Drums(Drum.Snare, odd ? "....o...X.....oo" : "....o...X.......", start, 0.25f);
                band.Drums(Drum.Hat, "x.x.x.x.x.x.x.x.", start, 0.25f);
                band.Metal(start + 1f, 0.1f);
                band.Metal(start + 3f, 0.1f, 1420f);
                if (bar % 4 == 0)
                {
                    band.Crash(start);
                }

                band.Riff(riff, start, PrisonRoot);
                foreach (Stroke stroke in riff)
                {
                    band.Bass(PrisonRoot + stroke.Step, start + stroke.At, MathF.Min(stroke.For, 0.5f));
                }

                // The klaxon: two saws climbing across every other bar.
                if (odd && bar is (>= 8 and < 12) or >= 16)
                {
                    foreach (float apart in (float[])[1f, 1.012f])
                    {
                        band.Colour(new SynthVoice
                        {
                            Wave = Waveform.Saw, Frequency = Hertz(65) * apart, Sweep = 1.5f, Volume = 0.07f, Delay = band.At(start), Attack = 0.05f, Decay = 0.1f, Sustain = 0.9f,
                            Hold = 3.4f * band.Beat, Release = 0.1f, Lowpass = 2400f,
                        });
                    }
                }
            }
            else
            {
                // Just the beat: a piston on the one and before the four, a pipe knocked on the three, a relay ticking.
                band.Kick(start, 0.8f);
                band.Kick(start + 2.5f, 0.55f);
                band.Rim(start + 2f, 0.9f);
                for (int half = 0; half < 8; half++)
                {
                    band.Tick(start + half * 0.5f, half % 2 == 0 ? 0.05f : 0.03f);
                }

                // The bass keeps the riff's shape, low and plain, and the guitar its first three strokes under the palm.
                foreach (Stroke stroke in riff)
                {
                    if (stroke.How != 'm')
                    {
                        band.Bass(PrisonRoot + stroke.Step, start + stroke.At, MathF.Min(stroke.For, 0.8f), 0.9f);
                    }
                }

                for (int i = 0; i < 3; i++)
                {
                    band.Chug(PrisonRoot, start + i * 0.25f, 0.8f);
                }

                // Every fourth bar, a door a long way off.
                if (bar % 4 == 3)
                {
                    band.Tom(start + 3.5f, 70f, 0.6f);
                }
            }

            // The hum of the place: one low F and the fifth over it.
            band.Strings(PrisonRoot + 12, start, 3.8f, tense ? 0.05f : 0.09f);
            band.Strings(PrisonRoot + 19, start, 3.8f, tense ? 0.03f : 0.06f);
        }

        if (tense)
        {
            band.LeadTune(PrisonTune, 4f);
        }
        else
        {
            // The motif with no notes: knocked on a pipe, high as the tune rises and low as it falls, twice over.
            foreach (int from in (int[])[4, 16])
            {
                foreach ((int note, float at, float _) in Motif)
                {
                    band.Metal(from * 4f + at * 2f, 0.12f, note >= 65 ? 1500f : 1050f);
                    band.Rim(from * 4f + at * 2f, 0.5f);
                }
            }
        }

        return band.Mix(tense ? new BandMix { Level = ScoreTenseLevel, RhythmDrive = 13f } : new BandMix { Level = ScoreStealthLevel, RhythmDrive = 3f, Drums = 0.55f });
    }
}
