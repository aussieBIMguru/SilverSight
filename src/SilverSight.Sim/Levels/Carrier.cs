using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// CARRIER, Act Three's first mission (R66): an aircraft carrier at sea at night. Sparrow goes up the anchor chain, aft through three areas
/// below without a soul being killed, up into the island, and down the flight deck with Eagle to the hangar and the jet in it.
/// </summary>
/// <remarks>
/// <para>
/// X runs to starboard (east), Z aft (south), Y up. The bow is to the north. The flight deck is at 0, the decks below it at
/// <see cref="LowY"/>, the engine room's floor at <see cref="EngineY"/> and the sea at <see cref="SeaY"/>. She makes way: the sea runs aft.
/// </para>
/// <para>
/// Each area below has two ways through it (R66, row 13). The engine room: across its floor, or along the catwalk over it. The quarters: down
/// the main passage, or through the berths, the washroom and the laundry. The command spaces: past the watchman and the camera, or through the
/// cable duct. Three things worth reading are each in a side room off the main way.
/// </para>
/// <para>
/// The bow and the engine room are in <c>Carrier.Bow.cs</c>; the quarters in <c>Carrier.Quarters.cs</c>; the command spaces and the island in
/// <c>Carrier.Command.cs</c>; the flight deck and the hangar in <c>Carrier.FlightDeck.cs</c>; who is aboard in <c>Carrier.People.cs</c>; what
/// there is to do in <c>Carrier.Mission.cs</c>.
/// </para>
/// </remarks>
public static partial class Carrier
{
    /// <summary>The level's one-word name, and the pad it starts at.</summary>
    public const string Bay = "carrier", StartPad = "bay.carrier";

    /// <summary>Bays that start part-way along, for trying a stretch: the same level.</summary>
    public static IReadOnlyList<string> StageBays { get; } = ["carrier.engines", "carrier.quarters", "carrier.command", "carrier.island", "carrier.hangar"];

    /// <summary>Heights, in metres: the decks below and their ceiling, the engine room's floor, the boat, and the sea.</summary>
    public const float LowY = -4f, LowTop = -0.8f, PassageTop = -1.4f, EngineY = -9f, BoatY = -17.6f, SeaY = -18f;

    /// <summary>The ends of the flight deck, and half its width.</summary>
    public const float BowZ = -250f, HangarZ = -2f, HalfWide = 24f;

    /// <summary>The line down the hull where the chain goes in, just ahead of the flight deck's own edge.</summary>
    private const float Hull = -250.4f;

    /// <summary>The rooms, by id, in the order they are come to.</summary>
    public const string Boat = "sea.boat", Water = "sea.water", Lookout = "sea.lookout", Hawse = "hawse", ChainRoom = "chain", EnginesFore = "engines.fore", EnginesForeFoot = "engines.fore.foot",
        Engines = "engines", Catwalk = "engines.catwalk", Stores = "engines.stores", EnginesAftFoot = "engines.aft.foot", EnginesAft = "engines.aft",
        Alley = "alley", Berths = "berths", Washroom = "washroom", Laundry = "laundry", Mess = "mess", Galley = "galley", Cabin = "cabin", Cross = "cross",
        Passage = "passage", Duct = "duct", Computers = "computers", ReadyRoom = "ready", Operations = "operations", FlagOffice = "flag", Trunk = "trunk", IslandHead = "island.head", Island = "island", Signals = "island.signals", Hangar = "hangar";

    /// <summary>The stretches of the flight deck, from the bow aft.</summary>
    public static IReadOnlyList<string> Decks { get; } = ["deck.1", "deck.2", "deck.3", "deck.4", "deck.5", "deck.6", "deck.7", "deck.8"];

    private const int North = LevelBuilder.North, East = LevelBuilder.East, South = LevelBuilder.South, West = LevelBuilder.West;
    private const float FaceNorth = 0f, FaceWest = 90f, FaceSouth = 180f, FaceEast = -90f;
    private const string FromSecret = "secret", FromCovert = "covert";

    private static readonly RoomLook PassageLook = new("carrier_bulkhead", "carrier_lino", "carrier_overhead");
    private static readonly RoomLook RoomsLook = new("carrier_bulkhead", "ship_lino", "carrier_overhead");
    private static readonly RoomLook WorksLook = new("haze_grey", "deck_plate", "carrier_overhead");
    private static readonly RoomLook GratingLook = new("haze_grey", "grating", "carrier_overhead");
    private static readonly RoomLook TiledLook = new("wall_tiles", "floor_tiles", "carrier_overhead");
    private static readonly RoomLook DimLook = new("cloth_slate", "carpet_grey", "carrier_overhead");
    private static readonly RoomLook Frame = new("door_frame", "deck_plate", "door_frame");

    /// <summary>A ship darkened for the night: red in the passages, white where there is work to be done, and next to nothing where people sleep. First guesses.</summary>
    private static readonly Vector3 RedLamp = new(1.05f, 0.24f, 0.16f), WhiteLamp = new(0.86f, 0.9f, 0.92f), WarmLamp = new(1f, 0.78f, 0.5f), ScopeGlow = new(0.16f, 0.72f, 0.42f), BlueGlow = new(0.25f, 0.45f, 0.95f);

    /// <summary>How little light hides somebody aboard, and how much gives them away. First guesses.</summary>
    public const float Dark = 0.24f, Lit = 0.5f;

    /// <summary>Added to how dark each room is: what eyes used to it make out. Still under <see cref="Dark"/> where people sleep and in the passages.</summary>
    private const float EyesShare = 0.065f;

    private static readonly Vector3 Night =new(0.3f, 0.33f, 0.42f), Overhead = new(0.02f, 0.03f, 0.06f), Horizon = new(0.11f, 0.15f, 0.23f);

    private static readonly DoorDef SteelDoor = new(DoorKind.Swing, "door_metal", OpenSeconds: 0.7f);
    private static readonly DoorDef WoodDoor = new(DoorKind.Swing, "door_panel", OpenSeconds: 0.5f);

    /// <summary>A door that waits for something done in the mission (<see cref="MissionDef.Unlocks"/>).</summary>
    private static readonly DoorDef HeldDoor = new(DoorKind.Swing, "door_metal", OpenSeconds: 0.8f, HoldSeconds: 0f, Locked: true);

    /// <summary>A locker tall enough to shut somebody in, which its id says it is; each of them stands on its room's floor.</summary>
    private static void Locker(LevelBuilder b, string room, float x0, float z0, float x1, float z1, int number = 1)
    {
        float y = b.RoomOf(room)!.FloorY;
        b.Prop($"{room}.locker.{number}", room, new Vector3(x0, y, z0), new Vector3(x1, y + 2f, z1), "lockers", 2f);
    }

    /// <summary>Below decks: how dark it is by itself, how it rings, and how far off the engines are.</summary>
    private static Func<RoomDef, RoomDef> Below(float light, float hum = 0.25f, float metres = 2f) => room => room with
    {
        Ambient = new Vector3(light + EyesShare, light + EyesShare, light * 1.06f + EyesShare), Fog = new FogDef(new Vector3(0.03f, 0.035f, 0.04f), 12f, 60f), TextureMetres = metres, Hum = hum, SceneryInside = true,
        RailHeight = 1f, RailTexture = "railing",
    };

    /// <summary>Under the sky: nets and not rails round the edges, which are unseen.</summary>
    private static RoomDef Open(RoomDef room) => room with
    {
        OpenSky = true, SeenFromAbove = true, Ambient = Night, Fog = new FogDef(Horizon, 60f, 380f), LightCell = 4f, TextureMetres = 4f, RailHeight = 1.1f, RailTexture = "clear",
    };

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        List<string> trouble = [];
        BuildBow(b, trouble);
        BuildEngines(b, trouble);
        BuildQuarters(b, trouble);
        BuildCommand(b, trouble);
        BuildFlightDeck(b, trouble);
        BuildHangar(b, trouble);
        BuildCrew(b);
        BuildThings(b);
        b.Mission = TheMission();

        problems = [.. b.Problems, .. trouble];
        LevelDef built = b.Build();
        return built with
        {
            Sky = new SkyDef(Overhead, Horizon, SeaY, "sea_storm", built.Sky.SkyTexture) { SeaFlow = new Vector2(0.3f, 1.6f) },
            Helicopters = Helicopters,
        };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    /// <summary>A way through a wall; said if it could not be cut.</summary>
    private static void Cut(LevelBuilder b, List<string> trouble, string from, string to, float x, float z, float wide = 1.1f, float high = 2.1f, DoorDef? door = null)
    {
        if (b.Doorway(from, to, new Vector2(x, z), wide, high, Frame, door).Count == 0)
        {
            trouble.Add($"No way could be cut from '{from}' to '{to}'.");
        }
    }
}
