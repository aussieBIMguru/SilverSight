using System.Text;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight.Game.Audio;

/// <summary>One line somebody says aloud, for making its clip.</summary>
/// <param name="Voice">Whose voice: one of the guards' ("a" to "d"), or "radio" for your handler.</param>
/// <param name="Text">The words.</param>
/// <param name="Shout">True for a shout: spoken harder and faster.</param>
public readonly record struct VoiceLine(string Voice, string Text, bool Shout);

/// <summary>Who speaks for a voice.</summary>
/// <param name="Model">The speech model's name, without ".onnx".</param>
/// <param name="Pace">How long he takes over his words: above 1 is slower.</param>
/// <param name="Pitch">His pitch against the model's own: above 1 is higher (and a little quicker).</param>
public readonly record struct VoiceCast(string Model, float Pace, float Pitch);

/// <summary>
/// Spoken lines (R14 play-test: "voice clip attempts vs just generic noises, more lines that get read out").
/// Every line a guard can say, and every radio line, has a clip in <c>assets/voices</c>, named from its
/// voice and its words. The clips are made offline by a speech program, Piper (<c>--make-voices</c>, see
/// <c>tools/voicegen/README.md</c>) and treated here to sound like a man heard in a steel room, or a small
/// radio. A line with no clip falls back to the old wordless murmur, so nothing breaks when a line is added.
/// </summary>
public static partial class Voices
{
    /// <summary>The guards' voices: four men, so a room of guards is not one man talking to himself.</summary>
    public static IReadOnlyList<string> Guards { get; } = ["a", "b", "c", "d"];

    /// <summary>Your handler's voice, over the radio.</summary>
    public const string Radio = "radio";

    /// <summary>
    /// The women's voices (Gavin, 24 Dec 2026: "Marsh/the womans lines should actually speak"): one for
    /// any woman, guard or guest; Marsh's own; and the Chief's. One speaker makes all three, by pace and pitch.
    /// </summary>
    public const string Woman = "w", MarshVoice = "m", ChiefVoice = "e";

    /// <summary>The Chief over the radio, in the missions where she takes it herself (STORY, mission 7): her voice, with the radio's treatment.</summary>
    public const string RadioChief = "radio_e";

    /// <summary>Whose voice a mission's radio lines are in: your handler's as a rule, the Chief's when she is on it.</summary>
    public static string RadioOf(MissionDef? mission) => mission?.RadioVoice ?? (mission?.Handler == "ellery" ? RadioChief : Radio);

    /// <summary>
    /// The Chief on the radio (STORY, missions 7 and 8: "Ellery takes over your radio herself"): her own
    /// voice, treated as the radio's is. A mission names it as its <see cref="MissionDef.RadioVoice"/>.
    /// </summary>
    public const string ChiefRadio = "er";

    /// <summary>Lukas Corvane's voice (LAIR): the second guard's speaker, slower and a shade lower. He is never in a hurry.</summary>
    public const string CorvaneVoice = "k";

    /// <summary>
    /// Varrick's own voice (COUNTDOWN, R34): he is heard over the silo's loudspeakers from the lift to
    /// the pit, so his clips are treated as the radio's are.
    /// </summary>
    public const string VarrickVoice = "v";

    /// <summary>
    /// The ending's two speakers (R36): Marsh over the boat's radio, which is her own voice treated as the
    /// radio's is; and Hask across a desk, which is the voice your handler has always had on the radio,
    /// heard for once in a room.
    /// </summary>
    public const string MarshRadio = "mr", HaskVoice = "h";

    /// <summary>
    /// A place's own automatic voice over its loudspeakers (R36; COUNTDOWN's base counting its launch
    /// and its own destruction): the women's speaker, slow, flat and low, treated as the radio's is.
    /// A loudspeaker line with a clip in this voice is said in it.
    /// </summary>
    public const string BaseVoice = "x";

    /// <summary>
    /// The man who does what the Meridian's table decides (ACT2_STORY §2), picked up on his own men's
    /// channel: the first guard's speaker, slow and low. Soft-spoken, exact, never hurried.
    /// </summary>
    public const string StroudRadio = "sr";

    /// <summary>The same man in the room with you (PLANE): his voice with nothing between.</summary>
    public const string StroudVoice = "st";

    /// <summary>Whoever reads the weather on the wireless (RETREAT): the third guard's speaker, unhurried, treated as the radio's is.</summary>
    public const string WirelessVoice = Retreat.ForecastVoice;

    /// <summary>Quill on the radio (RAID): the voice Quill has had since WORKSHOP, the fourth guard's, treated as the radio's is.</summary>
    public const string QuillRadio = Raid.QuillVoice;

    /// <summary>Lucan Dray (CHAMBERS), who has the hall's loudspeakers and is pleased with them: the third guard's speaker, high and unhurried, treated as the radio's is.</summary>
    public const string DrayVoice = "dy";

    /// <summary>Eagle (CARRIER), in a room and over the radio: younger and quicker than Sparrow's, and put through the same thing, for the same reason.</summary>
    public const string EagleVoice = Carrier.EagleInRoom, EagleRadio = Carrier.EagleRadio;

    /// <summary>The twins (HOTEL): the women's speaker twice, one quick and light, the other slow and low. They finish each other's sentences, so they must be told apart by half a line.</summary>
    public const string YinVoice = "yn", YangVoice = "yg";

    /// <summary>Miss Voss (FACTORY), out of a loudspeaker telephone: the women's speaker, slow and level, treated as the radio's is. She keeps the books.</summary>
    public const string VossVoice = Factory.VossVoice;

    /// <summary>Sparrow (UNDERWORKS), in a room and over the radio: a voice put through something, so that it is nobody's (<see cref="VoiceEffects.Warped"/>).</summary>
    public const string SparrowVoice = "sp", SparrowRadio = "spr";

    /// <summary>Sparrow with nothing between (RESCUE), kept down to a whisper, which is nobody's voice either (<see cref="VoiceEffects.Hushed"/>).</summary>
    public const string SparrowHushed = Rescue.HushedVoice;

    /// <summary>
    /// Act Two's ending (R59): the head of the Meridian, unhurried and kindly; whoever reads the news; Quill in a room, as in WORKSHOP; and
    /// Pemberton, of whom three words are heard in the whole game. The councillor has one voice wherever he is met, from CHAMBERS on, since it is
    /// the only thing that says he is the same man: he had the fourth guard's, which is also Quill's, until he had more to say than two words.
    /// </summary>
    public const string CouncillorVoice = "co", NewsVoice = "nr", QuillVoice = "d", PembertonVoice = "pe";

    /// <summary>
    /// Whose clip of a radio line is played when the mission's own voice has none, in the order they are
    /// tried: the Chief (COUNTDOWN: her code, on Marsh's radio), somebody picked up on the channel (SIEGE), and
    /// the usual handler on somebody else's mission (RAID).
    /// </summary>
    private static readonly string[] OtherRadios = [ChiefRadio, StroudRadio, DrayVoice, QuillRadio, SparrowRadio, EagleRadio, Radio];

    /// <summary>The name of the clip a radio line is said with: in the voice of whoever is on the mission's radio, or of whoever else has said it.</summary>
    /// <param name="mission">The mission.</param>
    /// <param name="words">The line.</param>
    /// <param name="has">Whether there is a clip of a name.</param>
    public static string RadioClip(MissionDef? mission, string words, Func<string, bool> has)
    {
        string usual = Name(SpokenBy(mission, words) ?? RadioOf(mission), words);
        return has(usual) ? usual : OtherRadios.Select(voice => Name(voice, words)).FirstOrDefault(has) ?? usual;
    }

    /// <summary>
    /// Whose voice a mission's own list of what is said gives a line to, or null where it is whoever is on the radio. An
    /// objective's line has no voice of its own: UNDERWORKS' is Quill's, and would have been said by Hask.
    /// </summary>
    private static string? SpokenBy(MissionDef? mission, string words) =>
        mission?.Cues.FirstOrDefault(cue => cue.Voice is not null && !cue.Seen && KeyOf(cue.Line) == KeyOf(words))?.Voice
        ?? (mission?.Asked is AskedDef asked && asked.Lines.Any(line => KeyOf(line) == KeyOf(words)) ? asked.Voice : null)
        ?? mission?.Listening.SelectMany(talk => talk.Said).FirstOrDefault(line => KeyOf(line.Text) == KeyOf(words))?.Voice;

    /// <summary>Whether a line over a building's loudspeakers is somebody's own words, and not the building's (<see cref="BaseVoice"/>).</summary>
    public static bool IsSomebody(MissionDef? mission, string words) => SpokenBy(mission, words) is string voice && voice != BaseVoice;

    /// <summary>Whether a voice is heard over the radio, and its clips treated so.</summary>
    public static bool IsRadio(string voice) => voice is Radio or ChiefRadio or RadioChief or VarrickVoice or MarshRadio or BaseVoice or StroudRadio or QuillRadio or DrayVoice or SparrowRadio or EagleRadio or WirelessVoice or VossVoice;

    /// <summary>
    /// Who speaks for each voice: a speech model, how fast he talks, and how his pitch is moved. Three
    /// speakers make five voices: the fourth guard is the first speaker pitched up, and the radio is the
    /// third pitched down and slowed. Every model here is public domain (THIRD-PARTY-NOTICES.md).
    /// </summary>
    public static VoiceCast CastOf(string voice) => voice switch
    {
        "a" => new VoiceCast("en_US-john-medium", 1f, 1f),
        "b" => new VoiceCast("en_US-norman-medium", 1.02f, 1f),
        "c" => new VoiceCast("en_US-bryce-medium", 0.97f, 1f),
        "d" or QuillRadio => new VoiceCast("en_US-john-medium", 0.95f, 1.1f),
        Woman => new VoiceCast("en_US-kristin-medium", 0.98f, 1.04f),
        MarshVoice => new VoiceCast("en_US-kristin-medium", 1.04f, 1f),
        ChiefVoice => new VoiceCast("en_US-kristin-medium", 1.12f, 0.93f),
        ChiefRadio => new VoiceCast("en_US-kristin-medium", 1.12f, 0.93f),
        RadioChief => new VoiceCast("en_US-kristin-medium", 1.12f, 0.93f),
        CorvaneVoice => new VoiceCast("en_US-norman-medium", 1.12f, 0.95f),
        VarrickVoice => new VoiceCast("en_US-norman-medium", 0.96f, 0.94f),
        StroudRadio or StroudVoice => new VoiceCast("en_US-john-medium", 1.2f, 0.9f),
        MarshRadio => new VoiceCast("en_US-kristin-medium", 1.04f, 1f),
        WirelessVoice => new VoiceCast("en_US-bryce-medium", 1.08f, 1.03f),
        DrayVoice => new VoiceCast("en_US-bryce-medium", 1.12f, 1.09f),
        CouncillorVoice => new VoiceCast("en_US-norman-medium", 1.2f, 0.9f),
        NewsVoice => new VoiceCast("en_US-kristin-medium", 0.92f, 1.01f),
        PembertonVoice => new VoiceCast("en_US-bryce-medium", 1.4f, 1.15f),
        BaseVoice => new VoiceCast("en_US-kristin-medium", 1.2f, 0.88f),
        Factory.ManagerVoice => new VoiceCast("en_US-bryce-medium", 1.04f, 0.98f),
        Factory.EngineerVoice => new VoiceCast("en_US-norman-medium", 0.98f, 1.05f),
        Command.TrainerVoice => new VoiceCast("en_US-norman-medium", 0.94f, 0.91f),
        VossVoice => new VoiceCast("en_US-kristin-medium", 1.14f, 0.97f),
        YinVoice => new VoiceCast("en_US-kristin-medium", 0.9f, 1.13f),
        YangVoice => new VoiceCast("en_US-kristin-medium", 1.06f, 0.85f),
        EagleVoice or EagleRadio => new VoiceCast("en_US-john-medium", 0.93f, 1.14f),
        SparrowVoice or SparrowRadio or SparrowHushed =>new VoiceCast("en_US-norman-medium", 1.06f, 1.08f),
        _ => new VoiceCast("en_US-bryce-medium", 1.08f, 0.93f),
    };

    /// <summary>What the mission loop puts in front of a radio line's words.</summary>
    public const string RadioPrefix = SilverSight.Sim.Missions.Mission.RadioPrefix;

    /// <summary>The rate clips are kept at: low on purpose, for size and for the period's crunch.</summary>
    public const int ClipRate = 11025;

    /// <summary>How loud a clip is made, as the root mean square of its samples, 0 to 1: talk, a shout, the radio. A little under the murmurs they replace (0.13 and 0.32), which were short; the first clips were near 0.3 for plain talk. First guesses.</summary>
    public const float TalkLevel = 0.1f;

    /// <inheritdoc cref="TalkLevel"/>
    public const float ShoutLevel = 0.2f;

    /// <inheritdoc cref="TalkLevel"/>
    public const float RadioLevel = 0.12f;

    private const int MostKeyLetters = 48;

    /// <summary>Which voice a guard has: they take turns through the four, so men talking together are different voices.</summary>
    public static string OfGuard(int guard) => Guards[Math.Abs(guard) % Guards.Count];

    /// <summary>
    /// Which voice a figure has, by who it is and what it wears: Marsh and the Chief their own, any other
    /// woman the women's, and a man the turn his number gives him.
    /// </summary>
    /// <param name="id">The figure's id.</param>
    /// <param name="outfit">The name of its outfit.</param>
    /// <param name="speaker">The number its lines are spoken under: a guard's index, or below zero for anyone else.</param>
    public static string OfFigure(string id, string outfit, int speaker) =>
        id == Archive.Marsh || id == Siege.Marsh ? MarshVoice
        : id == Carrier.Eagle ? EagleVoice
        : id == Siege.Hask ? HaskVoice
        : id == SilverSight.Sim.Levels.Countdown.Varrick ? VarrickVoice
        : id == Archive.TheChief || id == Summit.Ellery ? ChiefVoice
        : id == Chambers.Leader ? DrayVoice
        : id == Plane.VoiceBehind || id == Retreat.Talker || id == Haven.Stroud ? StroudVoice
        : id == Retreat.Behind || outfit == SilverSight.Sim.Bodies.Outfit.MeridianLook.Name ? CouncillorVoice
        : outfit == SilverSight.Sim.Bodies.Outfit.SparrowMasked.Name || outfit == SilverSight.Sim.Bodies.Outfit.SparrowHooded.Name ? SparrowVoice
        : outfit == SilverSight.Sim.Bodies.Outfit.Yin.Name ? YinVoice
        : outfit == SilverSight.Sim.Bodies.Outfit.Yang.Name ? YangVoice
        : id == Lair.Corvane || id == Lair.CorvaneRiding ? CorvaneVoice
        : SilverSight.Sim.Bodies.Outfit.Find(outfit).Build == SilverSight.Sim.Bodies.BodyBuild.Woman ? Woman
        : OfGuard(speaker);

    /// <summary>Which voice says a spoken line in a level: the speaker's number is a guard's index, or below zero for a civilian (<see cref="People.SpeakerOf"/>).</summary>
    public static string OfSpeaker(Level level, IReadOnlyList<GuardState> guards, int speaker)
    {
        int figure = speaker >= 0 ? (speaker < guards.Count ? guards[speaker].Figure : -1) : -1 - speaker;
        if (figure < 0 || figure >= level.Figures.Count)
        {
            return OfGuard(speaker);
        }

        FigureDef who = level.Figures[figure].Def;
        return OfFigure(who.Id, who.Outfit, speaker);
    }

    /// <summary>
    /// Which voice says one line in a level: the speaker's own, but for a lecture (<see cref="LectureDef"/>), which has one to itself. Whoever
    /// is giving it shouts like any other guard once he is interrupted.
    /// </summary>
    public static string OfLine(Level level, IReadOnlyList<GuardState> guards, in SpokenLine line)
    {
        return SoundDirector.IsLecture(level, line) ? Command.TrainerVoice : OfSpeaker(level, guards, line.Guard);
    }

    /// <summary>A line's words as part of a file name: small letters and digits, everything else an underscore.</summary>
    public static string KeyOf(string text)
    {
        StringBuilder key = new(MostKeyLetters);
        foreach (char c in text)
        {
            if (key.Length >= MostKeyLetters)
            {
                break;
            }

            if (char.IsAsciiLetterOrDigit(c))
            {
                key.Append(char.ToLowerInvariant(c));
            }
            else if (key.Length > 0 && key[^1] != '_')
            {
                key.Append('_');
            }
        }

        return key.ToString().TrimEnd('_');
    }

    /// <summary>The name a line's clip is played by, and its file's name without ".wav".</summary>
    public static string Name(string voice, string text) => $"say_{voice}_{KeyOf(text)}";

    /// <summary>A line as the speech program is given it: spelled as it sounds, where the program would misread what is written on screen.</summary>
    public static string SpokenAs(string text) => text switch
    {
        "Mother fu..." => "Mother fuh.",
        "Damnit..." => "Damn it.",
        "I'm... dying..." => "I'm. Dying.",

        // Left for somebody else to finish: a comma keeps the voice up, where a stop would drop it.
        _ when text.StartsWith("...", StringComparison.Ordinal) => SpokenAs(text[3..]),
        _ when text.EndsWith("...", StringComparison.Ordinal) => text[..^3] + ",",
        _ => text,
    };

    /// <summary>
    /// The longest a line's clip may be, in seconds, before it is taken that the speech program babbled after the words: slow speech,
    /// a lead in and out, and a breath at every stop.
    /// </summary>
    public static float LongestSeconds(string voice, string text) =>
        (0.7f + text.Length / 11f + 0.3f * text.Count(letter => letter is '.' or '!' or '?' or ',' or ':')) * MathF.Max(1f, CastOf(voice).Pace / MathF.Min(1f, CastOf(voice).Pitch));

    /// <summary>
    /// Every line that should have a clip: all the guards' lines in both their voices, and the radio lines
    /// of the missions there are.
    /// </summary>
    public static IReadOnlyList<VoiceLine> AllLines()
    {
        List<VoiceLine> lines = [];
        (string[] Lines, bool Shout)[] said =
        [
            (GuardLines.Curious, false), (GuardLines.Suspicious, false), (GuardLines.Trespass, false), (GuardLines.Spotted, true), (GuardLines.Lost, false),
            (GuardLines.NothingHere, false), (GuardLines.Nothing, false), (GuardLines.Body, true), (GuardLines.HandsUp, false), (GuardLines.LastWords, true),
            (GuardLines.WatchIt, true), (GuardLines.Gunfire, true), (GuardLines.GrenadeSeen, true), (GuardLines.GrenadeOut, true),
            (People.HostageThreat, true), (GuardLines.PinPulled, true), (GuardLines.AlarmDead, false), (GuardLines.AlarmGivenUp, false),
        ];
        foreach (string voice in Guards)
        {
            foreach ((string[] group, bool shout) in said)
            {
                foreach (string text in group)
                {
                    lines.Add(new VoiceLine(voice, text, shout));
                }
            }

            foreach (string[] chat in GuardLines.Chats)
            {
                foreach (string text in chat)
                {
                    lines.Add(new VoiceLine(voice, text, false));
                }
            }
        }

        // The women among the guards say what the men say, in the women's voice.
        foreach ((string[] group, bool shout) in said)
        {
            foreach (string text in group)
            {
                lines.Add(new VoiceLine(Woman, text, shout));
            }
        }

        foreach (string text in GuardLines.Chats.SelectMany(chat => chat).Distinct())
        {
            lines.Add(new VoiceLine(Woman, text, false));
        }

        // Every level's radio lines; the same words said twice are one clip.
        ObjectiveDef[] old = HalcyonRig.Build(out _, RigGuards.All).Mission?.Objectives ?? [], platform = PlatformRig.Build().Mission?.Objectives ?? [];
        ObjectiveDef[] barracks = [.. Barracks.Build().Mission?.Objectives ?? [], .. Train.Build().Mission?.Objectives ?? [], .. Vienna.Build().Mission?.Objectives ?? [], .. Safehouse.Build().Mission?.Objectives ?? []];
        foreach (ObjectiveDef objective in (ObjectiveDef[])[.. old, .. platform, .. barracks, .. Embassy.Build().Mission?.Objectives ?? [], .. Archive.Build().Mission?.Objectives ?? []])
        {
            if (objective.Radio is string radio && !lines.Exists(line => line.Voice == Radio && KeyOf(line.Text) == KeyOf(radio)))
            {
                lines.Add(new VoiceLine(Radio, radio, false));
            }
        }

        AddSmallTalk(lines, Embassy.Build());
        AddSmallTalk(lines, Archive.Build());
        AddRadio(lines, Jungle.Build());
        AddHandlerLines(lines, Tower.Build());
        AddRadio(lines, Prison.Build());
        AddSmallTalk(lines, Prison.Build());
        AddHandlerLines(lines, Summit.Build());
        AddRadio(lines, Summit.Build());
        AddSmallTalk(lines, Summit.Build());
        AddHandlerLines(lines, Shipyard.Build());
        AddHandlerLines(lines, Caves.Build());
        AddHandlerLines(lines, Freighter.Build());
        AddHandlerLines(lines, Lair.Build());
        AddRideAndDuel(lines, Lair.Build());
        AddHandlerLines(lines, SilverSight.Sim.Levels.Countdown.Build());
        AddLoudspeaker(lines, SilverSight.Sim.Levels.Countdown.Build());
        lines.Add(new VoiceLine(ChiefRadio, SilverSight.Sim.Levels.Countdown.ElleryLine, false));

        // Both ways Varrick may end have their radio line, so that changing Countdown.VarrickEnd needs no new clip.
        foreach (ReckoningMeans means in Enum.GetValues<ReckoningMeans>())
        {
            string ends = SilverSight.Sim.Levels.Countdown.VarrickEnds(means).Radio;
            if (!lines.Exists(line => line.Voice == Radio && KeyOf(line.Text) == KeyOf(ends)))
            {
                lines.Add(new VoiceLine(Radio, ends, false));
            }
        }
        AddHandlerLines(lines, Workshop.Build());
        AddHandlerLines(lines, Siege.Build());
        AddHeld(lines, Siege.Build());
        AddHandlerLines(lines, Streets.Build());
        AddHandlerLines(lines, Raid.Build());
        AddHeld(lines, Raid.Build());
        AddLiftBeamsAndCall(lines, Raid.Build());
        AddHandlerLines(lines, Chambers.Build());
        AddHeld(lines, Chambers.Build());
        AddLoudspeaker(lines, Chambers.Build());
        AddStandoff(lines, Chambers.Build());
        AddHandlerLines(lines, Subway.Build());
        AddHeld(lines, Subway.Build());
        AddHandlerLines(lines, Trial.Build());
        AddCourse(lines, Trial.Build());
        AddHandlerLines(lines, Quarry.Build());
        AddHeld(lines, Quarry.Build());
        AddHandlerLines(lines, Mansion.Build());
        AddHeld(lines, Mansion.Build());
        AddHandlerLines(lines, Underworks.Build());
        AddHeld(lines, Underworks.Build());
        AddRideAndDuel(lines, Underworks.Build());
        AddHandlerLines(lines, Airport.Build());
        AddHeld(lines, Airport.Build());
        AddCustomsAndHunt(lines, Airport.Build());
        AddSmallTalk(lines, Airport.Build());
        AddHandlerLines(lines, Plane.Build(out _, grenade: true));
        AddHeld(lines, Plane.Build(out _, grenade: true));
        lines.AddRange(Plane.LastWords.Select(line => new VoiceLine(StroudVoice, line.Text, false)));
        AddHandlerLines(lines, Retreat.Build());
        AddHeld(lines, Retreat.Build());
        AddOffer(lines, Retreat.Build());
        AddHandlerLines(lines, Escape.Build());
        AddHeld(lines, Escape.Build());
        AddHandlerLines(lines, Fortress.Build());
        AddHeld(lines, Fortress.Build());
        AddHandlerLines(lines, Surface.Build());
        AddHeld(lines, Surface.Build());
        AddHandlerLines(lines, Haven.Build());
        AddHeld(lines, Haven.Build());
        AddLoudspeaker(lines, Haven.Build());
        AddCaptureAndPartner(lines, Haven.Build());
        AddHandlerLines(lines, Rescue.Build());
        AddHeld(lines, Rescue.Build());
        AddHandlerLines(lines, Carrier.Build());
        AddHeld(lines, Carrier.Build());
        AddCaptureAndPartner(lines, Carrier.Build());
        AddSmallTalk(lines, Carrier.Build());
        AddHandlerLines(lines, Factory.Build());
        AddHeld(lines, Factory.Build());
        AddOverheard(lines, Factory.Build());
        AddHandlerLines(lines, Command.Build());
        AddHeld(lines, Command.Build());
        lines.AddRange((Command.Build().Mission?.Lecture?.Said ?? []).Select(said => new VoiceLine(Command.TrainerVoice, said.Text, true)));
        AddSmallTalk(lines, Workshop.Build());
        AddTwins(lines, Ballroom.Twins);

        // The ending (R36): every line any version of its three scenes can say.
        foreach (SilverSight.Game.Screens.EndingLine line in SilverSight.Game.Screens.EndingScript.EveryLine())
        {
            lines.Add(new VoiceLine(line.Voice, line.Text, false));
        }

        return lines;
    }

    /// <summary>What whoever rides alongside says on a mission's ride, and what its duellist says, each in that figure's own voice.</summary>
    private static void AddRideAndDuel(List<VoiceLine> lines, LevelDef level)
    {
        void Add(string? who, IEnumerable<string> said)
        {
            int figure = level.Figures.ToList().FindIndex(candidate => candidate.Id == who);
            if (figure < 0)
            {
                return;
            }

            string voice = OfFigure(level.Figures[figure].Id, level.Figures[figure].Outfit, People.SpeakerOf(figure));
            foreach (string text in said)
            {
                if (text.Length > 0 && !lines.Exists(line => line.Voice == voice && KeyOf(line.Text) == KeyOf(text)))
                {
                    lines.Add(new VoiceLine(voice, text, false));
                }
            }
        }

        if (level.Mission?.Ride is RideDef ride)
        {
            Add(ride.Speaker, ride.Lines.Select(line => line.Text).Append(ride.ShotLine));
        }

        if (level.Mission?.Duel is DuelDef duel)
        {
            Add(duel.Who, [duel.BeginLine, duel.BeatenLine, duel.SparedLine]);
        }
    }

    /// <summary>
    /// What a level's loudspeakers say (<see cref="TannoyDef"/>) and what is said in somebody's staged end
    /// (<see cref="ReckoningDef"/>), each in the voice of the figure who says it; and what the place's own
    /// voice says of its clocks.
    /// </summary>
    private static void AddLoudspeaker(List<VoiceLine> lines, LevelDef level)
    {
        void Add(string who, IEnumerable<string> said)
        {
            int figure = level.Figures.ToList().FindIndex(one => one.Id == who);
            if (figure < 0)
            {
                return;
            }

            string voice = OfFigure(who, level.Figures[figure].Outfit, People.SpeakerOf(figure));
            foreach (string text in said)
            {
                if (!lines.Exists(line => line.Voice == voice && KeyOf(line.Text) == KeyOf(text)))
                {
                    lines.Add(new VoiceLine(voice, text, false));
                }
            }
        }

        if (level.Mission?.Tannoy is TannoyDef tannoy)
        {
            Add(tannoy.Who, tannoy.Sets.SelectMany(set => set.Lines));
            Add(tannoy.Who, (level.Mission?.Clocks ?? []).Select(clock => clock.Taunt).Where(taunt => taunt.Length > 0));
        }

        if (level.Mission?.Reckoning is ReckoningDef reckoning)
        {
            Add(reckoning.Who, reckoning.Lines.Select(line => line.Text));
        }

        // What the place's own voice says of its clocks (ClockDef.StartSay), at every clearance.
        foreach (string text in (level.Mission?.Clocks ?? []).SelectMany(clock => clock.SpokenLines()))
        {
            if (!lines.Exists(line => line.Voice == BaseVoice && KeyOf(line.Text) == KeyOf(text)))
            {
                lines.Add(new VoiceLine(BaseVoice, text, false));
            }
        }
    }

    /// <summary>
    /// The radio lines of a mission whose radio is not the usual handler's (<see cref="MissionDef.RadioVoice"/>),
    /// and the line its staged end is said in.
    /// </summary>
    private static void AddRadio(List<VoiceLine> lines, LevelDef level)
    {
        string voice = level.Mission?.RadioVoice ?? Radio;
        IEnumerable<string?> said = (level.Mission?.Objectives ?? []).Select(objective => objective.Radio).Append(level.Mission?.Finale?.Line);
        foreach (string? text in said)
        {
            if (text is { Length: > 0 } && !lines.Exists(line => line.Voice == voice && KeyOf(line.Text) == KeyOf(text)))
            {
                lines.Add(new VoiceLine(voice, text, false));
            }
        }
    }

    /// <summary>
    /// A level's radio lines in the voice of whoever is on its radio: what is said as objectives are
    /// done, and what is said as you come to places and people go down.
    /// </summary>
    private static void AddHandlerLines(List<VoiceLine> lines, LevelDef level)
    {
        string voice = RadioOf(level.Mission);
        IEnumerable<string> said = (level.Mission?.Objectives ?? []).Select(objective => objective.Radio ?? string.Empty).Where(text => SpokenBy(level.Mission, text) is null)
            .Concat((level.Mission?.Cues ?? []).Where(cue => !cue.Seen && cue.Voice is null).Select(cue => cue.Line))
            .Concat(level.Mission?.Plug is PlugDef plug ? [plug.Begins, plug.PatrolComes, plug.TooFar, .. plug.Pulled] : [])
            .Append(level.Mission?.Reception?.UnwarnedRadio ?? string.Empty).Append(level.Mission?.Reception?.ReadyRadio ?? string.Empty);
        foreach (string text in said)
        {
            if (text.Length > 0 && !lines.Exists(line => line.Voice == voice && KeyOf(line.Text) == KeyOf(text)))
            {
                lines.Add(new VoiceLine(voice, text, false));
            }
        }
    }

    /// <summary>
    /// What whoever is on the radio says of a lift they are working and of beams they are holding off, and
    /// what a man making a call says into his, in every man's voice.
    /// </summary>
    private static void AddLiftBeamsAndCall(List<VoiceLine> lines, LevelDef level)
    {
        MissionDef? mission = level.Mission;
        IEnumerable<string> said = (mission?.Lift?.Stops ?? []).SelectMany(stop => (string[])[stop.WarningRadio, stop.LeavingRadio]);
        said = mission?.Beams is BeamsDef beams ? said.Concat([beams.OffRadio, beams.AgainRadio, beams.WarnRadio, beams.LostRadio]) : said;
        lines.AddRange(said.Where(text => text.Length > 0).Distinct().Select(text => new VoiceLine(RadioOf(mission), text, false)));
        foreach (string voice in Guards)
        {
            lines.AddRange((mission?.Call?.Lines ?? []).Select(text => new VoiceLine(voice, text, false)));
        }
    }

    /// <summary>What whoever set a string of tests says of each of them (<see cref="CourseDef"/>), on the radio.</summary>
    private static void AddCourse(List<VoiceLine> lines, LevelDef level) =>
        lines.AddRange((level.Mission?.Course?.Lines ?? []).Select(text => new VoiceLine(RadioOf(level.Mission), text, false)));

    /// <summary>What is said in a stand-off (<see cref="StandoffDef"/>): on the radio, and by the leader over the hall's loudspeakers.</summary>
    private static void AddStandoff(List<VoiceLine> lines, LevelDef level)
    {
        if (level.Mission?.Standoff is not StandoffDef standoff)
        {
            return;
        }

        string[] radio = [standoff.OrdersLine, standoff.RowsLine, .. standoff.CountLines], his = [standoff.WarningLine, standoff.EndedLine, standoff.DarkLine];
        lines.AddRange(radio.Where(text => text.Length > 0).Select(text => new VoiceLine(RadioOf(level.Mission), text, false)));
        lines.AddRange(his.Where(text => text.Length > 0).Select(text => new VoiceLine(OfFigure(standoff.Leader, string.Empty, 0), text, false)));
    }

    /// <summary>What is said to a player who has been taken and is made an offer (<see cref="OfferDef"/>), each line in the voice of the figure who says it, or of whoever is on the radio.</summary>
    private static void AddOffer(List<VoiceLine> lines, LevelDef level)
    {
        if (level.Mission?.Taken is not { Offer: OfferDef offer } taken)
        {
            return;
        }

        foreach (TakenLine line in (TakenLine[])[.. taken.Lines, new TakenLine(0f, offer.Waiting) { Who = offer.Who }, .. offer.Then])
        {
            string voice = line.InEar ? RadioOf(level.Mission) : OfFigure(line.Who ?? taken.Speaker, string.Empty, 0);
            if (!line.Seen && line.Text.Length > 0 && !lines.Exists(one => one.Voice == voice && KeyOf(one.Text) == KeyOf(line.Text)))
            {
                lines.Add(new VoiceLine(voice, line.Text, false));
            }
        }
    }

    /// <summary>What people are overheard saying to each other through the long microphone (<see cref="ListenDef.Said"/>), each in their own voice.</summary>
    private static void AddOverheard(List<VoiceLine> lines, LevelDef level)
    {
        foreach (HeardLine said in (level.Mission?.Listening ?? []).SelectMany(talk => talk.Said))
        {
            if (!lines.Exists(line => line.Voice == said.Voice && KeyOf(line.Text) == KeyOf(said.Text)))
            {
                lines.Add(new VoiceLine(said.Voice, said.Text, false));
            }
        }
    }

    /// <summary>What anybody held says on being freed, in their own voice; and what is picked up on the radio in somebody else's (<see cref="RadioCueDef.Voice"/>).</summary>
    private static void AddHeld(List<VoiceLine> lines, LevelDef level)
    {
        for (int figure = 0; figure < level.Figures.Count; figure++)
        {
            if (level.Figures[figure] is { Held.Says: { Length: > 0 } said } who)
            {
                // The councillor says the same two words in EMBASSY as here: one voice, one clip.
                string voice = OfFigure(who.Id, who.Outfit, People.SpeakerOf(figure));
                if (!lines.Exists(line => line.Voice == voice && KeyOf(line.Text) == KeyOf(said)))
                {
                    lines.Add(new VoiceLine(voice, said, false));
                }
            }
        }

        foreach (string asked in level.Mission?.Asked?.Lines ?? [])
        {
            string asker = level.Mission!.Asked!.Voice;
            if (!lines.Exists(line => line.Voice == asker && KeyOf(line.Text) == KeyOf(asked)))
            {
                lines.Add(new VoiceLine(asker, asked, false));
            }
        }

        foreach (RadioCueDef cue in level.Mission?.Cues ?? [])
        {
            // One line may be said at one time on one clearance and at another on the next: it is still one clip.
            if (cue.Voice is string voice && !lines.Exists(line => line.Voice == voice && line.Text == cue.Line))
            {
                lines.Add(new VoiceLine(voice, cue.Line, false));
            }
        }
    }

    /// <summary>
    /// A level's small talk, each line in the voice of each person who may say it, and what anyone says
    /// as they hand something over or speak up for the player.
    /// </summary>
    private static void AddSmallTalk(List<VoiceLine> lines, LevelDef level)
    {
        void Add(string voice, string text)
        {
            if (!lines.Exists(line => line.Voice == voice && KeyOf(line.Text) == KeyOf(text)))
            {
                lines.Add(new VoiceLine(voice, text, false));
            }
        }

        for (int figure = 0; figure < level.Figures.Count; figure++)
        {
            FigureDef who = level.Figures[figure];
            string voice = OfFigure(who.Id, who.Outfit, People.SpeakerOf(figure));
            foreach (SmallTalkDef talk in level.Mission?.SmallTalk ?? [])
            {
                foreach (string text in Array.IndexOf(talk.Who, who.Id) >= 0 ? talk.Lines : [])
                {
                    Add(voice, text);
                }
            }

            foreach (HandoverDef handover in level.Mission?.Handovers ?? [])
            {
                if (handover.Who == who.Id)
                {
                    Add(voice, handover.Line);
                    if (handover.Then.Length > 0)
                    {
                        Add(voice, handover.Then);
                    }
                }
            }

            if (level.Mission?.Escort is { VouchWords.Length: > 0 } escort && escort.Voucher == who.Id)
            {
                Add(voice, escort.VouchWords);
            }

            // What someone says as they set off for the way out by themselves (WORKSHOP's Quill).
            foreach (LeaverDef leaver in level.Mission?.Leavers ?? [])
            {
                if (leaver.Who == who.Id && leaver.Line.Length > 0)
                {
                    Add(voice, leaver.Line);
                }
            }
        }
    }

    /// <summary>The <c>assets/voices</c> folder: the repository's while developing, else beside the program. Null if there is none.</summary>
    public static string? FindFolder()
    {
        DirectoryInfo? folder = new(AppContext.BaseDirectory);
        while (folder is not null)
        {
            if (File.Exists(Path.Combine(folder.FullName, "SilverSight.sln")))
            {
                string inRepo = Path.Combine(folder.FullName, "assets", "voices");
                return Directory.Exists(inRepo) ? inRepo : null;
            }

            folder = folder.Parent;
        }

        string besideExe = Path.Combine(AppContext.BaseDirectory, "assets", "voices");
        return Directory.Exists(besideExe) ? besideExe : null;
    }

    /// <summary>
    /// Turns a speech program's clean output into a clip: silence trimmed off both ends, the lows and highs
    /// rolled off, driven a little (more for a shout, and hard with static for the radio), brought up to a
    /// set level, and halved in rate.
    /// </summary>
    /// <param name="raw">The speech, mono.</param>
    /// <param name="rate">Its samples a second.</param>
    /// <param name="shout">Spoken as a shout.</param>
    /// <param name="radio">Heard over a radio.</param>
    /// <param name="outRate">The clip's samples a second.</param>
    /// <param name="pitch">Moves the pitch: 1 leaves it, 1.1 is higher and quicker, 0.93 lower and slower.</param>
    public static short[] Treat(short[] raw, int rate, bool shout, bool radio, out int outRate, float pitch = 1f)
    {
        // Pitch first: the same speech read out faster or slower, which is how one speaker becomes two.
        if (MathF.Abs(pitch - 1f) > 0.005f && raw.Length > 1)
        {
            short[] moved = new short[(int)(raw.Length / pitch)];
            for (int i = 0; i < moved.Length; i++)
            {
                float at = i * pitch;
                int whole = Math.Min((int)at, raw.Length - 2);
                moved[i] = (short)(raw[whole] + (raw[whole + 1] - raw[whole]) * (at - whole));
            }

            raw = moved;
        }

        // Trim to where there is sound, with a breath of room either side.
        const int quiet = 500;
        int first = 0, last = raw.Length - 1;
        while (first < raw.Length && Math.Abs((int)raw[first]) < quiet)
        {
            first++;
        }

        while (last > first && Math.Abs((int)raw[last]) < quiet)
        {
            last--;
        }

        int pad = rate / 50;
        first = Math.Max(0, first - pad);
        last = Math.Min(raw.Length - 1, last + pad * 3);
        int length = Math.Max(0, last - first + 1);

        // A small speaker: nothing much under the low cut or over the high one.
        float lowCut = radio ? 420f : 170f, highCut = radio ? 2400f : 3400f;
        float lowBlend = 1f - MathF.Exp(-MathF.Tau * lowCut / rate), highBlend = 1f - MathF.Exp(-MathF.Tau * highCut / rate);

        // Driven only a little. The first clips were driven hard and brought up to full level, and Gavin
        // found them "super loud" and flat: hard drive squashes what rise and fall a voice has.
        float drive = radio ? 2.2f : shout ? 1.1f : 0.5f;
        float[] mix = new float[length];
        float low = 0f, high1 = 0f, high2 = 0f, peak = 1e-6f;
        double squares = 0;
        uint noise = 0x2545F491;
        for (int i = 0; i < length; i++)
        {
            float sample = raw[first + i] / 32768f;
            low += (sample - low) * lowBlend;
            high1 += (sample - low - high1) * highBlend;
            high2 += (high1 - high2) * highBlend;
            float driven = MathF.Tanh(high2 * drive * 3f);
            if (radio)
            {
                // Static under the words, and a carrier's faint whine.
                noise = noise * 1664525u + 1013904223u;
                driven += ((noise >> 8) / 8388608f - 1f) * 0.035f + MathF.Sin(MathF.Tau * 1900f * i / rate) * 0.01f;
            }

            mix[i] = driven;
            peak = MathF.Max(peak, MathF.Abs(driven));
            squares += driven * driven;
        }

        // Half the rate: every other sample, after the roll-off above has taken out what would fold back.
        int step = Math.Max(1, rate / ClipRate);
        outRate = rate / step;
        short[] clip = new short[length / step];

        // Brought to a set loudness, not a set peak: talk as loud as the murmur it replaces, a shout louder.
        float loudness = MathF.Sqrt((float)(squares / Math.Max(1, length)));
        float wanted = radio ? RadioLevel : shout ? ShoutLevel : TalkLevel;
        float gain = MathF.Min(wanted / MathF.Max(loudness, 1e-6f), 0.9f / peak);
        int fade = Math.Max(1, outRate / 100);
        for (int i = 0; i < clip.Length; i++)
        {
            float edge = MathF.Min(1f, MathF.Min(i, clip.Length - 1 - i) / (float)fade);
            clip[i] = (short)Math.Clamp(mix[i * step] * gain * edge * short.MaxValue, short.MinValue, short.MaxValue);
        }

        return clip;
    }
}
