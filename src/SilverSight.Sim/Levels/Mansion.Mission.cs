using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What there is to do at the house, what is worked to do it, and who says what about it.
public static partial class Mansion
{
    /// <summary>The switch the alarms and the wired floor run on, the cameras' box beside it, and the long table's photograph.</summary>
    public const string Alarms = "security.alarms", CameraBox = "security.box", TableSpot = "table.spot", TablePhoto = "mansion.table_photograph";

    /// <summary>The item the mission is remembered for: reports from somebody a long way inside.</summary>
    public const string InsiderFile = "mansion.insider_file";

    /// <summary>The hidden evidence: the card from the low chair's place.</summary>
    public const string PlaceCard = "mansion.place_card";

    /// <summary>The cards for the security room and the study, each by a sleeper's bed.</summary>
    public const string SecurityCard = "card.north", StudyCard = "card.east";

    /// <summary>What tipping the bust's head gives, and the three pieces of intelligence.</summary>
    public const string WayOpen = "mansion.way_open";

    /// <inheritdoc cref="WayOpen"/>
    public static IReadOnlyList<string> Intel { get; } = ["mansion.guest_list", "mansion.shipping_order", "mansion.meeting_minutes"];

    /// <summary>Seconds of holding Use to shut the alarms off, and to photograph the table. First guesses.</summary>
    public const float AlarmsSeconds = 4f, PhotographSeconds = 3f;

    private const string Cliche = "Oh, for heaven's sake. A bust, next to a bookcase? Tip its head back. It is always the head.";

    private static void BuildDevices(LevelBuilder b)
    {
        b.Device(new DeviceDef
        {
            Id = Alarms, Room = Security, Position = new Vector3(43.08f, UpperY + 1.3f, 4f), Kind = DeviceKind.Recorder, UseSeconds = AlarmsSeconds, Needed = true, Armoured = true,
            Says = new DeviceWords("SHUT OFF THE ALARMS", "OFF", "THE HOUSE'S ALARMS AND FLOOR ARE OFF"),
        });
        b.Device(new DeviceDef { Id = CameraBox, Room = Security, Position = new Vector3(43.08f, UpperY + 1.3f, 8f), Kind = DeviceKind.BreakerBox, Links = [.. Cameras] });
        b.Device(new DeviceDef { Id = Cameras[0], Room = UpperWest, Position = new Vector3(12.3f, UpperY + 2.8f, 8.3f), Kind = DeviceKind.Camera, YawDegrees = 200f, SweepDegrees = 40f, RangeMetres = 12f });
        b.Device(new DeviceDef { Id = Cameras[1], Room = UpperSouth, Position = new Vector3(12.2f, UpperY + 2.8f, 25.3f), Kind = DeviceKind.Camera, YawDegrees = -80f, SweepDegrees = 40f, RangeMetres = 12f });
        b.Device(new DeviceDef { Id = Cameras[2], Room = UpperEast, Position = new Vector3(31.7f, UpperY + 2.8f, 21.7f), Kind = DeviceKind.Camera, YawDegrees = 50f, SweepDegrees = 90f, RangeMetres = 12f });
        b.Device(new DeviceDef { Id = "security.reader", Room = UpperEast, Position = new Vector3(31.97f, UpperY + 1.3f, 11f), Kind = DeviceKind.CardReader, Card = CardLevel.Blue, Door = SecurityDoor, Needed = true, Armoured = true });
        b.Device(new DeviceDef { Id = "study.reader", Room = Morning, Position = new Vector3(7f, 1.3f, 12.33f), Kind = DeviceKind.CardReader, Card = CardLevel.Amber, Door = StudyDoor, Needed = true, Armoured = true });
        // Two of the guests are not only guests. Each has a pass, on the table by the bed, beside the lamp.
        b.Item(SecurityCard, BedNorth, new Vector3(0.4f, UpperY + 0.63f, 5.68f), ItemKind.Card, CardLevel.Blue);
        b.Item(StudyCard, Guest, new Vector3(43.6f, UpperY + 0.63f, 13.82f), ItemKind.Card, CardLevel.Amber);
        b.Button("alarm.upper", UpperEast, new Vector3(31.97f, UpperY + 1.3f, 20f), ButtonAction.Alarm, "button_hurt");
        b.Button("alarm.ground", RingEast, new Vector3(31.97f, 1.3f, 17f), ButtonAction.Alarm, "button_hurt");
        b.Button("alarm.below", Spine, new Vector3(16.97f, BaseY + 1.3f, 14.2f), ButtonAction.Alarm, "button_hurt");

        // The bust. What is pressed is its face.
        b.Button(Bust, Study, new Vector3(0.5f, 1.47f, 7.1f), ButtonAction.Switch, "clear", "TIP THE HEAD BACK");

        b.Device(new DeviceDef
        {
            Id = TableSpot, Room = TableRoom, Position = new Vector3(29.8f, BaseY + 0.86f, 28.2f), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Camera, Holds = TablePhoto, Needed = true, UseSeconds = PhotographSeconds,
        });

        b.Item(InsiderFile, Study, new Vector3(6.6f, 0.86f, 6.5f), ItemKind.Quest);
        b.Item(PlaceCard, TableRoom, new Vector3(LowChair.X, BaseY + 0.33f, LowChair.Z), ItemKind.Quest);
        // Each where whoever uses it would keep it: the guests on the butler's desk, an order on the storeman's, the minutes on the master's.
        b.Item(Intel[0], Pantry, new Vector3(32.9f, 0.81f, 21.4f), ItemKind.Quest);
        b.Item(Intel[1], Stores, new Vector3(18.05f, BaseY + 0.79f, 15.7f), ItemKind.Quest);
        b.Item(Intel[2], Master, new Vector3(17.5f, UpperY + 0.81f, 31.15f), ItemKind.Quest);
        b.Item("quarters.vest", Quarters, new Vector3(41.4f, BaseY, 21.9f), ItemKind.Armour);
        b.Weapon("stores.krieg", Stores, new Vector3(20.4f, BaseY, 22f), Weapons.Arsenal.Krieg.Id);
    }

    // He leaves the house to the player: where to look for a card, a camera or a switch is for them to find (Gavin, 29 Dec 2026).
    private static RadioCueDef[] Cues =>
    [
        Hask("That's the house. There are rifles on it, and round it. Take them from up here.") with { Rooms = [Rise], NotBefore = 2.5f },
        Quill("They have dogs, poor loves. Three biscuits in your pocket. One each. They don't share.") with { Rooms = [Rise], NotBefore = 14f },
        Hask("The arbour, left of the house. Up the trellis, then the ivy, and in at the attic.") with { Rooms = [GardenNorthWest, GardenNorth, GardenNorthEast] },
        Hask("Quietly. There are people asleep under you, and not all of them are paid to be there.") with { Rooms = [Attic] },
        Hask("The floors downstairs are wired. Their men have the right shoes, and you haven't.") with { Rooms = [AtticFoot, UpperNorth], UnlessDone = "alarms" },
        // He is a beat too quick about it, and nobody says a name.
        Hask("Reports, from somebody in our own building. A long way off, by the postmarks.") with { WhenTaken = InsiderFile },
        Hask("I'll look into it. Put it in your coat, and don't read any more.") with { WhenTaken = InsiderFile },
        Quill("There's a stair behind there. I do hope there are cobwebs.") with { WhenDone = "way", AfterSeconds = 2f },
        Hask("This isn't a cellar. Somebody has been busy.") with { Rooms = [Crates, Spine] },
        // Stroud, on our own channel as he was in CHAMBERS: he mends the handler's grammar half way through a sentence, and has heard
        // enough of the bird in his house (Gavin, 29 Dec 2026). Who he would send is the next mission's business.
        Hask("Eight places. Get all of it, and get the cards. It's them who sent") with { Rooms = [TableRoom], UnlessDone = "table" },
        Voice("'They' who sent, surely.") with { Rooms = [TableRoom], CutsIn = true, IntoLineBefore = SlipSeconds },
        Voice("There is a little bird poking about in our house, where it isn't wanted.") with { Rooms = [TableRoom] },
        Voice("Come any further, and I shall send one of our very best to deal with you.") with { Rooms = [TableRoom] },
        Voice("It is too late to turn back. It is not too late to give yourself up.") with { Rooms = [TableRoom] },
        Hask("He's on our channel. Don't answer him. Photograph that table.") with { Rooms = [TableRoom], UnlessDone = "table" },
        Hask("It goes down. It would. All right. Further in.") with { Rooms = [WayBelow] },

        new RadioCueDef("THE SEAT IS STILL WARM") { Rooms = [TableRoom], WhenTaken = PlaceCard, Seen = true },

        // Said by the bust and the objectives when they are due. Listed for whose voice and name they have.
        Quill(Cliche),
        .. ((string[])[SnipersDown, AlarmsOff, TableTaken]).Select(Hask),
    ];

    private const string SnipersDown = "That's all the rifles. Down the path, and mind the torches.", AlarmsOff = "That's the floor off, and the bells with it.",
        TableTaken = "Titles, and no names. And one chair lower than the rest.";

    private static RadioCueDef Hask(string line) => new(line) { Caption = "HASK" };

    /// <summary>Seconds into the handler's slip at which it is corrected: as its last word ends.</summary>
    private const float SlipSeconds = 6.1f;

    private static RadioCueDef Voice(string line) => new(line) { Voice = Chambers.StroudVoice, Caption = "VOICE" };

    private static RadioCueDef Quill(string line) => new(line) { Voice = Raid.QuillVoice, Caption = "QUILL" };

    /// <summary>Every room but those of the upper floor and the attic: where being seen does not count as being seen upstairs.</summary>
    private static string[] NotUpstairs(LevelBuilder b) => [.. b.RoomIds.Where(id => b.RoomOf(id) is not RoomDef room || room.OpenSky || room.FloorY < UpperY - 0.01f)];

    private static MissionDef Mission(LevelBuilder b) => new("Mansion")
    {
        Place = "A country house, in its own park",
        When = "0215 hours",
        Agent = "EAGLET",
        SignedBy = "E. Hask",
        SignedAs = "Chief",
        Briefing =
        [
            "Three lines on a map cross at one house. It has a park, a canal, a greenhouse, and no owner that anybody will put in writing. The Meridian meets there.",
            "Go in as a burglar would. Deal with the rifles from the rise outside the wall, cross the gardens, and get in at the attic. Their alarms are run from a room on the upper floor. Until they are off, don't set foot on the ground floor.",
            "Somewhere under that house is a long table. I should like to see who it is laid for.",
        ],
        Notes =
        [
            new DossierNote("quill", "Dog biscuits, three. Pemberton tested them, and would like it known that they are perfectly good biscuits. One dog, one biscuit. They lose a scent over water. Nobody is to hurt a dog."),
            new DossierNote("marsh", "There are guests in the house who don't know whose house it is, and two who do. Those two sleep with their passes by the bed. Tread softly. O."),
        ],
        Loadout = [new LoadoutItem("crimson8"), new LoadoutItem("longacre_s"), new LoadoutItem("biscuit"), new LoadoutItem("camera")],
        Kit = [ItemKind.Camera],
        TargetSeconds = 345f,

        // Rifles, torches and dogs outside, and a watch on three floors: Covert asks it of the upper floor alone, which is enough.
        BadgesNotOffered = [SilverSight.Sim.Missions.BadgeKind.NeverSeen],
        Senses = new SensesDef { SightMetres = NightSightMetres, QuietShotMetres = 35f, DarkBelow = SeenDarkBelow, LitAbove = SeenLitAbove },
        RadioTakesTurns = true,
        AlarmSeconds = 60f,
        Pressure = new PressureDef(Wired, "alarms") { Lamps = [.. FloorLamps.Select(lamp => lamp.Id)], Bells = ["alarm.upper", "alarm.ground", .. Cameras] },
        Sleepers = new SleepersDef(Beds) { RunsTo = [StairHead, FrontDoor] },
        Changes = [new SceneChangeDef("alarms") { Hides = LayLiveFloor(b) }],
        Breaches =
        [
            new BreachDef(SiegeDef.FirstWave, [new BreachWay("pane.study.1", StudyLandings[0]), new BreachWay("pane.study.2", StudyLandings[1])]) { Box = [1f, 1f, 9.5f, 11f], Heights = [-0.5f, 1.5f], OnceAlarmed = true },
        ],
        Hack = new HackDef([new HackStep(Cliche, Bust)], WayOpen) { BeginsWithin = 6.5f, OnlyInItsRoom = true },
        Unlocks = [new UnlockDef("way", Bookcase, GroundY) { Opens = true, Message = "THE BOOKCASE MOVES" }],
        Cues = Cues,
        Objectives =
        [
            new ObjectiveDef("snipers", ObjectiveKind.Eliminate, "Take out the snipers") { Targets = [.. Snipers], DownWillDo = true, Radio = SnipersDown },
            new ObjectiveDef("in", ObjectiveKind.Reach, "Get in at the attic window") { Targets = [Attic] },
            new ObjectiveDef("alarms", ObjectiveKind.Use, "Shut off the alarms") { Targets = [Alarms], Radio = AlarmsOff },
            new ObjectiveDef("insider", ObjectiveKind.Collect, "Take the file from the study") { Targets = [InsiderFile] },
            new ObjectiveDef("way", ObjectiveKind.Collect, "Find the way below") { Targets = [WayOpen] },
            new ObjectiveDef("table", ObjectiveKind.Use, "Photograph the long table") { Targets = [TableSpot], Radio = TableTaken },
            new ObjectiveDef("intel", ObjectiveKind.Collect, "Collect three pieces of intelligence") { Targets = [.. Intel], From = FromSecret },
            new ObjectiveDef("guests", ObjectiveKind.Avoid, "Hurt none of the guests") { Rule = AvoidRule.HarmCivilian },
            new ObjectiveDef("unseen", ObjectiveKind.Avoid, "Never be seen upstairs") { Rule = AvoidRule.Made, ExceptRooms = NotUpstairs(b), WherePlayerIs = true, From = FromCovert },
            new ObjectiveDef("out", ObjectiveKind.Escape, "Go down") { Targets = [WayBelow] },
        ],
    };
}
