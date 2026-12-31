using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// TRIAL (Act Two, mission 6; R47): Quill's tests, in the old shelter behind his workshop, and then a rescue.
/// <para>
/// A range, a grid of beams, and a room with Pemberton in it, one after another, to a door with a question mark on
/// it. There the Meridian have found Quill, and the way to him is back through all three. He and Pemberton are held
/// in his office, behind glass that is only glass from the watching side, with guns of his own in the corners.
/// </para>
/// </summary>
public static partial class Trial
{
    /// <summary>The bay name, and the level's one-word code name; and the pad it starts at.</summary>
    public const string Bay = "trial", StartPad = "bay.trial";

    /// <summary>The rooms, in the order they are come to; then the two that open for the rescue.</summary>
    public const string Hall = "hall", Line = "line", Counter = "counter", Lane = "lane", Mat = "mat", Grid = "grid", Tray = "tray", Parlour = "parlour", Passage = "passage", Last = "last", Gallery = "gallery", Window = "window", Office = "office";

    // Three metres and a bit to every ceiling, a little more where there is shooting to be done.
    private const float Top = 3.2f, RangeTop = 3.6f, CounterTop = 1.12f;

    private static readonly RoomLook Shelter = new("tunnel_brick", "concrete_floor", "arch_vault");
    private static readonly RoomLook Tiled = new("wall_tiles", "concrete_floor", "arch_vault");
    private static readonly RoomLook Home = new("arch_brick", "floor_planks", "arch_vault");
    private static readonly RoomLook Papered = new("wallpaper", "floor_planks", "ceiling_plaster");
    private static readonly RoomLook Dark = new("wall_panelled", "floor_planks", "ceiling_plaster");

    private static readonly DoorDef Plain = new(DoorKind.Swing, "door_panel", OpenSeconds: 0.5f);
    private static readonly DoorDef Held = new(DoorKind.Swing, "door_metal", OpenSeconds: 0.6f) { Locked = true };
    private static readonly DoorDef Steel = new(DoorKind.Swing, "door_metal", OpenSeconds: 0.6f);

    private static readonly Vector3 Strip = new(1.7f, 1.75f, 1.55f), Warm = new(2.2f, 1.8f, 1.2f);

    private const float FaceNorth = 0f, FaceWest = 90f, FaceEast = -90f, FaceSouth = 180f;

    /// <summary>The doors a test holds shut, and the two of the rescue, as points in plan on their doorways.</summary>
    public static readonly Vector2 RangeGate = new(14.4f, -5f), GridGate = new(38.2f, -31.4f), ParlourGate = new(36f, -9.8f), GalleryDoor = new(10.2f, 5f), OfficeDoor = new(15.2f, 6.8f);

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        BuildRooms(b);
        BuildBoards(b);
        BuildBeams(b);
        BuildGear(b);
        BuildPeople(b);
        DressHall(b);
        DressRange(b);
        DressGrid(b);
        DressParlour(b);
        DressOffice(b);
        b.Mission = Mission();
        problems = b.Problems;
        return b.Build().Armed(soldiers: "krieg");
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    private static Func<RoomDef, RoomDef> Lit(float ambient, float cell = 1.4f) => room => room with
    {
        Ambient = new Vector3(ambient, ambient, ambient * 1.05f), LightCell = cell, SceneryCell = 2f, TextureMetres = 3f, Fog = new FogDef(new Vector3(0.012f, 0.014f, 0.02f), 18f, 90f),
    };

    private static void BuildRooms(LevelBuilder b)
    {
        b.Box(Hall, 0f, 0f, 10f, 8f, 0f, Top, Home, Lit(0.3f));
        b.Box(Line, 0f, -4.8f, 16f, -0.4f, 0f, RangeTop, Tiled, Lit(0.3f));
        b.Box(Lane, 0f, -28f, 16f, -5.2f, 0f, RangeTop, Shelter, Lit(0.36f));
        b.Box(Mat, 4f, -34.4f, 14f, -28.4f, 0f, Top, Shelter, Lit(0.28f));
        b.Box(Grid, 14.4f, -35.4f, 38f, -28.4f, 0f, Top, Tiled, Lit(0.2f));
        b.Box(Tray, 38.4f, -35.4f, 44.4f, -28.4f, 0f, Top, Home, Lit(0.3f));
        b.Box(Parlour, 30f, -28f, 48f, -10f, 0f, Top, Papered, Lit(0.3f));
        b.Box(Passage, 34f, -9.6f, 38f, 4f, 0f, Top, Shelter, Lit(0.26f));
        b.Box(Last, 34f, 4f, 38f, 9f, 0f, Top, Shelter, Lit(0.26f));
        b.Box(Gallery, 10.4f, 0f, 15f, 8f, 0f, Top, Dark, Lit(0.11f));
        b.Box(Office, 15.4f, 0f, 24f, 8f, 0f, Top, Dark, Lit(0.32f));

        b.Doorway(Hall, Line, new Vector2(5f, -0.2f), 1.3f, 2.2f, Shelter, Plain);
        b.Doorway(Line, Lane, RangeGate, 1.3f, 2.2f, Tiled, Held);
        // The firing counter: too high to climb and low enough to shoot over.
        b.Box(Counter, 0.3f, -5.2f, 12.9f, -4.8f, CounterTop, 2.9f, Tiled with { Floor = "wood_dark" }, Lit(0.16f));
        b.Hatch(Line, Counter, 2.9f);
        b.Hatch(Counter, Lane, 2.9f);
        b.Doorway(Lane, Mat, new Vector2(9f, -28.2f), 1.4f, 2.2f, Shelter, Plain);
        b.Doorway(Mat, Grid, new Vector2(14.2f, -31.4f), 3.2f, 2.4f, Shelter);
        b.Doorway(Grid, Tray, GridGate, 1.3f, 2.2f, Shelter, Steel);
        b.Doorway(Tray, Parlour, new Vector2(41.4f, -28.2f), 1.3f, 2.2f, Shelter, Plain);
        b.Doorway(Parlour, Passage, ParlourGate, 1.3f, 2.2f, Shelter, Steel);
        b.Link(Passage, Last);
        b.Doorway(Hall, Gallery, GalleryDoor, 1.2f, 2.2f, Shelter, Held);
        // The one-way window: a sliver of air in the thickness of the wall, from the waist up, glazed down its middle.
        b.Box(Window, 15f, 0.5f, 15.4f, 5.5f, 0.85f, 2.5f, Dark, room => room with { Ambient = new Vector3(0.1f, 0.1f, 0.1f) });
        b.Hatch(Gallery, Window, 2.5f);
        b.Hatch(Window, Office, 2.5f);
        b.Doorway(Office, Gallery, OfficeDoor, 1.2f, 2.2f, Shelter, Held);

        Lamps(b, Hall, [2.6f, 7.4f], [4f], Top - 0.1f, Warm, 7f);
        Lamps(b, Line, [3f, 8f, 13f], [-2.6f], RangeTop - 0.1f, Strip, 6f);
        Lamps(b, Lane, [3.6f, 12.4f], [-9f, -16f, -23.5f], RangeTop - 0.1f, Strip, 8f);
        Lamps(b, Mat, [9f], [-31.4f], Top - 0.1f, Warm, 7f);
        Lamps(b, Grid, [19f, 27f, 35f], [-31.9f], Top - 0.1f, new Vector3(1f, 1.15f, 1.3f), 8f);
        Lamps(b, Tray, [41.4f], [-31.9f], Top - 0.1f, Warm, 7f);
        Lamps(b, Parlour, [34f, 44f], [-24f, -14.5f], Top - 0.1f, Warm, 8f);
        Lamps(b, Passage, [36f], [-6f, 1f], Top - 0.1f, Warm, 6f);
        Lamps(b, Last, [36f], [7f], Top - 0.1f, Warm, 5f);
        Lamps(b, Office, [18f, 22f], [4f], Top - 0.1f, Warm, 7f);
        b.Lamp("gallery.lamp1", Gallery, new Vector3(13.6f, Top - 0.1f, 6.6f), new Vector3(0.95f, 0.8f, 0.55f), 3.4f);
        b.Lamp("parlour.lamp.aisle", Parlour, new Vector3(46.4f, Top - 0.1f, -25.4f), Warm, 5f);
        b.Pad(StartPad, Hall, new Vector3(5f, 0f, 7.2f), FaceNorth);
    }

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

    private static void Solid(LevelBuilder b, string room, string id, float x0, float z0, float x1, float z1, float low, float high, string texture, float metres = 1f) =>
        b.Prop($"{room}.{id}", room, new Vector3(x0, low, z0), new Vector3(x1, high, z1), texture, metres);

    private static void Show(LevelBuilder b, string room, string id, float x0, float z0, float x1, float z1, float low, float high, string texture, float metres = 1f) =>
        b.Scenery($"{room}.{id}", room, new Vector3(x0, low, z0), new Vector3(x1, high, z1), texture, metres);
}
