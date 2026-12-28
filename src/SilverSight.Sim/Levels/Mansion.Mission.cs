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
        b.Item(Intel[0], Master, new Vector3(14.2f, UpperY + 0.91f, 26.3f), ItemKind.Quest);
        b.Item(Intel[1], Kitchen, new Vector3(38.9f, 0.91f, 23f), ItemKind.Quest);
        b.Item(Intel[2], Operations, new Vector3(25.3f, BaseY + 0.91f, 9.2f), ItemKind.Quest);
        b.Item("store.vest", UpperStore, new Vector3(1f, UpperY, 30.6f), ItemKind.Armour);
        b.Item("crates.vest", Crates, new Vector3(12.8f, BaseY, 30.8f), ItemKind.Armour);
        b.Weapon("stores.krieg", Stores, new Vector3(20.4f, BaseY, 22f), Weapons.Arsenal.Krieg.Id);
    }

    private static RadioCueDef[] Cues =>
    [
        Hask("That's the house. There are rifles on it, and round it. Take them from up here.") with { Rooms = [Rise], NotBefore = 2.5f },
        Quill("They have dogs, poor loves. Three biscuits in your pocket. Throw one, and it will forget you ever met.") with { Rooms = [Rise], NotBefore = 14f },
        Hask("There's still a rifle up there. Stay out of the lamplight, or see to it.") with { Rooms = [GardenSouth, GardenSouthWest, GardenSouthEast], UnlessDone = "snipers" },
        Hask("Dogs can't follow you through water. There's a canal across the middle.") with { Rooms = [GardenSouth, GardenSouthWest, GardenSouthEast] },
        Hask("The arbour, left of the house. Up the trellis, then the ivy, and in at the attic.") with { Rooms = [GardenNorthWest, GardenNorth, GardenNorthEast] },
        Hask("Quietly. There are people asleep under you, and not all of them are paid to be there.") with { Rooms = [Attic] },
        Hask("The floors downstairs are wired. Their men have the right shoes, and you haven't.") with { Rooms = [AtticFoot, UpperNorth], UnlessDone = "alarms" },
        Hask("The switch is in the security room, on the east side. Wait for the red lamps to go out.") with { Rooms = [AtticFoot, UpperNorth], UnlessDone = "alarms" },
        Hask("Not the stairs. Not until that floor is off.") with { Rooms = [UpperSouth], UnlessDone = "alarms" },
        Hask("The study is on the west side, by the front. Start there.") with { WhenDone = "alarms", AfterSeconds = 5f, UnlessDone = "way" },
        // He is a beat too quick about it, and nobody says a name.
        Hask("Reports, from somebody in our own building. A long way off, by the postmarks.") with { WhenTaken = InsiderFile },
        Hask("I'll look into it. Put it in your coat, and don't read any more.") with { WhenTaken = InsiderFile },
        Quill("There's a stair behind there. I do hope there are cobwebs.") with { WhenDone = "way", AfterSeconds = 2f },
        Hask("This isn't a cellar. Somebody has been busy.") with { Rooms = [Crates, Spine] },
        Hask("Eight places. Get all of it, and get the cards.") with { Rooms = [TableRoom], UnlessDone = "table" },
        Hask("It goes down. It would. All right. Further in.") with { Rooms = [WayBelow] },

        new RadioCueDef("THE SEAT IS STILL WARM") { Rooms = [TableRoom], WhenTaken = PlaceCard, Seen = true },

        // Said by the bust and the objectives when they are due. Listed for whose voice and name they have.
        Quill(Cliche),
        .. ((string[])[SnipersDown, AlarmsOff, TableTaken]).Select(Hask),
    ];

    private const string SnipersDown = "That's all the rifles. Down the path, and mind the torches.", AlarmsOff = "That's the floor off, and the bells with it.",
        TableTaken = "Titles, and no names. And one chair lower than the rest.";

    private static RadioCueDef Hask(string line) => new(line) { Caption = "HASK" };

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
            new DossierNote("quill", "Dog biscuits, three. Pemberton tested them, and would like it known that they are perfectly good biscuits. Nobody is to hurt a dog."),
            new DossierNote("marsh", "There are guests in the house who don't know whose house it is. Let them sleep. O."),
        ],
        Loadout = [new LoadoutItem("crimson8"), new LoadoutItem("longacre_s"), new LoadoutItem("biscuit"), new LoadoutItem("camera")],
        Kit = [ItemKind.Camera],
        TargetSeconds = 900f,
        Senses = new SensesDef { SightMetres = NightSightMetres, QuietShotMetres = 35f, DarkBelow = SeenDarkBelow, LitAbove = SeenLitAbove },
        RadioTakesTurns = true,
        AlarmSeconds = 60f,
        Pressure = new PressureDef(Wired, "alarms") { Lamps = [.. FloorLamps.Select(lamp => lamp.Id)], Bells = ["alarm.upper", "alarm.ground", .. Cameras] },
        Breaches =
        [
            new BreachDef(SiegeDef.FirstWave, [new BreachWay("pane.study.1", StudyLandings[0]), new BreachWay("pane.study.2", StudyLandings[1])]) { Box = [1f, 1f, 9.5f, 11f], Heights = [-0.5f, 1.5f], OnceAlarmed = true },
        ],
        Hack = new HackDef([new HackStep(Cliche, Bust)], WayOpen) { BeginsWithin = 6.5f },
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
