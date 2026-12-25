using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// WORKSHOP (mission 10, R32): the night after the break-out. Quill's workshop is a brick arch under a
/// railway viaduct in a city, in rain; Ellery's contractors come for him in waves, by the yard's gate
/// and over the wall at the coal stage, and you hold the arch with his half-built gadgets while he packs.
/// </summary>
/// <remarks>
/// <para>
/// X runs east, Z south, Y up. The viaduct runs east and west along the north; the arch goes through it
/// from Z 0 (bricked up) to its mouth at Z 16. Inside: the shop under the vault, the test range down its
/// east side behind a partition, and at the front a loft over the doors, reached by a stair in the pier.
/// South of the mouth is the cobbled yard, walled on every side: the street gate in its south wall, the
/// coal stage (a stair to a gap in the west wall) in its north-west corner, the signal cabin in its
/// south-west corner, and the back gate to the lane in its east wall, where the car comes.
/// </para>
/// <para>
/// This file lays the rooms, doors and gates. What stands in the arch is in <c>Workshop.Furnish.cs</c>,
/// what stands outside in <c>Workshop.Outside.cs</c>, and who is there, the traps and the mission in
/// <c>Workshop.People.cs</c>. Every number is a first guess: nobody has played it.
/// </para>
/// </remarks>
public static partial class Workshop
{
    /// <summary>The bay name that asks for this level, and its id.</summary>
    public const string Bay = "workshop";

    /// <summary>The pad the mission starts at: just inside the arch's doors.</summary>
    public const string StartPad = "bay.workshop";

    /// <summary>The arch inside: its width (X from 0), its length (Z from 0), where the front part under the loft begins, and the height of the vault.</summary>
    public const float ArchWidth = 11f, ArchDepth = 16f, FrontZ = 12f, Vault = 5.2f;

    /// <summary>The ceiling of the front part, the loft's floor over it, and the test range's ceiling.</summary>
    public const float FrontCeiling = 2.8f, LoftY = 3f, RangeCeiling = 3.2f;

    /// <summary>The test range: a strip down the arch's east side.</summary>
    public const float RangeX0 = 11.3f, RangeX1 = 14f;

    /// <summary>The yard inside its walls, how thick those are, and how high.</summary>
    public const float YardX0 = -8f, YardX1 = 20f, YardZ0 = 16.3f, YardZ1 = 38f, YardWall = 0.4f, WallTop = 5.4f;

    /// <summary>The coal stage in the yard's north-west corner, the signal cabin's outside in its south-west.</summary>
    public const float StageX1 = -4f, StageZ1 = 19.3f, CabinX1 = -2.6f, CabinZ0 = 31.5f;

    /// <summary>How high the top of the coal stage is: the ground of the lot beyond the wall.</summary>
    public const float StageTop = 2f;

    /// <summary>Ids of the rooms the tests and the mission name.</summary>
    public const string Shop = "shop", Front = "shop.front", Loft = "loft", Hatch = "loft.hatch", Range = "range", StairFoot = "stair.foot", StairTop = "stair.top",
        YardMain = "yard.1", YardWest = "yard.2", YardSouth = "yard.3", Cabin = "cabin", Street = "street", StreetCorner = "street.corner", Lane = "lane", Lot = "lot";

    /// <summary>The doors, as points in plan on their doorways: the arch's, the range's, the street gate, the back gate, the cabin's.</summary>
    public static readonly Vector2 MainDoor = new(5.5f, 16.15f), RangeDoor = new(12.65f, 16.15f), StreetGate = new(6f, 38.2f), BackGate = new(20.2f, 24f), CabinDoor = new(-7.2f, 31.65f);

    /// <summary>The door between the shop and the test range, and the gap in the wall at the head of the coal stage.</summary>
    public static readonly Vector2 PartitionDoor = new(11.15f, 9f), StageGap = new(-8.2f, 17.8f);

    private const float Wall = 0.3f;
    private const float FaceNorth = 0f, FaceWest = 90f, FaceEast = -90f, FaceSouth = 180f;

    private static readonly RoomLook ArchLook = new("arch_brick", "floor_planks", "arch_vault");
    private static readonly RoomLook FrontLook = new("arch_brick", "floor_planks", "joinery");
    private static readonly RoomLook LoftLook = new("arch_brick", "floor_planks", "arch_vault");
    private static readonly RoomLook RangeLook = new("arch_brick", "concrete_floor", "arch_vault");
    private static readonly RoomLook StairLook = new("arch_brick", "floor_planks", "arch_vault");
    private static readonly RoomLook YardLook = new("yard_wall", "cobbles_wet", "yard_wall");
    private static readonly RoomLook StageLook = new("yard_wall", "coal", "yard_wall");
    private static readonly RoomLook LotLook = new("yard_wall", "gravel", "yard_wall");
    private static readonly RoomLook StreetLook = new("tenement", "cobbles_wet", "tenement");
    private static readonly RoomLook CabinLook = new("timber_wall", "floor_planks", "joinery");
    private static readonly RoomLook Frame = new("door_frame", "floor_planks", "door_frame");
    private static readonly RoomLook Gateway = new("yard_wall", "cobbles_wet", "yard_wall");

    private static readonly Vector3 BenchLamp = new(1.15f, 0.9f, 0.55f);
    private static readonly Vector3 GasLamp = new(1.1f, 0.95f, 0.6f);
    private static readonly Vector3 SodiumLamp = new(1.2f, 0.8f, 0.4f);
    private static readonly Vector3 CabinLamp = new(1f, 0.85f, 0.55f);
    private static readonly Vector3 RangeLamp = new(0.85f, 0.95f, 1f);
    private static readonly Vector3 NightZenith = new(0.035f, 0.04f, 0.06f), CityGlow = new(0.27f, 0.2f, 0.15f);

    // The light the yard has with no lamp on it: the town's glow off the cloud. Enough to see the walls by.
    private static readonly Vector3 YardAmbient = new(0.27f, 0.25f, 0.27f);

    private static readonly DoorDef SlidingDoors = new(DoorKind.Slide, "door_wood", OpenSeconds: 0.8f, HoldSeconds: 0f);
    private static readonly DoorDef PlankDoor = new(DoorKind.Swing, "door_wood", OpenSeconds: 0.5f, HoldSeconds: 0f);
    private static readonly DoorDef InnerDoor = new(DoorKind.Swing, "door_panel", OpenSeconds: 0.5f);
    private static readonly DoorDef IronGate = new(DoorKind.Slide, "gate_iron", OpenSeconds: 0.9f, HoldSeconds: 0f, Window: true);

    // Shut to everyone until Quill has packed (BuildMission: an UnlockDef), then it is the way out.
    // Bars, to see the lane through: an empty lane before, and the car coming up it after (R34; it
    // was boards, with Marsh and the car stood behind them from the start).
    private static readonly DoorDef BackIronGate = new(DoorKind.Slide, "gate_iron", OpenSeconds: 0.9f, HoldSeconds: 0f, Window: true, Locked: true);

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        List<string> own = [];
        BuildArch(b);
        BuildYard(b, own);
        BuildBeyond(b);
        Furnish(b);
        FurnishOutside(b);
        BuildPeople(b);
        BuildMission(b);

        problems = [.. b.Problems, .. own];
        LevelDef built = b.Build();
        return built.Armed(soldiers: Weapons.Arsenal.Krieg.Id) with
        {
            // A city sky at night: black overhead, and the glow of the town on the cloud.
            Sky = new SkyDef(NightZenith, CityGlow, -0.4f, "cobbles_wet", built.Sky.SkyTexture),

            // Rain, and no lightning: the storm's rhythm is never reached.
            Storm = new StormDef { FirstSeconds = NoLightning, Rain = true },
            Siege = Siege,
            Traps = Traps,
            Snatch = Snatch,
            Movers = Movers,

            // The trains: what is seen is a string of carriages that comes round on the viaduct; what is
            // heard is told to the view as each starts over. The two keep the same time.
            Passing = new PassingDef(TrainSpeed, TrainFrom, TrainSpeed * TrainEverySeconds),
            Overhead = new OverheadDef(TrainFirstSeconds, TrainEverySeconds, TrainSeconds),
        };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    /// <summary>Seconds to the first lightning: longer than anybody is here.</summary>
    public const float NoLightning = 1e7f;

    /// <summary>
    /// The trains: how fast one goes over (metres a second), where on the viaduct its carriages come on,
    /// seconds from one to the next, seconds to the first, and how long one takes to pass. First guesses.
    /// </summary>
    public const float TrainSpeed = 22f, TrainFrom = -160f, TrainEverySeconds = 48f, TrainFirstSeconds = 6.5f, TrainSeconds = 7f;

    /// <summary>Under the vault: warm, and dim away from the benches.</summary>
    private static RoomDef Vaulted(RoomDef room) => room with
    {
        Ambient = new Vector3(0.15f, 0.125f, 0.1f), TextureMetres = 2f, Fog = new FogDef(new Vector3(0.05f, 0.04f, 0.035f), 14f, 60f),
    };

    /// <summary>The range: colder, lit from its far end.</summary>
    private static RoomDef Cold(RoomDef room) => room with
    {
        Ambient = new Vector3(0.17f, 0.18f, 0.2f), TextureMetres = 2f, Fog = new FogDef(new Vector3(0.04f, 0.045f, 0.05f), 14f, 60f),
    };

    /// <summary>Out in the rain at night: walls drawn once from the cobbles to their coping.</summary>
    private static RoomDef Open(RoomDef room) => room with
    {
        OpenSky = true, Ambient = YardAmbient, LightCell = 2f, TextureMetres = WallTop, Fog = new FogDef(CityGlow * 0.55f, 14f, 70f),
    };

    /// <summary>
    /// The arch: the shop, the front part under the loft, the loft and its hatch over the yard, the stair
    /// in the west pier, and the test range down the east side.
    /// </summary>
    private static void BuildArch(LevelBuilder b)
    {
        string shop = b.Box(Shop, 0f, 0f, ArchWidth, FrontZ, 0f, Vault, ArchLook, Vaulted);
        string front = b.Box(Front, 0f, FrontZ, ArchWidth, ArchDepth, 0f, FrontCeiling, FrontLook, Vaulted);
        b.Link(shop, front);

        // The loft, boarded off from the shop: it looks out over the yard by the hoist's hatch, a rail
        // across it. The hatch is beside the doors, not over them, and the hoist's jib reaches across.
        string loft = b.Box(Loft, 0f, FrontZ, ArchWidth, ArchDepth, LoftY, Vault, LoftLook, Vaulted);
        string hatch = b.Box(Hatch, HatchX0, ArchDepth, HatchX1, YardZ0, LoftY, HatchHead, Frame, room => Vaulted(room) with { RailHeight = 1f });
        b.Link(loft, hatch);

        // The stair, in the thickness of the west pier: a foot, fifteen steps south, a head beside the loft.
        string foot = b.Box(StairFoot, -StairWidth, StairZ0 - 1.2f, 0f, StairZ0, 0f, Vault, StairLook, Vaulted);
        IReadOnlyList<string> steps = b.Steps("stair", new Vector2(-StairWidth, StairZ0), Vector2.UnitY, Vector2.UnitX, StairWidth, StairRisers, StairTread, 0f, LoftY / StairRisers, Vault, StairLook, Vaulted);
        string top = b.Box(StairTop, -StairWidth, FrontZ, 0f, FrontZ + 1.4f, LoftY, Vault, StairLook, Vaulted);
        b.Link(shop, foot);
        b.Link(foot, steps[0]);
        b.Link(steps[^1], top);
        b.Link(top, loft);

        // The range, behind a brick partition: a door from the shop, and its own door to the yard.
        string range = b.Box(Range, RangeX0, 0f, RangeX1, ArchDepth, 0f, RangeCeiling, RangeLook, Cold);
        b.Doorway(shop, range, PartitionDoor, 1.1f, 2.1f, Frame, InnerDoor);

        b.Lamp("shop.lamp.n", shop, new Vector3(5.5f, Vault - 0.9f, 2.6f), BenchLamp, 9f);
        b.Lamp("shop.lamp.m", shop, new Vector3(5.5f, Vault - 0.9f, 7.2f), BenchLamp, 10f);
        b.Lamp("front.lamp", front, new Vector3(3f, FrontCeiling - 0.15f, 14f), BenchLamp * 0.8f, 6.5f);
        b.Lamp("loft.lamp", loft, new Vector3(3f, Vault - 0.5f, 14f), GasLamp * 0.7f, 7f);
        b.Lamp("stair.lamp", steps[StairRisers / 2], new Vector3(-StairWidth / 2f, Vault - 0.3f, StairZ0 + StairRisers * StairTread / 2f), GasLamp * 0.6f, 6f);
        b.Lamp("range.lamp.s", range, new Vector3(12.65f, RangeCeiling - 0.15f, 13.4f), RangeLamp * 0.8f, 6.5f);
        b.Lamp("range.lamp.n", range, new Vector3(12.65f, RangeCeiling - 0.15f, 2.2f), RangeLamp * 1.1f, 7f);
        b.Lamp("range.lamp.m", range, new Vector3(12.65f, RangeCeiling - 0.15f, 8f), RangeLamp * 0.7f, 6.5f);
    }

    /// <summary>The hoist's hatch in the loft's front wall, in X, and the height of its head.</summary>
    public const float HatchX0 = 7f, HatchX1 = 8.4f, HatchHead = 4.5f;

    private const float StairWidth = 1.3f, StairZ0 = 7.5f, StairTread = 0.3f;
    private const int StairRisers = 15;

    /// <summary>
    /// The yard: one stretch of open ground inside four walls, with the coal stage and the signal cabin
    /// standing in two of its corners. Then the doors into the arch, and the stage's stair.
    /// </summary>
    private static void BuildYard(LevelBuilder b, List<string> problems)
    {
        Yard yard = new(b, "yard", YardX0 - YardWall, YardZ0 - YardWall, YardX1 + YardWall, YardZ1 + YardWall, 0f, WallTop, YardLook, Open)
        {
            EdgeTexture = "yard_wall", FenceTexture = "railing", FenceHeight = 1f,
        };
        yard.Solid("viaduct", YardX0 - YardWall, YardZ0 - YardWall, YardX1 + YardWall, YardZ0, "arch_brick");
        yard.Solid("wall.s", YardX0 - YardWall, YardZ1, YardX1 + YardWall, YardZ1 + YardWall, "yard_wall");
        yard.Solid("wall.w", YardX0 - YardWall, YardZ0, YardX0, YardZ1, "yard_wall");
        yard.Solid("wall.e", YardX1, YardZ0, YardX1 + YardWall, YardZ1, "yard_wall");
        yard.Solid("stage", YardX0, YardZ0, StageX1, StageZ1, "yard_wall");
        yard.Solid("cabin", YardX0, CabinZ0, CabinX1, YardZ1, "cabin_board");
        yard.Build();
        problems.AddRange(yard.Problems);

        // The three pieces of ground are named by where they are: said out loud if that ever changes.
        foreach ((string id, float x, float z) in new[] { (YardMain, 8f, 24f), (YardWest, -6f, 25f), (YardSouth, 8f, 35f) })
        {
            if (yard.At(x, z) != id)
            {
                problems.Add($"Workshop: the yard's ground at ({x}, {z}) is '{yard.At(x, z)}', not '{id}'.");
            }
        }

        b.Doorway(Front, YardMain, MainDoor, MainDoorWidth, 2.5f, Frame, SlidingDoors);
        b.Doorway(Range, YardMain, RangeDoor, 1.1f, 2.1f, Frame, PlankDoor);
        b.Link(Hatch, YardMain, fence: true);

        // The coal stage: eight steps of coal-black brick up to the west, to a gap in the wall.
        IReadOnlyList<string> stage = b.Steps("stage", new Vector2(StageX1, YardZ0), -Vector2.UnitX, Vector2.UnitY, StageZ1 - YardZ0, StageSteps, (StageX1 - YardX0) / StageSteps, 0f, StageTop / StageSteps, WallTop, StageLook, Open);
        b.Link(YardMain, stage[0]);

        // The lot beyond the wall, level with the head of the stage: where those who come that way wait.
        string lot = b.Box(Lot, LotX0, LotZ0, YardX0 - YardWall, LotZ1, StageTop, StageTop + WallTop, LotLook, room => Open(room) with { Ambient = new Vector3(0.1f, 0.1f, 0.12f) });
        b.Doorway(stage[^1], lot, StageGap, 2.8f, 3.3f, Gateway);

        BuildCabin(b);
    }

    /// <summary>How high the signal cabin's upper floor is, the ceilings of its two floors, and how high the sills of its windows are above that floor.</summary>
    public const float CabinFloorY = 2.6f, CabinBaseCeiling = 2.4f, CabinCeiling = 5.2f, CabinSill = 1f;

    /// <summary>Ids of the cabin's lower room and its two windows; and how far the east window runs, in Z, and the north one, in X.</summary>
    public const string CabinBase = "cabin.base", CabinWindowEast = "cabin.window.e", CabinWindowNorth = "cabin.window.n";

    /// <inheritdoc cref="CabinBase"/>
    public const float CabinEastZ0 = 32.8f, CabinEastZ1 = 36.8f, CabinNorthX0 = -6.3f, CabinNorthX1 = -4.3f;

    private const float CabinStairX1 = YardX0 + Wall + 1f, CabinStairZ0 = CabinZ0 + Wall + 0.9f, CabinTread = 0.3f;
    private const int CabinRisers = 10;

    /// <summary>
    /// The signal cabin (R34: it was one room on the ground with no window to see out of). A brick base
    /// with the door in its north side and the locking room inside; a stair up its west wall; and the
    /// operating floor above, with the lever frame under a long window over the south of the yard and
    /// the street gate, and a second window north up the yard to the coal stage and the arch. Both
    /// windows have a sill to get down behind: somewhere to shoot from, across the yard from the loft.
    /// </summary>
    private static void BuildCabin(LevelBuilder b)
    {
        RoomDef Inside(RoomDef room) => room with
        {
            Ambient = new Vector3(0.21f, 0.18f, 0.15f), TextureMetres = 2.6f, Fog = new FogDef(new Vector3(0.05f, 0.04f, 0.035f), 14f, 60f),
        };

        float x0 = YardX0 + Wall, x1 = CabinX1 - Wall, z0 = CabinZ0 + Wall, z1 = YardZ1 - Wall;
        string below = b.Box(CabinBase, CabinStairX1, z0, x1, z1, 0f, CabinBaseCeiling, new RoomLook("arch_brick", "concrete_floor", "joinery"), Inside);
        string above = b.Box(Cabin, CabinStairX1, z0, x1, z1, CabinFloorY, CabinCeiling, CabinLook, Inside);

        // The stair, up the west wall: a foot inside the door, ten steps south, a head beside the frame.
        string foot = b.Box("cabin.stair.foot", x0, z0, CabinStairX1, CabinStairZ0, 0f, CabinCeiling, CabinLook, Inside);
        b.Doorway(YardWest, foot, CabinDoor, 0.9f, 2.1f, Frame, InnerDoor with { Window = true });
        IReadOnlyList<string> steps = b.Steps("cabin.stair", new Vector2(x0, CabinStairZ0), Vector2.UnitY, Vector2.UnitX, CabinStairX1 - x0, CabinRisers, CabinTread, 0f, CabinFloorY / CabinRisers, CabinCeiling, CabinLook, Inside);
        string head = b.Box("cabin.stair.head", x0, CabinStairZ0 + CabinRisers * CabinTread, CabinStairX1, z1, CabinFloorY, CabinCeiling, CabinLook, Inside);
        b.Link(below, foot);
        b.Link(foot, steps[0]);
        b.Link(steps[^1], head);
        b.Link(head, above);

        // The windows: an opening through the wall with a rail, as the loft's hatch is.
        string east = b.Box(CabinWindowEast, x1, CabinEastZ0, CabinX1, CabinEastZ1, CabinFloorY, CabinFloorY + 2f, Frame, room => Inside(room) with { RailHeight = CabinSill });
        string north = b.Box(CabinWindowNorth, CabinNorthX0, CabinZ0, CabinNorthX1, z0, CabinFloorY, CabinFloorY + 2f, Frame, room => Inside(room) with { RailHeight = CabinSill });
        b.Link(above, east);
        b.Link(east, YardSouth, fence: true);
        b.Link(above, north);
        b.Link(north, YardWest, fence: true);

        b.Lamp("cabin.lamp", above, new Vector3(-4.6f, CabinCeiling - 0.15f, 34.8f), CabinLamp, 6.5f);
        b.Lamp("cabin.base.lamp", below, new Vector3(-4.6f, CabinBaseCeiling - 0.15f, 34.8f), CabinLamp * 0.7f, 5f);
    }

    /// <summary>How wide the arch's sliding doors are.</summary>
    public const float MainDoorWidth = 2.6f;

    private const int StageSteps = 8;
    private const float LotX0 = -20f, LotZ0 = YardZ0, LotZ1 = 27f;

    /// <summary>The street beyond the gate, the corner the gate's men wait round, and the lane the car comes up.</summary>
    private static void BuildBeyond(LevelBuilder b)
    {
        string street = b.Box(Street, YardX0 - YardWall, YardZ1 + YardWall, YardX1 + YardWall, StreetZ1, 0f, WallTop, StreetLook, Open);
        string corner = b.Box(StreetCorner, YardX1 + YardWall, 40f, YardX1 + YardWall + 10f, 45f, 0f, WallTop, StreetLook, room => Open(room) with { Ambient = new Vector3(0.1f, 0.1f, 0.12f) });
        b.Link(street, corner);
        b.Doorway(YardSouth, street, StreetGate, StreetGateWidth, 3.2f, Gateway, IronGate);

        // The lane, seen through the back gate's bars: empty until Quill has packed, when the car comes
        // up it from the dark and stops just inside the gate (Movers) and Marsh gets out. Where the car
        // stops is the way out; she stands at the lane's mouth, so what she has to say is said on the
        // way to it. Beyond, the lane goes on into the dark, the way the car came.
        string lane = b.Box(Lane, YardX1 + YardWall, 20f, LaneCarX0, 28f, 0f, WallTop, StreetLook, Open);
        string car = b.Box(LaneCar, LaneCarX0, 20f, LaneX1, 28f, 0f, WallTop, StreetLook, Open);
        string far = b.Box(LaneFar, LaneX1, 20f, LaneFarX1, 28f, 0f, WallTop, StreetLook, room => Open(room) with { Ambient = new Vector3(0.1f, 0.1f, 0.12f) });
        b.Link(lane, car);
        b.Link(car, far);
        b.Doorway(YardMain, lane, BackGate, 3f, 3.2f, Gateway, BackIronGate);

        b.Lamp("street.lamp", street, new Vector3(1f, 4.8f, 41f), SodiumLamp, 14f);
        b.Lamp("street.lamp.e", street, new Vector3(15f, 4.8f, 44f), SodiumLamp, 13f);
        b.Lamp("lane.lamp", lane, new Vector3(23f, 4.6f, 20.2f), SodiumLamp, 13f, breakable: false);
        b.Lamp("lane.far.lamp", far, new Vector3(52f, 4.6f, 20.2f), SodiumLamp, 12f, breakable: false);
    }

    /// <summary>How wide the street gate is, and how far south the street goes.</summary>
    public const float StreetGateWidth = 3.4f, StreetZ1 = 46f;

    /// <summary>The part of the lane the car stops in, just inside the back gate: the way out. And the rest of the lane, the way the car comes.</summary>
    public const string LaneCar = "lane.car", LaneFar = "lane.far";

    /// <summary>Where the car's part of the lane begins and stops, in X, and where the lane ends.</summary>
    public const float LaneCarX0 = 25f, LaneX1 = 33f, LaneFarX1 = 80f;
}
