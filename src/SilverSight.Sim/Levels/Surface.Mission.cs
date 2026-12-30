using System.Numerics;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What there is to do on the ice, what is worked to do it, and what is said about it. The three outposts are taken in any order, so
// everything here goes by how many are done and never by which.
public static partial class Surface
{
    /// <summary>The objective about the three relays: it is what everything that comes over the snow counts.</summary>
    public const string Relays = "relays";

    /// <summary>The relay in each outpost: west, east, south.</summary>
    public static IReadOnlyList<string> RelayDevices { get; } = ["relay.one", "relay.two", "relay.three"];

    /// <summary>Where the camera is pointed through the window, the photograph it takes, and the hidden evidence.</summary>
    public const string RunwaySpot = "two.runway", RunwayPhoto = "surface.runway_photograph", Berths = "surface.berth_list";

    /// <summary>Where the mission starts: the ridge south of the lake, under the player's own helicopter.</summary>
    public const float StartX = 75f, StartZ = 81f;

    /// <summary>Seconds of holding Use for a relay, and for the last of them, which takes the QuillWorm. First guesses.</summary>
    public const float RelaySeconds = 2.4f, WormSeconds = 3.2f;

    /// <summary>Seconds from the last helicopter going down to the doors: once it has gone up under the ice, on Agent; and as long as the worm needs on the other two. First guesses.</summary>
    public const float DoorsSoonSeconds = 12f, WormWorksSeconds = 60f;

    /// <summary>How well they shoot, against the usual, and on the hardest clearance. Open ground, so less than most places. First guesses.</summary>
    public const float GuardsAimScale = 0.085f, HardestAimScale = 0.18f;

    /// <summary>
    /// The cartridges on the wall by each outpost's door, out in the open: a helicopter takes a lot of rounds, there is no launcher, and nobody
    /// may be left with one overhead and nothing to fire at it.
    /// </summary>
    public static IReadOnlyList<Vector3> Cartridges { get; } = [new(OutpostDeep + 0.03f, 1.35f, 57.3f), new(LandX - OutpostDeep - 0.03f, 1.35f, 57.3f), new(77.3f, 1.35f, 97.97f)];

    private static void BuildThings(Field field)
    {
        LevelBuilder b = field.Builder;
        for (int i = 0; i < Cartridges.Count; i++)
        {
            Vector3 at = Cartridges[i];
            b.Button($"cartridges.{i + 1}", field.At(i == 0 ? at.X + 0.6f : i == 1 ? at.X - 0.6f : at.X, i == 2 ? at.Z - 0.6f : at.Z, "cartridges"), at, ButtonAction.Ammo, "button_ammo");
        }

        Relay(b, RelayDevices[0], OneRelay, new Vector3(1.95f, 1.25f, 55f));
        Relay(b, RelayDevices[1], TwoRelay, Silos[1] + new Vector3(0f, 1.25f, SiloOut - 0.95f));
        Relay(b, RelayDevices[2], ThreeRelay, Silos[2] + new Vector3(0f, 1.25f, SiloOut - 0.95f));

        b.Device(new DeviceDef
        {
            Id = RunwaySpot, Room = TwoGallery, Position = new Vector3(149.3f, 1.5f, 51f), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Camera, Holds = RunwayPhoto, From = FromSecret, Bare = true, Armoured = true,
        });

        b.Item(Berths, ThreeRadio, new Vector3(88f, 0.8f, 103.5f), ItemKind.Quest);

        // Two, and no more: there is a last stand to get through (none on the hardest clearance, as everywhere).
        b.Item("stores.vest", OneStores, new Vector3(22.6f, 0f, 60f), ItemKind.Armour);
        b.Item("quarters.vest", TwoQuarters, new Vector3(129.8f, 0f, 51.6f), ItemKind.Armour);

        // For the man at the controls, if you would rather.
        b.Weapon("lockers.longacre", TwoLockers, new Vector3(130f, 0.86f, 65f), "longacre");
        b.Weapon("workshop.krieg", ThreeWorkshop, new Vector3(67.6f, 0.92f, 102.2f), "krieg");
        b.Weapon("bunks.krieg", OneBunks, new Vector3(23f, 0f, 51.6f), "krieg");
    }

    private static void Relay(LevelBuilder b, string id, string room, Vector3 at) => b.Device(new DeviceDef
    {
        Id = id, Room = room, Position = at, Kind = DeviceKind.Recorder, UseSeconds = RelaySeconds, Armoured = true, Needed = true, Set = Relays,
        Says = new DeviceWords("PUT OUT THE RELAY", "RELAY OUT", "RELAY OUT"),
        LastSays = new DeviceWords("INSTALL THE QUILLWORM", "QUILLWORM INSTALLED", "QUILLWORM INSTALLED"), LastUseSeconds = WormSeconds,
    });

    private const string WormIn = "It's in. The relay is off, and the worm has gone to see about those doors.", PhotoTaken = "I have the photograph. That is a great many seats, and not one return ticket.", InYouGo = "Whatever fires those missiles is in there. In you go, Eaglet.",
        DumpGone = "I saw that from here. They won't be flying far on what's left.", HeliOneDown = "That's one of them under the ice.", HeliTwoDown = "Through the ice, tail and all. Good shooting.",
        HeliThreeDown = "That was the last of them. The sky is yours, Eaglet.", DoorsOpen = "There we are. Front doors. Do wipe your feet.";

    private static RadioCueDef Hask(string line) => new(line) { Caption = "HASK" };

    private static RadioCueDef Quill(string line) => new(line) { Voice = Raid.QuillVoice, Caption = "QUILL" };

    /// <summary>The bunker's own voice, over the loudspeakers in all three outposts and on the masts outside.</summary>
    private static RadioCueDef Speakers(string line) => new(line) { Voice = "x", Loudspeaker = true };

    private static RadioCueDef[] Cues() =>
    [
        // On the way in, while there is nothing to do but listen.
        Hask("Three outposts, and a relay in each. Put all three out, and those doors are ours.") with { Box = Everywhere, NotBefore = 2f, UnlessDone = Relays },
        Hask("Take them in any order you like. One west, one east, and one to the south, behind you.") with { Follows = true, UnlessDone = Relays },

        // At the window. What is to be seen, and then Gavin's own line, word for word, in the two breaths it takes. First in the list of
        // all that may be waiting to be said: the second half was once lost, or came after the photograph. Nobody crosses the gallery to the
        // relay without coming into this, whether they go up to the window or not.
        Hask("Planes, on that runway. They've landed, and not one of them looks like leaving.") with { Box = RunwayInView },
        Hask("Eaglet, it looks like Haven is where Meridian will wait out the virus.") with { Follows = true },
        Hask("We don't yet know where they are targeting, but this is looking like high stakes already.") with { Follows = true },

        // Each is as true outside as in, because by the time the air is clear the player may be either.
        Hask("That's one relay gone, and they've noticed. There's company coming.") with { WhenDone = Relays, DoneCount = 1, AfterSeconds = 1f },

        // The second opens the shafts under all three (Surface.Silos.cs), and the notice comes as the missiles do. Hask's line is Gavin's own.
        Speakers("Launch silos open. Missile launch in T minus fifteen minutes, and counting.") with { WhenDone = Relays, DoneCount = AfterTwo, AfterSeconds = SiloOpenAfter + SiloDoorSeconds + 0.5f },
        Hask("Christ, Eaglet, we're going to have to disarm these missiles.") with { Follows = true },
        Quill("The last relay is where my worm goes in. After that, whoever is counting has to open the door to us.") with { Follows = true, UnlessDone = Relays },
        Speakers("Missile launch in T minus ten minutes.") with { WhenDone = Relays, DoneCount = AfterTwo, AfterSeconds = SiloOpenAfter + SiloDoorSeconds + 300.5f },
        Hask(PhotoTaken) with { WhenDone = "planes" },
        Hask("Their fuel is to the north-east, by the red lamp. Shoot the drums, and the tank goes too.") with { Box = Everywhere, NotBefore = 26f, UnlessDone = "dump", From = FromCovert },

        // The first only stays to fight on the hardest clearance. Nothing brings it down where it doesn't, and somebody has to say so.
        Hask("That isn't one of ours. Save your rounds, it's only dropping men.") with { WhenHelicopter = FirstHeli, CutsIn = true, Upto = FromSecret },
        Hask("That isn't one of ours. Get to some cover.") with { WhenHelicopter = FirstHeli, CutsIn = true, From = FromCovert },

        Hask("It isn't leaving. There's a fuel tank on each side of it, Eaglet.") with { WhenHelicopterFights = FirstHeli, CutsIn = true },
        Hask("That one is staying to fight. Go for the tanks, or for the pilot if you're sure of the shot.") with { WhenHelicopterFights = SecondHeli, CutsIn = true },
        Hask("This is the last one. Tanks or pilot, and don't be standing on the ice underneath it.") with { WhenHelicopterFights = ThirdHeli, CutsIn = true },

        // Where there is a stand to make; on Agent there is none, and what the stand's end says is said as the doors go.
        Quill("The worm is at their front door now. Do stay alive until it opens.") with { WhenDone = ThirdHeli, AfterSeconds = 4f, UnlessDone = "stand" },
        Quill(DoorsOpen) with { WhenDone = ThirdHeli, AfterSeconds = DoorsSoonSeconds, Upto = FromAgent },

        // As each goes through the ice, and not as it is hit.
        Hask(HeliOneDown) with { WhenHelicopterDown = FirstHeli },
        Hask(HeliTwoDown) with { WhenHelicopterDown = SecondHeli },
        Hask(HeliThreeDown) with { WhenHelicopterDown = ThirdHeli },

        // Once the doors are open, and never at shut ones.
        Hask(InYouGo) with { Box = Apron, OnlyAfter = "stand" },
        Hask(InYouGo) with { Box = Apron, OnlyAfter = ThirdHeli, AfterSeconds = DoorsSoonSeconds + 1f, Upto = FromAgent },

        new RadioCueDef("FORTY BERTHS IN HAVEN, ALL IN ONE HAND. TWO CROSSED OUT") { WhenTaken = Berths, Seen = true },

        // Said by the objectives as they are done. Listed for whose voice and name they have.
        Hask(DumpGone), .. ((string[])[WormIn, DoorsOpen]).Select(Quill),
    ];

    /// <summary>The part of the gallery from which the planes are seen: all but the first few steps of it.</summary>
    public static readonly float[] RunwayInView = [141f, 44f, LandX, 58f];

    /// <summary>The whole of the land, the bunker's mouth and the air over it; and the ground before the great doors.</summary>
    private static readonly float[] Everywhere = [0f, BunkerFace - 30f, LandX, LandZ], Apron = [56f, BunkerFace, 94f, -12f];

    private static MissionDef Mission(Field field)
    {
        field.Builder.Pad(StartPad, field.At(StartX, StartZ, StartPad), field.On(StartX, StartZ), FaceNorth);
        return new MissionDef("Surface")
        {
            Place = "Inside the Arctic Circle",
            When = "Present day. Noon, or what passes for it",
            Agent = "EAGLET",
            SignedBy = "E. Hask",
            SignedAs = "Chief",
            Briefing =
            [
                "Haven. It is a bunker the size of a village, on the edge of the ice, and its doors are shut. Three outposts stand round it. Each has a relay, and the three together hold those doors.",
                "We shall put you down in the middle of it by rope. They will hear you coming from a long way off, so I shan't pretend that this is a quiet one. Put out the relays, in whatever order you like.",
                "Quill's worm goes in at the last. Nobody else can get to you out there. I wish that I could tell you otherwise.",
            ],
            Notes =
            [
                new DossierNote("quill", "The QuillWorm wants the last relay, not the first. It likes to know that it is needed. It has been told about the cold and is being very brave."),
                new DossierNote("marsh", "Their helicopters carry spare fuel in a tank on either side. It isn't armoured. One would think that somebody had said something. O."),
            ],
            Loadout = [new LoadoutItem("crimson8"), new LoadoutItem("krieg"), new LoadoutItem("grenade", 3)],
            Kit = [ItemKind.Camera],
            TargetSeconds = 900f,
            RopeIn = new RopeInDef(Ours) { Message = "USE, JUMP OR FIRE TO GO SOONER" },
            RadioTakesTurns = true,
            FullMusicFrom = Relays,

            // A battle from the first step to the last.
            BadgesNotOffered = [BadgeKind.NeverSeen, BadgeKind.NoKills, BadgeKind.NoAlarm],
            Senses = new SensesDef { AimScale = GuardsAimScale, HardestAimScale = HardestAimScale },
            Drops = Drops,
            Parties = [new PartyDef(Welcome) { Box = [0f, 0f, LandX, 98f], Heights = [-1f, 3.4f] }],
            PartiesPressFrom = Welcome,
            Reinforcements =
            [
                Comes(field, Relays, AfterFirst) with { AfterCount = AfterOne, FirstSeconds = 3f, EverySeconds = 9f },
                Comes(field, Relays, AfterSecond) with { AfterCount = AfterTwo, FirstSeconds = 3f, EverySeconds = 9f },
                Comes(field, Relays, AfterThird) with { FirstSeconds = 3f, EverySeconds = 10f },
                Comes(field, ThirdHeli, LastStand) with { FirstSeconds = 5f, EverySeconds = 8f, MostUp = 5 },
            ],
            Unlocks =
            [
                new UnlockDef(ThirdHeli, GreatDoors, 0f) { Opens = true, HoldsGuards = true, AfterSeconds = DoorsSoonSeconds, Upto = FromAgent, Message = "THE BUNKER'S DOORS ARE OPENING" },
                new UnlockDef(ThirdHeli, GreatDoors, 0f)
                {
                    Opens = true, HoldsGuards = true, AfterSeconds = WormWorksSeconds, From = FromSecret, Label = "QUILLWORM AT THE DOORS", Ends = "stand", Message = "THE BUNKER'S DOORS ARE OPENING",
                },
            ],
            Cues = Cues(),
            Changes = SilosOpen(field),
            Objectives =
            [
                new ObjectiveDef(Relays, ObjectiveKind.Use, "Put out the relays in the three outposts") { Targets = [.. RelayDevices], Radio = WormIn },
                new ObjectiveDef("planes", ObjectiveKind.Collect, "Photograph the planes on the runway") { Targets = [RunwayPhoto], From = FromSecret },
                new ObjectiveDef("dump", ObjectiveKind.Destroy, "Blow up the helicopters' fuel") { Targets = [FuelTank], From = FromCovert, Radio = DumpGone },
                new ObjectiveDef(FirstHeli, ObjectiveKind.Destroy, "Bring down the first helicopter") { Targets = [FirstHeli], From = FromCovert, After = Relays, AfterCount = AfterOne },
                new ObjectiveDef(SecondHeli, ObjectiveKind.Destroy, "Bring down the second helicopter") { Targets = [SecondHeli], From = FromSecret, After = Relays, AfterCount = AfterTwo },
                new ObjectiveDef(ThirdHeli, ObjectiveKind.Destroy, "Bring down the last helicopter") { Targets = [ThirdHeli], After = Relays },
                new ObjectiveDef("stand", ObjectiveKind.Hold, "Hold out while the QuillWorm works") { From = FromSecret, After = ThirdHeli, Radio = DoorsOpen },
                new ObjectiveDef("in", ObjectiveKind.Escape, "Get inside the bunker") { Targets = [Tunnel], After = "stand" },
            ],
        };
    }

    private static ReinforcementsDef Comes(Field field, string after, int[] waves) => new(after, waves) { WhileIn = field.Ground, NearestMetres = 14f, FurthestMetres = 150f, MostUp = 4 };
}
