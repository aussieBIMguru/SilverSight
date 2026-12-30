using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// The ending's music (R36; STORY §8). The escape states the game's motif plainly and slowly and, for the
// only time in the game, lets it come home to a major chord. The office plays the dossier's own loop,
// which is STORY's "clean and warm ... the last office scene". The room is STORY's "four notes on a
// piano, unresolved": said three times (four, in the longer version) over a low held fifth that belongs
// to another key, and left hanging. The credits play the title's theme. Not heard by anyone.
public static partial class Music
{
    /// <summary>The escape's piece: played once.</summary>
    public const string EndingEscape = "music_ending_escape";

    /// <summary>The room's piece, played once: three statements of its four notes; and four, for the longer scene when every piece of evidence was found.</summary>
    public const string EndingRoom = "music_ending_room";

    /// <inheritdoc cref="EndingRoom"/>
    public const string EndingRoomLong = "music_ending_room_long";

    /// <summary>How loud the escape's piece is made: the root mean square of its samples. A stealth mission's calm loop is the yardstick. A first guess, unheard.</summary>
    public const float EndingEscapeLevel = ScoreStealthLevel;

    /// <summary>How loud the room's piece is made: well under the escape's, since it is a few notes and a lot of quiet. A first guess, unheard.</summary>
    public const float EndingRoomLevel = 1500f;

    /// <summary>Beats a minute of the escape's piece: half the title's pace.</summary>
    public const float EndingEscapeTempo = 48f;

    /// <summary>The room's four notes: D, A, G and E above middle C. The last is left where it is.</summary>
    public static IReadOnlyList<int> MeridianNotes { get; } = [62, 69, 67, 64];

    /// <summary>Seconds from one of the four notes to the next, and when each statement of them starts.</summary>
    public const float MeridianNoteSeconds = 1.4f;

    /// <inheritdoc cref="MeridianNoteSeconds"/>
    public static IReadOnlyList<float> MeridianStatements { get; } = [0.8f, 9f, 17f, 25f];

    /// <summary>The names of the ending's own pieces.</summary>
    public static IReadOnlyList<string> EndingPieces { get; } = [EndingEscape, EndingRoom, EndingRoomLong];

    /// <summary>An act's own pieces: they are only rendered when that act's ending is reached.</summary>
    public static IReadOnlyList<string> EndingPiecesWith(string piece) => EndingPieces.Contains(piece) ? EndingPieces : EpiloguePieces.Contains(piece) ? EpiloguePieces : [];

    /// <summary>Renders one of the ending's pieces by name; an empty piece for any other name.</summary>
    public static short[] RenderEnding(string name, int sampleRate = Synth.DefaultSampleRate) => name switch
    {
        EndingEscape => RenderEndingEscape(sampleRate),
        EndingRoom => RenderEndingRoom(3, sampleRate),
        EndingRoomLong => RenderEndingRoom(4, sampleRate),
        EndingNews => RenderEndingNews(sampleRate),
        EndingWorkshop => RenderEndingWorkshop(sampleRate),
        EndingHandshake => RenderEndingHandshake(sampleRate),
        EndingTable => RenderEndingTable(sampleRate),
        _ => [],
    };

    /// <summary>
    /// The escape: the motif on a horn over held strings, one note at a time and in no hurry (D minor,
    /// then A), and then the chord it has never been given: D major, with a bell on top.
    /// </summary>
    public static short[] RenderEndingEscape(int sampleRate = Synth.DefaultSampleRate)
    {
        float beat = 60f / EndingEscapeTempo;
        List<SynthVoice> voices = [];
        foreach ((int note, float at, float length) in Motif)
        {
            voices.Add(Horn(note, (1f + at) * beat, length * beat, 0.5f));
        }

        // Home: the tune's first note again, an octave of it, and the major third the motif never had.
        voices.Add(Horn(62, 9f * beat, 4.5f * beat, 0.46f));
        voices.Add(Bell(74, 10f * beat, 3f * beat, 0.2f));
        voices.Add(Bell(78, 11f * beat, 3f * beat, 0.16f));
        (int[] Notes, float At, float For)[] pads = [([38, 50, 57], 1f, 3.8f), ([33, 45, 52], 5f, 3.8f), ([38, 50, 54, 57], 9f, 5.5f)];
        foreach ((int[] notes, float at, float length) in pads)
        {
            foreach (int note in notes)
            {
                voices.Add(Pad(note, at * beat, length * beat, note < 45 ? 0.22f : 0.15f, release: 1.4f));
            }
        }

        return MasterPiece(Synth.Render(new SfxPreset(EndingEscape, voices) { Volume = 0.6f, TailSeconds = 0.9f, TailAmount = 0.3f }, sampleRate), EndingEscapeLevel);
    }

    /// <summary>
    /// The room: four notes on a piano, each left to ring, said a number of times with a long quiet
    /// between; under them a low B flat and F, which is nobody's key but theirs. It ends on the fourth
    /// note and resolves nothing.
    /// </summary>
    /// <param name="statements">How many times the four notes are said: up to <see cref="MeridianStatements"/>' count.</param>
    /// <param name="sampleRate">Samples a second.</param>
    public static short[] RenderEndingRoom(int statements, int sampleRate = Synth.DefaultSampleRate)
    {
        statements = Math.Clamp(statements, 1, MeridianStatements.Count);
        List<SynthVoice> voices = [];
        float ends = MeridianStatements[statements - 1] + MeridianNotes.Count * MeridianNoteSeconds + 3.5f;
        voices.Add(Pad(34, 0.2f, ends, 0.13f, release: 2.5f));
        voices.Add(Pad(41, 0.2f, ends, 0.09f, release: 2.5f));
        for (int statement = 0; statement < statements; statement++)
        {
            for (int i = 0; i < MeridianNotes.Count; i++)
            {
                // The last note of all is held longest.
                bool last = statement == statements - 1 && i == MeridianNotes.Count - 1;
                voices.AddRange(Piano(MeridianNotes[i], MeridianStatements[statement] + i * MeridianNoteSeconds, last ? 4.5f : 2.2f, 0.5f));
            }
        }

        return MasterPiece(Synth.Render(new SfxPreset(EndingRoom, voices) { Volume = 0.6f, TailSeconds = 1.6f, TailAmount = 0.4f }, sampleRate), EndingRoomLevel);
    }

    /// <summary>A piano note: struck, then dying away, with a little of the octave above in it.</summary>
    private static SynthVoice[] Piano(int note, float at, float seconds, float volume) =>
    [
        new SynthVoice
        {
            Wave = Waveform.Triangle, Frequency = Hertz(note), Volume = volume, Delay = at, Attack = 0.004f, Decay = seconds * 0.6f, Sustain = 0.12f,
            Hold = seconds * 0.4f, Release = 0.9f, Lowpass = 2200f,
        },
        new SynthVoice
        {
            Wave = Waveform.Sine, Frequency = Hertz(note + 12), Volume = volume * 0.22f, Delay = at, Attack = 0.003f, Decay = seconds * 0.3f, Sustain = 0.05f,
            Hold = seconds * 0.2f, Release = 0.5f,
        },
    ];

    /// <summary>Brings a rendered piece to a named loudness with the score's own master (<see cref="Master"/>).</summary>
    private static short[] MasterPiece(short[] rendered, float level)
    {
        float[] mixed = new float[rendered.Length];
        for (int i = 0; i < rendered.Length; i++)
        {
            mixed[i] = rendered[i] / 32768f;
        }

        return Master(mixed, level);
    }
}
