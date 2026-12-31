using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What is under the villa: a laboratory, white and bright, on a supply of its own. It runs back west from the lift, under the house.
public static partial class Fortress
{
    /// <summary>Ids of the laboratory, in the order it is come to.</summary>
    public const string Reception = "lab.reception", GuardRoom = "lab.guardroom", Passage = "lab.passage", Airlock = "lab.airlock", LabOne = "lab.one", ColdStore = "lab.cold", LabStores = "lab.stores",
        PassageTwo = "lab.passage.2", LabTwo = "lab.two", CellBlock = "lab.cells", MainLab = "lab.main";

    /// <summary>The cells the prisoners are held in.</summary>
    public static IReadOnlyList<string> Cells { get; } = ["lab.cell.1", "lab.cell.2", "lab.cell.3"];

    /// <summary>The cells' doors, as points in plan.</summary>
    public static IReadOnlyList<Vector2> CellDoors { get; } = [new(-3.9f, 6.15f), new(1f, 6.15f), new(5.9f, 6.15f)];

    /// <summary>The one door of the main laboratory, as a point in plan: it is shut on the player while the worm does its work.</summary>
    public static readonly Vector2 MainLabDoor = new(-8.15f, -6f);

    /// <summary>Every room of the laboratory: what the power cut upstairs doesn't touch.</summary>
    public static IReadOnlyList<string> LabRooms { get; } = [Reception, GuardRoom, Passage, Airlock, LabOne, ColdStore, LabStores, PassageTwo, LabTwo, CellBlock, .. Cells, MainLab];

    /// <summary>
    /// The tanks, by id, with where each stands in plan. None is in line with a doorway from the side the player comes to it, and nobody is
    /// posted in front of one: to lose for a tank, a shot must have been careless.
    /// </summary>
    public static IReadOnlyList<(string Id, string Room, float X, float Z)> Tanks { get; } =
    [
        ("tank.1a", LabOne, 26.6f, -12.6f), ("tank.1b", LabOne, 26.6f, 0.6f), ("tank.1c", LabOne, 15.6f, 0.6f), ("tank.1d", LabOne, 23.4f, 0.6f),
        ("tank.2a", LabTwo, 8.2f, -12.6f), ("tank.2b", LabTwo, 4.6f, -12.6f), ("tank.2c", LabTwo, -2.8f, -12.6f), ("tank.2d", LabTwo, -6.6f, -12.6f), ("tank.2e", LabTwo, -6.6f, 0.6f),
        ("tank.3a", MainLab, -10f, -16.4f), ("tank.3b", MainLab, -14.4f, -16.4f), ("tank.3c", MainLab, -24f, -16.4f), ("tank.3d", MainLab, -28.4f, -16.4f),
        ("tank.3e", MainLab, -28.4f, 4.4f), ("tank.3f", MainLab, -22f, 4.4f), ("tank.3g", MainLab, -16f, 4.4f), ("tank.3h", MainLab, -10f, 4.4f),
    ];

    /// <summary>How wide a tank is, how high its foot is, and the top of its glass, in metres.</summary>
    public const float TankWide = 1.1f, TankFoot = 0.5f, TankTop = 2.5f;

    private const float LabHigh = 3.2f, MainHigh = 5f;

    /// <summary>Smooth white panels under a lit white ceiling: slick and clean, in Gavin's words, where riveted plates were not.</summary>
    private static readonly RoomLook White = new("lab_panel", "lab_floor", "lab_ceiling");
    private static readonly RoomLook Tiled = new("wall_tiles", "floor_tiles", "ceiling_panels");
    private static readonly RoomLook Clean = new("metal_panel", "lab_floor", "metal_panel");

    private static readonly DoorDef Sliding = new(DoorKind.Slide, "door_metal", OpenSeconds: 0.5f);
    private static readonly DoorDef Sealed = new(DoorKind.Slide, "door_metal", OpenSeconds: 0.9f, HoldSeconds: 2.5f, Window: true);

    /// <summary>Bolted on the outside, which is the side that matters: anybody can let them out, on any clearance.</summary>
    private static readonly DoorDef CellDoor = new(DoorKind.Swing, "cell_bars", 0.7f, 0f, Window: true);

    private static readonly Vector3 StripLight = new(1.1f, 1.16f, 1.2f), TankLight = new(0.1f, 0.95f, 1.05f);

    /// <summary>White and evenly lit: the one part of the island with nowhere dark in it.</summary>
    private static RoomDef Sterile(RoomDef room) => room with
    {
        Ambient = new Vector3(0.58f, 0.61f, 0.63f), Fog = new FogDef(new Vector3(0.5f, 0.56f, 0.58f), 26f, 130f), TextureMetres = 2.4f, LightCell = 1.8f, SceneryInside = true, Hum = 0.35f,
    };

    private static void BuildLab(LevelBuilder b)
    {
        const float y = LabY, top = LabY + LabHigh;
        b.Box(Reception, 38f, -16f, 48.3f, -4f, y, top, White, Sterile);
        BuildCar(b, CarLow, Reception, y);
        b.Box(GuardRoom, 38f, -3.7f, 48.3f, 6f, y, top, White, Sterile);
        b.Box(Passage, 34f, -16f, 37.7f, 6f, y, top, White, Sterile);
        b.Box(Airlock, 29f, -8f, 33.7f, -4f, y, y + 2.6f, Clean, Sterile);
        b.Box(LabOne, 14f, -14f, 28.7f, 2f, y, top, White, Sterile);
        b.Box(ColdStore, 16f, -21f, 24f, -14.3f, y, y + 2.8f, Clean, room => Sterile(room) with { Ambient = new Vector3(0.36f, 0.45f, 0.55f) });
        b.Box(LabStores, 17f, 2.3f, 27f, 9f, y, top, Tiled, room => Sterile(room) with { TextureMetres = 1.6f });
        b.Box(PassageTwo, 10f, -14f, 13.7f, 2f, y, top, White, Sterile);
        b.Box(LabTwo, -8f, -14f, 9.7f, 2f, y, top, White, Sterile);
        b.Box(CellBlock, -6.2f, 2.3f, 8.2f, 6f, y, top, Tiled, room => Sterile(room) with { TextureMetres = 1.6f });
        b.Box(MainLab, -30f, -18f, -8.3f, 6f, y, y + MainHigh, White, Sterile);
        for (int i = 0; i < Cells.Count; i++)
        {
            float x = CellDoors[i].X;
            b.Box(Cells[i], x - 2.2f, 6.3f, x + 2.2f, 10f, y, y + 2.8f, Tiled, room => Sterile(room) with { TextureMetres = 1.6f, Ambient = new Vector3(0.4f, 0.42f, 0.44f) });
            b.Doorway(CellBlock, Cells[i], CellDoors[i], 1.2f, 2.2f, Clean, CellDoor);
        }

        b.Doorway(Reception, GuardRoom, new Vector2(43f, -3.85f), 1.5f, 2.3f, Clean, Sliding);
        b.Doorway(Reception, Passage, new Vector2(37.85f, -13f), 1.6f, 2.3f, Clean, Sliding);
        b.Doorway(GuardRoom, Passage, new Vector2(37.85f, 3f), 1.5f, 2.3f, Clean, Sliding);
        b.Doorway(Passage, Airlock, new Vector2(33.85f, -6f), 1.6f, 2.3f, Clean, Sealed);
        b.Doorway(Airlock, LabOne, new Vector2(28.85f, -6f), 1.6f, 2.3f, Clean, Sealed);
        b.Doorway(LabOne, ColdStore, new Vector2(20f, -14.15f), 1.5f, 2.3f, Clean, Sliding);
        b.Doorway(LabOne, LabStores, new Vector2(20f, 2.15f), 1.5f, 2.3f, Clean, Sliding);
        b.Doorway(LabOne, PassageTwo, new Vector2(13.85f, -10f), 1.6f, 2.3f, Clean, Sliding);
        b.Doorway(PassageTwo, LabTwo, new Vector2(9.85f, -2f), 1.6f, 2.3f, Clean, Sliding);
        b.Doorway(LabTwo, CellBlock, new Vector2(4f, 2.15f), 1.5f, 2.3f, Clean, Sliding);
        b.Doorway(LabTwo, MainLab, MainLabDoor, 1.8f, 2.4f, Clean, Sealed);

        foreach ((string id, string room, float x, float z) in Tanks)
        {
            const float half = TankWide / 2f;
            b.Prop(id + ".foot", room, new Vector3(x - half - 0.1f, y, z - half - 0.1f), new Vector3(x + half + 0.1f, y + TankFoot, z + half + 0.1f), "metal_panel");
            b.Barrier(id, room, new Vector3(x - half, y + TankFoot, z - half), new Vector3(x + half, y + TankTop, z + half), "tank_cyan_glow", TankWide);
            b.Scenery(id + ".cap", room, new Vector3(x - half - 0.1f, y + TankTop, z - half - 0.1f), new Vector3(x + half + 0.1f, y + TankTop + 0.3f, z + half + 0.1f), "metal_panel");
            b.BareLamp(id + ".light", room, new Vector3(x, y + 1.5f, z), TankLight, 4.5f);
        }
    }
}
