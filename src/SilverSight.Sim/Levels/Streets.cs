using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// STREETS (Act Two, mission 2; R42): out of the Registry's front door and across a waking city with the
/// Meridian's agents behind, to a helicopter on a roof. The morning after SIEGE's storm: grey,
/// and still raining. Six stages, one after another and no way round any: Registry Street, the arcade and the covered
/// market, the crossroads, the park, the back lanes, and the building with the helipad.
/// </summary>
/// <remarks>
/// <para>
/// X runs east, Z south, Y up; the ground is at 0. Every open place is a <see cref="Yard"/> of its own, and
/// the only ways from one to the next are the doors and gates cut between them, so a stage cannot be got
/// round and nobody in one sees into another but through a gate. Each has side streets that turn a corner
/// and stop: that is where the agents come from, out of sight.
/// </para>
/// <para>
/// The streets run on a grid, as in any big British city; which one is never said (Gavin, 28 Dec 2026).
/// The open ground is in <c>Streets.Ground.cs</c>, the houses over it in <c>Streets.City.cs</c>, what is under a roof in <c>Streets.Indoors.cs</c>, the
/// last building in <c>Streets.Building.cs</c>. Every place is invented: no real street, square or park is
/// copied. Every number is a first guess: nobody has played it.
/// </para>
/// </remarks>
public static partial class Streets
{
    /// <summary>The bay name that asks for this level, and its id.</summary>
    public const string Bay = "streets";

    /// <summary>The pad the mission starts at: outside the Registry's front door.</summary>
    public const string StartPad = "bay.streets";

    /// <summary>The height the fronts are built to as walls: one storey. What is above that is only looked at (Streets.City.cs).</summary>
    public const float WallTop = 3.6f;

    /// <summary>The rooms under a roof along the way.</summary>
    public const string Arcade = "arcade", Chemist = "chemist", Market = "market", Hardware = "hardware", HardwareBack = "hardware.back",
        Cafe = "cafe", Kitchen = "cafe.kitchen", Hall = "b.hall", Office = "b.office";

    /// <summary>The roof: where the stair comes out, and the pad the helicopter stands on, which ends the mission.</summary>
    public const string RoofNear = "roof.near", Helipad = "roof.pad";

    private const float Wall = 0.3f;

    private static readonly RoomLook StreetLook = new("housefront_base", "tarmac_wet", "tarmac_wet");
    private static readonly RoomLook YardLook = new("tenement", "tarmac_wet", "tarmac_wet");
    private static readonly RoomLook ParkLook = new("hedge", "lawn", "lawn");
    private static readonly RoomLook LaneLook = new("tenement", "cobbles_wet", "cobbles_wet");
    private static readonly RoomLook Frame = new("wall_stone", "quay_concrete", "wall_stone");

    /// <summary>
    /// A heavy sky in the open, and what gets in under a roof. Overcast and still raining (Gavin, 28 Dec
    /// 2026, of the first stills: "it looks too happy"). First guesses.
    /// </summary>
    public static readonly Vector3 Morning = new(0.50f, 0.53f, 0.58f), Indoors = new(0.34f, 0.32f, 0.30f);

    private static readonly Vector3 Haze = new(0.42f, 0.45f, 0.49f);
    private static readonly Vector3 ShopLamp = new(0.95f, 0.85f, 0.65f);

    private static readonly DoorDef Wooden = new(DoorKind.Swing, "door_panel", OpenSeconds: 0.6f);
    private static readonly DoorDef Iron = new(DoorKind.Swing, "door_metal", OpenSeconds: 0.7f);

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        City city = new(b);
        BuildGround(city);
        BuildIndoors(city);
        BuildBuilding(city);
        BuildCrowd(city);
        BuildDeadEnds(city);
        BuildCity(city);
        BuildDressing(city);
        BuildAgents(city);
        BuildMission(city);

        problems = [.. b.Problems, .. city.Trouble, .. city.Yards.SelectMany(yard => yard.Problems)];
        LevelDef built = b.Build();
        return built.Armed(soldiers: Weapons.Arsenal.Krieg.Id) with
        {
            // Low cloud, no sun in it, and more road under the horizon where nothing is drawn.
            Sky = new SkyDef(new Vector3(0.27f, 0.30f, 0.34f), new Vector3(0.44f, 0.47f, 0.51f), -0.8f, "tarmac_wet", built.Sky.SkyTexture),

            // Rain, and no lightning: the storm's rhythm is never reached.
            Storm = new StormDef { FirstSeconds = Workshop.NoLightning, Rain = true, TellsOfShots = false },
        };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    /// <summary>What the level's builders share: the level, its pieces of open ground, and ways to put things on them.</summary>
    private sealed class City(LevelBuilder builder)
    {
        public LevelBuilder Builder { get; } = builder;

        public List<Yard> Yards { get; } = [];

        public List<string> Trouble { get; } = [];

        /// <summary>The room at a place in plan out of doors, or empty.</summary>
        public string At(float x, float z)
        {
            foreach (Yard yard in Yards)
            {
                if (yard.At(x, z) is { Length: > 0 } room)
                {
                    return room;
                }
            }

            return string.Empty;
        }

        /// <summary>The room at a place out of doors, noting it as trouble if there is none.</summary>
        public string Ground(float x, float z, string forWhat)
        {
            string room = At(x, z);
            if (room.Length == 0)
            {
                Trouble.Add($"'{forWhat}' at ({x}, {z}) is not in a street.");
            }

            return room;
        }

        /// <summary>
        /// Cuts a door or an open way between two places either side of a wall: each side a room's id, or
        /// null for the open ground there.
        /// </summary>
        public void Way(string? from, string? to, float x, float z, bool alongX, float width, float height, DoorDef? door = null)
        {
            const float reach = 0.4f;
            string a = from ?? Ground(alongX ? x : x - reach, alongX ? z - reach : z, "a way");
            string c = to ?? Ground(alongX ? x : x + reach, alongX ? z + reach : z, "a way");
            if (a.Length > 0 && c.Length > 0)
            {
                Builder.Doorway(a, c, new Vector2(x, z), width, height, Frame, door);
                _ways.Add((x, z, width));
            }
        }

        private readonly List<(float X, float Z, float Width)> _ways = [];

        /// <summary>Keeps a stretch of wall clear of shop fronts for a door that never opens.</summary>
        public void Shut(bool alongX, float at, float face, float width) => _ways.Add(alongX ? (at, face, width) : (face, at, width));

        /// <summary>Whether a way through is cut in a stretch of a wall.</summary>
        public bool DoorBetween(bool alongX, float from, float to, float face) =>
            _ways.Exists(way => MathF.Abs((alongX ? way.Z : way.X) - face) < 0.6f && (alongX ? way.X : way.Z) + way.Width / 2f + 0.1f > from && (alongX ? way.X : way.Z) - way.Width / 2f - 0.1f < to);

        /// <summary>Something flat against a wall or the ground, only looked at: from and to along the wall, and near and far from it.</summary>
        public void Flat(string id, bool alongX, float from, float to, float near, float far, float low, float high, string texture, float metres, string? indoors = null)
        {
            float a = MathF.Min(near, far), z = MathF.Max(near, far), middle = (from + to) / 2f, out1 = near + MathF.Sign(far - near) * 0.5f;
            string room = indoors ?? (alongX ? At(middle, out1) : At(out1, middle));
            if (room.Length > 0)
            {
                Builder.Scenery(id, room, alongX ? new Vector3(from, low, a) : new Vector3(a, low, from), alongX ? new Vector3(to, high, z) : new Vector3(z, high, to), texture, metres);
            }
        }

        /// <summary>Stands something solid on the ground: its own footprint must lie in one piece of it.</summary>
        public string Stand(string id, float x0, float z0, float x1, float z1, float height, string texture, float metres = 1.2f, float yaw = 0f)
        {
            string room = Holding(x0, z0, x1, z1, id);
            if (room.Length > 0)
            {
                Builder.Prop(id, room, new Vector3(x0, 0f, z0), new Vector3(x1, height, z1), texture, metres, yaw);
            }

            return room;
        }

        /// <summary>
        /// Stands something loose on the ground, looking up to two metres round where it was asked for until
        /// it sits in one piece of it. Returns its north-west corner, or null if nowhere would take it.
        /// </summary>
        public Vector2? Near(string id, float x, float z, float width, float depth, float height, string texture, float metres = 1.2f)
        {
            for (int ring = 0; ring <= 8; ring++)
            {
                for (int step = 0; step < (ring == 0 ? 1 : 8); step++)
                {
                    (float sin, float cos) = MathF.SinCos(step * MathF.PI / 4f);
                    float x0 = x + cos * ring * 0.25f, z0 = z + sin * ring * 0.25f;
                    if (Within(x0 - 0.15f, z0 - 0.15f, x0 + width + 0.15f, z0 + depth + 0.15f) is { Length: > 0 } room)
                    {
                        Builder.Prop(id, room, new Vector3(x0, 0f, z0), new Vector3(x0 + width, height, z0 + depth), texture, metres);
                        return new Vector2(x0, z0);
                    }
                }
            }

            Trouble.Add($"'{id}' near ({x}, {z}) does not sit in one piece of ground.");
            return null;
        }

        /// <summary>The piece of ground that holds a whole rectangle, or empty.</summary>
        private string Within(float x0, float z0, float x1, float z1)
        {
            foreach (Yard yard in Yards)
            {
                if (yard.Holding(x0 + 0.03f, z0 + 0.03f, x1 - 0.03f, z1 - 0.03f) is { Length: > 0 } room)
                {
                    return room;
                }
            }

            return string.Empty;
        }

        /// <summary>The piece of ground that holds a whole rectangle, noting it as trouble if none does.</summary>
        public string Holding(float x0, float z0, float x1, float z1, string forWhat)
        {
            if (Within(x0, z0, x1, z1) is { Length: > 0 } room)
            {
                return room;
            }

            Trouble.Add($"'{forWhat}' at ({x0}, {z0}) to ({x1}, {z1}) does not sit in one piece of ground.");
            return string.Empty;
        }

        /// <summary>Something only looked at, lit by the ground it stands on.</summary>
        public void Slab(string id, float x0, float y0, float z0, float x1, float y1, float z1, string texture, float metres = 1.2f, float yaw = 0f)
        {
            string room = Ground((x0 + x1) / 2f, (z0 + z1) / 2f, id);
            if (room.Length > 0)
            {
                Builder.Scenery(id, room, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), texture, metres, yaw);
            }
        }

        /// <summary>A pair of wheels to each long side of something that stands along X or along Z: flat discs, a hair off its sides.</summary>
        public void Wheels(string id, string room, Vector3 min, Vector3 max, float across, float inset)
        {
            const float thick = 0.02f;
            bool alongX = max.X - min.X > max.Z - min.Z;
            for (int i = 0; i < 4; i++)
            {
                float at = alongX ? (i < 2 ? min.X + inset : max.X - inset - across) : i < 2 ? min.Z + inset : max.Z - inset - across;
                float side = alongX ? (i % 2 == 0 ? min.Z - thick : max.Z) : i % 2 == 0 ? min.X - thick : max.X;
                Vector3 low = alongX ? new Vector3(at, 0f, side) : new Vector3(side, 0f, at);
                Builder.Scenery($"{id}.wheel.{i + 1}", room, low, low + (alongX ? new Vector3(across, across, thick) : new Vector3(thick, across, across)), "car_wheel", across);
            }
        }

        /// <summary>A pad out of doors.</summary>
        public void Pad(string id, float x, float z, float yaw = 0f)
        {
            string room = Ground(x, z, id);
            if (room.Length > 0)
            {
                Builder.Pad(id, room, new Vector3(x, 0f, z), yaw);
            }
        }
    }
}
