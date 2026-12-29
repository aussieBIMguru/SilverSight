using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// UNDERWORKS, the ninth mission of Act Two (Gavin's own; R50): the caves under the mansion, and the shelter the Meridian
/// is building in them for itself. Loud from the second room to the last: caverns and finished rooms by turns, men on
/// ropes over drops with no bottom, three prisoners, the server that says where they strike next, and Sparrow.
/// </summary>
/// <remarks>
/// X runs east, Z south, Y up. One way through, west to east, in two halves: the upper one 4 m under the start and the
/// lower one 8 m under it, with a slope of rock between. This file lays the first half, <c>Underworks.Deep.cs</c> the
/// second. Every chasm is rooms of its own, very deep, that nobody lands in and lives; what crosses one is rooms too, so
/// that people walk over it as they would any floor.
/// </remarks>
public static partial class Underworks
{
    /// <summary>The bay name, and the pad the mission starts at.</summary>
    public const string Bay = "underworks", StartPad = "bay.underworks";

    /// <summary>The heights: the stair's head, the two halves, the corridor's end, the wood outside, and the bottom of every chasm.</summary>
    public const float StairY = 0f, UpperY = -4f, LowerY = -8f, ShaftY = -4f, LightY = 4.4f, AbyssY = -56f;

    /// <summary>Ids of the first half, in the order they are come to.</summary>
    public const string Landing = "stair.head", Entry = "entry", FirstWest = "first.w", FirstEast = "first.e", FirstShelf = "first.shelf", HallNorth = "hall.n", HallSouth = "hall.s", Bunks = "bunks", Stores = "stores",
        Growing = "growing", RelayRoom = "relay.room", RavineNear = "ravine.near", BridgeWest = "bridge.w", BridgePier = "bridge.pier", BridgeEast = "bridge.e", RavineFar = "ravine.far",
        CellBlock = "cells", Cell = "cell.held", GuardRoom = "guardroom", Lab = "lab";

    /// <summary>The floors that kill whoever comes down on them: every piece of every chasm.</summary>
    public static IReadOnlyList<string> Chasms { get; } =
    [
        "ravine.n", "ravine.n.w", "ravine.n.e", "ravine.s", "ravine.s.w", "ravine.s.e",
        "great.pit.n", "great.pit.nw", "great.pit.ne", "great.pit.s", "great.pit.sw", "great.pit.se", "arena.pit",
    ];

    private static readonly RoomLook Rock = new(Stone, "limestone_floor", Stone);
    private static readonly RoomLook Finished = new("shelter_wall", "shelter_floor", "ceiling_panels");
    private static readonly RoomLook Poured = new("concrete_wall", "concrete_floor", "concrete_wall");
    private static readonly RoomLook Frame = new("door_frame", "deck_plate", "door_frame");
    private static readonly RoomLook Planks = new(Stone, "bridge_planks", Stone);
    private static readonly RoomLook Span = new(Stone, "concrete_floor", Stone);

    /// <summary>What the caves are cut in: pale, so that men in black can be seen against it.</summary>
    private const string Stone = "limestone";
    private static readonly RoomLook Tiled = new("wall_tiles", "floor_tiles", "ceiling_plaster");

    private static readonly DoorDef Steel = new(DoorKind.Slide, "door_metal", 0.6f, 0f);

    /// <summary>In the caves: barely enough to see the shape of a place by, and the work lamps stand in pools of their own (Gavin, 29 Dec 2026: "somewhat moody", and after that "still quite bright").</summary>
    private static RoomDef InRock(RoomDef room) => room with
    {
        Ambient = new Vector3(0.155f, 0.17f, 0.22f), Fog = new FogDef(new Vector3(0.018f, 0.022f, 0.03f), 12f, 75f), TextureMetres = 4f, LightCell = 2f, Echo = 0.85f,
    };

    /// <summary>In a chasm: black before its walls are half way down.</summary>
    private static RoomDef Deep(RoomDef room) => InRock(room) with { Ambient = new Vector3(0.11f, 0.135f, 0.2f), Fog = new FogDef(new Vector3(0.012f, 0.015f, 0.022f), 8f, 60f), LightCell = 6f, TextureMetres = 5f };

    /// <summary>In the finished rooms: a tube of light here and there, and dim corners between them.</summary>
    private static RoomDef InShelter(RoomDef room) => room with
    {
        Ambient = new Vector3(0.16f, 0.18f, 0.175f), Fog = new FogDef(new Vector3(0.05f, 0.06f, 0.06f), 14f, 60f), TextureMetres = 3.4f, LightCell = 1.5f, Hum = 0.35f,
    };

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        BuildUpper(b);
        BuildLower(b);
        BuildArena(b);
        BuildPeople(b);
        BuildDevices(b);
        BuildRock(b);
        Furnish(b);
        b.Mission = Mission();

        problems = b.Problems;
        LevelDef built = b.Build();
        NightTuning night = NightTuning.Default;
        return built.Armed(soldiers: Weapons.Arsenal.Krieg.Id) with
        {
            Sky = new SkyDef(night.Zenith, night.Horizon, LightY - 0.4f, "undergrowth", built.Sky.SkyTexture),
            DeadlyFloors = new DeadlyFloorDef([.. Chasms]) { Message = "IT WAS A LONG WAY DOWN" },
        };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    private static void BuildUpper(LevelBuilder b)
    {
        const float y = UpperY;

        // The stair down from the mansion, and the post at its foot, where the welcome is read out.
        b.Box(Landing, 0f, 0f, 6f, 5f, StairY, StairY + 3f, Rock, InRock);
        IReadOnlyList<string> down = b.Steps("stair", new Vector2(6f, 0.5f), Vector2.UnitX, Vector2.UnitY, 4f, 20, 0.3f, StairY, (UpperY - StairY) / 20f, StairY + 3f, Rock, InRock);
        b.Box(Entry, 12f, -3f, 26f, 9f, y, y + 4.6f, Poured, InShelter);
        b.Link(Landing, down[0]);
        b.Link(down[^1], Entry);
        b.Pad(StartPad, Landing, new Vector3(1.6f, StairY, 2.5f), -90f);

        // The first cavern: a wide floor, and a shelf along its north side that a ramp goes up to.
        b.Box(FirstWest, 26.3f, -8f, 40f, 14f, y, y + 9f, Rock, InRock);
        b.Box(FirstEast, 40f, -5f, 56f, 18f, y, y + 11f, Rock, InRock);
        b.Box("first.nook", 30f, 14f, 38f, 19f, y, y + 5f, Rock, InRock);
        b.Box("first.foot", 28f, -11f, 32f, -8f, y, y + 7f, Rock, InRock);
        b.Box("first.ramp", 32f, -11f, 40f, -8f, y, y + 7f, Rock, room => InRock(room) with { FloorGradient = new Vector2(0.25f, 0f) });
        b.Box(FirstShelf, 40f, -11f, 54f, -5f, y + 2f, y + 9f, Rock, InRock);
        b.Doorway(Entry, FirstWest, new Vector2(26.15f, 3f), 2.4f, 2.6f, Frame, Steel);
        b.Link(FirstWest, FirstEast);
        b.Link(FirstWest, "first.nook");
        b.Link(FirstWest, "first.foot");
        b.Link("first.foot", "first.ramp", sloping: true);
        b.Link("first.ramp", FirstShelf, sloping: true);
        b.Link(FirstShelf, FirstEast);

        // The first shelter, finished: a corridor shut half way by a grille, so that the way goes through the rooms.
        const float head = y + 3.2f;
        b.Box(HallNorth, 56.3f, 3f, 60.3f, 14f, y, head, Finished, InShelter);
        b.Box(HallSouth, 56.3f, 14f, 60.3f, 33f, y, head, Finished, InShelter);
        b.Box(Bunks, 60.6f, 3f, 74f, 12f, y, head, Finished, InShelter);
        b.Box(Stores, 60.6f, 12.3f, 74f, 21.5f, y, head, Finished, InShelter);
        b.Box(Growing, 60.6f, 21.8f, 77.7f, 33f, y, head, Finished with { Floor = "grating" }, InShelter);
        b.Box(RelayRoom, 49f, 22f, 56f, 30f, y, head, Poured, InShelter);
        b.Doorway(FirstEast, HallNorth, new Vector2(56.15f, 8f), 1.8f, 2.4f, Frame, Steel);
        b.Link(HallNorth, HallSouth, fence: true);
        b.Doorway(HallNorth, Bunks, new Vector2(60.45f, 7f), 1.5f, 2.3f, Frame, Steel);
        b.Doorway(Bunks, Stores, new Vector2(71f, 12.15f), 1.5f, 2.3f, Frame);
        b.Doorway(Stores, HallSouth, new Vector2(60.45f, 18f), 1.5f, 2.3f, Frame, Steel);
        b.Doorway(HallSouth, RelayRoom, new Vector2(56.15f, 26f), 1.4f, 2.3f, Frame, Steel);
        b.Doorway(HallSouth, Growing, new Vector2(60.45f, 29.5f), 1.5f, 2.3f, Frame, Steel);

        // The ravine: two ledges, a pier of rock standing up out of the middle of it, and a plank bridge to it and on.
        const float roof = y + 14f;
        b.Box(RavineNear, 78f, 18f, 84f, 36f, y, y + 10f, Rock, InRock);
        b.Box(BridgeWest, 84f, 25.4f, 94f, 28.6f, y, roof, Planks, InRock);
        b.Box(BridgePier, 94f, 22f, 101f, 32f, y, roof, Rock, InRock);
        b.Box(BridgeEast, 101f, 25.4f, 111f, 28.6f, y, roof, Planks, InRock);
        b.Box(RavineFar, 111f, 18f, 118f, 36f, y, y + 10f, Rock, InRock);
        b.Box("ravine.n", 84f, 8f, 111f, 22f, AbyssY, roof, Rock, Deep);
        b.Box("ravine.n.w", 84f, 22f, 94f, 25.4f, AbyssY, roof, Rock, Deep);
        b.Box("ravine.n.e", 101f, 22f, 111f, 25.4f, AbyssY, roof, Rock, Deep);
        b.Box("ravine.s", 84f, 32f, 111f, 46f, AbyssY, roof, Rock, Deep);
        b.Box("ravine.s.w", 84f, 28.6f, 94f, 32f, AbyssY, roof, Rock, Deep);
        b.Box("ravine.s.e", 101f, 28.6f, 111f, 32f, AbyssY, roof, Rock, Deep);
        b.Doorway(Growing, RavineNear, new Vector2(77.85f, 27f), 1.8f, 2.4f, Frame, Steel);
        foreach ((string from, string to) in ((string, string)[])
        [
            (RavineNear, BridgeWest), (BridgeWest, BridgePier), (BridgePier, BridgeEast), (BridgeEast, RavineFar), (RavineNear, "ravine.n"), (RavineNear, "ravine.n.w"), (RavineNear, "ravine.s"), (RavineNear, "ravine.s.w"),
            (RavineFar, "ravine.n"), (RavineFar, "ravine.n.e"), (RavineFar, "ravine.s"), (RavineFar, "ravine.s.e"), (BridgeWest, "ravine.n.w"), (BridgeWest, "ravine.s.w"), (BridgeEast, "ravine.n.e"), (BridgeEast, "ravine.s.e"),
            (BridgePier, "ravine.n"), (BridgePier, "ravine.n.w"), (BridgePier, "ravine.n.e"), (BridgePier, "ravine.s"), (BridgePier, "ravine.s.w"), (BridgePier, "ravine.s.e"),
            ("ravine.n", "ravine.n.w"), ("ravine.n", "ravine.n.e"), ("ravine.s", "ravine.s.w"), ("ravine.s", "ravine.s.e"),
        ])
        {
            b.Link(from, to);
        }

        // Where they keep people: a block with one cell in use, the guards' room, and a white room with a drain in it.
        b.Box(CellBlock, 118.3f, 23f, 138f, 28f, y, head, Poured, InShelter);
        b.Box(Cell, 122f, 17.6f, 127f, 22.7f, y, head, Poured, InShelter);
        b.Box("cell.empty", 128f, 17.6f, 133f, 22.7f, y, head, Poured, InShelter);
        b.Box(GuardRoom, 121f, 28.3f, 132f, 35f, y, head, Finished, InShelter);
        b.Box(Lab, 138.3f, 17.6f, 152f, 31f, y, head, Tiled, room => InShelter(room) with { TextureMetres = 1.5f });
        b.Doorway(RavineFar, CellBlock, new Vector2(118.15f, 25.5f), 1.8f, 2.4f, Frame, Steel);
        b.Doorway(CellBlock, Cell, CellDoor, 1.1f, 2.2f, Frame, new DoorDef(DoorKind.Swing, "door_barred", 0.7f, 0f, Locked: true, Window: true));
        b.Doorway(CellBlock, "cell.empty", new Vector2(130.5f, 22.85f), 1.1f, 2.2f, Frame, new DoorDef(DoorKind.Swing, "door_barred", 0.7f, 0f, StartsOpen: true, Window: true));
        b.Doorway(CellBlock, GuardRoom, new Vector2(126.5f, 28.15f), 1.5f, 2.3f, Frame, Steel);
        b.Doorway(CellBlock, Lab, new Vector2(138.15f, 25.5f), 1.6f, 2.3f, Frame, Steel);
    }

    /// <summary>The way into the cell somebody is in, as a point in plan.</summary>
    public static readonly Vector2 CellDoor = new(124.5f, 22.85f);
}
