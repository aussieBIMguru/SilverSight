using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// BARRACKS, the first mission (CAMPAIGN 1 ◆): a fenced camp in the snow at night. You start in the trees
/// to the south-west with a long open walk down to the wire, go in through a cut in the fence, take a
/// uniform from the wash house, cross the camp as one of them, open the commandant's safe upstairs in the
/// headquarters, and leave by the gate or the wire.
/// </summary>
/// <remarks>
/// <para>
/// X runs east, Z south, Y up; the ground inside the wire is at 0. The land is 150 by 120 metres and the camp inside the
/// wire 100 by 76, with its buildings well apart: paths between the main ones are lit, the ground behind
/// them is not (Gavin, 23 Dec 2026: "spotlights along pathways, less between buildings but darker").
/// </para>
/// <para>
/// The open ground is written by <see cref="Yard"/>, and climbs to the trees on three sides. The cabins
/// stand at angles to one another; the motor pool, the mess, the generator shed and the headquarters
/// stand square. The buildings are in <c>Barracks.Buildings.cs</c> and <c>Barracks.Headquarters.cs</c>,
/// what stands in the open in <c>Barracks.Outdoors.cs</c>, what makes each place look like what it is
/// in <c>Barracks.Dressing.cs</c>, and the people and the mission in <c>Barracks.People.cs</c>.
/// </para>
/// </remarks>
public static partial class Barracks
{
    /// <summary>The pad the mission starts at: in the trees, facing the camp.</summary>
    public const string StartPad = "bay.barracks";

    /// <summary>The bay name, and the level's one-word code name.</summary>
    public const string Bay = "barracks";

    /// <summary>The size of the land, and where the wire runs inside it.</summary>
    public const float LandX = 150f, LandZ = 120f, WireWest = 30f, WireNorth = 16f, WireEast = 130f, WireSouth = 92f;

    /// <summary>The height every outside wall and fence is drawn to, and of the headquarters' upper floor.</summary>
    public const float WallTop = 3.4f, UpperY = 3.2f;

    private const float Wall = 0.3f, Ceiling = 3f;

    /// <summary>How far out from the middle of a wall the ground is looked for: just clear of the wall's face.</summary>
    private const float Probe = Wall / 2f + 0.06f;

    private static readonly RoomLook Ground = new("timber_wall", "snow", "snow");
    private static readonly RoomLook Hut = new("timber_wall", "concrete_floor", "timber_wall");
    private static readonly RoomLook Office = new("concrete_wall", "floor_tiles", "ceiling_panels");
    private static readonly RoomLook Shed = new("metal_panel", "concrete_floor", "hull_plate");
    private static readonly RoomLook Frame = new("door_frame", "concrete_floor", "door_frame");

    /// <summary>
    /// Moon on snow: enough to see the camp by, and still under the line the guards count as dark
    /// (<see cref="Actors.GuardTuning.DarkBelow"/>), so open ground at night hides you. A first guess.
    /// </summary>
    public static readonly Vector3 Moonlight = new(0.14f, 0.16f, 0.2f);

    private static readonly Vector3 Haze = new(0.045f, 0.06f, 0.09f);
    private static readonly Vector3 WarmLamp = new(1f, 0.74f, 0.45f);
    private static readonly Vector3 CoolLamp = new(0.86f, 0.9f, 0.94f);
    private static readonly Vector3 PathLamp = new(1.9f, 1.55f, 1f);

    private static readonly DoorDef Wooden = new(DoorKind.Swing, "door_panel", OpenSeconds: 0.6f);
    private static readonly DoorDef Metal = new(DoorKind.Slide, "door_metal");
    private static readonly DoorDef Locked = new(DoorKind.Swing, "door_panel", OpenSeconds: 0.6f) { Locked = true, HoldSeconds = 6f };

    /// <summary>The three spotlights the camp is watched by: a mission asks for them all to be put out.</summary>
    public static IReadOnlyList<string> Spotlights { get; } = ["spot.southwest", "spot.northeast", "spot.headquarters"];

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        NightTuning night = NightTuning.Default;
        List<string> trouble = [];
        Yard yard = new(b, "ground", 0f, 0f, LandX, LandZ, 0f, WallTop, Ground, room => room with
        {
            Ambient = Moonlight,
            Fog = new FogDef(Haze, 18f, 95f),
            LightCell = 2f,
            TextureMetres = WallTop,
        })
        {
            EdgeTexture = "wood_dark",
            FenceTexture = "fence_wire",
        };

        // The camp is on the level; the ground climbs away from it to the trees on three sides, so you
        // start above it looking down, and the wire is at the foot of a slope.
        yard.RiseAlongZ(96f, 114f, 3f);
        yard.RiseAlongX(26f, 8f, 2.5f);
        yard.RiseAlongZ(12f, 3f, 1.5f);

        Site site = new(b, yard, trouble);
        BuildWire(yard);
        BuildHuts(site);
        BuildHeadquarters(site);
        yard.Build();
        site.CutDoors();
        BuildPeople(site);
        BuildOutdoors(site);
        BuildDressing(site);
        BuildMission(site);

        problems = [.. b.Problems, .. trouble, .. yard.Problems];
        LevelDef built = b.Build();
        return built with
        {
            // Beyond the trees the snow goes on: the "sea" is a field of it, a hand below the ground.
            Sky = new SkyDef(night.Zenith, Haze, -0.4f, "snow", built.Sky.SkyTexture),
        };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    /// <summary>The wire: four sides, a cut at the south-west for you, and the gate in the east side.</summary>
    private static void BuildWire(Yard yard)
    {
        yard.Fence("wire.north", WireWest, WireNorth, WireEast, WireNorth);
        yard.Fence("wire.west", WireWest, WireNorth, WireWest, WireSouth);
        yard.Fence("wire.south.west", WireWest, WireSouth, 37f, WireSouth);
        yard.Fence("wire.south.east", 39f, WireSouth, WireEast, WireSouth);
        yard.Fence("wire.east.north", WireEast, WireNorth, WireEast, 74f);
        yard.Fence("wire.east.south", WireEast, 80f, WireEast, WireSouth);

        // The gateway is open, so nothing else stops the ground inside it and the road outside being one
        // room; and the way out has to be a room that is wholly outside (the first build ended the
        // mission 3.6 m short of the gate).
        yard.SplitAlongX(WireEast);

        // The same at the cut in the south wire, and along the other two sides for good measure: every
        // piece of ground is then wholly inside the wire or wholly outside it.
        yard.SplitAlongZ(WireSouth);
        yard.SplitAlongZ(WireNorth);
        yard.SplitAlongX(WireWest);

        // The two watchtowers stand on legs you can see between, so they are not blocks on the ground:
        // see BuildDressing. (As a block, the north-east one lined up with the generator shed to leave a
        // strip of ground a metre wide that a sentry stuck in.)
    }

    /// <summary>What the level's builders share: the level, its ground, and the doors waiting for the ground to be laid.</summary>
    private sealed class Site(LevelBuilder builder, Yard yard, List<string> trouble)
    {
        private readonly List<(string Room, float X, float Z, float Width, float Height, DoorDef? Door)> _doors = [];
        private readonly List<(string Room, Vector2 At, Vector2 Outside, float Width, DoorDef? Door)> _cabinDoors = [];

        /// <summary>The cabins set at an angle, by name.</summary>
        public Dictionary<string, Cabin> Cabins { get; } = new(StringComparer.Ordinal);

        /// <summary>
        /// A one-room cabin set at an angle: its inside as a turned room, its outside as an angled plot
        /// on the ground, and a roof of snow turned with it.
        /// </summary>
        public Cabin Cabin(string id, Vector2 centre, float width, float depth, float yaw, string outside, RoomLook look)
        {
            Yard.Angled(id, centre, width + Wall * 2f, depth + Wall * 2f, yaw, outside);
            _turnedRoofs.Add((id + ".roof", new Vector3(centre.X - width / 2f - 0.8f, WallTop, centre.Y - depth / 2f - 0.8f), new Vector3(centre.X + width / 2f + 0.8f, WallTop + 0.25f, centre.Y + depth / 2f + 0.8f), yaw));
            string room = Builder.Turned(id, centre, width, depth, yaw, 0f, Ceiling, look, def => def with { Ambient = new Vector3(0.07f, 0.07f, 0.08f) });
            Cabin cabin = new(this, room, centre, width, depth, yaw);
            Cabins[id] = cabin;
            return cabin;
        }

        /// <summary>
        /// The ground room beside a box that is only looked at: the first of its west, south, east and
        /// north sides to have open ground a little way out from its middle. Scenery is lit as the room
        /// it is filed under is lit.
        /// </summary>
        public string Beside(Vector3 min, Vector3 max)
        {
            float x = (min.X + max.X) / 2f, z = (min.Z + max.Z) / 2f;
            foreach ((float px, float pz) in ((float, float)[])[(min.X - 1.2f, z), (x, max.Z + 1.2f), (max.X + 1.2f, z), (x, min.Z - 1.2f), (x, z)])
            {
                if (Yard.At(px, pz) is { Length: > 0 } room)
                {
                    return room;
                }
            }

            return Yard.At(10f, 110f);
        }

        /// <summary>Notes a cabin's outside door, with a point on the ground in front of it.</summary>
        public void CabinDoor(string room, Vector2 at, Vector2 outside, float width, DoorDef? door) => _cabinDoors.Add((room, at, outside, width, door));

        private readonly List<(string Id, Vector3 Min, Vector3 Max, float Yaw)> _turnedRoofs = [];
        private readonly List<(string Id, Vector3 Min, Vector3 Max, string Texture)> _roofs = [];

        public LevelBuilder Builder { get; } = builder;

        public Yard Yard { get; } = yard;

        public List<string> Trouble { get; } = trouble;

        /// <summary>A one-room building: its inside as a room, its outside as a block on the ground, and a roof of snow.</summary>
        public string Building(string id, float x0, float z0, float x1, float z1, string outside, RoomLook look)
        {
            Yard.Solid(id, x0 - Wall, z0 - Wall, x1 + Wall, z1 + Wall, outside);
            Roof(id + ".roof", x0 - 0.8f, z0 - 0.8f, x1 + 0.8f, z1 + 0.8f, WallTop, WallTop + 0.25f, "snow");
            return Builder.Box(id, x0, z0, x1, z1, 0f, Ceiling, look, room => room with { Ambient = new Vector3(0.07f, 0.07f, 0.08f) });
        }

        /// <summary>Something over a building that is only looked at: a roof, an upper storey's outside.</summary>
        public void Roof(string id, float x0, float z0, float x1, float z1, float bottom, float top, string texture) =>
            _roofs.Add((id, new Vector3(x0, bottom, z0), new Vector3(x1, top, z1), texture));

        /// <summary>Notes an outside door, in the middle of a building's wall: cut once the ground is laid.</summary>
        public void Door(string room, float x, float z, float width, DoorDef? door, float height = 2.1f) => _doors.Add((room, x, z, width, height, door));

        /// <summary>Cuts every outside door through to the ground beside it, and puts the roofs on.</summary>
        public void CutDoors()
        {
            foreach ((string room, float x, float z, float width, float height, DoorDef? door) in _doors)
            {
                // The ground is on exactly one side of a point in the middle of an outside wall.
                string ground = string.Empty;
                foreach ((float dx, float dz) in ((float, float)[])[(Probe, 0f), (-Probe, 0f), (0f, Probe), (0f, -Probe)])
                {
                    ground = ground.Length > 0 ? ground : Yard.At(x + dx, z + dz);
                }

                if (ground.Length == 0 || Builder.Doorway(ground, room, new Vector2(x, z), width, height, Frame, door).Count == 0)
                {
                    Trouble.Add($"The outside door of '{room}' at ({x}, {z}) has no ground to open onto.");
                }
            }

            foreach ((string room, Vector2 at, Vector2 outside, float width, DoorDef? door) in _cabinDoors)
            {
                string ground = Yard.At(outside.X, outside.Y);
                if (ground.Length == 0 || Builder.Doorway(ground, room, at, width, 2.1f, Frame, door).Count == 0)
                {
                    Trouble.Add($"The outside door of '{room}' at ({at.X}, {at.Y}) has no ground to open onto.");
                }
            }

            // Each is filed under the ground beside it, so the lamps that light that ground light it too:
            // filed under one far corner, an upper storey stayed black above a lit wall.
            foreach ((string id, Vector3 min, Vector3 max, string texture) in _roofs)
            {
                Builder.Scenery(id, Beside(min, max), min, max, texture, 3f);
            }

            foreach ((string id, Vector3 min, Vector3 max, float yaw) in _turnedRoofs)
            {
                Builder.Scenery(id, Beside(min, max), min, max, "snow", 3f, yaw);
            }
        }
    }

    /// <summary>
    /// A cabin set at an angle, and where things are inside it: x runs along its width and z along its
    /// depth from its middle, as if it stood square, and it works out where that really is.
    /// </summary>
    private sealed class Cabin(Site site, string room, Vector2 centre, float width, float depth, float yaw)
    {
        /// <summary>The id of its room.</summary>
        public string Room => room;

        /// <summary>Its inside width along its own X, and depth along its own Z.</summary>
        public float Width => width;

        /// <inheritdoc cref="Width"/>
        public float Depth => depth;

        /// <summary>Stands a box in it that begins above the floor: an upper bunk, a shelf.</summary>
        public void Shelf(string id, float x0, float z0, float x1, float z1, float bottom, float top, string texture, float metres) =>
            Prop(id, x0, z0, x1, z1, bottom, top, texture, metres);

        /// <summary>
        /// Hangs something flat on the outside of one of its walls, such as a window: <paramref name="side"/>
        /// −1 for its north wall, 1 for its south, with <paramref name="along"/> measured along its width;
        /// or, with <paramref name="alongX"/> false, −1 for its west end and 1 for its east, measured along its depth.
        /// </summary>
        public void OnWall(string id, float along, int side, float wide, float bottom, float top, string texture, float metres, bool alongX = true)
        {
            float outside = (alongX ? depth : width) / 2f + Wall + 0.03f;
            Vector3 middle = alongX ? Point(along, side * outside) : Point(side * outside, along);
            Vector3 beyond = alongX ? Point(along, side * (outside + 1f)) : Point(side * (outside + 1f), along);
            float halfX = alongX ? wide / 2f : 0.03f, halfZ = alongX ? 0.03f : wide / 2f;
            string ground = site.Yard.At(beyond.X, beyond.Z) is { Length: > 0 } found ? found : site.Yard.At(10f, 110f);
            site.Builder.Scenery(id, ground, new Vector3(middle.X - halfX, bottom, middle.Z - halfZ), new Vector3(middle.X + halfX, top, middle.Z + halfZ), texture, metres, yaw);
        }

        /// <summary>
        /// Hangs something flat on the inside of one of its walls, such as the window that shows outside:
        /// the same <paramref name="side"/> and <paramref name="along"/> as <see cref="OnWall"/>.
        /// </summary>
        public void InWall(string id, float along, int side, float wide, float bottom, float top, string texture, float metres, bool alongX = true)
        {
            float inside = (alongX ? depth : width) / 2f - 0.03f;
            Vector3 middle = alongX ? Point(along, side * inside) : Point(side * inside, along);
            float halfX = alongX ? wide / 2f : 0.02f, halfZ = alongX ? 0.02f : wide / 2f;
            site.Builder.Scenery(id, room, new Vector3(middle.X - halfX, bottom, middle.Z - halfZ), new Vector3(middle.X + halfX, top, middle.Z + halfZ), texture, metres, yaw);
        }

        /// <summary>How far it is turned, in degrees.</summary>
        public float Yaw => yaw;

        /// <summary>A place inside it, in the world.</summary>
        public Vector3 Point(float x, float z, float y = 0f)
        {
            (float sin, float cos) = MathF.SinCos(yaw * MathF.PI / 180f);
            return new Vector3(centre.X + x * cos + z * sin, y, centre.Y - x * sin + z * cos);
        }

        /// <summary>A facing inside it (0 is towards its own north wall), as a facing in the world.</summary>
        public float Facing(float degrees) => degrees + yaw;

        /// <summary>Hangs a lamp from its ceiling.</summary>
        public void Lamp(string id, float x, float z, Vector3 colour, float radius) => site.Builder.Lamp(id, room, Point(x, z, Ceiling - 0.15f), colour, radius);

        /// <summary>Stands a box in it, square to its walls.</summary>
        public void Prop(string id, float x0, float z0, float x1, float z1, float bottom, float top, string texture, float metres)
        {
            Vector3 middle = Point((x0 + x1) / 2f, (z0 + z1) / 2f);
            float halfX = MathF.Abs(x1 - x0) / 2f, halfZ = MathF.Abs(z1 - z0) / 2f;
            site.Builder.Prop(id, room, new Vector3(middle.X - halfX, bottom, middle.Z - halfZ), new Vector3(middle.X + halfX, top, middle.Z + halfZ), texture, metres, yaw);
        }

        /// <summary>
        /// Cuts an outside door. With <paramref name="alongX"/>, in a wall that runs along its width:
        /// <paramref name="side"/> −1 for its north wall, 1 for its south. Without, in an end wall: −1 west, 1 east.
        /// </summary>
        public void Door(float along, int side, float doorWidth, DoorDef? door, bool alongX = true)
        {
            float out1 = (alongX ? depth : width) / 2f + Wall / 2f, out2 = out1 + Probe;
            Vector3 at = alongX ? Point(along, side * out1) : Point(side * out1, along);
            Vector3 outside = alongX ? Point(along, side * out2) : Point(side * out2, along);
            site.CabinDoor(room, new Vector2(at.X, at.Z), new Vector2(outside.X, outside.Z), doorWidth, door);
        }
    }
}
