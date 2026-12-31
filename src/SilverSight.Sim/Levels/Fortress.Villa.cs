using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The villa: the hall the team storms, the rooms along to the study in the far wing, and a wall that isn't one.
public static partial class Fortress
{
    /// <summary>Ids of the house, in the order it is come to. The study is as far as it goes; the way down is off the music room, which has been walked through by then.</summary>
    public const string Hall = "hall", Gallery = "gallery", Dining = "dining", Pantry = "pantry", Music = "music", Library = "library", WinterGarden = "winter.garden", Study = "study";

    /// <summary>The closet behind the music room's wall, and the lift's two cars: at the house, and at the laboratory.</summary>
    public const string Closet = "closet", CarTop = "lift.top", CarLow = "lift.low";

    /// <summary>The panel in the music room's wall, and the lift's doors, as points in plan. The doors are at the same place at both ends.</summary>
    public static readonly Vector2 PanelDoor = new(46.15f, -10f), LiftDoor = new(48.45f, -10f);

    /// <summary>The front doors' two leaves, which stand until they are blown in, and the little room in the thickness of the wall that they stand in.</summary>
    public const string DoorWest = "front.door.w", DoorEast = "front.door.e", FrontDoorway = $"door.{Upper}.{Hall}";

    /// <summary>Where the front doors are, in plan.</summary>
    public static readonly Vector2 FrontDoor = new(20f, 17.85f);

    private const float Storey = 4f, HallHigh = 7f;

    private static readonly RoomLook Marble = new("stucco", "floor_marble", "ceiling_plaster");
    private static readonly RoomLook Damask = new("wall_damask", "parquet", "ceiling_plaster");
    private static readonly RoomLook Books = new("wall_panelled", "parquet", "oak_beams");
    private static readonly RoomLook Glasshouse = new("glass_wall", "floor_tiles", "glass_wall");
    private static readonly RoomLook Kitchen = new("wall_tiles", "floor_tiles", "ceiling_plaster");
    private static readonly RoomLook Frame = new("marble_wall", "floor_marble", "marble_wall");
    private static readonly RoomLook Shaft = new("metal_panel", "deck_plate", "ceiling_panels");

    private static readonly DoorDef Panelled = new(DoorKind.Swing, "door_ornate", OpenSeconds: 0.6f);

    /// <summary>The panel looks like the wall it is in: nothing gives it away but the drawing.</summary>
    private static readonly DoorDef HiddenPanel = new(DoorKind.Slide, "wall_damask", 1.6f, 0f, Locked: true) { Secret = true };

    /// <summary>What hangs over the hidden panel until it moves, the same as over every other bay of that wall; and the lit shade of the study's lamp.</summary>
    private const string WallPanel = "music.panel.3", DeskLampLit = "study.desk.lamp.lit";

    private static readonly DoorDef LiftDoors = new(DoorKind.Slide, "lift_door", 0.8f, 0f, Locked: true);

    /// <summary>A grand room by night, lit until the power goes.</summary>
    private static RoomDef Indoors(RoomDef room) => room with
    {
        Ambient = new Vector3(0.34f, 0.31f, 0.27f), Fog = new FogDef(new Vector3(0.02f, 0.02f, 0.03f), 18f, 80f), TextureMetres = 3.2f, LightCell = 1.6f, SceneryInside = true,
    };

    private static void BuildVilla(LevelBuilder b)
    {
        const float y = VillaY, top = VillaY + Storey;
        b.Box(Hall, 12f, 2f, 28f, 17.7f, y, y + HallHigh, Marble, Indoors);
        b.Box(Gallery, 28.3f, -3f, 32.3f, 17.7f, y, top, Marble, Indoors);
        b.Box(Dining, 32.6f, -3f, 46f, 8f, y, top, Damask, Indoors);
        b.Box(Pantry, 32.6f, 8.3f, 46f, 17.7f, y, top, Kitchen, room => Indoors(room) with { TextureMetres = 1.6f });
        b.Box(Music, 32.6f, -17f, 46f, -3.3f, y, top, Damask, Indoors);
        b.Box(Library, 14f, -17f, 32.3f, -3.3f, y, top, Books, Indoors);
        b.Box(WinterGarden, 2f, -17f, 13.7f, -3.3f, y, top, Glasshouse, room => Indoors(room) with { TextureMetres = 2f });
        b.Box(Study, -11f, -17f, 1.7f, -5f, y, top, Books, Indoors);

        // The front doors: two leaves of oak in a marble arch.
        b.Doorway(Upper, Hall, FrontDoor, 3f, 3.2f, Frame);
        b.Barrier(DoorWest, FrontDoorway, new Vector3(18.5f, y, 17.78f), new Vector3(19.99f, y + 3.18f, 17.92f), "door_oak", 3f);
        b.Barrier(DoorEast, FrontDoorway, new Vector3(20.01f, y, 17.78f), new Vector3(21.5f, y + 3.18f, 17.92f), "door_oak", 3f);

        b.Doorway(Hall, Gallery, new Vector2(28.15f, 13f), 1.5f, 2.5f, Frame, Panelled);
        b.Doorway(Gallery, Dining, new Vector2(32.45f, 1f), 1.5f, 2.5f, Frame, Panelled);
        b.Doorway(Dining, Pantry, new Vector2(42.5f, 8.15f), 1.3f, 2.3f, Frame, Panelled with { Texture = "door_baize" });
        b.Doorway(Dining, Music, new Vector2(39f, -3.15f), 1.8f, 2.6f, Frame, Panelled);
        b.Doorway(Music, Library, new Vector2(32.45f, -13f), 1.5f, 2.5f, Frame, Panelled);
        b.Doorway(Library, WinterGarden, new Vector2(13.85f, -7f), 1.5f, 2.5f, Frame, Panelled with { Texture = "door_french", Window = true });
        b.Doorway(WinterGarden, Study, new Vector2(1.85f, -12f), 1.4f, 2.4f, Frame, Panelled);

        b.Box(Closet, 46.3f, -11.5f, 48.3f, -8.5f, y, y + 2.6f, Shaft, room => Indoors(room) with { Ambient = new Vector3(0.2f, 0.22f, 0.24f), TextureMetres = 2f });
        b.Doorway(Music, Closet, PanelDoor, BayWide, BayHigh, new RoomLook("wood_polished", "parquet", "wood_polished"), HiddenPanel);
        BuildCar(b, CarTop, Closet, y);
    }

    /// <summary>One bay of the music room's east wall: how wide and high, how far from the next, and how wide its moulding is.</summary>
    private const float BayWide = 1.6f, BayHigh = 2.4f, BayApart = 2.2f, MouldingWide = 0.1f;

    /// <summary>
    /// Panels the music room's east wall in five bays alike, with the way down behind the third. As a panel by itself it was the one thing on
    /// a plain wall, a shade paler than the damask round it, and was found without any drawing (the review of R55).
    /// </summary>
    private static void PanelMusicRoom(LevelBuilder b)
    {
        const float wall = 46f, y = VillaY;
        for (int i = 0; i < 5; i++)
        {
            float z = PanelDoor.Y + (i - 2) * BayApart, z0 = z - BayWide / 2f, z1 = z + BayWide / 2f;
            b.Staged($"music.panel.{i + 1}", Music, new Vector3(wall - 0.02f, y, z0), new Vector3(wall - 0.002f, y + BayHigh, z1), "wall_damask", BayHigh);
            void Moulding(string part, float low, float high, float from, float to) =>
                b.Scenery($"music.moulding.{i + 1}.{part}", Music, new Vector3(wall - 0.05f, y + low, from), new Vector3(wall, y + high, to), "wood_polished", 1.2f);

            Moulding("n", 0f, BayHigh, z0 - MouldingWide, z0);
            Moulding("s", 0f, BayHigh, z1, z1 + MouldingWide);
            Moulding("top", BayHigh, BayHigh + MouldingWide, z0 - MouldingWide, z1 + MouldingWide);
        }
    }

    /// <summary>
    /// One of the lift's two cars. Nothing in here may differ from one to the other: the player is moved between them with the doors shut,
    /// and must not be able to tell.
    /// </summary>
    private static void BuildCar(LevelBuilder b, string id, string onto, float y)
    {
        b.Box(id, 48.6f, -11.3f, 51.2f, -8.7f, y, y + 2.4f, Shaft, room => room with { Ambient = new Vector3(0.36f, 0.38f, 0.4f), TextureMetres = 2.4f, SceneryInside = true });
        b.Doorway(onto, id, LiftDoor, 1.6f, 2.2f, Shaft, LiftDoors);
        b.Lamp(id + ".lamp", id, new Vector3(49.9f, y + 2.3f, -10f), new Vector3(0.85f, 0.95f, 1f), 5f, breakable: false);
    }
}
