using System.Numerics;
using SilverSight.Sim.World;
using static SilverSight.Sim.Levels.Escape;

namespace SilverSight.Sim.Levels;

/// <summary>
/// RESCUE, Act Two's bonus mission (Gavin's own; R58): ESCAPE's night again, through Sparrow's eyes. From the Meridian's own table, across a
/// courtyard nobody saw the first time, to a rope over the cells; then the rifle, high on the keep, and the way back to a room with a window.
/// </summary>
/// <remarks>
/// It is the same castle, and the parts both missions have are <see cref="Escape"/>'s own methods: the cells and the gantry, the walls, the
/// guard room's door, the forecourt and the road. What is only here is west of the cells (the table, the stair, the court), and above the keep
/// (the parapet, the upper rooms, Sparrow's quarters). The keep under them is not built, since nobody here goes into it. This file lays the
/// rooms; the air between the parapet and the walls is in <c>Rescue.Parapet.cs</c>, the people in <c>Rescue.People.cs</c>, what is seen with
/// the controls gone in <c>Rescue.Scenes.cs</c>, and what there is to do in <c>Rescue.Mission.cs</c>.
/// </remarks>
public static partial class Rescue
{
    /// <summary>The bay name, and the pad the mission starts at.</summary>
    public const string Bay = "rescue", StartPad = "bay.rescue";

    /// <summary>Ids of the rooms up to the gantry, in the order they are come to.</summary>
    public const string Chamber = "council.chamber", Corridor = "council.corridor", Lobby = "council.lobby", Court = "court", Woodshed = "woodshed", Stables = "stables", TowerFoot = "tower.foot", TowerTop = "tower.top";

    /// <summary>Ids of the rooms from the gantry on: the stair up inside the keep, the landing at the head of it, and those off the parapet, high in the keep.</summary>
    public const string KeepTurn = "keep.turn", KeepHead = "keep.head", Landing = "upper.landing", Trophies = "upper.trophies", Library = "upper.library", WestGallery = "upper.gallery", LastPassage = "upper.passage",
        Quarters = "sparrow.quarters", Window = "sparrow.window";

    /// <summary>The floor of the castle's west side where the table is, and of the upper rooms, which is the parapet's own.</summary>
    public const float CouncilY = 4f, UpperY = NestY;

    /// <summary>Points in plan on the doors that matter: the council's own, the one over the cells, the one from the parapet into the keep, and Sparrow's.</summary>
    public static readonly Vector2 ChamberDoor = new(-20.5f, 24.15f), ParapetOut = new(53.1f, 45f), QuartersDoor = new(-13.85f, 63.5f);

    /// <summary>What a room by firelight looks like when nobody is to have a face.</summary>
    private static RoomDef ByFirelight(RoomDef room) => Indoors(room) with { Ambient = new Vector3(0.1f, 0.085f, 0.09f), Fog = new FogDef(new Vector3(0.012f, 0.012f, 0.016f), 10f, 46f), TextureMetres = 3f, LightCell = 0.5f };

    /// <summary>The court: darker than the walls are, so that keeping out of the lamps is worth something.</summary>
    private static RoomDef InTheDark(RoomDef room) => Outside(room) with { Ambient = CourtNight, Fog = new FogDef(SnowAir, 12f, 70f), LightCell = 1.2f, SeenFromAbove = true };

    /// <summary>The light in the court away from its lamps. A first guess, and what <see cref="Dark"/> and <see cref="Lit"/> are set by.</summary>
    private static readonly Vector3 CourtNight = new(0.15f, 0.18f, 0.27f);

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        BuildCells(b);
        BuildWalls(b);
        BuildGuardRoom(b);
        BuildRoad(b);
        BuildCouncil(b);
        BuildCourt(b);
        BuildWayUp(b);
        BuildParapet(b);
        BuildUpperRooms(b);
        BuildCast(b);
        BuildThings(b);
        FurnishRescue(b);
        b.Mission = Mission();

        problems = b.Problems;
        LevelDef built = b.Build();
        return built.Armed(soldiers: Weapons.Arsenal.Krieg.Id) with
        {
            Sky = new SkyDef(new Vector3(0.05f, 0.06f, 0.1f), SnowAir, CloudY, "snow", built.Sky.SkyTexture),

            // The same snow, and no whiteouts: from up here it is only weather.
            Blizzard = new BlizzardDef { Flakes = 4f, Wind = 2.4f, FirstSeconds = Prison.NoWhiteout },
            Movers = [Parcel with { AtSeconds = 0f, After = Slid, BringsDevices = [] }],
            Snowmobiles = [new SnowmobileDef(OwnSled, FaceWest)],
        };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    /// <summary>Where the table is, and the back stair down from it.</summary>
    private static void BuildCouncil(LevelBuilder b)
    {
        const float y = CouncilY;
        b.Box(Chamber, -32f, 24.3f, -18f, 35f, y, y + 3.8f, Panelled, ByFirelight);
        b.Pad(StartPad, Chamber, new Vector3(-20.2f, y, 30f), FaceWest);
        b.Box(Corridor, -34f, 21f, -14f, 24f, y, y + 3f, Panelled, Indoors);
        b.Doorway(Corridor, Chamber, ChamberDoor, 1.6f, 2.4f, Frame, Oak with { Locked = true });

        IReadOnlyList<string> down = b.Steps("council.stair", new Vector2(-31f, 21f), -Vector2.UnitY, Vector2.UnitX, 3f, 20, 0.35f, y, -0.2f, y + 3f, Ashlar, Indoors);
        b.Box(Lobby, -31f, 9.3f, -26f, 14f, CellY, CellY + 3.2f, Ashlar, Indoors);
        b.Link(Corridor, down[0]);
        b.Link(down[^1], Lobby);
    }

    /// <summary>The court on the castle's west side: the stables and the woodshed on the north of it, and the tower whose stair goes up to the gantry.</summary>
    private static void BuildCourt(LevelBuilder b)
    {
        const float y = CellY;
        b.Box(Court, -34f, -12f, -6f, 9f, y, y + 8f, Rampart, InTheDark);
        b.Doorway(Lobby, Court, new Vector2(-28.5f, 9.15f), 1.6f, 2.3f, Frame, Oak);
        b.Box(Woodshed, -33f, -16f, -28f, -12.3f, y, y + 2.8f, new RoomLook("timber_wall", "cobbles", "oak_beams"), Indoors);
        b.Box(Stables, -20f, -18f, -12f, -12.3f, y, y + 3.2f, new RoomLook("timber_wall", "cobbles", "oak_beams"), Indoors);
        b.Doorway(Court, Woodshed, new Vector2(-30.5f, -12.15f), 1.5f, 2.2f, Frame, Oak);
        b.Doorway(Court, Stables, new Vector2(-16f, -12.15f), 1.6f, 2.5f, Frame);

        // Up the tower to the back of the gantry. The door at the top is the one that is shut in ESCAPE.
        b.Box(TowerFoot, -5.7f, 2f, -2f, 6f, y, y + 3.2f, Ashlar, Indoors);
        b.Doorway(Court, TowerFoot, new Vector2(-5.85f, 4f), 1.5f, 2.3f, Frame, Oak);
        IReadOnlyList<string> up = b.Steps("tower.stair", new Vector2(-5.7f, 6f), Vector2.UnitY, Vector2.UnitX, 3.7f, 20, 0.3f, y, GantryY / 20f, GantryHead, Ashlar, Indoors);
        b.Box(TowerTop, -5.7f, 12f, -0.3f, 19f, GantryY, GantryHead, Ashlar, Indoors);
        b.Link(TowerFoot, up[0]);
        b.Link(up[^1], TowerTop);
        b.Doorway(TowerTop, GantryWest, GantryIn, GantryInWide, 2.2f, Frame, Oak with { Locked = true, Kind = DoorKind.Slide }); // The wall is thicker than the door is wide: swung open, it stood through the stone.
    }

    /// <summary>Out of the far end of the gantry, and up inside the keep in two flights to the parapet's door.</summary>
    private static void BuildWayUp(LevelBuilder b)
    {
        const int half = 22;
        const float tread = 0.32f, rise = (NestY - GantryY) / (2 * half), turn = GantryY + rise * half, north = 15.4f, wide = 2f;
        IReadOnlyList<string> first = b.Steps("keep.stair.a", new Vector2(33.8f, north), Vector2.UnitX, Vector2.UnitY, wide, half, tread, GantryY, rise, turn + 3f, Ashlar, Indoors);
        const float turnFrom = 33.8f + tread * half, turnTo = turnFrom + 2.6f;
        b.Box(KeepTurn, turnFrom, north, turnTo, north + wide, turn, turn + 3f, Ashlar, Indoors);
        IReadOnlyList<string> second = b.Steps("keep.stair.b", new Vector2(turnTo, north), Vector2.UnitX, Vector2.UnitY, wide, half, tread, turn, rise, NestY + 3f, Ashlar, Indoors);
        b.Box(KeepHead, turnTo + tread * half, north, 52.9f, 20f, NestY, NestY + 3f, Ashlar, Indoors);
        b.Doorway(GantryOut, first[0], new Vector2(33.65f, 16.4f), 1.6f, 2.3f, Frame);
        b.Link(first[^1], KeepTurn);
        b.Link(KeepTurn, second[0]);
        b.Link(second[^1], KeepHead);
    }

    /// <summary>The rooms at the top of the keep, whose shutters are closed: from the parapet's far end to Sparrow's own door, and a window over the forecourt.</summary>
    private static void BuildUpperRooms(LevelBuilder b)
    {
        const float y = UpperY;
        b.Box(Landing, 43f, 40f, 52.9f, 50f, y, y + 3.2f, Panelled, Indoors);
        b.Doorway(Parapet, Landing, ParapetOut, 1.6f, 2.4f, Frame, Oak with { Locked = true });
        b.Box(Trophies, 24f, 38f, 42.7f, 50f, y, y + 4.2f, Panelled, Indoors);
        b.Doorway(Landing, Trophies, new Vector2(42.85f, 45f), 1.8f, 2.5f, Frame, Oak);
        b.Box(Library, 8f, 40f, 23.7f, 54f, y, y + 4.2f, Panelled, Indoors);
        b.Doorway(Trophies, Library, new Vector2(23.85f, 44f), 1.8f, 2.5f, Frame, Oak);
        b.Box(WestGallery, 2f, 44f, 7.7f, 68f, y, y + 3.4f, Panelled, Indoors);
        b.Doorway(Library, WestGallery, new Vector2(7.85f, 50f), 1.8f, 2.5f, Frame, Oak);
        b.Box(LastPassage, -13.7f, 62f, 1.7f, 65f, y, y + 3f, Plain, Indoors);
        b.Doorway(WestGallery, LastPassage, new Vector2(1.85f, 63.5f), 1.6f, 2.4f, Frame);
        b.Box(Quarters, -26f, 56f, -14f, 69.7f, y, y + 3f, Plain, Indoors);
        b.Doorway(LastPassage, Quarters, QuartersDoor, 1.4f, 2.3f, Frame, Oak with { Locked = true });

        // The window, and enough of the slope under it for the forecourt and the road to be seen from there.
        b.Box(Window, -26.6f, 61f, -26f, 65f, y + 0.9f, y + 2.6f, Frame, room => Outside(room) with { RailHeight = 0.02f, RailTexture = "wall_ashlar" });
        b.Hatch(Quarters, Window, y + 2.5f);
        b.Box("out.slope", -60f, 50f, -26.6f, 70f, ShedY, ShedY + 0.1f, Snowfield, FromAbove);
        b.Box("out.west", -60f, -30f, -38f, 50f, ShedY, ShedY + 0.1f, Snowfield, FromAbove);
        b.Box("out.field", -244f, -30f, -60f, 74f, ShedY, ShedY + 0.1f, Snowfield, FromAbove);
        b.Link(Window, "out.slope", fence: true);
        b.Link("out.slope", Forecourt);
        b.Link("out.slope", "out.field");
        b.Link("out.slope", "out.west");
        b.Link("out.west", "out.field");
        b.Link("out.field", Road);
        b.Change(Forecourt, FromAbove);
        b.Change(Road, FromAbove);
    }

    /// <summary>Snow a long way under a window, at night, and clear enough to follow a lamp across.</summary>
    private static RoomDef FromAbove(RoomDef room) => Outside(room) with { Fog = new FogDef(SnowAir, 26f, 170f), LightCell = 6f, SeenFromAbove = true, RailHeight = 0.02f, RailTexture = "wall_ashlar" };
}
