using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// RAID (Act Two, mission 3; R43): the Meridian's operations base, in a tower that says it sells insurance.
/// In by the loading dock, down two parking decks to the lift controls, up in a lift that somebody else is
/// fighting for, out at the tenth floor, up through three more to a vault, and off the roof.
/// <para>
/// There is one way through. The two car ramps are at opposite corners, so each deck is crossed from end to
/// end; the two stairs above take turns, as TOWER's do, so each floor is too. The lift is four cars that are
/// all alike, one over another at the same place in plan (<see cref="LiftDef"/>): its shaft is the strip north of Z = 0.
/// </para>
/// </summary>
public static partial class Raid
{
    /// <summary>The id of the pad the level starts at.</summary>
    public const string StartPad = "bay.raid";

    /// <summary>The bay name, and the level's one-word code name.</summary>
    public const string Bay = "raid";

    /// <summary>What the front door says the building is.</summary>
    public const string Company = "Harrow Mutual Assurance";

    /// <summary>From one floor to the next, and from a floor to its ceiling, in metres.</summary>
    public const float Storey = 3.6f, Ceiling = 3f;

    /// <summary>The heights of the two parking decks, and of the podium's roof over the dock.</summary>
    public const float DeckOneY = -Storey, DeckTwoY = -2f * Storey, PodiumY = 6f;

    /// <summary>The numbers of the floors the lift stops at on the way, the one it is left at, and the roof's.</summary>
    public const int StopOne = 4, StopTwo = 7, Offices = 10, Operations = 11, VaultFloor = 12, Directors = 13, Roof = 14;

    /// <summary>How high a numbered floor is.</summary>
    public static float FloorY(int floor) => floor * Storey;

    /// <summary>The tower in plan above the podium: 40 m by 24.</summary>
    public const float Width = 40f, Depth = 24f;

    /// <summary>The thickness of every wall with a door in it.</summary>
    public const float Wall = 0.3f;

    // The two stairwells, at the west and east ends; the rooms between them; the line between front and back.
    private const float WestX1 = 3.6f, AX0 = 3.9f, FX1 = Width - 3.9f, EastX0 = Width - 3.6f, BackZ1 = 9f, FrontZ0 = 9.3f;

    /// <summary>A stairwell's landing and the flight up from it: as TOWER's.</summary>
    private const float LandingZ1 = 6f, Rise = 0.2f, Tread = 0.3f, FlightWidth = 1.7f, FlightTop = 2.6f;

    private const float FlightZ1 = LandingZ1 + Storey / Rise * Tread, WellZ1 = FlightZ1 + FlightTop;

    /// <summary>The height of a window's sill and of its head above the floor.</summary>
    private const float Sill = 0.5f, Head = 2.7f;

    /// <summary>How high the roof's parapet is.</summary>
    public const float Parapet = 1.1f;

    private static readonly RoomLook Concrete = new("concrete_wall", "concrete_floor", "concrete_wall");
    private static readonly RoomLook Tarmac = new("concrete_wall", "asphalt", "concrete_wall");
    private static readonly RoomLook Works = new("metal_panel", "concrete_floor", "pipes");
    private static readonly RoomLook Barrack = new("prison_office", "prison_lino", "ceiling_panels");
    private static readonly RoomLook Stores = new("concrete_wall", "floor_tiles", "ceiling_panels");
    private static readonly RoomLook Office = new("wall_office", "carpet_grey", "ceiling_panels");
    private static readonly RoomLook WarRoom = new("metal_panel", "floor_tiles", "ceiling_panels");
    private static readonly RoomLook Steel = new("metal_panel", "gantry_grate", "metal_panel");
    private static readonly RoomLook Panelled = new("wall_panelled", "carpet_red", "ceiling_plaster");
    private static readonly RoomLook Top = new("concrete_wall", "roof_felt", "concrete_wall");
    private static readonly RoomLook Car = new("lift_panel", "deck_plate", "ceiling_panels");
    private static readonly RoomLook Frame = new("door_frame", "concrete_floor", "door_frame");

    private static readonly DoorDef FireDoor = new(DoorKind.Swing, "door_metal", OpenSeconds: 0.6f);
    private static readonly DoorDef OfficeDoor = new(DoorKind.Swing, "door_panel", OpenSeconds: 0.5f);

    /// <summary>The lift's doors: worked by the lift alone, and open until it shuts them.</summary>
    private static readonly DoorDef LiftDoors = new(DoorKind.Slide, "lift_door", OpenSeconds: 1.1f, HoldSeconds: 0f, Locked: true);

    private static readonly Vector3 Sodium = new(1f, 0.68f, 0.34f), Strip = new(0.86f, 0.92f, 0.95f), Warm = new(1f, 0.82f, 0.56f), WarLight = new(0.55f, 0.75f, 0.9f);
    private static readonly Vector3 NightAir = new(0.24f, 0.25f, 0.33f), CityGlow = new(0.2f, 0.19f, 0.3f), NightZenith = new(0.02f, 0.025f, 0.06f);

    /// <summary>The id of a room of a numbered floor.</summary>
    public static string Room(int floor, string part) => $"f{floor}.{part}";

    /// <summary>The landing of a stairwell on a floor.</summary>
    public static string Landing(int floor, bool west) => Room(floor, west ? "west" : "east");

    /// <summary>Whether the west stair (true) or the east stair (false) goes up from a floor.</summary>
    public static bool WestGoesUpFrom(int floor) => floor % 2 == 1;

    /// <summary>Where the door between a landing and the room beside it is, in plan.</summary>
    public static Vector2 LandingDoor(bool west) => new(west ? (WestX1 + AX0) / 2f : (FX1 + EastX0) / 2f, 3f);

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        BuildBelow(b);
        BuildLift(b);
        BuildFloors(b);
        BuildRoof(b);
        BuildCity(b);
        Furnish(b);
        Dress(b);
        Detail(b);
        BuildDevices(b);
        BuildBeams(b);
        BuildPeople(b);
        b.Mission = Mission();
        problems = b.Problems;
        LevelDef built = b.Build();
        return built.Armed(soldiers: Weapons.Arsenal.Krieg.Id) with
        {
            Sky = new SkyDef(NightZenith, CityGlow, -0.3f, "asphalt", built.Sky.SkyTexture),
            RoundsLeave = true,
        };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    /// <summary>How finely what is only looked at is cut for its light: cut as fine as a floor, the dressing alone was 10,000 triangles (measured).</summary>
    private const float SmallThings = 3f;

    private static Func<RoomDef, RoomDef> Lit(float ambient, string rail = "railing", float railHeight = 1f) => room => room with
    {
        Ambient = new Vector3(ambient, ambient, ambient * 1.08f), TextureMetres = Ceiling, RailTexture = rail, RailHeight = railHeight, SceneryCell = SmallThings,
    };

    private static RoomDef Open(RoomDef room) => room with
    {
        OpenSky = true, Ambient = NightAir, Fog = new FogDef(CityGlow * 0.7f, 80f, 320f), LightCell = 2f, TextureMetres = Storey,
    };

    /// <summary>Hangs lamps in a room at every crossing of some Xs and some Zs.</summary>
    private static void Lamps(LevelBuilder b, string room, float[] xs, float[] zs, float y, Vector3 colour, float radius)
    {
        int count = 0;
        foreach (float x in xs)
        {
            foreach (float z in zs)
            {
                b.Lamp($"{room}.lamp{++count}", room, new Vector3(x, y, z), colour, radius);
            }
        }
    }
}
