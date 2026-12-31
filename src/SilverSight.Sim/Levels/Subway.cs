using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// SUBWAY (Act Two, mission 5; R46): down into a shut station, along two running lines between the trains, past
/// the men who are looking for Quill too, to the door he is hiding behind.
/// <para>
/// Everything runs west to east. The north line goes by the first station and ends, for us, at the junction; the
/// south line leaves the junction and goes by the lost station. Off that station's south platform, behind a
/// loose panel of tiles, is the way to Quill. Gavin: "more stations, less tunnel".
/// </para>
/// </summary>
public static partial class Subway
{
    /// <summary>The bay name, and the level's one-word code name; and the pad it starts at.</summary>
    public const string Bay = "subway", StartPad = "bay.subway";

    /// <summary>The two lines, as the sim names them.</summary>
    public const string NorthLine = "north", SouthLine = "south";

    /// <summary>
    /// The heights of the rails, the platforms and the first station's ticket hall. The rails are only as far down as
    /// a stride: at half a metre somebody running from a train met the platform's edge as a wall.
    /// </summary>
    public const float BedY = -0.38f, PlatformY = 0f, HallY = 4.5f;

    /// <summary>Where each line's bed lies, as Z: its north side and its south.</summary>
    public const float NorthZ0 = -3.6f, NorthZ1 = 0f, SouthZ0 = 20f, SouthZ1 = 23.6f;

    // How far a train stands in from either side of its bed, and how high a tunnel is between stations.
    private const float TrainInset = 0.4f, TunnelTop = 3.6f;

    // A nook: how deep, how wide, and how high over the rails.
    private const float NookDeep = 1.3f, NookWide = 1.7f, NookHigh = 2.3f;

    /// <summary>The live rail, along the far side of the south line: where, as Z, and how high its guard stands.</summary>
    public const float RailZ0 = 23.05f, RailZ1 = 23.3f, RailTop = BedY + 0.22f;

    private static readonly RoomLook Tunnel = new("tunnel_brick", "rail_bed", "tunnel_brick");
    private static readonly RoomLook Tiled = new("wall_tiles", "floor_tiles", "concrete_wall");
    private static readonly RoomLook Works = new("concrete_wall", "concrete_floor", "pipes");
    private static readonly RoomLook Staff = new("wall_office", "floor_planks", "ceiling_panels");
    private static readonly RoomLook Cabin = new("wall_panelled", "floor_planks", "ceiling_panels");
    private static readonly RoomLook Old = new("arch_brick", "floor_marble", "arch_vault");
    private static readonly RoomLook Home = new("arch_brick", "floor_planks", "arch_vault");
    private static readonly RoomLook Shelter = new("arch_brick", "concrete_floor", "arch_vault");

    private static readonly DoorDef Plain = new(DoorKind.Swing, "door_panel", OpenSeconds: 0.5f);
    private static readonly DoorDef Steel = new(DoorKind.Swing, "door_metal", OpenSeconds: 0.6f);

    /// <summary>A door that is no door to look at: a panel of the same tiles as the wall round it.</summary>
    private static readonly DoorDef HiddenDoor = new(DoorKind.Swing, "wall_tiles", OpenSeconds: 1.1f) { Locked = true };

    private static readonly Vector3 Strip = new(0.9f, 0.95f, 0.86f), Warm = new(1.5f, 1.2f, 0.8f), Sodium = new(1.4f, 0.84f, 0.4f), Moon = new(0.8f, 0.95f, 1.35f);

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        BuildFirst(b);
        BuildJunction(b);
        BuildLost(b);
        BuildQuills(b);
        TrainDef[] lines = BuildLines(b);
        LiveRailDef[] rails = BuildLiveRail(b);
        DressFirst(b);
        DressTunnels(b);
        DressJunction(b);
        DressLost(b);
        DressQuills(b);
        BuildDevices(b);
        BuildPeople(b);
        b.Mission = Mission();
        problems = b.Problems;
        return b.Build().Armed(soldiers: "krieg") with { Trains = lines, LiveRails = rails, Wires = Tins };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    private static Func<RoomDef, RoomDef> Lit(float ambient, float cell = 1.6f) => room => room with
    {
        Ambient = new Vector3(ambient, ambient, ambient * 1.12f), LightCell = cell, SceneryCell = 3f, TextureMetres = 3f, Fog = new FogDef(new Vector3(0.012f, 0.014f, 0.02f), 14f, 90f),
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

    /// <summary>A slope four metres long between a platform's level and the rails, in line with the platform's edge.</summary>
    /// <param name="b">The builder.</param>
    /// <param name="id">Its id.</param>
    /// <param name="x">Its west end.</param>
    /// <param name="z">Its north side.</param>
    /// <param name="downEast">True if it goes down to the east.</param>
    /// <param name="platform">The platform it leaves.</param>
    /// <param name="bed">The bed it comes down to.</param>
    /// <param name="top">How high its ceiling is.</param>
    private static void Ramp(LevelBuilder b, string id, float x, float z, bool downEast, string platform, string bed, float top)
    {
        const float run = 4f;
        b.Room(Lit(0.06f)(new RoomDef
        {
            Id = id,
            Outline = [new Vector2(x, z), new Vector2(x + run, z), new Vector2(x + run, z + RampWide), new Vector2(x, z + RampWide)],
            FloorY = downEast ? PlatformY : BedY,
            CeilingY = top,
            FloorGradient = new Vector2((downEast ? 1f : -1f) * (BedY - PlatformY) / run, 0f),
            FloorAnchor = new Vector2(x, z),
            Look = Tunnel with { Floor = "concrete_floor" },
        }));
        b.Link(id, platform);
        b.Link(id, bed, sloping: true);
    }

    private const float RampWide = 1.6f;
}
