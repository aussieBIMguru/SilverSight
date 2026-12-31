using System.Numerics;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What there is to do, what is worked to do it, and what is said about it. Nobody says anything until the earpiece is in, and from then
// on it is only ever Sparrow.
public static partial class Escape
{
    /// <summary>What comes under the door, and what is in it.</summary>
    public const string Box = "parcel", Earpiece = "parcel.earpiece";

    /// <summary>What there is to find: the plans, the key, your own things, and the hidden evidence.</summary>
    public const string Plans = "escape.haven_plans", SledKey = "escape.snowmobile_key", OwnGear = "escape.your_own_gear", Register = "escape.prison_register";

    /// <summary>What lifts the garage doors.</summary>
    public const string Override = "garage.override";

    /// <summary>How long nothing happens, and how long the box takes to come in, in seconds (Gavin, 29 Dec 2026: "For about the first 15-20 seconds of the mission nothing happens").</summary>
    public const float QuietSeconds = 18f, ParcelSeconds = 1.4f;

    /// <summary>How long the box lies there before the screen says so, in seconds, for whoever is looking the other way. A first guess.</summary>
    public const float UnseenSeconds = 4f;

    /// <summary>Seconds from the earpiece going in to the count, and to every door opening as the count ends. Set by the clips, and held to them by a test.</summary>
    public const float CountSeconds = 17f, DoorsSeconds = 20.9f;

    /// <summary>
    /// Where Sparrow is: a parapet high on the keep's own face, halfway between the north wall and the south one and looking at the east, from
    /// which every man on all three can be seen (Gavin, 31 Dec 2026: "central to the parapets from a view angle perspective"). RESCUE stands there.
    /// </summary>
    public static readonly Vector3 Rifle = new(NestX - 0.35f, NestY + 1.6f, 32f);

    /// <summary>The floor of that parapet, how far out from the keep the middle of it comes, and how far out the rest of it does.</summary>
    public const float NestY = 13f, NestX = 58.5f, ParapetX = 56.3f;

    /// <summary>Who is seen upside down in the cell across, and the rope.</summary>
    public const string OnRope = "sparrow.rope", Rope = "sparrow.rope.line";

    /// <summary>
    /// Sparrow, let down head first behind the window across from yours for whoever is looking (R58): there first at the height of the window, then down at the
    /// slot when the box goes under, and drawn up again; at the board over the cells while they are opened; and gone along the gantry.
    /// </summary>
    internal static HangingDef Hanging => new(OnRope, new Vector2(CellDoor.X, 15.05f), [new(8f, 5f), new(10f, HeadAtWindow), new(14.5f, HeadAtWindow), new(16f, HeadAtSlot), new(QuietSeconds + 0.7f, HeadAtSlot), new(QuietSeconds + 2.7f, 5f)])
    {
        Rope = Rope, YawDegrees = FaceNorth, Board = new Vector3(BoardAt.X, GantryY, BoardAt.Y + 0.6f), BoardYawDegrees = FaceNorth,
        Way = [new(29f, 17f), new(32.2f, 17f), new(32.6f, 18f)],
    };

    /// <summary>How high up somebody hangs with their face at the windows in the doors, and at the slots under them. Judged from stills.</summary>
    public const float HeadAtWindow = 1.25f, HeadAtSlot = 0.12f;

    /// <summary>The middle of the board that opens the cells, on the gantry's rail, in plan.</summary>
    public static readonly Vector2 BoardAt = new(12.5f, 14.4f);

    /// <summary>Where the box stops, in the cell.</summary>
    internal static readonly Vector3 ParcelAt = new(3.5f, CellY, 8.5f);

    /// <summary>
    /// How well they shoot here, against the usual, with one vest in the place; the hardest clearance has none and its own number. The
    /// men on the walls, firing into the blizzard at somebody who has been told to keep moving, hit less again. By bots, not yet played.
    /// </summary>
    public const float GuardsAimScale = 0.42f, HardestAimScale = 0.54f, WallAim = 0.13f;

    internal static MoverDef Parcel => new(Box, ParcelSeconds) { From = new Vector3(0f, 0f, 6.1f), AtSeconds = QuietSeconds, BringsDevices = [Earpiece] };

    internal static void BuildThings(LevelBuilder b)
    {
        b.Scenery(Box + ".tin", Cell, ParcelAt + new Vector3(-0.17f, 0f, -0.12f), ParcelAt + new Vector3(0.17f, 0.1f, 0.12f), "gun_silver", 0.5f);
        b.Device(new DeviceDef
        {
            Id = Earpiece, Room = Cell, Position = ParcelAt + Vector3.UnitY * 0.45f, Kind = DeviceKind.Recorder, UseSeconds = 0.9f, Bare = true, Armoured = true, Needed = true,
            Says = new DeviceWords("PUT IN THE EARPIECE", "EMPTY", "THERE IS SOMEBODY THERE"),
        });
        b.Device(new DeviceDef
        {
            Id = Override, Room = Chapel, Position = new Vector3(-19.9f, ChapelY + 1.2f, 50f), Kind = DeviceKind.Recorder, UseSeconds = 3f, Armoured = true, Needed = true,
            Says = new DeviceWords("OVERRIDE THE GARAGE DOORS", "OVERRIDDEN", "THE GARAGE DOORS ARE OPENING"),
        });
        // Each lies toward the edge of its table that is come to, well within reach.
        b.Item(Plans, MapRoom, new Vector3(14f, CellY + 0.9f, 52.6f), ItemKind.Quest);
        b.Item(SledKey, Drying, new Vector3(12.2f, ChapelY + 0.9f, 60.3f), ItemKind.Quest);
        b.Item(OwnGear, Store, new Vector3(26.9f, ChapelY + 0.9f, 67f), ItemKind.Quest);
        b.Item(Register, GuardRoom, new Vector3(44.3f, WallY + 0.8f, 51f), ItemKind.Quest);

        // The one vest, before the last of the fighting.
        b.Item("bunks.vest", Bunks, new Vector3(3f, ChapelY, 61f), ItemKind.Armour);

        // Something better than a jailer's pistol, once Sparrow has left you to it.
        b.Weapon("guardroom.krieg", GuardRoom, new Vector3(51.8f, WallY + 0.8f, 59f), "krieg");
        b.Weapon("store.crimson", Store, new Vector3(26.9f, ChapelY + 0.8f, 60.4f), "crimson8");
    }

    /// <summary>Sparrow, through something that makes it nobody's voice.</summary>
    internal static RadioCueDef Sparrow(string line) => new(line) { Voice = Underworks.SparrowRadio, Caption = "SPARROW" };

    /// <summary>What you see for yourself: words on the screen, and nobody's voice.</summary>
    internal static RadioCueDef Seen(string line) => new(line) { Seen = true };

    /// <summary>What is said before there is a name to put to it.</summary>
    internal static RadioCueDef Unknown(string line) => Sparrow(line) with { Caption = "UNKNOWN" };

    /// <summary>
    /// A word for each mark on the walls, in the order they are made. None names a man or a place, since who is next depends on the player.
    /// Whole sentences: the speech program babbles for seconds over one or two words on their own.
    /// </summary>
    internal static readonly string[] MarkLines =
    [
        "There's a mark on the first one.", "And a mark on the next.", "I've put a mark on another one.", "That one is marked as well.",
        "Another mark, so keep going.", "I've marked one more for you.", "That's a mark on the last of them.",
    ];

    internal const string PlansTaken = "Take those. It's where they run the whole thing from. Somebody at home will want the address.", DoorsUp = "That's the doors. Now the keys, and don't be long about it.",
        SledsDone = "Good, nobody follows a fire very far.", NobodyKnows = "They think I'm one of theirs. Leave it that way, even at home.", Secret = "A secret between spies, until the time is right.";

    internal static RadioCueDef[] Cues =>
    [
        // For whoever was at the window, or asleep.
        Seen("SOMETHING HAS COME UNDER THE DOOR") with { Rooms = [Cell], NotBefore = QuietSeconds + ParcelSeconds + UnseenSeconds, UnlessDone = "earpiece" },

        // Each breaks in as the last one's words end: the doors go on the count, so it can't be left to wait its turn.
        Unknown("Don't talk. They can hear you, and I can't. It's Sparrow.") with { WhenDone = "earpiece", AfterSeconds = 1f, CutsIn = true },
        Sparrow("You held your fire, under the mansion. I noticed. So I'm holding a door.") with { WhenDone = "earpiece", AfterSeconds = 6f, CutsIn = true },
        Sparrow("All of them, in fact. When they open, go left, and don't stop for anybody.") with { WhenDone = "earpiece", AfterSeconds = 11.4f, CutsIn = true },
        Sparrow("Five, four, three, two, one.") with { WhenDone = "earpiece", AfterSeconds = CountSeconds, CutsIn = true },
        Sparrow("Through the wash house and up the stair. It comes out on the wall.") with { Rooms = [Wash] },
        Sparrow("I can see you. Keep moving, and I'll clear the way.") with { Rooms = [WallNorth] },
        Sparrow("That's as far as I can see. You take it from here.") with { Rooms = [GuardRoom] },
        Sparrow("There's a shed at the bottom with snowmobiles in it. The doors work from their control room. The keys are where the guards sleep.") with { Rooms = [GuardRoom, Gallery], AfterSeconds = 4f },

        Seen("THE REGISTER. YOU ARE UNDER DEPARTURES, FOR TOMORROW") with { WhenTaken = Register },

        // Said by code, or by the objectives as they are done. Listed for whose voice and name they have.
        .. ((string[])[.. MarkLines, PlansTaken, DoorsUp, SledsDone, NobodyKnows, Secret]).Distinct().Select(Sparrow),
    ];

    internal static MissionDef Mission() => new("Escape")
    {
        Place = "A Meridian site, whereabouts unknown",
        When = "Present day. 0210 hours",
        Agent = "EAGLET",
        Briefing =
        [
            "There is no order for this. Nobody at home knows where I am, and neither do I.",
            "Snow. Stone. Meridian's badge on every coat.",
            "Two of them walk the corridor. They never look down.",
        ],
        NoOrder = true,
        Scratched = true,
        StartsUnarmed = true,
        TargetSeconds = 225f,
        SafeRooms = [Cell],
        RadioAfter = "earpiece",
        RadioTakesTurns = true,
        Senses = new SensesDef { DarkBelow = 0.05f, LitAbove = 0.12f, AimScale = GuardsAimScale, HardestAimScale = HardestAimScale },

        // Bells from the moment the doors go, and a garrison between you and the way out.
        BadgesNotOffered = [BadgeKind.NeverSeen, BadgeKind.NoKills, BadgeKind.NoAlarm],
        Crowd = new CrowdDef { FrightMetres = 60f },
        FleeTo = [.. CrowdGoes],
        Jailbreak = new JailbreakDef("earpiece", DoorsSeconds)
        {
            SetUpon = [new SetUponDef(Jailers[0], ["kept.4a", "kept.1a", "kept.1b"]), new SetUponDef(Jailers[1], ["kept.3a", "kept.3b", "kept.7a"])],
        },
        Overwatch = new OverwatchDef(Rifle, [.. Marks]) { Lines = MarkLines, NeedsLine = true, OrFrom = [Rifle with { Z = NestNorth + 0.3f }, Rifle with { Z = NestSouth - 0.3f }] },
        Hanging = Hanging,
        RideOut = new RideOutDef(OwnSled, WayOut) { Lines = [new RideLine(5f, NobodyKnows), new RideLine(10.5f, Secret)] },
        Parties =
        [
            new PartyDef(NorthParty) { Box = [60f, 5f, 93.3f, 9.4f], Heights = [WallY - 1f, WallY + 1f] },
            new PartyDef(EastParty) { Box = [95f, 16f, 100f, 51.8f], Heights = [WallY - 1f, WallY + 1f] },
            new PartyDef(SouthParty) { Box = [53.3f, 54f, 88f, 58f], Heights = [WallY - 1f, WallY + 1f] },
            new PartyDef(KeepParty) { Box = [43f, 50f, 53f, 60f], Heights = [WallY - 1f, WallY + 1f] },
            new PartyDef(HallParty) { Box = [8f, 22f, 22f, 46f], Call = "MORE OF THEM, DOWN THE STAIR" },
            new PartyDef(ShedParty) { Box = [-16f, 80f, 0f, 97f], Heights = [ShedY - 1f, ShedY + 1f], Call = "MORE OF THEM, BEHIND YOU" },
        ],
        Unlocks =
        [
            .. CellDoors.Select(door => new UnlockDef("earpiece", door, CellY) { AfterSeconds = DoorsSeconds, Opens = true }),
            new UnlockDef("override", GarageDoor, ShedY) { Opens = true },
        ],
        Cues = Cues,
        Objectives =
        [
            new ObjectiveDef("earpiece", ObjectiveKind.Use, "Find a way out of the cell") { Targets = [Earpiece] },
            new ObjectiveDef("walls", ObjectiveKind.Reach, "Get across the walls") { Targets = [GuardRoom], After = "earpiece" },
            new ObjectiveDef("plans", ObjectiveKind.Collect, "Take their plans from the map room") { Targets = [Plans], After = "walls", Radio = PlansTaken },
            new ObjectiveDef("override", ObjectiveKind.Use, "Override the garage doors") { Targets = [Override], After = "walls", Radio = DoorsUp },
            new ObjectiveDef("keys", ObjectiveKind.Collect, "Find the key to a snowmobile") { Targets = [SledKey], After = "walls" },
            new ObjectiveDef("sleds", ObjectiveKind.Destroy, "Wreck the other three snowmobiles") { Targets = [.. OtherSleds], From = FromSecret, After = "walls", Radio = SledsDone },
            new ObjectiveDef("gear", ObjectiveKind.Collect, "Get your own gear back from their store") { Targets = [OwnGear], From = FromCovert, After = "walls" },
            new ObjectiveDef("ride", ObjectiveKind.Board, "Ride out") { After = "walls" },
        ],
    };
}
