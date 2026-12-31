using System.Numerics;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What there is to do aboard, what is worked to do it, and the little that is heard about it.
public static partial class Plane
{
    /// <summary>The three junction boxes in the hold, a room to each.</summary>
    public static IReadOnlyList<string> Boxes { get; } = ["box.aft", "box.fore", "box.avionics"];

    /// <summary>Where the photograph is taken, and the photograph.</summary>
    public const string CaseSpot = "case.spot", CasePhoto = "plane.canister_photo";

    /// <summary>The computer at the tail, what comes off it, and the panel that works the doors.</summary>
    public const string Computer = "cabin.computer", Files = "plane.files", DoorPanel = "door.panel";

    /// <summary>The hidden evidence: a list of passengers, with one name on it.</summary>
    public const string PassengerList = "plane.passenger_list";

    /// <summary>How long the files take to copy, in seconds (Gavin: "a minute of assault"), and to photograph a case, open a box and work the panel. The last three are first guesses.</summary>
    public const float CopySeconds = 60f, PhotographSeconds = 1.6f, BoxSeconds = 3f, PanelSeconds = 4f;

    /// <summary>Seconds until there is another gun where one was taken from. A first guess.</summary>
    private const float SpareGunSeconds = 30f;

    /// <summary>How well they shoot here, against the usual: one vest, and a great many of them down a long straight room. By bots, not yet played.</summary>
    public const float GuardsAimScale = 0.27f, HardestAimScale = 0.33f;

    private static void BuildThings(LevelBuilder b)
    {
        foreach ((string id, string room, Vector3 at) in ((string, string, Vector3)[])
            [(Boxes[0], RelayAft, new Vector3(26.7f, 1.25f, Half - 0.2f)), (Boxes[1], RelayFore, new Vector3(46.7f, 1.25f, -Half + 0.2f)), (Boxes[2], Avionics, new Vector3(55.8f, 1.25f, -2.6f))])
        {
            b.Device(new DeviceDef
            {
                Id = id, Room = room, Position = at, Kind = DeviceKind.Recorder, UseSeconds = BoxSeconds, Needed = true, Armoured = true, Bare = true,
                Says = new DeviceWords("OPEN THE JUNCTION BOX", "TAMPERED WITH", "JUNCTION BOX TAMPERED WITH"),
            });
        }

        b.Device(new DeviceDef { Id = CaseSpot, Room = HoldFore, Position = CanisterAt, Kind = DeviceKind.PlantSpot, Plant = ItemKind.Camera, Holds = CasePhoto, Needed = true, Armoured = true, UseSeconds = PhotographSeconds });
        b.Device(new DeviceDef { Id = Computer, Room = Cabin, Position = ComputerAt, Kind = DeviceKind.PlantSpot, Plant = ItemKind.Copier, Holds = Files, CopySeconds = CopySeconds, Needed = true, Armoured = true, From = FromCovert });
        b.Device(new DeviceDef
        {
            Id = DoorPanel, Room = Service, Position = PanelAt, Kind = DeviceKind.Recorder, UseSeconds = PanelSeconds, Needed = true, Armoured = true, Bare = true,
            Says = new DeviceWords("LET QUILL IN", "QUILL HAS THE DOORS", "QUILL HAS THE DOORS"),
        });

        b.Item(PassengerList, Cabin, new Vector3(37f, UpperY + 0.93f, 2.2f), ItemKind.Quest);

        // The only vest there is (Gavin: "body armor only given once between zones 1 and 2").
        b.Item("galley.vest", Galley, new Vector3(82.6f, UpperY, 0f), ItemKind.Armour);

        // One of theirs lying on the freight at the head of the stair, and there is always another: nobody is left up here with nothing to shoot with.
        b.Add(new ItemDef("landing.krieg", Landing, new Vector3(57.4f, UpperY + 1f, -0.5f), ItemKind.Weapon, Weapon: "krieg") { BackAfterSeconds = SpareGunSeconds });
        b.Add(new ItemDef("galley.krieg", Galley, new Vector3(82.6f, UpperY + 0.97f, 3.9f), ItemKind.Weapon, Weapon: "krieg") { BackAfterSeconds = SpareGunSeconds });
        b.Add(new ItemDef("service.krieg", Service, new Vector3(104.4f, UpperY + 0.97f, -3.9f), ItemKind.Weapon, Weapon: "krieg") { BackAfterSeconds = SpareGunSeconds });
        b.Add(new ItemDef("cabin.krieg", Cabin, new Vector3(46.8f, UpperY + 0.8f, -2.2f), ItemKind.Weapon, Weapon: "krieg") { BackAfterSeconds = SpareGunSeconds });
    }

    /// <summary>Beside the canister that can be seen in its case, and not in front of the mark on it; the computer on the big desk; and the panel between the second bay and the third.</summary>
    public static readonly Vector3 CanisterAt = new(37.66f, 1f, -3.34f), ComputerAt = new(38.5f, UpperY + 1f, 0f), PanelAt = new(104.4f, UpperY + 1.3f, 0.52f);

    private static RadioCueDef Hask(string line) => new(line) { Caption = "HASK" };

    private static RadioCueDef Quill(string line) => new(line) { Voice = Raid.QuillVoice, Caption = "QUILL" };

    /// <summary>Everything the radio says, broken up as it comes through forty tons of aeroplane: whoever plays them drops bits out of every one.</summary>
    public static IReadOnlyList<string> BrokenLines { get; } =
    [
        "Eaglet? You are... very faint. They have shut the ramp on you. Keep out of sight.",
        "Three junction boxes... in the small rooms off the hold. Open them, and I can get in behind you.",
        "Eaglet... those cold cases. I want a picture of what is in them, before you go up.",
        "That's done it. I have the stair. I can't promise... you'll hear me at the top of it.",
        "A computer... in the cabin at the tail. I should like everything on it.",
        "There's a panel there... for the side door. Let me in, and hold on to something.",
        "I have the side door. Stay behind that wall, or get in between the seats!",
        "The flight deck, Eaglet. Take the plane. We are... losing you. We",
        StayLine, StayAgainLine, FilesDone,
    ];

    private const string StayLine = "Stay by the computer, Eaglet! It starts again if you wander off.", StayAgainLine = "The computer! From the beginning again, I'm afraid.", FilesDone = "I have it. All of it. Now go forward.";

    /// <summary>For the one who still has AIRPORT's grenade (Gavin's idea).</summary>
    public const string GrenadeLine = "Is that grenade still in your pocket? Kindly leave it there. You are in an aeroplane.";

    private static RadioCueDef[] Cues(bool grenade)
    {
        RadioCueDef[] cues =
        [
            Hask(BrokenLines[0]) with { Rooms = [Ramp], NotBefore = 1.5f },
            Quill(BrokenLines[1]) with { Rooms = [HoldAft], UnlessDone = "boxes" },
            Hask(BrokenLines[2]) with { Rooms = [HoldFore], UnlessDone = "canister" },
            Quill(BrokenLines[3]) with { WhenDone = "boxes", CutsIn = true },
            Hask(BrokenLines[4]) with { Rooms = [Landing], OnlyAfter = "up", UnlessDone = "files" },
            Quill(BrokenLines[5]) with { Rooms = [Service], UnlessDone = "door" },
            Quill(BrokenLines[6]) with { WhenDone = "door", CutsIn = true },
            Hask(BrokenLines[7]) with { Rooms = [Vestibule], WhenOnlyTheEndIsLeft = true, LosesRadio = true },
            new RadioCueDef("STEEL, COLD, AND NOTHING WRITTEN ON IT BUT THEIR MARK") { Rooms = [HoldFore], WhenTaken = CasePhoto, Seen = true },
            new RadioCueDef("A PASSENGER LIST. THERE IS ONE NAME ON IT: YOURS") { Rooms = [Cabin], WhenTaken = PassengerList, Seen = true },

            // Said by the objective when it is done, and to whoever wanders off from the computer. Listed for whose voice and name they have.
            Quill(FilesDone), Quill(StayLine), Quill(StayAgainLine),
        ];
        return grenade ? [.. cues, Quill(GrenadeLine) with { Rooms = [HoldAft] }] : cues;
    }

    private static CabinDef Aboard(CoverPostDef[] posts) => new()
    {
        Posts = posts,
        Holders = [.. Holders],

        // From the service bay too: the fire comes first, and the panel is the answer to it (Gavin: "laying down heavy fire, so we hack").
        HoldersWakeIn = [Service, BayThree],
        ShoutsAtPin = true,
        LostToBlast = "YOU BLEW UP THE PLANE YOU WERE IN",
        Blowout = new BlowoutDef("door", BayThree, SideDoor)
        {
            Door = SideDoorProp, Slides = new Vector3(2.2f, 0f, 0f), Open = OpenFloor,
            Warning = "THE SIDE DOOR IS OPENING", ShutMessage = "THE SIDE DOOR HAS SHUT", TakenOut = "YOU WENT OUT OF THE SIDE DOOR WITH THEM",
        },
    };

    /// <summary>What is said behind the player at the end: Gavin's words.</summary>
    public static IReadOnlyList<TakenLine> LastWords { get; } =
    [
        new(4.5f, "Hands where I can see them."),
        new(8f, "Ah, the beauty of autopilot."),
        new(12.5f, "You're going somewhere the agency will never find you, little bird."),
    ];

    private static MissionDef Mission(CoverPostDef[] posts, bool grenade) => new("Plane")
    {
        Place = "Their plane, in flight",
        When = "0625 hours",
        Agent = "EAGLET",
        SignedBy = "E. Hask",
        SignedAs = "Chief",
        Briefing =
        [
            "I am writing this after the fact. You went up that ramp and it shut behind you, and nobody on the ground has a name for the aeroplane or anywhere for it to land.",
            "Take it. Go forward from the hold, quietly for as long as you can, and up through the cabin to the flight deck.",
            "The radio comes and goes. If you can't hear me, assume that I am still talking.",
        ],
        Notes =
        [
            new DossierNote("quill", "You have the suitcase and one pistol, with its silencer. There are junction boxes in the hold. Open three, and I shall be aboard too, in a manner of speaking."),
            new DossierNote("marsh", "Some of what they loaded has to be kept cold. I should very much like to know why. O."),
        ],
        Loadout = grenade ? [new LoadoutItem("crimson8"), new LoadoutItem("suitcase"), new LoadoutItem("grenade", 1)] : [new LoadoutItem("crimson8"), new LoadoutItem("suitcase")],
        Kit = [ItemKind.Camera, ItemKind.Copier],
        TargetSeconds = 165f,
        RadioTakesTurns = true,
        FullMusicFrom = "up",
        EndStamp = "MISSING IN ACTION",
        Senses = new SensesDef { AimScale = GuardsAimScale, HardestAimScale = HardestAimScale },

        // There are three bays of them between you and the flight deck.
        BadgesNotOffered = [BadgeKind.NeverSeen, BadgeKind.NoKills],
        Cabin = Aboard(posts),
        Stay = new StayDef(Computer, Cabin) { Radio = [StayLine, StayAgainLine] },
        Taken = new TakenDef(FlightDeck, VoiceBehind, [.. LastWords]) { Door = DeckDoor, Stand = new Vector2(132.4f, 0f), LooksAt = new Vector3(134.9f, UpperY + 1.3f, 0f), HoldsSeconds = LastWords[0].At, EndSeconds = 23f },
        Parties = [.. CabinWaveSeconds.Select((seconds, wave) => new PartyDef(CabinFirst + wave) { AfterPlanting = Computer, AfterSeconds = seconds, Call = wave == 0 ? "BOTH DOORS" : string.Empty })],
        Unlocks =
        [
            new UnlockDef("boxes", StairDoor, 0f) { Opens = true, Message = "THE STAIR IS OPEN" },
            new UnlockDef("door", DeckDoor, UpperY) { WhenOnlyLeavingIsLeft = true, Opens = true },
        ],
        Cues = Cues(grenade),
        Objectives =
        [
            new ObjectiveDef("boxes", ObjectiveKind.Use, "Tamper with the hold's three junction boxes") { Targets = [.. Boxes] },
            new ObjectiveDef("canister", ObjectiveKind.Collect, "Photograph what is in the cold cases") { Targets = [CasePhoto] },
            new ObjectiveDef("up", ObjectiveKind.Reach, "Get up into the cabin") { Targets = [Landing], After = "boxes" },
            new ObjectiveDef("files", ObjectiveKind.Collect, "Copy the files in the cabin at the tail") { Targets = [Files], From = FromCovert, After = "up", Radio = FilesDone },
            new ObjectiveDef("door", ObjectiveKind.Use, "Let Quill into the side door's controls") { Targets = [DoorPanel], After = "up" },
            new ObjectiveDef("deck", ObjectiveKind.Taken, "Take the flight deck") { Targets = [FlightDeck], After = "door" },
            new ObjectiveDef("unseen", ObjectiveKind.Avoid, "Cross the hold unseen") { Rule = AvoidRule.Seen, From = FromSecret, Until = "up", Except = [.. AtTheHead] },
        ],
    };
}
