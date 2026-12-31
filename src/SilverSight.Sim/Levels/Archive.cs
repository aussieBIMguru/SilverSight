using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// ARCHIVE (mission 6, R21): the Registry at night. A dull records office on a street, five floors of
/// it, and under it the stacks: a hall of shelving on three iron tiers with the WARDEN file in a mesh
/// cage in the middle. You walk in at the front with your own pass. The ground and first floors are
/// yours as staff working late; the Chief's floor, the roof, below stairs and the stacks are not.
/// The guards are your colleagues: nobody shoots, and nobody may be hurt (Gavin, 24 Dec 2026:
/// "option A front end, option B back end").
/// </summary>
/// <remarks>
/// X runs east, Z south, Y up. The street is north of the house. The house is 30 m by 18 m: three
/// rooms across the front of each floor, a corridor behind them, and the stairs along the back. The
/// stacks lie under the whole of it. The book lift's shaft climbs the outside of the east wall as a
/// run of cells, one to a floor, each a ladder above the last. What is in the rooms is in
/// <c>Archive.Furnish.cs</c> and <c>Archive.Dressing.cs</c>; the stacks in <c>Archive.Stacks.cs</c>;
/// who is there and what you are there to do in <c>Archive.People.cs</c>. Every number is a first
/// guess: nobody has played it.
/// </remarks>
public static partial class Archive
{
    /// <summary>The bay name that asks for this level, and its id.</summary>
    public const string Bay = "archive";

    /// <summary>The pad the mission starts at: on the pavement, facing the front door.</summary>
    public const string StartPad = "bay.archive";

    /// <summary>The pad you are walked back to when a colleague catches you: in front of the night desk.</summary>
    public const string DeskPad = "archive.desk";

    /// <summary>Floor heights: the first and second floors, the roof, below stairs, and the stacks' three tiers from the top down.</summary>
    public const float FirstY = 3.6f, SecondY = 7.2f, RoofY = 10.8f, BelowY = -3.4f, TopTierY = -6.6f, MiddleTierY = -9.5f, StacksY = -12.4f;

    /// <summary>Ids of rooms the tests and the mission name.</summary>
    public const string Street = "street", Counter = "g.counter", Hall = "g.hall", Post = "g.post", GroundCorridor = "g.corridor",
        Typing = "f1.typing", MarshRoom = "f1.marsh", HaskRoom = "f1.hask", FirstCorridor = "f1.corridor",
        Reading = "f2.reading", Index = "f2.index", Chief = "f2.chief", SecondCorridor = "f2.corridor",
        Boiler = "b.boiler", DeadFiles = "b.deadfiles", Duty = "b.duty", BelowCorridor = "b.corridor", Lobby = "b.lobby",
        Roof = "roof", Cage = "s.cage", CellarHead = "g.cellarhead", Watch = "b.watch";

    /// <summary>Ids of the things the mission is about.</summary>
    public const string ShelfMark = "archive.shelfmark", Cabinet = "cage.cabinet", WardenFile = "archive.warden_file",
        DutyLog = "archive.duty_log", DutyLogSpot = "marsh.terminal.copier", GridSwitch = "duty.switch", FuseBoard = "boiler.fuses", CageReader = "cage.reader",
        Marsh = "marsh", TheChief = "chief", Recorder = "watch.recorder", DropStun = "roof.drop.nightcap", DropJammer = "roof.drop.blinker";

    /// <summary>The hidden evidence (STORY, mission 6): a carbon with Ellery's initials, on the middle desk of the typing pool.</summary>
    public const string CarbonSheet = "archive.carbon_sheet";

    /// <summary>How many upright beams make one of the grid's two curtains, and how far apart they stand, in metres.</summary>
    public const int CurtainBeams = 5;

    /// <inheritdoc cref="CurtainBeams"/>
    public const float CurtainSpacing = 0.5f;

    /// <summary>
    /// The beams of the grid in the cage: two curtains of upright beams across the way in, each sliding
    /// from one side of the cage to the other and back, out of step with one another (Gavin, 24 Dec
    /// 2026: "a couple of grids moving back/forth and not on the ground/horizontally. Time movement past
    /// them, clear room at safe beyond").
    /// </summary>
    public static readonly string[] Grid =
    [
        .. Enumerable.Range(0, CurtainBeams).Select(i => $"grid.a.{i}"), .. Enumerable.Range(0, CurtainBeams).Select(i => $"grid.b.{i}"),
    ];

    /// <summary>The cameras: on the stair's foot in the stacks, in the lobby above it, and on the corridor below stairs.</summary>
    public const string CageCamera = "cam.cage", LobbyCamera = "cam.lobby", BelowCamera = "cam.below";

    /// <summary>Seconds the grid stays out after its switch or the fuse board is worked. A first guess.</summary>
    public const float GridOutSeconds = 60f;

    // What SIEGE, which is this house after an attack, builds with too (R41) is internal; the rest is this level's own.
    internal const float Wall = 0.3f, Storey = 3.3f, StacksCeiling = -3.7f, BelowCeiling = -0.3f;
    internal const float FaceNorth = 0f, FaceWest = 90f, FaceEast = -90f, FaceSouth = 180f;
    internal const int North = LevelBuilder.North, East = LevelBuilder.East, South = LevelBuilder.South, West = LevelBuilder.West;

    private static readonly RoomLook Public = new("stucco", "floor_tiles", "ceiling_plaster");
    private static readonly RoomLook Office = new("wallpaper", "parquet", "ceiling_plaster");
    private static readonly RoomLook Panelled = new("carriage_panel", "carpet_red", "ceiling_plaster");
    internal static readonly RoomLook Passage = new("stucco", "floor_planks", "ceiling_plaster");
    internal static readonly RoomLook Cellar = new("concrete_wall", "concrete_floor", "concrete_wall");
    private static readonly RoomLook Iron = new("concrete_wall", "grating", "metal_panel");
    internal static readonly RoomLook Shaft = new("metal_panel", "deck_plate", "metal_panel");
    private static readonly RoomLook Town = new("tenement", "cobbles", "tenement");
    internal static readonly RoomLook Leads = new("wall_stone", "roof_felt", "wall_stone");
    internal static readonly RoomLook Frame = new("door_frame", "floor_planks", "door_frame");

    internal static readonly Vector3 DeskLamp = new(0.95f, 0.8f, 0.5f);
    internal static readonly Vector3 GreenLamp = new(0.55f, 0.85f, 0.55f);
    internal static readonly Vector3 NightLamp = new(0.45f, 0.42f, 0.38f);
    internal static readonly Vector3 CoolLamp = new(0.7f, 0.76f, 0.82f);
    internal static readonly Vector3 StreetLamp = new(1.05f, 0.8f, 0.45f);
    internal static readonly Vector3 RedLamp = new(0.9f, 0.12f, 0.1f);

    internal static readonly DoorDef Wooden = new(DoorKind.Swing, "door_panel", OpenSeconds: 0.6f);
    internal static readonly DoorDef Steel = new(DoorKind.Swing, "door_metal", OpenSeconds: 0.6f);
    private static readonly DoorDef Hatch = new(DoorKind.Swing, "vent_grille", OpenSeconds: 0.6f) { OneWay = true };
    private static readonly DoorDef CageDoor = new(DoorKind.Slide, "fence_wire", OpenSeconds: 0.8f) { Locked = true, HoldSeconds = 0f };
    private static readonly DoorDef FromInside = new(DoorKind.Swing, "door_metal", OpenSeconds: 0.6f) { OneWay = true };
    private static readonly FogDef Indoors = new(new Vector3(0.03f, 0.03f, 0.035f), 14f, 70f);

    /// <summary>What is being built, and the lists the mission is written from.</summary>
    private sealed class Plan(LevelBuilder builder)
    {
        /// <summary>The builder.</summary>
        public LevelBuilder Builder { get; } = builder;

        /// <summary>Every room nobody working late has any business in.</summary>
        public List<string> OffLimits { get; } = [];

        /// <summary>The cells of the book lift's shaft, from the stacks up to the roof.</summary>
        public List<string> Cells { get; } = [];
    }

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        Plan plan = new(b);
        BuildGround(plan);
        BuildFirst(plan);
        BuildSecond(plan);
        BuildBelow(plan);
        BuildStairs(plan);
        BuildStacks(plan);
        BuildOutside(plan);
        BuildShaft(plan);
        Furnish(plan);
        FurnishStacks(plan);
        Dress(plan);
        BuildPeople(plan);
        BuildMission(plan);

        problems = b.Problems;
        NightTuning night = NightTuning.Default;
        LevelDef built = b.Build();
        return built.Armed(soldiers: Weapons.Arsenal.Krieg.Id) with
        {
            Sky = new SkyDef(night.Zenith, night.Horizon, -0.4f, "cobbles", built.Sky.SkyTexture),

            // The lift's ladders are long, and a slip on one is a fall the height of the stacks.
            NoFallDamage = true,
        };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    /// <summary>An office after hours: the ceiling lights off, what light there is from lamps left on.</summary>
    internal static RoomDef Dark(RoomDef room) => room with { Ambient = new Vector3(0.115f, 0.115f, 0.13f), TextureMetres = Storey, Fog = Indoors };

    /// <summary>A room with someone still in it, or meant to be seen into: lit.</summary>
    private static RoomDef Lit(RoomDef room) => room with { Ambient = new Vector3(0.14f, 0.13f, 0.115f), TextureMetres = Storey, Fog = Indoors };

    /// <summary>Under the house: bare, and the hum of the boiler.</summary>
    private static RoomDef Under(RoomDef room) => room with { Ambient = new Vector3(0.105f, 0.105f, 0.11f), Fog = Indoors, Hum = 0.25f };

    /// <summary>A room under the night sky.</summary>
    internal static RoomDef Open(RoomDef room) => room with
    {
        OpenSky = true, Ambient = NightTuning.Default.OutdoorAmbient * 2.2f, LightCell = 2f, TextureMetres = 3f,
        Fog = new FogDef(NightTuning.Default.Horizon, 14f, 90f),
    };

    /// <summary>
    /// One floor of the house: three rooms across the front, a corridor behind them. Returns the ids,
    /// west to east, then the corridor.
    /// </summary>
    private static (string West, string Middle, string East, string Corridor) Floor(
        LevelBuilder b, float y, string west, string middle, string east, string corridor, RoomLook[] looks, Func<RoomDef, RoomDef>[] lights)
    {
        float top = y + Storey;
        return (
            b.Box(west, 0f, 0f, 9.7f, 11f, y, top, looks[0], lights[0]),
            b.Box(middle, 10f, 0f, 19.7f, 11f, y, top, looks[1], lights[1]),
            b.Box(east, 20f, 0f, 30f, 11f, y, top, looks[2], lights[2]),
            b.Box(corridor, 0f, 11.3f, 30f, 13.7f, y, top, looks[3], lights[3]));
    }

    /// <summary>
    /// The ground floor: the public counter you come in by, the hall with the night desk, the post
    /// room, and the corridor behind them.
    /// </summary>
    private static void BuildGround(Plan plan)
    {
        LevelBuilder b = plan.Builder;
        (string counter, string hall, string post, string corridor) = Floor(
            b, 0f, Counter, Hall, Post, GroundCorridor, [Public, Public with { Floor = "floor_marble" }, Passage, Passage], [Dark, Lit, Dark, Dark]);

        b.Doorway(counter, hall, new Vector2(9.85f, 5.5f), 1.8f, 2.4f, Frame);
        b.Doorway(hall, post, new Vector2(19.85f, 5.5f), 1.1f, 2.2f, Frame, Wooden);
        b.Doorway(counter, corridor, new Vector2(5f, 11.15f), 1.2f, 2.2f, Frame, Wooden);
        b.Doorway(hall, corridor, new Vector2(15f, 11.15f), 2.4f, 2.5f, Frame);
        b.Doorway(post, corridor, new Vector2(25f, 11.15f), 1.1f, 2.2f, Frame, Wooden);

        b.Lamp("hall.lamp", hall, new Vector3(15f, Storey - 0.2f, 5.5f), DeskLamp, 9f);
        b.BareLamp("hall.desk.lamp", hall, new Vector3(13.2f, 1.25f, 3.1f), GreenLamp, 4.5f);
        b.Lamp("counter.lamp", counter, new Vector3(5f, Storey - 0.2f, 2.2f), NightLamp, 7f);
        b.Lamp("post.lamp", post, new Vector3(25f, Storey - 0.2f, 6f), NightLamp, 7f);
        b.Lamp("g.corridor.lamp.w", corridor, new Vector3(6f, Storey - 0.2f, 12.5f), NightLamp, 6f);
        b.Lamp("g.corridor.lamp.e", corridor, new Vector3(24f, Storey - 0.2f, 12.5f), NightLamp, 6f);
    }

    /// <summary>The first floor: the typing pool, Marsh's room with her lamp on, and Hask's office.</summary>
    private static void BuildFirst(Plan plan)
    {
        LevelBuilder b = plan.Builder;
        (string typing, string marsh, string hask, string corridor) = Floor(
            b, FirstY, Typing, MarshRoom, HaskRoom, FirstCorridor, [Office, Office, Panelled with { Floor = "parquet" }, Passage], [Dark, Lit, Dark, Dark]);

        b.Doorway(typing, marsh, new Vector2(9.85f, 5.5f), 1.4f, 2.3f, Frame);
        b.Doorway(marsh, hask, new Vector2(19.85f, 5.5f), 1.1f, 2.2f, Frame, Wooden);
        b.Doorway(typing, corridor, new Vector2(5f, 11.15f), 1.2f, 2.2f, Frame, Wooden);
        b.Doorway(marsh, corridor, new Vector2(15f, 11.15f), 1.2f, 2.2f, Frame, Wooden);
        b.Doorway(hask, corridor, new Vector2(25f, 11.15f), 1.1f, 2.2f, Frame, Wooden);

        b.Lamp("typing.lamp", typing, new Vector3(5f, FirstY + Storey - 0.2f, 5.5f), NightLamp, 8f);
        b.BareLamp("marsh.desk.lamp", marsh, new Vector3(14.1f, FirstY + 1.25f, 4.2f), DeskLamp, 7f);
        b.BareLamp("hask.desk.lamp", hask, new Vector3(25.6f, FirstY + 1.25f, 3.3f), GreenLamp, 4f);
        b.Lamp("f1.corridor.lamp.w", corridor, new Vector3(6f, FirstY + Storey - 0.2f, 12.5f), NightLamp, 6f);
        b.Lamp("f1.corridor.lamp.e", corridor, new Vector3(24f, FirstY + Storey - 0.2f, 12.5f), NightLamp, 6f);
    }

    /// <summary>
    /// The second floor, which is the Chief's: the reading room, the card index, and her office, kept
    /// locked. Nobody working late has any business up here.
    /// </summary>
    private static void BuildSecond(Plan plan)
    {
        LevelBuilder b = plan.Builder;
        (string reading, string index, string chief, string corridor) = Floor(
            b, SecondY, Reading, Index, Chief, SecondCorridor, [Panelled with { Floor = "parquet" }, Office with { Floor = "floor_planks" }, Panelled, Passage], [Dark, Dark, Lit, Dark]);
        plan.OffLimits.AddRange([reading, index, chief, corridor]);

        plan.OffLimits.AddRange(b.Doorway(reading, index, new Vector2(9.85f, 5.5f), 1.8f, 2.4f, Frame));
        plan.OffLimits.AddRange(b.Doorway(reading, corridor, new Vector2(5f, 11.15f), 1.2f, 2.2f, Frame, Wooden));
        plan.OffLimits.AddRange(b.Doorway(index, corridor, new Vector2(15f, 11.15f), 1.2f, 2.2f, Frame, Wooden));

        // Her door is shut and not locked: she is in, working late (Gavin, 24 Dec 2026: "Walk in and
        // speak to her"). The floor is still not yours, and the guard outside does not know she expects you.
        plan.OffLimits.AddRange(b.Doorway(corridor, chief, new Vector2(25f, 11.15f), 1.1f, 2.2f, Frame, Wooden));

        b.BareLamp("reading.lamp.1", reading, new Vector3(3.4f, SecondY + 1.2f, 3.6f), GreenLamp, 4.5f);
        b.BareLamp("reading.lamp.2", reading, new Vector3(3.4f, SecondY + 1.2f, 7.4f), GreenLamp, 4.5f);
        b.Lamp("index.lamp", index, new Vector3(15f, SecondY + Storey - 0.2f, 5.5f), NightLamp, 7f);
        b.BareLamp("chief.desk.lamp", chief, new Vector3(25.4f, SecondY + 1.25f, 3.4f), DeskLamp, 6f);
        b.Lamp("f2.corridor.lamp", corridor, new Vector3(15f, SecondY + Storey - 0.2f, 12.5f), NightLamp, 6f);
    }

    /// <summary>
    /// Below stairs: the boiler and stores with the fuse board, the dead files, the guards' duty room
    /// with the grid's switch, a corridor, and a lobby at the head of the stair down to the stacks.
    /// </summary>
    private static void BuildBelow(Plan plan)
    {
        LevelBuilder b = plan.Builder;
        string boiler = b.Box(Boiler, 0f, 0f, 9.7f, 11f, BelowY, BelowCeiling, Cellar, Under);
        string dead = b.Box(DeadFiles, 10f, 0f, 19.7f, 11f, BelowY, BelowCeiling, Cellar, Under);
        string duty = b.Box(Duty, 20f, 0f, 30f, 11f, BelowY, BelowCeiling, Cellar with { Floor = "floor_tiles" }, room => Under(room) with { Ambient = new Vector3(0.12f, 0.115f, 0.1f) });
        string corridor = b.Box(BelowCorridor, 0f, 11.3f, 30f, 13.7f, BelowY, BelowCeiling, Cellar, Under);
        string pass = b.Box("b.pass", 10f, 14f, 13f, 18f, BelowY, BelowCeiling, Cellar, Under);
        string lobby = b.Box(Lobby, 10f, 18.3f, 20.8f, 20.3f, BelowY, BelowCeiling, Cellar, Under);
        string watch = b.Box(Watch, 0.3f, 14f, 9.7f, 18f, BelowY, BelowCeiling, Cellar with { Floor = "floor_tiles" }, room => Under(room) with { Ambient = new Vector3(0.08f, 0.1f, 0.095f) });
        plan.OffLimits.AddRange([boiler, dead, duty, corridor, pass, lobby, watch]);
        plan.OffLimits.AddRange(b.Doorway(corridor, watch, new Vector2(7.6f, 13.85f), 1f, 2.1f, Frame, Steel));

        plan.OffLimits.AddRange(b.Doorway(boiler, corridor, new Vector2(5f, 11.15f), 1.1f, 2.1f, Frame, Steel));
        plan.OffLimits.AddRange(b.Doorway(dead, corridor, new Vector2(15f, 11.15f), 1.6f, 2.2f, Frame));
        plan.OffLimits.AddRange(b.Doorway(duty, corridor, new Vector2(25f, 11.15f), 1.1f, 2.1f, Frame, Steel));
        plan.OffLimits.AddRange(b.Doorway(corridor, pass, new Vector2(11.5f, 13.85f), 1.2f, 2.2f, Frame));
        plan.OffLimits.AddRange(b.Doorway(pass, lobby, new Vector2(11.5f, 18.15f), 1.2f, 2.2f, Frame, Steel));

        // The stair down to the stacks: sixteen risers east out of the lobby, to a landing at the top tier.
        IReadOnlyList<string> down = b.Steps(
            "b.stackstair", new Vector2(20.8f, 18.3f), Vector2.UnitX, Vector2.UnitY, width: 2f, count: 16, tread: 0.3f, baseY: BelowY, rise: -0.2f, ceilingY: BelowCeiling, Cellar, Under);
        string foot = b.Box("s.foot", 25.6f, 18.3f, 28f, 20.3f, TopTierY, StacksCeiling, Cellar, Under);
        b.Link(lobby, down[0]);
        b.Link(down[^1], foot);
        plan.OffLimits.AddRange([.. down, foot]);

        b.Lamp("boiler.lamp", boiler, new Vector3(5f, BelowCeiling - 0.15f, 7f), NightLamp, 7f);
        b.Lamp("dead.lamp", dead, new Vector3(15f, BelowCeiling - 0.15f, 8f), NightLamp, 6f);
        b.Lamp("duty.lamp", duty, new Vector3(25f, BelowCeiling - 0.15f, 5.5f), DeskLamp, 9f);
        b.Lamp("b.corridor.lamp.w", corridor, new Vector3(7f, BelowCeiling - 0.15f, 12.5f), NightLamp, 6f);
        b.Lamp("b.corridor.lamp.e", corridor, new Vector3(23f, BelowCeiling - 0.15f, 12.5f), NightLamp, 6f);
        b.Lamp("lobby.lamp", lobby, new Vector3(13f, BelowCeiling - 0.15f, 19.3f), CoolLamp, 6f);
        b.Lamp("stackstair.lamp", foot, new Vector3(26.8f, StacksCeiling - 0.15f, 19.3f), CoolLamp, 5f);
    }

    /// <summary>
    /// The stairs along the back of the house. The main stair, west, climbs from the ground floor to the
    /// second. The cellar stair goes down from a door off the ground corridor. The back stair, east,
    /// runs from below stairs to the second floor, and its doors have no handles on the corridor side:
    /// it is the way back up, not the way down.
    /// </summary>
    private static void BuildStairs(Plan plan)
    {
        LevelBuilder b = plan.Builder;
        Vector2 east = Vector2.UnitX, west = -Vector2.UnitX, across = Vector2.UnitY;

        // The main stair.
        string foot = b.Box("g.stairfoot", 0f, 14f, 2f, 15.8f, 0f, Storey, Passage, Dark);
        IReadOnlyList<string> first = b.Steps("main.1", new Vector2(2f, 14f), east, across, width: 1.8f, count: 18, tread: 0.3f, baseY: 0f, rise: 0.2f, ceilingY: FirstY + Storey, Passage, Dark);
        string landing = b.Box("f1.landing", 7.4f, 14f, 9.7f, 18f, FirstY, FirstY + Storey, Passage, Dark);
        IReadOnlyList<string> second = b.Steps("main.2", new Vector2(7.4f, 16.2f), west, across, width: 1.8f, count: 18, tread: 0.3f, baseY: FirstY, rise: 0.2f, ceilingY: SecondY + Storey, Passage, Dark);
        string top = b.Box("f2.landing", 0f, 14f, 2f, 18f, SecondY, SecondY + Storey, Passage, Dark);
        b.Link(foot, first[0]);
        b.Link(first[^1], landing);
        b.Link(landing, second[0]);
        b.Link(second[^1], top);
        b.Doorway(GroundCorridor, foot, new Vector2(1f, 13.85f), 1.4f, 2.4f, Frame);
        b.Doorway(FirstCorridor, landing, new Vector2(8.55f, 13.85f), 1.4f, 2.4f, Frame);
        plan.OffLimits.AddRange(b.Doorway(SecondCorridor, top, new Vector2(1f, 13.85f), 1.4f, 2.4f, Frame));
        plan.OffLimits.AddRange([.. second, top]);
        b.Lamp("main.lamp.1", first[9], new Vector3(4.85f, FirstY + 2.4f, 14.15f), NightLamp, 6f);
        b.Lamp("main.lamp.2", second[9], new Vector3(4.55f, SecondY + 2.4f, 17.85f), NightLamp, 6f);

        // The cellar stair: seventeen risers east, down from a door marked for staff.
        string head = b.Box(CellarHead, 10f, 14f, 13.3f, 18f, 0f, Storey, Passage, Dark);
        IReadOnlyList<string> cellar = b.Steps("cellar", new Vector2(13.3f, 16.2f), east, across, width: 1.8f, count: 17, tread: 0.3f, baseY: 0f, rise: -0.2f, ceilingY: Storey, Cellar, Under);
        string cellarFoot = b.Box("b.cellarfoot", 18.4f, 14f, 19.7f, 18f, BelowY, BelowCeiling, Cellar, Under);
        b.Link(head, cellar[0]);
        b.Link(cellar[^1], cellarFoot);
        plan.OffLimits.AddRange(b.Doorway(GroundCorridor, head, new Vector2(11.6f, 13.85f), 1.1f, 2.2f, Frame, Steel));
        plan.OffLimits.AddRange(b.Doorway(BelowCorridor, cellarFoot, new Vector2(19.05f, 13.85f), 1f, 2.1f, Frame));
        plan.OffLimits.AddRange([head, .. cellar, cellarFoot]);
        b.Lamp("cellar.lamp", cellar[8], new Vector3(15.9f, 1.9f, 17.85f), NightLamp, 6f);

        // The back stair: three flights, below stairs to the second floor.
        string backFoot = b.Box("bs.foot", 20f, 14f, 22f, 15.8f, BelowY, BelowCeiling, Cellar, Under);
        IReadOnlyList<string> up0 = b.Steps("back.0", new Vector2(22f, 14f), east, across, width: 1.8f, count: 17, tread: 0.3f, baseY: BelowY, rise: 0.2f, ceilingY: Storey, Cellar, Under);
        string backGround = b.Box("bs.g", 27.1f, 14f, 30f, 18f, 0f, Storey, Cellar, Under);
        IReadOnlyList<string> up1 = b.Steps("back.1", new Vector2(27.1f, 16.2f), west, across, width: 1.8f, count: 18, tread: 0.3f, baseY: 0f, rise: 0.2f, ceilingY: FirstY + Storey, Cellar, Under);
        string backFirst = b.Box("bs.1", 20f, 14f, 21.7f, 18f, FirstY, FirstY + Storey, Cellar, Under);
        IReadOnlyList<string> up2 = b.Steps("back.2", new Vector2(21.7f, 14f), east, across, width: 1.8f, count: 18, tread: 0.3f, baseY: FirstY, rise: 0.2f, ceilingY: SecondY + Storey, Cellar, Under);
        string backSecond = b.Box("bs.2", 27.1f, 14f, 30f, 18f, SecondY, SecondY + Storey, Cellar, Under);
        b.Link(backFoot, up0[0]);
        b.Link(up0[^1], backGround);
        b.Link(backGround, up1[0]);
        b.Link(up1[^1], backFirst);
        b.Link(backFirst, up2[0]);
        b.Link(up2[^1], backSecond);
        plan.OffLimits.AddRange(b.Doorway(BelowCorridor, backFoot, new Vector2(21f, 13.85f), 1f, 2.1f, Frame));
        plan.OffLimits.AddRange(b.Doorway(backGround, GroundCorridor, new Vector2(28.5f, 13.85f), 1f, 2.1f, Frame, FromInside));
        plan.OffLimits.AddRange(b.Doorway(backFirst, FirstCorridor, new Vector2(20.85f, 13.85f), 1f, 2.1f, Frame, FromInside));
        plan.OffLimits.AddRange(b.Doorway(backSecond, SecondCorridor, new Vector2(28.5f, 13.85f), 1f, 2.1f, Frame, FromInside));
        plan.OffLimits.AddRange([backFoot, .. up0, backGround, .. up1, backFirst, .. up2, backSecond]);
        b.Lamp("back.lamp.0", up0[8], new Vector3(24.55f, 1.6f, 14.15f), CoolLamp, 6f);
        b.Lamp("back.lamp.1", up1[8], new Vector3(24.55f, FirstY + 1.6f, 17.85f), CoolLamp, 6f);
        b.Lamp("back.lamp.2", up2[8], new Vector3(24.25f, SecondY + 1.6f, 14.15f), CoolLamp, 6f);
    }

    /// <summary>
    /// The book lift's shaft, up the outside of the east wall: six cells, one to a floor from the
    /// stacks to the roof, each with a ladder on its south side up to the next. A hatch from each into
    /// the house, crawl size. The post room's is the way in; the others open only from the shaft.
    /// </summary>
    private static void BuildShaft(Plan plan)
    {
        LevelBuilder b = plan.Builder;
        (float Y, string House, DoorDef? Door)[] floors =
        [
            (TopTierY, TopEast, null), (BelowY, Duty, Hatch), (0f, Post, null), (FirstY, HaskRoom, Hatch), (SecondY, Chief, Hatch), (RoofY, Roof, Steel),
        ];
        const float x0 = 30.3f, x1 = 31.5f, z0 = 1.4f, cell = 1.2f, reach = 1.9f;
        for (int i = 0; i < floors.Length; i++)
        {
            float north = z0 + cell * i;
            float top = i + 1 < floors.Length ? floors[i + 1].Y + reach : floors[i].Y + 2.4f;
            string id = b.Box($"lift.{i}", x0, north, x1, north + cell, floors[i].Y, top, Shaft, room => room with { Ambient = new Vector3(0.07f, 0.07f, 0.08f), Fog = Indoors });
            plan.Cells.Add(id);
            plan.OffLimits.Add(id);
            if (i > 0)
            {
                b.Link(plan.Cells[i - 1], id);
                b.Ladder($"lift.ladder.{i}", plan.Cells[i - 1], new Vector2(x0 + 0.2f, north), new Vector2(x1 - 0.2f, north), floors[i - 1].Y, floors[i].Y, "ladder");
            }

            // Each is a ventilator a book trolley's worth across, faced with a louvred grille that
            // swings; the two that are the ways in stand open, with their grilles off beside them.
            bool roof = i == floors.Length - 1;
            plan.OffLimits.AddRange(b.Doorway(id, floors[i].House, new Vector2(30.15f, north + cell / 2f), roof ? 0.9f : 0.8f, roof ? 2f : 1.15f, Shaft, floors[i].Door));
            if (floors[i].Door is null)
            {
                float fy = floors[i].Y;
                b.Scenery($"lift.grille.{i}", floors[i].House, new Vector3(29.9f, fy, north + cell + 0.15f), new Vector3(29.96f, fy + 1.15f, north + cell + 0.95f), "vent_grille", 1.15f);
            }
            b.BareLamp($"lift.lamp.{i}", id, new Vector3(31.35f, floors[i].Y + 1.6f, north + cell / 2f), RedLamp * 0.6f, 3.5f);
        }
    }

    /// <summary>The street in front, where it starts and ends, and the roof.</summary>
    private static void BuildOutside(Plan plan)
    {
        LevelBuilder b = plan.Builder;
        string street = b.Box(Street, -4f, -7f, 34f, -Wall, 0f, RoofY + 1.2f, Town, Open);
        b.Doorway(street, Counter, new Vector2(5f, -Wall / 2f), 1.6f, 2.5f, Frame, Wooden);
        b.Lamp("street.lamp.door", street, new Vector3(5f, 3f, -0.75f), StreetLamp, 9f);
        b.Lamp("street.lamp.e", street, new Vector3(24f, 4.2f, -6.85f), StreetLamp, 11f);

        string roof = b.Box(Roof, 0f, 0f, 30f, 18f, RoofY, RoofY + 1.1f, Leads, room => Open(room) with { RailEdges = [North, South, West] });
        plan.OffLimits.Add(roof);

        // Round the shaft's two top cells: the last ladder's stands beside the one with the door. SIEGE's roof has it from here.
        RoofHeads.OverShaft(b, roof, (30f, 5.9f, 31.8f, 8.9f), (7.55f, 8.45f), RoofY + 2f, RoofY - 1.5f, RoofY, RoofY + 2.6f, "wall_stone");
        b.Lamp("roof.lamp.hatch", roof, new Vector3(29.75f, RoofY + 2.3f, 8f), CoolLamp, 7f);
    }
}
