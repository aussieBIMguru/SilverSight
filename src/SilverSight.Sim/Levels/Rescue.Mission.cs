using System.Numerics;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using static SilverSight.Sim.Levels.Escape;

namespace SilverSight.Sim.Levels;

// What there is to do, and what is said. Everything said to Eaglet is ESCAPE's own line, in ESCAPE's own voice, at ESCAPE's own time where it has one.
public static partial class Rescue
{
    /// <summary>What there is to collect: the bundle with the radio in it, and the two guns the cache may have.</summary>
    public const string Bundle = "rescue.bundle", CachePistol = "cache.pistol", CacheRifle = "cache.rifle";

    /// <summary>The lock on the door over the cells.</summary>
    public const string Lock = "gantry.lock";

    /// <summary>The id of the objective that is done as the box goes over, which is what everything after it is counted from.</summary>
    public const string Slid = "box";

    /// <summary>The voices that are only heard here or in a room with those two: Sparrow's own, kept down; and Stroud's and the councillor's with nothing between. The game's voices know them by these names.</summary>
    public const string HushedVoice = "sl", StroudInRoom = "st", CouncillorInRoom = "co";

    /// <summary>How well they shoot here, against the usual. There is one vest, half way through the upper rooms. First guesses, by bots.</summary>
    public const float AimScale = 0.5f, HardAimScale = 0.62f;

    /// <summary>How little light hides somebody here, and how much gives them away: the court is a dark place with lamps in it. First guesses.</summary>
    public const float Dark = 0.23f, Lit = 0.46f;

    /// <summary>How far anybody sees on a night like this, in metres, against the usual 30. A first guess.</summary>
    public const float SnowSight = 22f;

    private static void BuildThings(LevelBuilder b)
    {
        b.Scenery(Escape.Box + ".tin", Cell, ParcelAt + new Vector3(-0.17f, 0f, -0.12f), ParcelAt + new Vector3(0.17f, 0.1f, 0.12f), "gun_silver", 0.5f);
        b.Item(Bundle, Stables, new Vector3(-18.9f, CellY + 0.8f, -17.1f), ItemKind.Quest);
        b.Weapon(CachePistol, Woodshed, new Vector3(-31.9f, CellY + 0.62f, -15.2f), "halden_s");
        b.Weapon(CacheRifle, Woodshed, new Vector3(-30.4f, CellY + 0.62f, -15.2f), "longacre_s");

        // A second one is what more rounds for the first look like: whoever shoots badly out there must never be left with none.
        b.Weapon("nest.rifle", Nest, new Vector3(57.9f, UpperY + 0.52f, 29.6f), "longacre_s");
        b.Item("library.vest", Library, new Vector3(22.6f, UpperY, 41.4f), ItemKind.Armour);
        b.Device(new DeviceDef
        {
            Id = Lock, Room = TowerTop, Position = new Vector3(-0.36f, GantryY + 1.05f, 15.86f), Kind = DeviceKind.Recorder, UseSeconds = 2.4f, Armoured = true, Needed = true, Bare = true,
            Says = new DeviceWords("PICK THE LOCK", "OPEN", "THE LOCK GIVES"), WantsDone = ["bundle", "rifle", "pistol"], WantsPrompt = "NOT WITHOUT WHAT YOU CAME FOR",
        });

        // One to run to at each end of the court.
        b.Button("alarm.lobby", Lobby, new Vector3(-26.05f, CellY + 1.3f, 11.6f), ButtonAction.Alarm, "button_hurt");
        b.Button("alarm.stables", Stables, new Vector3(-12.05f, CellY + 1.3f, -15f), ButtonAction.Alarm, "button_hurt");
        b.Add(new PropDef(OwnSled, Forecourt, new Vector3(-22f - SledLong / 2f, ShedY, 86f - SledWide / 2f), new Vector3(-22f + SledLong / 2f, ShedY + SledHigh, 86f + SledWide / 2f), "plant_yellow"));
    }

    /// <summary>At its own second, whatever the radio's idea of taking turns: the times are the clips' own, and the view turns by them.</summary>
    private static RadioCueDef AtTheTable(float seconds, string voice, string caption, string line) => new(line) { InScene = TableScene, AfterSeconds = seconds, Voice = voice, Caption = caption, CutsIn = true };

    private static RadioCueDef StroudSays(float seconds, string line) => AtTheTable(seconds, StroudInRoom, "STROUD", line);

    private static RadioCueDef CouncillorSays(float seconds, string line) => AtTheTable(seconds, CouncillorInRoom, "THE COUNCILLOR", line);

    /// <summary>What Sparrow says aloud, with nothing between: kept down, so that it is still nobody's voice.</summary>
    private static RadioCueDef Aloud(string line) => new(line) { Voice = HushedVoice, Caption = "SPARROW" };

    /// <summary>One of ESCAPE's lines after the earpiece is in, at ESCAPE's own time.</summary>
    private static RadioCueDef ToEaglet(float after, string line) => Sparrow(line) with { WhenDone = Slid, AfterSeconds = EarpieceIn + after, CutsIn = true };

    /// <summary>Said as Sparrow comes to somewhere, once Eaglet is over the walls and inside.</summary>
    private static RadioCueDef Inside(string room, string line) => Sparrow(line) with { Rooms = [room], OnlyAfter = "walls" };

    internal static RadioCueDef[] TheCues =>
    [
        StroudSays(1.4f, "Haven is ready. The doors were tried this morning, and they hold."),
        CouncillorSays(8f, "And who have we agreed to let in?"),
        StroudSays(11f, "It is whom, Councillor. The list is closed. Nobody else is to know there was one."),
        CouncillorSays(18.7f, "Good. Which leaves only your guest downstairs."),
        StroudSays(24.6f, "Eaglet goes to Haven in the morning, and will be asked there, properly, until there is an answer."),
        Aloud("Excuse me. I walk the walls at this hour.") with { InScene = TableScene, AfterSeconds = 33.4f, CutsIn = true },
        CouncillorSays(36.9f, "Of course, Sparrow. Do wrap up. It's a filthy night."),
        Aloud("Time to rescue the kid. I can't finish this without him.") with { InScene = TableScene, AfterSeconds = UnderBreathAt, CutsIn = true },

        // The same words at the same moments as in the cell.
        ToEaglet(1f, "Don't talk. They can hear you, and I can't. It's Sparrow."),
        ToEaglet(6f, "You held your fire, under the mansion. I noticed. So I'm holding a door."),
        ToEaglet(11.4f, "All of them, in fact. When they open, go left, and don't stop for anybody."),
        ToEaglet(CountSeconds, "Five, four, three, two, one."),
        Sparrow("Through the wash house and up the stair. It comes out on the wall.") with { WhenDone = "cells", AfterSeconds = 1f },
        Sparrow(CanSeeYou) with { Rooms = [Nest], OnlyAfter = "cells" },
        Sparrow("That's as far as I can see. You take it from here.") with { WhenDone = "walls", AfterSeconds = 0.6f, CutsIn = true },
        new RadioCueDef("What is happening down there?") { WhenDone = "walls", AfterSeconds = 5f, Voice = Chambers.StroudVoice, Caption = "STROUD" },
        Aloud("I'm on it. In pursuit, but Eaglet's got ahead of me.") with { WhenDone = "walls", AfterSeconds = 7.6f },

        // Wherever they have got to by then: what comes after makes no sense without it.
        Sparrow("There's a shed at the bottom with snowmobiles in it. The doors work from their control room. The keys are where the guards sleep.") with { WhenDone = "walls", AfterSeconds = 11.4f },
        Inside(Trophies, PlansTaken),
        Inside(Library, DoorsUp),
        Inside(WestGallery, SledsDone) with { From = FromSecret },
        Sparrow(NobodyKnows) with { InScene = QuartersScene, AfterSeconds = 5.6f, CutsIn = true },
        Sparrow(Secret) with { InScene = QuartersScene, AfterSeconds = 11f, CutsIn = true },

        // Said by code as the scope finds each of them. Listed for whose voice and name they have.
        .. MarkLines.Select(Sparrow),
    ];

    private static WallRunDef Run => new(OnWalls, [Parapet, Nest],
    [
        new WallStretch([new(92.5f, 7.2f), new(97.6f, 7.2f)], [.. Marks.Take(2)], new Vector2(93f, 7.2f)),
        new WallStretch([new(97.6f, 12.5f), new(97.6f, 51f)], [.. Marks.Skip(2).Take(3)], new Vector2(97.6f, 51.5f)),
        new WallStretch([new(97.6f, 56f), new(92.5f, 56f), new(54f, 56f)], [.. Marks.Skip(5)], new Vector2(52.4f, 56f)),
    ], "walls")
    {
        WhoBefore = InCell, AlsoDone = "runner", Lines = MarkLines, LinesAfter = CanSeeYou, StopsShort = 17f,
    };

    /// <summary>What Sparrow says from the nest before anything else.</summary>
    private const string CanSeeYou = "I can see you. Keep moving, and I'll clear the way.";

    internal static MissionDef Mission() => new("Rescue")
    {
        Place = "The same castle",
        When = "The same night. 0206 hours",
        Briefing =
        [
            "Nobody has ordered this, and nobody is to hear of it.",
            "The boy is in the cells, under Departures, for tomorrow.",
            "They think I'm one of theirs. After tonight they still have to.",
        ],
        NoOrder = true,
        StartHolstered = true,
        TargetSeconds = 360f,
        SafeRooms = [Chamber],
        RadioTakesTurns = true,
        Loadout = [new LoadoutItem("halden_s") { Upto = FromSecret, Drop = CachePistol }, new LoadoutItem("longacre_s") { Upto = "agent", Drop = CacheRifle }],
        Senses = new SensesDef { SightMetres = SnowSight, DarkBelow = Dark, LitAbove = Lit, AimScale = AimScale, HardestAimScale = HardAimScale },

        // Every bell in the place is rung by the player, and nobody who has seen them may be left standing.
        BadgesNotOffered = [BadgeKind.NeverSeen, BadgeKind.NoKills, BadgeKind.NoAlarm],
        Crowd = new CrowdDef { FrightMetres = 60f },
        FleeTo = [.. CrowdGoes],
        Scenes = Scenes,
        Jailbreak = new JailbreakDef(Slid, DoorsGo)
        {
            SetUpon = [new SetUponDef(Jailers[0], ["kept.4a", "kept.1a", "kept.1b"]), new SetUponDef(Jailers[1], ["kept.3a", "kept.3b", "kept.7a"])],
            AlarmAt = new Vector3(35f, CellY, -3f),
        },
        WallRun = Run,
        Witness = new WitnessDef(QuartersDoor, UpperY, [WestGallery, LastPassage, Quarters]) { Behind = Quarters },
        Parties = [new PartyDef(BehindParty) { Box = [2f, 44f, 7.7f, 68f], Heights = [UpperY - 1f, UpperY + 1f], Call = "MORE OF THEM, BEHIND YOU" }],
        Unlocks =
        [
            new UnlockDef("breakin", GantryIn, GantryY) { Opens = true },
            .. CellDoors.Select(door => new UnlockDef(Slid, door, CellY) { AfterSeconds = DoorsGo, Opens = true }),
            new UnlockDef("cells", KeepDoor, WallY) { Opens = true },
            new UnlockDef("walls", ParapetOut, UpperY) { Opens = true, Message = "EAGLET IS INSIDE. LEAVE NOBODY WHO HAS SEEN YOU" },
        ],
        Cues = TheCues,
        Objectives =
        [
            new ObjectiveDef("bundle", ObjectiveKind.Collect, "Collect the bundle with the radio from the stables") { Targets = [Bundle] },
            new ObjectiveDef("rifle", ObjectiveKind.Collect, "Collect your rifle from the woodshed") { Targets = [CacheRifle], From = FromSecret },
            new ObjectiveDef("pistol", ObjectiveKind.Collect, "Collect your pistol from the woodshed") { Targets = [CachePistol], From = FromCovert },
            new ObjectiveDef("breakin", ObjectiveKind.Use, "Break in over the cells") { Targets = [Lock] },
            new ObjectiveDef("unseen", ObjectiveKind.Avoid, "Reach the cells without being seen") { Rule = AvoidRule.Seen, Until = Slid, From = FromCovert },
            new ObjectiveDef(Slid, ObjectiveKind.Hold, "Get the radio to Eaglet") { After = "breakin" },
            new ObjectiveDef("cells", ObjectiveKind.Hold, "Open the cells") { After = Slid },
            new ObjectiveDef("walls", ObjectiveKind.Hold, "Clear the walls for Eaglet") { After = "cells" },
            new ObjectiveDef("runner", ObjectiveKind.Hold, "Don't let them take Eaglet") { After = "cells", From = FromSecret },
            new ObjectiveDef("witnesses", ObjectiveKind.Hold, "Leave nobody who has seen you") { After = "walls" },
            new ObjectiveDef("quarters", ObjectiveKind.Hold, "Get back to your own quarters") { After = "walls" },
        ],
    };
}
