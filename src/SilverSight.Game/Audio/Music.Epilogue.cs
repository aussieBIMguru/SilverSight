using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// The music of Act Two's ending (R59; ACT2_STORY §5). The news has a signature of its own, as a programme has, and then, under the
// councillor, the four notes of the long table: whoever knows them knows him. The workshop has a small dry tune that stops when Pemberton is
// about to speak. Hask has the dossier's, as before. The handshake has Sparrow's tune with Eaglet's under it, both slowed down, and lets them
// come home. And the table has its four notes again, which this time go up. Rendered and measured; not heard by anyone.
public static partial class Music
{
    /// <summary>Act Two's ending, a piece for each scene but Hask's: each is played once.</summary>
    public const string EndingNews = "music_ending_news", EndingWorkshop = "music_ending_workshop", EndingHandshake = "music_ending_handshake", EndingTable = "music_ending_table";

    /// <summary>The names of Act Two's own pieces.</summary>
    public static IReadOnlyList<string> EpiloguePieces { get; } = [EndingNews, EndingWorkshop, EndingHandshake, EndingTable];

    /// <summary>How loud each is made: the news and the workshop are talked over throughout. First guesses, unheard.</summary>
    public const float EndingNewsLevel = 1500f, EndingWorkshopLevel = 1300f, EndingHandshakeLevel = ScoreStealthLevel;

    /// <summary>When the news goes over to the hall, in seconds: the signature is over by then, and the four notes begin.</summary>
    private const float NewsOverAt = SilverSight.Sim.Levels.Ending.FilmFrom;

    /// <summary>The news: a pulse like a teleprinter's under a short rising call, then a held low fifth, and the four notes under a man's voice, closer together each time.</summary>
    public static short[] RenderEndingNews(int sampleRate = Synth.DefaultSampleRate)
    {
        List<SynthVoice> voices = [];

        // The signature: up a fourth, up a third, and over; said once, with a bass under it.
        (int Note, float At, float For)[] call = [(67, 1.1f, 0.22f), (67, 1.35f, 0.12f), (67, 1.5f, 0.22f), (72, 1.75f, 0.5f), (76, 2.3f, 0.3f), (74, 2.65f, 0.3f), (79, 3f, 1.3f)];
        foreach ((int note, float at, float length) in call)
        {
            voices.Add(Horn(note, at, length, 0.34f));
            voices.Add(Horn(note - 12, at, length, 0.2f));
        }

        foreach ((int note, float at) in ((int, float)[])[(36, 1.1f), (41, 1.75f), (43, 3f)])
        {
            voices.Add(Pad(note, at, 1.1f, 0.24f, release: 0.7f));
        }

        // The pulse goes on under the reader, quieter: two notes a fifth apart, four to the second.
        for (int i = 0; i < 52; i++)
        {
            voices.Add(Dry(i % 4 == 0 ? 79 : 72, 1.1f + i * 0.25f, i < 12 ? 0.12f : 0.055f));
        }

        // The hall.
        voices.Add(Pad(34, NewsOverAt, 31f, 0.17f, release: 0.6f));
        voices.Add(Pad(41, NewsOverAt, 31f, 0.12f, release: 0.6f));
        float[] statements = [NewsOverAt + 1f, NewsOverAt + 9f, NewsOverAt + 16.4f];
        foreach (float from in statements)
        {
            for (int i = 0; i < MeridianNotes.Count; i++)
            {
                voices.AddRange(Piano(MeridianNotes[i] - 12, from + i * MeridianNoteSeconds, 2.2f, 0.42f));
            }
        }

        // He has stopped talking: the notes again, high, and one that swells until it is cut off.
        for (int i = 0; i < MeridianNotes.Count; i++)
        {
            voices.AddRange(Piano(MeridianNotes[i], NewsOverAt + 24f + i * 0.9f, 2f, 0.4f));
        }

        voices.Add(Pad(46, NewsOverAt + 24f, 7f, 0.14f, release: 0.5f));
        voices.Add(Pad(53, NewsOverAt + 26f, 5f, 0.12f, release: 0.5f));
        return MasterPiece(Synth.Render(new SfxPreset(EndingNews, voices) { Volume = 0.6f, TailSeconds = 0.8f, TailAmount = 0.25f }, sampleRate), EndingNewsLevel);
    }

    /// <summary>The workshop: a careful little tune on something plucked, eight bars and a stop; and, after the three words, one warm chord.</summary>
    public static short[] RenderEndingWorkshop(int sampleRate = Synth.DefaultSampleRate)
    {
        const float beat = 0.5f, from = 0.5f;
        List<SynthVoice> voices = [];
        int[] tune = [67, 0, 71, 0, 74, 72, 71, 0, 69, 0, 72, 0, 71, 69, 67, 0, 67, 0, 71, 0, 74, 76, 74, 0, 72, 71, 69, 0, 67, 0, 0, 0], bass = [43, 50, 43, 50, 45, 50, 43, 50];
        for (int i = 0; i < tune.Length; i++)
        {
            if (tune[i] > 0)
            {
                voices.Add(Dry(tune[i], from + i * beat, 0.3f));
            }
        }

        for (int i = 0; i < 16; i++)
        {
            voices.Add(Dry(bass[i / 2] + (i % 2 == 0 ? 0 : 7), from + i * 2 * beat, 0.26f));
        }

        // The words come at about twenty seconds, into nothing at all.
        const float answered = 24f;
        foreach (int note in (int[])[43, 55, 59, 62, 67])
        {
            voices.Add(Pad(note, answered, 2f, 0.13f, release: 1.4f));
        }

        voices.Add(Bell(79, answered + 0.6f, 2f, 0.14f));
        return MasterPiece(Synth.Render(new SfxPreset(EndingWorkshop, voices) { Volume = 0.6f, TailSeconds = 0.5f, TailAmount = 0.2f }, sampleRate), EndingWorkshopLevel);
    }

    /// <summary>The handshake: Sparrow's tune on a horn over held strings, with Eaglet's figure low under it at the same pace; then both of them home, in the major.</summary>
    public static short[] RenderEndingHandshake(int sampleRate = Synth.DefaultSampleRate)
    {
        const float beat = 60f / 58f, from = 0.6f, home = from + 9f * beat;
        List<SynthVoice> voices = [];
        foreach ((int note, float at, float length) in Motif)
        {
            voices.Add(Horn(note, from + at * beat, length * beat, 0.42f));
        }

        foreach ((int note, float at, float length) in EagletMotif)
        {
            voices.Add(Dry(note, from + at * beat, 0.2f));
            voices.Add(Pad(note - 12, from + at * beat, length * beat, 0.07f, release: 0.2f));
        }

        (int[] Notes, float At, float For)[] pads = [([38, 50, 57], from, 4f * beat), ([33, 45, 52], from + 4f * beat, 4f * beat), ([43, 50, 59], from + 8f * beat, beat), ([38, 50, 57, 62, 66], home, 6.5f * beat)];
        foreach ((int[] notes, float at, float length) in pads)
        {
            foreach (int note in notes)
            {
                voices.Add(Pad(note, at, length, note < 45 ? 0.2f : 0.13f, release: 1.3f));
            }
        }

        // Home, climbing: the tune's first three notes with the third made major, and the octave.
        foreach ((int note, float at) in ((int, float)[])[(62, 0f), (66, 1f), (69, 2f), (74, 3f)])
        {
            voices.Add(Horn(note, home + at * beat, (at < 3f ? 1f : 3f) * beat, 0.4f));
        }

        voices.Add(Bell(86, home + 3f * beat, 3f, 0.13f));
        return MasterPiece(Synth.Render(new SfxPreset(EndingHandshake, voices) { Volume = 0.6f, TailSeconds = 0.9f, TailAmount = 0.3f }, sampleRate), EndingHandshakeLevel);
    }

    /// <summary>The table: its four notes twice as they have always been; and a third time, when he has leant into the light, going up instead, over a chord with the sun in it.</summary>
    public static short[] RenderEndingTable(int sampleRate = Synth.DefaultSampleRate)
    {
        const float turns = 19f;
        List<SynthVoice> voices = [Pad(34, 0.2f, turns - 0.2f, 0.13f, release: 1.5f), Pad(41, 0.2f, turns - 0.2f, 0.09f, release: 1.5f)];
        foreach (float from in (float[])[0.8f, 9f])
        {
            for (int i = 0; i < MeridianNotes.Count; i++)
            {
                voices.AddRange(Piano(MeridianNotes[i], from + i * MeridianNoteSeconds, 2.2f, 0.5f));
            }
        }

        int[] risen = [62, 69, 71, 78];
        for (int i = 0; i < risen.Length; i++)
        {
            voices.AddRange(Piano(risen[i], turns + i * MeridianNoteSeconds, i == risen.Length - 1 ? 4.5f : 2.2f, 0.5f));
        }

        foreach (int note in (int[])[31, 43, 50, 59, 66])
        {
            voices.Add(Pad(note, turns, 7.5f, note < 45 ? 0.13f : 0.08f, release: 2f));
        }

        return MasterPiece(Synth.Render(new SfxPreset(EndingTable, voices) { Volume = 0.6f, TailSeconds = 1.6f, TailAmount = 0.4f }, sampleRate), EndingRoomLevel);
    }

    /// <summary>A short dry pluck, with nothing left of it when the next one comes.</summary>
    private static SynthVoice Dry(int note, float at, float volume) => new()
    {
        Wave = Waveform.Triangle, Frequency = Hertz(note), Volume = volume, Delay = at, Attack = 0.003f, Decay = 0.13f, Sustain = 0.05f, Hold = 0.02f, Release = 0.08f, Lowpass = 2600f,
    };
}
