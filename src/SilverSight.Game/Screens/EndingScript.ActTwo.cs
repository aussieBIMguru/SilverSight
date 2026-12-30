using SilverSight.Game.Audio;
using SilverSight.Sim.Levels;
using N = System.Numerics;

namespace SilverSight.Game.Screens;

/// <summary>A burst of static over the whole picture: how one programme cuts to another (Gavin, 31 Dec 2026: "Cut in via static cut, and out via static cut").</summary>
/// <param name="At">Seconds into the scene.</param>
/// <param name="Seconds">How long it is up.</param>
public readonly record struct EndingStatic(float At, float Seconds);

/// <summary>Words on the picture itself, as a news programme has them: a heading in a red tab, and a line under it.</summary>
/// <param name="From">Seconds into the scene it goes up.</param>
/// <param name="Until">When it goes.</param>
/// <param name="Tab">The heading.</param>
/// <param name="Text">The line.</param>
public readonly record struct EndingCaption(float From, float Until, string Tab, string Text);

// Act Two's five scenes (R59; ACT2_STORY §5). Gavin's words are said as he wrote them, but for "the Registry", which he chose himself.
public sealed partial class EndingScript
{
    /// <summary>The news, in Gavin's words.</summary>
    public const string NewsLine = "In breaking news, the culprits for the nuclear incident in the Arctic have been identified.", NewsOverLine = "We now cut to the United Nations for comment.";

    /// <summary>What the councillor tells the world, in Gavin's words.</summary>
    public const string EvilLine = "Ladies and gentlemen of the world, evil has a name, and faces.",
        RegistryLine = "A terrorist organisation, known now as the Registry, conducted the attacks on our ice caps.",
        HuntLine = "Global governments are currently planning how we will hunt down those responsible.", FindYouLine = "We will find you, and we will stop you.";

    /// <summary>Quill, over the new arm. Claude's words, for Gavin to check.</summary>
    public const string LastArmLine = "This is your last arm, Pemberton. I know I said that about the last one.", MostlyLine = "It lifts, it grips, and it no longer explodes. I took that part out. Mostly.";

    /// <summary>The first words anybody has heard Pemberton say, and Gavin's.</summary>
    public const string ThankYouLine = "Thank... you... Quill.";

    /// <summary>Hask to Eaglet, in Gavin's words.</summary>
    public const string EarntLine = "You've earnt this, and we need our best agents now more than ever.",
        ShadowsLine = "When this is all done, we'll see each other again. But for now, we operate in the shadows.", BeginningLine = "This is only just beginning.";

    /// <summary>Sparrow to Eagle, in Gavin's words.</summary>
    public const string TeamLine = "We made quite the team.", TogetherLine = "Let's take the fight to Meridian, together.", WelcomeLine = "Welcome to the shadows, Eagle.";

    /// <summary>What he says at the table. Claude's words, for Gavin to check: the ice is Haven, and the sun is Helios.</summary>
    public const string SunLine = "So much for the ice. Never mind. The sun will be up soon.";

    /// <summary>The names the subtitles give Act Two's speakers. The councillor has an office and no name.</summary>
    public const string Newsreader = "NEWSREADER", CouncillorName = "THE COUNCILLOR", Quill = "QUILL", PembertonName = "PEMBERTON", SparrowName = "SPARROW";

    /// <summary>Seconds of black before the news breaks in, and of the static it breaks in and out with. First guesses.</summary>
    public const float NewsBlackSeconds = 0.7f, StaticSeconds = 0.4f;

    /// <summary>Whether the scene comes up out of black, and whether it goes down into it.</summary>
    public bool FadesIn { get; private init; } = true;

    /// <inheritdoc cref="FadesIn"/>
    public bool FadesOut { get; private init; } = true;

    /// <summary>Seconds of plain black at the start of a scene that does not fade in.</summary>
    public float BlackFor { get; private init; }

    /// <summary>Its bursts of static, in order.</summary>
    public IReadOnlyList<EndingStatic> Statics { get; private init; } = [];

    /// <summary>What is written on the picture, in order.</summary>
    public IReadOnlyList<EndingCaption> Captions { get; private init; } = [];

    /// <summary>True while there is nothing but static to be seen.</summary>
    public bool StaticAt(float seconds)
    {
        for (int i = 0; i < Statics.Count; i++)
        {
            if (seconds >= Statics[i].At && seconds < Statics[i].At + Statics[i].Seconds)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>What is written on the picture at a moment; null for nothing.</summary>
    public EndingCaption? CaptionAt(float seconds)
    {
        for (int i = 0; i < Captions.Count; i++)
        {
            if (seconds >= Captions[i].From && seconds < Captions[i].Until)
            {
                return Captions[i];
            }
        }

        return null;
    }

    /// <summary>A line that follows another after a pause.</summary>
    private static EndingLine After(EndingLine before, float pause, string speaker, string voice, string text) => new(before.At + before.Seconds + pause, speaker, voice, text);

    /// <summary>
    /// The news: static, somebody at a desk, and over to the United Nations, where the grey-haired man speaks for the world with a film of the
    /// raid beside him, and then the faces. He stops; the view goes in on him; he promises. Static.
    /// </summary>
    private static EndingScript News(EndingFacts facts)
    {
        N.Vector3 face = Ending.RostrumStands + new N.Vector3(0f, 1.52f, 0f), screen = Ending.HallScreen;
        const float over = Ending.FilmFrom, hall = over + 0.25f;
        EndingLine news = new(1.7f, Newsreader, Voices.NewsVoice, NewsLine), cut = After(news, 0.2f, Newsreader, Voices.NewsVoice, NewsOverLine);
        EndingLine evil = new(hall + 1.1f, CouncillorName, Voices.CouncillorVoice, EvilLine), registry = After(evil, 0.4f, CouncillorName, Voices.CouncillorVoice, RegistryLine);
        EndingLine hunt = After(registry, 0.4f, CouncillorName, Voices.CouncillorVoice, HuntLine);

        // "dramatic pause, zooms on him".
        EndingLine find = After(hunt, 2.6f, CouncillorName, Voices.CouncillorVoice, FindYouLine);
        float ends = find.At + find.Seconds + 0.9f, zoom = hunt.At + hunt.Seconds - 0.6f;

        // The view is on the film for as long as there is somebody new on it, and then on him.
        float film = over + 1.6f, him = hunt.At + 4.2f;
        return new EndingScript(EndingScene.News, facts)
        {
            Seconds = ends,
            FadesIn = false, FadesOut = false, BlackFor = NewsBlackSeconds,
            Statics = [new EndingStatic(NewsBlackSeconds, StaticSeconds), new EndingStatic(over, 0.25f), new EndingStatic(ends - StaticSeconds, StaticSeconds + 1f)],
            Captions =
            [
                new EndingCaption(1.4f, over, "BREAKING NEWS", "NUCLEAR INCIDENT IN THE ARCTIC"),
                new EndingCaption(hall + 0.4f, film, "LIVE", "THE UNITED NATIONS"), new EndingCaption(him, ends - StaticSeconds, "LIVE", "THE UNITED NATIONS"),
            ],
            Camera =
            [
                EndingKey.Look(0f, new N.Vector3(34.5f, 1.4f, 3.3f), new N.Vector3(34.5f, 1.38f, 1.5f)),
                EndingKey.Look(over, new N.Vector3(34.42f, 1.38f, 2.95f), new N.Vector3(34.42f, 1.36f, 1.5f)),

                // The hall from among the rows, and then the screen, with him going on over it.
                EndingKey.Look(over, new N.Vector3(1f, 2.1f, 10.4f), new N.Vector3(0.8f, 2.55f, 1.5f), cut: true),
                EndingKey.Look(film, new N.Vector3(0.9f, 2.1f, 9f), new N.Vector3(0.9f, 2.5f, 1.5f)),
                EndingKey.Look(film, new N.Vector3(3.3f, 2.6f, 5.1f), screen + new N.Vector3(-0.1f, -0.26f, 0f), cut: true),
                EndingKey.Look(him, new N.Vector3(3.36f, 2.66f, 4.7f), screen + new N.Vector3(-0.06f, -0.24f, 0f)),

                // Him, with the edge of it beside him; and in, and in.
                EndingKey.Look(him, new N.Vector3(-0.3f, 1.95f, 6.1f), new N.Vector3(-0.2f, 1.95f, 2f), cut: true),
                EndingKey.Look(zoom, new N.Vector3(-0.5f, 1.92f, 5.7f), new N.Vector3(-0.5f, 1.9f, 2f)),
                EndingKey.Look(find.At + 0.4f, face + new N.Vector3(0.12f, 0.02f, 1.25f), face + new N.Vector3(0f, -0.02f, 0f)),
                EndingKey.Look(ends, face + new N.Vector3(0.08f, 0.01f, 1.02f), face + new N.Vector3(0f, -0.01f, 0f)),
            ],
            Lines = [news, cut, evil, registry, hunt, find],
            Cues =
            [
                new EndingCue(NewsBlackSeconds, EndingCueKind.Sound, Sounds.TvStatic), new EndingCue(over, EndingCueKind.Sound, Sounds.TvStatic),
                new EndingCue(hunt.At + hunt.Seconds, EndingCueKind.Pose, Ending.Councillor) { Clip = "rostrum_close", Seconds = 1.6f },
                new EndingCue(ends - StaticSeconds, EndingCueKind.Sound, Sounds.TvStatic),
            ],
            Music = Audio.Music.EndingNews,
        };
    }

    /// <summary>The workshop: the arm on the bench; the two of them, and the arm on; and Pemberton, who has something to say and says it.</summary>
    private static EndingScript Workshop(EndingFacts facts)
    {
        N.Vector3 arm = Ending.ArmBench, pemberton = Ending.ArmPembertonStands + new N.Vector3(0f, 1.52f, 0f), quill = Ending.ArmQuillStands + new N.Vector3(0f, 1.5f, 0f);
        EndingLine last = new(1.6f, Quill, Voices.QuillVoice, LastArmLine);
        float fitted = last.At + last.Seconds + 0.5f;
        EndingLine mostly = new(fitted + 1.2f, Quill, Voices.QuillVoice, MostlyLine);

        // A silence, a cleared throat, and then all three words of it.
        float close = mostly.At + mostly.Seconds + 0.4f, throat = close + 1.3f;
        EndingLine thanks = new(throat + 1.5f, PembertonName, Voices.PembertonVoice, ThankYouLine);
        float quillLooks = thanks.At + thanks.Seconds + 0.3f, ends = quillLooks + 3f;
        List<EndingCue> cues = [new EndingCue(0f, EndingCueKind.Sound, Sounds.TvStatic), new EndingCue(fitted,EndingCueKind.Sound, Sounds.TripClamp), new EndingCue(throat, EndingCueKind.Sound, Sounds.ThroatClear)];
        cues.AddRange(Ending.ArmPieces.Select(piece => new EndingCue(fitted, EndingCueKind.Hide, piece)));
        cues.Add(new EndingCue(fitted, EndingCueKind.Hide, Ending.ArmPemberton));
        cues.Add(new EndingCue(fitted, EndingCueKind.Show, Ending.ArmMended));

        // Quill's hands are still on it as the picture changes, or nobody would seem to have given it to him.
        cues.Add(new EndingCue(fitted + 1.6f, EndingCueKind.Pose, Ending.ArmQuill) { Clip = "idle", Seconds = 0.7f });
        cues.Add(new EndingCue(close, EndingCueKind.Pose, Ending.ArmMended) { Clip = "timid" });
        cues.Sort((a, b) => a.At.CompareTo(b.At));
        return new EndingScript(EndingScene.Workshop, facts)
        {
            Seconds = ends,
            FadesIn = false,
            Statics = [new EndingStatic(0f, 0.3f)],
            Camera =
            [
                EndingKey.Look(0f, arm + new N.Vector3(0.1f, 0.42f, 0.78f), arm + new N.Vector3(0f, 0.05f, 0f)),
                EndingKey.Look(3f, arm + new N.Vector3(0.05f, 0.44f, 0.86f), arm + new N.Vector3(0f, 0.05f, 0f)),
                EndingKey.Look(3f, new N.Vector3(3.15f, 1.5f, 5.1f), new N.Vector3(2.98f, 1.22f, 2.7f), cut: true),
                EndingKey.Look(fitted, new N.Vector3(3.1f, 1.5f, 4.9f), new N.Vector3(2.98f, 1.22f, 2.7f)),
                EndingKey.Look(fitted, new N.Vector3(2.7f, 1.45f, 4.3f), new N.Vector3(3.2f, 1.25f, 2.75f), cut: true),
                EndingKey.Look(close, new N.Vector3(2.75f, 1.45f, 4.15f), new N.Vector3(3.2f, 1.27f, 2.75f)),
                EndingKey.Look(close, pemberton + new N.Vector3(-1.2f, 0.02f, 0.62f), pemberton + new N.Vector3(0f, -0.08f, 0f), cut: true),
                EndingKey.Look(quillLooks, pemberton + new N.Vector3(-0.95f, 0f, 0.5f), pemberton + new N.Vector3(0f, -0.06f, 0f)),
                EndingKey.Look(quillLooks, quill + new N.Vector3(1.1f, 0.04f, 0.58f), quill + new N.Vector3(0f, -0.04f, 0f), cut: true),
                EndingKey.Look(ends, quill + new N.Vector3(1f, 0.04f, 0.52f), quill + new N.Vector3(0f, -0.04f, 0f)),
            ],
            Lines = [last, mostly, thanks],
            Cues = cues,
            Music = Audio.Music.EndingWorkshop,
        };
    }

    /// <summary>Hask at the desk at night: a card is slid over, the last letter of the name on it is struck out, and he says what it means.</summary>
    private static EndingScript Promotion(EndingFacts facts)
    {
        N.Vector3 card = Ending.CardPlace, over = card + new N.Vector3(0.02f, 0.34f, 0.24f), eye = new(4.35f, 1.42f, 4.35f), at = Ending.HaskSeat + new N.Vector3(0f, 1.15f, 0f);
        EndingLine earnt = new(1.6f, Hask, Voices.HaskVoice, EarntLine);
        float passed = earnt.At + earnt.Seconds - 1.6f, down = passed + 0.9f, struck = down + 2f, back = struck + 1.9f;
        EndingLine shadows = new(back + 0.4f, Hask, Voices.HaskVoice, ShadowsLine), beginning = After(shadows, 0.7f, Hask, Voices.HaskVoice, BeginningLine);
        float ends = beginning.At + beginning.Seconds + 1.4f;
        return new EndingScript(EndingScene.Promotion, facts)
        {
            Seconds = ends,
            Camera =
            [
                EndingKey.Look(0f, eye + new N.Vector3(0.2f, 0.06f, 0.5f), at), EndingKey.Look(down, eye, at),
                EndingKey.Look(down, over, card, cut: true), EndingKey.Look(back, over + new N.Vector3(-0.01f, -0.05f, -0.03f), card),
                EndingKey.Look(back, new N.Vector3(4.25f, 1.36f, 3.9f), at, cut: true), EndingKey.Look(ends, new N.Vector3(4.12f, 1.32f, 3.2f), at + new N.Vector3(0f, 0.05f, 0f)),
            ],
            Lines = [earnt, shadows, beginning],
            Cues =
            [
                new EndingCue(passed, EndingCueKind.Slide, Ending.EagletCard) { From = Ending.CardFrom, Seconds = 1f }, new EndingCue(passed, EndingCueKind.Sound, Sounds.PaperMove),
                new EndingCue(struck, EndingCueKind.Show, Ending.CardStroke), new EndingCue(struck, EndingCueKind.Sound, Sounds.PenStroke),
            ],
            Music = Audio.Music.Dossier,
        };
    }

    /// <summary>Two gloved hands; and back from them, to two shapes in a doorway with the morning behind.</summary>
    private static EndingScript Handshake(EndingFacts facts)
    {
        N.Vector3 hands = Ending.HandsMeet;
        EndingLine team = new(2.4f, SparrowName, Voices.SparrowVoice, TeamLine), together = After(team, 0.7f, SparrowName, Voices.SparrowVoice, TogetherLine), welcome = After(together, 1f, SparrowName, Voices.SparrowVoice, WelcomeLine);
        float parts = team.At + team.Seconds + 0.2f, back = together.At + together.Seconds, ends = welcome.At + welcome.Seconds + 2.6f;
        return new EndingScript(EndingScene.Handshake, facts)
        {
            Seconds = ends,
            Camera =
            [
                EndingKey.Look(0f, hands + new N.Vector3(0f, 0.12f, 0.95f), hands), EndingKey.Look(2.6f, hands + new N.Vector3(0f, 0.12f, 1.05f), hands),
                EndingKey.Look(back, new N.Vector3(7f, 1.3f, 7.4f), new N.Vector3(7f, 1.42f, 4f)), EndingKey.Look(ends, new N.Vector3(7f, 1.24f, 9.4f), new N.Vector3(7f, 1.7f, 4f)),
            ],
            Lines = [team, together, welcome],
            Cues = [new EndingCue(parts, EndingCueKind.Pose, Ending.HangarSparrow) { Clip = "turned_right", Seconds = 0.9f }, new EndingCue(parts, EndingCueKind.Pose, Ending.HangarEagle) { Clip = "turned_left", Seconds = 0.9f }],
            Music = Audio.Music.EndingHandshake,
        };
    }

    /// <summary>
    /// The long table, looked down as it was before, with empty chairs at it. Two files with their marks. Then he leans into the light, and is seen,
    /// and passes a new one across; and says one thing.
    /// </summary>
    private static EndingScript Table(EndingFacts facts)
    {
        N.Vector3 haven = Ending.HavenPlace, old = Ending.OldFilePlace, helios = Ending.HeliosPlace, face = new(11.62f, 1.22f, 3.5f);
        const float files = 7.5f, firstStamp = 9f, secondStamp = 11.2f, leans = 12.6f, passed = 14.2f, read = passed + 1.6f, speaks = 17.9f;
        EndingLine sun = new(speaks + 1.7f, CouncillorName, Voices.CouncillorVoice, SunLine);
        float ends = sun.At + sun.Seconds + 3.2f;
        List<EndingCue> cues =
        [
            new EndingCue(firstStamp, EndingCueKind.Show, Ending.HavenClosed), new EndingCue(firstStamp, EndingCueKind.Sound, Sounds.Stamp),
            new EndingCue(secondStamp, EndingCueKind.Show, Ending.OldFileStamp), new EndingCue(secondStamp, EndingCueKind.Sound, Sounds.Stamp),
            new EndingCue(passed, EndingCueKind.Slide, Ending.HeliosFile) { From = Ending.HeliosFrom, Seconds = 1.3f }, new EndingCue(passed, EndingCueKind.Sound, Sounds.PaperMove),
        ];
        if (facts.AllEvidence)
        {
            cues.Add(new EndingCue(passed, EndingCueKind.Slide, Ending.HeliosPhoto) { From = Ending.HeliosFrom, Seconds = 1.3f });
        }

        cues.Add(new EndingCue(leans, EndingCueKind.Light, Ending.FaceLight));
        cues.Add(new EndingCue(leans, EndingCueKind.Pose, Ending.GreyMan) { Clip = "sit_lean", Seconds = 1.5f });
        cues.Sort((a, b) => a.At.CompareTo(b.At));
        N.Vector3 over = new(0.02f, 0.5f, 0.42f);
        return new EndingScript(EndingScene.Table, facts)
        {
            Seconds = ends,
            Camera =
            [
                new EndingKey(0f, new N.Vector3(2.3f, 1.27f, 3.5f), 270f, -3f), new EndingKey(files, new N.Vector3(4.6f, 1.2f, 3.5f), 270f, -3f),
                EndingKey.Look(files, haven + over, haven, cut: true), EndingKey.Look(firstStamp + 0.8f, haven + over, haven),
                EndingKey.Look(secondStamp - 0.4f, old + over, old), EndingKey.Look(leans, old + over, old),

                // From the table's side of the files: him, his arm, and what comes from under his hand.
                EndingKey.Look(leans, new N.Vector3(9.95f, 1.3f, 4.2f), new N.Vector3(11.5f, 1f, 3.55f), cut: true), EndingKey.Look(read, new N.Vector3(9.98f, 1.24f, 4.16f), new N.Vector3(11.4f, 0.96f, 3.6f)),
                EndingKey.Look(read, helios + over, helios, cut: true), EndingKey.Look(speaks, helios + over + new N.Vector3(0f, -0.06f, -0.04f), helios),
                EndingKey.Look(speaks, face + new N.Vector3(-1.5f, 0.02f, 0.45f), face, cut: true), EndingKey.Look(sun.At, face + new N.Vector3(-1.2f, 0.03f, 0.36f), face),

                // In as he speaks, and there by the end of it: the last of the picture goes to black with nothing else in it.
                EndingKey.Look(sun.At + sun.Seconds, face + new N.Vector3(-0.56f, 0.03f, 0.15f), face), EndingKey.Look(ends, face + new N.Vector3(-0.5f, 0.03f, 0.13f), face),
            ],
            Lines = [sun],
            Cues = cues,
            Music = Audio.Music.EndingTable,
        };
    }
}
