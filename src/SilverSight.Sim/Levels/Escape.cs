using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// ESCAPE, Act Two's thirteenth mission (Gavin's own; R54): an old castle in the Alps, at night, in a blizzard. A cell with nothing
/// happening in it; a voice; every door open at once; the castle's walls, with somebody else's rifle clearing the way; down through
/// the keep; and out into the snow on a snowmobile.
/// </summary>
/// <remarks>
/// X runs east, Z south, Y up. The way goes east along the cells, up a stair onto the wall, round three sides of the yard by the wall
/// walks, and then west and down all the way: keep, hall, map room, chapel, quarters, shed. This file lays the cells and the walls; what
/// is inside from there on is in <c>Escape.Keep.cs</c>, the people in <c>Escape.People.cs</c>, and what there is to do in <c>Escape.Mission.cs</c>.
/// </remarks>
public static partial class Escape
{
    /// <summary>The bay name, and the pad the mission starts at.</summary>
    public const string Bay = "escape", StartPad = "bay.escape";

    /// <summary>The heights, going down as you go on: the walls and the keep's upper floor, the cells and the great hall, the chapel and the quarters, the shed and the ground outside; and the cloud below it all.</summary>
    public const float WallY = 4f, CellY = 0f, ChapelY = -4f, ShedY = -8f, CloudY = -46f;

    /// <summary>Ids of the rooms up to the keep's door, in the order they are come to.</summary>
    public const string Cell = "cell.own", Block = "block", Wash = "wash", KitchenYard = "kitchen.yard", Linen = "linen", StairFoot = "stair.foot", StairTurn = "stair.turn", StairTop = "stair.top",
        WallNorth = "wall.north", TurretNorth = "turret.north", WallEast = "wall.east", TurretSouth = "turret.south", WallSouth = "wall.south";

    /// <summary>The slit in the player's own wall: a room of its own, too high and too narrow to climb into.</summary>
    public const string Slit = "cell.slit";

    /// <summary>The cell straight across from the player's own, open above to the gantry, and the back of it, which has a roof; and the gantry over the cells on that side.</summary>
    public const string CellAcross = "cell.s1", CellAcrossBack = "cell.s1.back", GantryWest = "gantry.west", Gantry = "gantry", GantryOut = "gantry.out";

    /// <summary>The gantry's floor, and the roof over it and the passage; and how far back the open part of the cell across goes.</summary>
    public const float GantryY = 3.9f, GantryHead = 7f, WellZ = 16f;

    /// <summary>A point in plan on the door at the gantry's west end, and how wide it is. Shut here, and only looked at.</summary>
    public static readonly Vector2 GantryIn = new(0.35f, 16.6f);

    /// <inheritdoc cref="GantryIn"/>
    public const float GantryInWide = 1f;

    /// <summary>The three stretches of wall walk, in the order they are crossed.</summary>
    public static IReadOnlyList<string> Walls { get; } = [WallNorth, WallEast, WallSouth];

    /// <summary>The other cells: three more on the player's side, and four across from them.</summary>
    public static IReadOnlyList<string> OtherCells { get; } = ["cell.n2", "cell.n3", "cell.n4", CellAcross,"cell.s2", "cell.s3", "cell.s4"];

    /// <summary>A point in plan on the doorway of the player's own cell, and on the one door out of the block.</summary>
    public static readonly Vector2 CellDoor = new(3.5f, 9.85f), BlockDoor = new(30.15f, 12f);

    /// <summary>Every door that is let go at once, as points in plan.</summary>
    public static IReadOnlyList<Vector2> CellDoors { get; } =
    [
        CellDoor, new(10.5f, 9.85f), new(17.5f, 9.85f), new(24.5f, 9.85f), new(3.5f, 14.15f), new(10.5f, 14.15f), new(17.5f, 14.15f), new(24.5f, 14.15f), BlockDoor,
    ];

    /// <summary>The light on a wall at night with snow on it, the snow in the air, and the light of a lamp and of a fire. First guesses.</summary>
    public static readonly Vector3 Night = new(0.25f, 0.29f, 0.39f);

    internal static readonly Vector3 SnowAir = new(0.1f, 0.12f, 0.17f), OldLamp = new(1.15f, 0.82f, 0.46f), ColdLamp = new(0.75f, 0.9f, 1.05f), FireLight = new(1.5f, 0.75f, 0.3f);

    internal static readonly RoomLook Dungeon = new("wall_stone", "cobbles", "wall_stone");
    internal static readonly RoomLook Works = new("wall_stone", "grating", "wall_stone");
    internal static readonly RoomLook Tiled = new("wall_tiles", "floor_tiles", "ceiling_plaster");
    internal static readonly RoomLook Ashlar = new("wall_ashlar", "cobbles", "oak_beams");
    internal static readonly RoomLook Rampart = new("wall_ashlar", "snow_path", "snow_fresh");
    internal static readonly RoomLook Frame = new("wall_ashlar", "cobbles", "wall_ashlar");

    internal static readonly DoorDef Oak = new(DoorKind.Swing, "door_oak", OpenSeconds: 0.6f);
    internal static readonly DoorDef Barred = new(DoorKind.Swing, "door_barred", 0.7f, 0f, Locked: true, Window: true);

    /// <summary>Old stone with a lamp here and there.</summary>
    internal static RoomDef Indoors(RoomDef room) => room with
    {
        Ambient = new Vector3(0.17f, 0.17f, 0.2f), Fog = new FogDef(new Vector3(0.04f, 0.04f, 0.05f), 14f, 70f), TextureMetres = 2.6f, LightCell = 1.5f, Echo = 0.6f,
    };

    /// <summary>Under the sky, in the blizzard.</summary>
    internal static RoomDef Outside(RoomDef room) => room with { OpenSky = true, Ambient = Night, Fog = new FogDef(SnowAir, 6f, 48f), LightCell = 2f, SceneryCell = 6f, TextureMetres = 3f };

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        BuildCells(b);
        BuildWalls(b);
        BuildKeep(b);
        BuildShed(b);
        BuildPeople(b);
        BuildThings(b);
        Furnish(b);
        b.Mission = Mission();

        problems = b.Problems;
        LevelDef built = b.Build();
        return built.Armed(soldiers: Weapons.Arsenal.Krieg.Id) with
        {
            Sky = new SkyDef(new Vector3(0.05f, 0.06f, 0.1f), SnowAir, CloudY, "snow", built.Sky.SkyTexture),

            // It closes in as you come out onto the wall, and never so far that a man ahead, or the light on him, is lost. At night it is
            // the dark that closes in, blue and thick, and not the grey of SUMMIT's day.
            Blizzard = new BlizzardDef
            {
                Flakes = 7f, Wind = 3f, SightMetres = 13f, WhiteSeconds = 5f, WarnsIndoors = false, CountedFrom = [WallNorth], FirstSeconds = 5f, GapsSeconds = [14f, 16f, 13f],
                White = new Vector3(0.23f, 0.27f, 0.35f),
            },
            Movers = [Parcel],
            Snowmobiles = Snowmobiles,
        };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    internal static void BuildCells(LevelBuilder b)
    {
        const float y = CellY, head = CellY + 3.2f;
        b.Box(Block, 0f, 10f, 30f, 14f, y, GantryHead, Dungeon, Indoors);
        for (int i = 0; i < 8; i++)
        {
            float x = 1f + i % 4 * 7f;
            string id = i == 0 ? Cell : OtherCells[i - 1];

            // The one straight across from yours has no roof over the front of it: the gantry looks down into it.
            bool across = id == CellAcross;
            b.Box(id, x, i < 4 ? 5f : 14.3f, x + 5f, i < 4 ? 9.7f : across ? WellZ : 19f, y, across ? GantryHead : head, Dungeon, Indoors);
            b.Doorway(Block, id, CellDoors[i], 1.1f, 2.2f, Frame, Barred with { Slot = true });
        }

        b.Box(CellAcrossBack, 1f, WellZ, 6f, 19f, y, head, Dungeon, Indoors);
        b.Link(CellAcross, CellAcrossBack);
        BuildGantry(b);

        // The slit in your own wall, high up, with the snow going by in the dark outside it.
        const float sill = y + 1.3f;
        b.Box(Slit, 2.9f, 4.4f, 4.1f, 5f, sill, y + 2.5f, Frame, room => Outside(room) with { RailEdges = [LevelBuilder.North], RailHeight = 0.02f, RailTexture = "wall_ashlar" });
        b.Hatch(Cell, Slit, y + 2.35f);
        for (int bar = 0; bar < 3; bar++)
        {
            float x = 3.2f + bar * 0.3f;
            b.Scenery($"{Slit}.bar.{bar}", Slit, new Vector3(x - 0.015f, sill, 4.62f), new Vector3(x + 0.015f, y + 2.5f, 4.65f), "gun_steel");
        }

        b.Pad(StartPad, Cell, new Vector3(4.6f, y, 7.6f), 28f);

        // Out of the block: where everybody else goes on into the kitchen yard, and you go up.
        b.Box(Wash, 30.3f, 5f, 40f, 15f, y, head, Tiled, room => Indoors(room) with { TextureMetres = 1.5f });
        b.Box(KitchenYard, 30.3f, -9f, 40f, 4.7f, y, y + 7f, Rampart, room => Outside(room) with { SeenFromAbove = true });
        b.Box(Linen, 40.3f, 6f, 47f, 13f, y, head, Dungeon, Indoors);
        b.Doorway(Block, Wash, BlockDoor, 1.8f, 2.4f, Frame, new DoorDef(DoorKind.Swing, "door_metal", 0.6f, 0f, Locked: true));
        b.Doorway(Wash, KitchenYard, new Vector2(35f, 4.85f), 2.4f, 2.4f, Frame);
        b.Doorway(Wash, Linen, new Vector2(40.15f, 10f), 1.6f, 2.3f, Frame, Oak);

        // The stair, twice round its own wall.
        b.Box(StairFoot, 47.3f, 6f, 49.3f, 9f, y, head, Ashlar, Indoors);
        b.Doorway(Linen, StairFoot, new Vector2(47.15f, 7.5f), 1.5f, 2.3f, Frame, Oak);
        IReadOnlyList<string> up = b.Steps("stair.a", new Vector2(47.3f, 9f), Vector2.UnitY, Vector2.UnitX, 2f, 10, 0.35f, y, 0.2f, WallY + 3f, Ashlar, Indoors);
        b.Box(StairTurn, 47.3f, 12.5f, 51.6f, 14.6f, y + 2f, WallY + 3f, Ashlar, Indoors);
        IReadOnlyList<string> round = b.Steps("stair.b", new Vector2(49.6f, 12.5f), -Vector2.UnitY, Vector2.UnitX, 2f, 10, 0.35f, y + 2f, 0.2f, WallY + 3f, Ashlar, Indoors);
        b.Box(StairTop, 49.6f, 5f, 53f, 9f, WallY, WallY + 3f, Ashlar, Indoors);
        b.Link(StairFoot, up[0]);
        b.Link(up[^1], StairTurn);
        b.Link(StairTurn, round[0]);
        b.Link(round[^1], StairTop);
    }

    /// <summary>
    /// The gantry over the cells on the south side, open to the passage below it, and to the front of the cell across from yours. Nobody gets up to it
    /// here. RESCUE is played from it (R58).
    /// </summary>
    internal static void BuildGantry(LevelBuilder b)
    {
        Func<RoomDef, RoomDef> railed = room => Indoors(room) with { RailTexture = "railing", RailHeight = 1.05f };
        b.Box(GantryWest, 1f, WellZ, 6f, 19f, GantryY, GantryHead, Works, railed);
        b.Box(Gantry, 6f, 14f, 30f, 19f, GantryY, GantryHead, Works, railed);
        b.Box(GantryOut, 30.3f, 15.4f, 33.5f, 18.6f, GantryY, GantryHead, Works, Indoors);
        b.Link(GantryWest, Gantry);
        b.Doorway(Gantry, GantryOut, new Vector2(30.15f, 17f), 1.6f, 2.3f, Frame);

        // A rail along it: looked and shot over, and not climbed.
        b.Link(Block, Gantry, fence: true);
        b.Link(CellAcross, GantryWest, fence: true);
        b.Link(CellAcross, Gantry, fence: true);
    }

    internal static void BuildWalls(LevelBuilder b)
    {
        const float y = WallY;

        // Three sides of the yard. A drop on either hand, and a stone rail to keep you from it.
        Func<RoomDef, RoomDef> Walk(params int[] rails) => room => Outside(room) with { RailEdges = rails, RailHeight = 1.05f, RailTexture = "wall_ashlar" };
        b.Box(WallNorth, 53.3f, 5.4f, 93.3f, 9f, y, y + 5f, Rampart, Walk(LevelBuilder.North, LevelBuilder.South));
        b.Box(WallEast, 95.8f, 11.8f, 99.4f, 51.8f, y, y + 5f, Rampart, Walk(LevelBuilder.East, LevelBuilder.West));
        b.Box(WallSouth, 53.3f, 54.2f, 93.3f, 57.8f, y, y + 5f, Rampart, Walk(LevelBuilder.North, LevelBuilder.South));
        b.Box(TurretNorth, 93.6f, 3.4f, 101.6f, 11.5f, y, y + 4f, Ashlar, Indoors);
        b.Box(TurretSouth, 93.6f, 52.1f, 101.6f, 60.1f, y, y + 4f, Ashlar, Indoors);
        b.Doorway(StairTop, WallNorth, new Vector2(53.15f, 7.2f), 1.5f, 2.3f, Frame, Oak);
        b.Doorway(WallNorth, TurretNorth, new Vector2(93.45f, 7.2f), 2.2f, 2.8f, Frame);
        b.Doorway(TurretNorth, WallEast, new Vector2(97.6f, 11.65f), 2.2f, 2.8f, Frame);
        b.Doorway(WallEast, TurretSouth, new Vector2(97.6f, 51.95f), 2.2f, 2.8f, Frame);
        b.Doorway(TurretSouth, WallSouth, new Vector2(93.45f, 56f), 2.2f, 2.8f, Frame);

        // The teeth of the wall, just outside the rail: they are looked past, and nothing walks into them.
        foreach (string wall in Walls)
        {
            RoomDef room = b.RoomOf(wall)!;
            float x0 = room.Outline.Min(point => point.X), x1 = room.Outline.Max(point => point.X), z0 = room.Outline.Min(point => point.Y), z1 = room.Outline.Max(point => point.Y);
            bool eastWest = x1 - x0 > z1 - z0;
            float length = eastWest ? x1 - x0 : z1 - z0;
            for (int i = 0; ToothGap * i + ToothWide < length; i++)
            {
                float along = ToothGap * i + 0.5f;
                foreach (bool far in (bool[])[false, true])
                {
                    // Lower on the side of the yard, or half of what is done from the keep would be done through stone.
                    float high = far == (wall == WallNorth) ? InnerToothHigh : ToothHigh;
                    Vector3 min = eastWest ? new Vector3(x0 + along, y, far ? z1 : z0 - ToothDeep) : new Vector3(far ? x1 : x0 - ToothDeep, y, z0 + along);
                    Vector3 size = eastWest ? new Vector3(ToothWide, high, ToothDeep) : new Vector3(ToothDeep, high, ToothWide);
                    string id = $"{wall}.tooth.{(far ? "b" : "a")}{i}";
                    b.Scenery(id, wall, min, min + size, "wall_ashlar", 2f);
                    b.Scenery(id + ".snow", wall, min with { Y = y + high }, min + size + Vector3.UnitY * 0.1f, "snow_fresh", 2f);
                }
            }
        }
    }

    /// <summary>The teeth along the walls: how wide, deep and high, and from the start of one to the next, in metres; and how high those on the side of the yard are.</summary>
    internal const float ToothWide = 1.2f, ToothDeep = 0.5f, ToothHigh = 1.85f, ToothGap = 2.5f, InnerToothHigh = 1.4f;
}
