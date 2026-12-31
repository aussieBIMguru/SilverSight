using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// From the keep's door down: the guard room, the long gallery, the great hall, the map room, the chapel with the machines in it, where
// the guards sleep, and the shed with the snowmobiles; and the way out through the snow.
public static partial class Escape
{
    /// <summary>Ids of the rooms from the keep's door on, in the order they are come to.</summary>
    public const string GuardRoom = "keep.guardroom", Gallery = "keep.gallery", Hall = "keep.hall", MapRoom = "keep.maps", Chapel = "chapel", Passage = "quarters.passage", Bunks = "quarters.bunks",
        Drying = "quarters.drying", StoreWay = "store.way", Store = "store.property", Shed = "shed", Forecourt = "out.forecourt", Road = "out.road";

    /// <summary>A point in plan on the shed's big door, and on the keep's door from the last of the walls.</summary>
    public static readonly Vector2 GarageDoor = new(-16.15f, 86f), KeepDoor = new(53.15f, 56f);

    /// <summary>The machine that is yours, and the three that are to be wrecked.</summary>
    public const string OwnSled = "sled.own";

    /// <inheritdoc cref="OwnSled"/>
    public static IReadOnlyList<string> OtherSleds { get; } = ["sled.two", "sled.three", "sled.four"];

    /// <summary>How long, wide and high one is.</summary>
    internal const float SledLong = 2.8f, SledWide = 1.1f, SledHigh = 1.1f;

    internal static SnowmobileDef[] Snowmobiles => [.. ((string[])[OwnSled, .. OtherSleds]).Select(hull => new SnowmobileDef(hull, FaceWest))];

    /// <summary>The way out: through the big door, across the forecourt, and off down the road. A first guess.</summary>
    internal static Vector3[] WayOut { get; } =
    [
        new(-8f, ShedY, 86f), new(-22f, ShedY, 86f), new(-48f, ShedY, 89f), new(-80f, ShedY, 84f), new(-124f, ShedY, 91f), new(-170f, ShedY, 83f), new(-226f, ShedY, 88f),
    ];

    internal static readonly RoomLook Panelled = new("wall_panelled", "floor_planks", "oak_beams");
    internal static readonly RoomLook Great = new("wall_ashlar", "limestone_floor", "oak_beams");
    internal static readonly RoomLook Plain = new("stucco", "floor_planks", "ceiling_plaster");
    internal static readonly RoomLook Garage = new("works_wall", "concrete_floor", "shed_iron");
    internal static readonly RoomLook Snowfield = new("rock_snow", "snow_path", "snow_fresh");

    /// <summary>The guard room straight off the last of the walls: two of the men on it come out of there, in RESCUE as well.</summary>
    internal static void BuildGuardRoom(LevelBuilder b)
    {
        b.Box(GuardRoom, 43f, 50f, 53f, 60f, WallY, WallY + 3.4f, Panelled, Indoors);
        b.Doorway(WallSouth, GuardRoom, KeepDoor, 1.6f, 2.4f, Frame, Oak);
    }

    internal static void BuildKeep(LevelBuilder b)
    {
        const float up = WallY, down = CellY, low = ChapelY;

        // The upper floor: the guard room, and a gallery the length of the keep.
        BuildGuardRoom(b);
        b.Box(Gallery, 37f, 24f, 42.7f, 60f, up, up + 4.2f, Panelled, Indoors);
        b.Doorway(GuardRoom, Gallery, new Vector2(42.85f, 57f), 1.8f, 2.5f, Frame, Oak);

        // Down into the great hall by its own stair.
        b.Box(Hall, 8f, 22f, 30.4f, 46f, down, down + 8.4f, Great, room => Indoors(room) with { Echo = 0.8f });
        IReadOnlyList<string> stair = b.Steps("hall.stair", new Vector2(36.7f, 26f), -Vector2.UnitX, Vector2.UnitY, 4f, 20, 0.3f, up, -0.2f, up + 4.2f, Great, Indoors);
        b.Doorway(Gallery, stair[0], new Vector2(36.85f, 28f), 2.6f, 2.8f, Frame);
        b.Doorway(stair[^1], Hall, new Vector2(30.55f, 28f), 3f, 3.4f, Frame);

        b.Box(MapRoom, 8f, 46.3f, 20f, 57f, down, down + 3.6f, Panelled, Indoors);
        b.Doorway(Hall, MapRoom, new Vector2(14f, 46.15f), 1.8f, 2.5f, Frame, Oak);

        // The chapel, under it.
        IReadOnlyList<string> crypt = b.Steps("chapel.stair", new Vector2(7.7f, 49f), -Vector2.UnitX, Vector2.UnitY, 3f, 20, 0.3f, down, -0.2f, down + 3.2f, Ashlar, Indoors);
        b.Box(Chapel, -20f, 42f, 1.4f, 58f, low, low + 7.4f, Great, room => Indoors(room) with { Echo = 0.8f, Hum = 0.5f });
        b.Doorway(MapRoom, crypt[0], new Vector2(7.85f, 50.5f), 1.8f, 2.5f, Frame, Oak);
        b.Doorway(crypt[^1], Chapel, new Vector2(1.55f, 50.5f), 2f, 2.8f, Frame);

        // Where the guards sleep, and dry their coats; and the store their prisoners' things are kept in.
        const float head = low + 3f;
        b.Box(Passage, -14f, 58.3f, -10.5f, 70f, low, head, Plain, Indoors);
        b.Box(Bunks, -10.2f, 60f, 4f, 70f, low, head, Plain, Indoors);
        b.Box(Drying, 4.3f, 60f, 13f, 70f, low, head, Plain, Indoors);
        b.Box(StoreWay, 13.3f, 63f, 20f, 65.5f, low, head, Dungeon, Indoors);
        b.Box(Store, 20.3f, 59f, 28f, 69f, low, head, Dungeon, Indoors);
        b.Doorway(Chapel, Passage, new Vector2(-12.2f, 58.15f), 1.6f, 2.4f, Frame, Oak);
        b.Doorway(Passage, Bunks, new Vector2(-10.35f, 65f), 1.5f, 2.3f, Frame, Oak);
        b.Doorway(Bunks, Drying, new Vector2(4.15f, 65f), 1.5f, 2.3f, Frame, Oak);
        b.Doorway(Drying, StoreWay, new Vector2(13.15f, 64.2f), 1.4f, 2.3f, Frame, Oak);
        b.Doorway(StoreWay, Store, new Vector2(20.15f, 64.2f), 1.4f, 2.3f, Frame, Oak);
    }

    internal static void BuildShed(LevelBuilder b)
    {
        const float y = ShedY;
        IReadOnlyList<string> stair = b.Steps("shed.stair", new Vector2(6f, 70.3f), Vector2.UnitY, Vector2.UnitX, 3f, 20, 0.3f, ChapelY, -0.2f, ChapelY + 3f, Ashlar, Indoors);
        b.Box(Shed, -16f, 76.6f, 14f, 97f, y, y + 5.4f, Garage, room => Indoors(room) with { TextureMetres = 3f });
        b.Doorway(Drying, stair[0], new Vector2(7.5f, 70.15f), 1.6f, 2.4f, Frame, Oak);
        b.Doorway(stair[^1], Shed, new Vector2(7.5f, 76.45f), 2f, 2.6f, Frame);

        BuildRoad(b);
        b.Doorway(Shed, Forecourt, GarageDoor, 5f, 3.4f, Frame, new DoorDef(DoorKind.Lift, "hazard_door", 3f, 0f, Locked: true));

        // Four of them, well apart: one going up must not take the next with it. Yours is the one with a clear run at the door.
        Sled(b, OwnSled, -8f, 86f, burns: false);
        Sled(b, OtherSleds[0], -8f, 79.4f, burns: true);
        Sled(b, OtherSleds[1], -8f, 93.6f, burns: true);
        Sled(b, OtherSleds[2], 6f, 91f, burns: true);
    }

    /// <summary>The forecourt, and the road away from it. RESCUE looks down on both from a window.</summary>
    internal static void BuildRoad(LevelBuilder b)
    {
        b.Box(Forecourt, -60f, 70f, -16.3f, 102f, ShedY, ShedY + 7f, Snowfield, Outside);
        b.Box(Road, -244f, 74f, -60f, 98f, ShedY, ShedY + 7f, Snowfield, room => Outside(room) with { LightCell = 6f });
        b.Link(Forecourt, Road);
    }

    internal static void Sled(LevelBuilder b, string id, float x, float z, bool burns) =>
        b.Add(new PropDef(id, Shed, new Vector3(x - SledLong / 2f, ShedY, z - SledWide / 2f), new Vector3(x + SledLong / 2f, ShedY + SledHigh, z + SledWide / 2f), "plant_yellow", 1f, Explosive: burns));
}
