using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// SURFACE, Act Two's fifteenth mission (Gavin's own; R56): the Arctic, in polar twilight. Down a rope into a running fight; three
/// outposts round an open snowfield, broken into in any order, with a relay to hack at the end of each; more men and a helicopter every
/// time you come back out; and on the horizon a great bunker, whose doors open when all of it is done.
/// </summary>
/// <remarks>
/// X runs east, Z south, Y up. The bunker is north, one outpost each to the west, the east and the south, and a frozen lake in the middle
/// with an old survey hut on it. Four lanes behind the ice at the corners are where men and machines come from. This file lays the ground
/// and the buildings; <c>Surface.Outside.cs</c> is what is seen from it, <c>Surface.Furnish.cs</c> what stands on it, <c>Surface.Air.cs</c>
/// the helicopters and snowmobiles, <c>Surface.People.cs</c> who is there, and <c>Surface.Mission.cs</c> what there is to do.
/// </remarks>
public static partial class Surface
{
    /// <summary>The bay name, and the pad the mission starts at.</summary>
    public const string Bay = "surface", StartPad = "bay.surface";

    /// <summary>The size of the land, which starts at nought each way, and the bunker's face north of it.</summary>
    public const float LandX = 150f, LandZ = 120f, BunkerFace = -44f;

    /// <summary>How high the ice stands round it, and how far below it all the plain is.</summary>
    public const float WallTop = 4.6f, PlainY = -9f;

    /// <summary>How high the long swells before the west outpost and the east one are.</summary>
    private const float WestSwell = 1.3f, EastSwell = 1.5f;

    /// <summary>How wide the four lanes at the corners are, and how far in from the west and the east the outposts stand.</summary>
    public const float LaneWide = 8f, OutpostDeep = 30f;

    /// <summary>The frozen lake, as west, north, east and south, and the middle of it.</summary>
    public const float LakeWest = 56f, LakeNorth = 40f, LakeEast = 94f, LakeSouth = 70f;

    /// <inheritdoc cref="LakeWest"/>
    public static Vector3 LakeMiddle => new(75f, 0f, 55f);

    /// <summary>Ids of the rooms of the west outpost, which is a barracks.</summary>
    public const string OneCorridor = "one.corridor", OneBunks = "one.bunks", OneMess = "one.mess", OneStores = "one.stores", OnePlant = "one.plant", OneRelay = "one.relay";

    /// <summary>Those of the east outpost, which watches the runway.</summary>
    public const string TwoCorridor = "two.corridor", TwoQuarters = "two.quarters", TwoLockers = "two.lockers", TwoControl = "two.control", TwoGallery = "two.gallery", TwoRelay = "two.relay";

    /// <summary>Those of the south outpost, which goes down into the ice.</summary>
    public const string ThreeHall = "three.hall", ThreeCross = "three.cross", ThreeWorkshop = "three.workshop", ThreeRadio = "three.radio", ThreeGenerator = "three.generator", ThreeStair = "three.stair", ThreeRelay = "three.relay";

    /// <summary>Just inside the bunker's great doors; and further down, where the mission ends.</summary>
    public const string Mouth = "bunker.mouth", Tunnel = "bunker.tunnel";

    /// <summary>How far north the first gives way to the second: a dozen strides in, so that the end is not on the doorstep.</summary>
    public const float TunnelFrom = -58f;

    /// <summary>How far down the ice chamber under the south outpost is.</summary>
    public const float ChamberY = -2.8f;

    /// <summary>A point in plan on the bunker's doors, and on each outpost's.</summary>
    public static readonly Vector2 GreatDoors = new(75f, -44.15f), DoorOne = new(29.85f, 55f), DoorTwo = new(120.15f, 55f), DoorThree = new(75f, 98.15f);

    /// <summary>The three outposts' rooms, west, east and south.</summary>
    public static IReadOnlyList<string[]> Outposts { get; } =
    [
        [OneCorridor, OneBunks, OneMess, OneStores, OnePlant, OneRelay],
        [TwoCorridor, TwoQuarters, TwoLockers, TwoControl, TwoGallery, TwoRelay],
        [ThreeHall, ThreeCross, ThreeWorkshop, ThreeRadio, ThreeGenerator, ThreeRelay],
    ];

    /// <summary>The light of a sun that never quite comes up: blue from the sky, on snow. A first guess.</summary>
    public static readonly Vector3 Twilight = new(0.33f, 0.38f, 0.5f);

    private static readonly Vector3 Zenith = new(0.05f, 0.08f, 0.2f), Horizon = new(0.5f, 0.36f, 0.34f), Haze = new(0.3f, 0.3f, 0.4f), WorkLight = new(1.55f, 1.28f, 0.88f), ColdLight = new(0.85f, 1.04f, 1.22f), RedLight = new(1.25f, 0.2f, 0.12f);

    private static readonly RoomLook Snowfield = new("ice_cliff", "snow_fresh", "snow_fresh"), Quarters = new("hut_boards", "ship_lino", "cabin_roof"), Works = new("hull_plate", "deck_plate", "cabin_roof"),
        Ice = new("ice_wall", "ice_lake", "ice_wall"), Frame = new("door_frame", "deck_plate", "door_frame"), Concrete = new("lair_wall", "lair_floor", "lair_wall");

    private static readonly DoorDef Inner = new(DoorKind.Swing, "door_side", OpenSeconds: 0.5f), Outer = new(DoorKind.Slide, "hatch_outpost", OpenSeconds: 0.7f, HoldSeconds: 5f), Great = new(DoorKind.Lift, "door_blast", OpenSeconds: 5f, HoldSeconds: 0f, Locked: true);

    private static RoomDef Indoors(RoomDef room) => room with
    {
        Ambient = new Vector3(0.27f, 0.27f, 0.29f), Fog = new FogDef(new Vector3(0.06f, 0.07f, 0.09f), 16f, 70f), LightCell = 1.5f, SceneryInside = true,
    };

    private static RoomDef Frozen(RoomDef room) => Indoors(room) with { Ambient = new Vector3(0.17f, 0.23f, 0.32f), Echo = 0.7f };

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        Field field = new(b, LayGround(b));
        PaintGround(field);
        BuildOutposts(field);
        BuildBunker(field);
        FurnishOutside(field);
        FurnishField(field);
        FurnishIndoors(b);
        BuildAir(field);
        BuildPeople(field);
        BuildThings(field);
        b.Mission = Mission(field);

        problems = [.. b.Problems, .. field.Trouble, .. field.Yard.Problems];
        LevelDef built = b.Build();
        return built.Armed(soldiers: Weapons.Arsenal.Krieg.Id) with
        {
            Sky = new SkyDef(Zenith, Horizon, PlainY, "snow", built.Sky.SkyTexture) { SeaTint = new Vector3(0.42f, 0.45f, 0.6f), Aurora = new Vector3(0.1f, 0.62f, 0.36f) },

            // Light snow all the way through, and never a whiteout: those are SUMMIT's.
            Blizzard = new BlizzardDef { FirstSeconds = Prison.NoWhiteout },
            Helicopters = Helicopters,
            Sleds = Sleds,
            WaysRoundSolidFirst = true,
        };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    /// <summary>
    /// The snowfield: four long swells crossing one another with the lake flat between them, ice cliffs north and south, and the plain
    /// falling away in the west.
    /// </summary>
    private static Yard LayGround(LevelBuilder b)
    {
        Yard yard = new(b, "field", 0f, BunkerFace - 6f, LandX, LandZ, 0f, WallTop, Snowfield, room => room with
        {
            Ambient = Twilight, Fog = new FogDef(Haze, 40f, 300f), LightCell = 3f, SceneryCell = 8f, TextureMetres = 4f,
        })
        {
            EdgeTexture = "ice_cliff",
        };

        yard.Solid("bunker", 0f, BunkerFace - 6f, LandX, BunkerFace, "concrete_wall");
        yard.Solid("cliff.nw", LaneWide, BunkerFace, LakeWest, 0f, "ice_cliff");
        yard.Solid("cliff.ne", LakeEast, BunkerFace, LandX - LaneWide, 0f, "ice_cliff");
        yard.Solid("cliff.sw", LaneWide, 98f, LakeWest, LandZ, "ice_cliff");
        yard.Solid("cliff.se", LakeEast, 98f, LandX - LaneWide, LandZ, "ice_cliff");

        // A colour each, so that "the red one" is enough said.
        yard.Solid("one", 0f, LakeNorth, OutpostDeep, LakeSouth, "outpost_red");
        yard.Solid("two", LandX - OutpostDeep, LakeNorth, LandX, LakeSouth, "outpost_ochre");
        yard.Solid("three", LakeWest, 98f, LakeEast, LandZ, "outpost_green");

        yard.RiseAlongX(OutpostDeep, 38f, WestSwell);
        yard.RiseAlongX(46f, LakeWest, -WestSwell);
        yard.RiseAlongX(LakeEast, 102f, EastSwell);
        yard.RiseAlongX(110f, LandX - OutpostDeep, -EastSwell);
        yard.RiseAlongZ(14f, 22f, 1.2f);
        yard.RiseAlongZ(30f, LakeNorth, -1.2f);
        yard.RiseAlongZ(LakeSouth, 78f, 1.4f);
        yard.RiseAlongZ(84f, 94f, -1.4f);
        yard.Build();
        return yard;
    }

    /// <summary>Floors the lake in ice, and opens the west to the plain: a bank of snow to the waist there, and nothing over it.</summary>
    private static void PaintGround(Field field)
    {
        foreach (string id in field.Ground)
        {
            RoomDef room = field.Builder.RoomOf(id)!;
            float west = room.Outline.Min(point => point.X), east = room.Outline.Max(point => point.X), north = room.Outline.Min(point => point.Y), south = room.Outline.Max(point => point.Y);
            bool lake = west >= LakeWest - 0.1f && east <= LakeEast + 0.1f && north >= LakeNorth - 0.1f && south <= LakeSouth + 0.1f;
            if (lake)
            {
                field.Builder.Change(id, def => def with { Look = def.Look with { Floor = "ice_lake" }, TextureMetres = 6f });
            }

            if (west < 0.1f && north >= -0.1f && south <= 98.1f)
            {
                // Yard lays a room's edges north, east, south, west.
                field.Builder.Change(id, def => def with { RailEdges = [3], RailHeight = 1.15f, RailTexture = "snow" });
            }
        }

        // What lies off the land altogether is filed here, and is drawn whenever the sky is in view.
        field.Builder.Change(field.Far, def => def with { SeenFromAbove = true });
    }

    private static void BuildOutposts(Field field)
    {
        LevelBuilder b = field.Builder;
        const float head = 3f, low = 2.7f;

        // Each ends in a round room over a silo, with its relay across the shaft from the way in (Surface.Silos.cs).
        BuildSilo(b, OneRelay, Silos[0], "w", Works, Indoors);
        BuildSilo(b, TwoRelay, Silos[1], "s", Works, Indoors);
        BuildSilo(b, ThreeRelay, Silos[2], "s", Ice, Frozen);

        // West: the garrison's own. Rooms both sides of a corridor, each pair joined behind, and the relay at its end.
        b.Box(OneCorridor, 12.9f, 53.6f, 29.7f, 56.4f, 0f, head, Works, Indoors);
        b.Box(OneBunks, 20f, 44f, 29.7f, 53.3f, 0f, low, Quarters, Indoors);
        b.Box(OneMess, 12.9f, 44f, 19.7f, 53.3f, 0f, low, Quarters, Indoors);
        b.Box(OneStores, 20f, 56.7f, 29.7f, 66f, 0f, low, Works, Indoors);
        b.Box(OnePlant, 12.9f, 56.7f, 19.7f, 66f, 0f, head, Works, room => Indoors(room) with { Hum = 0.6f });
        b.Doorway(field.At(31f, 55f, "door one"), OneCorridor, DoorOne, 1.8f, 2.3f, Frame, Outer);
        b.Doorway(OneCorridor, OneBunks, new Vector2(24.8f, 53.45f), 1.2f, 2.2f, Frame, Inner);
        b.Doorway(OneCorridor, OneMess, new Vector2(16.5f, 53.45f), 1.2f, 2.2f, Frame, Inner);
        b.Doorway(OneCorridor, OneStores, new Vector2(24.8f, 56.55f), 1.2f, 2.2f, Frame, Inner);
        b.Doorway(OneCorridor, OnePlant, new Vector2(16.5f, 56.55f), 1.2f, 2.2f, Frame, Inner);
        b.Doorway(OneBunks, OneMess, new Vector2(19.85f, 46.5f), 1.2f, 2.2f, Frame);
        b.Doorway(OneStores, OnePlant, new Vector2(19.85f, 63f), 1.2f, 2.2f, Frame);
        b.Doorway(OneCorridor, GantryOf(OneRelay, "e"), new Vector2(12.75f, 55f), 1.5f, 2.3f, Frame, Inner);

        // East: a short corridor into the control room, then the gallery over the runway, and the relay past that.
        b.Box(TwoCorridor, 120.3f, 53.6f, 131.7f, 56.4f, 0f, head, Works, Indoors);
        b.Box(TwoQuarters, 121f, 44f, 131.7f, 53.3f, 0f, low, Quarters, Indoors);
        b.Box(TwoLockers, 121f, 56.7f, 131.7f, 66f, 0f, low, Works, Indoors);
        b.Box(TwoControl, 132f, 45f, 137.8f, 65f, 0f, 3.4f, Works, room => Indoors(room) with { Hum = 0.25f });
        b.Box(TwoGallery, 138.1f, 44f, 149.7f, 58f, 0f, 3.2f, Works, Indoors);
        b.Doorway(field.At(119f, 55f, "door two"), TwoCorridor, DoorTwo, 1.8f, 2.3f, Frame, Outer);
        b.Doorway(TwoCorridor, TwoQuarters, new Vector2(125f, 53.45f), 1.2f, 2.2f, Frame, Inner);
        b.Doorway(TwoCorridor, TwoLockers, new Vector2(127f, 56.55f), 1.2f, 2.2f, Frame, Inner);
        b.Doorway(TwoCorridor, TwoControl, new Vector2(131.85f, 55f), 1.5f, 2.3f, Frame, Inner);
        b.Doorway(TwoQuarters, TwoControl, new Vector2(131.85f, 48.5f), 1.2f, 2.2f, Frame);
        b.Doorway(TwoLockers, TwoControl, new Vector2(131.85f, 62f), 1.2f, 2.2f, Frame);
        b.Doorway(TwoControl, TwoGallery, new Vector2(137.95f, 50f), 1.5f, 2.3f, Frame, Inner);
        b.Doorway(TwoGallery, GantryOf(TwoRelay, "n"), new Vector2(Silos[1].X, 58.15f), 1.3f, 2.2f, Frame, Inner);
        b.BreachWindow("two.window", TwoGallery, LevelBuilder.East, 45.4f, 56.6f, 0.95f, 2.6f, Frame, room => room with { Ambient = Twilight, Fog = new FogDef(Haze, 60f, 420f) });

        // South: in from the north, left and right along a cross passage, and down a stair cut in the ice.
        b.Box(ThreeHall, 73.4f, 98.3f, 76.6f, 106f, 0f, head, Works, Indoors);
        b.Box(ThreeWorkshop, 60f, 99f, 73.1f, 106f, 0f, head, Works, Indoors);
        b.Box(ThreeRadio, 76.9f, 99f, 90f, 106f, 0f, low, Quarters, Indoors);
        b.Box(ThreeCross, 60f, 106.3f, 90f, 109.1f, 0f, head, Works, Indoors);
        b.Box(ThreeGenerator, 60f, 109.4f, 74f, 119f, 0f, 3.4f, Works, room => Indoors(room) with { Hum = 0.8f });
        b.Doorway(field.At(75f, 97f, "door three"), ThreeHall, DoorThree, 1.8f, 2.3f, Frame, Outer);
        b.Doorway(ThreeHall, ThreeWorkshop, new Vector2(73.25f, 102.5f), 1.2f, 2.2f, Frame, Inner);
        b.Doorway(ThreeHall, ThreeRadio, new Vector2(76.75f, 102.5f), 1.2f, 2.2f, Frame, Inner);
        b.Doorway(ThreeHall, ThreeCross, new Vector2(75f, 106.15f), 1.6f, 2.3f, Frame, Inner);
        b.Doorway(ThreeWorkshop, ThreeCross, new Vector2(63f, 106.15f), 1.2f, 2.2f, Frame);
        b.Doorway(ThreeRadio, ThreeCross, new Vector2(88f, 106.15f), 1.2f, 2.2f, Frame);
        b.Doorway(ThreeCross, ThreeGenerator, new Vector2(67f, 109.25f), 1.5f, 2.3f, Frame, Inner);
        IReadOnlyList<string> down = b.Steps(ThreeStair, new Vector2(82.4f, 109.1f), Vector2.UnitY, Vector2.UnitX, 2.2f, 14, 0.3f, 0f, ChamberY / 14f, head, Ice, Frozen);
        b.Link(ThreeCross, down[0]);
        b.Link(down[^1], GantryOf(ThreeRelay, "n"));
    }

    /// <summary>The bunker's doors, and as much of it as is ever stood in. How it looks from outside is in <c>Surface.Outside.cs</c>.</summary>
    private static void BuildBunker(Field field)
    {
        LevelBuilder b = field.Builder;
        b.Box(Mouth, 67f, TunnelFrom, 83f, BunkerFace - 0.3f, 0f, 6.4f, Concrete, room => Indoors(room) with { Echo = 0.8f });
        b.Box(Tunnel, 67f, -86f, 83f, TunnelFrom, 0f, 6.4f, Concrete, room => Indoors(room) with { Echo = 0.8f });
        b.Link(Mouth, Tunnel);
        b.Doorway(field.At(75f, -43f, "the great doors"), Mouth, GreatDoors, 9f, 4.3f, new RoomLook("hazard_stripes", "lair_floor", "door_frame"), Great);
    }

    /// <summary>What the level's builders share: the level, its ground, and the list of trouble.</summary>
    private sealed class Field(LevelBuilder builder, Yard yard)
    {
        public LevelBuilder Builder { get; } = builder;

        public Yard Yard { get; } = yard;

        public List<string> Trouble { get; } = [];

        /// <summary>Every piece of ground under the sky.</summary>
        public string[] Ground { get; } = [.. builder.RoomIds.Where(id => id.StartsWith("field.", StringComparison.Ordinal))];

        /// <summary>Ground nobody has any business on, at the end of the north-west lane: what is only looked at is filed under it, and is in nobody's way.</summary>
        public string Far => Yard.At(4f, BunkerFace + 2f);

        public string At(float x, float z, string what)
        {
            string room = Yard.At(x, z);
            if (room.Length > 0)
            {
                return room;
            }

            Trouble.Add($"'{what}' at ({x}, {z}) is not on open ground.");
            return Far;
        }

        public float Y(float x, float z) => Yard.HeightAt(x, z);

        public Vector3 On(float x, float z, float above = 0f) => new(x, Y(x, z) + above, z);

        /// <summary>Something solid on the snow, set a little into it, in the one piece of ground that holds all of it. Where no one piece does it is left out and noted.</summary>
        public void Stand(string id, float x, float z, float wide, float deep, float high, string texture, float metres = 1f, float yaw = 0f, int shots = 0)
        {
            // Turned, it reaches further than its sides say.
            float turn = MathF.Abs(MathF.Sin(yaw * MathF.PI / 180f)), square = MathF.Abs(MathF.Cos(yaw * MathF.PI / 180f));
            float halfX = (wide * square + deep * turn) / 2f, halfZ = (wide * turn + deep * square) / 2f;
            string room = Yard.Holding(x - halfX, z - halfZ, x + halfX, z + halfZ);
            if (room.Length == 0)
            {
                Trouble.Add($"'{id}' at ({x}, {z}) stands across two pieces of ground.");
                return;
            }

            float foot = MathF.Min(MathF.Min(Y(x - halfX, z - halfZ), Y(x + halfX, z - halfZ)), MathF.Min(Y(x - halfX, z + halfZ), Y(x + halfX, z + halfZ))) - 0.15f, top = Y(x, z) + high;
            Vector3 min = new(x - wide / 2f, foot, z - deep / 2f), max = new(x + wide / 2f, top, z + deep / 2f);
            if (shots > 0)
            {
                Builder.Crate(id, room, min, max, yaw, shots);
            }
            else
            {
                Builder.Prop(id, room, min, max, texture, metres, yaw);
            }
        }
    }
}
