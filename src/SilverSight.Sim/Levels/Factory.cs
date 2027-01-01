using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// FACTORY, Act Three's second mission (R67): a Meridian works in the Chilean desert, by day. Sparrow comes in with the goods, crosses two
/// halls and a conveyor unseen, hears two talks and takes a prototype; then the Meridian close the place, and it is the same way back, loudly, to
/// the jet and a strip of desert to take off from.
/// </summary>
/// <remarks>
/// <para>
/// X runs east, Z south, Y up, and every floor but the glass office is at 0. The works runs north from its loading doors at Z 0; the apron and the
/// strip run south from them. In order: goods in, the machining hall, a belt or a passage or the clean room, and the assembly hall with the office
/// over the end of it.
/// </para>
/// <para>
/// Each part has two ways through it. Into the machining hall: by its own door, or through the lockers. Across it: between the machines, or round by
/// the canteen and the tool room. On to the assembly hall: on the belt, under its machines, or along the passage, past a guard and a camera. What
/// is worth reading is in side rooms off the way.
/// </para>
/// <para>
/// The halls are in <c>Factory.Halls.cs</c>; the rooms beside them in <c>Factory.Rooms.cs</c>; the apron, the jet and the strip in
/// <c>Factory.Outside.cs</c>; who is there in <c>Factory.People.cs</c>; what there is to do in <c>Factory.Mission.cs</c>.
/// </para>
/// </remarks>
public static partial class Factory
{
    /// <summary>The level's one-word name, and the pad it starts at.</summary>
    public const string Bay = "factory", StartPad = "bay.factory";

    /// <summary>Bays that start part-way along, for trying a stretch: the same level.</summary>
    public static IReadOnlyList<string> StageBays { get; } = ["factory.machining", "factory.belt", "factory.assembly", "factory.dispatch", "factory.apron"];

    /// <summary>The rooms, by id, in the order they are come to.</summary>
    public const string Intake = "intake", Goods = "goods", Dispatch = "dispatch", Machining = "machining", Lockers = "lockers", Canteen = "canteen", Tools = "tools", Inspection = "inspection", Plant = "plant",
        Tunnel = "tunnel", Spine = "spine", Clean = "clean", Stores = "stores", Assembly = "assembly", Office = "office", Drawing = "drawing", Laboratory = "laboratory", Apron = "apron";

    /// <summary>The stretches of the strip, from the apron south.</summary>
    public static IReadOnlyList<string> Strips { get; } = ["strip.north", "strip.middle", "strip.south", "strip.end"];

    /// <summary>Heights, in metres: each hall's ceiling, the office's floor and ceiling, and the top of a belt.</summary>
    public const float MachiningHigh = 12f, AssemblyHigh = 14f, OfficeY = 6f, OfficeTop = 10f, BeltTop = 0.4f;

    private const int North = LevelBuilder.North, East = LevelBuilder.East, South = LevelBuilder.South, West = LevelBuilder.West;
    private const float FaceNorth = 0f, FaceWest = 90f, FaceSouth = 180f, FaceEast = -90f;
    private const string FromSecret = "secret", FromCovert = "covert";

    private static readonly RoomLook HallLook = new("clean_wall", "clean_floor", "clean_ceiling");
    private static readonly RoomLook PlainLook = new("lab_panel", "clean_floor", "lab_ceiling");
    private static readonly RoomLook StaffLook = new("lab_panel", "floor_tiles", "ceiling_panels");
    private static readonly RoomLook CleanLook = new("lab_panel", "lab_floor", "lab_ceiling");
    private static readonly RoomLook OfficeLook = new("wall_office", "carpet_grey", "ceiling_panels");
    private static readonly RoomLook TinLook = new("metal_panel", "metal_panel", "metal_panel");
    private static readonly RoomLook DesertLook = new("works_outside", "desert_ground", "works_outside");
    private static readonly RoomLook Frame = new("door_frame", "clean_floor", "door_frame");

    private static readonly Vector3 WhiteLamp = new(0.9f, 0.94f, 0.98f), SoftLamp = new(1f, 0.92f, 0.78f), CleanLamp = new(0.82f, 0.95f, 1f);

    /// <summary>Day in a high desert: a dark blue overhead, pale and dusty at the edge, and hard white light.</summary>
    private static readonly Vector3 Day = new(0.9f, 0.86f, 0.78f), Overhead = new(0.16f, 0.36f, 0.68f), Horizon = new(0.8f, 0.76f, 0.68f);

    private static readonly DoorDef SteelDoor = new(DoorKind.Swing, "door_metal", OpenSeconds: 0.7f);

    /// <summary>A door that waits for something done in the mission (<see cref="MissionDef.Unlocks"/>).</summary>
    private static readonly DoorDef HeldDoor = new(DoorKind.Swing, "door_metal", OpenSeconds: 0.8f, HoldSeconds: 0f, Locked: true);

    /// <summary>
    /// The three doors into the assembly hall, which open only from inside it: the line is the one way in (Gavin, 2 Jan 2027: "can we make it
    /// that you have to take the belt upward to the main area, the door locks from the inside"). One that has been opened from there stays off the latch, so that it is a way back. Cut them from the assembly hall, which makes that their near side.
    /// </summary>
    private static readonly DoorDef InnerDoor = SteelDoor with { OneWay = true, WrongSide = ShutInside, OffTheLatch = LeftOpen }, HeldInnerDoor = HeldDoor with { OneWay = true, WrongSide = ShutInside, OffTheLatch = LeftOpen };

    private const string ShutInside = "LOCKED FROM THE INSIDE", LeftOpen = "UNLOCKED FROM THE INSIDE";

    /// <summary>Where those three are.</summary>
    public static IReadOnlyList<Vector2> InnerDoors { get; } = [new(-3f, -75.85f), new(-20f, -75.85f), new(14f, -75.85f)];

    /// <summary>Indoors: as light as a place is that is proud of how clean it is.</summary>
    private static Func<RoomDef, RoomDef> Inside(float light = 0.4f, float metres = 2f, float hum = 0.15f, float echo = 0f) => room => room with
    {
        Ambient = new Vector3(light, light * 1.01f, light * 1.03f), Fog = new FogDef(new Vector3(0.62f, 0.66f, 0.7f), 50f, 260f), TextureMetres = metres, Hum = hum, Echo = echo, SceneryInside = true,
    };

    /// <summary>A locker tall enough to shut somebody in, which its id says it is.</summary>
    private static void Locker(LevelBuilder b, string room, float x0, float z0, float x1, float z1, int number = 1) =>
        b.Prop($"{room}.locker.{number}", room, new Vector3(x0, 0f, z0), new Vector3(x1, 2f, z1), "lockers", 2f);

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        List<string> trouble = [];
        BuildGoods(b, trouble);
        BuildMachining(b, trouble);
        BuildWestRooms(b, trouble);
        BuildEastRooms(b, trouble);
        BuildBetween(b, trouble);
        BuildAssembly(b, trouble);
        FitFarRooms(b, trouble);
        BuildOutside(b, trouble);
        BuildPeople(b);
        BuildThings(b);
        b.Mission = TheMission();

        problems = [.. b.Problems, .. trouble];
        LevelDef built = b.Build();
        return built with
        {
            // The desert beyond the strip is the plane that is a sea elsewhere: as still, just under the ground.
            Sky = new SkyDef(Overhead, Horizon, -0.06f, "desert_ground", built.Sky.SkyTexture) { Ridge = "desert_ridge" },
            Helicopters = Helicopters,
            Belts = TheLine,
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
