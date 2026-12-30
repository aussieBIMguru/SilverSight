using System.Numerics;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What there is to do, what is worked to do it, and who says what about it.
public static partial class Fortress
{
    /// <summary>The compound's main switch; the moulding in the music room; and where the QuillWorm goes in.</summary>
    public const string MainSwitch = "generators.switch", Moulding = "music.moulding", Console = "lab.console";

    /// <summary>What there is to find: the drawing of the house, the sealed sample, and the hidden evidence.</summary>
    public const string Drawing = "fortress.villa_drawing", Sample = "fortress.sealed_sample", StandingOrder = "fortress.standing_order";

    /// <summary>The two power cuts: out of doors, where there is still a sky, and in the house, where there is nothing.</summary>
    public const string CutOutside = "compound", CutHouse = "house";

    /// <summary>What the main lab's screen shows, over and over.</summary>
    public static IReadOnlyList<string> Scenes { get; } = ["screen.tanks", "screen.ward", "screen.plane"];

    /// <summary>
    /// How it goes once the worm is in, in seconds: the shields, the bells, the men, and the guns that Quill turns round. Set by how long
    /// the lines take, and held to them by a test.
    /// </summary>
    public const float ShieldSeconds = 25f, BellSeconds = 38f, MenSeconds = 40f, GunsJoinSeconds = 44f;

    /// <summary>How well they shoot here, against the usual, with two vests in the place; the hardest clearance has none and its own number. By bots, not yet played.</summary>
    public const float GuardsAimScale = 0.27f, HardestAimScale = 0.42f;

    private static void BuildThings(LevelBuilder b)
    {
        b.Device(new DeviceDef
        {
            Id = MainSwitch, Room = Generators, Position = new Vector3(50.94f, MiddleY + 1.3f, 49f), Kind = DeviceKind.Recorder, UseSeconds = 2.5f, Armoured = true, Needed = true,
            Says = new DeviceWords("PULL THE MAIN SWITCH", "THE POWER IS OFF", "THE COMPOUND'S POWER IS OFF"),
        });

        // It gives nothing away: no prompt at all until the drawing says what it is.
        b.Device(new DeviceDef
        {
            Id = Moulding, Room = Music, Position = new Vector3(45.94f, VillaY + 1.4f, -8.7f), Kind = DeviceKind.Recorder, UseSeconds = 0.8f, Bare = true, Armoured = true, Needed = true, Wants = Drawing,
            Says = new DeviceWords("PRESS THE MOULDING", "IT GIVES", "THE WALL MOVES"),
        });
        b.Device(new DeviceDef
        {
            Id = Console, Room = MainLab, Position = new Vector3(-28.86f, LabY + 1.15f, -6f), Kind = DeviceKind.Recorder, UseSeconds = 6f, Armoured = true, Needed = true,
            Says = new DeviceWords("INSTALL THE QUILLWORM", "QUILLWORM INSTALLED", "QUILLWORM INSTALLED"),
        });

        b.Item(Drawing, Study, new Vector3(-5f, VillaY + 0.88f, -10.7f), ItemKind.Quest);
        b.Item(Sample, ColdStore, new Vector3(20f, LabY + 0.98f, -19.7f), ItemKind.Quest);
        b.Item(StandingOrder, GuardRoom, new Vector3(47f, LabY + 0.86f, 4.6f), ItemKind.Quest);

        // Two vests, for a mission that has all of it to do again on the way out: one with the generators, one down below.
        b.Item("generators.vest", Generators, new Vector3(43f, MiddleY, 49.4f), ItemKind.Armour);
        b.Weapon("generators.krieg", Generators, new Vector3(41.7f, MiddleY + 1.24f, 44.5f), "krieg");
        b.Item("guardroom.vest", GuardRoom, new Vector3(39f, LabY, 5.2f), ItemKind.Armour);
        b.Weapon("guardroom.krieg", GuardRoom, new Vector3(43.4f, LabY + 0.84f, 4.6f), "krieg");
        b.Weapon("pantry.stun", Pantry, new Vector3(39f, VillaY + 0.96f, 13.4f), "stun_grenade");
    }

    /// <summary>The lamps on the house's own supply, which come up red some way in: a room, and where in it.</summary>
    private static readonly (string Room, float X, float Z)[] EmergencyLamps =
    [
        (Hall, 20f, 6f), (Hall, 20f, 14f), (Gallery, 30.3f, 1f), (Gallery, 30.3f, 13f), (Dining, 39f, 2.6f), (Pantry, 39f, 13f), (Music, 39f, -7f), (Music, 39f, -14f), (Library, 28f, -10f), (Library, 18f, -10f), (WinterGarden, 8f, -10f), (Study, -4.6f, -11f),
    ];

    private static readonly string[] HouseRooms = [Hall, Gallery, Dining, Pantry, Music, Library, WinterGarden, Study, Closet];

    private static string EmergencyId(int i) => $"emergency.{i + 1}";

    /// <summary>Hangs the emergency lamps, dark until their moment.</summary>
    private static void BuildEmergencyLamps(LevelBuilder b)
    {
        for (int i = 0; i < EmergencyLamps.Length; i++)
        {
            (string room, float x, float z) = EmergencyLamps[i];
            b.Lamp(EmergencyId(i), room, new Vector3(x, b.RoomOf(room)!.CeilingY - 0.15f, z), RedLight, 8f, breakable: false);
        }
    }

    private static RadioCueDef Hask(string line) => new(line) { Caption = "HASK" };

    private static RadioCueDef Quill(string line) => new(line) { Voice = Raid.QuillVoice, Caption = "QUILL" };

    private const string LightsOut = "Lights out. Goggles on. They'll have thought of that, so don't expect them to be blind.",
        FrontClear = "That's the front clear. The team is coming up behind you. Stand away from those doors.",
        ShaftFound = "There's a shaft on that drawing with no door to it. The music room, east wall. You've walked past it.",
        WallMoved = "It moved, didn't it? One does wish they would simply buy a door.",
        SampleTaken = "Is it sealed? Good. Keep it sealed. I can't make a cure for something I have never met.",
        PrisonersFree = "Tell them to stay where they are. The next people through that door will be ours.";

    private static RadioCueDef[] Cues =>
    [
        Hask("The team is ten minutes behind you, Eaglet. They need the lights out and the front steps clear.") with { Rooms = [Landing, Garden], NotBefore = 2.5f, UnlessDone = "power" },
        Quill("That wall is moving. Walls oughtn't. They fire for three seconds, and then they have to reload. Go then.") with { Rooms = [GateCourt], UnlessDone = "power" },
        Hask("The generators are off the end of this terrace. Those gates won't open until they stop.") with { Rooms = [Middle], UnlessDone = "power" },
        Hask("Leave them to it, Eaglet. There's a way down somewhere in that house. Find out where.") with { Rooms = [Hall, FrontDoorway], UnlessDone = "drawing" },
        Hask("The study is in the far wing. If anybody kept a drawing of the place, it'll be in there.") with { Rooms = [Dining], UnlessDone = "drawing" },
        Hask("Whatever they make down there, they dress for it. Mind what you touch.") with { Rooms = [Reception], UnlessDone = "hack" },
        Hask("Those tanks. I don't know what's in them, and I don't want to find out. Keep your fire off them.") with { Rooms = [Airlock], UnlessDone = "hack" },
        Hask("It's gone very quiet in there, and I don't like it. Pick your shots.") with { Rooms = [PassageTwo], UnlessDone = "hack" },

        // The worm is in: what it finds, what Quill does about it, and who was listening.
        Quill("Eaglet, don't touch anything. That is an experimental viral agent, and you are standing in the middle of it.") with { WhenDone = "hack", AfterSeconds = 1f },
        Quill("I have it. The master plan, and the main base: Haven. It's in the Arctic Circle. All of this goes there tomorrow.") with { WhenDone = "hack", AfterSeconds = 9f },
        Quill("Blast shields, up. Why were they ever down? One would think it was all for show. As if they knew we'd find it.") with { WhenDone = "hack", AfterSeconds = 19f },
        new RadioCueDef("Clever little bird, but we're one step ahead of you as always.") { Voice = Chambers.StroudVoice, Caption = "STROUD", WhenDone = "hack", AfterSeconds = 29f },
        Hask("Get out of there, Eaglet.") with { WhenDone = "hack", AfterSeconds = 34.5f },
        Quill("I have their guns. Do keep to the middle of the path.") with { WhenDone = "hack", AfterSeconds = 37f },
        Hask("We can't destroy it. We can shut it in. The teams are on their way. Get back to the boat.") with { WhenDone = "hack", AfterSeconds = 41f },
        Hask("The hall is ours. The gardens aren't. Straight down to the water, and don't stop to argue.") with { Rooms = [Hall], OnlyAfter = "hack" },

        new RadioCueDef("SIGNED YESTERDAY: LEAVE THE TANK SHIELDS DOWN") { WhenTaken = StandingOrder, Seen = true },

        // Said by the objectives as they are done. Listed for whose voice and name they have.
        .. ((string[])[LightsOut, FrontClear, PrisonersFree]).Select(Hask), .. ((string[])[ShaftFound, WallMoved, SampleTaken]).Select(Quill),
    ];

    /// <summary>Where in the second laboratory the player has to be for the ambush: past the first bench, and not in the doorway.</summary>
    private static readonly float[] AmbushBox = [-8f, -14f, 5f, 2f];

    private static MissionDef Mission(DroneGunDef[] guns, string[] litWindows) => new("Fortress")
    {
        Place = "A private island, off Italy",
        When = "Present day. 0130 hours",
        Agent = "EAGLET",
        SignedBy = "E. Hask",
        SignedAs = "Chief",
        Briefing =
        [
            "The address was in the plans you brought home from the castle. A villa on an island of its own, with a wall round it, and nobody in the village will say who lives there.",
            "Go up through the terraces ahead of the team. Put out the lights, and clear the front steps. They will take the house. You will take whatever is underneath it.",
            "It has cost us a good deal to be early for once. Let us not be seen to enjoy it.",
        ],
        Notes =
        [
            new DossierNote("quill", "Night vision, on the usual button. The QuillWorm knows its own way about. If you should find anything in a sealed bottle, I would like it to stay in the bottle."),
            new DossierNote("marsh", "The household has guns in its walls. I mean that exactly. Our man was the gardener, and he left in a hurry. O."),
        ],
        Loadout = [new LoadoutItem("crimson8"), new LoadoutItem("krieg"), new LoadoutItem("stun_grenade", 2)],
        TargetSeconds = 1080f,
        Goggles = new GogglesDef(),
        Senses = new SensesDef { AimScale = GuardsAimScale, HardestAimScale = HardestAimScale },

        // A battle from the first garden to the boat, with bells of its own.
        BadgesNotOffered = [BadgeKind.NeverSeen, BadgeKind.NoKills, BadgeKind.NoAlarm],
        RadioTakesTurns = true,
        FullMusicFrom = "hack",
        AlarmSeconds = 40f,
        PowerCuts =
        [
            new PowerCutDef(CutOutside) { After = "power", Rooms = OutsideRooms, AmbientShare = 0.5f },
            new PowerCutDef(CutHouse)
            {
                After = "power", Rooms = HouseRooms, AmbientShare = 0.08f,
                Emergency = new EmergencyDef("drawing", [.. EmergencyLamps.Select((_, i) => EmergencyId(i))]) { Rooms = HouseRooms, Message = "EMERGENCY LIGHTING" },
            },
        ],
        Bells = [new BellDef("drawing", 2.5f), new BellDef("hack", BellSeconds)],
        DroneGuns = guns,
        Tanks = new TanksDef([.. Tanks.Select(tank => tank.Id)]) { Message = "A TANK HAS BROKEN", ShieldedAfter = "hack", ShieldedAfterSeconds = ShieldSeconds },
        Allies = new AlliesDef([.. TheTeam], "clear") { Lines = [TeamPads("doors"), TeamPads("inside")], Health = 1500f, HitChance = 0.3f, ShotSeconds = 1.1f },
        StormDoors = new StormDoorsDef([DoorWest, DoorEast], new Vector3(FrontDoor.X, VillaY + 1.4f, FrontDoor.Y + 0.2f)) { Wave = HallWave, WaitSeconds = 34f, Ready = 6 },
        Lift = new LiftDef(Moulding, [new LiftStop(CarTop, LiftDoor, VillaY), new LiftStop(CarLow, LiftDoor, LabY)]) { ReturnsAfter = "hack", TravelSeconds = 8f, NotYetMessage = "NOT WITHOUT WHAT YOU CAME FOR" },
        Parties = [new PartyDef(AmbushWave) { Box = AmbushBox, Heights = [LabY - 1f, LabY + 1f] }],
        PartiesPressFrom = AmbushWave,
        Reinforcements =
        [
            new ReinforcementsDef("drawing", HouseWaves) { UntilRooms = [CarTop], WhileIn = HouseRooms, FirstSeconds = 7f, EverySeconds = 13f },
            new ReinforcementsDef("hack", LabReturnWaves) { UntilRooms = [CarLow], WhileIn = [.. LabRooms], FirstSeconds = MenSeconds, EverySeconds = 9f },
            new ReinforcementsDef("hack", HouseReturnWaves) { WhileIn = HouseRooms, FirstSeconds = MenSeconds, EverySeconds = 10f },
            new ReinforcementsDef("hack", TerraceReturnWaves) { WhileIn = OutsideRooms, FirstSeconds = MenSeconds, EverySeconds = 7f, MostUp = 4, NearestMetres = 9f },
        ],
        Changes =
        [
            new SceneChangeDef("power") { Hides = litWindows },
            new SceneChangeDef("hack") { AfterSeconds = ShieldSeconds, Moves = [.. Tanks.Select(tank => ShieldOf(tank.Id))], Travel = new Vector3(0f, ShieldHigh, 0f), TravelSeconds = 1.6f, Message = "BLAST SHIELDS UP" },
        ],
        Slides = [new SlidesDef([.. Scenes], 4f)],
        Unlocks =
        [
            new UnlockDef("power", WestGate, MiddleY) { Opens = true, HoldsGuards = true, Wave = GateWave, Message = "THE GATES HAVE LET GO" },
            new UnlockDef("power", EastGate, MiddleY) { Opens = true, HoldsGuards = true },
            new UnlockDef("way", PanelDoor, VillaY) { Opens = true, HoldsGuards = true },
        ],
        Cues = Cues,
        Objectives =
        [
            new ObjectiveDef("power", ObjectiveKind.Use, "Cut the power to the compound") { Targets = [MainSwitch], Radio = LightsOut },
            new ObjectiveDef("clear", ObjectiveKind.Eliminate, "Clear the front steps for the assault team") { Targets = [.. FrontGuards], DownWillDo = true, After = "power", Radio = FrontClear },
            new ObjectiveDef("drawing", ObjectiveKind.Collect, "Find a drawing of the villa") { Targets = [Drawing], After = "clear", Radio = ShaftFound },
            new ObjectiveDef("way", ObjectiveKind.Use, "Find the way down") { Targets = [Moulding], After = "drawing", Radio = WallMoved },
            new ObjectiveDef("tanks", ObjectiveKind.Avoid, "Keep the tanks whole") { Rule = AvoidRule.Tanks, After = "way" },
            new ObjectiveDef("hack", ObjectiveKind.Use, "Hack the main laboratory") { Targets = [Console], After = "way" },
            new ObjectiveDef("sample", ObjectiveKind.Collect, "Take a sealed sample from the cold store") { Targets = [Sample], From = FromSecret, After = "way", Radio = SampleTaken },
            new ObjectiveDef("prisoners", ObjectiveKind.Rescue, "Free the test prisoners") { Targets = [.. Prisoners], From = FromCovert, After = "way", Radio = PrisonersFree },
            new ObjectiveDef("out", ObjectiveKind.Escape, "Get back to the boat") { Targets = [Landing], After = "hack" },
        ],
    };
}
