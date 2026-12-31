using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// CHAMBERS (Act Two, mission 4; R44): the World Council's building in New York, during a hostage crisis. In by the back,
/// down to the crisis room for the goggles, the rifle and the power, up through the dark to the galleries over
/// the hall and the marksmen in them, and into the hall itself last.
/// <para>
/// The hall is in the middle, two storeys high, with its stage to the north. A passage runs down each side of it
/// at ground level and a gallery of seats over each passage; the foyer is behind it with the back gallery above;
/// and the basement runs under the lot. A stair in the west goes down, one in the east comes all the way up, and
/// a last one in the west comes down again to the hall's doors.
/// </para>
/// </summary>
public static partial class Chambers
{
    /// <summary>The bay name, and the level's one-word code name; and the pad it starts at.</summary>
    public const string Bay = "chambers", StartPad = "bay.chambers";

    /// <summary>The heights of the basement, the ground floor, the stage and the upper floor.</summary>
    public const float BaseY = -4.5f, GroundY = 0f, StageY = 0.36f, UpperY = 4.5f;

    /// <summary>The heights of the ceilings: below, on the ground, above, over the stage, and of the hall.</summary>
    public const float BaseTop = -1.2f, GroundTop = 4f, UpperTop = 8f, StageTop = 12.4f, HallTop = 15.2f;

    // The stairs: 24 steps of three sixteenths of a metre, two metres wide.
    private const int StairSteps = 24;
    private const float Rise = 4.5f / StairSteps, Tread = 0.3f, StairRun = StairSteps * Tread, StairWide = 2f;

    /// <summary>The thickness of an ordinary wall with a door in it.</summary>
    private const float Wall = 0.4f;

    // The blocks of rooms at either side, by X: the passage's outer wall, and the stairs beyond it.
    private const float PassageX0 = 19.4f, PassageX1 = 27f, BlockX0 = 27.4f, BlockX1 = 33.7f;

    private static readonly RoomLook Works = new("concrete_wall", "concrete_floor", "pipes");
    private static readonly RoomLook Kitchens = new("wall_tiles", "floor_tiles", "ceiling_panels");
    private static readonly RoomLook Service = new("concrete_wall", "floor_tiles", "ceiling_panels");
    private static readonly RoomLook Office = new("wall_office", "carpet_grey", "ceiling_panels");
    private static readonly RoomLook Crisis = new("metal_panel", "carpet_grey", "ceiling_panels");
    private static readonly RoomLook Marble = new("marble_wall", "floor_marble", "ceiling_plaster");
    private static readonly RoomLook Lounge = new("maple_pale", "carpet_sea", "ceiling_plaster");
    private static readonly RoomLook Gallery = new("slat_timber", "carpet_sea", "ceiling_plaster");
    private static readonly RoomLook Yard = new("housefront_stone", "asphalt", "concrete_wall");
    private static readonly RoomLook GreatFrame = new("maple_pale", "floor_marble", "maple_pale");

    private static readonly DoorDef Plain = new(DoorKind.Swing, "door_panel", OpenSeconds: 0.5f);
    private static readonly DoorDef Steel = new(DoorKind.Swing, "door_metal", OpenSeconds: 0.6f);

    /// <summary>A door the building's power holds shut: it lets go when that does.</summary>
    private static readonly DoorDef Held = Steel with { Locked = true };

    /// <summary>The hall's great doors: carved timber and brass, and like no others in the building.</summary>
    private static readonly DoorDef Great = new(DoorKind.Swing, "door_ornate", OpenSeconds: 0.9f);

    private static readonly Vector3 Strip = new(0.88f, 0.93f, 0.95f), Warm = new(1f, 0.86f, 0.62f), Night = new(0.2f, 0.22f, 0.32f), City = new(0.2f, 0.17f, 0.24f);

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        BuildGround(b);
        BuildBasement(b);
        BuildUpper(b);
        BuildHall(b);
        BuildStairs(b);
        FurnishHall(b);
        DressHall(b);
        DressTonight(b);
        DressGround(b);
        DressBelow(b);
        DressAbove(b);
        BuildDevices(b);
        BuildPeople(b);
        b.Mission = Mission();
        problems = b.Problems;
        return b.Build().Armed(soldiers: "krieg") with { Sky = new SkyDef(new Vector3(0.02f, 0.025f, 0.06f), City, -0.3f, "asphalt", "sky") };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    private static Func<RoomDef, RoomDef> Lit(float ambient, float cell = 1.5f) => room => room with
    {
        Ambient = new Vector3(ambient, ambient, ambient * 1.06f), LightCell = cell, SceneryCell = 3f, TextureMetres = 3f, Fog = new FogDef(new Vector3(0.03f, 0.035f, 0.045f), 30f, 110f),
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