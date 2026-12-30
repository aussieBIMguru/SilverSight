using System.Numerics;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What there is to do (ACT2 section 2), what is worked to do it, and what is said.
public static partial class Chambers
{
    /// <summary>The panel by the crisis room's door, the main breaker, and the copying machine upstairs.</summary>
    public const string Panel = "crisis.panel", Breaker = "breaker", Copier = "records.copier";

    /// <summary>What is wanted from the supplies room, and the broadcasters' tape.</summary>
    public const string Goggles = "chambers.night_vision_goggles", Rifle = "supplies.longacre", Tape = "chambers.broadcast_tape";

    /// <summary>The hidden evidence: the records room's sign-out sheet.</summary>
    public const string SignOut = "chambers.sign-out_sheet";

    /// <summary>What the player is given when the screens go out on the count.</summary>
    public const string Shot = "chambers.shot";

    /// <summary>The leader of the men who have taken the hall, and the television camera's lens.</summary>
    public const string Leader = "leader";

    /// <inheritdoc cref="Leader"/>
    public static readonly Vector3 Lens = new(1.2f, 1.62f, 8.9f);

    /// <summary>The voice that corrects him.</summary>
    public const string StroudVoice = "sr";

    /// <summary>The leader's own voice, as his loudspeakers give it.</summary>
    public const string DrayRadio = "dy";

    /// <summary>Seconds of holding Use on the crisis room's panel, the breaker and the copying machine. First guesses.</summary>
    public const float PanelSeconds = 6f, BreakerSeconds = 2f, CopierSeconds = 3f;

    private static void BuildDevices(LevelBuilder b)
    {
        Works(Panel, CrossMiddle, new Vector3(1.6f, BaseY + 1.4f, 26.46f), PanelSeconds, "HACK THE DOOR PANEL", "OPEN", "THE CRISIS ROOM IS OPEN");
        Works(Breaker, SwitchRoom, new Vector3(17.94f, BaseY + 1.4f, 14f), BreakerSeconds, "PULL THE MAIN BREAKER", "OFF", "THE MAIN BREAKER IS OUT", Goggles);
        Works(Copier, Records, new Vector3(-2f, UpperY + 1f, 49.2f), CopierSeconds, "STOP THE COPYING MACHINE", "STOPPED", "THE COPYING HAS STOPPED");
        b.Item(Goggles, Supplies, new Vector3(-17f, BaseY + 0.92f, 12.4f), ItemKind.Quest);
        b.Weapon(Rifle, Supplies, new Vector3(-17f, BaseY + 0.92f, 14f), "longacre_s");
        b.Weapon("supplies.crimson", Supplies, new Vector3(-17f, BaseY + 0.92f, 15.6f), "crimson8_s");
        b.Weapon("supplies.crimson.2", Supplies, new Vector3(-17f, BaseY + 0.92f, 16.4f), "crimson8_s");
        b.Weapon("lounge.crimson", DelegatesLounge, new Vector3(34f, UpperY + 1.12f, 40.5f), Pistol);
        b.Item("supplies.vest", Supplies, new Vector3(-13f, BaseY, 17f), ItemKind.Armour);
        b.Item(Tape, Booth, new Vector3(8.8f, UpperY + 0.9f, 34.8f), ItemKind.Quest);
        b.Item(SignOut, Records, new Vector3(2.4f, UpperY + 0.9f, 44f), ItemKind.Quest);
        b.Button("alarm.kitchen", Kitchen, new Vector3(-34.17f, GroundY + 1.3f, 36f), ButtonAction.Alarm, "button_hurt");
        b.Button("alarm.below", CrossEast, new Vector3(21f, BaseY + 1.3f, 26.47f), ButtonAction.Alarm, "button_hurt");

        // The glass of the two screens: what is shot at.
        foreach ((string id, float x) in (ReadOnlySpan<(string, float)>)[(LeftScreen, -ScreenX), (RightScreen, ScreenX)])
        {
            b.Glass(id, Stage, new Vector3(x - ScreenWide / 2f, ScreenY - ScreenWide * 9f / 32f, ScreenZ + 0.08f), new Vector3(x + ScreenWide / 2f, ScreenY + ScreenWide * 9f / 32f, ScreenZ + 0.12f));
        }

        void Works(string id, string room, Vector3 at, float seconds, string prompt, string state, string done, string? wants = null) => b.Device(new DeviceDef
        {
            Id = id, Room = room, Position = at, Kind = DeviceKind.Recorder, UseSeconds = seconds, Needed = true, Armoured = true, Says = new DeviceWords(prompt, state, done), Wants = wants, WantsPrompt = wants is null ? string.Empty : "FIND THE GOGGLES FIRST",
        });
    }

    private const float ScreenX = 7.3f, ScreenY = 7.9f, ScreenZ = 0.95f, ScreenWide = 5f;

    private static StandoffDef TheHall() => new([Hall, Stage], [WestWing, EastWing, WestEntry, EastEntry], Leader)
    {
        Watchers = Snipers,
        Rows = RowMen,
        Captors = [Leader, .. StageMen],
        Hostages = Hostages,
        Bystanders = CameraCrew,
        Seized = Hostages[1],
        Line = [-17f, 11.2f, 17f, 15.4f],
        TooNear = [-19f, -1f, 19f, 11.2f],
        PlayersScreen = LeftScreen,
        MarksmansScreen = RightScreen,
        PlayersLamp = LeftGlow,
        MarksmansLamp = RightGlow,
        MarksmanAt = new Vector3(18f, 9f, 30f),
        Token = Shot,
        Doors = [new Vector2(-9f, -0.2f), new Vector2(9f, -0.2f)],
        DoorsY = StageY,
        WarningLine = "That's close enough. Any closer, and the world loses that little more stability, and Meridian's grasp tightens around the world.",
        EndedLine = "Negotiations have ended.",
        DarkLine = "Night vision, everyone! Don't let them escape!",
        OrdersLine = "Keep still. We have a line on the right-hand screen. You take the left. On my count.",
        RowsLine = "Not yet. There are still men in the rows.",
        DoorMessage = "NOT YET: SNIPERS ON THE HALL",
    };

    private static readonly RadioCueDef[] Cues =
    [
        new("Through the kitchens, left up the passage, and down. Keep out of the hall: they have rifles over it.") { Rooms = [Street], NotBefore = 2.5f },
        new("Those carved doors are the hall. Leave them be until I say.") { Rooms = [WestPassage] },
        new("The crisis room is in the middle. The panel by its door will take you a few seconds.") { Rooms = [CrossWest] },
        new("Their stores are on the left, and the building's switches on the right.") { Rooms = [CrisisRoom] },
        new("A copying machine, in the middle of all this. Somebody came for those files.") { Rooms = [Records] },
        new("Rifles in both wings, watching the floor. Quietly now. The stage can hear you.") { Rooms = [BackGallery, WestEntry, EastEntry], UnlessDone = "snipers" },
        new("Take the men in the rows first. Keep down, and keep it quiet.") { Rooms = [Hall], NotBefore = 60f, UnlessDone = "rows" },
        // He says it, and is put right, on the stair up: heard together or the second of them means nothing.
        new("The Secretary-General would like to know who they are listening to.") { Rooms = [EastLanding], Voice = DrayRadio, Caption = "DRAY" },
        new("'Whom', Secretary-General. To whom are they listening. Mister Dray, do get on.") { Rooms = [EastLanding, StairTop, DelegatesLounge], Voice = StroudVoice, Caption = "VOICE" },
        // The wings are clear, and he breaks in on the player's own radio (Gavin, 28 Dec 2026). They change channel, or he would hear the count.
        new("'You and I', surely. We have been listening for months.") { WhenDone = "snipers", Voice = StroudVoice, Caption = "VOICE", CutsIn = true },
        new("Enough fooling around. Come and face us directly, so that we may negotiate terms.") { WhenDone = "snipers", Voice = StroudVoice, Caption = "VOICE" },
        new("Off this channel. Use the spare. Down by the west stair, and in by the carved doors.") { WhenDone = "snipers" },
    ];

    private static MissionDef Mission() => new("Chambers")
    {
        Place = "The United Nations, New York",
        When = "2210 hours",
        Agent = "EAGLET",
        SignedBy = "E. Hask",
        SignedAs = "Chief",
        Briefing =
        [
            "The General Assembly has been taken in the middle of a sitting. The man on every television in the world calls himself Lucan Dray. He has the Secretary-General and five others on their knees, and he says he is waiting for an answer.",
            "He is watched from the galleries and lit by his own screens. Nobody can go near that hall while the lights are on. So put them out.",
            "Go in by the kitchens. Keep out of the hall until the galleries are ours. You will know its doors: they are the only beautiful thing in the building.",
        ],
        Notes =
        [
            new DossierNote("quill", "There are night vision goggles in the crisis room's stores, with a Longacre that whispers. I would have sent mine but Pemberton sat on them. G to pull them down. Do not look at a lamp."),
            new DossierNote("marsh", "If one of them sees you in there you have a few seconds before he says so. Use them. O."),
        ],
        Loadout = [new LoadoutItem("crimson8"), new LoadoutItem("knife", 2)],
        TargetSeconds = 300f,
        Goggles = new GogglesDef { Item = Goggles },
        PowerCuts = [new PowerCutDef("building") { After = "power", Keeps = [LeftGlow, RightGlow], Message = "THE LIGHTS ARE OUT" }],
        Feed = new LiveFeedDef(Lens, Leader)
        {
            Screens =
            [
                new LiveScreenDef("feed.w", Stage, new Vector3(-ScreenX, ScreenY, ScreenZ), Vector2.UnitY, ScreenWide) { Pane = LeftScreen },
                new LiveScreenDef("feed.e", Stage, new Vector3(ScreenX, ScreenY, ScreenZ), Vector2.UnitY, ScreenWide) { Pane = RightScreen },
                new LiveScreenDef("feed.crisis", CrisisRoom, new Vector3(0f, BaseY + 2f, 10.36f), Vector2.UnitY, 3.4f) { DiesWith = "building" },
            ],
        },
        Standoff = TheHall(),
        RadioTakesTurns = true,
        SafeRooms = [BackstageWest, BackstageEast],
        NearestSafeRoom = true,
        AlarmSeconds = 45f,
        FullMusicFrom = "shot",
        BadgesNotOffered = [BadgeKind.NeverSeen],
        Parties = [new PartyDef(TorchParty) { After = "power", AfterSeconds = 4f, Call = "SOMEBODY IS COMING WITH A TORCH" }],
        Unlocks =
        [
            new UnlockDef("crisis", CrisisDoor, BaseY) { Opens = true },
            new UnlockDef("power", StairDoor, BaseY) { Message = "THE ELECTRIC LOCKS HAVE LET GO" },
            new UnlockDef("power", WestTopDoor, UpperY),
            new UnlockDef("power", FoyerDoorWest, GroundY),
            new UnlockDef("power", FoyerDoorEast, GroundY),
        ],
        Tannoy = new TannoyDef(Leader)
        {
            FirstSeconds = 16f, EverySeconds = 26f, Until = "rows",
            Sets =
            [
                new TannoySet(
                [
                    "People of the world. My name is Lucan Dray, and I have your attention.",
                    "Look into the lens, Secretary-General. Tell them how patient I have been.",
                    "I asked a simple question an hour ago. I am still waiting for a simple answer.",
                    "One hundred and fifty countries, and not one of them has thought to telephone.",
                ]),
                new TannoySet(
                [
                    "It is only the lights. Nobody move. We are still on the air.",
                    "You see? They would sooner sit in the dark than speak to me.",
                    "Somebody go and see to that switch. I am losing my good side.",
                ]) { After = "power" },
            ],
        },
        Cues = Cues,
        Objectives =
        [
            new ObjectiveDef("crisis", ObjectiveKind.Use, "Get into the crisis room") { Targets = [Panel], Radio = "You're in. Mind the men inside." },
            new ObjectiveDef("supplies", ObjectiveKind.Collect, "Find the goggles and the rifle") { Targets = [Goggles, Rifle] },
            new ObjectiveDef("staff", ObjectiveKind.Rescue, "Free the staff held in the basement") { Targets = Staff, From = FromSecret, Radio = "That's all of them down there. Thank you." },
            new ObjectiveDef("power", ObjectiveKind.Use, "Cut the power") { Targets = [Breaker], Radio = "Dark as a pocket. The east stair is open. All the way up." },
            new ObjectiveDef("records", ObjectiveKind.Use, "Stop the records being copied") { Targets = [Copier], From = FromSecret, Radio = "Every country's plans for an epidemic. Why would anybody want those?" },
            new ObjectiveDef("tape", ObjectiveKind.Collect, "Take the broadcasters' tape") { Targets = [Tape], From = FromCovert },
            new ObjectiveDef("snipers", ObjectiveKind.Eliminate, "Take out the snipers over the hall") { Targets = Snipers, After = "power", DownWillDo = true, Radio = "The galleries are ours. Now, you and me are going down by the west" },
            new ObjectiveDef("rows", ObjectiveKind.Eliminate, "Clear the men from the rows") { Targets = RowMen, After = "snipers", DownWillDo = true, Radio = "That's the last of them. Down to the front." },
            new ObjectiveDef("shot", ObjectiveKind.Collect, "Shoot out the left-hand screen on the count") { Targets = [Shot], After = "rows", Radio = "Good shot. They're running!" },
            new ObjectiveDef("alarm", ObjectiveKind.Avoid, "Raise no alarm before the screens go") { Rule = AvoidRule.Alarm, Until = "shot", From = FromCovert },
            new ObjectiveDef("hostages", ObjectiveKind.Rescue, "Free the hostages") { Targets = Hostages, Allowed = [2, 1, 0], Radio = "They're out. All that can be." },
            new ObjectiveDef("leader", ObjectiveKind.Eliminate, "Stop Lucan Dray") { Targets = [Leader], After = "shot", DownWillDo = true },
            new ObjectiveDef("out", ObjectiveKind.Escape, "Leave by the great doors") { Targets = [Foyer], After = "shot" },
        ],
    };
}