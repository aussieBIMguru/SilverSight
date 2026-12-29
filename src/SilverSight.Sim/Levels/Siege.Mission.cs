using System.Numerics;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using static SilverSight.Sim.Levels.Archive;

namespace SilverSight.Sim.Levels;

// What there is to do (ACT2 §2), what comes at you as you do it, and what is lying about to be used.
public static partial class Siege
{
    /// <summary>The book lift's brake, a hand wheel in the cage: letting it off frees the hatch on the top tier.</summary>
    public const string Brake = "cage.brake";

    /// <summary>The registry's terminal in Marsh's room, and the recorder in the surveillance room that starts it all up again.</summary>
    public const string Files = "marsh.files", Surveillance = "watch.restart";

    /// <summary>The one file they came for, on the reading stand in the cage.</summary>
    public const string SparrowFile = "siege.file";

    /// <summary>Seconds of holding Use: the lift's brake, the files, the surveillance. First guesses.</summary>
    public const float BrakeSeconds = 2.5f, FilesSeconds = 5f, SurveillanceSeconds = 4f;

    private static void BuildDevices(LevelBuilder b)
    {
        b.Prop("cage.brake.stand", Cage, new Vector3(13f, StacksY, 6.9f), new Vector3(13.5f, StacksY + 1f, 7.3f), "crane_steel", 1f);
        b.Device(new DeviceDef
        {
            Id = Brake, Room = Cage, Position = new Vector3(13.25f, StacksY + 1.1f, 7.32f), Kind = DeviceKind.Recorder, UseSeconds = BrakeSeconds, Needed = true, Armoured = true,
            Says = new DeviceWords("LET OFF THE LIFT'S BRAKE", "BRAKE OFF", "THE BOOK LIFT'S HATCH IS FREE, ON THE TOP TIER"),
        });
        b.Device(new DeviceDef
        {
            Id = Files, Room = MarshRoom, Position = new Vector3(18.66f, FirstY + 1f, 8.1f), Kind = DeviceKind.Recorder, UseSeconds = FilesSeconds, Needed = true, Armoured = true,
            Says = new DeviceWords("WIPE THE FILES", "FILES WIPED", "SPARROW'S FILE FIRST. THEN THE REST"),
        });
        b.Device(new DeviceDef
        {
            Id = Surveillance, Room = Watch, Position = new Vector3(7.6f, BelowY + 1f, 17.28f), Kind = DeviceKind.Recorder, UseSeconds = SurveillanceSeconds, Needed = true, Armoured = true,
            Says = new DeviceWords("RESTART THE SURVEILLANCE", "SURVEILLANCE RUNNING", "THE MONITORS COME UP: SIX MEN IN THE HALL"),
        });

        // The wall of monitors: dead until then.
        Vector3 low = new(1f, BelowY + 0.95f, 17.9f), high = new(8.4f, BelowY + 2.6f, 17.96f);
        b.Staged("watch.monitors.dark", Watch, low, high, "monitors_dark", 1.65f);
        b.Staged("watch.monitors.lit", Watch, low, high, "monitors", 1.65f);
        b.Item(SparrowFile, Cage, new Vector3(16.8f, StacksY + 1.05f, 10.95f), ItemKind.Quest);

        // Two vests: one with Hask, before the men who come in at the typing pool's windows (a bot that is
        // good died there on Secret Agent eight times in eight without it), one before the stacks. Covert goes without, as everywhere.
        b.Item("siege.vest.1", Chief, new Vector3(25f, SecondY, 8f), ItemKind.Armour);
        b.Item("siege.vest.2", Lobby, new Vector3(19.6f, BelowY, 19.3f), ItemKind.Armour);
    }

    // Who says what over the radio, and when. Hask's lines about the file are all true, and none of them
    // says whose it is or where he is (ACT2_STORY §3: he may be evasive, never false).
    private static readonly RadioCueDef[] Cues =
    [
        new("A narrow passage, and one way along it") { Rooms = [SecondWest], Seen = true },
        new("First floor. Marsh is past the typing pool. I'd mind those windows.") { Rooms = [FirstWest] },
        new("Her terminal. One file goes first, before anything else in the place. Sparrow's.") { Rooms = [MarshRoom] },
        new("My old office. Two of the typists went in there. Try not to hit the bookcase.") { Rooms = [FirstEast] },
        new("That door's the ground floor. A good many of them behind it. Keep going down.") { Rooms = ["bs.g"] },
        new("They've left themselves the lights. Quill will be in the duty room.") { Rooms = [BelowCorridor] },
        new("This isn't our channel. It's theirs. Listen.") { Rooms = [Lobby] },
        new("Fewer men, Captain, not less. You have fewer now than when you began that sentence.") { Rooms = [Lobby, "s.foot", TopEast], Voice = StroudVoice },
        new("Behind that grille is the book lift. It's braked, from inside the cage.") { Rooms = [TopEast] },
        new("There is one file in that cage which I should like. They may keep the house.") { Rooms = [FloorSouth, FloorNorth], Voice = StroudVoice },
    ];

    /// <summary>The name of the voice picked up on the captured radio (ACT2_STORY §2: Stroud, not named here).</summary>
    public const string StroudVoice = "sr";

    private static MissionDef Mission() => new("Siege")
    {
        Place = "The Registry",
        When = "0320 hours. A storm",
        NoOrder = true,
        Burnt = true,
        Agent = "EAGLET",
        Briefing =
        [
            "The Registry stopped answering before midnight. Eight of our own are inside, Hask among them. Nobody left can sign this.",
            "Nobody is watching the roof. Go in by it, free whoever you find, and take the house back.",
            "They want something. Find out what before",
        ],
        Notes =
        [
            new DossierNote("quill", "In the locker by the helicopter, in case of a bad day: one Krieg, one pistol, three grenades, three trip bombs. The bombs make no exceptions. Do step over your own. Pemberton did not, and is now left-handed."),
            new DossierNote("marsh", "If this has come out of its envelope then I am late home and cross about it. The torch is on the hook. Bring it back. O."),
        ],

        // A first guess: eleven minutes for someone who fights the whole way and does not stop to look.
        TargetSeconds = 660f,

        // A house taken back by force, with men coming through its windows at you.
        BadgesNotOffered = [BadgeKind.NeverSeen, BadgeKind.NoKills],
        Torch = Torch,
        Senses = Senses,
        Fires = [new FireDef(PoolFire, FirstY) { DamagePerSecond = 16f }],
        Cues = Cues,
        Loadout =
        [
            new LoadoutItem("krieg"), new LoadoutItem("crimson8") { FormLocked = true }, new LoadoutItem("grenade", 3), new LoadoutItem("trip_bomb", 3),
        ],
        SafeRooms = RoofRooms,
        RadioAfter = "hask",
        Unlocks = [new UnlockDef("brake", LiftHatch, TopTierY)],
        Breaches =
        [
            // Under the windows in the card index, which there is no way on but through; and anywhere in the typing pool.
            new BreachDef(IndexWave, Ways("index", IndexWindows.Length)) { Box = [10f, 0f, 19.7f, 5.5f], Heights = [SecondY - 0.5f, SecondY + 1.5f], Patient = true, RopesFrom = Archive.RoofY },
            new BreachDef(TypingWave, Ways("typing", TypingWindows.Length)) { Box = [0f, 4.5f, 9.7f, 11f], Heights = [FirstY - 0.5f, FirstY + 1.5f], Patient = true, RopesFrom = Archive.RoofY },
        ],
        Parties =
        [
            new PartyDef(BackStairWave) { Box = [0f, 11.3f, 24f, 13.7f], Heights = [BelowY - 0.5f, BelowY + 1.5f] },
            new PartyDef(StacksWave) { After = "file", AfterSeconds = 2f, Call = "MORE OF THEM ON THE STAIR" },
        ],
        PartiesPressFrom = BackStairWave,
        Reception = new ReceptionDef(["lift.1", LiftTop], Surveillance, UnwarnedWave, ReadyWave)
        {
            UnwarnedRadio = "I can see the hall. Six, and every one of them is watching the front door.",
            ReadyRadio = "They have our cameras, Eaglet, and they have seen you. Come out of that hatch ready.",
        },
        Changes = [new SceneChangeDef("watch") { WhenWorked = Surveillance, Hides = ["watch.monitors.dark"], Shows = ["watch.monitors.lit"] }],
        Objectives =
        [
            new ObjectiveDef("hask", ObjectiveKind.Rescue, "Free Hask, held in the Chief's office")
            {
                Targets = [Hask], Radio = "I'm on the roof, and I have their radio. Marsh is below you. Go down.",
            },
            new ObjectiveDef("staff", ObjectiveKind.Rescue, "Free Marsh and Quill") { Targets = [Marsh, Quill] },
            new ObjectiveDef("others", ObjectiveKind.Rescue, "Free the five others, and lose as few as you can") { Targets = Others, Allowed = [2, 1, 0] },
            new ObjectiveDef("wipe", ObjectiveKind.Use, "Wipe the Registry's files in Marsh's room") { Targets = [Files], From = FromSecret, Radio = "Thank you. That was the one that mattered." },
            new ObjectiveDef("watch", ObjectiveKind.Use, "Restart the surveillance below stairs")
            {
                Targets = [Surveillance], From = FromSecret, Radio = "Our eyes, not theirs. They won't know you're coming now.",
            },
            new ObjectiveDef("elite", ObjectiveKind.Eliminate, "Take out the elite team at the cage") { Targets = Elite, From = "covert" },
            new ObjectiveDef("file", ObjectiveKind.Collect, "Take the file they came for, in the cage") { Targets = [SparrowFile], Radio = "One file, out of all that. Don't open it. Bring it out." },
            new ObjectiveDef("brake", ObjectiveKind.Use, "Let off the book lift's brake in the cage") { Targets = [Brake] },
            new ObjectiveDef("out", ObjectiveKind.Escape, "Leave by the front door") { Targets = [Street] },
        ],
    };

    private static BreachWay[] Ways(string id, int count) => [.. Enumerable.Range(1, count).Select(i => new BreachWay($"pane.{id}.{i}", $"land.{id}.{i}"))];
}
